// 역할: 노래 테스트(시험용). 타이틀 메뉴에서 열고, 라비 그림 카드에서 이름·사는 곳·기분으로 찾아 그 달래기 곡을 실제 달래기 창 그대로 연주해 본다.
//       우두머리 네 종은 우두머리전(1단계 몸짓 대답 → 2단계 공연)으로도 해 볼 수 있다(BossTestRun).
//       저장·도감·멜·튜토리얼은 건드리지 않는다. 끝나면 등급만 보여 주고 다시 고르는 화면으로 돌아온다.
// 붙이는 곳: 없음 (TitleScreen이 띄운다). 테스터 버전(TesterMode)에만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
#if UNITY_EDITOR || LABI_TESTER
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SongTestScreen : FinderScreen, IBossView
    {
        private static readonly Mood[] AllMoods = { Mood.Anxious, Mood.Curious, Mood.Angry };

        private const int ZoneHeart = ZoneCustom, ZoneMood = ZoneCustom + 1, ZoneGrade = ZoneCustom + 2, ZonePlay = ZoneCustom + 3,
            ZoneOffset = ZoneCustom + 4, ZoneOffsetZero = ZoneCustom + 5, ZoneOffsetTune = ZoneCustom + 6, ZoneBossStart = ZoneCustom + 7;
        private const int TabFavorite = 1, TabRecent = 2, TabBoss = 3;
        private const int OrderDex = 0, OrderName = 1, OrderEasy = 2, Orders = 3;
        private const string FavoriteKey = "test.song.favorites", RecentKey = "test.song.recents";

        // 라비 하나에 카드 한 장. 기분은 오른쪽 칸에서 고른다(곡이 있는 기분만).
        private readonly List<MonsterSpec> specs = new List<MonsterSpec>();
        private readonly List<Mood[]> moods = new List<Mood[]>();
        private int[] moodIndex = new int[0];
        private readonly List<int> shown = new List<int>(); // specs 번호
        private readonly List<string> favorites = new List<string>(), recents = new List<string>();
        private string[] names = new string[0], homes = new string[0];
        private string[][] words = new string[0][];
        private readonly string[] moodLabels = new string[3], gradeLabels = new string[3], gradeKeys = new string[3];
        private string offsetTitle, offsetValue, offsetZero, offsetTune;
        private string moodTitle, gradeTitle, sideInfo, playHelp, lastResult;
        private string keyConfirm;
        private readonly string[] bossStartLabels = new string[3];
        private string bossStartTitle;
        private BossTestStart bossStart = BossTestStart.FirstStage;
        // 해 보는 중인 우두머리전. 보통 테이밍이면 null.
        private BossTestRun bossRun;
        // 악기 단계(1 나무 4키, 2 전자 6키, 3 신시사이저 8키). 왜: 2·3단계 음색·키를 공방 없이 바로 들어 보게(사용자 "테스트 가능하게").
        private int grade = 1;
        private System.Func<Instrument, int> previousGrade;
        private System.Func<Instrument, int> gradeLookup;

        // 연주 중 상태 (ICalmView: CalmHud가 그대로 그린다)
        public CalmSession Session { get; private set; }
        public MonsterSpec CalmSpec { get; private set; }
        public Instrument CalmInstrument { get; private set; }
        /// <summary>실제 테이밍과 같은 키 수(TamingStarRules).</summary>
        public int CalmKeyCount { get { return TamingStarRules.KeysFor(CalmSpec != null ? CalmSpec.Grade : 1, BuildingRules.KeyCountFor(grade)); } }
        public double CalmNow { get { return CalmSound.JudgeNow; } }
        public float Elapsed { get { return Time.unscaledTime; } }
        public int LastLane { get; private set; } = -1;
        public float LastLaneAt { get; private set; } = -10;
        public Judgement LastJudgement { get; private set; }
        public double LastOffset { get; private set; }
        public float LastJudgeAt { get; private set; } = -10;
        public BossDuelState Boss { get { return bossRun != null ? bossRun.Duel : null; } }
        public bool BossConcertPart { get { return bossRun != null && Session == null; } }
        public BandConcert BossConcertRun { get { return bossRun != null ? bossRun.Concert : null; } }
        public bool BossCompanionIsLumi { get { return false; } }
        public HeldInstrument CalmHeldLook()
        {
            string act = HabitatController.ActionOf(CalmInstrument, grade);
            return ShepherdPlayPose.Of(SpriteRegistry.HasFrame(ShepherdArt.Base, act) ? act : HabitatController.ActionOf(CalmInstrument));
        }
        private int scheduledLoops;
        // 실제 달래기(서식지)와 같은 소리 코드: 키 = 가락 토막, 라비 부름 가락, 판정 종, 끝 화음.
        private readonly CalmVoice voice = new CalmVoice();
        // 누른 때·노트 때를 파일로 남긴다(Logs/CalmPlay). 사용자가 들리는 대로 쳐 본 기록으로 박을 맞추려고.
        private readonly CalmTimingRecorder timing = new CalmTimingRecorder();
        private readonly SeededRandom random = new SeededRandom(1234);

        // 끝난 판의 결과 창. 왜: 연주 중에는 편안함·경계 막대를 볼 틈이 없어, 끝나고 목록으로 바로 돌아가면
        // 성공인지 실패인지 알기 힘들었다(사용자 소감). 확인 키를 누를 때까지 화면 가운데에 크게 남긴다.
        private bool resultOpen, resultSuccess;
        private float resultOpenedAt;
        private string resultHeadline, resultSub, resultRank, resultCounts, resultTiming, resultContinue;
        private CalmRank resultRankValue;
        private Mood playMood;
        private readonly GUIContent measure = new GUIContent();
        // 결과 창이 뜬 뒤 이 시간(초) 동안은 키를 받지 않는다. 마지막 연타가 창을 바로 닫지 않게.
        private const float ResultInputDelay = 0.6f;

        protected override bool Resting { get { return Session != null || resultOpen || bossRun != null; } }
        protected override int Count { get { return shown.Count; } }
        protected override int Columns { get { return 5; } }
        protected override int CardHeight { get { return 90; } } // 위에 보정 줄이 있어도 16:9에서 세 줄이 보이게
        protected override int TopHeight { get { return 26; } } // 소리 지연 보정 줄
        protected override int SideWidth { get { return 316; } }
        public override bool DrawsOverPrevious { get { return false; } } // 연주·결과 화면도 이 창이 그린다: 메인 화면이 비치면 안 된다
        protected override int OrderCount { get { return Orders; } }

        public override void OnOpen()
        {
            specs.Clear();
            moods.Clear();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var list = new List<Mood>();
                foreach (var m in AllMoods) if (CalmSongBook.Has(spec.Id, m)) list.Add(m);
                if (list.Count == 0) continue;
                specs.Add(spec);
                moods.Add(list.ToArray());
            }
            moodIndex = new int[specs.Count];
            for (int i = 0; i < specs.Count; i++)
            {
                // 처음에는 그 괴물이 실제 게임에서 시작하는 기분을 고른다.
                int start = System.Array.IndexOf(moods[i], specs[i].StartMood);
                moodIndex[i] = start < 0 ? 0 : start;
            }
            TestMarks.Load(FavoriteKey, favorites);
            TestMarks.Load(RecentKey, recents);
            // 일시정지(타이틀이 깔려 있음) 중에도 달래기 곡과 리듬 키가 돌게 한다. 닫을 때 되돌린다.
            AudioService.SetCalmPlaysWhilePaused(true);
            SetRhythmKeys(true);
            // 시험 화면은 고른 단계 하나로 키 수와 소리(버전)를 함께 바꾼다. 닫을 때 저장 기준(GameRoot)으로 되돌린다.
            previousGrade = AudioService.InstrumentVersion;
            if (gradeLookup == null) gradeLookup = GradeOf;
            AudioService.InstrumentVersion = gradeLookup;
            base.OnOpen();
        }

        public override void OnClose()
        {
            timing.End("stopped"); // 연주 중에 화면을 닫아도 그때까지 기록은 남긴다(끝난 판이면 아무것도 안 한다)
            StopPlaying();
            CloseBoss();
            AudioService.EndCalmFocus(); // 혹시 남은 달래기 상태도 풀어 타이틀 배경음악을 되돌린다
            AudioService.SetCalmPlaysWhilePaused(false);
            SetRhythmKeys(false);
            AudioService.InstrumentVersion = previousGrade;
            CalmHud.CloseScene(this);
            PictureCache.ReleaseAll();
            base.OnClose();
        }

        private int GradeOf(Instrument instrument) { return grade; }

        private static void SetRhythmKeys(bool on)
        {
            // 일시정지 중에는 놀이 조작(Gameplay)이 통째로 꺼져 있다. 리듬 키만 따로 켠다.
            var keys = GameInput.Rhythm;
            if (keys == null) return;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                if (on) keys[i].Enable();
                else if (PauseService.IsPaused) keys[i].Disable();
            }
            SetKey(GameInput.Cheer, on); // 우두머리전: 동료 합주
            SetKey(GameInput.Interact, on); // 우두머리전: 2단계 시작
        }

        private static void SetKey(UnityEngine.InputSystem.InputAction key, bool on)
        {
            if (key == null) return;
            if (on) key.Enable();
            else if (PauseService.IsPaused) key.Disable();
        }

        public override void Refresh()
        {
            Title = Loc.Get("dev.songtest.menu");
            Hint = Loc.Get("find.sing.hint");
            PickLabel = Loc.Get("find.sing.play");
            moodTitle = Loc.Get("find.sing.mood");
            gradeTitle = Loc.Get("dev.songtest.instrument");
            offsetTitle = Loc.Get("options.audio_offset");
            offsetValue = AudioOffsetPick.ValueText(); // 값을 바꾸거나 박자 맞춰 보기를 다녀오면 Refresh가 다시 불린다
            offsetZero = Loc.Get("options.audio_offset.zero");
            offsetTune = Loc.Get("options.audio_offset.test");
            playHelp = Loc.Get("dev.songtest.play_help");
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            TabLabels = new[] { Loc.Get("find.tab.all"), Loc.Get("find.tab.favorite_labi"), Loc.Get("find.tab.recent_song"), Loc.Get("boss.title") };
            bossStartTitle = Loc.Get("dev.songtest.boss");
            bossStartLabels[(int)BossTestStart.FirstStage] = Loc.Get("dev.songtest.boss.first");
            bossStartLabels[(int)BossTestStart.ConcertOnly] = Loc.Get("dev.songtest.boss.concert");
            bossStartLabels[(int)BossTestStart.PlainTaming] = Loc.Get("dev.songtest.boss.plain");
            for (int i = 0; i < gradeLabels.Length; i++)
            {
                gradeLabels[i] = Loc.Get("instrument.grade." + (i + 1));
                gradeKeys[i] = BuildingRules.KeyCountFor(i + 1) + Loc.Get("band.keys");
            }
            names = new string[specs.Count];
            homes = new string[specs.Count];
            words = new string[specs.Count][];
            for (int i = 0; i < specs.Count; i++)
            {
                names[i] = HintText.MonsterName(specs[i].Id);
                homes[i] = LabiPickerScreen.HomeText(specs[i]);
                var w = new List<string> { names[i], homes[i] };
                foreach (var m in moods[i]) w.Add(HintText.MoodName(m));
                words[i] = w.ToArray();
            }
            base.Refresh();
        }

        protected override void Refilter()
        {
            shown.Clear();
            if (TabIndex == TabRecent)
            {
                // 최근 묶음은 마지막에 친 순서 그대로
                foreach (var id in recents)
                    for (int i = 0; i < specs.Count; i++) if (specs[i].Id == id && SongFinderRules.MatchesAny(words[i], Query)) shown.Add(i);
            }
            else
            {
                for (int i = 0; i < specs.Count; i++)
                {
                    if (TabIndex == TabFavorite && !favorites.Contains(specs[i].Id)) continue;
                    if (TabIndex == TabBoss && !BossTestRules.IsBoss(specs[i].Id)) continue;
                    if (SongFinderRules.MatchesAny(words[i], Query)) shown.Add(i);
                }
                if (OrderIndex == OrderName) shown.Sort((a, b) => string.CompareOrdinal(names[a], names[b]));
                else if (OrderIndex == OrderEasy) shown.Sort((a, b) => specs[a].Grade != specs[b].Grade ? specs[a].Grade.CompareTo(specs[b].Grade) : a.CompareTo(b));
            }
            OrderLabel = Loc.Get(OrderIndex == OrderName ? "find.order.name" : OrderIndex == OrderEasy ? "find.order.easy" : "find.order.dex");
            EmptyText = Loc.Get(Query.Length > 0 ? "find.none" : "find.none_group");
        }

        private bool HasLabi { get { return Picked >= 0 && Picked < shown.Count; } }

        private bool pickedBoss; // 고른 라비가 우두머리 종인지

        protected override void OnPickedChanged()
        {
            if (!HasLabi) return;
            int at = shown[Picked];
            for (int i = 0; i < moods[at].Length; i++) moodLabels[i] = HintText.MoodName(moods[at][i]);
            var chart = CalmSongBook.Get(specs[at].Id, moods[at][moodIndex[at]]);
            sideInfo = (homes[at].Length > 0 ? homes[at] + " · " : "") + Mathf.RoundToInt((float)TamingStarRules.BpmFor(specs[at].Grade, chart.Bpm)) + " BPM";
            HabitatId home;
            pickedBoss = BossTestRules.TryHabitat(specs[at].Id, out home);
            if (pickedBoss) sideInfo += " · " + Loc.Get(TrailBossRules.DefenseFor(home) == BossDefense.Thorns ? "boss.defense.thorns.name" : "boss.defense.fog.name");
        }

        protected override void Confirm()
        {
            if (!HasLabi) { UiAudio.Play(UiSfx.Denied); return; }
            int at = shown[Picked];
            UiAudio.Play(UiSfx.Confirm);
            TestMarks.AddRecent(recents, specs[at].Id);
            TestMarks.Save(RecentKey, recents);
            SetTyping(false); // 연주하는 동안 리듬 키가 입력기에서 글자로 조합되지 않게
            AudioService.SetCalmPlaysWhilePaused(true); // 박자 맞춰 보기를 다녀오면 소리 시계 잡아 둔 것이 풀려 있다
            var duel = BossTestRules.Open(specs[at].Id, bossStart);
            if (duel == null) StartPlaying(specs[at], moods[at][moodIndex[at]]);
            else StartBoss(specs[at], moods[at][moodIndex[at]], duel);
        }

        // ---------- 우두머리전 ----------

        private void StartBoss(MonsterSpec spec, Mood mood, BossDuelState duel)
        {
            CloseBoss();
            bossRun = new BossTestRun(this, spec, duel);
            bossRun.Ended = OnBossEnded;
            if (duel.Stage == BossStage.Duel)
            {
                StartPlaying(spec, mood);
                Session.ExtraGainScale = duel.DuelGainScale; // 가시 갑옷이면 절반
                return;
            }
            CalmSpec = spec;
            playMood = mood;
            CalmInstrument = spec.LikedInstrument;
            lastResult = null;
        }

        private void CloseBoss()
        {
            if (bossRun == null) return;
            bossRun.Close();
            bossRun = null;
        }

        /// <summary>1단계를 깼다: 결과 창 대신 2단계를 기다리는 화면으로 넘어간다.</summary>
        private void BossDuelCleared()
        {
            timing.End("success");
            if (!voice.PlayCadence(Session, CalmNow)) UiAudio.Play(UiSfx.Confirm);
            StopPlaying(false);
            CalmHud.CloseScene(this);
            bossRun.Duel.ClearDuel();
        }

        private void OnBossEnded(bool won)
        {
            var s = bossRun.Concert.Session;
            string why = won ? null : Loc.Format("dev.songtest.boss.left", BossTestRules.BrokenPercent(bossRun.Duel));
            UiAudio.Play(won ? UiSfx.Confirm : UiSfx.Denied);
            ShowResult(won, Loc.Get("boss.stage2"), why, s.Perfect, s.Good, s.Miss, s.MaxCombo);
            resultTiming = null;
            CloseBoss();
        }

        private void QuitBoss()
        {
            UiAudio.Play(UiSfx.Back);
            lastResult = Loc.Get("dev.songtest.stopped");
            CloseBoss();
            SetTyping(true);
        }

        protected override void OnZone(int kind, int index)
        {
            switch (kind)
            {
                case ZoneHeart:
                    string id = specs[index].Id;
                    if (!favorites.Remove(id)) favorites.Add(id);
                    TestMarks.Save(FavoriteKey, favorites);
                    UiAudio.Play(UiSfx.Change);
                    if (TabIndex == TabFavorite) Reload();
                    break;
                case ZoneMood:
                    moodIndex[shown[Picked]] = index;
                    UiAudio.Play(UiSfx.Change);
                    OnPickedChanged();
                    break;
                case ZoneGrade:
                    grade = index + 1;
                    UiAudio.Play(UiSfx.Change);
                    break;
                case ZoneBossStart:
                    bossStart = (BossTestStart)index;
                    UiAudio.Play(UiSfx.Change);
                    break;
                case ZonePlay: Confirm(); break;
                case ZoneOffset: UiAudio.Play(AudioOffsetPick.Step(index) ? UiSfx.Move : UiSfx.Denied); break; // index = 방향(-1, 1)
                case ZoneOffsetZero: if (AudioOffsetPick.Zero()) UiAudio.Play(UiSfx.Change); break;
                case ZoneOffsetTune: UiAudio.Play(UiSfx.Confirm); Root.Push(new CalibrationScreen()); break;
            }
        }

        // ---------- 연주 ----------

        private void StartPlaying(MonsterSpec spec, Mood mood)
        {
            CalmSpec = spec;
            playMood = mood;
            CalmInstrument = spec.LikedInstrument;
            lastResult = null;
            // 시험용이라 동료·건물 보너스 없이, 첫 이틀 할인도 없는 날(5일째)로 연다.
            // 방식은 실제 달래기와 같게 고른다. 왜: 예전엔 늘 줄 방식으로 열려 라비 등급별 난이도가 연습에서 안 나왔다(시험 소감).
            var style = GestureRules.Enabled ? CalmStyle.GestureAnswer : CalmStyle.Lanes;
            var boosts = new CalmBoosts { KeyCount = CalmKeyCount };
            CalmVoice.PreloadBeats();
            Session = new CalmSession(spec, CalmNow + 0.1, 5, 0, new AlertModifiers(), random, mood, style, boosts);
            scheduledLoops = 0;
            LastJudgeAt = -10;
            LastLaneAt = -10;
            timing.Begin(Session, spec, CalmInstrument, grade, true);
            // 연주하는 동안 타이틀 배경음악을 끄고 라비 곡만 들리게 한다(작업 규칙 2번).
            // 왜: 빼먹어서 배경음악과 라비 곡이 겹쳐 테마곡이 들리는지도 알 수 없었다(사용자 테스트).
            AudioService.BeginCalmFocus(null);
            voice.Prepare(Session, spec.Id); // BeginCalmFocus 뒤에: 반주 바닥 음량을 여기서 정한다
            ScheduleMusic();
        }

        /// <param name="cutPhrases">그만두기·화면 닫기는 남은 가락 예약도 끊는다. 끝(성공·실패)은 끝 화음이 울리게 두고 반주만 줄인다.</param>
        private void StopPlaying(bool cutPhrases = true)
        {
            if (Session == null) return;
            CalmSound.Current.StopMusic();
            if (cutPhrases) AudioService.StopPhrases();
            AudioService.SetCalmHarmony(false);
            AudioService.EndCalmFocus(); // 끝나면 타이틀 배경음악을 다시 튼다
            Session = null;
        }

        private void ScheduleMusic()
        {
            scheduledLoops = voice.ScheduleLoops(Session, CalmSpec.Id, scheduledLoops);
        }

        public override void Tick()
        {
            AudioOffsetPick.TickMouseHold();
            if (resultOpen)
            {
                // 결과 창: 확인·취소 키나 마우스 클릭으로 닫고 고르는 목록으로 돌아간다.
                if (Elapsed - resultOpenedAt < ResultInputDelay) return;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (GameInput.Confirm.WasPressedThisFrame() || GameInput.Cancel.WasPressedThisFrame()
                    || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    resultOpen = false;
                    SetTyping(true);
                    UiAudio.Play(UiSfx.Back);
                }
                return;
            }
            if (BossConcertPart)
            {
                if (!bossRun.TickConcert(GameInput.Cancel.WasPressedThisFrame(), PlayInput.Interact || GameInput.Confirm.WasPressedThisFrame())) QuitBoss();
                return;
            }
            if (Session == null)
            {
                base.Tick();
                return;
            }
            if (GameInput.Cancel.WasPressedThisFrame())
            {
                UiAudio.Play(UiSfx.Back);
                lastResult = Loc.Get("dev.songtest.stopped");
                timing.End("stopped");
                StopPlaying();
                CloseBoss();
                SetTyping(true);
                return;
            }
            double now = CalmNow;
            var tick = Session.Tick(now);
            ScheduleMusic();
            voice.VoiceCues(Session, CalmInstrument, CalmSpec.LikedInstrument, CalmSpec.Id, now);
            bool gesture = Session.Style == CalmStyle.GestureAnswer;
            if (tick.PhraseEnded && tick.PhraseClean) AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.45f);
            if (bossRun != null)
            {
                if (tick.PhraseEnded) bossRun.Duel.OnPhraseEnd(tick.PhraseClean); // 틀린 마디 다음부터 안개가 옅어진다
                if (PlayInput.Cheer) bossRun.CastInDuel(Session, now);
            }
            if (tick.Misses > 0)
            {
                timing.Missed(tick.Misses, now);
                Judge(Judgement.Miss, 0);
                voice.JudgeSound(Session, Judgement.Miss, now, gesture);
            }
            if (tick.Failed || Session.IsFailed) { Finish(false); return; }
            // 대답 마디를 다 맞힌 덤으로 편안함이 다 차면 키를 누르지 않아도 여기서 끝난다.
            if (tick.Completed) { Finish(true); return; }
            if (tick.HoldDone) Judge(Judgement.HoldDone, 0);

            // 길게 누르는 몸짓: 키를 떼면 끝까지 이었는지 본다(서식지 달래기와 같은 순서).
            // 한 프레임에 뗀 키를 모두 본다(동시 입력 버그: 다른 키와 같이 떼면 홀드 키 뗌이 사라졌다).
            int releasedMask = Session.Holding != null ? PlayInput.RhythmReleasedMask(Session.KeyCount) : 0;
            for (int released = RhythmKeyMask.Next(releasedMask, 0); released >= 0; released = RhythmKeyMask.Next(releasedMask, released + 1))
            {
                if (Session.Holding == null) break;
                {
                    var ro = Session.Release(released, now);
                    timing.Release(Session, released, now, ro.Judgement);
                    if (ro.Judgement == Judgement.HoldBroken) voice.BreakHold(CalmInstrument);
                    if (ro.Judgement != Judgement.Ignored) Judge(ro.Judgement, 0);
                    if (ro.Failed) { Finish(false); return; }
                }
            }

            // 한 프레임에 누른 키를 모두 판정한다(서식지 달래기와 같은 방식, 동시 입력 버그).
            int pressedMask = PlayInput.RhythmPressedMask(gesture ? Session.KeyCount : 4);
            for (int k = RhythmKeyMask.Next(pressedMask, 0); k >= 0; k = RhythmKeyMask.Next(pressedMask, k + 1))
            {
                PressKey(k, now, gesture);
                if (Session == null || Session.IsFailed || Session.IsCompleted) return; // 끝났으면 남은 키는 버린다
            }
        }

        /// <summary>노래 테스트 키 하나를 판정하고 소리를 낸다. 이번 프레임에 눌린 키마다 부른다.</summary>
        private void PressKey(int k, double now, bool gesture)
        {
            LastLane = k;
            LastLaneAt = Elapsed;
            if (!gesture) CalmSound.Current.PlayNote(CalmInstrument, CalmSpec.Id, Session.CurrentMood, k, MoodMelodies.Octave(Session.CurrentMood));
            bool wasHarmony = Session.IsHarmony;
            double holdStartedBefore = Session.LastHoldStartAt;
            var o = Session.Play(k, now);
            timing.Press(Session, k, now, o.Judgement);
            // 몸짓 방식은 키 하나 = 가락 한 토막. 길게 누르는 몸짓을 시작했으면 끝음을 홀드 끝까지 이어 분다.
            if (gesture && voice.HasChords)
            {
                bool holdStarted = Session.LastHoldStartAt != holdStartedBefore && Session.Holding != null;
                voice.PlayPhrase(Session, CalmInstrument, (PhraseKind)k, now, 1f, true, holdStarted ? Session.Holding.HoldEndAt : 0, CalmVoice.SnapsToBeat(o.Judgement));
            }
            if (o.Judgement != Judgement.Ignored) Judge(o.Judgement, o.Offset);
            if (bossRun != null) bossRun.Duel.OnAnswer(o.Judgement == Judgement.Perfect || o.Judgement == Judgement.Good);
            if (o.Motif) AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.6f);
            if (o.Judgement != Judgement.Interrupt || (Session.Tier != null && Session.Tier.InterruptPenalty > 0))
                voice.JudgeSound(Session, o.Judgement, now, gesture);
            if (wasHarmony != Session.IsHarmony) AudioService.SetCalmHarmony(Session.IsHarmony);
            if (o.Failed) { Finish(false); return; }
            if (o.Completed) Finish(true);
        }

        private void Judge(Judgement j, double offset)
        {
            LastJudgement = j;
            LastOffset = offset;
            LastJudgeAt = Elapsed;
        }

        private void Finish(bool success)
        {
            if (success && bossRun != null) { BossDuelCleared(); return; }
            var s = Session;
            timing.End(success ? "success" : "failed");
            // 끝 소리도 실제 달래기처럼 곡의 음으로(성공 = 끝 화음, 실패 = 내려가는 세 음).
            bool sung = success ? voice.PlayCadence(s, CalmNow) : voice.PlaySigh(s, CalmNow);
            if (!sung) UiAudio.Play(success ? UiSfx.Confirm : UiSfx.Denied);
            OpenResult(success, s);
            // 실패·끝 처리 뒤에는 비워진 상태를 다시 쓰지 않는다(작업 규칙 2번).
            StopPlaying(false);
            CloseBoss();
        }

        /// <summary>결과 창 글을 한 번 만들어 둔다(끝날 때 한 번이라 매 프레임 할당이 아니다).</summary>
        private void OpenResult(bool success, CalmSession s)
        {
            ShowResult(success, bossRun != null ? Loc.Get("boss.stage1") : HintText.MoodName(playMood), success ? null : Loc.Get("dev.songtest.panel_fail_reason"), s.PerfectCount, s.GoodCount, s.MissCount, s.BestCombo);
            var t = timing.LastSummary;
            resultTiming = null;
            if (t != null && t.Count >= 4)
            {
                int ms = (int)System.Math.Round(t.MedianMs);
                string dir = System.Math.Abs(ms) <= CalmTimingLog.TightMs ? Loc.Get("dev.songtest.on_time") : Loc.Get(ms > 0 ? "dev.songtest.late" : "dev.songtest.early");
                resultTiming = Loc.Format("dev.songtest.timing", ms > 0 ? "+" + ms : ms.ToString(), dir, (int)System.Math.Round(t.SpreadMs));
            }
        }

        /// <summary>달래기와 우두머리전 2단계가 같이 쓰는 결과 창. what은 기분이나 단계 이름, why는 진 까닭(이겼으면 null).</summary>
        private void ShowResult(bool success, string what, string why, int perfect, int good, int miss, int combo)
        {
            var rank = CalmGrade.Rank(perfect, good, miss);
            resultOpen = true;
            resultSuccess = success;
            resultOpenedAt = Elapsed;
            resultRankValue = rank;
            resultHeadline = Loc.Get(success ? "dev.songtest.panel_success" : "dev.songtest.panel_failed");
            string who = HintText.MonsterName(CalmSpec.Id) + " · " + what;
            resultSub = why == null ? who : who + " · " + why;
            resultRank = Loc.Format("dev.songtest.panel_rank", rank);
            resultCounts = Loc.Format("dev.songtest.panel_counts", perfect, good, miss, combo);
            resultContinue = Loc.Get("dev.songtest.panel_continue");
            lastResult = HintText.MonsterName(CalmSpec.Id) + " · " + resultHeadline + " · " + resultRank; // 고르는 화면 오른쪽 칸에 남긴다
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (Session != null)
            {
                GladeGui.BackAlone(0.5f);
                var view = GameRoot.Instance != null && GameRoot.Instance.View != null ? GameRoot.Instance.View.ScreenRect : new Rect(0, 0, Screen.width, Screen.height);
                CalmHud.DrawCalmView(this, view, Hud.UiScale);
                // 새 테이밍창은 오른쪽 위에 Esc 안내가 따로 있다(밝은 풍경 위 흐린 글은 안 읽힌다)
                if (!CalmHud.UsesScene(this)) MenuDraw.Text(new UiRect(0, 8, w, 20), playHelp, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
                return;
            }

            if (BossConcertPart)
            {
                // 공연 중에는 아무것도 그리지 않는다: 공연 화면(BandConcertHud)이 그 아래 칸에서 그린다
                if (Boss.Stage != BossStage.ConcertReady) return;
                var view = GameRoot.Instance != null && GameRoot.Instance.View != null ? GameRoot.Instance.View.ScreenRect : new Rect(0, 0, Screen.width, Screen.height);
                Hud.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black); // 16:9가 아닌 창의 여백
                if (BossSceneCast.IsWaitingConcert(this)) BossSceneCast.DrawWaiting(this, view);
                BossDuetHud.DrawReady(this, view, Hud.UiScale, CalmNow);
                return;
            }

            if (resultOpen) { GladeGui.BackAlone(0.72f); DrawResult(w, h); return; }

            DrawFinder();
        }

        protected override void DrawCard(UiRect r, int index, bool picked)
        {
            int at = shown[index];
            GladeGui.Paper(r, picked);
            var pic = GladeGui.Mount(CardPicture(r));
            GladeGui.LabiScene(pic, specs[at].Id, false);
            Line(new UiRect(r.X + 6, r.Bottom - 38, r.W - 12, 16), names[at], UiSkin.Text);
            Line(new UiRect(r.X + 6, r.Bottom - 23, r.W - 12, 16), StarTexts[specs[at].Grade], UiSkin.Accent);
            HeartButton(new UiRect(pic.Right - 21, pic.Y + 3, 18, 18), favorites.Contains(specs[at].Id), ZoneHeart, at);
        }

        private static readonly string[] StarTexts = { "", "★", "★★", "★★★", "★★★★", "★★★★★", "★★★★★★" };

        /// <summary>찾기 칸 아래 한 줄: 소리 지연 보정 ◀ 값 ▶, 0으로 되돌리기, 박자 맞춰 보기. 어느 라비든 같은 값이라 라비 칸이 아니라 목록 위에 둔다.</summary>
        protected override void DrawTop(UiRect r)
        {
            const int arrow = 26, value = 64, gap = 4;
            int button = Mathf.Min(120, (r.W - 2 * arrow - value - 5 * gap) / 3), label = r.W - 2 * arrow - value - 2 * button - 5 * gap;
            GladeGui.Big(new UiRect(r.X, r.Y, label, r.H), offsetTitle, 14, UiSkin.Accent);
            int x = r.X + label + gap;
            var left = new UiRect(x, r.Y, arrow, r.H);
            var right = new UiRect(left.Right + value + 2 * gap, r.Y, arrow, r.H);
            GladeGui.Arrow(left, false);
            Line(new UiRect(left.Right + gap, r.Y, value, r.H), offsetValue, UiSkin.Text);
            GladeGui.Arrow(right, true);
            AddZone(left, ZoneOffset, -1);
            AddZone(right, ZoneOffset, 1);
            x = right.Right + gap;
            bool zero = AudioOffsetPick.IsZero;
            var z = new UiRect(x, r.Y, button, r.H);
            if (zero) GladeGui.ChipOff(z, offsetZero);
            else ZoneButton(z, offsetZero, StageGui.Look.Normal, ZoneOffsetZero);
            ZoneButton(new UiRect(z.Right + gap, r.Y, button, r.H), offsetTune, StageGui.Look.Normal, ZoneOffsetTune);
        }

        private const int BossRowH = GladeGui.HeadH + 3 + 28; // 우두머리 종에만 있는 "어디부터" 줄

        protected override void DrawSide(UiRect r)
        {
            if (!HasLabi) return;
            int at = shown[Picked];
            int x = r.X, w = r.W, y = r.Y, picH = Mathf.Min(230, r.H - 226 - (pickedBoss ? BossRowH : 0));
            var pic = GladeGui.Mount(new UiRect(x, y, w, picH));
            GladeGui.LabiScene(pic, specs[at].Id, true);
            HeartButton(new UiRect(pic.Right - 23, pic.Y + 3, 20, 20), favorites.Contains(specs[at].Id), ZoneHeart, at);
            y += picH + 4;
            int stars = TextWidth(StarTexts[specs[at].Grade]) + 2;
            GladeGui.Big(new UiRect(x, y, w - stars - 6, 26), names[at], 20, UiSkin.Text);
            Line(new UiRect(x + w - stars, y + 2, stars, 22), StarTexts[specs[at].Grade], UiSkin.Accent, TextAnchor.MiddleRight);
            y += 26;
            Line(new UiRect(x, y, w, 16), sideInfo, UiSkin.Dim, TextAnchor.MiddleLeft);
            y += 20;
            if (pickedBoss)
            {
                GladeGui.Head(x, y, w, bossStartTitle);
                y += GladeGui.HeadH + 3;
                int bossW = (w - 8) / 3;
                for (int i = 0; i < bossStartLabels.Length; i++)
                    ZoneButton(new UiRect(x + i * (bossW + 4), y, bossW, 24), bossStartLabels[i], i == (int)bossStart ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneBossStart, i);
                y += 28;
            }
            GladeGui.Head(x, y, w, moodTitle);
            y += GladeGui.HeadH + 3;
            int n = moods[at].Length, bw = (w - 4 * (n - 1)) / n;
            for (int i = 0; i < n; i++)
                ZoneButton(new UiRect(x + i * (bw + 4), y, bw, 24), moodLabels[i], i == moodIndex[at] ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneMood, i);
            y += 28;
            GladeGui.Head(x, y, w, gradeTitle);
            y += GladeGui.HeadH + 3;
            bw = (w - 8) / 3;
            for (int i = 0; i < gradeLabels.Length; i++)
            {
                // 두 줄: 이름과 키 수를 한 줄에 쓰면 일본어 "신시사이저"가 너무 작아진다
                var c = new UiRect(x + i * (bw + 4), y, bw, 36);
                GladeGui.Chip(c, null, i == grade - 1);
                // 키 수가 악기를 따르지 않으면(4키 고정) 소리만 고르는 칸이라 이름만 적는다.
                bool keysToo = TamingStarRules.KeysFollowInstrument;
                Line(new UiRect(c.X + 4, c.Y + (keysToo ? 2 : 10), c.W - 8, 16), gradeLabels[i], UiSkin.Text);
                if (keysToo) Line(new UiRect(c.X + 4, c.Y + 18, c.W - 8, 15), gradeKeys[i], UiSkin.Accent);
                AddZone(c, ZoneGrade, i);
            }
            y += 38;
            var go = new UiRect(x, r.Bottom - 40, w, 40);
            if (lastResult != null) Line(new UiRect(x, y, w, 16), lastResult, UiSkin.Text);
            GoButton(go, PickLabel, true, ZonePlay);
        }

        /// <summary>
        /// 끝난 판 결과 창: 맨 위에 "달래기 성공!/실패"를 크게, 그 아래 라비·기분, 등급, 판정 수, 누른 때.
        /// 창 너비는 가장 긴 줄에 맞춘다(언어마다 길이가 달라 고정 너비면 잘린다, 작업 규칙 10번 UI).
        /// </summary>
        private void DrawResult(int w, int h)
        {
            var big = MenuDraw.Style(4, TextAnchor.MiddleCenter);
            var mid = MenuDraw.Style(2, TextAnchor.MiddleCenter);
            var small = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float scale = MenuDraw.Scale;
            int need = Mathf.Max(LineW(big, resultHeadline, scale), LineW(small, resultSub, scale));
            need = Mathf.Max(need, LineW(small, resultCounts, scale));
            if (resultTiming != null) need = Mathf.Max(need, LineW(small, resultTiming, scale));
            int pw = Mathf.Min(w - 16, Mathf.Max(300, need + 40));
            int bigH = LineH(big, scale), midH = LineH(mid, scale), smallH = LineH(small, scale);
            int ph = 16 + bigH + 6 + smallH + 10 + midH + 8 + smallH + (resultTiming != null ? 4 + smallH : 0) + 14 + MenuLayout.FooterHeight + 12;
            var r = new UiRect(w / 2 - pw / 2, Mathf.Max(8, h / 2 - ph / 2), pw, ph);
            MenuDraw.Panel(r);
            int y = r.Y + 16;
            // 성공은 초록, 실패는 주황 — 같은 판·글씨 체계(UiSkin)의 색만 쓴다.
            MenuDraw.Text(new UiRect(r.X, y, r.W, bigH), resultHeadline, big, resultSuccess ? UiSkin.Good : UiSkin.Warn);
            y += bigH + 6;
            MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultSub, small, UiSkin.Text);
            y += smallH + 10;
            MenuDraw.Text(new UiRect(r.X, y, r.W, midH), resultRank, mid, RankColor(resultRankValue));
            y += midH + 8;
            MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultCounts, small, UiSkin.Text);
            y += smallH;
            if (resultTiming != null)
            {
                y += 4;
                MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultTiming, small, UiSkin.Dim);
            }
            int hintW = MenuDraw.KeyHintWidth(keyConfirm, resultContinue);
            MenuDraw.KeyHint(r.X + (r.W - hintW) / 2, r.Bottom - MenuLayout.FooterHeight - 10, keyConfirm, resultContinue);
        }

        private int LineW(GUIStyle st, string text, float scale)
        {
            measure.text = text;
            return Mathf.CeilToInt(st.CalcSize(measure).x / scale);
        }

        /// <summary>글꼴 한 줄 높이(논리 픽셀). 칸 높이를 글꼴보다 낮게 잡지 않는다(작업 규칙 2번).</summary>
        private int LineH(GUIStyle st, float scale)
        {
            measure.text = "가";
            return Mathf.CeilToInt(st.CalcSize(measure).y / scale) + 2;
        }

        private static Color RankColor(CalmRank r)
        {
            // 서식지 결과창(CalmHud)과 같은 등급 색. 밝은 등급은 어두운 판 위라 그대로 읽힌다.
            switch (r)
            {
                case CalmRank.S: return UiSkin.Accent;
                case CalmRank.A: return UiSkin.Good;
                default: return UiSkin.Text;
            }
        }
    }
}
#endif
