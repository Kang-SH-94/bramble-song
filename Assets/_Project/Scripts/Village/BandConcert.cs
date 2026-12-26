// 역할: 하모니 밴드 공연(리듬 놀이)을 돌린다. 악단 반주를 박에 맞춰 틀고, 플레이어 키를 판정(BandPlaySession)에 넘기고,
//       끝나면 기록(BandRecords)·보상(BandRules.Perform)을 정리한다. 그리기는 BandConcertHud가 이 상태를 읽어서 한다.
// 붙이는 곳: 직접 붙이지 않는다. 마을 화면(VillageScreen)이 시작할 때 자기 오브젝트에 하나 붙인다.
// 소리: 플레이어가 칠 음(악보 노트)은 반주에서 빼 두었다가, 맞히면 울린다. 놓치면 그 음이 비어서 바로 들린다
//       (달래기와 같은 약속: 연주하는 손맛). 나머지 악단 음은 0.25초 앞서 예약한다.
//       맞힌 음은 누른 순간이 아니라 그 음의 박 자리에 울린다(일찍 누르면 박까지 기다렸다 울림). 누른 순간에 울리면
//       판정 폭(±0.13초)만큼 음이 앞뒤로 흔들려 곡이 엇박처럼 들렸다(테스트 소감).
//       반주 음은 길이(Length)대로 긴 음 파일로 울린다. 짧은 음 파일만 쓰면 화음·베이스가 0.3초 만에 끊겨 반주가 비어 들렸다.
// 시계: 달래기와 같은 판정 시계(CalmSound.JudgeNow = 소리 시계 - 박 보정)를 쓴다. 에디터에서 소리 장치가 멈춰도 멈춘 것처럼 보이지 않는다.
using System;
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandConcert : MonoBehaviour
    {
        public enum Phase { Idle = 0, Playing = 1, Results = 2 }

        [SerializeField, Tooltip("반주 음을 몇 초 앞서 예약할지")] private double lookAheadSeconds = 0.25;
        [SerializeField, Tooltip("카운트다운 박 소리 크기(0~1). 첫 박은 조금 더 크게")] private float countInVolume = 0.55f;
        [SerializeField, Tooltip("마지막 노트 뒤 결과창까지 기다리는 시간(초)")] private double tailSeconds = 1.6;
        [SerializeField, Tooltip("악단 반주 음 크기 배율. 1보다 크면 편곡의 세기보다 크게 낸다(최대 1)")] private float backingGain = 1.3f;
        [SerializeField, Tooltip("플레이어가 맞힌 음 크기 배율. 반주보다 앞에 들리게 반주보다 크게 둔다")] private float hitGain = 1.5f;
        [SerializeField, Tooltip("플레이어가 맞힌 음의 가장 작은 크기(0~1). 여린 음 노트도 친 소리가 들리게")] private float hitMinVolume = 0.75f;
        [SerializeField, Tooltip("완성곡 갈래 소리 크기(0~1). 갈래 다섯이 더해져 미리듣기 곡 크기가 된다")] private float stemVolume = 1f;
        [SerializeField, Tooltip("노트를 놓치면 내는 낮은 \"툭\" 소리 크기(0~1). 한 프레임에 여럿 놓쳐도 한 번만")] private float missVolume = 0.35f;
        [SerializeField, Tooltip("완성곡에서 노트를 맞히면 내는 짧은 \"탁\" 소리 크기(0~1). 곡보다 작으면 노래에 묻혀 안 들린다(BandHitTapIsHeardOverRecordedSongs)")] private float hitTapVolume = BandHitSound.TapVolume;
        [SerializeField, Tooltip("완성곡에서 노트를 놓치면 그 파트 갈래를 이 배율로 줄인다(0 = 아예 빠짐). 다시 맞히면 돌아온다. 0.2는 곡이 너무 작아진다는 소감")] private float stemMissLevel = 0.55f;

        public Phase State { get; private set; }
        public BandSong Song { get; private set; }
        public BandDifficulty Difficulty { get; private set; }
        public BandPlaySession Session { get; private set; }
        public int KeyCount { get; private set; }
        /// <summary>화면 칸(왼쪽부터) → 리듬 키 번호. 달래기와 같은 손가락 순서 표.</summary>
        public int[] Columns { get; private set; }
        /// <summary>칸마다 지금 눌려 있는지(키 칸 불빛).</summary>
        public readonly bool[] LaneDown = new bool[8];
        /// <summary>칸마다 마지막으로 맞힌 판정 시각(SongTime)과 판정. 맞힘 이펙트(BandConcertHud)가 읽는다.</summary>
        public readonly double[] LaneHitTime = new double[8];
        public readonly BandJudge[] LaneHitJudge = new BandJudge[8];
        /// <summary>자리마다 마지막으로 음을 낸 곡 시각(초). 자리 카드 반짝임.</summary>
        public readonly double[] SeatLastSound = new double[BandRules.MaxSeats];
        public readonly List<MonsterInstance> Members = new List<MonsterInstance>();
        public readonly List<BandCombo> Combos = new List<BandCombo>();

        // 결과
        public BandResult Result { get; private set; }
        public bool NewBest { get; private set; }
        public int RewardCoins { get; private set; }
        public bool RewardGiven { get; private set; }
        public bool Interrupted { get; private set; }
        /// <summary>이번 판으로 주간 의뢰를 깼으면 true(결과창 표시용).</summary>
        public bool WeeklyDone { get; private set; }
        /// <summary>결과 창 소식 줄(보상·레벨 등). 새 곡과 누른 때는 따로 둔다: 섞어 두면 놓치면 안 되는 새 곡이 묻히고, 줄이 길어져 창을 넘친다.</summary>
        public readonly List<string> ResultNotes = new List<string>();
        /// <summary>이번 공연으로 새로 열린 곡. 결과 창이 곡 그림 카드로 보여 준다.</summary>
        public readonly List<BandSongId> NewSongs = new List<BandSongId>();
        /// <summary>이번 공연으로 오른 노래 기운. 멜(RewardCoins)과 함께 점수 옆에 보여 준다.</summary>
        public int RewardEnergy { get; private set; }
        /// <summary>누른 때·흔들림과 소리 지연 보정 줄. 결과 창 왼쪽 악단 아래에 따로 보여 준다.</summary>
        public readonly List<string> TimingNotes = new List<string>();

        /// <summary>결과창을 닫으면(무대로) 부른다. 마을 화면이 무대 창을 다시 연다.</summary>
        public Action Closed;

        private readonly List<BandNote> arranged = new List<BandNote>();
        private readonly List<BandChartNote> chart = new List<BandChartNote>();
        private bool[] owned = new bool[0];
        private int nextSchedule, nextLight;
        private double startClock; // 곡 0칸의 소리 시계(박 보정 없는 시각)
        private double endTime;
        // 편곡 음 번호마다 맞혀서 울린 긴 음 손잡이(−1 없음). 일찍 뗀 홀드를 줄일 때 쓴다.
        // 예전 Dictionary는 맞힐 때마다 커지며 공연 중에 메모리를 새로 썼다. 공연 시작 때 편곡 음 수만큼 한 번 잡는다.
        private int[] holdHandles = new int[0];
        // 긴 노트를 누르는 동안 타격음을 굴리는 때(완성곡만. 조합식 곡은 긴 음 자체가 울린다).
        private readonly BandHoldRoll holdRoll = new BandHoldRoll();
        // 긴 노트로 울리는 중인 타격음(그 노트의 칸과 소리 손잡이). 일찍 놓치면 그 소리만 멈춘다.
        private readonly double[] ringStep = new double[8];
        private readonly int[] ringHandle = { -1, -1, -1, -1, -1, -1, -1, -1 };
        private int nextRing;
        private readonly List<string> hitKeys = new List<string>();
        private readonly List<BandCombo> newCombos = new List<BandCombo>();
        private VillageContext ctx;
        private BandSongId songId;
        private double stepSec = 0.3;
        // 완성곡(BandScoreBook)이면 그 악보. 소리는 파트 갈래(stem)가 내고, 노트는 무대에 선 라비 파트에서 뽑는다.
        private BandScore score;
        /// <summary>지금 곡의 가사(공연 화면 자막용). 노래가 없는 곡이면 null.</summary>
        public SongLyrics Lyrics { get; private set; }
        // 파트별: 놓친 뒤 갈래가 줄어든 상태인지(맞히면 되돌린다).
        private readonly bool[] stemDucked = new bool[BandRules.PartCount];
        // 박 시계를 실제 음악 위치에 맞춘다(완성곡만).
        private readonly BandMusicSync musicSync = new BandMusicSync();
        // 누른 기록(로그): 한 판이 끝나면 파일로 쓴다(BandTimingLogFile). 사용자가 들리는 대로 눌러 본 기록을 분석해 박을 맞춘다.
        private readonly BandTimingLog timingLog = new BandTimingLog();
        /// <summary>마지막으로 쓴 기록 파일 경로(결과창 안내용). 없으면 null.</summary>
        public string LastLogPath { get; private set; }
        /// <summary>결과창에서 바로 적용할 수 있는 소리 지연 보정 새 값(ms). 추천이 없거나 이미 적용했으면 null.</summary>
        public int? SuggestedOffsetMs { get; private set; }
        /// <summary>결과 창에 "누른 때 · 흔들림" 줄이 있다(도움말 카드를 띄울지 BandResultWindow가 본다).</summary>
        public bool HasTimingNote { get; private set; }
        // 곡 꾸미기(BandSongStyleRules): 고른 음색으로 그린 갈래 키(꾸밈이 없으면 원래 갈래).
        private string[] stemKeys;
        private readonly List<int> toneTmp = new List<int>();

        public bool Active { get { return State != Phase.Idle; } }

        /// <summary>자동 연주(시험용, 공연 테스트 메뉴에서만 켠다): 노트를 정확한 박에 대신 쳐 준다(BandAutoPlay).</summary>
        public bool AutoPlay;
        private readonly List<int> autoLanes = new List<int>();
        private readonly double[] autoUpAt = new double[8];

        /// <summary>곡 시작부터 판정 시각(초). 시작 전이면 음수.</summary>
        public double SongTime { get { return Paused ? pausedAt : CalmSound.JudgeNow - startClock; } }

        // ---------- 일시정지 ----------

        /// <summary>공연이 멈춰 있는지(Esc 메뉴, 창 포커스 잃음, 도움말 카드). 멈춘 동안 SongTime은 그 자리에 서 있다.</summary>
        public bool Paused { get; private set; }
        private double pausedAt;
        private BrambleSong.UI.BandPauseScreen pauseMenu; // 떠 있는 멈춤 메뉴(없으면 null)
        private bool menuRequested; // 화면의 "Esc 메뉴"를 마우스로 눌렀다. OnGUI에서 바로 열지 않고 다음 Update에서 연다
        // 이어 한 뒤 첫 노트의 판정 폭이 열리는 시각. 그 전에는 다시 들려주는 부분이라 누른 키를 판정하지 않는다.
        private double pressFrom = double.MinValue;

        public double StepSeconds { get { return stepSec; } }
        /// <summary>노트가 길 맨 위에서 판정선까지 내려오는 시간(초). 고른 노트 속도(SaveData.BandNoteSpeed)를 판을 시작할 때 읽어 끝까지 쓴다.</summary>
        public double ApproachSeconds { get; private set; } = BandCountIn.ApproachSeconds;
        /// <summary>한 박(4분음표) 길이(초). 악보 한 칸은 8분음표라 두 칸.</summary>
        public double BeatSeconds { get { return stepSec * 2; } }
        /// <summary>곡 시각이 몇 번째 박인지(소수 = 박 안의 자리). 박마다 움직이는 표시는 이 값을 써야 빠르기가 흔들리는 노래에서도 소리와 함께 바뀐다.</summary>
        public double BeatAt(double songTime)
        {
            return score != null && score.Tempo != null ? score.Tempo.BeatAt(songTime) : songTime / BeatSeconds;
        }
        /// <summary>beat번째 박이 울리는 곡 시각(초). 박 줄·마디 줄은 이 값으로 그린다: 평균 박 길이의 배수로 그리면 빠르기가 흔들리는 노래에서 줄이 소리와 어긋난다.</summary>
        public double BeatTime(long beat) { return BandPractice.BeatTime(Song, score, beat); }
        /// <summary>준비 박 한 박의 길이(초). 숫자(4·3·2·1)와 박 소리가 같이 쓴다. 연습은 시작하는 자리의 빠르기, 공연은 곡 평균.</summary>
        public double CountBeatSeconds { get; private set; }
        /// <summary>이번 공연에 켠 챌린지 수식어(BandModifier 비트).</summary>
        public int Modifiers { get; private set; }
        public string GoldenEggSpecies { get; private set; }

        public void Setup(VillageContext context)
        {
            ctx = context;
        }

        /// <summary>공연 순위표(지금은 내 순위표, 출시 때 스팀 순위표가 끼워질 자리: BandLeaderboardService).</summary>
        public readonly IBandLeaderboard Board = BandLeaderboardService.Create();

        /// <summary>공연을 띄운 화면이 스스로 건 일시정지 이유(공연 테스트: 타이틀·메뉴). 이 이유로는 공연을 멈추지 않는다(BandPause).</summary>
        public PauseReason AllowedPause = PauseReason.None;

        /// <summary>연습실 판이면 true. 기록·보상·주간 의뢰에 들어가지 않는다.</summary>
        public bool Practice { get; private set; }
        /// <summary>준비 박이 끝나는 곡 시각(초). 공연이면 0, 연습이면 고른 부분보다 조금 앞의 박(BandPractice.StartFor). "준비…"는 이 시각 전에 보인다.</summary>
        public double StartTime { get; private set; }
        /// <summary>곡이 얼마나 지났는지 0~1(이벤트 공연 창의 비바람 세기).</summary>
        public double Progress { get { return endTime > 0 ? Math.Max(0, Math.Min(1, SongTime / endTime)) : 0; } }
        [SerializeField, Tooltip("연습을 되풀이할 때 부분이 끝나고 다시 시작하기까지 쉬는 시간(초)")] private double loopRestSeconds = 0.6;
        private double practiceFrom, practiceTo; // 연습할 부분(곡 시각, 초)
        private bool practiceLoop;
        private bool trialShort; // 공연 테스트에서 짧은 버전을 골랐는지
        private BandShortCut shortCut;
        /// <summary>짧은 버전(BandShortSongs)으로 치는 판이면 true. 기록이 전체 곡과 따로 남는다.</summary>
        public bool ShortSong { get; private set; }
        /// <summary>가사를 고를 곡 시각. 짧은 버전은 소리가 사라진 뒤 부르지 않은 다음 줄이 뜨지 않게 끝에서 멈춘다.</summary>
        public double LyricTime { get { return ShortSong ? Math.Min(SongTime, shortCut.Length) : SongTime; } }
        private bool practiceFaded; // 부분이 끝나 갈래 소리를 줄였다(다시 키우지 않게)
        private double soundFrom; // 갈래를 틀기 시작할 곡 시각(초)
        private readonly List<MonsterInstance> standIns = new List<MonsterInstance>(); // 라비 없이 연습할 때 악보만 만드는 대역(화면에는 안 나온다)
        private double firstStep, endStep; // 실제로 울리는 자리(BandSwing.Map). 빠르기가 흔들리는 곡은 악보 칸과 다르다

        /// <summary>공연을 시작한다. 무대에 선 라비가 없거나 곡이 잠겨 있으면 false.</summary>
        public bool Begin(BandSongId id, BandDifficulty difficulty, int modifiers)
        {
            Practice = false;
            BossMode = false;
            return StartRun(id, difficulty, modifiers);
        }

        /// <summary>
        /// 연습을 시작한다: 곡 시각 fromSeconds~toSeconds의 노트만. loop면 끝나도 결과창 없이 다시 처음부터(Esc로 끝).
        /// 하루 공연을 이미 했어도, 무대에 라비가 없어도 연습은 된다(CanPractice만 본다).
        /// </summary>
        public bool BeginPractice(BandSongId id, BandDifficulty difficulty, int modifiers, double fromSeconds, double toSeconds, bool loop)
        {
            Practice = true;
            BossMode = false;
            trialShort = false;
            practiceFrom = fromSeconds;
            practiceTo = toSeconds;
            practiceLoop = loop;
            return StartRun(id, difficulty, modifiers);
        }

        /// <summary>공연 테스트: 기록·보상 없이 한 판. shortSong이면 짧은 버전이 있는 곡은 짧게 친다.</summary>
        public bool BeginTrial(BandSongId id, BandDifficulty difficulty, int modifiers, bool shortSong)
        {
            Practice = true;
            BossMode = false;
            trialShort = shortSong;
            practiceFrom = 0;
            practiceTo = BandPracticeRange.SecondsOf(BandSongBook.Get(id));
            practiceLoop = false;
            return StartRun(id, difficulty, modifiers);
        }

        // ---------- 흔적 우두머리 보스전 2단계(동료와 공연) ----------

        /// <summary>흔적 우두머리 보스전 2단계 판이면 true. 무대 라비는 함께 온 동료 + 우두머리, 기록·보상·결과창이 없다.</summary>
        public bool BossMode { get; private set; }
        private readonly List<MonsterInstance> bossMembers = new List<MonsterInstance>();
        private int bossKeys;
        /// <summary>보스 판 곡이 끝났다(인자: 놓쳐서 멈췄는지). 서식지(HabitatController)가 기세를 따져 이기고 지는 것을 정한다.</summary>
        public Action<bool> BossFinished;
        /// <summary>멈춤 메뉴에서 "처음부터 다시"를 골랐다. 부른 쪽이 자기 상태를 되돌리고 BeginBoss를 다시 부른다.</summary>
        public Action BossRestart;
        /// <summary>보스 판을 중간에 그만뒀다(멈춤 메뉴의 나가기). 서식지는 2단계 시작 전으로 돌아간다.</summary>
        public Action BossStopped;

        /// <summary>
        /// 보스전 2단계를 시작한다. 무대 라비를 정해 주므로 마을 무대 배치·하루 공연 제한(CanPlay)·곡 꾸미기를 보지 않는다.
        /// 왜 같은 판정 코드를 쓰나: 사용자 결정 "2단계는 공연 시스템을 이용"(12-17). 새 리듬 화면을 따로 만들지 않는다.
        /// </summary>
        public bool BeginBoss(BandSongId id, BandDifficulty difficulty, List<MonsterInstance> members)
        {
            return BeginBoss(id, difficulty, members, 0);
        }

        /// <summary>
        /// 키 수가 정해진 이벤트 공연(폭풍 공연은 4키 보통). keys가 0이면 무대에서 고른 키 수. id는 언어 버전이어도 그대로 튼다.
        /// </summary>
        public bool BeginBoss(BandSongId id, BandDifficulty difficulty, List<MonsterInstance> members, int keys)
        {
            bossKeys = keys;
            Practice = false;
            BossMode = true;
            bossMembers.Clear();
            bossMembers.AddRange(members);
            if (StartRun(id, difficulty, 0)) return true;
            BossMode = false;
            return false;
        }

        private bool StartRun(BandSongId id, BandDifficulty difficulty, int modifiers)
        {
            var save = ctx.Save;
            Paused = false;
            menuRequested = false;
            pressFrom = double.MinValue;
            BandRules.Normalize(save);
            // 언어 버전이 있는 곡이면 여기서 실제로 틀 버전으로 바꾼다. 모든 공연·연습이 지나는 한 곳이라 새 길도 빠뜨리지 않는다.
            // 이벤트 공연은 부르는 쪽이 곡을 정해 준다: 잠긴 곡·안 고른 언어를 저장에 적지 않게 건너뛴다.
            if (!BossMode) id = BandSongVersions.Ensure(save, id, BrambleSong.Localization.Loc.Current);
            if (!BossMode && (Practice ? BandRules.CanPractice(save, id) : BandRules.CanPlay(save, id)) != ConcertResult.Played) return false;
            songId = id;
            Song = BandSongBook.Get(id);
            // 이벤트 공연(BossMode)은 이야기 길이에 맞춘 곡이라 늘 끝까지 친다. 연습은 고른 부분을 치므로 상관없다.
            shortCut = new BandShortCut();
            ShortSong = !BossMode && (Practice ? trialShort : save.BandShortPick) && BandShortSongs.TryGet(id, out shortCut);
            Difficulty = difficulty;
            Modifiers = modifiers;
            GoldenEggSpecies = null;
            // 노래의 빠르기는 공연·연습·보스전 어디서도 바꾸지 않는다(사용자 결정). 고르는 것은 노트가 내려오는 속도뿐이다.
            stepSec = Song.StepSeconds;
            ApproachSeconds = BandNoteSpeed.ApproachSeconds(save.BandNoteSpeed);
            if (BossMode) { Members.Clear(); Members.AddRange(bossMembers); }
            else BandRules.Members(save, Members);
            BandRules.Combos(Members, id, Combos);
            score = BandScoreBook.Get(id);
            Lyrics = SongLyricSource.For(score);
            stemKeys = null;
            if (score != null)
            {
                // 꾸민 곡이면 게임 안에서 그린 갈래가 준비돼 있어야 시작한다(무대 창이 미리 그려 두고, 그동안 시작 버튼을 막는다).
                if (BossMode) toneTmp.Clear(); // 보스 판은 꾸미지 않은 원래 곡
                else BandSongStyleRules.Tones(save, id, toneTmp);
                if (!BandStemVariants.TryGet(score, toneTmp, out stemKeys)) return false;
            }
            firstStep = BandSwing.Map(0, score);
            endStep = BandSwing.Map(BandArranger.TotalSteps(Song), score);
            StartTime = firstStep * stepSec;
            CountBeatSeconds = BeatSeconds;
            soundFrom = 0; // 공연은 소리 파일의 맨 처음부터 튼다: 첫 박이 0초가 아닌 곡에서 앞머리가 잘리지 않게.
            practiceFaded = false;
            if (Practice)
            {
                // 고른 부분보다 조금 앞의 박에서 시작한다: 노래를 들으며 들어가고, 고른 노트는 하나도 빠지지 않는다.
                var start = BandPractice.StartFor(Song, score, practiceFrom, ApproachSeconds);
                StartTime = start.Seconds;
                CountBeatSeconds = start.BeatSeconds;
                soundFrom = start.SoundFrom;
                firstStep = StartTime / stepSec;
                endStep = Math.Min(endStep, practiceTo / stepSec);
            }
            if (ShortSong) endStep = Math.Min(endStep, shortCut.EndSeconds / stepSec);
            // 편곡·난이도·도전·연습 구간·카운트 중 노트 빼기를 한 곳(BandConcertChart)에서 한다.
            // 카운트 동안 노트가 안 보이게: 곡 시작 뒤 노트가 내려오는 시간 안의 노트는 반주로 울린다(테스트 BandCountInNotesTests).
            // 키 수는 난이도와 따로 고른 값(무대 창·테스트 메뉴, 보스전도 같은 값). 노트 양은 난이도가 정한다.
            int keyPick = BossMode && bossKeys > 0 ? bossKeys : BandChart.PickedKeys(save.BandKeyPick);
            if (Practice)
            {
                var players = Members;
                if (Members.Count == 0) { if (standIns.Count == 0) BandPractice.StandIns(standIns); players = standIns; }
                BandConcertChart.BuildPractice(Song, players, difficulty, keyPick, modifiers, StartTime, ApproachSeconds, practiceFrom, endStep * stepSec, arranged, chart);
                if (chart.Count == 0) return false; // 노래 없는 구간만 고른 것: 칠 것이 없는 연습을 시작하지 않는다
            }
            else if (ShortSong) BandConcertChart.BuildShort(Song, Members, difficulty, keyPick, modifiers, StartTime, ApproachSeconds, endStep * stepSec, arranged, chart);
            else BandConcertChart.Build(Song, Members, difficulty, keyPick, modifiers, stepSec, StartTime, ApproachSeconds, -1, -1, arranged, chart);
            if (owned.Length < arranged.Count) owned = new bool[arranged.Count];
            for (int i = 0; i < owned.Length; i++) owned[i] = false;
            foreach (var n in chart) owned[n.Source] = true;
            Session = new BandPlaySession(chart, stepSec) { SuddenDeath = BandModifiers.Has(modifiers, BandModifier.SuddenDeath) };
            holdRoll.Reset();
            for (int i = 0; i < ringHandle.Length; i++) ringHandle[i] = -1;
            hitKeys.Clear();
            BandHitVoice.CollectKeys(songId, hitKeys);
            for (int i = 0; i < hitKeys.Count; i++) AudioService.Preload(hitKeys[i]); // 첫 노트에서 파일을 읽느라 멈칫하지 않게
            KeyCount = BandChart.KeyCount(difficulty, keyPick);
            timingLog.Clear();
            // 누름·놓침 기록이 공연 중에 커지며 메모리를 새로 쓰지 않게 노트 수에 맞춰 미리 잡는다(누름 + 놓침 + 헛누름 여유).
            if (timingLog.Entries.Capacity < chart.Count * 3) timingLog.Entries.Capacity = chart.Count * 3;
            timingLog.SongName = songId + (ShortSong ? "_short" : "");
            timingLog.Difficulty = difficulty.ToString() + KeyCount + "k";
            timingLog.StepSeconds = stepSec;
            timingLog.Bpm = 60.0 / (stepSec * BandSongBook.StepsPerBeat);
            timingLog.AudioOffsetMs = BrambleSong.Settings.GameSettings.AudioOffsetMs;
            timingLog.OutputLatencyMs = CalmSound.OutputLatencySeconds * 1000;
            timingLog.AutoPlay = AutoPlay;
            timingLog.Practice = Practice;
            timingLog.Started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            Columns = GestureCalmHud.ColumnsFor(KeyCount);
            for (int i = 0; i < LaneDown.Length; i++) LaneDown[i] = false;
            for (int i = 0; i < SeatLastSound.Length; i++) SeatLastSound[i] = -100;
            for (int i = 0; i < LaneHitTime.Length; i++) { LaneHitTime[i] = -100; LaneHitJudge[i] = BandJudge.None; }
            // 구간 앞 음은 건너뛴다(편곡 목록은 칸 순서).
            nextSchedule = 0;
            while (nextSchedule < arranged.Count && arranged[nextSchedule].Step < firstStep - 1e-9) nextSchedule++;
            nextLight = nextSchedule;
            if (holdHandles.Length < arranged.Count) holdHandles = new int[arranged.Count];
            for (int i = 0; i < holdHandles.Length; i++) holdHandles[i] = -1;
            ClearResultNotes();
            Interrupted = false;
            NewBest = false;
            RewardGiven = false;
            RewardCoins = 0;
            endTime = endStep * stepSec;
            AudioService.BeginCalmFocus(null); // 공연 곡만 들리게(작업 규칙: 미니게임 동안 그 곡만)
            // 완성곡 갈래는 뒤에서 푼다. 다 풀릴 때까지 시계를 카운트 직전에 세워 두고(UpdatePlaying), 그 뒤에 시각을 정해 카운트를 센다.
            waitingForSong = score != null;
            if (waitingForSong) AudioService.PreloadBandStems(stemKeys);
            HoldClock();
            if (!waitingForSong || AudioService.BandStemsReady) StartClock();
            State = Phase.Playing;
            return true;
        }

        private bool waitingForSong;

        /// <summary>연습할 부분이 곡 끝 앞에서 끝나는지.</summary>
        private bool EndsMidSong { get { return endTime < BandPracticeRange.SecondsOf(Song) - 0.05; } }

        // 구간 첫 칸이 지금부터 준비 시간 뒤에 오도록 곡 시작 시각을 맞춘다.
        // 준비 시간: 4박 카운트다운(BandCountIn)이 다 들어가고, 노트가 위에서 내려올 시간도 된다.
        private void HoldClock()
        {
            startClock = CalmSound.JudgeNow + CalmSound.InputOffsetSeconds + BandCountIn.LeadSeconds(CountBeatSeconds) - StartTime;
        }

        /// <summary>시작 시각을 정하고 카운트다운 소리와 완성곡 갈래를 예약한다. 갈래를 다 푼 뒤에만 부른다.</summary>
        private void StartClock()
        {
            waitingForSong = false;
            HoldClock();
            // 카운트다운 박 소리: 곡 첫 칸 앞 4박에 북을 친다(첫 박은 낮고 크게). 숫자(BandConcertHud)와 같은 시계라 눈과 귀가 맞는다.
            for (int k = 0; k < BandCountIn.Beats; k++)
            {
                double at = startClock + StartTime - (BandCountIn.Beats - k) * CountBeatSeconds;
                AudioService.ScheduleNote(Instrument.Drum, k == 0 ? PhraseBook.DrumLow : PhraseBook.DrumHigh, CalmSound.ToDsp(at), k == 0 ? countInVolume : countInVolume * 0.8f);
            }
            for (int i = 0; i < stemDucked.Length; i++) stemDucked[i] = false;
            if (score != null)
            {
                // 갈래 다섯을 곡 0칸 시각에 함께 건다(연습 구간이면 그 자리부터). 노트 음은 따로 예약하지 않는다.
                nextSchedule = arranged.Count;
                musicSync.Reset();
                AudioService.ScheduleBandStems(stemKeys, CalmSound.ToDsp(startClock + soundFrom), stemVolume, soundFrom, 1f);
                // 꾸미기: 라비가 없는 파트 중 끈 것은 무대 반주를 빼고 조용히(BandSongStyleRules). 라비가 선 파트는 늘 울린다.
                // 녹음 곡은 갈래가 하나뿐이라 파트별로 줄이지 않는다.
                for (int p = 0; p < BandRules.PartCount && !score.IsRecording; p++)
                {
                    bool seated = false;
                    for (int i = 0; i < arranged.Count && !seated; i++) seated = (int)arranged[i].Part == p;
                    float level = BossMode ? 1f : BandSongStyleRules.StemLevel(ctx.Save, songId, (BandPart)p, seated, 1f);
                    if (level < 1f) AudioService.SetBandStemVolume(p, stemVolume * level);
                }
            }
        }

        private void Update()
        {
            if (State == Phase.Playing) UpdatePlaying();
            else if (State == Phase.Results) UpdateResults();
        }

        private void UpdatePlaying()
        {
            var reasons = BrambleSong.UI.PauseService.Reasons;
            if (Paused)
            {
                // 메뉴가 닫히고 다른 멈출 까닭(포커스, 도움말 카드)도 없으면 박을 다시 세고 잇는다.
                if (pauseMenu == null && !BandPause.ShouldStop(reasons, AllowedPause)) Resume();
                return;
            }
            // Esc·창 포커스 잃음은 메뉴를 띄우고 멈춘다. 다른 창(도움말 카드 등)이 멈춘 것이면 그 창이 닫힐 때까지 조용히 기다린다.
            if (BandPause.ShouldStop(reasons, AllowedPause)) { Pause(BandPause.OpensMenu(reasons, AllowedPause)); return; }
            if (PlayInput.Back || menuRequested) { Pause(true); return; }
            if (waitingForSong)
            {
                if (AudioService.BandStemsReady) StartClock();
                else HoldClock();
                return;
            }

            double soundNow = CalmSound.JudgeNow + CalmSound.InputOffsetSeconds; // 박 보정 없는 소리 시계
            if (score != null)
            {
                // 음악이 기준: 갈래가 실제로 있는 위치와 박 시계를 견줘 어긋나면 박 시계(노트·판정)를 음악 쪽으로 옮긴다.
                double clipSec;
                if (AudioService.TryGetBandStemTime(out clipSec))
                {
                    // 중간부터 튼 곡은 갈래가 시작한 뒤부터 잰다: 예약만 된 동안에는 위치가 시작 자리에 서 있어 시계를 잘못 당긴다.
                    bool started = soundNow - startClock >= soundFrom + BandMusicSync.WarmUp;
                    double move = started ? musicSync.Measure(soundNow - startClock, clipSec) : 0;
                    if (move != 0) { startClock -= move; timingLog.MusicSyncMs += move * 1000; }
                }
            }
            double until = soundNow + lookAheadSeconds;
            while (nextSchedule < arranged.Count)
            {
                var n = arranged[nextSchedule];
                double at = startClock + n.Step * stepSec;
                if (at > until || n.Step >= endStep) break;
                if (!owned[nextSchedule] && at >= soundNow - 0.02)
                {
                    if (n.IsCue) AudioService.ScheduleTone(n.CueTone, n.Midi, CalmSound.ToDsp(at), Mathf.Clamp01(n.Velocity * backingGain));
                    else AudioService.ScheduleNote(n.Tone, n.Midi, CalmSound.ToDsp(at), Mathf.Clamp01(n.Velocity * backingGain), n.Length * stepSec);
                }
                nextSchedule++;
            }
            double songSound = soundNow - startClock;
            while (nextLight < arranged.Count && arranged[nextLight].Step * stepSec <= songSound)
            {
                var n = arranged[nextLight];
                if (!owned[nextLight] && n.Seat >= 0 && n.Seat < SeatLastSound.Length) SeatLastSound[n.Seat] = songSound;
                nextLight++;
            }

            // 연습할 부분이 끝나면 갈래 소리를 짧게 줄인다(고르지 않은 뒷부분이 계속 들리지 않게). 곡 끝이면 마지막 화음을 그대로 둔다.
            // 짧은 버전은 노래가 끝난 것처럼 들리게 더 천천히 줄인다(BandShortSongs.Fade).
            if ((Practice || ShortSong) && !practiceFaded && EndsMidSong && songSound >= endTime)
            {
                practiceFaded = true;
                if (ShortSong) AudioService.FadeOutBandStems((float)shortCut.FadeSeconds);
                else
                    for (int p = 0; p < BandRules.PartCount; p++) AudioService.SetBandStemVolume(p, 0f);
            }

            double t = SongTime;
            double tail = Practice && practiceLoop && EndsMidSong ? loopRestSeconds : ShortSong ? Math.Max(tailSeconds, shortCut.FadeSeconds + 0.2) : tailSeconds;
            if (AutoPlay)
            {
                // 자동 연주: 키는 읽지 않는다(눌러도 놓침이 생기지 않게). 누른 칸은 잠깐(홀드는 끝까지) 빛난다.
                BandAutoPlay.Step(Session, t, autoLanes);
                for (int i = 0; i < autoLanes.Count; i++)
                {
                    int lane = autoLanes[i];
                    if (lane < 0 || lane >= LaneDown.Length) continue;
                    LaneDown[lane] = true;
                    autoUpAt[lane] = t + 0.1;
                    MarkHit(lane, BandJudge.Perfect, t);
                }
                for (int lane = 0; lane < LaneDown.Length; lane++)
                    if (LaneDown[lane] && t >= autoUpAt[lane] && !Session.IsHoldingLane(lane)) LaneDown[lane] = false;
                Session.Tick(t);
                PlayHits(t);
                if (Session.Finished && t > endTime + tail || t > endTime + tail + 4)
                {
                    if (Practice) FinishPractice();
                    else Finish();
                }
                return;
            }
            // 한 프레임에 누르고 뗀 키를 모두 판정한다(화음을 같은 프레임에 누르면 예전엔 키 하나만 읽혀 나머지가 놓침이 됐다).
            int downMask = PlayInput.RhythmPressedMask(KeyCount);
            int upMask = PlayInput.RhythmReleasedMask(KeyCount);
            int heldMask = 0; // 이번 프레임 전부터 눌려 있던 키
            for (int lane = 0; lane < Columns.Length && lane < LaneDown.Length; lane++)
                if (LaneDown[lane]) heldMask |= 1 << Columns[lane];
            ReleaseKeys(RhythmKeyMask.ReleaseBeforePress(upMask, heldMask), t);
            bool emptyPressed = false; // 칠 노트가 없는 길을 눌렀다
            for (int key = RhythmKeyMask.Next(downMask, 0); key >= 0; key = RhythmKeyMask.Next(downMask, key + 1))
            {
                int lane = Array.IndexOf(Columns, key);
                if (lane < 0) continue;
                LaneDown[lane] = true;
                if (t < pressFrom) continue; // 이어 하기 전에 들려주는 부분: 칠 노트가 아직 없다
                var j = Session.Press(lane, t);
                if (j == BandJudge.Miss) emptyPressed = true;
                else if (j != BandJudge.None) MarkHit(lane, j, t);
                timingLog.Add(BandTimingKind.Press, t, lane, j, Session.NearestNoteTime(lane, t), Session.NearestNoteTime(-1, t));
            }
            if (emptyPressed) PlayMissSound(); // 한 프레임에 여러 키를 헛눌러도 소리는 한 번
            ReleaseKeys(RhythmKeyMask.ReleaseAfterPress(upMask, heldMask), t);
            Session.Tick(t);
            PlayHits(t);

            if (Session.Failed || (Session.Finished && t > endTime + tail) || t > endTime + tail + 4)
            {
                if (Practice) FinishPractice();
                else Finish();
            }
        }

        /// <summary>뗀 키마다 길 불빛을 끄고 홀드 꼬리를 판정한다.</summary>
        private void ReleaseKeys(int mask, double t)
        {
            for (int key = RhythmKeyMask.Next(mask, 0); key >= 0; key = RhythmKeyMask.Next(mask, key + 1))
            {
                int lane = Array.IndexOf(Columns, key);
                if (lane < 0) continue;
                LaneDown[lane] = false;
                var j = Session.Release(lane, t);
                if (j == BandJudge.HoldDone) MarkHit(lane, j, t);
                if (j != BandJudge.None) timingLog.Add(BandTimingKind.Release, t, lane, j, double.NaN, double.NaN);
            }
        }

        private void MarkHit(int lane, BandJudge j, double t)
        {
            if (lane < 0 || lane >= LaneHitTime.Length) return;
            LaneHitTime[lane] = t;
            LaneHitJudge[lane] = j;
        }

        /// <summary>맞힌 노트의 음을 그 음의 박 자리에 울리고(이미 지났으면 지금), 일찍 뗀 홀드의 긴 음은 줄인다.</summary>
        private void PlayHits(double t)
        {
            if (score != null) { UpdateStems(); return; }
            if (Session.MissedSources.Count > 0 || Session.BrokenHolds.Count > 0) PlayMissSound();
            LogMisses();
            Session.MissedSources.Clear(); // 조합식 곡은 놓친 목록을 소리로만 쓴다(쌓이지 않게 비운다)
            var hits = Session.HitSources;
            double soundNow = CalmSound.JudgeNow + CalmSound.InputOffsetSeconds;
            for (int i = 0; i < hits.Count; i++)
            {
                var n = arranged[hits[i]];
                double at = startClock + n.Step * stepSec; // 소리 시계로 그 음의 박 자리
                double when = BandHitSound.When(at, soundNow + 0.005);
                double dsp = when > soundNow + 0.005 ? CalmSound.ToDsp(when) : AudioSettings.dspTime + 0.005;
                float vol = Mathf.Clamp01(Mathf.Max(n.Velocity * hitGain, hitMinVolume));
                int handle = AudioService.ScheduleNote(n.Tone, n.Midi, dsp, vol, BandHitSound.Length(n.Length * stepSec, at, soundNow));
                holdHandles[hits[i]] = handle;
                if (n.Seat >= 0 && n.Seat < SeatLastSound.Length) SeatLastSound[n.Seat] = t;
            }
            hits.Clear();
            var broken = Session.BrokenHolds;
            for (int i = 0; i < broken.Count; i++)
            {
                int h = holdHandles[broken[i]];
                if (h >= 0) AudioService.ReleaseNote(h);
            }
            broken.Clear();
        }

        /// <summary>
        /// 완성곡: 놓친 파트의 갈래를 줄이고, 그 파트를 다시 맞히면 되돌린다(리듬 게임에서 흔한 방식: 틀리면 그 악기가 빠진다).
        /// 녹음 곡은 줄이지 않고 놓침 소리만 낸다(BandScore.DucksOnMiss).
        /// 맞힌 음은 갈래가 이미 제 박에 내므로 따로 울리지 않는다.
        /// </summary>
        private void UpdateStems()
        {
            var missed = Session.MissedSources;
            if (missed.Count > 0 || Session.BrokenHolds.Count > 0) PlayMissSound();
            LogMisses();
            for (int i = 0; i < missed.Count && score.DucksOnMiss; i++)
            {
                int p = score.StemIndex((int)arranged[missed[i]].Part);
                if (stemDucked[p] || practiceFaded) continue;
                stemDucked[p] = true;
                AudioService.SetBandStemVolume(p, stemVolume * stemMissLevel);
            }
            missed.Clear();
            var broken = Session.BrokenHolds;
            for (int i = 0; i < broken.Count; i++) CutRing(arranged[broken[i]].Step);
            for (int i = 0; i < broken.Count && score.DucksOnMiss; i++)
            {
                int p = score.StemIndex((int)arranged[broken[i]].Part);
                if (stemDucked[p] || practiceFaded) continue;
                stemDucked[p] = true;
                AudioService.SetBandStemVolume(p, stemVolume * stemMissLevel);
            }
            broken.Clear();
            var hits = Session.HitSources;
            double soundNow = CalmSound.JudgeNow + CalmSound.InputOffsetSeconds;
            double lastTapStep = -1;
            for (int i = 0; i < hits.Count; i++)
            {
                var n = arranged[hits[i]];
                if (n.Seat >= 0 && n.Seat < SeatLastSound.Length) SeatLastSound[n.Seat] = SongTime;
                // 손맛 소리: 그 노트의 박 자리에 짧은 "탁"(완벽이면 작은 반짝임). 한 칸에 여러 노트(화음)여도 한 번만.
                if (n.Step != lastTapStep)
                {
                    lastTapStep = n.Step;
                    double at = startClock + n.Step * stepSec;
                    PlayNoteHit(n.Step, at, soundNow, Session.LastJudge, 1f);
                }
                int p = score.StemIndex((int)n.Part);
                if (!stemDucked[p] || practiceFaded) continue;
                stemDucked[p] = false;
                AudioService.SetBandStemVolume(p, stemVolume);
            }
            hits.Clear();
            RollHolds(soundNow);
        }

        /// <summary>노래에 맞춘 타격음(BandHitVoice)을 at(소리 시계)에 울린다. 이미 지났으면 바로. 옵션에서 껐으면 내지 않는다.</summary>
        private void PlayNoteHit(double step, double at, double soundNow, BandJudge judge, float level)
        {
            float optionGain = BrambleSong.Settings.GameSettings.NoteHitGain;
            if (optionGain <= 0) return;
            var hit = BandHitVoice.At(songId, step, judge);
            double when = BandHitSound.When(at, soundNow + 0.005);
            double dsp = when > soundNow + 0.005 ? CalmSound.ToDsp(when) : AudioSettings.dspTime + 0.005;
            float volume = hit.Volume * level * hitTapVolume * optionGain;
            if (!hit.Rings)
            {
                AudioService.ScheduleNoteHit(hit.Key, dsp, volume);
                return;
            }
            bool holds;
            double ring = BandHitVoice.RingSeconds(Session.Notes, step, stepSec, out holds);
            int handle = AudioService.ScheduleNoteRing(hit.Key, dsp, volume, hit.Pitch, ring, BandHitVoice.RingFadeSeconds);
            if (!holds) return;
            ringStep[nextRing] = step;
            ringHandle[nextRing] = handle;
            nextRing = (nextRing + 1) % ringHandle.Length;
        }

        /// <summary>긴 노트를 일찍 놓치면 울리던 소리도 곧 멈춘다.</summary>
        private void CutRing(double step)
        {
            for (int i = 0; i < ringHandle.Length; i++)
            {
                if (ringHandle[i] < 0 || System.Math.Abs(ringStep[i] - step) > 1e-6) continue;
                AudioService.CutNoteRing(ringHandle[i], BandHitVoice.RingCutSeconds);
                ringHandle[i] = -1;
            }
        }

        /// <summary>긴 노트를 누르는 동안 그 노트의 북을 여리게 굴린다. 울리는 악기는 다시 치지 않는다.</summary>
        private void RollHolds(double soundNow)
        {
            var style = BandHitVoice.HoldStyleOf(songId);
            for (int lane = 0; lane < KeyCount && lane < LaneDown.Length; lane++)
            {
                int note;
                double at;
                float level;
                while (holdRoll.Next(Session, style, lane, soundNow - startClock, out note, out at, out level))
                {
                    double step = Session.Notes[note].Step;
                    if (!BandHitVoice.At(songId, step, BandJudge.Perfect).Rings) PlayNoteHit(step, startClock + at, soundNow, BandJudge.Perfect, level);
                }
            }
        }

        private double nextMissSound;
        [SerializeField, Tooltip("놓침 소리를 다시 내기까지 두는 최소 간격(초)")] private float missSoundGap = 0.09f;

        /// <summary>놓침 소리: 놓친 것을 안 순간(판정 폭이 지난 때) 바로 작게 낸다. 박 자리를 이미 지났으므로 기다리지 않는다.</summary>
        private void PlayMissSound()
        {
            if (missVolume <= 0 || AudioSettings.dspTime < nextMissSound) return;
            nextMissSound = AudioSettings.dspTime + missSoundGap; // 막 누르면 놓침 소리가 쌓여 노래와 타격음 자리를 빼앗지 않게
            AudioService.ScheduleSfx(SoundKeys.BandMiss, AudioSettings.dspTime + 0.005, missVolume);
        }

        /// <summary>놓친 노트를 기록에 남긴다(노트 시각만, 길은 모름 = −1).</summary>
        private void LogMisses()
        {
            var missed = Session.MissedSources;
            for (int i = 0; i < missed.Count; i++)
            {
                double nt = arranged[missed[i]].Step * stepSec;
                timingLog.Add(BandTimingKind.Miss, SongTime, -1, BandJudge.Miss, nt, nt);
            }
        }

        /// <summary>한 판 기록을 파일로 쓰고, 결과창에 보여 줄 누른 때 요약(TimingNotes)을 만든다.</summary>
        private void SaveTimingLog()
        {
            SuggestedOffsetMs = null;
            HasTimingNote = false;
            if (timingLog.Entries.Count == 0) return;
            LastLogPath = BandTimingLogFile.Write(timingLog);
            if (AutoPlay) return;
            var sum = timingLog.Summarize();
            if (sum.Count < 4) return;
            int med = (int)Math.Round(sum.MedianMs);
            string medText = med > 0 ? "+" + med : med.ToString();
            TimingNotes.Add(VillageText.Format("band.result.timing", "누른 때 {0}ms · 흔들림 ±{1}ms", medText, (int)Math.Round(sum.SpreadMs)));
            // 추천 줄: 치우친 만큼(약 Nms)과 "지금 값 → 새 값"을 같이 보여 준다. 새 값만 적으면 누른 때(-24)와 동떨어진 숫자(-150)로 보였다.
            // 결과로 소리 지연 보정을 추천하는 것은 꺼 두었다(BandTimingLog.OffsetAdviceEnabled 주석: 화면 보고 치면 추천이 끝값까지 밀린다).
            var advice = BandTimingLog.OffsetAdviceEnabled ? BandTimingLog.Advise(sum, BrambleSong.Settings.GameSettings.AudioOffsetMs) : null;
            if (advice.HasValue)
            {
                var a = advice.Value;
                string dir = a.Late ? VillageText.Get("band.result.late", "늦게") : VillageText.Get("band.result.early", "일찍");
                if (a.AtLimit)
                {
                    TimingNotes.Add(VillageText.Format("band.result.timing_hint_limit", "늘 {0} 눌렀어요(약 {1}ms). 소리 지연 보정이 이미 끝값({2}ms)이에요",
                        dir, Math.Abs(a.Shift), Signed(a.Current)));
                }
                else
                {
                    SuggestedOffsetMs = a.Next;
                    TimingNotes.Add(VillageText.Format("band.result.timing_hint2", "늘 {0} 눌렀어요(약 {1}ms). 소리 지연 보정 {2} → {3}ms 추천",
                        dir, Math.Abs(a.Shift), Signed(a.Current), Signed(a.Next)));
                }
            }
            // 처음 누른 때 줄을 본 판: "누른 때·흔들림" 뜻을 알려 주는 도움말 카드(한 번). 결과 창이 다 열린 뒤 BandResultWindow가 알린다.
            HasTimingNote = true;
        }

        private void ClearResultNotes()
        {
            ResultNotes.Clear();
            TimingNotes.Clear();
            NewSongs.Clear();
            RewardEnergy = 0;
        }

        private static string Signed(int ms)
        {
            return ms > 0 ? "+" + ms : ms.ToString();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // 창이 뒤로 가면 Update가 멈출 수 있어 그 자리에서 바로 멈춘다. 늦으면 돌아왔을 때 곡 시각이 건너뛴다.
            if (!hasFocus && State == Phase.Playing && !Paused) Pause(BandPause.OpensMenu(BrambleSong.UI.PauseService.Reasons, AllowedPause));
        }

        /// <summary>화면의 "Esc 메뉴"를 마우스로 눌렀다.</summary>
        public void RequestMenu()
        {
            if (State == Phase.Playing && !Paused) menuRequested = true;
        }

        /// <summary>공연을 그 자리에 세운다. openMenu면 멈춤 메뉴를 띄운다.</summary>
        private void Pause(bool openMenu)
        {
            pausedAt = SongTime;
            Paused = true;
            menuRequested = false;
            HushSound();
            for (int i = 0; i < LaneDown.Length; i++) LaneDown[i] = false;
            if (!openMenu) return;
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui == null) { Interrupt(); return; }
            pauseMenu = new BrambleSong.UI.BandPauseScreen(this);
            ui.Push(pauseMenu);
        }

        /// <summary>멈춤 메뉴가 닫혔다(메뉴가 부른다). 처음부터·나가기를 고르지 않았으면 다음 Update가 이어 한다.</summary>
        public void OnPauseMenuClosed() { pauseMenu = null; }

        /// <summary>
        /// 멈춘 곳부터 잇는다: 조금 앞의 박으로 돌아가 4박을 세고, 노래를 들려주며 들어간다(BandResume).
        /// 옵션은 여기서 다시 읽는다: 노트 속도는 아래에서, 소리 지연 보정은 새로 정하는 시작 시각에, 나머지(타격음·배경·자막)는 그릴 때·울릴 때마다.
        /// </summary>
        private void Resume()
        {
            Paused = false;
            ApproachSeconds = BandNoteSpeed.ApproachSeconds(ctx.Save.BandNoteSpeed);
            timingLog.AudioOffsetMs = BrambleSong.Settings.GameSettings.AudioOffsetMs;
            Session.RewindHolds();
            double open = Session.NextOpenTime;
            var start = BandResume.StartFor(Song, score, Math.Min(pausedAt, endTime), open, ApproachSeconds);
            StartTime = start.Seconds;
            CountBeatSeconds = start.BeatSeconds;
            soundFrom = start.SoundFrom;
            pressFrom = open - BandPlaySession.GoodWindow;
            // 이미 판정이 끝난 노트의 음은 다시 들려주는 동안 반주가 대신 울린다(조합식 곡. 완성곡은 노래에 들어 있다).
            for (int i = 0; i < Session.Notes.Count; i++)
                if (Session.IsDone(i)) owned[Session.Notes[i].Source] = false;
            nextSchedule = 0;
            while (nextSchedule < arranged.Count && arranged[nextSchedule].Step * stepSec < StartTime - 1e-9) nextSchedule++;
            nextLight = nextSchedule;
            practiceFaded = false;
            // 화면 효과가 읽는 시각은 비운다: 곡 시각이 뒤로 가서 지난 효과가 "앞으로 올 일"이 된다.
            for (int i = 0; i < SeatLastSound.Length; i++) SeatLastSound[i] = -100;
            for (int i = 0; i < LaneHitTime.Length; i++) { LaneHitTime[i] = -100; LaneHitJudge[i] = BandJudge.None; }
            for (int i = 0; i < autoUpAt.Length; i++) autoUpAt[i] = 0;
            for (int i = 0; i < ringHandle.Length; i++) ringHandle[i] = -1;
            for (int i = 0; i < holdHandles.Length; i++) holdHandles[i] = -1;
            holdRoll.Reset();
            waitingForSong = true; // 다음 Update에서 시작한다: 일시정지에 멈췄던 소리 시계가 다시 흐른 뒤에 시각을 정한다
            HoldClock();
        }

        /// <summary>울리는 소리와 예약한 소리를 모두 멈춘다. 곡은 메모리에 남겨 바로 이을 수 있게 한다.</summary>
        private static void HushSound()
        {
            AudioService.StopPhrases();
            AudioService.StopScheduledSfx();
            AudioService.HushBandStems();
        }

        /// <summary>지금 노트 속도(%)와 바꾸기(멈춤 메뉴). 이어 할 때 적용된다.</summary>
        public int NoteSpeed { get { return BandNoteSpeed.Clamp(ctx.Save.BandNoteSpeed); } }

        public bool StepNoteSpeed(int direction)
        {
            int next = BandNoteSpeed.Next(NoteSpeed, direction);
            if (next == NoteSpeed) return false;
            ctx.Save.BandNoteSpeed = next;
            if (!BossMode) ctx.Commit(); // 서식지에서는 나들이 도중 상태를 저장하지 않는다(나들이가 끝날 때 함께 저장된다)
            return true;
        }

        /// <summary>멈춤 메뉴의 "처음부터 다시".</summary>
        public void RestartFromMenu()
        {
            if (State != Phase.Playing) return;
            if (!BossMode)
            {
                if (!StartRun(songId, Difficulty, Modifiers)) Close();
                return;
            }
            State = Phase.Idle;
            BossMode = false;
            Paused = false;
            if (BossRestart != null) BossRestart();
            if (State == Phase.Playing) return;
            StopSound(true); // 다시 시작하지 못했으면 그만둔 것과 같게
            if (BossStopped != null) BossStopped();
        }

        /// <summary>멈춤 메뉴의 "나가기". 결과 창 없이 바로 돌아간다(기록과 보상은 없다).</summary>
        public void LeaveFromMenu()
        {
            if (State != Phase.Playing) return;
            Interrupt();
            if (State == Phase.Results) Close();
        }

        private void Interrupt()
        {
            Paused = false;
            Interrupted = true;
            StopSound(true);
            if (BossMode)
            {
                // 보스 판: 결과창 없이 서식지로 돌려준다(서식지가 "2단계 다시 시작" 화면을 띄운다).
                State = Phase.Idle;
                BossMode = false;
                if (BossStopped != null) BossStopped();
                return;
            }
            State = Phase.Results;
            ClearResultNotes();
            ResultNotes.Add(Practice ? VillageText.Get("band.practice.stopped", "연습을 멈췄어요")
                : VillageText.Get("band.result.stopped", "공연을 멈췄어요. 기록과 보상은 없어요"));
            SaveTimingLog();
        }

        /// <summary>연습 끝: 반복이면 바로 다시, 아니면 결과창(기록·보상 없음).</summary>
        private void FinishPractice()
        {
            AudioService.StopBandStems(); // 연습 구간은 곡 중간에서 끝나므로 갈래를 바로 멈춘다
            if (practiceLoop && !Session.Failed)
            {
                // 반복: 집중(BeginCalmFocus)은 그대로 둔 채 남은 음만 멈춘다. EndCalmFocus를 부르면 연습 전 마을 곡 기억이
                // 지워져, 연습을 마친 뒤 마을 음악이 돌아오지 않는다.
                AudioService.StopPhrases();
                AudioService.StopBandStems();
                if (timingLog.Entries.Count > 0) LastLogPath = BandTimingLogFile.Write(timingLog); // 반복마다 한 파일
                if (StartRun(songId, Difficulty, Modifiers)) return;
            }
            if (Session.Failed) StopSound(true);
            else AudioService.EndCalmFocus();
            Result = new BandResult
            {
                Song = songId, Difficulty = Difficulty, Score = Session.Score, Rank = Session.Rank, MaxCombo = Session.MaxCombo,
                FullCombo = Session.FullCombo, AllPerfect = Session.AllPerfect, Failed = Session.Failed, Modifiers = Modifiers, Short = ShortSong,
            };
            NewBest = false;
            WeeklyDone = false;
            ClearResultNotes();
            ResultNotes.Add(VillageText.Get("band.practice.result", "연습이라 기록과 보상은 없어요"));
            SaveTimingLog();
            State = Phase.Results;
        }

        /// <summary>금빛 알 결과 줄. 부화장이 없으면 알은 깨지 않고 기다리므로 그렇게 알린다(DayFlow.CanHatch).</summary>
        private static string GoldenEggNote(SaveData save, string species)
        {
            return DayFlow.CanHatch(save)
                ? VillageText.Format("band.result.golden_egg", "금빛 기운 알을 받았어요: {0} (내일 아침에 깨요)", VillageText.MonsterName(species))
                : VillageText.Format("band.result.golden_egg_wait", "금빛 기운 알을 받았어요: {0} (부화장을 지으면 깨요)", VillageText.MonsterName(species));
        }

        private void Finish()
        {
            if (BossMode)
            {
                // 보스 판: 기록·보상·결과창 없이 끝을 서식지에 알린다(이기고 짐은 기세 점수로 서식지가 정한다).
                bool failed = Session.Failed;
                if (failed) StopSound(true);
                else AudioService.EndCalmFocus();
                SaveTimingLog();
                State = Phase.Idle;
                BossMode = false;
                if (BossFinished != null) BossFinished(failed);
                return;
            }
            var save = ctx.Save;
            if (Session.Failed) StopSound(true);
            else
            {
                if (ShortSong) AudioService.StopBandStems(); // 소리는 다 줄었지만 녹음은 뒤에서 계속 흐르고 있다
                AudioService.EndCalmFocus();
            }
            var r = new BandResult
            {
                Song = songId, Difficulty = Difficulty, Score = Session.Score, Rank = Session.Rank, MaxCombo = Session.MaxCombo,
                FullCombo = Session.FullCombo, AllPerfect = Session.AllPerfect, Failed = Session.Failed, Modifiers = Modifiers, Short = ShortSong,
            };
            Result = r;
            NewBest = BandRecords.Submit(save, r);
            if (!r.Failed) Board.Submit(save, r);
            ClearResultNotes();
            WeeklyDone = false;
            if (!r.Failed && !BandRules.PlayedToday(save))
            {
                double mult = BandRecords.RewardMultiplier(r.Rank, Difficulty, Modifiers);
                int coins, ups;
                var tmpMembers = new List<MonsterInstance>();
                // 이번 공연으로 새로 열린 곡을 알리려고, 공연 전에 잠겨 있던 곡을 적어 둔다(궁합 발견 = 새 곡, BandSongUnlocks).
                var lockedBefore = new List<BandSongId>();
                foreach (var id in BandSongBook.Order) if (!BandSongBook.IsUnlocked(save, id)) lockedBefore.Add(id);
                int specialBefore = save.FoundSpecialCombos != null ? save.FoundSpecialCombos.Count : 0;
                if (BandRules.Perform(save, songId, new SeededRandom(save.Day * 4517 + 29), tmpMembers, Combos, newCombos, mult, out coins, out ups) == ConcertResult.Played)
                {
                    RewardGiven = true;
                    RewardCoins = coins;
                    // 같은 종류는 한 줄로 모은다: 하나씩 늘어놓으면 한꺼번에 많이 얻은 날 창이 넘친다(공연 결과 창 지적).
                    foreach (var id in lockedBefore) if (BandSongBook.IsUnlocked(save, id)) NewSongs.Add(id);
                    var comboNames = new List<string>();
                    foreach (var c in newCombos) comboNames.Add(StagePanel.ComboName(c));
                    if (comboNames.Count == 1) ResultNotes.Add(VillageText.Format("band.toast.new_combo", "새 합주 보너스를 찾았어요: {0}", comboNames[0]));
                    else if (comboNames.Count > 1) ResultNotes.Add(VillageText.Format("band.result.new_combos", "새 합주 보너스 {0}개: {1}", comboNames.Count, string.Join(", ", comboNames.ToArray())));
                    // 특별 궁합은 Perform이 저장 끝에 덧붙이므로, 늘어난 만큼이 이번에 처음 이룬 것이다.
                    var specialNames = new List<string>();
                    for (int k = specialBefore; save.FoundSpecialCombos != null && k < save.FoundSpecialCombos.Count; k++)
                        foreach (var sp in BandSongUnlocks.Special)
                            if (sp.Id == save.FoundSpecialCombos[k]) specialNames.Add(VillageText.Get(sp.NameKey, sp.NameKey));
                    if (specialNames.Count > 0) ResultNotes.Add(VillageText.Format("band.toast.new_special", "특별 합주 보너스를 이뤘어요: {0}", string.Join(", ", specialNames.ToArray())));
                    // 목장 일: 공연은 점수에 따라 노래 기운 +3~6, 목장 라비가 바로 그 힘으로 일한다.
                    RewardEnergy = RanchWorkRules.GainEnergy(save, RanchWorkRules.ConcertEnergy(r.Score / (float)BandPlaySession.MaxScore));
                    if (RewardEnergy > 0) RanchWorkRules.Run(save);
                    if (ups > 0) ResultNotes.Add(VillageText.Format("band.toast.levelup", "라비 {0}마리가 레벨이 올랐어요", ups));
                    // 챌린지를 켜고 S 이상이면 금빛 기운 알을 얻을 수 있다(BandModifiers.GoldenEggChance).
                    GoldenEggSpecies = BandModifiers.RollGoldenEgg(save, Members, Modifiers, r.Rank, new SeededRandom(save.Day * 7349 + r.Score));
                    if (GoldenEggSpecies != null)
                        ResultNotes.Add(GoldenEggNote(save, GoldenEggSpecies));
                }
            }
            else if (r.Failed) ResultNotes.Add(VillageText.Get("band.result.failed", "놓쳐서 공연이 멈췄어요. 보상은 다음에"));
            else ResultNotes.Add(VillageText.Get("band.result.no_reward", "오늘 보상은 이미 받았어요. 기록만 남아요"));
            // 주간 의뢰는 하루 보상과 따로 본다(오늘 보상을 받은 뒤에도 의뢰 도전은 할 수 있게). 주에 한 번만 준다.
            int weeklyCoins;
            string weeklyEgg;
            if (BandWeeklyRules.TryComplete(save, r, Members, Combos, new SeededRandom(save.Day * 6151 + r.Score), out weeklyCoins, out weeklyEgg))
            {
                WeeklyDone = true;
                ResultNotes.Add(VillageText.Format("band.weekly.done", "이번 주 공연 의뢰 성공! +{0}멜, 송곳니 +{1}", weeklyCoins, BandWeeklyRules.FangReward));
                if (weeklyEgg != null)
                    ResultNotes.Add(GoldenEggNote(save, weeklyEgg));
            }
            SaveTimingLog();
            ctx.Commit();
            AudioService.PlaySfx(r.Failed ? SoundKeys.UiError : SoundKeys.Coin);
            State = Phase.Results;
        }

        /// <summary>결과 창이 아직 나타나는 중인지(화면 쪽 BandConcertHud가 채운다). 그동안 다시 하기 키는 연출 건너뛰기로 쓴다.</summary>
        public Func<bool> ResultAnimating;
        public Action SkipResultAnimation;

        // 도움말 카드(결과 창 위에 뜬다)가 마지막으로 열려 있던 프레임. 카드를 닫는 키가 같은 프레임에 "다시 하기"로 읽히지 않게 한다.
        private int tutorialCardFrame = -10;

        private void UpdateResults()
        {
            if (BrambleSong.UI.PauseService.Has(PauseReason.Tutorial)) { tutorialCardFrame = Time.frameCount; return; }
            if (Time.frameCount - tutorialCardFrame <= 1) return;
            if (PlayInput.Back) Close();
            else if ((PlayInput.Interact || PlayInput.Confirm) && ResultAnimating != null && ResultAnimating())
            {
                if (SkipResultAnimation != null) SkipResultAnimation();
            }
            else if (PlayInput.Interact || PlayInput.Confirm) Retry();
        }

        /// <summary>같은 곡·난이도로 다시(결과창 버튼).</summary>
        /// <summary>결과창 "소리 지연 보정 적용": 추천 값을 옵션에 저장한다. 다음 판부터 판정 시계가 그만큼 옮겨진다.</summary>
        public void ApplySuggestedOffset()
        {
            if (!SuggestedOffsetMs.HasValue) return;
            BrambleSong.Settings.GameSettings.Data.AudioOffsetMs = SuggestedOffsetMs.Value;
            BrambleSong.Settings.GameSettings.Commit();
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            TimingNotes.Add(VillageText.Format("band.result.offset_applied", "소리 지연 보정을 {0}ms로 바꿨어요", SuggestedOffsetMs.Value > 0 ? "+" + SuggestedOffsetMs.Value : SuggestedOffsetMs.Value.ToString()));
            SuggestedOffsetMs = null;
        }

        public void Retry()
        {
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            if (!StartRun(songId, Difficulty, Modifiers)) Close(); // 연습이면 같은 구간으로
        }

        /// <summary>결과창을 닫고 무대로.</summary>
        public void Close()
        {
            if (State == Phase.Playing) StopSound(true);
            Paused = false;
            State = Phase.Idle;
            if (Closed != null) Closed();
        }

        private void StopSound(bool resumeMusic)
        {
            AudioService.StopPhrases();
            AudioService.StopScheduledSfx();
            AudioService.StopBandStems();
            AudioService.EndCalmFocus(resumeMusic);
        }

        private void OnDestroy()
        {
            // 화면을 떠날 때: 공연 중이었으면 소리만 멈추고 배경음악은 다음 화면에 맡긴다.
            if (State == Phase.Playing)
            {
                State = Phase.Idle;
                AudioService.StopPhrases();
                AudioService.StopBandStems();
                AudioService.EndCalmFocus(false);
            }
        }
    }
}
