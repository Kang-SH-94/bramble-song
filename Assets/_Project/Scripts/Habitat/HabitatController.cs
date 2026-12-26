// 역할: 서식지 한 번 다녀오기의 두뇌. 돌아다니기, 덤불 살피기와 재료 줍기, 발소리 경계,
//       악기 알아보기, 달래기(리듬), 사나운 괴물과 동료 자동 전투, 응원, 나가기를 맡는다.
// 붙이는 곳: HabitatScreen이 코드로 만든 "Habitat" 오브젝트. 규칙 계산은 Logic 쪽 코드에 맡기고 여기서는 이어 붙이기만 한다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Guide;
using BrambleSong.Logic;
using BrambleSong.Village;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public enum HabitatPhase { Explore = 0, Probe = 1, Calm = 2, Result = 3, BossConcert = 4, StormConcert = 5 }

    /// <summary>덤불 하나(괴물이 숨은 곳, 흔적, 빈 덤불).</summary>
    public sealed class BushSpot
    {
        public int Index;
        public GridPoint Cell;
        public Vector2 Pos;
        /// <summary>숨는 곳 종류(덤불·물가·나뭇가지·바위 틈). 그림과 흔들림 모양이 달라진다.</summary>
        public SpotKind Kind;
        public SpriteRenderer Renderer;
        /// <summary>숨은 괴물(목표)이면 종 Id.</summary>
        public string TargetId;
        /// <summary>흔적이면 그 괴물과 못 나온 까닭.</summary>
        public FaintTrace Trace;
        public bool Examined;
        public bool Done;
        /// <summary>부르다가 놀라게(지루하게) 한 횟수. 자리를 떠났다 와도 이어서 센다.</summary>
        public int CallStartles;
        /// <summary>흔적 길 끝 덤불(금빛 변종이 숨어든 곳). 흔적을 끝까지 따라가면 켜진다.</summary>
        public bool IsTrailDen;
        /// <summary>흔적 길 끝 덤불에 흔적 우두머리가 숨었는지(출현 조건을 채웠을 때만, TrailBossRules.Gate).</summary>
        public bool IsBossDen;
        /// <summary>가락에 답해 흔들리는 시각(게임 시간)까지.</summary>
        public float RustleUntil;
        /// <summary>이 때까지 초록빛이 돈다(노래 자리 노래가 흔적 덤불을 알릴 때). 흔들림과 달리 라비가 있다는 뜻이 아니다.</summary>
        public float TraceGlowUntil;
        /// <summary>바닥 단서 그림(없으면 null).</summary>
        public SpriteRenderer Clue;
    }

    /// <summary>함께 다니는 동료(이번 방문 동안의 체력).</summary>
    public sealed class CompanionState
    {
        public MonsterInstance Monster;
        public MonsterSpec Spec;
        public Actor Actor;
        public float Hp;
        public float Cooldown;
        public bool Down;
        public FollowGait Gait; // 따라올 때 걷는 중인지와 보는 쪽
    }

    /// <summary>사나운 괴물.</summary>
    public sealed class FierceState
    {
        public MonsterSpec Spec;
        public Actor Actor;
        public SpriteRenderer Ring;
        public float Hp;
        public int MaxHp;
        public bool Aware;
        public bool Tired;
        public bool Tamed;
        public float Cooldown;
        /// <summary>공격 예고가 남은 시간.</summary>
        public float Windup;
        public Vector2 WanderTarget;
        /// <summary>길목지기(출구 길목을 지키는 사나운 라비). 돌아다니지 않고, 싸우지 않고, 졸 때 몰래 지나가거나 달래서 비키게 한다.</summary>
        public bool Guard;
        /// <summary>졸기 주기를 다시 셀 기준 시각(뛰어서 깨우면 지금으로).</summary>
        public float WakeOffset;
        /// <summary>차분한 동료의 자장가로 깊이 잠들었다(그날 방문 동안 늘 지나간다).</summary>
        public bool Lulled;
        public SpriteRenderer Doze;
        public float NextBlockSay;
        public float WanderTimer;
    }

    public sealed class TamingResult
    {
        public MonsterInstance Monster;
        public MonsterSpec Spec;
        public int Reward;
        public int Perfect, Good, Miss, BestCombo;
        public CalmRank Rank;
        public int RankBonus;
        public bool Fierce;
        public bool RanchFull;
        /// <summary>도감에 처음 적힌 종인지(결과 창 "NEW" 표).</summary>
        public bool IsNew;
        /// <summary>이번 테이밍으로 얻은 목동 경험치(0이면 결과 창에 경험치 카드를 그리지 않는다). 목동 레벨 기능이 채운다.</summary>
        public int Exp;
        /// <summary>경험치를 더한 뒤 목동 레벨과 그 레벨 안 진행(0~1). ExpLevel이 0이면 막대 없이 숫자만 보인다.</summary>
        public int ExpLevel;
        public float ExpProgress;
        /// <summary>테이밍 뒤 동료 처리(CompanionJoinRules). Ask·AskSwap이면 결과 창이 1 동료로 / 2 마을로를 묻는다.</summary>
        public CompanionJoin Join;
        /// <summary>칸이 다 차서 바꾸면 마을로 돌아갈 동료 이름(AskSwap일 때만).</summary>
        public string SwapOutName;
        /// <summary>고르기를 마쳤다(바로 동료가 된 경우도 true).</summary>
        public bool JoinDecided;
        /// <summary>목장이 가득 찼을 때 대신 보낼 겹치는 라비 Id(RanchSwapRules.Candidate). -1이면 묻지 않고 숲으로 돌려보낸다.</summary>
        public int RanchSwapId = -1;
        /// <summary>보낼 라비 이름과 받는 멜(결과 창 물음 글).</summary>
        public string RanchSwapName;
        public int RanchSwapPrice;
        /// <summary>보낼 라비가 겹치는 라비인지(아니면 "등급이 낮은" 라비라고 묻는다).</summary>
        public bool RanchSwapDuplicate;
        /// <summary>바꿀지 고르기를 마쳤다.</summary>
        public bool RanchSwapDecided;
    }

    /// <summary>서식지 한 번 다녀온 결과. 지도로 돌아가면 한 번 보여 준다.</summary>
    public sealed class VisitSummary
    {
        public HabitatId Habitat;
        public TimeSlot Time;
        public readonly List<string> Caught = new List<string>();
        /// <summary>데려온 라비(알 제외) 종 id·금빛 여부·처음 만난 종인지. 결과 창·서식지 정보 창이 그림을 그린다. Caught와 같은 순서가 아닐 수 있다(알).</summary>
        public readonly List<string> CaughtIds = new List<string>();
        public readonly List<bool> CaughtVariant = new List<bool>();
        public readonly List<bool> CaughtNew = new List<bool>();
        /// <summary>함께 다녀온 동료 종 id (나올 때 채운다). 데려온 라비가 없을 때 결과 창 왼쪽 칸에 세운다.</summary>
        public readonly List<string> CompanionIds = new List<string>();
        public readonly int[] Materials = new int[CraftMaterials.Count];
        public int Coins;
        public int Hints;
        /// <summary>이번에 새로 들은 가락 수(공방에서 악보로 만들 수 있다고 알린다).</summary>
        public int NewSongs;
        /// <summary>이번 나들이로 찬 노래 기운(목장 일, RanchWorkRules).</summary>
        public int SongEnergy;
        /// <summary>나들이 동안 목장 라비가 만든 부품 수(돌아올 때 Run).</summary>
        public int RanchMade;
        public readonly List<string> LevelUps = new List<string>();
        public readonly List<string> Downed = new List<string>();
        public bool ChasedOut;
    }

    public sealed partial class HabitatController : MonoBehaviour, ICalmView, ICalmHeadline
    {
        // ---- 움직임 수치(타일 단위). 시험판 3에서 옮겼다. ----
        public const float WalkSpeed = 5.4f;
        public const float SneakSpeed = 2.25f;
        public const float InteractRange = 2f;
        public const float ProbeCancelRange = 4.7f;
        public const float PlayerRadius = HabitatMove.PlayerRadius;
        public const float FierceAttackRange = 1.5f;
        public const float CheerCooldown = 5f;
        public const float CheerDuration = 3f;
        /// <summary>숨은 괴물 덤불이 흔들려 보이는 거리(바람참새 동료가 있으면 끝없이).</summary>
        public const float RustleRange = 7f;

        public HabitatSpec Habitat { get; private set; }
        public TimeSlot Time { get; private set; }
        public Weather Weather { get; private set; }
        public VisitPlan Plan { get; private set; }
        public HabitatPhase Phase { get; private set; }
        public Actor Player { get; private set; }
        public readonly List<BushSpot> Bushes = new List<BushSpot>();
        /// <summary>이번 방문의 씨앗 난수(사건 보상도 같은 흐름을 쓴다).</summary>
        public IRandom VisitRandom { get { return random; } }
        public readonly List<CompanionState> Companions = new List<CompanionState>();
        public FierceState Fierce { get; private set; }
        /// <summary>오늘의 흔적 길(없으면 null). HabitatTrail이 그림과 살피기를 맡는다.</summary>
        public HabitatTrail Trail { get; private set; }
        /// <summary>막힌 자리(동료 능력·힘으로 여는 곳). HabitatGates가 그림과 열기를 맡는다.</summary>
        public HabitatGates Gates { get; private set; }
        /// <summary>나가는 길(마을로, 더 깊은 구역으로, 샛길)과 이정표.</summary>
        public HabitatExits Exits { get; private set; }
        /// <summary>이 구역의 길목지기 계획(없거나 오늘 이미 비켜 줬으면 null).</summary>
        public GuardPlan Guard { get; private set; }
        /// <summary>곁에 있는 나가는 길(없으면 null). 안내 글과 [E]에 쓴다.</summary>
        public ZoneExit ExitHere { get; private set; }
        /// <summary>구역의 재료 자리·노래 자리(구역이 아닌 옛 한 판이면 자리 0개).</summary>
        public HabitatZoneExtras Extras { get; private set; }

        /// <summary>화면에 보이는 이름: "숲속 빈터 1 · 솔바람 들머리". 구역을 끄면 서식지 이름만.</summary>
        public string ZoneName
        {
            get
            {
                string h = HintText.HabitatName(Habitat.Id);
                if (Habitat.Map == null) return h;
                // 별빛 숲: "별빛 숲 1 · 반딧길 숲"(들어온 서식지 이름 대신 숲 이름).
                if (StarGroveRules.IsGroveZone(Habitat.Zone))
                    return Hud.Format("zone.title", "{0} {1} · {2}", Hud.Text("grove.name", "별빛 숲"), Habitat.Zone - StarGroveRules.FirstZone + 1, Hud.Text(ZoneRules.NameKey(Habitat.Id, Habitat.Zone), ""));
                return Hud.Format("zone.title", "{0} {1} · {2}", h, Habitat.Zone + 1, Hud.Text(ZoneRules.NameKey(Habitat.Id, Habitat.Zone), ""));
            }
        }

        /// <summary>목동의 연주(연주 자세, 가락 토막 소리). 서식지의 거의 모든 행동은 가락 토막으로 한다.</summary>
        public HabitatPlayer Sound { get; private set; }
        /// <summary>동료 라비가 연주에 답하는 모습·소리(춤, 따라 부르기, 하루 한 번 신남).</summary>
        public CompanionMusic CompanionMusic { get; private set; }
        /// <summary>이번 방문의 우연한 사건(노래하는 돌, 지나가는 무리). 없으면 null.</summary>
        public HabitatEvents Events { get; private set; }
        /// <summary>별빛 숲 이야기 연출(StarGroveFx).</summary>
        public StarGroveFx StarFx { get; private set; }
        /// <summary>폭풍매 퀘스트(깃털·폭풍·폭풍 공연). 별빛 숲에는 없다(null).</summary>
        public StormEncounter Storm { get; private set; }
        /// <summary>동료와 합주 중인 막힌 자리(동료가 부른 가락에 대답하는 중). 없으면 null.</summary>
        public HabitatGates.Gate DuetGate { get; private set; }
        public PhraseKind[] DuetCall { get; private set; }
        public int DuetAnswered { get; private set; }
        /// <summary>동료가 부르는 동안(이 시각까지)은 대답을 받지 않는다.</summary>
        public float DuetListenUntil { get; private set; }
        /// <summary>틀린 칸과 그때 누른 가락. 틀린 적이 없거나 다시 맞히기 시작했으면 -1(합주 칸이 빨갛게 보여 준다).</summary>
        public int DuetWrongIndex { get; private set; } = -1;
        public PhraseKind DuetWrongKind { get; private set; }
        /// <summary>합주 칸 제목("가시여우를 따라 눌러요"). 합주를 시작할 때 한 번만 만든다.</summary>
        public string DuetTitle { get; private set; }
        // 동료가 토막마다 부르기 시작하는 시각(Elapsed). 합주 칸이 지금 부르는 칸을 밝힌다.
        private readonly float[] duetAt = new float[4];
        /// <summary>오늘 이 서식지 덤불이 좋아하는 토막(첫 흔적이나 우연히 맞혀서 알게 된다).</summary>
        public PhraseKind BushFavorite { get; private set; }

        /// <summary>발소리 경계(0~100). 숨은 괴물이 있을 때만 오른다.</summary>
        public double ExploreAlert { get; private set; }
        public bool Sneaking { get; private set; }
        public BushSpot ActiveBush { get; private set; }
        public InstrumentProbe Probe { get; private set; }
        public CalmSession Session { get; private set; }
        public Instrument CalmInstrument { get; private set; }
        /// <summary>테이밍에서 쓰는 키 수(별마다 정한 표, TamingStarRules).</summary>
        public int CalmKeyCount { get { return TamingStarRules.KeysFor(CalmSpec != null ? CalmSpec.Grade : 1, BuildingRules.KeyCountFor(save.InstrumentGradeOf(CalmInstrument))); } }
        public MonsterSpec CalmSpec { get; private set; }
        public TamingResult Result { get; private set; }
        public float CheerLeft { get; private set; }
        public float CheerCooldownLeft { get; private set; }
        public float Elapsed { get; private set; }
        public bool NearExit { get; private set; }
        /// <summary>달래기 화면에 띄울 마지막 판정.</summary>
        public Judgement LastJudgement { get; private set; }
        public double LastOffset { get; private set; }
        public float LastJudgeAt { get; private set; } = -10;
        /// <summary>마지막으로 누른 연주 키(줄 밝히기용)와 시각.</summary>
        public int LastLane { get; private set; } = -1;
        public float LastLaneAt { get; private set; } = -10;

        private HabitatLayout layout;
        private GameRoot root;
        private SaveData save;
        private IRandom random;
        private bool wonFight;
        private bool tamedFierce;
        /// <summary>연못잉어(Retry) 기회를 이번 방문에 썼는지.</summary>
        private bool retryUsed;
        private bool fierceSpawned;
        private bool footstepWarned;
        private bool restartCalmAfterPause;
        private readonly FollowTrail trail = new FollowTrail(); // 목동이 지나온 길. 동료가 이 길을 밟아 따라온다
        private Vector2 trailLast;
        private int scheduledLoops;
        private int devExitIndex;

        // ---- 몸짓 방식 달래기의 소리(가락 토막·부름·판정 종): 노래 테스트와 같은 코드를 쓴다(CalmVoice) ----
        private readonly CalmVoice calmVoice = new CalmVoice();
        private readonly List<HabitatMessage> messages = new List<HabitatMessage>();
        private VisitSummary summary;
        /// <summary>들어올 때 만든 방문 조건(메아리 노래가 지금 나올 수 있는 라비를 가릴 때 다시 쓴다).</summary>
        private VisitContext visitCtx;

        /// <summary>이번 나들이에서 지금까지 얻은 것(서식지 왼쪽 위 정보 창이 읽는다).</summary>
        public VisitSummary Summary { get { return summary; } }

        public IReadOnlyList<HabitatMessage> Messages { get { return messages; } }

        /// <summary>달래기 시계(초). 소리 시계에서 입력 지연 보정을 뺀다.</summary>
        public double CalmNow { get { return CalmSound.JudgeNow; } }

        public void Begin(GameRoot gameRoot, HabitatId habitatId, TimeSlot time)
        {
            root = gameRoot;
            save = root.Save;
            // 구역: 지도에서 들어오면 1구역, 구역 출구로 왔으면 맡겨 둔 구역(HabitatZoneTravel).
            ZoneExitKind arrival;
            VisitSummary carried;
            int zone = HabitatZoneTravel.Take(out arrival, out carried);
            Vector2? stayAt = HabitatZoneTravel.TakeStay(); // 제자리에서 시간만 보냈으면 서 있던 자리
            Habitat = ZoneRules.Enabled ? HabitatCatalog.Zone(habitatId, zone) : HabitatCatalog.Get(habitatId);
            Time = time;
            Weather = DayRules.WeatherOf(save.Day);
            random = new SeededRandom(EncounterRules.Seed(save.Day, time, habitatId) * 31 + 7);
            layout = HabitatLayout.Generate(Habitat);
            summary = carried ?? new VisitSummary { Habitat = habitatId, Time = time };
            // 구역 길로 왔으면(지도에서 바로 들어온 게 아니면) 처음 한 번 시간 도움말: 옮길 때마다 시간대가 흐른다.
            // 받는 곳: TutorialFlow.OnSignal(ZoneTraveled) → 한 번 카드 "tutorial.once.time".
            if (carried != null && arrival != ZoneExitKind.Village) Tutorial.Report(TutorialSignal.ZoneTraveled);

            var ctx = MakeContext(root, time);
            // 구역 서식지에서만 "깊은 구역일수록 드문 라비" 규칙을 쓴다(지도 정찰은 구역을 모르니 -1 그대로).
            ctx.Zone = Habitat.Map != null ? Habitat.Zone : -1;
            // 흔적을 읽은 라비는 이 지역에서 그 시간대에 더 잘 나온다(사용자 요청, TraceRestRules).
            if (Habitat.Map != null) ctx.TracedSpecies = TraceRestRules.TracedIn(save, habitatId, Habitat.Zone);
            // 아침 라비 소식 속 라비는 그 서식지·시간대에 흔적 라비처럼 더 잘 나온다(소식을 믿을 수 있게, LabiNewsRules).
            var news = LabiNewsRules.Today(save);
            if (LabiNewsRules.Boosts(news, habitatId, time) && !ctx.TracedSpecies.Contains(news.SpeciesId))
            {
                var boosted = new List<string>(ctx.TracedSpecies) { news.SpeciesId };
                ctx.TracedSpecies = boosted;
            }
            // 튜토리얼 판에서 돌의 노래를 못 배웠으면 첫 서식지(빈터)에 노래하는 돌을 꼭 놓는다(배울 길이 사라지지 않게).
            ctx.NeedStoneSong = habitatId == HabitatId.Glade && HabitatUnlockRules.StoneSongPending(save);
            ctx.NaraeSings = Habitat.Map != null && !InStarGrove && NaraeSongRules.Enabled && NaraeSongRules.SingsHere(save, habitatId, Habitat.Zone, time);
            visitCtx = ctx;
            // 별빛 숲(특수 구역): 들어온 서식지 난이도에 맞춘 라비를 따로 고른다(StarGroveRules.PlanVisit).
            Plan = InStarGrove ? StarGroveRules.PlanVisit(Habitat, ctx) : EncounterRules.Plan(Habitat, ctx);
            // 지역 기억: 들어온 지역은 "가 봄"(지도에서 바로 가기). 왔던 지역에 다시 들어와도 처음 온 것처럼
            // 덤불·막힌 자리·재료 자리·노래 자리가 다시 생긴다(사용자 결정). 자리 그림을 만들기(Gates·Extras·덤불) 전에 지운다.
            if (Habitat.Map != null)
            {
                ZoneMemoryRules.ResetZoneGathered(save, habitatId, Habitat.Zone);
                ZoneMemoryRules.MarkVisited(save, habitatId, Habitat.Zone);
                zoneMemory = ZoneMemoryRules.Find(save, habitatId, Habitat.Zone, true);
            }
            // 아직 라비를 못 길들였으면 입구 가까이에 달랠 수 있는 라비를 꼭 하나 숨긴다(튜토리얼에서 배운 달래기를 바로 해 보게).
            FirstLabiRules.Apply(Plan, Habitat, ctx, save.OwnedInstruments);
            if (!InStarGrove) FirstLabiRules.KeepCallable(Plan, Habitat, ctx, save.OwnedInstruments);
            // 빈손으로 돌아오는 일이 드물게: 빈 시간대 채우기, 새 서식지 첫 만남, 못 만난 다음 구역(MeetingRules).
            // 첫 라비를 만나기 전에는 위 FirstLabiRules가 이미 도와준다.
            meetHelp = MeetingHelp.None;
            if (!InStarGrove && Habitat.Map != null)
            {
                int misses = MeetingRules.Enter(save);
                if (!FirstLabiRules.Applies(ctx, Habitat))
                    meetHelp = MeetingRules.Apply(Plan, Habitat, ctx, save.OwnedInstruments, MeetingRules.IsNewcomer(save, habitatId), misses,
                        stayAt.HasValue ? new GridPoint(Mathf.FloorToInt(stayAt.Value.x), Mathf.FloorToInt(stayAt.Value.y)) : ZoneRules.ArrivalCell(Habitat, arrival));
                PlayJournal.Write("숨은라비", Habitat.Id + " " + (Habitat.Zone + 1) + "구역 " + Time + " " + Weather + ": "
                    + (Plan.TargetId ?? "없음") + " (" + Plan.TargetSpot.X + "," + Plan.TargetSpot.Y + ") 헛걸음 " + misses + " 도움 " + meetHelp);
            }
            // 흔적 덤불 곁에서 쉬고 다시 열린 구역: 그 덤불에 그 라비를 숨긴다(지금 나올 수 있을 때만).
            string restSpecies;
            int restSpot = HabitatZoneTravel.TakeRest(out restSpecies);
            if (restSpot >= Habitat.Spots.Length) restSpot = -1;
            bool restFound = false;
            if (restSpot >= 0)
            {
                var rs = MonsterCatalog.Get(restSpecies);
                var why = rs != null ? EncounterRules.Eligibility(rs, Habitat.Id, ctx) : null;
                restFound = TraceRestRules.ForceTarget(Plan, Habitat.Spots[restSpot], restSpecies, why != null && why.Count == 0);
            }
            // 길목지기가 있는 구역은 사나운 라비가 돌아다니는 대신 길목을 지킨다(둘이 겹치지 않게).
            // 첫 서식지는 목동 Lv5 전에는 길목지기도 없다(사나운 라비를 테이밍할 악기가 아직 없다).
            Guard = FierceGateRules.Allows(habitatId, ctx.ShepherdLevel) ? GuardRules.GuardFor(Habitat, root.Day.FledToday) : null;
            if (InStarGrove) Guard = null; // 숲에는 막힌 자리·길목이 없다
            if (Guard != null) Plan.FierceId = null;
            // 폭풍 날(StormQuestRules): 폭풍매와 겹치지 않게 돌아다니는 사나운 라비와 우연한 사건을 쉰다.
            bool stormHere = Habitat.Map != null && !InStarGrove && StormQuestRules.StormToday(save) == habitatId;
            if (stormHere) Plan.FierceId = null;
            // 악기 알아보기·달래기 중에는 Esc가 "그만두기"라 일시정지 메뉴를 열지 않는다.
            // 연주 자세에서도 Esc는 "악기 넣기"다.
            // 테이밍 결과 창에서도 Esc는 "닫기"다(작업 규칙: Esc = 뒤로 먼저, 일시정지는 그다음). 동료로 데려갈지 묻는 중에는
            // Esc로 대신 고르지 않으므로 일시정지 메뉴를 그대로 연다.
            escBlocker = () => MapOpen || PartyOpen || DexPanel.IsOpen || Phase == HabitatPhase.Probe || Phase == HabitatPhase.Calm || Phase == HabitatPhase.BossConcert || Phase == HabitatPhase.StormConcert || (Sound != null && Sound.Raised)
                || (Phase == HabitatPhase.Result && !AskingJoin);
            BrambleSong.UI.PauseService.EscBlockers.Add(escBlocker);

            // 발밑 땅(풀·흙길)은 라비·목동을 만들기 전에 정해 둔다(GroundBlend가 붙을 때 읽는다).
            BrambleSong.Art.GroundBlend.Ground = FootGroundMap.ForHabitat(Habitat);
            HabitatWorld.Build(transform, Habitat, layout);
            BrambleSong.Art.GrassTufts.Create(transform, BrambleSong.Art.GroundBlend.Ground, new Rect(0, 0, HabitatCatalog.Width, HabitatCatalog.Height),
                (int)habitatId * 8 + Habitat.Zone, BrambleSong.Art.GrassTufts.HabitatSortRise, (x, y) => FootGrassRules.HabitatFree(Habitat, layout, x, y));
            Gates = HabitatGates.Create(transform, Habitat, save);
            Exits = HabitatExits.Create(transform, Habitat);
            Extras = HabitatZoneExtras.Create(transform, Habitat, save);
            BuildBushes();
            var startCell = ZoneRules.ArrivalCell(Habitat, arrival);
            // 돌아온 길(Back)은 위쪽 출구 두 칸 아래 칸 가운데에 선다. 예전엔 +1.5라 잠긴 위 길의 바위 줄(출구 한 칸 아래)과 겹쳐
            // 위 구역에서 내려오면 끼어 못 움직였다(사용자 테스트 12-20). 아래 입구로 들어올 때만 한 칸 위(+1.5)로 올린다.
            var start = new Vector2(startCell.X + 0.5f, startCell.Y + (arrival == ZoneExitKind.Side || arrival == ZoneExitKind.Back ? 0.5f : 1.5f));
            // 쉬고 깨어나면 쉬던 덤불(뭍 칸) 곁에 선다.
            if (restSpot >= 0) start = new Vector2(Habitat.Spots[restSpot].X + 0.5f, Habitat.Spots[restSpot].Y + 0.5f);
            if (stayAt.HasValue) start = stayAt.Value;
            Player = Actor.Create(transform, "Player", ShepherdArt.Base, start, "s");
            Player.WalkFps = 8;
            BuildCompanions(start);
            CompanionMusic = new CompanionMusic(this, save, root.StoreSave);
            TrackExplore(); // 도착한 자리 둘레부터 미니맵에 밝힌다
            Exits.RefreshLocks(HabitatGates.Party(Companions)); // 동료가 열 수 있는 막힌 길은 열린 그림으로
            // 못 여는 막힌 길은 바위 칸을 실제로 막는다(그림만 있어 뚫고 지나간 버그). 앞에 서면 출구 말풍선(UseRange)으로 무엇이 막는지 알려 준다.
            var lockParty = HabitatGates.Party(Companions);
            foreach (var e in Exits.Exits)
            {
                if (!ZoneLockRules.BlocksWay(e, GateRules.CanOpen(e.LockKind, lockParty))) continue;
                foreach (var c in ZoneLockRules.Cells(e)) layout.BlockCell(c.X, c.Y);
            }
            // 도착 자리가 막힌 칸(잠긴 길 바위·나무 등)과 겹치면 가장 가까운 트인 칸으로 옮긴다(끼어 못 움직이던 버그).
            {
                Vector2 sp = Player.transform.position;
                HabitatMove.FreeSpotNear(layout, Habitat.Entrance, ref sp.x, ref sp.y);
                if (sp != (Vector2)Player.transform.position)
                {
                    PlayJournal.Write("끼임", "도착 자리가 막혀 옮김 " + Habitat.Id + " " + (Habitat.Zone + 1) + "구역 (" + start.x.ToString("0.0") + "," + start.y.ToString("0.0") + ") → (" + sp.x.ToString("0.0") + "," + sp.y.ToString("0.0") + ")");
                    Player.transform.position = sp;
                }
            }
            if (Guard != null) SpawnGuard();
            // 흔적 길: 서식지마다 하루 한 번. 단서 능력 동료가 있으면 길 전체가 처음부터 보인다.
            var gateCells = new List<GridPoint>();
            foreach (var g in Habitat.Gates) gateCells.Add(g.At);
            // 별빛 숲에는 흔적 길·우연한 사건이 없다(별똥별로 들어온 특별한 밤 자체가 사건).
            var trailPlan = InStarGrove ? null
                : TrailBossRules.Waiting(save, habitatId) ? TrailRules.PlanWaiting(Habitat, layout, ctx, Plan, gateCells) // 못 이기고 떠난 첫 우두머리는 다음에 와도 기다린다
                : TrailRules.Plan(Habitat, layout, ctx, Plan, save.DayTrailsDone.Contains((int)habitatId), gateCells);
            Trail = HabitatTrail.Create(transform, trailPlan, HasAbility(CompanionAbility.Clue));
            // 우연한 사건: 막힌 자리·흔적과 떨어진 곳에.
            var avoid = new List<GridPoint>(gateCells);
            if (trailPlan != null) avoid.AddRange(trailPlan.Marks);
            // 사건(노래하는 돌 등)이 재료 자리·노래 자리 위에 겹치지 않게.
            avoid.AddRange(Habitat.Nodes);
            // 시간만 보낸 자리에 목동이 그대로 서 있으니 그 위에 사건 물건이 생기지 않게.
            if (stayAt.HasValue) avoid.Add(new GridPoint(Mathf.FloorToInt(start.x), Mathf.FloorToInt(start.y)));
            if (Habitat.HasSongSpot) avoid.Add(Habitat.SongSpot);
            Events = InStarGrove || stormHere ? null : HabitatEvents.Create(transform, HabitatEventRules.Plan(Habitat, layout, ctx, avoid), layout, Habitat, save);
            Sound = new HabitatPlayer(habitatId, save);
            if (CallRules.Enabled) Call = HabitatCall.Create(transform, Habitat, layout);
            BushFavorite = HabitatPhraseBook.BushFavorite(save.Day, habitatId);
            SnapCamera(true);
            PlayHabitatMusic();
            AudioService.PlayAmbience(SoundKeys.HabitatAmbience(habitatId, time));
            AudioService.PlayWeatherAmbience(SoundKeys.WeatherAmbience(Weather));
            // 시간대 빛과 날씨(그림 스레드). 날씨 효과는 세계 그림 위, 글자 화면 아래에 그려진다.
            var ambient = gameObject.AddComponent<BrambleSong.Art.AmbientLightController>();
            ambient.EnterTime(time, Weather, habitatId);
            // 폭풍 날에는 StormEffects가 비를 그리므로 평소 비·안개를 겹쳐 그리지 않는다.
            gameObject.AddComponent<BrambleSong.Art.WeatherEffects>().Begin(stormHere ? Weather.Sun : Weather, root.WorldCamera, EncounterRules.Seed(save.Day, time, habitatId));
            // 떠다니는 것(밤 반딧불, 낮 잎·꽃잎, 동굴 포자): 서식지가 살아 있어 보이게 한다.
            gameObject.AddComponent<BrambleSong.Art.AmbientMotes>().Begin(habitatId, time, Weather, root.WorldCamera, EncounterRules.Seed(save.Day, time, habitatId) + 1);
            // 별빛 숲 이야기 연출(별똥별·별 조각·별자리·빛 기둥). 서식지가 끝날 때까지 남는 곳에 둔다.
            StarFx = gameObject.AddComponent<StarGroveFx>();
            StarFx.Init(this);
            if (Habitat.Map != null && !InStarGrove && StormQuestRules.Enabled)
            {
                Storm = gameObject.AddComponent<StormEncounter>();
                Storm.Setup(this, save, layout, avoid, ambient, stormHere);
            }

            if (InStarGrove)
            {
                Say(Hud.Format("grove.enter", "{0}에 왔어요. 별빛 숲에서는 지도가 보이지 않아요. 아래 반딧길로 나가면 집으로 돌아가요.", ZoneName));
                PlayJournal.Write("별빛 숲", "들어옴 " + ZoneName + " (" + habitatId + "에서)");
                // 마무리 이야기: 천문대 마당에 처음 오면 할머니의 낡은 관측 노트를 줍는다.
                if (StarGroveRules.FindNote(save, Habitat.Zone))
                {
                    Reward(Hud.Text("grove.note", "천문대 마당에서 할머니의 낡은 관측 노트를 주웠어요. 미루에게 전해 줘요."));
                    root.StoreSave();
                    PlayJournal.Write("별빛 숲", "관측 노트 주움");
                }
            }
            else if (stayAt.HasValue) Say(Hud.Format("habitat.stayed", "시간이 흘러 {0}이 됐어요.", HintText.TimeName(time)));
            else Say(Hud.Format("habitat.enter", "{0}에 왔어요. {1}, {2}.", ZoneName, HintText.TimeName(time), HintText.WeatherName(Weather)));
            if (Plan.TargetId == null) Say(Hud.Text("habitat.no_target", "지금은 나올 라비가 없는 것 같아요. 흔적을 살펴 단서를 모아 보세요."));
            else if (CallRules.Enabled) Say(Hud.Format("habitat.has_target_call", "어딘가 덤불이 흔들려요. 가까이 가서 악기를 꺼내([{0}]) 불러 보세요.", PlayInput.KeyName("Instrument")));
            else Say(Hud.Format("habitat.has_target_play", "어딘가 덤불이 흔들려요. 살금살금 다가가 악기를 꺼내([{0}]) 가락을 들려주세요.", PlayInput.KeyName("Instrument")));
            // 도와준 까닭을 알린다. 아직 못 만난 라비일 수 있어 이름은 적지 않는다.
            if ((meetHelp & MeetingHelp.Newcomer) != 0) TrailNote(Hud.Text("habitat.meet.newcomer", "처음 온 손님이 궁금한 라비가 가까이 와 있어요!"));
            else if ((meetHelp & MeetingHelp.Filled) != 0) TrailNote(Hud.Text("habitat.meet.filled", "늘 나오는 때가 아닌데 라비 한 마리가 나와 있어요."));
            // 상점 반딧불 등: 밤에 숨은 라비 덤불이 한동안 흔들려 자리를 보여 준다.
            if (GearShopRules.LampLit(save, time))
            {
                bool any = false;
                foreach (var b in Bushes)
                    if (b.TargetId != null && !b.Done) { b.RustleUntil = GearShopRules.LampRustleSeconds; any = true; }
                if (any) TrailNote(Hud.Text("habitat.lamp_lit", "반딧불 등이 숨은 라비가 있는 덤불을 비춰요."));
            }
            if (Trail != null) TrailNote(Hud.Text("trail.enter_play", "입구 근처에 반짝이는 흔적이 있어요. 곁에서 가락을 불면 메아리가 길을 알려 줘요."));
            if (restSpot >= 0)
            {
                // 쉬고 깨어났다: 쉬던 덤불이 흔들리며 그 라비가 숨은 것을 알린다(못 나왔으면 까닭 없이 알리기만).
                string labi = HintText.MonsterName(restSpecies);
                if (restFound && restSpot < Bushes.Count)
                {
                    Bushes[restSpot].RustleUntil = 6f;
                    Reward(Hud.Format("habitat.rest.found", "{0}까지 쉬었어요. {1}가 덤불에 숨어들었어요!", HintText.TimeName(time), labi));
                }
                else Warn(Hud.Format("habitat.rest.missed", "{0}까지 쉬었지만 {1}는 오늘 나타나지 않았어요.", HintText.TimeName(time), labi));
                PlayJournal.Write("쉬기", HintText.TimeName(time) + "까지 쉼, " + restSpecies + (restFound ? " 숨음" : " 안 나옴"));
            }
        }

        // ---------- 만들기 ----------

        private void BuildBushes()
        {
            for (int i = 0; i < Habitat.Spots.Length; i++)
            {
                var cell = Habitat.Spots[i];
                var kind = Habitat.KindOf(i);
                // 물가 자리는 판정 칸(뭍)과 보이는 칸(물)이 다르다: 그림은 물 위, 판정은 걸어서 닿는 물가.
                var show = Habitat.SpotShow != null && i < Habitat.SpotShow.Length ? Habitat.SpotShow[i] : cell;
                var b = new BushSpot { Index = i, Cell = cell, Kind = kind, Pos = new Vector2(show.X + 0.5f, show.Y + 0.3f) };
                if (Plan.TargetId != null && Plan.TargetSpot.X == cell.X && Plan.TargetSpot.Y == cell.Y) b.TargetId = Plan.TargetId;
                foreach (var t in Plan.Traces)
                    if (t.Spot.X == cell.X && t.Spot.Y == cell.Y) b.Trace = t;
                var go = new GameObject("Bush" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = b.Pos;
                b.Renderer = go.AddComponent<SpriteRenderer>();
                b.Renderer.sprite = SpotIdle(kind);
                bool flip; float look;
                NewArtRules.SpotLook(Habitat.Id, i, out flip, out look);
                b.Renderer.flipX = flip;
                if (look != 1f) go.transform.localScale = new Vector3(look, look, 1f);
                // 바닥 단서: 숨은 괴물 곁에는 그 괴물의 흔적, 못 나온 괴물 곁에는 흐린 옛 흔적.
                string clue = b.TargetId != null ? ClueKey(b.TargetId) : b.Trace != null && b.Trace.SpeciesId != null ? "clue.dim" : null;
                if (clue != null)
                {
                    b.Clue = HabitatWorld.Place(transform, clue, b.Pos + new Vector2(0.9f, -0.7f));
                    b.Clue.sortingOrder = -60;
                }
                Bushes.Add(b);
            }
        }

        private void BuildCompanions(Vector2 start)
        {
            int n = 0;
            foreach (var id in save.CompanionIds)
            {
                if (root.Day.DownedToday.Contains(id)) continue;
                var m = save.FindMonster(id);
                if (m == null) continue;
                if (MonsterCatalog.Get(m.SpeciesId) == null) continue;
                n++;
                SpawnCompanion(m, start + new Vector2(-StandLeft * n, -StandDown));
            }
        }

        private void SpawnCompanion(MonsterInstance m, Vector2 at)
        {
            var spec = MonsterCatalog.Get(m.SpeciesId);
            if (spec == null) return;
            var a = Actor.Create(transform, "Companion" + m.Id, MonsterKey(m), at, "s");
            a.Lead = Player.transform;
            Companions.Add(new CompanionState { Monster = m, Spec = spec, Actor = a, Hp = m.Hp });
        }

        /// <summary>
        /// 막 테이밍한 라비를 동료로 넣고 서식지에서 바로 따라오게 한다. 칸이 다 찼으면 가장 먼저 데려온 동료는
        /// 마을로 돌아가고(그림도 지운다) 결과 창에서 알린 대로 바뀐다.
        /// </summary>
        private void JoinAsCompanion(TamingResult r)
        {
            int swapped = CompanionJoinRules.Join(save, r.Monster.Id);
            if (swapped >= 0)
            {
                for (int i = Companions.Count - 1; i >= 0; i--)
                {
                    if (Companions[i].Monster.Id != swapped) continue;
                    if (Companions[i].Actor != null) Destroy(Companions[i].Actor.gameObject);
                    Companions.RemoveAt(i);
                }
            }
            SpawnCompanion(r.Monster, (Vector2)Player.transform.position + new Vector2(-0.8f, -0.4f));
            r.JoinDecided = true;
            Tutorial.Report(TutorialSignal.CompanionJoined);
            root.StoreSave();
            PlayJournal.Write("동료", HintText.MonsterName(r.Spec.Id) + (swapped >= 0 ? " 동료로(바꿈)" : " 동료로"));
        }

        /// <summary>괴물마다 남기는 흔적 그림. 큰 짐승은 큰 발자국, 새는 깃털, 털 많은 괴물은 털 뭉치.</summary>
        public static string ClueKey(string speciesId)
        {
            switch (speciesId)
            {
                case "bird":
                case "owl":
                case "hawk":
                case "songbird":
                case "kiwi":
                case "cometbird": return "clue.feather";
                case "bear":
                case "rhino":
                case "elk":
                case "ursa":
                case "tapir":
                case "deer":
                case "wolf":
                case "boar":
                case "bison":
                case "panther":
                case "croc": return "clue.tracks.large";
                case "fox":
                case "mouse":
                case "squirrel":
                case "sheep":
                case "rabbit":
                case "raccoon": return "clue.fur";
                default: return "clue.tracks.small";
            }
        }

        public static string MonsterKey(MonsterInstance m)
        {
            return "monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "");
        }

        // ---------- 매 프레임 ----------

        private void Update()
        {
            if (root == null) return;
            if (root.FocusPaused)
            {
                // 멈춘 동안에도 소리 시계는 흐르므로, 달래기는 멈출 때 음악을 끊고 다시 이어 할 때 준비 박부터 새로 시작한다
                // (작업 규칙 2번: 포커스. 튜토리얼 카드가 떠도 같은 길을 탄다).
                if (Phase == HabitatPhase.Calm && Session != null)
                {
                    CalmSound.Current.StopMusic();
                    calmTiming.End("paused");
                    KeepBossCalm();
                    Session = null;
                    restartCalmAfterPause = true;
                }
                return;
            }
            // Esc를 이 화면이 쓰는 중이면(그만두기·결과 창 닫기) 이번 프레임 Esc를 먼저 맡아 둔다. 아래에서 단계가 바뀌어
            // 막는 조건이 풀려도, 뒤에 도는 UiRoot가 같은 Esc로 일시정지 메뉴를 열지 않는다(PauseService.ConsumeEsc).
            if (escBlocker != null && PlayInput.Back && escBlocker()) BrambleSong.UI.PauseService.ConsumeEsc();
            if (restartCalmAfterPause)
            {
                restartCalmAfterPause = false;
                if (Phase == HabitatPhase.Calm && CalmSpec != null)
                {
                    Say(Hud.Text("habitat.calm_paused", "잠깐 멈췄어요. 준비 박부터 다시 시작해요."));
                    // 창은 그대로 두고 다시 "누르면 시작"으로 돌아간다(StartCalm).
                    StartCalm(CalmInstrument);
                }
            }
            // 도감(기본 B): 열려 있는 동안 서식지가 멈춘다. 지도 위에서 열었으면 닫을 때 지도로 돌아간다.
            if (DexPanel.IsOpen)
            {
                DexPanel.Update();
                if (!DexPanel.IsOpen) AudioService.PlaySfx(SoundKeys.UiClose);
                return;
            }
            // 걷는 중(악기를 넣은 때)이나 지도에서만 연다: 부르기·테이밍 중에 열면 놀이가 끊긴다.
            if (PlayInput.Dex && !PartyOpen && (MapOpen || (Phase == HabitatPhase.Explore && (Sound == null || !Sound.Raised))))
            {
                if (Player != null) Player.Moving = false;
                DexPanel.Open();
                AudioService.PlaySfx(SoundKeys.UiOpen);
                PlayJournal.Write("창", "서식지에서 도감 열기");
                return;
            }
            // 지도(기본 M): 열려 있는 동안은 서식지가 멈추고 지도가 키를 맡는다. 탐험 중(악기를 든 때 빼고)에만 연다.
            if (MapOpen)
            {
                UpdateMap();
                return;
            }
            if (PlayInput.Map && Phase == HabitatPhase.Explore && (Sound == null || !Sound.Raised))
            {
                OpenMap();
                return;
            }
            // 이야기 수첩(기본 N): 지도와 같은 때에만 연다. 수첩이 떠 있는 동안 게임이 멈춘다(메뉴와 같은 길).
            if (PlayInput.Journal && !PartyOpen && Phase == HabitatPhase.Explore && (Sound == null || !Sound.Raised) && JournalScreen.TryOpen(save)) return;
            // 동료 정보 창(기본 C): 열려 있는 동안 서식지가 멈춘다. 같은 키·Esc로 닫는다.
            if (PartyOpen)
            {
                if (PlayInput.Party || PlayInput.Back)
                {
                    PartyOpen = false;
                    AudioService.PlaySfx(SoundKeys.UiClose);
                }
                return;
            }
            if (PlayInput.Party && Phase == HabitatPhase.Explore && (Sound == null || !Sound.Raised))
            {
                PartyOpen = true;
                PartyOpenCount++;
                if (Player != null) Player.Moving = false;
                AudioService.PlaySfx(SoundKeys.UiOpen);
                PlayJournal.Write("창", "동료 정보 열기");
                return;
            }
            float dt = UnityEngine.Time.deltaTime;
            Elapsed += dt;
            if (DuetGate != null) Notices.Hold(dt); // 합주 중에는 다른 말풍선을 미뤄 두고(HabitatScreen), 끝나면 남은 시간만큼 이어서 보여 준다
            if (Player != null) Notices.Tick(Player.transform.position.x, Player.transform.position.y, Elapsed);
            for (int i = messages.Count - 1; i >= 0; i--)
                if (Elapsed - messages[i].At > 6f) messages.RemoveAt(i);

            // 안전장치: 달래기가 어떤 길로 끝나든 배경음악이 계속 막혀 있지 않게 푼다(미뤄 둔 곡을 튼다).
            // 보스전 2단계(공연)는 공연이 스스로 집중을 걸고 푼다(BandConcert).
            if (Phase != HabitatPhase.Calm && Phase != HabitatPhase.BossConcert && Phase != HabitatPhase.StormConcert && AudioService.InCalmFocus) AudioService.EndCalmFocus();
            DevKeys();
            FeedPlayPose();
            switch (Phase)
            {
                case HabitatPhase.Explore: UpdateExplore(dt); break;
                case HabitatPhase.Probe: UpdateProbe(dt); break;
                case HabitatPhase.Calm: UpdateCalm(dt); break;
                case HabitatPhase.BossConcert: UpdateBossConcert(); break;
                case HabitatPhase.StormConcert: break; // 공연 판(BandConcert)이 스스로 돌고, 끝나면 StormEncounter가 알린다
                case HabitatPhase.Result:
                    if (AskingRanchSwap)
                    {
                        // 목장이 가득 차 바꿀지 묻는 중: 1(또는 E) 바꾸기, 2 숲으로 돌려보내기. 고르면 바로 닫는다.
                        int pick = PlayInput.NotePressed;
                        if (pick == 0 || PlayInput.Interact || PlayInput.Confirm)
                        {
                            SwapIntoRanch(Result);
                            Phase = HabitatPhase.Explore;
                        }
                        else if (pick == 1 || PlayInput.Back)
                        {
                            Result.RanchSwapDecided = true;
                            PlayJournal.Write("목장", HintText.MonsterName(Result.Spec.Id) + " 가득 차 돌려보냄");
                            Phase = HabitatPhase.Explore;
                        }
                        break;
                    }
                    // 연출 중에 누르면 다 나온 결과 창을 바로 보여 주고, 다 나온 뒤에 누르면 닫는다(다녀왔어요 창과 같은 방식).
                    if (AskingJoin)
                    {
                        // 동료로 데려갈지 묻는 중: 1(또는 E) 동료로, 2 마을로. 고르면 바로 닫는다.
                        int pick = PlayInput.NotePressed;
                        if (pick == 0 || PlayInput.Interact || PlayInput.Confirm)
                        {
                            JoinAsCompanion(Result);
                            Phase = HabitatPhase.Explore;
                        }
                        else if (pick == 1)
                        {
                            Result.JoinDecided = true;
                            PlayJournal.Write("동료", HintText.MonsterName(Result.Spec.Id) + " 마을로");
                            Phase = HabitatPhase.Explore;
                        }
                        break;
                    }
                    if (PlayInput.Confirm || PlayInput.Interact || PlayInput.Back) // Esc도 닫기(전에는 결과 창 위에 일시정지 메뉴가 떴다)
                    {
                        if (!TameResultWindow.Done) TameResultWindow.Skip();
                        else
                        {
                            Phase = HabitatPhase.Explore;
                            // 첫 동료가 생긴 뒤 결과 창을 닫으면 한 번: 동료 도움말 카드(사용자 12-17 "그 후에 도움말"). 두 번째부터는 무시된다.
                            if (save.CompanionIds.Count > 0) Tutorial.ReportCompanion(save);
                        }
                    }
                    break;
            }
            // 달래기와 결과창 동안에는 사나운 괴물도 멈춘다(결과를 읽는 중에 물리지 않게).
            if (Phase == HabitatPhase.Explore || Phase == HabitatPhase.Probe) UpdateFierce(dt);
            if (Events != null) Events.Update(this, save, dt);
            UpdateCompanions(dt);
            if (CompanionMusic != null) CompanionMusic.Tick();
            UpdateBushVisuals();
            TrackExplore();
            SnapCamera(false);
        }

        /// <summary>테이밍 결과 창이 다 나온 뒤 "동료로 데려갈지" 묻는 중인지.</summary>
        private bool AskingJoin
        {
            get { return Phase == HabitatPhase.Result && TameResultWindow.Done && Result != null && !Result.JoinDecided && (Result.Join == CompanionJoin.Ask || Result.Join == CompanionJoin.AskSwap); }
        }

        /// <summary>테이밍 결과 창이 다 나온 뒤 "목장이 가득 찼는데 겹치는 라비와 바꿀지" 묻는 중인지.</summary>
        private bool AskingRanchSwap
        {
            get { return Phase == HabitatPhase.Result && TameResultWindow.Done && Result != null && Result.RanchFull && Result.RanchSwapId >= 0 && !Result.RanchSwapDecided; }
        }

        /// <summary>겹치는 라비를 보내고 새 라비를 목장에 넣는다. 동료 묻기는 하지 않는다(가득 찬 목장에서 바꾼 것이라 마을에서 고르면 된다).</summary>
        private void SwapIntoRanch(TamingResult r)
        {
            r.RanchSwapDecided = true;
            int price = RanchSwapRules.Swap(save, r.RanchSwapId, r.Monster);
            if (price < 0) return;
            r.RanchFull = false;
            // 나들이 결과(다녀왔어요 창)에도 데려온 라비로 적는다.
            summary.Caught.Add(r.Monster.IsVariant ? Hud.Format("result.lumi_name", "{0}(루미)", HintText.MonsterName(r.Spec.Id)) : HintText.MonsterName(r.Spec.Id));
            summary.CaughtIds.Add(r.Spec.Id);
            summary.CaughtVariant.Add(r.Monster.IsVariant);
            summary.CaughtNew.Add(r.IsNew);
            summary.Coins += price;
            Reward(Hud.Format("tame.swap.done", "{0}를 보내고 {1}를 목장에 데려왔어요. +{2}멜", r.RanchSwapName, HintText.MonsterName(r.Spec.Id), price));
            root.StoreSave();
            PlayJournal.Write("목장", r.RanchSwapName + " 보내고 " + HintText.MonsterName(r.Spec.Id) + " 데려옴 +" + price);
        }

        // ---------- 지역 기억·지도 ----------

        private ZoneMemory zoneMemory;
        private int exploredX = int.MinValue, exploredY = int.MinValue;
        private RegionMapPanel mapPanel;

        /// <summary>서식지 안에서 연 지도가 열려 있는지(HabitatScreen이 그 위에 지도를 그린다).</summary>
        public bool MapOpen { get; private set; }
        /// <summary>동료 정보 창이 열려 있는지. PartyOpenCount는 열 때마다 늘어 화면이 글을 다시 만들 때를 안다.</summary>
        public bool PartyOpen { get; private set; }
        public int PartyOpenCount { get; private set; }
        public RegionMapPanel MapPanel { get { return mapPanel; } }

        /// <summary>목동이 새 칸에 서면 둘레를 걸어 본 곳으로 적는다(같은 칸이면 아무것도 안 한다, 매 프레임 할당 없음).</summary>
        private void TrackExplore()
        {
            if (zoneMemory == null || Player == null) return;
            Vector2 p = Player.transform.position;
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            if (x == exploredX && y == exploredY) return;
            exploredX = x;
            exploredY = y;
            ZoneMemoryRules.Explore(zoneMemory, x, y);
        }

        /// <summary>별빛 숲(특수 구역 3·4) 안인지. 지도를 못 쓰고, 두 구역을 시간 안 쓰고 오간다.</summary>
        public bool InStarGrove { get { return Habitat != null && StarGroveRules.IsGroveZone(Habitat.Zone); } }

        public GameRoot Root { get { return root; } }

        /// <summary>별똥별 길이 열렸다: 같은 서식지에 딸린 별빛 숲 1구역으로 들어간다. 늘 밤이라 시간대를 쓰지 않는다.
        /// 서식지 화면을 새로 만들므로 이 함수 뒤에는 아무것도 하지 않는다.</summary>
        public void EnterStarGrove()
        {
            MoveToZone(Habitat.Id, StarGroveRules.FirstZone, ZoneExitKind.Village, false);
        }

        private void OpenMap()
        {
            if (InStarGrove)
            {
                // 별빛 숲은 지도에 없는 곳이라 지도를 열지 않는다(사용자 결정: 순간이동 불가).
                Warn(Hud.Text("grove.no_map", "별빛 숲에서는 지도가 보이지 않아요. 아래 반딧길로 나가면 집으로 돌아가요."));
                return;
            }
            if (mapPanel == null) mapPanel = new RegionMapPanel();
            Vector2 p = Player != null ? (Vector2)Player.transform.position : Vector2.zero;
            int zone = Habitat.Map != null ? Habitat.Zone : 0;
            mapPanel.Open(Habitat.Id, zone, true, Habitat.Id, zone, p, Time);
            if (Player != null) Player.Moving = false;
            MapOpen = true;
            AudioService.PlaySfx(SoundKeys.UiOpen);
            PlayJournal.Write("지도", "서식지에서 지도 열기");
        }

        private void CloseMap()
        {
            MapOpen = false;
            AudioService.PlaySfx(SoundKeys.UiClose);
        }

        private void UpdateMap()
        {
            if (PlayInput.Map || PlayInput.Back)
            {
                CloseMap();
                return;
            }
            var cmd = mapPanel.Update(save, root.Day.NextSlot);
            if (cmd == RegionMapCommand.Home)
            {
                // 지도에서 "마을로 돌아가기": 마을 출구로 나간 것과 같은 길(Leave)로 나들이를 마친다.
                MapOpen = false;
                PlayJournal.Write("지도", "마을로 돌아가기");
                Leave();
                return;
            }
            if (cmd == RegionMapCommand.Stay)
            {
                PassTimeHere();
                return;
            }
            if (cmd != RegionMapCommand.Travel) return;
            MapOpen = false;
            PlayJournal.Write("지도", "바로 가기: " + HintText.HabitatName(mapPanel.Theme) + " " + (mapPanel.Zone + 1) + "구역");
            MoveToZone(mapPanel.Theme, mapPanel.Zone, ZoneExitKind.Next, true);
        }

        /// <summary>
        /// 지금 지역에서 시간만 보낸다: 다음 시간대로 넘기고 같은 구역을 다시 열어 그 시간대의 라비·재료가 나오게 한다.
        /// 하루 한 번 쓰는 도시락(이동에 시간이 안 흐름)은 여기서 쓰지 않는다. 시간을 보내려고 누른 것이기 때문이다.
        /// </summary>
        private void PassTimeHere()
        {
            int slot = ZoneTravelRules.StaySlot((int)Time, root.Day.NextSlot, (int)TimeSlot.Night);
            if (slot < 0) return;
            MapOpen = false;
            PlayJournal.Write("지도", "제자리에서 시간 보내기: " + HintText.TimeName(Time) + " → " + HintText.TimeName((TimeSlot)slot));
            root.Day.CurrentSlot = (TimeSlot)slot;
            root.Day.NextSlot = slot + 1;
            HabitatZoneTravel.SetStay(Player.transform.position);
            // 시간은 위에서 직접 옮겼으니 MoveToZone은 시간을 더 쓰지 않는다.
            MoveToZone(Habitat.Id, Habitat.Zone, ZoneExitKind.Next, false);
        }

        private void UpdateExplore(float dt)
        {
            if (Storm != null) Storm.Tick(dt);
            if (Sound.Raised)
            {
                // 부름은 덤불이 흔들리는 거리보다 멀리서도 된다. 악기를 든 동안에도 봐야 첫 라비를 부르기 전에 도움말이 뜬다.
                if (CheckHiddenSeen()) return;
                UpdateStance();
                return;
            }
            MovePlayer(dt);
            UpdateFootsteps(dt);
            ExitHere = Exits.Near(Player.transform.position);
            NearExit = ExitHere != null;
            CheckPoleSeen();
            CheckHiddenSeen();
            if (!CallRules.Enabled) CheckListenBroken();

            if (PlayInput.Cheer) Cheer();
            // R = 악기 꺼내기. E(살피기·줍기)와 키를 나눠 연주는 원할 때만 한다(사용자 요청: 덤불마다 연주가 템포를 끔).
            if (PlayInput.Instrument)
            {
                RaiseInstrument();
                // 노래하는 돌 곁에서는 악기를 꺼내기만 해도 돌이 노래를 시작한다. 예전엔 살피기 키로만 시작해서,
                // 악기를 먼저 꺼내면 돌이 조용하고 살피기 키는 악기를 넣어 버렸다. 부를 라비가 들리는 곳에 있으면 부르기가 먼저다.
                if (Events != null && Events.NearStone(Player.transform.position) && !HiddenTargetHears()) Events.StartStone(this);
                return;
            }
            if (CanGoHomeNow && PlayInput.GoHome)
            {
                PressGoHome();
                return;
            }
            if (!PlayInput.Interact) return;
            if (ExitHere != null)
            {
                UseExit(ExitHere);
                return;
            }
            if (CanCalmFierceHere())
            {
                if (TameBlocked(Fierce.Spec, TopOf(Fierce.Actor))) return;
                StartProbe(null, Fierce.Spec);
                return;
            }
            if (Storm != null && Storm.Interact(Player.transform.position)) return;
            if (Events != null && Events.NearStone(Player.transform.position))
            {
                RaiseInstrument();
                Events.StartStone(this);
                return;
            }
            var node = Extras.NearNode(Player.transform.position);
            if (node != null)
            {
                GatherNode(node);
                return;
            }
            var gate = Gates.Nearest(Player.transform.position);
            if (gate != null)
            {
                StartDuet(gate);
                return;
            }
            // 덤불은 E로 바로 살펴 재료·흔적을 얻는다. 가락으로 부르면 둘레 덤불이 한꺼번에 답하고 좋아하는 가락이면 두 배(보너스).
            var bush = NearestReachBush();
            if (bush != null)
            {
                InspectBush(bush);
                return;
            }
            var restBush = RestBush();
            if (restBush != null)
            {
                RestUntilTrace(restBush);
                return;
            }
            // 노래 자리(확성기)는 악기 키(R)로 꺼낸다. 안내 말풍선도 R로 보인다(PromptKeyRules).
        }

        /// <summary>
        /// 쉬어 기다릴 수 있는 흔적 덤불: 살핀 흔적 덤불 가운데 "다른 시간대에 나와요" 흔적이고, 오늘 남은 시간대에 그 라비가 나오는 곳.
        /// 저녁에 밤 흔적을 찾아도 구역을 나갔다 오면 밤이 지나 그 자리에 못 오던 문제(사용자 지적)를 푼다.
        /// </summary>
        private BushSpot RestBush()
        {
            if (Habitat.Map == null || !TraceRestRules.Enabled || !TraceRestRules.RestEnabled) return null;
            Vector2 p = Player.transform.position;
            BushSpot best = null;
            float bd = BushReachRange;
            foreach (var b in Bushes)
            {
                if (RestSlotOf(b) < 0) continue;
                float d = Vector2.Distance(p, b.Pos);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        /// <summary>그 덤불에서 쉬면 깨어날 시간대(없으면 -1).</summary>
        private int RestSlotOf(BushSpot b)
        {
            if (!b.Examined || b.TargetId != null || b.Trace == null || b.Trace.SpeciesId == null || b.Trace.Reason != AbsenceReason.WrongTime) return -1;
            var spec = MonsterCatalog.Get(b.Trace.SpeciesId);
            return spec != null ? TraceRestRules.RestSlot(root.Day.NextSlot, spec.Times) : -1;
        }

        /// <summary>그 시간대까지 쉰다: 그 사이 시간대를 써 버리고 같은 구역을 다시 열어, 쉬던 덤불에 그 라비를 숨긴다.</summary>
        private void RestUntilTrace(BushSpot b)
        {
            int slot = RestSlotOf(b);
            if (slot < 0) return;
            root.Day.CurrentSlot = (TimeSlot)slot;
            root.Day.NextSlot = slot + 1;
            HabitatZoneTravel.SetRest(b.Index, b.Trace.SpeciesId);
            // 시간은 위에서 직접 옮겼으니 MoveToZone은 시간을 더 쓰지 않는다. 같은 구역이라 도착 길은 상관없다(시작 자리는 덤불 곁).
            MoveToZone(Habitat.Id, Habitat.Zone, ZoneExitKind.Village, false);
        }

        /// <summary>E가 닿는 거리(타일). 덤불 바로 곁에서만 살핀다(가락 HearRange 3.6보다 짧다).</summary>
        public const float BushReachRange = 1.6f;

        /// <summary>E로 살필 덤불: 가장 가까운, 얻을 것이 있거나 라비가 숨은 덤불. 없으면 null.</summary>
        private BushSpot NearestReachBush()
        {
            Vector2 p = Player.transform.position;
            BushSpot best = null;
            float bd = BushReachRange;
            foreach (var b in Bushes)
            {
                if (!BushHasSomething(b)) continue;
                float d = Vector2.Distance(p, b.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = b;
                }
            }
            return best;
        }

        /// <summary>
        /// E로 덤불 하나를 살핀다. 재료·흔적은 바로 얻는다(줍기 동작). 라비가 숨은 덤불이면 흔들리기만 하고
        /// 악기 키로 좋아하는 악기를 들려 달라고 알린다(달래기는 연주로 하는 게임의 중심이라 그대로 둔다).
        /// </summary>
        // 숨는 곳 종류(SpotKind 차례: 덤불·물가·나뭇가지·바위 틈)마다 안내 글 키.
        // 왜: 나무 위 자리에도 "덤불"이라고 떠서 헷갈렸다(사용자 테스트 12-20).
        private static readonly string[] SpotListenKeys = { "habitat.prompt.listen", "habitat.prompt.listen.water", "habitat.prompt.listen.branch", "habitat.prompt.listen.crevice" };
        private static readonly string[] SpotSearchKeys = { "habitat.prompt.bush", "habitat.prompt.bush.water", "habitat.prompt.bush.branch", "habitat.prompt.bush.crevice" };
        private static readonly string[] SpotHiddenKeys = { "habitat.bush_hidden", "habitat.bush_hidden.water", "habitat.bush_hidden.branch", "habitat.bush_hidden.crevice" };

        private static string SpotKey(string[] keys, SpotKind kind)
        {
            int k = (int)kind;
            return k >= 0 && k < keys.Length ? keys[k] : keys[0];
        }

        private void InspectBush(BushSpot b)
        {
            if (b.TargetId != null && !b.Done)
            {
                // 숨은 라비 덤불에서 E를 누르면 바로 악기를 꺼낸다. 흔들기만 하고 R을 다시 누르게 하면 템포가 끊겼다.
                AudioService.PlaySfx(SoundKeys.BushRustle, 0.7f, 0.05f);
                b.RustleUntil = Elapsed + 0.6f;
                SayAt(Hud.Text(SpotKey(SpotHiddenKeys, b.Kind), "덤불 속에 라비가 숨어 있어요! 좋아하는 악기로 가락을 들려줘요."), TopOf(b.Renderer, b.Pos, 1.4f));
                RaiseInstrument();
                return;
            }
            Player.PickUp(b.Pos, false);
            int got;
            bool trace;
            Examine(b, false, out got, out trace);
        }

        // ---------- 구역 재료 자리·노래 자리 ----------

        // 안내 글 키를 미리 만들어 둔다(매 프레임 문자열 합치기를 하지 않게). TerrainNode 순서와 같다.
        private static readonly string[] NodePromptKeys = { "node.pebbles.prompt", "node.sap.prompt", "node.crystal.prompt", "node.moss.prompt" };

        private void GatherNode(HabitatZoneExtras.Node node)
        {
            int got = ZoneGatherRules.Gather(save, Habitat.Id, Habitat.Zone, node.Index, node.Kind);
            Extras.MarkTaken(node);
            if (got <= 0) return;
            var mat = ZoneGatherRules.MaterialOf(node.Kind);
            // 상점 채집 가방: Gather가 이미 넣은 몫에 하나 더(확률).
            int bag = GearShopRules.BagExtra(save, random);
            if (bag > 0)
            {
                save.AddMaterial(mat, bag);
                got += bag;
            }
            Player.PickUp(node.Pos, true);
            AudioService.PlaySfx(SoundKeys.Gather);
            var gainText = Hud.Format("habitat.gathered", "{0} +{1}", HintText.MaterialName(mat), got);
            Say(gainText);
            Gains.Add(gainText, node.Pos.x, node.Pos.y, Elapsed); // 얻은 자리 위로 떠오르게(눈이 오른쪽 아래까지 가지 않게)
            summary.Materials[(int)mat] += got;
        }

        private void PlayAtPole()
        {
            Extras.Ring(Elapsed);
            int coins = ZoneGatherRules.PlaySong(save, Habitat.Id, Habitat.Zone);
            if (coins <= 0)
            {
                SayAt(Hud.Text("zone.pole.again", "오늘은 이 구역에 이미 노래가 퍼졌어요."), PoleTop());
                PlayResult(PlayVerdict.Info, Hud.Text("play.pole_again", "노래 자리: 오늘은 이미 퍼졌어요"));
                return;
            }
            // 숨은 라비 덤불만 흔들고, 안 읽은 흔적 덤불은 초록빛으로만 알린다. 재료만 남은 덤불은 그대로.
            float until = Elapsed + ZoneGatherRules.RevealSeconds;
            foreach (var b in Bushes)
                switch (ZoneGatherRules.PoleRevealOf(b.TargetId != null && !b.Done, b.Trace != null && b.Trace.SpeciesId != null, b.Examined))
                {
                    case ZoneGatherRules.PoleReveal.Labi: b.RustleUntil = until; break;
                    case ZoneGatherRules.PoleReveal.Trace: b.TraceGlowUntil = until; break;
                }
            summary.Coins += coins;
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            PlayResult(PlayVerdict.Success, Hud.Text("play.pole_ok", "노래 자리: 성공, 노래가 퍼졌어요!"));
            SayAt(Hud.Format("zone.pole.played", "노래가 구역에 퍼져 숨은 자리가 흔들려요! 멜 +{0}", coins), PoleTop());
        }

        // ---------- 연주 자세 ----------

        /// <summary>숨은 라비가 지금 자리에서 부름이 들리는 거리 안에 있는지.</summary>
        private bool HiddenTargetHears()
        {
            var t = HiddenTarget();
            return t != null && Vector2.Distance(Player.transform.position, t.Pos) < (CallRules.Enabled ? CallRange : HabitatPhraseBook.TargetRange);
        }

        private void RaiseInstrument()
        {
            // 새로 꺼낼 때마다 머리 위 기록을 비운다(지난번에 분 토막·결과가 남아 보이던 버그).
            PlayLog.Clear();
            SongWatch = null;
            SongWatchProgress = 0;
            autoLowerAt = -1;
            Sound.Raise(save);
            // 서식지 배경음악 대신 같은 서식지의 조용한 반주(화음만)를 튼다. 토막이 그 화음에서 음을 골라 어울린다.
            AudioService.StopMusic(0.6f);
            if (Call != null && !PhrasesUseful) Sound.Hush(); // 부르기만 할 곳에서는 반주 없이 부름 곡만 들리게
            Player.Moving = false;
            Player.HoldAction(HeldAction(Sound.Instrument));
            if (HiddenTargetHears()) Tutorial.Report(TutorialSignal.BushInspected);
        }

        private void LowerInstrument()
        {
            if (!Sound.Raised) return;
            Sound.Lower();
            if (Call != null)
            {
                Call.End();
                // 부르다 말고 악기를 넣으면 "누르고 있으면 다가와요" 안내가 악기 없이 남는다. 덤불 찾기(악기 꺼내기) 안내로 되돌린다.
                // 다 불러낸 뒤에는 이미 다음 단계(Calm)라 여기 걸리지 않는다.
                if (Tutorial.Flow.Data.Stage == TutorialStage.Probe) Tutorial.Report(TutorialSignal.ProbeEnded);
            }
            blowing = false; // 켜 둔 가락도 악기를 넣으면 끝난다(걷기 시작해도 넣는다)
            if (DuetGate != null && Elapsed < DuetListenUntil) Sound.Silence(); // 합주를 그만두면 동료가 부르던 가락도 멈춘다
            targetStreak.Reset(); // 다시 꺼내면 박 시계가 새로 시작하므로 이어 불기도 처음부터
            DuetGate = null;
            // 악기를 넣으면 곡 진행도 처음부터(Sound.Recent가 비워진다).
            SongWatch = null;
            SongWatchProgress = 0;
            if (Player != null) Player.StopAction();
            PlayHabitatMusic();
        }

        /// <summary>연주 자세: 1 2 3 4(또는 칸 누르기)로 토막, Q로 악기 바꾸기, E·R·Esc나 걷기로 넣기.</summary>
        private void UpdateStance()
        {
            Player.Moving = false;
            Sound.Tick();
            if (PlayInput.Back || PlayInput.Interact || PlayInput.Instrument)
            {
                LowerInstrument();
                return;
            }
            // 어느 쪽으로든 걷기 시작하면 악기를 저절로 넣는다. 예전에는 가락 키가 D F J K라 D(오른쪽)로는 멈추지 못했다(사용자 지적 12-26).
            // 합주 중에도 걸으면 끝난다: 이제 가락 키와 이동 키가 겹치지 않아 실수로 끊길 일이 없고, 막힌 자리에서 다시 걸 수 있다.
            if (PlayInput.MoveStarted)
            {
                LowerInstrument();
                return;
            }
            if (autoLowerAt >= 0 && Elapsed >= autoLowerAt)
            {
                autoLowerAt = -1;
                LowerInstrument();
                return;
            }
            if (PlayInput.Cheer) Cheer();
            if (UpdateCall(UnityEngine.Time.deltaTime)) return;
            if (Call != null)
            {
                if (PlayInput.SwitchInstrument) SwitchCallSound();
                if (PlayInput.CallSong) NextCallSong();
            }
            else if (PlayInput.SwitchInstrument && Sound.Cycle(save))
            {
                SongWatch = null; // 악보 곡은 한 악기로 이어 불어야 한다(Cycle이 Recent를 비운다)
                SongWatchProgress = 0;
                Player.HoldAction(HeldAction(Sound.Instrument));
                Say(Hud.Format("habitat.instrument_switched", "{0} 꺼냈어요.", HintText.J(HintText.InstrumentName(Sound.Instrument), "을", "를")));
            }
            if (DuetGate != null && Vector2.Distance(Player.transform.position, DuetGate.Pos) > HabitatGates.OpenRange + 2f) DuetGate = null;
            int k = PlayInput.NotePressed;
            if (k < 0) return;
            // 이미 한 토막이 줄 서 있으면 받지 않는다(빨리 연타하면 끝없이 이어 울리던 버그).
            if (!Sound.CanQueuePhrase)
            {
                // 말없이 버리면 "눌러도 반응이 없다"로 느껴진다(사용자 지적). 왜 안 받았는지 알린다.
                PlayResult(PlayVerdict.Info, Hud.Text("play.wait_phrase", "앞 가락이 끝나면 눌러요"), "busy");
                return;
            }
            OnPhrase((PhraseKind)k);
        }

        // ---------- 연주 결과 표시 ----------

        /// <summary>방금 분 토막과 대상별 성공·실패(목동 머리 위에 그린다).</summary>
        public readonly PlayFeedbackLog PlayLog = new PlayFeedbackLog();
        /// <summary>얻은 자리 위로 떠오르는 글("갈대 +2"). HabitatScreen이 그린다.</summary>
        public readonly GainPopupLog Gains = new GainPopupLog();
        /// <summary>맞춰 가는 중인 악보 곡과 맞은 토막 수(머리 위 "바람의 노래 2/3"). 없으면 null.</summary>
        public SongId? SongWatch { get; private set; }
        public int SongWatchProgress { get; private set; }
        private bool resultThisPhrase;

        /// <summary>연주에 대한 결과 한 줄을 머리 위에 띄운다.</summary>
        public void PlayResult(PlayVerdict outcome, string text)
        {
            PlayLog.AddResult(outcome, text, Elapsed);
            resultThisPhrase = true;
        }

        /// <summary>같은 대상의 진행 줄(group)을 바꿔 쓰며 결과 줄을 띄운다. "노래하는 돌 2/3" 다음 "성공!"이면 2/3 줄은 지운다.</summary>
        public void PlayResult(PlayVerdict outcome, string text, string group)
        {
            PlayLog.AddResult(outcome, text, Elapsed, group);
            resultThisPhrase = true;
        }

        /// <summary>한 번 끝나는 놀이(노래하는 돌)를 마쳤다: 마지막 토막 소리와 성공 줄을 본 뒤 악기를 저절로 넣는다.</summary>
        public void LowerAfterEventDone()
        {
            if (Sound == null || !Sound.Raised) return;
            autoLowerAt = Elapsed + (float)(Sound.PhraseSeconds + AutoLowerRules.LowerAfterEventDone);
        }

        /// <summary>"노래하는 돌 2/4" 같은 진행 글.</summary>
        public string StepText(string key, string koName, int done, int total)
        {
            return Hud.Format(key, koName + " {0}/{1}", done, total);
        }

        /// <summary>곡 진행을 따라가며, 맞춰 가던 곡이 끊기면 실패 줄을 띄운다. Sound.Recent에 새 토막이 들어간 뒤 부른다.</summary>
        private void TrackSong()
        {
            if (SongWatch.HasValue)
            {
                var seq = SongRules.Sequence(SongWatch.Value);
                int after = SongProgressRules.Progress(Sound.Recent, seq);
                if (SongProgressRules.Broke(SongWatchProgress, after, seq.Length))
                    PlayResult(PlayVerdict.Fail, Hud.Format("play.song_broke", "{0}: 순서가 달라요", Hud.Text(SongRules.NameKey(SongWatch.Value), SongWatch.Value.ToString())));
            }
            int p;
            var best = SongProgressRules.Best(Sound.Recent, save.KnownSongs, out p);
            // 다 맞은 곡은 CheckSong이 "성공"을 띄운다. 맞춰 가는 중일 때만 진행을 보인다.
            if (best.HasValue && p < SongRules.Sequence(best.Value).Length)
            {
                SongWatch = best;
                SongWatchProgress = p;
            }
            else
            {
                SongWatch = null;
                SongWatchProgress = 0;
            }
        }

        /// <summary>목동이 토막 하나를 불었다. 가까운 것부터 듣는다: 합주 → 돌·무리 → 흔적 → 숨은 괴물·덤불.</summary>
        private void OnPhrase(PhraseKind kind)
        {
            if (Call != null) Call.StopSong(); // 가락 키를 치면 부름 곡은 비키고 반주가 돌아온다
            // 동료·돌이 부르는 중에 대답하면 남은 부름은 멈춘다(내 가락과 겹쳐 들리지 않게).
            if (DuetGate != null ? Elapsed < DuetListenUntil : Events != null && Events.AnswersEarly(kind))
            {
                Sound.Silence();
                DuetListenUntil = Elapsed;
            }
            Sound.Play(kind, Elapsed);
            PlayLog.AddPhrase(kind, Elapsed);
            resultThisPhrase = false;
            autoLowerAt = -1; // 이어서 분 토막이 있으면 앞 토막의 "넣기 예약"은 취소한다
            bool duet = DuetGate != null;
            if (duet || (Events != null && Events.StoneBusy))
            {
                // 합주·돌 가락을 따라 부르는 동안은 악보 곡 진행("바람의 노래 2/3")·곡 실패 줄을 띄우지 않는다.
                // 돌 가락 칸과 다른 진행 글이 함께 떠서, 돌을 성공했는데 2/3처럼 보였다(사용자 지적).
                SongWatch = null;
                SongWatchProgress = 0;
            }
            else
            {
                TrackSong();
                CheckSong();
            }
            // 동료 라비가 듣고 답한다. 연주를 들을 다른 것이 가까이 있으면 답하지 않는다(CompanionsReact).
            if (CompanionMusic != null) CompanionMusic.OnPhrase(Sound.LastStartDsp);
            bool handled = HearPhrase(kind);
            var t = HiddenTarget();
            bool targetNear = t != null && Vector2.Distance(Player.transform.position, t.Pos) < HabitatPhraseBook.TargetRange;
            if (AutoLowerRules.ShouldLower(duet, handled, resultThisPhrase, SongWatch.HasValue, targetNear))
            {
                // 얻을 것이 없으면 토막 소리가 끝난 뒤 악기를 저절로 넣는다(사용자 요청). 이유를 머리 위에 분명히 적는다.
                PlayResult(PlayVerdict.Info, Hud.Text("play.nothing_lower", "근처에 얻을 것이 없어 악기를 넣어요"));
                Say(Hud.Text("play.nothing_lower", "근처에 얻을 것이 없어 악기를 넣어요")); // 넣은 뒤 머리 위 줄은 지워지니 알림 칸에도 남긴다
                autoLowerAt = Elapsed + (float)(Sound.PhraseSeconds + AutoLowerRules.LowerAfterPhrasePadding);
            }
            else if (!resultThisPhrase && !SongWatch.HasValue && !handled)
                PlayResult(PlayVerdict.Info, Hud.Text("play.nobody", "근처에 연주에 답할 것이 없어요"));
        }

        // 얻을 것이 없을 때 악기를 넣을 시각(Elapsed 기준). 음수면 예약 없음.
        private float autoLowerAt = -1;

        /// <summary>토막을 들려준다. 합주나 사건(돌·무리)이 토막을 받았으면 true(그때는 악기를 저절로 넣지 않는다).</summary>
        private bool HearPhrase(PhraseKind kind)
        {
            if (DuetGate != null)
            {
                DuetPhrase(kind);
                return true;
            }
            if (Events != null && Events.OnPhrase(this, save, random, kind)) return true;
            Vector2 p = Player.transform.position;
            int mark = Trail != null ? Trail.NearestReadable(p, (float)PhraseReach) : -1;
            if (mark >= 0) ReadTrail(mark, kind);
            // 새 부르기에서는 재료를 E로만 얻고(파밍 중에 시끄럽다는 사용자 소감) 숨은 라비는 부름 키로만 부른다.
            if (CallRules.Enabled) return false;
            GatherByPhrase(kind);
            var t = HiddenTarget();
            if (t != null && Vector2.Distance(p, t.Pos) < AbilityRules.HearRange(HabitatPhraseBook.TargetRange, HasAbility(CompanionAbility.Reach))) ListenTarget(t);
            return false;
        }

        /// <summary>가락이 닿는 덤불이 모두 답한다: 재료가 떨어지고 흔적이 드러난다. 오늘 덤불이 좋아하는 토막이면 재료가 두 배.</summary>
        private void GatherByPhrase(PhraseKind kind)
        {
            Vector2 p = Player.transform.position;
            bool favorite = kind == BushFavorite;
            bool any = false;
            int materials = 0, traces = 0;
            foreach (var b in Bushes)
            {
                if (b.TargetId != null && !b.Done) continue; // 숨은 괴물 덤불은 악기로 따로 듣는다
                // 이미 살펴 다 준 덤불은 다시 답하지 않는다. 예전에는 흔적 덤불이 토막마다 흔들리며 같은 흔적 글을 되풀이했다.
                if (!EncounterRules.BushAnswersPhrase(b.Examined, VillageRules.IsSpotGathered(save, Habitat.Id, Habitat.SpotOffset + b.Index))) continue;
                if (Vector2.Distance(p, b.Pos) > PhraseReach) continue;
                int got;
                bool trace;
                // 빈 덤불은 답하지 않는다(사용자 지적: "답했다"는 무언가 있을 때만). 살핀 것으로만 적는다.
                if (!Examine(b, favorite, out got, out trace)) continue;
                any = true;
                materials += got;
                if (trace) traces++;
            }
            // 덤불이 연주에 답하면 노래 기운 +1(토막 하나에 한 번). E로 살피기만 하면 차지 않는다: 연주가 이 게임의 중심이라서.
            if (any) summary.SongEnergy += RanchWorkRules.GainEnergy(save, RanchWorkRules.EnergyFromBush);
            if (materials > 0) PlayResult(PlayVerdict.Success, favorite
                ? Hud.Format("play.bush_fav_n", "덤불: 좋아하는 가락! 재료 +{0}", materials)
                : Hud.Format("play.bush_n", "덤불: 재료 +{0}", materials));
            if (traces > 0) PlayResult(PlayVerdict.Success, Hud.Text("play.bush_trace", "덤불: 라비 흔적을 찾았어요"));
            // 좋아하는 가락이 아닌 토막으로 처음 재료를 얻으면 한 번 귀띔한다: 다른 토막을 불어 볼 이유(연주가 이 게임의 재미).
            if (any && !favorite && !favoriteFound && !favoriteHinted)
            {
                favoriteHinted = true;
                Say(Hud.Text("habitat.bush_favorite_hint", "덤불은 오늘 좋아하는 가락이 하나 있어요. 다른 토막으로 불면 재료가 두 배로 떨어질지도 몰라요."));
            }
            if (any && favorite && !favoriteFound)
            {
                favoriteFound = true;
                Reward(Hud.Format("habitat.bush_favorite", "덤불이 {0} 가락을 좋아해요! 재료가 두 배로 떨어져요.", PhraseName(kind)));
            }
        }

        /// <summary>방금 분 토막이 닿는 거리(타일). 동료가 따라 불렀으면 더 멀리 닿는다(CompanionMusicRules.EchoHearRange).</summary>
        private double PhraseReach { get { return AbilityRules.HearRange(CompanionMusic != null ? CompanionMusic.HearRange : HabitatPhraseBook.HearRange, HasAbility(CompanionAbility.Reach)); } }

        /// <summary>악기를 들었을 때 발밑에 그리는 범위 원의 반지름(타일). 바람참새(Reach)가 있으면 넓다. 실제 닿는 거리와 같게 둔다.</summary>
        public double PlayRingRange { get { return AbilityRules.HearRange(HabitatPhraseBook.HearRange, HasAbility(CompanionAbility.Reach)); } }

        private bool favoriteFound;
        private bool favoriteHinted;

        public static string PhraseName(PhraseKind k)
        {
            string ko;
            switch (k)
            {
                case PhraseKind.Swell: ko = "포근한 화음"; break;
                case PhraseKind.Bounce: ko = "통통 가락"; break;
                case PhraseKind.Trill: ko = "반짝 떨림"; break;
                default: ko = "내려오는 가락"; break;
            }
            return Hud.Text(HabitatPhraseBook.NameKey(k), ko);
        }

        // 숨은 괴물에게 들려준 악기 기록(덤불마다 새로). 틀린 악기는 경계를 올린다.
        private InstrumentProbe targetProbe;
        private BushSpot targetProbeFor;
        // 좋아하는 악기로 이어 분 토막 수(덤불마다 새로). 몇 토막 이상 이어야 라비가 나온다(HiddenListenRules).
        private readonly PhraseStreak targetStreak = new PhraseStreak();
        private int listenNeed;

        /// <summary>지금 이어 불기를 받고 있는 숨은 덤불(없으면 null). 화면이 그 위에 진행 방울을 그린다.</summary>
        public BushSpot ListenBush { get { return targetStreak.Count > 0 ? targetProbeFor : null; } }
        public PhraseStreak ListenStreak { get { return targetStreak; } }
        public int ListenNeed { get { return listenNeed; } }

        /// <summary>숨은 라비가 좋아하는 악기를 알면 그 악기(도감 또는 이번에 알아냄), 모르면 null.</summary>
        public Instrument? KnownLikedInstrument(BushSpot b)
        {
            if (b == null || b.TargetId == null) return null;
            var spec = MonsterCatalog.Get(b.TargetId);
            if (spec == null) return null;
            if (save.DexFor(spec.Id).KnowsInstrument) return spec.LikedInstrument;
            if (targetProbeFor == b && targetProbe != null && targetProbe.Found.HasValue) return targetProbe.Found.Value;
            return null;
        }

        /// <summary>오늘 덤불이 좋아하는 가락을 알아냈는지(발밑 키에 표시한다).</summary>
        public bool BushFavoriteKnown { get { return favoriteFound; } }

        /// <summary>
        /// 이어 불던 중 마감 박이 지나면 끊겼다고 그 덤불 위에 알린다. 예전엔 조용히 처음부터 다시 세서
        /// 왜 안 나오는지 알 수 없었다(사용자 지적).
        /// </summary>
        private void CheckListenBroken()
        {
            if (targetStreak.Count <= 0 || Sound == null || !Sound.Raised) return;
            if (!targetStreak.Expired(Sound.BeatPosition)) return;
            int had = targetStreak.Count;
            var b = targetProbeFor;
            targetStreak.Reset();
            if (b == null) return;
            SayAt(Hud.Text("hidden.broken", "가락이 끊겼어요. 처음부터 다시 이어 불어요."), TopOf(b.Renderer, b.Pos, 1.4f));
            PlayJournal.Write("숨은라비", "이어 불기 끊김 " + had + "/" + listenNeed);
        }

        /// <summary>숨은 라비 덤불이 처음 화면에 완전히 보일 때 한 번 부르기 도움말 카드를 부른다(CheckHiddenSeen).</summary>
        private bool hiddenReported;

        /// <summary>이 나들이에 사나운 라비 도움말을 이미 불렀는지.</summary>
        private bool fierceCardAsked;

        /// <summary>이 나들이에 "목장이 가득 찼어요" 안내를 이미 띄웠는지(숨은 라비 덤불 앞에서 한 번만).</summary>
        private bool ranchFullWarned;

        private bool CheckHiddenSeen()
        {
            if (hiddenReported) return false;
            // 이미 라비를 불러 본 사람에게 뒤늦게 가르치지 않는다(세 번째 라비에서야 뜬 버그).
            if (CallRules.Enabled && HasTamedAny()) { hiddenReported = true; return false; }
            if (Call != null && Call.Active) return false; // 부르는 도중에 창이 가로막지 않게
            var t = HiddenTarget();
            if (t == null) return false;
            float range = HiddenIntroRules.SeenRange(CallRules.Enabled, Sound.Raised, RustleRange, Call != null ? CallRange : 0f, (float)HabitatPhraseBook.TargetRange);
            if (Vector2.Distance(Player.transform.position, t.Pos) > range) return false;
            // 덤불 그림 전체가 HUD에 가리지 않고 보일 때만. 안 보이면 다음 프레임에 다시 본다.
            if (!FullyInView(t.Renderer)) return false;
            hiddenReported = true;
            t.RustleUntil = Elapsed + 3f; // 카드가 "흔들리는 덤불"을 말하니, 멀리서 악기를 꺼냈어도 흔들려 보이게
            // 받는 곳: TutorialFlow.OnSignal(HiddenBushSeen) → 한 번 카드 "tutorial.once.hidden".
            BrambleSong.Guide.Tutorial.Report(TutorialSignal.HiddenBushSeen);
            return true;
        }

        private bool HasTamedAny()
        {
            foreach (var d in save.Dex) if (d.Caught) return true;
            return false;
        }

        /// <summary>숨은 괴물 덤불 앞에서 분 가락: 좋아하는 악기면 모습을 드러내 달래기가 열린다.</summary>
        private void ListenTarget(BushSpot b)
        {
            var spec = MonsterCatalog.Get(b.TargetId);
            // 목장이 가득 차도 연주·숨은 라비 부르기는 막지 않는다. 예전에는 여기서 돌아가 버려 토막마다 경고만 뜨고
            // 연주 자체가 안 되는 것처럼 보였다(사용자 테스트 12-20). 테이밍하면 결과 창이 "숲으로 돌려보냈어요(도감엔 적힘)"로 끝난다.
            // 경고는 이 나들이에 한 번만 띄운다(토막마다 같은 말이 쌓이지 않게).
            if (!ranchFullWarned && !VillageRules.HasRanchRoom(save))
            {
                ranchFullWarned = true;
                Warn(Hud.Text("habitat.ranch_full_play", "목장이 가득 찼어요. 테이밍해도 데려갈 수 없지만 도감에는 적혀요."));
            }
            if (TameBlocked(spec, TopOf(b.Renderer, b.Pos, 1.4f))) return;
            if (targetProbeFor != b)
            {
                targetProbeFor = b;
                targetProbe = new InstrumentProbe(spec, save.DexFor(spec.Id).KnowsInstrument);
                targetStreak.Reset();
                Tutorial.Report(TutorialSignal.BushInspected);
            }
            var inst = Sound.Instrument;
            // 도감으로 이미 아는 악기가 아니면 벌 없이 알려 준다(아는 걸 또 틀리게 하지 않게).
            if (targetProbe.Found.HasValue && targetProbe.Found.Value != inst)
            {
                targetStreak.Reset(); // 다른 악기로 불면 이어 불기가 끊긴다
                bool owned = save.OwnedInstruments.Contains(targetProbe.Found.Value);
                PlayResult(PlayVerdict.Fail, Hud.Format("play.target_other", "숨은 라비: {0} 좋아해요", HintText.J(HintText.InstrumentName(targetProbe.Found.Value), "을", "를")));
                Warn(owned
                    ? Hud.Format("habitat.known_switch", "이 라비는 {0} 좋아해요. [{1}]로 악기를 바꿔요.", HintText.J(HintText.InstrumentName(targetProbe.Found.Value), "을", "를"), PlayInput.KeyName("SwitchInstrument"))
                    : Hud.Format("habitat.need_instrument", "이 라비는 {0} 좋아해요. 마을 악기 공방에서 만들어 오세요.", HintText.J(HintText.InstrumentName(targetProbe.Found.Value), "을", "를")));
                return;
            }
            var r = targetProbe.Try(inst, save.OwnedInstruments);
            switch (r)
            {
                case ProbeResult.Liked:
                    {
                        // 토막 하나로는 안 나온다: 끊지 않고 정해진 토막 수만큼 들려줘야 한다. 그동안 덤불이 흔들려 듣고 있음을 보인다.
                        int need = GearShopRules.RequiredPhrases(save, spec.Grade); // 메아리 방울이 있으면 한 토막 덜
                        // 박 기준으로 센다: 앞 토막이 끝난 박 + 2박 안에 시작하면 이어진다(화면 박 점·덤불 위 막대와 같은 기준).
                        int heard = targetStreak.HearAtBeat(Sound.LastStartBeat);
                        listenNeed = need;
                        PlayJournal.Write("숨은라비", spec.Id + " " + HintText.InstrumentName(inst) + " 이어 불기 " + heard + "/" + need);
                        if (heard < need)
                        {
                            b.RustleUntil = Elapsed + (float)(Sound.PhraseSeconds + 0.3);
                            PlayResult(PlayVerdict.Info, Hud.Format("play.target_listen", "숨은 라비가 귀를 기울여요 {0}/{1}", heard, need));
                            if (heard == 1) Say(Hud.Format("habitat.keep_playing", "라비가 듣고 있어요. 끊지 말고 {0}토막 이어서 들려줘요.", need));
                            break;
                        }
                    }
                    targetStreak.Reset();
                    AudioService.PlaySfx(SoundKeys.ProbeRight);
                    PlayResult(PlayVerdict.Success, Hud.Text("play.target_ok", "숨은 라비: 성공, 모습을 드러냈어요!"));
                    save.DexFor(spec.Id).KnowsInstrument = true;
                    Tutorial.Report(TutorialSignal.InstrumentFound);
                    LowerInstrument();
                    ActiveBush = b;
                    CalmSpec = spec;
                    Probe = null;
                    targetProbeFor = null;
                    StartCalm(inst);
                    ShowLikedHeadline(inst);
                    break;
                case ProbeResult.NoReaction:
                    targetStreak.Reset();
                    PlayJournal.Write("숨은라비", spec.Id + " 반응 없음: " + HintText.InstrumentName(inst));
                    AudioService.PlaySfx(SoundKeys.ProbeWrong);
                    PlayResult(PlayVerdict.Fail, Hud.Format("play.target_no", "숨은 라비: {0}에는 반응이 없어요", HintText.InstrumentName(inst)));
                    if (AddTargetAlert(b)) return;
                    Warn(Hud.Format("habitat.no_reaction_switch", "{0}에는 반응이 없어요. [{1}]로 다른 악기를 꺼내 봐요.", HintText.InstrumentName(inst), PlayInput.KeyName("SwitchInstrument")));
                    break;
                case ProbeResult.NoOwnedInstrumentFits:
                    AudioService.PlaySfx(SoundKeys.ProbeWrong);
                    PlayResult(PlayVerdict.Fail, Hud.Text("play.target_none", "숨은 라비: 가진 악기로는 반응이 없어요"));
                    if (AddTargetAlert(b)) return;
                    var dex = save.DexFor(spec.Id);
                    if (!dex.HintKeys.Contains("hint.needs_instrument")) dex.HintKeys.Add("hint.needs_instrument");
                    Warn(Hud.Text("habitat.no_instrument_fits", "가진 악기로는 반응이 없어요. 다른 악기가 필요해요(마을 악기 공방)."));
                    break;
            }
        }

        /// <summary>숨은 괴물에게 틀린 악기를 들려주면 경계가 오른다. 다 차서 달아나면 true.</summary>
        private bool AddTargetAlert(BushSpot b)
        {
            ExploreAlert = System.Math.Min(AlertGauge.Max, ExploreAlert + AlertPenalty.WrongInstrumentProbe * Modifiers().Multiplier);
            if (ExploreAlert < AlertGauge.Max) return false;
            LowerInstrument();
            targetProbeFor = null;
            TargetFlees(b, Hud.Text("habitat.fled_probe", "엉뚱한 소리에 놀라 라비가 달아났어요."));
            return true;
        }

        // ---------- 악보 곡 ----------

        // 곡마다 이번 방문에 이미 불었는지(효과는 한 번만). 크기는 SongId 수.
        private readonly bool[] songUsed = new bool[4];
        /// <summary>바람의 노래: 숨은 괴물 덤불이 어디서든 흔들려 보인다.</summary>
        public bool WindSong { get; private set; }
        /// <summary>풍요의 노래: 덤불 재료 +1.</summary>
        private int plentyBonus;
        /// <summary>달빛 자장가: 사나운 괴물이 덜 알아챈다.</summary>
        public bool MoonSong { get; private set; }

        /// <summary>방금 분 토막들의 끝이 아는 악보 곡이면 곡의 힘이 생긴다(방문마다 곡 하나에 한 번).</summary>
        private void CheckSong()
        {
            var id = SongRules.Match(Sound.Recent, save.KnownSongs);
            if (!id.HasValue) return;
            Sound.Recent.Clear();
            // 샛길 곁에서 부른 곡은 덤불에 덮인 샛길을 연다(곡 효과를 이미 썼어도 열린다).
            var side = Exits.SideOpened ? null : Exits.SideNear(Player.transform.position, SideSongRange);
            if (side != null)
            {
                Exits.SideOpened = true;
                AudioService.PlaySfx(SoundKeys.CalmHarmony);
                Vector2 sign = HabitatExits.SignSpot(side);
                SayAt(Hud.Text("zone.side.opened", "곡에 맞춰 덤불이 갈라지며 샛길이 열렸어요!"), new Vector2(sign.x, sign.y + 2.2f));
                PlayResult(PlayVerdict.Success, Hud.Text("play.side_ok", "샛길: 성공, 길이 열렸어요!"));
            }
            // 노래 자리(확성기 기둥) 곁에서 부른 곡은 구역에 퍼져 숨은 자리가 모두 흔들린다(구역마다 하루 한 번).
            if (Extras.NearPole(Player.transform.position)) PlayAtPole();
            int i = (int)id.Value;
            string name = Hud.Text(SongRules.NameKey(id.Value), id.Value.ToString());
            PlayResult(PlayVerdict.Success, Hud.Format("play.song_ok", "{0} 연주 성공!", name));
            if (i < songUsed.Length && songUsed[i])
            {
                Warn(Hud.Format("song.already", "{0}는 이번엔 이미 불었어요.", name));
                return;
            }
            // 메아리 노래: 흔적 라비 한 마리를 불러온다. 부를 라비·숨을 덤불이 없으면 곡을 쓴 것으로 치지 않는다.
            if (id.Value == SongId.Echo && !EchoCallsTraced()) return;
            if (i < songUsed.Length) songUsed[i] = true;
            switch (id.Value)
            {
                case SongId.Wind: WindSong = true; break;
                case SongId.Plenty: plentyBonus = SongRules.PlentyBonus; break;
                case SongId.Moon: MoonSong = true; break;
                case SongId.Echo: break; // EchoCallsTraced가 이미 라비를 숨겼다
            }
            AudioService.PlaySfx(SoundKeys.CalmHarmony);
            Reward(Hud.Format("song.played", "{0}! {1}", name, Hud.Text(SongRules.EffectKey(id.Value), "")));
        }

        /// <summary>
        /// 메아리 노래(사용자 결정): 이 지역에서 흔적을 읽은 라비 가운데 지금 나올 수 있는 한 마리가 EchoChance 확률로
        /// 이 구역 덤불 하나(라비가 숨은 적 없는 덤불, 다 살핀 덤불이어도 된다)에 숨는다. 덤불이 오래 흔들리고 위에 표시가 뜬다.
        /// 부를 라비가 없거나 덤불이 없거나 확률에서 빠지면 까닭을 알리고 false(곡을 쓴 것으로 치지 않는다).
        /// </summary>
        private bool echoTried;

        private bool EchoCallsTraced()
        {
            var hidden = new List<string>();
            foreach (var b in Bushes) if (b.TargetId != null && !b.Done) hidden.Add(b.TargetId);
            string pick = Habitat.Map == null ? null : TraceRestRules.EchoPick(TraceRestRules.TracedIn(save, Habitat.Id, Habitat.Zone), hidden,
                id => { var sp = MonsterCatalog.Get(id); var why = sp != null ? EncounterRules.Eligibility(sp, Habitat.Id, visitCtx) : null; return why != null && why.Count == 0; });
            if (pick == null)
            {
                Warn(Hud.Text("song.echo.none", "이 지역에서 흔적을 읽은 라비 중 지금 나올 수 있는 라비가 없어요."));
                return false;
            }
            var free = new List<BushSpot>();
            foreach (var b in Bushes) if (b.TargetId == null) free.Add(b); // 라비가 숨었던 자리는 쓰지 않는다
            if (free.Count == 0)
            {
                Warn(Hud.Text("song.echo.no_bush", "라비가 숨을 덤불이 없어요."));
                return false;
            }
            // 실패하면 이 구역 방문에서는 다시 굴리지 못한다(계속 다시 불면 결국 100%가 된다). 다른 구역·쉬고 나면 새 방문이라 다시 된다.
            if (echoTried)
            {
                Warn(Hud.Text("song.echo.tried", "이 지역에서는 메아리가 다시 닿지 않아요. 다른 지역에 가거나 쉬고 나서 불어 보세요."));
                return false;
            }
            echoTried = true;
            // 난수는 늘 두 번 뽑는다(성공·실패와 상관없이 뒤 결과가 같게).
            bool hit = random.NextDouble() < TraceRestRules.EchoChance;
            var best = free[(int)(random.NextDouble() * free.Count) % free.Count];
            if (!hit)
            {
                Warn(Hud.Format("song.echo.missed", "메아리가 {0}에게 닿지 않았어요. 다른 지역에 가거나 쉬고 나서 다시 불어 보세요.", HintText.MonsterName(pick)));
                PlayJournal.Write("곡", "메아리 노래: " + pick + " 불러오기 실패");
                return false;
            }
            best.TargetId = pick;
            best.Done = false;
            best.RustleUntil = Elapsed + 10f;
            Gains.Add(Hud.Text("gain.herd_straggler", "여기 숨었어요!"), best.Pos.x, best.Pos.y, Elapsed);
            Reward(Hud.Format("song.echo.called", "메아리를 듣고 {0}가 덤불에 숨어들었어요! 흔들리는 덤불을 찾아보세요.", HintText.MonsterName(pick)));
            PlayJournal.Write("곡", "메아리 노래: " + pick + " 불러옴");
            return true;
        }

        /// <summary>아직 숨어 있는 라비 덤불 자리들. 반딧불이 날아가 앉을 곳(부르는 쪽 목록을 채워 새 메모리를 안 쓴다).</summary>
        public void HiddenSpots(System.Collections.Generic.List<Vector2> into)
        {
            into.Clear();
            foreach (var b in Bushes)
                if (b.TargetId != null && !b.Done) into.Add(b.Pos);
        }

        /// <summary>숨은 라비 덤불이 이번 방문 동안 어디서든 흔들려 보이게 한다.</summary>
        public void ShowAllHidden()
        {
            WindSong = true;
        }

        /// <summary>노래하는 돌·무리·흔적 끝 괴물에게서 새 가락을 듣는다. 마을 악기 공방에서 악보로 만들 수 있다.</summary>
        public void HearSong(HabitatEventKind source)
        {
            var id = SongRules.HearFrom(source, save, random);
            if (!id.HasValue) return;
            // 노래하는 돌에서 처음 들은 가락만 경험치(가락 수가 정해져 있어 되풀이로 올릴 수 없다).
            if (SongRules.MarkHeard(save, id.Value) && source == HabitatEventKind.SingingStone) ShepherdLevelRules.Gain(save, ShepherdLevelRules.StoneExp);
            summary.NewSongs++;
            Reward(Hud.Format("song.heard", "새 가락을 들었어요: {0}. 마을 악기 공방에서 악보로 만들 수 있어요.", Hud.Text(SongRules.NameKey(id.Value), id.Value.ToString())));
            root.StoreSave();
            // 처음 들었을 때 한 번: 이 가락을 어디에 쓰는지 카드로 알린다(사용자: 돌이 가르쳐 준 음을 어디서 쓰는지 모르겠다).
            // 카드에는 방금 들은 곡의 이름·효과를 보여 준다(다른 곡 이름은 넣지 않는다, 사용자 12-17).
            BrambleSong.Guide.Tutorial.Report(TutorialSignal.SongHeard, SongRules.NameKey(id.Value), SongRules.EffectKey(id.Value));
        }

        /// <summary>사건에서 얻은 것을 "다녀왔어요" 창에 더한다.</summary>
        public void NoteEventReward(EventReward r)
        {
            summary.Coins += r.Coins;
            foreach (var m in r.Materials) summary.Materials[(int)m.Kind] += m.Amount;
            root.StoreSave();
        }

        // ---------- 동료와 합주(막힌 자리) ----------

        private void StartDuet(HabitatGates.Gate gate)
        {
            var party = HabitatGates.Party(Companions);
            if (!GateRules.CanOpen(gate.Spot.Kind, party))
            {
                // 못 연다: 무엇이 필요한지만 알려 준다(눌렀을 때 결과가 보이게, 작업 규칙 10번).
                AudioService.PlaySfx(SoundKeys.BushRustle, 0.6f, 0.05f);
                NotifyAt(HabitatGates.NeedText(gate.Spot.Kind) + BoulderBest(gate.Spot.Kind), GatePoint(gate), NoticeTone.Warn);
                return;
            }
            RaiseInstrument();
            DuetGate = gate;
            DuetCall = HabitatPhraseBook.CompanionCall(gate.Spot.Kind);
            DuetWrongIndex = -1;
            CallDuet();
            PlayJournal.Write("합주", gate.Spot.Kind + " 시작");
        }

        /// <summary>
        /// 동료가 몸짓과 함께 두 토막을 부른다. 부르는 중에도 대답을 받는다: 누를 키가 처음부터 칸에 보이는데
        /// 다 부를 때까지(약 3.5초) 누른 키를 버려서, 맞게 눌러도 반응이 없었다(사용자 지적 12-26).
        /// 안내는 합주 칸 하나로만 한다. 동료 머리 위 말풍선·결과 줄까지 띄우니 같은 말이 셋이라 서로 겹쳤다.
        /// </summary>
        private void CallDuet()
        {
            DuetAnswered = 0;
            var helper = HabitatGates.HelperFor(DuetGate.Spot.Kind, Companions);
            double wait = 0;
            for (int i = 0; i < DuetCall.Length; i++) 
            {
                wait = Sound.Voice(DuetCall[i], 1 + i * HabitatPhraseBook.PhraseBeats);
                if (i < duetAt.Length) duetAt[i] = Elapsed + (float)wait;
            }
            DuetListenUntil = Elapsed + (float)(wait + Sound.PhraseSeconds * 0.75);
            if (helper != null)
            {
                helper.Actor.FacingX = Mathf.Sign(Player.transform.position.x - helper.Actor.transform.position.x);
                helper.Actor.PlayAction("attack", 0.4f);
                DuetTitle = Hud.Format("gate.duet.follow", "{0} 따라 눌러요", HintText.J(HintText.MonsterName(helper.Spec.Id), "을", "를"));
            }
        }

        /// <summary>합주에서 지금 동료가 부르는 칸. 안 부르는 중이면 -1.</summary>
        public int DuetSinging
        {
            get
            {
                if (DuetCall == null || Elapsed >= DuetListenUntil) return -1;
                int at = -1;
                for (int i = 0; i < DuetCall.Length && i < duetAt.Length; i++) if (Elapsed >= duetAt[i]) at = i;
                return at;
            }
        }

        private void DuetPhrase(PhraseKind kind)
        {
            bool wrong;
            int wrongAt = DuetAnswered;
            DuetAnswered = EchoAnswerRules.Next(DuetCall, DuetAnswered, kind, out wrong);
            PlayJournal.Write("합주", kind + (wrong ? " 틀림 " : " 맞음 ") + DuetAnswered + "/" + DuetCall.Length);
            if (wrong)
            {
                DuetWrongIndex = wrongAt;
                DuetWrongKind = kind;
                AudioService.PlaySfx(SoundKeys.CalmMiss, 0.5f);
                CallDuet();
                return;
            }
            DuetWrongIndex = -1;
            if (DuetAnswered < DuetCall.Length) return; // 맞힌 칸이 초록으로 켜진다
            var gate = DuetGate;
            LowerInstrument();
            AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.7f);
            OpenGate(gate);
        }

        /// <summary>바위 경고 뒤에 붙일 "지금 가장 센 힘" 줄. 동료가 없거나 바위가 아니면 빈 글.
        /// 왜: 힘이 3→4로 올라도 못 미는 까닭(5 이상 필요)을 바로 알 수 있게(사용자 지적).</summary>
        private string BoulderBest(GateKind kind)
        {
            if (kind != GateKind.Boulder || Companions.Count == 0 || GateRules.BoulderNeedsStrongSpecies) return "";
            return "\n" + Hud.Format("gate.boulder.best", "지금 데려온 동료 중 가장 센 힘은 {0}이에요.", HabitatGates.Party(Companions).MaxAttack);
        }

        /// <summary>막힌 자리 말풍선 꼬리 자리(그림 위 끝).</summary>
        private static Vector2 GatePoint(HabitatGates.Gate gate)
        {
            return TopOf(gate.Renderer, gate.Pos, 2f);
        }

        // ---------- 흔적 길 ----------

        /// <summary>흔적 곁에서 분 가락에 메아리가 답한다: 다음 흔적이 같은 토막으로 되울리며 드러난다.</summary>
        private void ReadTrail(int mark, PhraseKind kind)
        {
            AudioService.PlaySfx(SoundKeys.Clue);
            Sound.Voice(kind, HabitatPhraseBook.PhraseBeats);
            PlayResult(PlayVerdict.Success, Hud.Text("play.trail", "흔적: 메아리가 답했어요"));
            TrailNoteHere(Trail.Read(mark, save));
            // 첫 흔적은 오늘 덤불이 좋아하는 가락도 알려 준다(흔적을 따라가는 보람).
            if (Call == null && mark == 0 && !favoriteFound) // 새 부르기에서는 연주로 재료를 얻지 않아 좋아하는 가락도 쓰이지 않는다
            {
                favoriteFound = true;
                Reward(Hud.Format("trail.bush_favorite", "메아리 속에 덤불이 좋아하는 {0} 가락이 섞여 있어요.", PhraseName(BushFavorite)));
            }
            if (!Trail.Finished) return;
            // 끝 덤불에 금빛 변종이 숨어든다. 이제부터는 보통 숨은 괴물과 같은 길(흔들림, 발소리 경계, 악기, 달래기)을 탄다.
            var den = Bushes[Trail.Plan.DenSpotIndex];
            den.TargetId = Trail.Plan.SpeciesId;
            den.IsTrailDen = true;
            den.Done = false;
            DecideTrailBoss(den);
        }

        /// <summary>
        /// 흔적 끝 덤불에 우두머리가 나올지 정한다. 조건이 모자라면 보통 라비가 숨고, 덤불 위에 모자란 조건 하나를 띄운다.
        /// </summary>
        // 시험용(F10): 우두머리 출현 조건 무시. 테스터 버전의 시험 키로만 켠다.
        private bool devBossAnyway;

        /// <summary>시험용(F11): 켜 두면 다음에 들어가는 보통 구역(1·3구역)에 별똥별이 꼭 떨어진다. 구역을 옮기면 화면을 새로 만들어 static에 둔다.</summary>
        [NoAutoStaticsCleanup] // 아래 ResetStatics가 Play마다 되돌린다(빠른 Play, 작업 규칙)
        public static bool DevForceMeteor;

        /// <summary>시험용(F12): 켜 두면 테이밍한 라비가 늘 루미(색 다른 변종)가 된다. 결과 창 털빛 연출·빛 알갱이 확인용.</summary>
        [NoAutoStaticsCleanup] // 아래 ResetStatics가 Play마다 되돌린다(빠른 Play, 작업 규칙)
        public static bool DevForceLumi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { DevForceMeteor = false; DevForceLumi = false; }

        private void DecideTrailBoss(BushSpot den)
        {
            den.IsBossDen = false;
            // 시험 키(F10)로 다시 정할 때 앞에서 바꿔 둔 우두머리 종을 흔적 라비로 되돌린 뒤 다시 정한다.
            if (Trail != null && Trail.Plan != null) den.TargetId = Trail.Plan.SpeciesId;
            if (!TrailBossRules.Enabled) return;
            // 조건(악기·레벨)은 흔적 라비가 아니라 그 서식지 우두머리 종(TrailBossRules.SpeciesFor)을 기준으로 본다.
            var spec = MonsterCatalog.Get(TrailBossRules.SpeciesFor(Habitat.Id));
            bool tutorialDone = !Tutorial.Enabled || Tutorial.Flow.IsDone;
            int companions = 0;
            for (int i = 0; i < Companions.Count; i++) if (!Companions[i].Down) companions++;
            bool owns = spec != null && save.OwnedInstruments.Contains(spec.LikedInstrument);
            var gate = TrailBossRules.Gate(Habitat.Id, tutorialDone, companions, save.ConcertsDone, owns, ShepherdLevelRules.Level(save));
            if (devBossAnyway) gate = BossGate.Ready;
            PlayJournal.Write("보스", "출현 조건 " + gate);
            var top = den.Pos + Vector2.up * 1.2f;
            if (gate == BossGate.Ready && spec != null)
            {
                den.IsBossDen = true;
                den.TargetId = spec.Id; // 흔적 끝 덤불에는 흔적 길에서만 나오는 우두머리 종이 숨는다(사용자 12-18)
                SayAt(Hud.Text("boss.gate.ready", "흔적 끝 덤불에서 큰 기척이 느껴져요. 흔적 우두머리예요!"), top);
                return;
            }
            string why;
            switch (gate)
            {
                case BossGate.Tutorial: why = Hud.Text("boss.gate.tutorial", "튜토리얼을 먼저 마쳐요"); break;
                case BossGate.Companion: why = Hud.Text("boss.gate.companion", "동료를 데려와요"); break;
                case BossGate.Concert: why = Hud.Text("boss.gate.concert", "마을 무대에서 공연을 한 번 해 봐요"); break;
                case BossGate.Instrument: why = Hud.Format("boss.gate.instrument", "좋아하는 악기가 필요해요: {0}", HintText.InstrumentName(spec.LikedInstrument)); break;
                default: why = Hud.Format("boss.gate.level", "목동 Lv{0} 필요", TrailBossRules.RequiredLevel(Habitat.Id)); break;
            }
            SayAt(Hud.Format("boss.gate.hidden", "이 흔적의 주인은 아직 모습을 드러내지 않아요 ({0})", why), top);
        }

        // ---------- 막힌 자리 ----------

        private void OpenGate(HabitatGates.Gate gate)
        {
            CompanionState helper;
            var lines = Gates.TryOpen(gate, this, save, random, out helper);
            if (helper == null)
            {
                // 못 연다: 무엇이 필요한지만 알려 준다(눌렀을 때 결과가 보이게, 작업 규칙 10번).
                AudioService.PlaySfx(SoundKeys.BushRustle, 0.6f, 0.05f);
                // 못 여는 까닭은 경고로, 막힌 자리 위에 한 말풍선으로 띄운다(같은 자리 말풍선은 바꿔 쓰니 줄을 합친다).
                NotifyAt(string.Join("\n", lines), GatePoint(gate), NoticeTone.Warn);
                return;
            }
            helper.Actor.FacingX = Mathf.Sign(gate.Pos.x - helper.Actor.transform.position.x);
            helper.Actor.PlayAction("attack", 0.5f);
            Player.PickUp(gate.Pos, false);
            HabitatFx.Poof(transform, gate.Pos + new Vector2(0, 0.4f));
            HabitatGates.PlayOpenSound();
            NotifyAt(string.Join("\n", lines), GatePoint(gate), NoticeTone.Reward); // 동료가 길을 연 보상

            root.StoreSave();
        }

        /// <summary>막힌 자리에서 얻은 것을 "다녀왔어요" 창에 더한다.</summary>
        public void NoteGateReward(GateReward r)
        {
            summary.Coins += r.Coins;
            foreach (var m in r.Materials) summary.Materials[(int)m.Kind] += m.Amount;
            if (r.EggSpecies != null) summary.Caught.Add(HintText.MonsterName(r.EggSpecies) + " " + Hud.Text("gate.egg_short", "(알)"));
        }

        /// <summary>흔적 길은 서식지마다 하루 한 번: 잡았거나 놓치면 끝.</summary>
        private void MarkTrailDone()
        {
            if (!save.DayTrailsDone.Contains((int)Habitat.Id)) save.DayTrailsDone.Add((int)Habitat.Id);
        }

        public BushSpot NearestBush()
        {
            BushSpot best = null;
            float bd = InteractRange;
            foreach (var b in Bushes)
            {
                // 살펴도 아무 일 없는 덤불은 고르지 않는다: 안내 글도 안 뜨고, 옆의 쓸 수 있는 덤불이 골라진다.
                if (!BushHasSomething(b)) continue;
                float d = Vector2.Distance(Player.transform.position, b.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = b;
                }
            }
            return best;
        }

        private bool BushHasSomething(BushSpot b)
        {
            return EncounterRules.BushHasSomething(b.TargetId != null && !b.Done, b.Trace != null && b.Trace.SpeciesId != null,
                VillageRules.IsSpotGathered(save, Habitat.Id, Habitat.SpotOffset + b.Index), b.Examined);
        }

        /// <summary>마지막 InteractPrompt 안내 종류. 말풍선 키 칸(E 또는 R)을 PromptKeyRules로 고른다.</summary>
        public HabitatPrompt LastPrompt { get; private set; }
        /// <summary>마지막 악기 안내의 대상 자리(없으면 null). 말풍선이 이 자리를 덮지 않게 비킨다.</summary>
        public Vector2? PromptTargetPos { get; private set; }
        /// <summary>마지막 안내가 E가 아니라 악기 키(R)로 하는 일인지.</summary>
        public bool PromptIsInstrument { get { return PromptKeyRules.UsesInstrumentKey(LastPrompt); } }

        /// <summary>지금 E를 누르면 무엇을 하는지(안내 글). 없으면 null.</summary>
        /// <summary>노래 자리 곁(이름표가 뜨는 거리)으로 처음 왔고 기둥 전체가 화면에 보이면 한 번 튜토리얼 카드를 부른다.</summary>
        public const float PoleIntroRange = 3f;
        private bool poleReported;

        private void CheckPoleSeen()
        {
            if (poleReported || Extras == null || !Extras.HasPole) return;
            Vector2 at = Extras.PolePos;
            if (Vector2.Distance(Player.transform.position, at) > PoleIntroRange) return;
            // 보일 때만 알린다(작업 규칙: 안 보이는데 설명이 뜨면 안 된다).
            if (!FullyInView(at, 2f, 3f)) return; // 확성기 그림 64×96(res 2) = 2×3칸
            poleReported = true;
            // 받는 곳: TutorialFlow.OnSignal(PoleSeen) → 한 번 카드 "tutorial.once.pole".
            BrambleSong.Guide.Tutorial.Report(TutorialSignal.PoleSeen);
        }

        /// <summary>노래 자리 이름표에 쓸 상태: 0 = 아는 곡 없음, 1 = 곡을 불 수 있음, 2 = 오늘 이미 퍼짐.</summary>
        public int PoleLabelState()
        {
            if (ZoneGatherRules.SongPlayedToday(save, Habitat.Id, Habitat.Zone)) return 2;
            return save.KnownSongs.Count > 0 ? 1 : 0;
        }

        public string InteractPrompt()
        {
            LastPrompt = HabitatPrompt.None;
            PromptTargetPos = null;
            if (Phase != HabitatPhase.Explore) return null;
            if (ExitHere != null) return Prompt(HabitatPrompt.Exit, ExitPrompt(ExitHere));
            if (CanCalmFierceHere())
                return Prompt(HabitatPrompt.Tame, Fierce.Guard ? Hud.Text("guard.prompt", "길목지기 달래기") : Hud.Text("habitat.prompt.tame", "지친 라비 달래기"));
            if (Sound == null || Sound.Raised) return null; // 연주 중에는 아래 키 칸이 안내한다
            Vector2 p = Player.transform.position;
            string stormPrompt = Storm != null ? Storm.PromptAt(p) : null;
            if (stormPrompt != null) return Prompt(HabitatPrompt.Storm, stormPrompt);
            if (Events != null && Events.NearStone(p))
                return Prompt(HabitatPrompt.Stone, Events.StonePrompt());
            var node = Extras != null ? Extras.NearNode(p) : null;
            if (node != null) return Prompt(HabitatPrompt.Node, Hud.Text(NodePromptKeys[(int)node.Kind], "줍기"));
            if (Extras != null && Extras.NearPole(p) && ZoneGatherRules.ShowPolePrompt(save.KnownSongs.Count, ZoneGatherRules.SongPlayedToday(save, Habitat.Id, Habitat.Zone)))
                return Prompt(HabitatPrompt.Pole, Hud.Text("zone.pole.prompt", "악기 꺼내 곡 부르기"));
            var gate = Gates != null ? Gates.Nearest(p) : null;
            if (gate != null)
                return Prompt(HabitatPrompt.Gate, GateRules.CanOpen(gate.Spot.Kind, HabitatGates.Party(Companions)) ? Hud.Text("gate.prompt.duet", "동료와 합주하기") : HabitatGates.Prompt(gate));
            var reach = NearestReachBush();
            if (reach != null)
                return Prompt(HabitatPrompt.Bush, reach.TargetId != null && !reach.Done
                    ? Hud.Text(SpotKey(SpotListenKeys, reach.Kind), "덤불에 악기 들려주기")
                    : Hud.Text(SpotKey(SpotSearchKeys, reach.Kind), "덤불 살피기"));
            var restBush = RestBush();
            if (restBush != null)
                return Prompt(HabitatPrompt.Rest, Hud.Format("habitat.prompt.rest", "{0}까지 쉬기", HintText.TimeName((TimeSlot)RestSlotOf(restBush))));
            // 흔적·무리처럼 가락으로만 답하는 것: 안내는 악기 키(R)로 보인다.
            var target = PlayTargetAt(p, out var targetPos);
            if (target != PlayTarget.None)
            {
                PromptTargetPos = targetPos;
                return Prompt(HabitatPrompt.Play, Hud.Text(PromptKeyRules.TextKey(target), "악기 꺼내기"));
            }
            return null;
        }

        private string Prompt(HabitatPrompt kind, string text)
        {
            LastPrompt = kind;
            return text;
        }

        /// <summary>여기서 가락을 불면 답할 것(흔적, 숨은 라비, 무리 등)과 그 자리. 안내 글을 띄울지, 무엇이라고 쓸지 정한다.</summary>
        private PlayTarget PlayTargetAt(Vector2 p, out Vector2 at)
        {
            // 판단은 PromptKeyRules.TargetOf 한곳(무리는 꾈 수 있는 거리 안일 때만, 평지에서 안내가 계속 뜨던 버그).
            float range = (float)PlayRingRange;
            int mark = Trail != null ? Trail.NearestReadable(p, range) : -1;
            double herd = Events != null ? Events.LurableHerdDistance(p) : double.MaxValue;
            bool lost = Events != null && Events.LostNear(p);
            bool firefly = Events != null && Events.FireflyNear(p);
            double bush = double.MaxValue;
            Vector2 bushPos = p;
            if (CallRules.Enabled)
            {
                // 덤불 재료는 E로 얻으니, 악기를 권하는 것은 라비가 숨은(흔들리는 것이 보이는) 덤불뿐이다.
                var t = HiddenTarget();
                if (t != null)
                {
                    bush = Vector2.Distance(p, t.Pos);
                    bushPos = t.Pos;
                }
                range = RustleRange;
            }
            else
            {
                foreach (var b in Bushes)
                {
                    if (!BushHasSomething(b)) continue;
                    float d = Vector2.Distance(p, b.Pos);
                    if (d >= bush) continue;
                    bush = d;
                    bushPos = b.Pos;
                }
            }
            var target = PromptKeyRules.TargetOf(mark >= 0, herd, lost, firefly, bush, range);
            switch (target)
            {
                case PlayTarget.Trail: at = Trail.PosOf(mark); break;
                case PlayTarget.HiddenLabi: at = bushPos; break;
                case PlayTarget.None: at = p; break;
                default: at = Events.ListenerPos(p); break;
            }
            return target;
        }

        private void MovePlayer(float dt)
        {
            var move = PlayInput.Move;
            Sneaking = PlayInput.Sneak;
            float speed = Sneaking ? SneakSpeed : WalkSpeed;
            Vector2 p = Player.transform.position;
            Vector2 delta = move * speed * dt;
            // 벽은 따라 미끄러지고, 나무·바위·길 모서리에 스치면 옆으로 비켜 지나간다(HabitatMove).
            Vector2 before = p;
            HabitatMove.Step(layout, ref p.x, ref p.y, delta.x, delta.y);
            Player.transform.position = p;
            TrackStuck(move, before, p, dt);
            Player.Moving = move.sqrMagnitude > 0.01f;
            Player.WalkFps = Sneaking ? 4 : 8;
            if (Mathf.Abs(move.x) > 0.01f) Player.FacingX = Mathf.Sign(move.x);
            // 세로로 더 많이 걸으면 앞·뒷모습(그림이 있는 새 목동만). 멈추면 마지막 방향 그대로.
            if (Player.Moving) Player.FacingSuffix = BrambleSong.Logic.NewArtRules.FacingSuffix(move.x, move.y);

            // 발소리: 걸음 빠르기에 맞춰. 살금살금은 작게.
            if (Player.Moving)
            {
                stepTimer -= dt;
                if (stepTimer <= 0)
                {
                    stepTimer = Sneaking ? 0.5f : 0.32f;
                    AudioService.PlaySfx(StepKey(), Sneaking ? 0.35f : 0.8f, 0.05f);
                }
            }
            else stepTimer = 0;
        }

        private float stepTimer;

        // 끼임 기록: 이동 키를 누르는데 1.5초 넘게 거의 못 움직이면 플레이 일지에 자리·구역을 한 번 남긴다.
        // 왜: 테스트에서 "맵 끼임이 많다"는 지적이 나왔지만 일지에 좌표가 없어 어디인지 찾을 수 없었다. 같은 자리는 다시 적지 않는다.
        private float stuckFor;
        private int stuckLoggedX = int.MinValue, stuckLoggedY = int.MinValue;

        private void TrackStuck(Vector2 move, Vector2 before, Vector2 after, float dt)
        {
            if (move.sqrMagnitude < 0.25f || (after - before).sqrMagnitude > 0.0001f) { stuckFor = 0f; return; }
            stuckFor += dt;
            if (stuckFor < 1.5f) return;
            int cx = Mathf.FloorToInt(after.x), cy = Mathf.FloorToInt(after.y);
            if (cx == stuckLoggedX && cy == stuckLoggedY) return;
            stuckLoggedX = cx;
            stuckLoggedY = cy;
            PlayJournal.Write("끼임", Habitat.Id + " " + (Habitat.Zone + 1) + "구역 (" + after.x.ToString("0.00") + "," + after.y.ToString("0.00") + ") 누른 방향 (" + move.x.ToString("0.0") + "," + move.y.ToString("0.0") + ")");
        }

        private string StepKey()
        {
            switch (Habitat.Id)
            {
                case HabitatId.Cave: return SoundKeys.StepStone;
                case HabitatId.Swamp: return SoundKeys.StepMud;
                default: return SoundKeys.StepGrass;
            }
        }

        public bool Blocked(Vector2 pos)
        {
            // 발밑 상자 네 귀퉁이가 막힌 칸에 들어가는지(좁은 틈 검사와 같은 상자, HabitatMove).
            return HabitatMove.Blocked(layout, pos.x, pos.y);
        }

        // ---------- 발소리 경계 ----------

        /// <summary>가장 가까운 숨은 괴물 덤불(흔적 길 끝 덤불이 열리면 숨은 괴물이 둘일 수 있다).</summary>
        /// <summary>무리에서 뒤처진 한 마리가 숨는 덤불 거리(타일): 무리 곁, 화면 안.</summary>
        public const float StragglerMinDist = 1.5f, StragglerMaxDist = 9f;

        /// <summary>
        /// 꾄 무리 가운데 한 마리가 가까운 빈 덤불에 숨는다(사용자: 무리도 가끔 길들일 수 있게).
        /// 흔적 길 끝 덤불처럼 그 덤불을 숨은 라비 자리로 바꿔, 그 뒤는 보통 숨은 라비와 같은 길(악기로 불러내기→달래기)을 탄다.
        /// 숨을 덤불이 없으면 false.
        /// </summary>
        public bool HideStraggler(string speciesId, Vector2 from)
        {
            BushSpot best = null;
            float bd = float.MaxValue;
            foreach (var b in Bushes)
            {
                if (b.TargetId != null) continue; // 이미 라비가 숨었던 자리는 쓰지 않는다
                float d = Vector2.Distance(from, b.Pos);
                if (d < StragglerMinDist || d > StragglerMaxDist || !InView(b.Pos, 1f)) continue;
                if (d < bd) { bd = d; best = b; }
            }
            if (best == null) return false;
            best.TargetId = speciesId;
            best.Done = false;
            best.RustleUntil = Elapsed + 4f;
            Gains.Add(Hud.Text("gain.herd_straggler", "여기 숨었어요!"), best.Pos.x, best.Pos.y, Elapsed);
            return true;
        }

        /// <summary>무리가 알려 준 오늘 숨은 라비 자리: 가장 가까운 숨은 라비 덤불을 한동안 흔들고 위에 표시를 띄운다. 숨은 라비가 없으면 false.</summary>
        public bool HintHiddenLabi()
        {
            var t = HiddenTarget();
            if (t == null) return false;
            t.RustleUntil = Elapsed + 8f;
            Gains.Add(Hud.Text("gain.herd_hint", "라비가 숨은 곳!"), t.Pos.x, t.Pos.y, Elapsed);
            return true;
        }

        public BushSpot HiddenTarget()
        {
            BushSpot best = null;
            float bd = float.MaxValue;
            foreach (var b in Bushes)
            {
                if (b.TargetId == null || b.Done) continue;
                float d = Player != null ? Vector2.Distance(Player.transform.position, b.Pos) : 0;
                if (d < bd)
                {
                    bd = d;
                    best = b;
                }
            }
            return best;
        }

        // 이번 구역에서 라비를 만나게 도와준 것(MeetingRules).
        private MeetingHelp meetHelp;

        /// <summary>가리켜 줄 숨은 라비 덤불(도와준 구역에서만). 부르기 시작했거나 다 만났으면 null.</summary>
        public BushSpot MarkedBush()
        {
            if ((meetHelp & MeetingHelp.Nearby) == 0 || Phase != HabitatPhase.Explore || (Call != null && Call.Active)) return null;
            foreach (var b in Bushes)
                if (b.TargetId == Plan.TargetId && b.Cell.X == Plan.TargetSpot.X && b.Cell.Y == Plan.TargetSpot.Y) return b.Done ? null : b;
            return null;
        }

        private void UpdateFootsteps(float dt)
        {
            var t = HiddenTarget();
            if (t == null)
            {
                ExploreAlert = 0;
                return;
            }
            double dist = Units.ToProto(Vector2.Distance(Player.transform.position, t.Pos));
            if (Player.Moving && !Sneaking)
            {
                double rise = FootstepRules.Rise(dist, GearShopRules.BootsLevel(save), Modifiers());
                ExploreAlert = System.Math.Min(AlertGauge.Max, ExploreAlert + rise * dt);
                if (rise > 0 && ExploreAlert >= FootstepRules.WarnAt && !footstepWarned)
                {
                    footstepWarned = true;
                    AudioService.PlaySfx(SoundKeys.BushRustleWarn);
                    // 덤불 속 괴물이 제 울음으로 불안을 알린다(어떤 괴물인지 소리로도 알 수 있게).
                    AudioService.PlaySfx(SoundKeys.MonsterCall(t.TargetId), 0.6f);
                    Warn(Hud.Text("habitat.footstep_warn", "발소리에 라비가 불안해해요! Shift로 살금살금 걸어요."));
                }
                if (ExploreAlert >= AlertGauge.Max) TargetFlees(t, Hud.Format("habitat.fled_footsteps", "발소리에 놀라 {0} 달아났어요.", HintText.J(HintText.MonsterName(t.TargetId), "이", "가")));
            }
            else
            {
                double decay = FootstepRules.DecayPerSecond(dist);
                if (HasAbility(CompanionAbility.Bloom)) decay *= AbilityRules.BloomDecayMultiplier;
                ExploreAlert = System.Math.Max(0, ExploreAlert - decay * dt);
                if (ExploreAlert < 30) footstepWarned = false;
            }
        }

        private void TargetFlees(BushSpot b, string message)
        {
            if (b.IsBossDen && TrailBossRules.TriesFor(save, TrailBossRules.DefenseFor(Habitat.Id)) == TrailBossRules.Unlimited)
            {
                // 아직 친구가 되지 못한 첫 우두머리는 겨루기 전에 놀라도 달아나지 않는다(처음 만난 우두머리를 허무하게 잃지 않게).
                ExploreAlert = 0;
                SayAt(Hud.Text("boss.wait.startled", "우두머리가 놀랐지만 달아나지 않고 기다려요. 다시 불러 봐요."), b.Pos + Vector2.up * 1.2f);
                return;
            }
            b.Done = true;
            // 흔적 길 괴물은 그날의 흔적 길만 끝내고, 같은 종의 보통 만남은 막지 않는다.
            if (b.IsTrailDen) MarkTrailDone();
            else root.Day.FledToday.Add(EncounterRules.FledKey(Habitat.Id, b.TargetId));
            ExploreAlert = 0;
            AudioService.PlaySfx(SoundKeys.MonsterFlee);
            Say(message);
            Say(Hud.Text("habitat.fled_hint", "오늘 이 서식지에서는 다시 안 나와요. 다른 서식지나 내일을 노려 보세요."));
        }

        public AlertModifiers Modifiers()
        {
            var m = new AlertModifiers { HasCloak = save.HasMossCloak, CloakLevel = GearShopRules.CloakLevel(save) };
            foreach (var c in Companions)
            {
                if (c.Down) continue;
                if (c.Spec.Ability == CompanionAbility.Calm) m.HasCalmCompanion = true;
                if (c.Spec.Ability == CompanionAbility.Swamp && Habitat.Id == HabitatId.Swamp) m.SwampHelperInSwamp = true;
                if (c.Spec.Ability == CompanionAbility.Glow && AbilityRules.GlowActive(Time)) m.GlowHelper = true;
                if (c.Spec.Ability == CompanionAbility.RainCalm && Weather == Weather.Rain) m.RainHelper = true;
            }
            return m;
        }

        /// <summary>
        /// 방문 계획에 넘길 플레이어 쪽 상황. 서식지에 들어갈 때와 지도(안개올빼미가 드문 괴물을 미리 볼 때)가 같은 값을 써야
        /// 지도에 보인 괴물이 실제로 나온다.
        /// </summary>
        public static VisitContext MakeContext(GameRoot root, TimeSlot time)
        {
            var save = root.Save;
            var ctx = new VisitContext { Day = save.Day, Time = time, Weather = DayRules.WeatherOf(save.Day), RanchAreas = root.RanchAreas() };
            var party = new List<string>();
            foreach (var id in save.CompanionIds)
            {
                if (root.Day.DownedToday.Contains(id)) continue;
                var m = save.FindMonster(id);
                if (m != null) party.Add(m.SpeciesId);
            }
            ctx.CompanionSpecies = party;
            ctx.FledToday = root.Day.FledToday;
            ctx.CaughtSpecies = CaughtSpecies(save);
            ctx.ShepherdLevel = ShepherdLevelRules.Level(save);
            ctx.ForceMeteor = DevForceMeteor;
            return ctx;
        }

        /// <summary>도감에서 길들인 종 목록(전설 괴물 조건). 서식지에 들어갈 때 한 번만 만든다.</summary>
        public static List<string> CaughtSpecies(SaveData data)
        {
            var list = new List<string>();
            foreach (var d in data.Dex) if (d.Caught) list.Add(d.SpeciesId);
            return list;
        }

        public bool HasAbility(CompanionAbility a)
        {
            foreach (var c in Companions) if (!c.Down && c.Spec.Ability == a) return true;
            return false;
        }

        /// <summary>서식지 하나의 괴물을 모두 길들였으면 한 번 보상(멜 + 그 서식지 재료)을 주고 알린다.</summary>
        private void GiveSetRewards()
        {
            foreach (var h in CollectionRules.NewlyCompleted(save))
            {
                save.Coins += CollectionRules.SetRewardCoins;
                summary.Coins += CollectionRules.SetRewardCoins;
                foreach (var m in BuildingRules.MaterialsOf(h))
                {
                    save.AddMaterial(m, CollectionRules.SetRewardMaterials);
                    summary.Materials[(int)m] += CollectionRules.SetRewardMaterials;
                }
                AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.7f);
                Reward(Hud.Format("habitat.set_complete", "{0}의 라비를 모두 모았어요! 보상: {1}멜과 재료", HintText.HabitatName(h), CollectionRules.SetRewardCoins));
            }
        }

        // ---------- 덤불 살피기 ----------

        /// <summary>가락이 닿은 덤불 하나가 답한다(재료·흔적). 숨은 괴물 덤불은 ListenTarget이 맡는다.</summary>
        /// <summary>덤불 하나를 살핀다. 재료나 흔적이 있으면 흔들리며 답하고 true. 빈 덤불은 조용히 살핀 것으로만 적고 false.</summary>
        private bool Examine(BushSpot b, bool favorite, out int gotTotal, out bool foundTrace)
        {
            gotTotal = 0;
            foundTrace = false;
            MaterialCost got;
            if (VillageRules.TryGather(save, Habitat.Id, Habitat.SpotOffset + b.Index, random, out got))
            {
                if (HasAbility(CompanionAbility.Forage))
                {
                    // 솔방울다람쥐: TryGather가 이미 가방에 넣었으니 더 얻는 몫만 더한다.
                    save.AddMaterial(got.Kind, AbilityRules.ForageExtra);
                    got.Amount += AbilityRules.ForageExtra;
                }
                // 좋아하는 가락이면 두 배, 풍요의 노래를 불었으면 +1(저장에는 TryGather가 넣은 만큼에 더한다).
                int extra = (favorite ? got.Amount : 0) + plentyBonus;
                // 상점 채집 가방: 단계마다 하나 더 들고 올 확률이 오른다.
                extra += GearShopRules.BagExtra(save, random);
                if (extra > 0) save.AddMaterial(got.Kind, extra);
                int total = got.Amount + extra;
                AudioService.PlaySfx(SoundKeys.Gather);
                var gainText = Hud.Format("habitat.gathered", "{0} +{1}", HintText.MaterialName(got.Kind), total);
                Say(gainText);
                Gains.Add(gainText, b.Pos.x, b.Pos.y, Elapsed); // 얻은 덤불 위로 떠오르게
                summary.Materials[(int)got.Kind] += total;
                gotTotal = total;
            }
            if (b.Trace != null && b.Trace.SpeciesId != null)
            {
                var spec = MonsterCatalog.Get(b.Trace.SpeciesId);
                var dex = save.DexFor(spec.Id);
                var key = HintText.HintKey(b.Trace.Reason);
                if (!dex.HintKeys.Contains(key))
                {
                    dex.HintKeys.Add(key);
                    summary.Hints++;
                }
                AudioService.PlaySfx(SoundKeys.Clue);
                TrailNoteHere(Hud.Format("habitat.trace", "{0}의 흔적: {1}", HintText.MonsterName(spec.Id), HintText.Describe(spec, b.Trace.Reason)));
                // 지역 기억에 남긴다: 이 지역에서 그 라비가 (나오는 시간대에) 더 잘 나오고 지도에 "흔적"으로 보인다.
                if (Habitat.Map != null) TraceRestRules.RecordTrace(save, Habitat.Id, Habitat.Zone, spec.Id);
                foundTrace = true;
                // 받는 곳: TutorialFlow.OnSignal(TraceFound) → 한 번 카드 "tutorial.once.trace"(흔적 = 시간대·날씨 단서).
                Tutorial.Report(TutorialSignal.TraceFound);
            }
            b.Examined = true;
            if (gotTotal <= 0 && !foundTrace) return false;
            AudioService.PlaySfx(SoundKeys.BushRustle, 0.7f, 0.05f);
            b.RustleUntil = Elapsed + 0.6f;
            return true;
        }

        // ---------- 악기 알아보기 ----------

        private void StartProbe(BushSpot b, MonsterSpec spec)
        {
            ActiveBush = b;
            CalmSpec = spec;
            var dex = save.DexFor(spec.Id);
            Probe = new InstrumentProbe(spec, dex.KnowsInstrument);
            Player.Moving = false;
            if (Probe.Found.HasValue && save.OwnedInstruments.Contains(Probe.Found.Value))
            {
                Say(Hud.Format("habitat.known_instrument", "도감에 적힌 대로 {0} 꺼냈어요.", HintText.J(HintText.InstrumentName(Probe.Found.Value), "을", "를")));
                StartCalm(Probe.Found.Value);
                return;
            }
            if (Probe.Found.HasValue)
            {
                Say(Hud.Format("habitat.need_instrument", "이 라비는 {0} 좋아해요. 마을 악기 공방에서 만들어 오세요.", HintText.J(HintText.InstrumentName(Probe.Found.Value), "을", "를")));
                Probe = null;
                ActiveBush = null;
                return;
            }
            Phase = HabitatPhase.Probe;
            Player.HoldAction("act.flute");
            Tutorial.Report(TutorialSignal.BushInspected);
            Say(Hud.Text("habitat.probe_start", "어떤 악기를 좋아할까요? 숫자 키로 악기를 골라 들려주세요."));
        }

        private void UpdateProbe(float dt)
        {
            Vector2 at = ActiveBush != null ? ActiveBush.Pos : (Vector2)Fierce.Actor.transform.position;
            if (PlayInput.Back || Vector2.Distance(Player.transform.position, at) > ProbeCancelRange)
            {
                EndProbe();
                return;
            }
            int k = PlayInput.NotePressed;
            if (k < 0 || k > 2) return;
            var inst = (Instrument)k;
            var r = Probe.Try(inst, save.OwnedInstruments);
            if (r != ProbeResult.NotOwned)
            {
                Player.HoldAction(HeldAction(inst));
                probeTriedAt = Elapsed;
            }
            switch (r)
            {
                case ProbeResult.NotOwned:
                    Warn(Hud.Format("habitat.not_owned", "{0} 아직 없어요.", HintText.J(HintText.InstrumentName(inst), "은", "는")));
                    break;
                case ProbeResult.Liked:
                    CalmSound.Current.PlayNote(inst, CalmSpec.Id, CalmSpec.StartMood, 2, MoodMelodies.Octave(CalmSpec.StartMood));
                    AudioService.PlaySfx(SoundKeys.ProbeRight);
                    save.DexFor(CalmSpec.Id).KnowsInstrument = true;
                    Tutorial.Report(TutorialSignal.InstrumentFound);
                    StartCalm(inst);
                    ShowLikedHeadline(inst);
                    break;
                case ProbeResult.NoReaction:
                case ProbeResult.NoOwnedInstrumentFits:
                    CalmSound.Current.PlayNote(inst, CalmSpec.Id, Mood.Anxious, 0, 1);
                    AudioService.PlaySfx(SoundKeys.ProbeWrong);
                    if (AddProbeAlert())
                        return;
                    if (r == ProbeResult.NoReaction) Warn(Hud.Format("habitat.no_reaction", "{0}에는 반응이 없어요.", HintText.InstrumentName(inst)));
                    else
                    {
                        var dex = save.DexFor(CalmSpec.Id);
                        if (!dex.HintKeys.Contains("hint.needs_instrument")) dex.HintKeys.Add("hint.needs_instrument");
                        Warn(Hud.Text("habitat.no_instrument_fits", "가진 악기로는 반응이 없어요. 다른 악기가 필요해요(마을 악기 공방)."));
                        EndProbe();
                    }
                    break;
            }
        }

        private float probeTriedAt = -10f;

        /// <summary>
        /// 목동이 지금 악기를 울리고 있는지와 그 박을 몸 움직임(Actor)에 알린다. 박은 저마다의 소리 시계에서 받는다: 따로 세면 노래와 몸이 어긋난다.
        /// 울리지 않을 때는 악기를 든 채 쉰다.
        /// </summary>
        private void FeedPlayPose()
        {
            if (Player == null) return;
            float beat = 0f;
            bool on = false;
            if (Phase == HabitatPhase.Calm && Session != null)
            {
                // 테이밍: 대답을 누른 뒤 가락 한 토막 동안 연주한다
                on = Elapsed - LastLaneAt < HabitatPhraseBook.PhraseBeats * Session.SecondsPerBeat;
                beat = (float)((CalmNow - Session.StartTime) / Session.SecondsPerBeat);
            }
            else if (Phase == HabitatPhase.Probe)
            {
                on = Elapsed - probeTriedAt < ProbePlaySeconds;
                beat = (Elapsed - probeTriedAt) * ProbeBeatsPerSecond;
            }
            else if (Sound != null && Sound.Raised)
            {
                on = Call != null && Call.SongBeat(out beat);
                if (!on && Sound.PhraseSounding)
                {
                    on = true;
                    beat = (float)Sound.BeatPosition;
                }
            }
            Player.Sounding = on;
            Player.SongBeat = beat;
        }
        // 악기 들려주기는 음 하나라 박이 없다: 한 번 켜는 시늉이 보일 만큼만 움직인다.
        private const float ProbePlaySeconds = 1.2f, ProbeBeatsPerSecond = 1.6f;

        /// <summary>틀린 악기를 들려주면 경계가 오른다. 다 차서 달아나면 true.</summary>
        private bool AddProbeAlert()
        {
            ExploreAlert = System.Math.Min(AlertGauge.Max, ExploreAlert + AlertPenalty.WrongInstrumentProbe * Modifiers().Multiplier);
            if (ExploreAlert < AlertGauge.Max) return false;
            var b = ActiveBush;
            EndProbe();
            if (b != null) TargetFlees(b, Hud.Text("habitat.fled_probe", "엉뚱한 소리에 놀라 라비가 달아났어요."));
            return true;
        }

        /// <summary>
        /// 목동이 드는 악기 그림. 공방에서 고른 버전(InstrumentVersionRules)을 따른다(이야기: 노래 채집기를 손볼수록 높은 악기를 다룬다).
        /// 전자: 피리·북은 전자 키보드, 하프는 일렉 기타. 신시사이저: 신시사이저. 그림이 없으면 나무 악기 그림을 쓴다.
        /// </summary>
        private string HeldAction(Instrument i)
        {
            string act = ActionOf(i, InstrumentVersionRules.Current(save, i));
            return SpriteRegistry.HasFrame(ShepherdArt.Base, act) ? act : ActionOf(i);
        }

        public static string ActionOf(Instrument i, int grade)
        {
            if (grade >= 3) return "act.synth";
            if (grade == 2) return i == Instrument.Harp ? "act.guitar" : "act.keyboard";
            return ActionOf(i);
        }

        public static string ActionOf(Instrument i)
        {
            switch (i)
            {
                case Instrument.Drum: return "act.drum";
                case Instrument.Harp: return "act.harp";
                default: return "act.flute";
            }
        }

        /// <summary>서식지 곡(싸우는 중이면 전투 곡)으로 돌아간다. 같은 곡이면 아무 일도 없다.</summary>
        private void PlayHabitatMusic()
        {
            // 달래기가 끝났으면 미뤄 둔 배경음악 대신 지금 상황의 곡을 고른다.
            if (Phase != HabitatPhase.Calm) AudioService.EndCalmFocus(false);
            bool fighting = Fierce != null && Fierce.Aware && !Fierce.Tired && !Fierce.Tamed;
            AudioService.PlayMusic(fighting ? SoundKeys.MusicBattle : SoundKeys.HabitatMusic(Habitat.Id, Time));
        }

        // 달래는 동안 덤불 앞에 나와 있는 괴물 그림.
        private Actor revealed;

        private void ShowRevealed()
        {
            if (ActiveBush == null || CalmSpec == null) return;
            MeetingRules.Met(save);
            // 지도 정보 표 "만난 라비": 이 지역에서 나온 종을 적는다.
            if (Habitat.Map != null) ZoneMemoryRules.RecordMet(save, Habitat.Id, Habitat.Zone, CalmSpec.Id);
            if (revealed == null)
            {
                revealed = Actor.Create(transform, "Revealed", "monster." + CalmSpec.Id, revealAt ?? ActiveBush.Pos + new Vector2(0, -0.7f), "s");
                revealed.FacingX = Player.transform.position.x < revealed.transform.position.x ? -1 : 1;
            }
        }

        private void HideRevealed(bool poof)
        {
            if (revealed == null) return;
            if (poof) HabitatFx.Poof(transform, revealed.transform.position);
            Destroy(revealed.gameObject);
            revealed = null;
            revealAt = null;
        }

        private void EndProbe()
        {
            bool wasCalming = Phase == HabitatPhase.Calm || Phase == HabitatPhase.BossConcert;
            HideRevealed(false);
            // 달래기 도중 끝나도 사나운 괴물 그림이 공중에 남지 않게 되돌린다.
            if (Fierce != null && Fierce.Actor != null) Fierce.Actor.Hop(0);
            lastGestureKind = -1;
            if (Player != null) Player.StopAction();
            Probe = null;
            ActiveBush = null;
            CalmSpec = null;
            Phase = HabitatPhase.Explore;
            if (wasCalming) PlayHabitatMusic();
            // 받는 곳: TutorialFlow.OnSignal(ProbeEnded). 성공 없이 닫히면 달래기 안내를 거둔다.
            Tutorial.Report(TutorialSignal.ProbeEnded);
        }

        // ---------- 달래기(리듬) ----------

        /// <summary>
        /// 달래기 창을 연다. 바로 시작하지 않고 "누르면 시작" 상태(Session == null)로 기다린다.
        /// 왜: 괴물 이름·기분·연주법·BPM을 읽을 틈이 필요하다는 시험 소감. 시작 키를 누르면 BeginCalmSession이 준비 박부터 연다.
        /// </summary>
        /// <summary>
        /// 목동 레벨이 너무 낮아 이 라비를 테이밍할 수 없으면 그 라비 머리 위에 알리고 true.
        /// 조금 모자라면 시작은 되지만 경계가 빨리 오른다고 알린다(StartCalm).
        /// </summary>
        private bool TameBlocked(MonsterSpec spec, Vector2 top)
        {
            int level = ShepherdLevelRules.Level(save);
            if (TameLevelRules.CanTame(spec.Grade, level)) return false;
            SayAt(Hud.Format("habitat.tame_level_block", "아직 테이밍할 수 없어요. 목동 Lv{0}부터 돼요.", TameLevelRules.RecommendedLevel(spec.Grade) - TameLevelRules.BlockGap + 1), top);
            PlayResult(PlayVerdict.Fail, Hud.Text("play.tame_level_block", "목동 레벨이 너무 낮아요"));
            return true;
        }

        private void StartCalm(Instrument instrument)
        {
            if (CalmSpec != null && TameLevelRules.Gap(CalmSpec.Grade, ShepherdLevelRules.Level(save)) > 0)
                Say(Hud.Format("habitat.tame_level_warn", "목동 레벨이 라비보다 낮아 경계가 빨리 올라요 (추천 Lv{0})", TameLevelRules.RecommendedLevel(CalmSpec.Grade)));
            calmHeadline = null; // 지난 달래기의 소식이 다음 대기 화면에 남지 않게
            CalmInstrument = instrument;
            // 흔적 길 끝 라비는 "흔적 우두머리": 보스전(동료 합주)으로 테이밍한다. 멈췄다 다시 열 때(일시정지)는 상태를 이어 간다.
            bool bossDen = TrailBossRules.Enabled && ActiveBush != null && ActiveBush.IsTrailDen && ActiveBush.IsBossDen;
            if (Boss == null && bossDen && bossWaiting != null)
            {
                Boss = bossWaiting; // 그만뒀던 우두머리: 깎아 둔 기세 그대로 이어서 겨룬다
                PlayJournal.Write("보스", "이어서 " + Boss.Stage);
            }
            else if (Boss == null && bossDen)
            {
                Boss = new BossDuelState(Habitat.Id, FirstCompanionSpecies(), TrailBossRules.TriesFor(save, TrailBossRules.DefenseFor(Habitat.Id)));
                bossCalmKept = 0;
                if (Boss.Tries == TrailBossRules.Unlimited)
                {
                    TrailBossRules.MarkMet(save, Habitat.Id);
                    root.StoreSave();
                }
                SayAt(Hud.Text("boss.appear", "흔적 우두머리가 나타났어요! 기세를 꺾으면 친구가 돼요."), ActiveBush.Pos + Vector2.up * 1.2f);
                PlayJournal.Write("보스", "만남 " + (CalmSpec != null ? CalmSpec.Id : "?") + " 방어 " + Boss.Defense);
                Tutorial.Report(TutorialSignal.BossMet); // 처음 한 번 보스전 도움말(두 단계·기세·방어·동료 합주)
            }
            if (Sound != null) Sound.Silence(); // 서식지에서 분 토막이 달래기 반주와 겹치지 않게
            // 배경음악 대신 이 괴물의 테마곡을 튼다. 달래기 동안 다른 배경음악(전투 곡 등)은 끼어들지 않는다.
            AudioService.BeginCalmFocus(CalmSpec != null ? CalmSongBook.Get(CalmSpec.Id, CalmSpec.StartMood) : null);
            Session = null;
            Phase = HabitatPhase.Calm;
            Player.Moving = false;
            ShowRevealed();
            Player.HoldAction(HeldAction(instrument));
            Tutorial.Report(TutorialSignal.CalmStarted);
            LastJudgeAt = -10;
            if (Boss != null && Boss.Stage == BossStage.ConcertReady)
            {
                // 1단계를 이미 넘긴 우두머리를 다시 만났다: 2단계 앞에서 이어 간다.
                Phase = HabitatPhase.BossConcert;
                AudioService.EndCalmFocus();
            }
        }

        private string calmHeadline;

        /// <summary>대기 화면 가운데에 띄울 소식(ICalmHeadline). 시작 키를 누르면 사라진다.</summary>
        public string CalmHeadline { get { return CalmWaitingForStart ? calmHeadline : null; } }

        /// <summary>
        /// 숨은 라비가 좋아하는 악기에 모습을 드러낸 소식. 오른쪽·왼쪽 아래 알림 줄이 아니라 달래기 대기 화면 가운데에 띄운다
        /// (사용자 지적: 알림이 너무 아래라 안 보임). StartCalm 뒤에 불러야 한다(StartCalm이 소식을 비운다).
        /// </summary>
        private void ShowLikedHeadline(Instrument inst)
        {
            calmHeadline = Hud.Format("habitat.liked", "{0} 소리에 라비가 귀를 쫑긋! 모습을 드러냈어요.", HintText.InstrumentName(inst));
            PlayJournal.Write("알림", calmHeadline);
        }

        /// <summary>달래기 창이 열린 채 시작 키를 기다리는 중인지(CalmHud가 "누르면 시작"을 그린다).</summary>
        public bool CalmWaitingForStart { get { return Phase == HabitatPhase.Calm && Session == null && CalmSpec != null; } }

        // 누른 때·노트 때를 파일로 남긴다(Logs/CalmPlay, 사용자 "달래기도 로그 분석 가능하게").
        private readonly CalmTimingRecorder calmTiming = new CalmTimingRecorder();

        private void BeginCalmSession()
        {
            // 판정 폭은 동료·공방으로 넓히지 않는다(사용자 12-19: 판정 관련 능력 넣지 않기). 모든 판에서 같은 판정.
            const double extra = 0;
            // 0.1초 여유를 두고 시작해야 준비 박 첫 소리를 제때 예약할 수 있다.
            var style = GestureRules.Enabled ? CalmStyle.GestureAnswer : CalmStyle.Lanes;
            // 동료 능력이 주는 달래기 도움: 이끼양(편안함 조금 찬 채 시작), 달빛토끼(어울림 콤보 빨리), 덤불노래새(편안함 더).
            var boosts = AbilityRules.Boosts(HasAbility(CompanionAbility.Warmth), HasAbility(CompanionAbility.Harmony), HasAbility(CompanionAbility.Chorus));
            boosts.KeyCount = CalmKeyCount;
            // 연주에 신난 동료가 있으면(하루 한 번, CompanionMusic) 편안함을 조금 채운 채 시작한다.
            if (CompanionMusic != null && CompanionMusic.ExcitedThisTrip) boosts.StartCalm += CompanionMusicRules.ExcitedStartCalm;
            // 상점 간식 주머니: 오늘 첫 테이밍이면 편안함을 조금 채운 채 시작한다(하루 한 번).
            int snack = GearShopRules.TryUseSnack(save);
            if (snack > 0)
            {
                boosts.StartCalm += snack;
                PlayJournal.Write("상점", "간식 주머니 씀 +" + snack);
            }
            // 기회가 남은 우두머리에게 다시 도전하면 앞 판에서 채운 편안함부터 시작한다.
            if (Boss != null) boosts.StartCalm = System.Math.Max(boosts.StartCalm, bossCalmKept);
            // 목동 레벨이 라비 레벨보다 모자라면 경계가 더 빨리 오른다(TameLevelRules). 서식지 발소리 경계에는 넣지 않는다.
            var mods = Modifiers();
            mods.LevelGap = TameLevelRules.Gap(CalmSpec.Grade, ShepherdLevelRules.Level(save));
            CalmVoice.PreloadBeats();
            Session = new CalmSession(CalmSpec, CalmNow + 0.1, save.Day, extra, mods, random, style, boosts);
            if (Boss != null) Session.ExtraGainScale = Boss.DuelGainScale; // 가시 갑옷이면 절반, 깨면 두 배
            PrepareCalmPhrases();
            // 도감에 남은 취향·좋아하는 가락을 꺼내 "알아낸 취향" 칸이 처음부터 차 있게 한다.
            var known = save.DexFor(CalmSpec.Id);
            CalmMemory.Recall(known, Session);
            // 상점 소리굽쇠: 좋아하는 가락 한 토막을 처음부터 안다.
            Session.MotifKnown = CalmMemory.KnowsMotif(known, Session.CurrentMood) || GearShopRules.KnowsMotifAtStart(save);
            // 상점 악보 받침: 테이밍마다 첫 실수 한 번을 봐준다(판정 범위는 그대로).
            Session.ForgivesLeft = GearShopRules.Forgives(save);
            forgivenShown = 0;
            // 발소리로 쌓인 경계는 달래기로 이어진다(절반).
            if (ExploreAlert > 0) Session.AddAlertFromOutside(ExploreAlert * 0.5);
            scheduledLoops = 0;
            calmTiming.Begin(Session, CalmSpec, CalmInstrument, save.InstrumentGradeOf(CalmInstrument), false);
            // 미리 듣던 테마곡을 줄이고 박에 맞춘 같은 곡(준비 박 + 반주)으로 넘어간다.
            AudioService.FadeCalmPreview();
            ScheduleMusic();
            LastJudgeAt = -10;
        }

        // 이미 알린 "봐준 실수" 수. 테이밍마다 0부터(BeginCalmSession).
        private int forgivenShown;

        /// <summary>악보 받침이 실수를 봐줬으면 한 번 알린다(경계가 안 올라 이유를 모르면 헷갈린다).</summary>
        private void NoticeForgiven()
        {
            if (Session == null || Session.ForgivenCount <= forgivenShown) return;
            forgivenShown = Session.ForgivenCount;
            Reward(Hud.Text("habitat.stand_forgave", "악보 받침 덕분에 실수를 한 번 넘겼어요."));
            PlayJournal.Write("상점", "악보 받침 실수 봐줌");
        }

        /// <summary>달래기 곡의 박별 화음 표와 가락 높이를 한 번만 만든다(누를 때마다 찾지 않게).</summary>
        private void PrepareCalmPhrases()
        {
            calmVoice.Prepare(Session, CalmSpec.Id);
        }

        /// <summary>판정 소리를 곡에 얹는다(CalmVoice.JudgeSound).</summary>
        private void JudgeSound(Judgement j, double at, bool gesture)
        {
            calmVoice.JudgeSound(Session, j, at, gesture);
        }

        /// <summary>괴물 부름 몸짓을 그 가락으로 조용히 불러 준다(CalmVoice.VoiceCues).</summary>
        private void VoiceCues(double now)
        {
            calmVoice.VoiceCues(Session, CalmInstrument, CalmSpec.LikedInstrument, CalmSpec.Id, now);
        }

        // 몸짓 그림 이름(그림 스레드가 괴물마다 그려 넣으면 쓰인다). 글을 매번 합치지 않게 미리 둔다.
        // 앞 넷은 그림 스레드가 31종 모두 그렸다. 뒤 넷(6·8키 몸짓)은 그림이 없으면 몸만 톡 뛴다(HasFrame 검사).
        private static readonly string[] GestureAnims = { "gesture_tail", "gesture_paw", "gesture_ear", "gesture_head", "gesture_feet", "gesture_body", "gesture_back", "gesture_mouth" };
        private int lastGestureKind = -1;

        /// <summary>
        /// 몸짓 방식: 괴물이 부르는 몸짓마다 세계의 괴물도 톡 뛰고, 몸짓 그림이 있으면 0.3초 그 자세를 보인다.
        /// 왜: 상호작용은 눈에 보이는 동작이 있어야 한다(작업 규칙 10번). 그림이 아직 없으면 뛰기만 한다.
        /// </summary>
        private void AnimateGesture(double now)
        {
            var actor = revealed != null ? revealed : Fierce != null ? Fierce.Actor : null;
            if (actor == null) return;
            int kind;
            float hop = GestureCalmHud.PortraitHop(Session, now, out kind);
            actor.Hop(hop * 0.5f);
            if (kind != lastGestureKind)
            {
                lastGestureKind = kind;
                if (kind >= 0 && kind < GestureAnims.Length && SpriteRegistry.HasFrame(actor.SpriteKey, GestureAnims[kind]))
                    actor.PlayAction(GestureAnims[kind], 0.3f);
            }
        }

        private void ScheduleMusic()
        {
            scheduledLoops = calmVoice.ScheduleLoops(Session, CalmSpec.Id, scheduledLoops);
        }

        private void UpdateCalm(float dt)
        {
            if (Session == null)
            {
                // 시작 키를 기다리는 중: 정보를 읽고 E(또는 Enter·Space)로 시작, Esc로 그만두기.
                if (PlayInput.Back)
                {
                    CancelCalm(Hud.Text("habitat.calm_stopped", "달래기를 그만뒀어요."));
                    return;
                }
                if (PlayInput.Interact || PlayInput.Confirm) BeginCalmSession();
                return;
            }
            double now = CalmNow;
            var tick = Session.Tick(now);
            ScheduleMusic();
            VoiceCues(now);
            if (Session.Style == CalmStyle.GestureAnswer) AnimateGesture(now);
            if (tick.PhraseEnded && tick.PhraseClean) AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.45f);
            // 안개 장막: 틀린 마디 다음부터 칠 때도 보이는 방울이 는다. 알림은 우두머리 칸의 방어 설명이 바뀌는 것으로 한다.
            if (tick.PhraseEnded && Boss != null && Boss.OnPhraseEnd(tick.PhraseClean)) PlayJournal.Write("보스", "안개 옅어짐 " + Boss.FogGaps);
            if (tick.Misses > 0)
            {
                calmTiming.Missed(tick.Misses, now);
                Judge(Judgement.Miss, 0);
                JudgeSound(Judgement.Miss, now, Session.Style == CalmStyle.GestureAnswer);
            }
            NoticeForgiven();
            // 기분이 바뀌는 소리는 바퀴 경계에 미리 예약한 넘어가기 장식(ScheduleMusic)이 맡는다.
            if (tick.MoodChanged)
                Say(Hud.Format("habitat.mood_changed", "기분이 바뀌었어요: {0}. {1}", HintText.MoodName(Session.CurrentMood), HintText.MoodHow(Session.CurrentMood)));
            if (tick.Failed || Session.IsFailed)
            {
                CalmFailed();
                return;
            }
            // 대답 마디를 다 맞힌 덤·홀드 끝으로 편안함이 다 차면 키를 누르지 않은 프레임에도 성공이다.
            // 왜: Play 결과만 보면 곡만 계속 돌고 몸짓이 더 안 나왔다(시험 소감).
            if (tick.Completed)
            {
                CalmCompleted();
                return;
            }

            if (PlayInput.Back)
            {
                CancelCalm(Hud.Text("habitat.calm_stopped", "달래기를 그만뒀어요."));
                return;
            }

            if (tick.HoldDone) Judge(Judgement.HoldDone, 0);
            // 길게 누르는 몸짓: 키를 떼면 끝까지 이었는지 본다. 일찍 떼면 이어지던 음도 그때 부드럽게 줄인다.
            // 한 프레임에 뗀 키를 모두 본다. 예전엔 가장 앞 번호 키 하나만 읽어, 다른 키와 같은 프레임에 홀드 키를 떼면
            // 그 뗌이 사라져 홀드가 끝까지 이어진 것처럼 남았다(동시 입력 버그). Release는 홀드 키가 아니면 무시한다.
            int releasedMask = Session.Holding != null ? PlayInput.RhythmReleasedMask(Session.KeyCount) : 0;
            for (int released = RhythmKeyMask.Next(releasedMask, 0); released >= 0; released = RhythmKeyMask.Next(releasedMask, released + 1))
            {
                if (Session.Holding == null) break;
                {
                    var ro = Session.Release(released, now);
                    calmTiming.Release(Session, released, now, ro.Judgement);
                    if (ro.Judgement == Judgement.HoldBroken)
                    {
                        calmVoice.BreakHold(CalmInstrument);
                    }
                    if (ro.Judgement != Judgement.Ignored) Judge(ro.Judgement, 0);
                    if (ro.Failed)
                    {
                        CalmFailed();
                        return;
                    }
                }
            }

            // 흔적 우두머리: 합주 게이지가 차면 응원 키(기본 Space)로 동료 스킬을 쓴다.
            if (Boss != null && PlayInput.Cheer) CastBossSkill(now);
            // 몸짓 방식은 악기 키 수(4·6·8)만큼 읽는다. 줄 방식은 늘 4줄.
            // 한 프레임에 누른 키를 모두 판정한다(키 번호 순). 예전엔 키 하나만 읽어 같은 프레임에 누른 둘째 키가 사라졌다(동시 입력 버그).
            int pressedMask = PlayInput.RhythmPressedMask(Session.Style == CalmStyle.GestureAnswer ? Session.KeyCount : 4);
            for (int k = RhythmKeyMask.Next(pressedMask, 0); k >= 0; k = RhythmKeyMask.Next(pressedMask, k + 1))
            {
                CalmPress(k, now);
                // 실패·성공으로 판이 끝나면(Session = null 등) 남은 키는 버린다(비워진 상태를 이어 쓰지 않게).
                if (Session == null || Session.IsFailed || Session.IsCompleted) return;
            }
        }

        /// <summary>달래기 키 하나를 판정하고 소리·효과를 낸다. UpdateCalm이 이번 프레임에 눌린 키마다 부른다.</summary>
        private void CalmPress(int k, double now)
        {
            LastLane = k;
            LastLaneAt = Elapsed;
            bool gesture = Session.Style == CalmStyle.GestureAnswer;
            if (!gesture) CalmSound.Current.PlayNote(CalmInstrument, CalmSpec.Id, Session.CurrentMood, k, MoodMelodies.Octave(Session.CurrentMood));
            bool wasHarmony = Session.IsHarmony;
            double holdStartedBefore = Session.LastHoldStartAt;
            var o = Session.Play(k, now);
            calmTiming.Press(Session, k, now, o.Judgement);
            if (Boss != null) Boss.OnAnswer(o.Judgement == Judgement.Perfect || o.Judgement == Judgement.Good);
            // 몸짓 방식은 키 하나 = 가락 한 토막(반주 화음에 맞춤). 판정을 먼저 보고 소리를 낸다(같은 프레임이라 늦지 않다):
            // 길게 누르는 몸짓을 시작했으면 토막 끝음을 홀드 끝까지 이어 분다(음이 툭 끊기지 않게).
            if (gesture && calmVoice.HasChords)
            {
                bool holdStarted = Session.LastHoldStartAt != holdStartedBefore && Session.Holding != null;
                calmVoice.PlayPhrase(Session, CalmInstrument, (PhraseKind)k, now, 1f, true, holdStarted ? Session.Holding.HoldEndAt : 0, CalmVoice.SnapsToBeat(o.Judgement));
            }
            if (o.Judgement != Judgement.Ignored) Judge(o.Judgement, o.Offset);
            NoticeForgiven();
            if (o.Motif)
            {
                AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.6f);
                Say(Hud.Text("habitat.calm_motif", "좋아하는 가락을 찾았어요! 편안함이 크게 올라요."));
            }
            // 판정 소리도 곡의 음으로(종소리·막힌 음). 벌이 없는 끼어들기는 소리를 내지 않는다.
            if (o.Judgement != Judgement.Interrupt || (Session.Tier != null && Session.Tier.InterruptPenalty > 0))
                JudgeSound(o.Judgement, now, gesture);
            // 어울림 겹(괴물이 3도 위로 따라 부름)은 콤보가 이어지는 동안만.
            if (wasHarmony && !Session.IsHarmony) AudioService.SetCalmHarmony(false);
            if (!wasHarmony && Session.IsHarmony)
            {
                AudioService.PlaySfx(SoundKeys.CalmHarmony);
                AudioService.SetCalmHarmony(true);
                Say(Hud.Text("habitat.harmony", "어울림! 라비가 같이 노래해요. 편안함이 더 빨리 올라요."));
            }
            if (o.Failed)
            {
                CalmFailed();
                return;
            }
            if (o.Completed) CalmCompleted();
        }

        /// <summary>달래기가 실패·그만두기로 끝나도 알아낸 취향은 도감에 남긴다(다음에 다시 올 이유).</summary>
        private void RememberCalm()
        {
            if (Session == null || CalmSpec == null) return;
            if (CalmMemory.Record(save.DexFor(CalmSpec.Id), Session, Session.CurrentMood) > 0)
                Say(Hud.Text("habitat.calm_tastes_saved", "알아낸 취향을 도감에 적었어요."));
        }

        private void Judge(Judgement j, double offset)
        {
            LastJudgement = j;
            LastOffset = offset;
            LastJudgeAt = Elapsed;
        }

        private void CancelCalm(string message)
        {
            // 그만두면 우두머리는 덤불에 남고, 다음에 처음(1단계)부터. 여러 번 도전할 수 있는 우두머리면 하던 데서 이어 간다.
            if (Boss != null && Boss.KeepsProgress)
            {
                KeepBossCalm();
                bossWaiting = Boss;
                message = Hud.Text("boss.wait.stopped", "우두머리가 기다려 줘요. 다시 부르면 이어서 겨뤄요.");
            }
            else bossCalmSession = null;
            Boss = null;
            calmTiming.End("stopped");
            CalmSound.Current.StopMusic();
            AudioService.StopPhrases();
            RememberCalm();
            Session = null;
            ExploreAlert = System.Math.Min(ExploreAlert, 50);
            EndProbe();
            Say(message);
        }

        private void CalmFailed()
        {
            if (Boss != null && Boss.LoseTry()) { BossWaitsForRetry(); return; }
            bool bossFled = Boss != null;
            bossWaiting = null;
            Boss = null;
            bossCalmSession = null;
            calmTiming.End("failed");
            AudioService.StopPhrases();
            // 실패: 반주를 천천히(2.5초) 줄이고, 라비가 힘없이 내려가는 세 음을 부른다. 징글이 곡을 끊지 않게.
            AudioService.StopCalm(2.5f);
            if (!calmVoice.PlaySigh(Session, CalmNow)) AudioService.PlaySfx(SoundKeys.JingleFlee);
            RememberCalm();
            Tutorial.Report(TutorialSignal.CalmFailed);
            var b = ActiveBush;
            var spec = CalmSpec;
            // 실패 처리 뒤에는 비워진 상태를 다시 쓰지 않고 바로 빠져나온다(작업 규칙 2번: 실패·종료 처리).
            Session = null;
            EndProbe();
            if (b != null && !retryUsed && HasAbility(CompanionAbility.Retry))
            {
                // 연못잉어: 방문마다 한 번은 괴물이 달아나지 않고 덤불에 남는다. 다시 E로 살펴 처음부터 달랜다.
                retryUsed = true;
                Say(Hud.Format("habitat.retry", "{0} 덕분에 라비가 기다려 줘요. 다시 살펴 달래 봐요.", HintText.MonsterName("carp")));
            }
            else if (b != null)
            {
                if (bossFled) TrailBossRules.EndBout(save, TrailBossRules.DefenseFor(Habitat.Id));
                TargetFlees(b, Hud.Format("habitat.fled_calm", "경계가 가득 차서 {0} 달아났어요.", HintText.J(HintText.MonsterName(spec.Id), "이", "가")));
            }
            else if (Fierce != null && Fierce.Guard)
            {
                // 길목지기는 싸우지 않고, 잠이 깨서 한동안 길을 단단히 막는다.
                Fierce.WakeOffset = Elapsed;
                Say(Hud.Text("guard.calm_failed", "길목지기가 잠이 깨서 길을 더 단단히 막아요."));
            }
            else if (Fierce != null)
            {
                // 사나운 괴물은 기운을 차리고 다시 덤빈다.
                Fierce.Tired = false;
                Fierce.Aware = true;
                Fierce.Hp = Mathf.Max(Fierce.Hp, (float)(Fierce.MaxHp * FierceRules.HpAfterFailedTaming));
                Warn(Hud.Text("habitat.fierce_recovered", "사나운 라비가 화를 내며 기운을 차렸어요!"));
            }
            ExploreAlert = 0;
        }

        // ---------- 흔적 우두머리 보스전(동료 합주) ----------
        // 1단계: 몸짓 대답(달래기 그대로) + 우두머리 방어(안개 장막·가시 갑옷). 맞힌 대답이 합주 게이지를 채우고,
        //        다 차면 응원 키로 동료 스킬(무대 연출)을 써서 방어를 깬다. 편안함이 다 차면 기세 1칸이 꺾인다.
        // 2단계: 공연 시스템(BandConcert 보스 판)으로 동료·우두머리와 함께 공연. 맞힌 노트가 남은 기세 2칸을 꺾는다.
        //        합주 게이지가 차면 동료 솔로(맞힌 노트 두 배). 곡이 끝났을 때 기세를 다 꺾었으면 테이밍 성공.
        // 시안: /mnt/project-files/mockups/boss-companion-duet/ (사용자 승인 12-17)

        /// <summary>지금 우두머리와 겨루는 중이면 그 상태(화면 BossDuetHud가 읽는다). 아니면 null.</summary>
        public BossDuelState Boss { get; private set; }
        // 1단계에서 쓴 달래기 판. 2단계에서 이기면 결과 창(판정 수·등급)에 이 판을 쓴다.
        private CalmSession bossCalmSession;
        private BandConcert bossConcert;
        private BandConcertHud bossConcertHud;
        private int bossPerfectSeen, bossGoodSeen;
        // 공연이 Esc로 멈춘 프레임. 같은 프레임의 Esc를 "포기"로 또 읽지 않게 한다(Update 순서가 정해져 있지 않다).
        private int bossStopFrame = -1;
        /// <summary>2단계 공연 판(화면이 노트 길 위에 칸을 얹을 때 쓴다). 없으면 null.</summary>
        public BandConcert BossConcertRun { get { return bossConcert; } }

        /// <summary>합주 스킬을 쓸 동료 = 함께 온 동료 중 쓰러지지 않은 첫째. 없으면 null.</summary>
        private string FirstCompanionSpecies()
        {
            for (int i = 0; i < Companions.Count; i++)
                if (!Companions[i].Down && Companions[i].Spec != null) return Companions[i].Spec.Id;
            return null;
        }

        /// <summary>편안함이 다 찼다: 보스전 1단계면 2단계로, 아니면 테이밍 성공.</summary>
        private void CalmCompleted()
        {
            if (Boss != null && Boss.Stage == BossStage.Duel) BossDuelCleared();
            else CalmSucceeded();
        }

        private void CastBossSkill(double now)
        {
            if (Boss == null) return;
            if (!Boss.HasCompanion) { Say(Hud.Text("boss.duet.no_companion", "함께 온 동료가 없어요")); return; }
            if (!Boss.Cast(now)) { Say(Hud.Text("boss.duet.not_ready", "합주 게이지가 아직 덜 찼어요")); return; }
            if (Session != null) Session.ExtraGainScale = Boss.DuelGainScale;
            AudioService.PlaySfx(SoundKeys.MonsterCall(Boss.CompanionSpeciesId), 0.6f);
            AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.7f);
            Say(Hud.Format("boss.cast", "{0}: {1}!", HintText.MonsterName(Boss.CompanionSpeciesId), Hud.Text(CompanionSkillRules.NameKey(Boss.CompanionSpeciesId), Boss.CompanionSpeciesId)));
            Say(Hud.Text("boss.defense.broken", "방어를 깼어요! 기세가 두 배로 꺾여요."));
            PlayJournal.Write("보스", "1단계 스킬 " + Boss.CompanionSpeciesId);
        }

        // 그만둔 우두머리(BossDuelState.KeepsProgress). 이 구역에 있는 동안 다시 부르면 이 상태로 이어서 겨룬다.
        private BossDuelState bossWaiting;
        // 앞 판에서 채운 편안함.
        private double bossCalmKept;

        private void KeepBossCalm()
        {
            if (Boss != null && Boss.KeepsProgress && Boss.Stage == BossStage.Duel && Session != null) bossCalmKept = Session.Calm;
        }

        /// <summary>1단계에서 경계가 가득 찼지만 기회가 남았다: 창을 닫지 않고 "눌러서 시작"으로 돌아간다. 편안함·합주 게이지·깬 방어는 남는다.</summary>
        private void BossWaitsForRetry()
        {
            KeepBossCalm();
            calmTiming.End("boss-retry");
            AudioService.StopPhrases();
            AudioService.StopCalm(2.5f);
            if (!calmVoice.PlaySigh(Session, CalmNow)) AudioService.PlaySfx(SoundKeys.CalmMiss);
            RememberCalm();
            Session = null;
            ExploreAlert = 0;
            LastJudgeAt = -10;
            calmHeadline = Hud.Text("boss.wait.retry", "우두머리가 기다려 줘요. 채운 편안함은 그대로예요.");
            PlayJournal.Write("보스", "1단계 다시 편안함 " + (int)bossCalmKept);
        }

        /// <summary>1단계 끝: 기세 1칸이 꺾이고, 2단계 공연을 기다리는 화면으로 넘어간다.</summary>
        private void BossDuelCleared()
        {
            CalmSound.Current.StopMusic();
            AudioService.StopPhrases();
            if (!calmVoice.PlayCadence(Session, CalmNow)) AudioService.PlaySfx(SoundKeys.CalmHarmony);
            bossCalmSession = Session;
            Session = null;
            Boss.ClearDuel();
            Phase = HabitatPhase.BossConcert;
            AudioService.EndCalmFocus(); // 기다리는 동안은 서식지 곡. 공연이 시작되면 공연이 다시 집중을 건다.
            Say(Hud.Text("boss.stage1_clear", "기세가 꺾였어요! 2단계: 동료와 함께 공연해요."));
            PlayJournal.Write("보스", "1단계 성공");
            Tutorial.Report(TutorialSignal.BossConcertReady); // 처음 한 번 2단계 공연 도움말(노트로 기세 꺾기·동료 솔로)
        }

        private void UpdateBossConcert()
        {
            if (Boss == null) { EndProbe(); return; }
            if (Boss.Stage == BossStage.ConcertReady)
            {
                if (UnityEngine.Time.frameCount == bossStopFrame) return;
                if (PlayInput.Back) { BossGiveUp(); return; }
                if (PlayInput.Interact || PlayInput.Confirm) StartBossConcert();
                return;
            }
            if (Boss.Stage != BossStage.Concert || bossConcert == null || bossConcert.State != BandConcert.Phase.Playing) return;
            var ses = bossConcert.Session;
            double t = bossConcert.SongTime;
            // 판정 수가 늘어난 만큼 기세 점수를 더한다(공연 판정 코드는 고치지 않고 결과만 읽는다).
            while (bossPerfectSeen < ses.Perfect) { bossPerfectSeen++; Boss.OnConcertHit(true, t); }
            while (bossGoodSeen < ses.Good) { bossGoodSeen++; Boss.OnConcertHit(false, t); }
            if (PlayInput.Cheer)
            {
                if (Boss.Cast(t))
                {
                    AudioService.PlaySfx(SoundKeys.MonsterCall(Boss.CompanionSpeciesId), 0.5f);
                    PlayJournal.Write("보스", "2단계 솔로 " + Boss.CompanionSpeciesId);
                }
            }
        }

        private void EnsureBossConcert()
        {
            if (bossConcert != null) return;
            // 마을 공연과 같은 판정·악보·화면(BandConcert·BandConcertHud)을 서식지 자식 오브젝트에 붙인다(공연 테스트 화면과 같은 방식).
            var host = new GameObject("BossConcert");
            host.transform.SetParent(transform, false);
            bossConcert = host.AddComponent<BandConcert>();
            bossConcert.Setup(new VillageContext { Root = root, Toast = _ => { } });
            bossConcertHud = host.AddComponent<BandConcertHud>();
            bossConcertHud.Setup(bossConcert);
            bossConcertHud.Overlay = DrawBossConcertOverlay;
            if (BossSceneRules.Enabled) bossConcertHud.Back = view => BossSceneCast.DrawConcertBack(this, view);
            bossConcert.BossFinished = OnBossConcertFinished;
            bossConcert.BossStopped = OnBossConcertStopped;
        }

        private void DrawBossConcertOverlay(Rect view, float s)
        {
            BossDuetHud.DrawConcertOverlay(this, view, s);
        }

        private readonly List<MonsterInstance> bossMembers = new List<MonsterInstance>();

        private void StartBossConcert()
        {
            if (CalmSpec == null) { BossGiveUp(); return; }
            EnsureBossConcert();
            // 무대: 함께 온 동료들 + 우두머리(같은 종의 임시 개체, 저장에 넣지 않는다).
            bossMembers.Clear();
            for (int i = 0; i < Companions.Count && bossMembers.Count < BandRules.MaxSeats - 1; i++)
                if (!Companions[i].Down) bossMembers.Add(Companions[i].Monster);
            bossMembers.Add(new MonsterInstance { Id = -1, SpeciesId = CalmSpec.Id, Level = 1 });
            if (!bossConcert.BeginBoss(TrailBossRules.ConcertSong, TrailBossRules.ConcertDifficulty(CalmSpec.Grade), bossMembers))
            {
                Say(Hud.Text("boss.duet.not_ready", "합주 게이지가 아직 덜 찼어요"));
                return;
            }
            Boss.BeginConcert(bossConcert.Session.Units, bossConcert.SongTime);
            bossPerfectSeen = bossGoodSeen = 0;
            PlayJournal.Write("보스", "2단계 시작 노트 " + bossConcert.Session.Units + " 필요 " + Boss.ConcertNeed);
        }

        private void OnBossConcertStopped()
        {
            if (Boss == null) return;
            Boss.PauseConcert();
            bossStopFrame = UnityEngine.Time.frameCount;
            Say(Hud.Format("boss.paused", "공연이 멈췄어요. {0} 키로 2단계를 처음부터 다시 해요.", PlayInput.KeyName("Interact")));
        }

        private void OnBossConcertFinished(bool failed)
        {
            if (Boss == null) return;
            var stage = Boss.FinishConcert(failed);
            PlayJournal.Write("보스", "2단계 끝 " + stage + " 점수 " + Boss.ConcertPoints + "/" + Boss.ConcertNeed);
            if (stage == BossStage.Won)
            {
                // 결과 창은 1단계 판의 판정 수로 만든다. CalmSucceeded가 Phase·Session·Boss를 모두 정리한다.
                Session = bossCalmSession;
                Phase = HabitatPhase.Calm;
                CalmSucceeded();
                return;
            }
            if (stage == BossStage.ConcertReady)
            {
                // 기회가 남았다: 달아나지 않고 2단계 앞으로 돌아간다. 깎은 기세는 남는다.
                bossStopFrame = UnityEngine.Time.frameCount;
                AudioService.PlaySfx(SoundKeys.CalmMiss);
                PlayHabitatMusic();
                return;
            }
            BossLost();
        }

        /// <summary>2단계에서 기세를 다 못 꺾었다: 우두머리가 달아난다(그날 흔적 길 끝).</summary>
        private void BossLost()
        {
            calmTiming.End("boss-lost");
            AudioService.PlaySfx(SoundKeys.JingleFlee);
            var b = ActiveBush;
            TrailBossRules.EndBout(save, Boss.Defense);
            Boss = null;
            bossWaiting = null;
            bossCalmSession = null;
            Session = null;
            EndProbe();
            if (b != null) TargetFlees(b, Hud.Text("boss.lost", "우두머리의 기세가 남아 있어 달아났어요."));
            ExploreAlert = 0;
        }

        /// <summary>2단계 시작 전에 Esc: 그만둔다. 우두머리는 덤불에 남아 다음에 1단계부터 다시 겨룬다.</summary>
        private void BossGiveUp()
        {
            Session = bossCalmSession;
            Phase = HabitatPhase.Calm;
            CancelCalm(Hud.Text("habitat.calm_stopped", "달래기를 그만뒀어요."));
        }

        // ---------- 폭풍 공연(StormEncounter가 부른다) ----------

        public void BeginStormConcert()
        {
            Phase = HabitatPhase.StormConcert;
        }

        public void EndStormConcert()
        {
            Phase = HabitatPhase.Explore;
            PlayHabitatMusic();
        }

        /// <summary>폭풍 공연에 성공했다: 폭풍매를 테이밍한다. 결과 창·목장 자리·경험치는 평소 테이밍과 같은 길을 탄다.</summary>
        public void StormTamed(int perfect, int good, int miss, int bestCombo)
        {
            AudioService.PlaySfx(SoundKeys.JingleTame);
            AudioService.PlaySfx(SoundKeys.MonsterCall(StormQuestRules.Species), 0.45f);
            if (!save.DexFor(StormQuestRules.Species).Caught) AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.5f);
            ActiveBush = null;
            FinishTaming(MonsterCatalog.Get(StormQuestRules.Species), null, perfect, good, miss, bestCombo);
        }

        private void CalmSucceeded()
        {
            calmTiming.End("success");
            CalmSound.Current.StopMusic();
            // 성공: 징글 대신 지금 곡의 마지막 화음 → 첫 화음으로 닫고, 라비가 따라 부른다(곡이 끝난 것처럼).
            // 다음 박에 맞춰 시작한다. 화음표가 없으면 예전 징글.
            if (!calmVoice.PlayCadence(Session, CalmNow)) AudioService.PlaySfx(ActiveBush == null ? SoundKeys.JingleTame : SoundKeys.JingleBefriend);
            // 친해진 괴물이 기뻐서 운다(끝 화음 노래보다 작게).
            AudioService.PlaySfx(SoundKeys.MonsterCall(CalmSpec.Id), 0.45f);
            if (!save.DexFor(CalmSpec.Id).Caught) AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.5f);
            Tutorial.Report(TutorialSignal.CalmSucceeded);
            FinishTaming(CalmSpec, Session, Session.PerfectCount, Session.GoodCount, Session.MissCount, Session.BestCombo);
        }

        /// <summary>테이밍 성공 뒤 공통 처리(개체 만들기, 목장, 경험치, 도감, 동료, 결과 창, 저장). s는 달래기 판이고, 폭풍 공연으로 테이밍했으면 null.</summary>
        private void FinishTaming(MonsterSpec spec, CalmSession s, int perfect, int good, int miss, int bestCombo)
        {
            bool fierce = ActiveBush == null;
            bool variant = random.NextDouble() < RanchRules.WildVariantChance || DevForceLumi; // DevForceLumi: 시험 키 F12
            // 흔적 길 끝 라비(흔적 우두머리): 색 다른 확률은 평소대로(사용자 12-17 "이로치는 더 희귀하게"),
            // 대신 능력치가 센 개체로 남는다(TrailBossRules.ApplyStats). 흔적 길 덤 노래는 그대로.
            bool trailDen = ActiveBush != null && ActiveBush.IsTrailDen;
            if (trailDen)
            {
                MarkTrailDone();
                HearSong(HabitatEventKind.None);
            }
            var m = MonsterInstance.CreateWild(save.NextMonsterId++, spec, variant, random);
            LabiGrowthRules.GiveGender(save, m, random); // 같은 종 두 번째는 꼭 다른 성별
            if (trailDen && TrailBossRules.Enabled && ActiveBush.IsBossDen)
            {
                TrailBossRules.ApplyStats(m);
                TrailBossRules.EndBout(save, TrailBossRules.DefenseFor(Habitat.Id));
                Reward(Hud.Text("boss.won", "우두머리가 마음을 열었어요!"));
                PlayJournal.Write("보스", "승리 " + spec.Id);
            }
            Boss = null;
            bossWaiting = null;
            bossCalmSession = null;
            var res = new TamingResult
            {
                Monster = m, Spec = spec, Fierce = fierce,
                Perfect = perfect, Good = good, Miss = miss, BestCombo = bestCombo,
                Reward = fierce ? 6 : 2,
            };
            res.Rank = CalmGrade.Rank(res.Perfect, res.Good, res.Miss);
            res.RankBonus = CalmGrade.Bonus(res.Rank);
            res.Reward += res.RankBonus;
            if (HasAbility(CompanionAbility.Coins)) res.Reward += AbilityRules.CoinsExtra;
            if (VillageRules.HasRanchRoom(save)) save.Ranch.Add(m);
            else
            {
                res.RanchFull = true;
                // 목장이 가득 차도 겹치는 라비가 있으면 결과 창에서 바꿀지 묻는다(RanchSwapRules, 가상 플레이테스트 12-21).
                res.RanchSwapId = RanchSwapRules.Candidate(save, spec, variant);
                var outMon = res.RanchSwapId >= 0 ? save.FindMonster(res.RanchSwapId) : null;
                if (outMon != null)
                {
                    var outSpec = MonsterCatalog.Get(outMon.SpeciesId);
                    res.RanchSwapName = HintText.MonsterName(outMon.SpeciesId);
                    res.RanchSwapPrice = outSpec != null ? RanchRules.SellPrice(outMon, outSpec) : 0;
                    res.RanchSwapDuplicate = RanchSwapRules.IsDuplicate(save, outMon.Id);
                }
                else res.RanchSwapId = -1;
            }
            save.Coins += res.Reward;
            summary.Coins += res.Reward;
            var dex = save.DexFor(spec.Id);
            res.IsNew = !dex.Caught; // 도감에 적기 전에 본다: 처음 만난 종이면 결과 창에 "NEW"
            if (!res.RanchFull)
            {
                summary.Caught.Add(variant ? Hud.Format("result.lumi_name", "{0}(루미)", HintText.MonsterName(spec.Id)) : HintText.MonsterName(spec.Id)); // 루미(색 다른 변종)는 이름 뒤에 표시(★는 등급 별과 헷갈려 뺐다)
                summary.CaughtIds.Add(spec.Id);
                summary.CaughtVariant.Add(variant);
                summary.CaughtNew.Add(!dex.Caught); // 도감에 적기 전에 본다: 처음 만난 종이면 "NEW"
            }
            // 목동 경험치: ★ × 10, 처음 친구가 된 종은 2배, 사나운 라비는 더. 위 레벨 칸이 탐험으로 돌아오면 차오른다.
            res.Exp = ShepherdLevelRules.TameExp(spec.Grade, !dex.Caught) + (fierce ? ShepherdLevelRules.FierceCalmExp : 0);
            ShepherdLevelRules.Gain(save, res.Exp);
            // 목장 일: 테이밍은 노래 기운을 채운다(목장 라비가 일하는 힘, 사용자 결정 12-21).
            summary.SongEnergy += RanchWorkRules.GainEnergy(save, RanchWorkRules.EnergyFromTame);
            // 결과 창 경험치 카드: 더한 뒤 레벨과 그 레벨 안 진행(최대 레벨이면 가득).
            res.ExpLevel = ShepherdLevelRules.Level(save);
            int expIn, expNeed;
            ShepherdLevelRules.Progress(save.ShepherdExp, out expIn, out expNeed);
            res.ExpProgress = expNeed > 0 ? (float)expIn / expNeed : 1f;
            dex.Caught = true;
            dex.KnowsInstrument = true;
            // 별빛 숲 이야기: 전설을 들은 뒤 전설 속 라비를 길들이면 별자리 가락을 배운다(StarGroveRules.OnTamed).
            if (StarGroveRules.OnTamed(save, spec.Id))
            {
                // 결과 창이 닫히면 몸의 빛점이 하늘로 올라 별자리로 이어진다(시안 다).
                if (StarFx != null) StarFx.Constellation(Player.transform.position);
                Reward(Hud.Text("event.meteor.learned", "몸의 빛점이 별자리로 이어지며 가락을 들려줘요. 별자리 가락을 배웠어요!"));
                PlayJournal.Write("별빛 숲", "별자리 가락 배움 (" + spec.Id + " 테이밍)");
            }
            if (s != null) CalmMemory.Record(dex, s, s.CurrentMood);
            GiveSetRewards();

            // 마음이 통한 순간: 괴물이 있던 자리에서 하트가 떠오른다(괴물 그림이 사라지기 전 위치).
            if (revealed != null) HabitatFx.Hearts(transform, revealed.transform.position);
            else if (Fierce != null && s != null) HabitatFx.Hearts(transform, Fierce.Actor.transform.position);

            if (ActiveBush != null)
            {
                ActiveBush.Done = true;
            }
            else if (Fierce != null && s != null) // 폭풍 공연이면 곁에 있던 사나운 라비(시험 키 F4)와 상관없다
            {
                Fierce.Tamed = true;
                tamedFierce = true;
                if (Fierce.Guard)
                {
                    // 달래 준 길목지기는 그날 다시 길목을 지키지 않는다(구역에 다시 와도).
                    root.Day.FledToday.Add(GuardRules.PassedKey(Habitat.Id, Habitat.Zone));
                    Reward(Hud.Text("guard.calmed", "길목지기가 마음을 열고 길을 비켜 줬어요."));
                }
                save.AddMaterial(CraftMaterial.Fang, BuildingRules.FangsFromFierce);
                summary.Materials[(int)CraftMaterial.Fang] += BuildingRules.FangsFromFierce;
                if (Fierce.Ring != null) Fierce.Ring.enabled = false;
                Fierce.Actor.gameObject.SetActive(false);
            }
            // 동료 처리: 동료가 하나도 없으면 바로 따라오고, 아니면 결과 창에서 묻는다.
            res.Join = CompanionJoinRules.Decide(save, res.RanchFull);
            if (res.Join == CompanionJoin.AutoJoin) JoinAsCompanion(res);
            else if (res.Join == CompanionJoin.AskSwap)
            {
                var old = save.FindMonster(CompanionJoinRules.SwapOutId(save));
                res.SwapOutName = old != null ? HintText.MonsterName(old.SpeciesId) : "";
            }
            Result = res;
            HideRevealed(true);
            Player.StopAction();
            Session = null;
            Probe = null;
            ActiveBush = null;
            CalmSpec = null;
            ExploreAlert = 0;
            root.StoreSave();
            Phase = HabitatPhase.Result;
            PlayHabitatMusic();
        }

        // ---------- 사나운 괴물 ----------

        private void UpdateFierce(float dt)
        {
            if (!fierceSpawned && Plan.FierceId != null && Plan.FierceAt >= 0 && Elapsed >= Plan.FierceAt && Phase == HabitatPhase.Explore)
                SpawnFierce();
            var f = Fierce;
            if (f == null || f.Tamed) return;
            if (f.Guard)
            {
                UpdateGuard(f);
                return;
            }
            Vector2 fp = f.Actor.transform.position;
            // 종마다 싸움 버릇(알아채는 거리·빠르기·예고 시간)이 다르다. 구조체라 매 프레임 불러도 할당이 없다.
            var style = FierceRules.StyleOf(f.Spec.Id);
            float aware = (float)style.AwareMultiplier;
            // 살금살금이면 인식 범위 원도 좁아져 보인다(원 그림은 반지름 2타일로 그렸다).
            if (f.Ring != null)
            {
                f.Ring.enabled = !f.Aware;
                f.Ring.transform.localScale = Vector3.one * (Units.FromProto(FierceRules.AwareRadiusFor(Sneaking) * aware) / 2f);
            }
            float speed = Units.FromProto(20 + f.Spec.BaseSpeed * 4) * (float)style.SpeedMultiplier;

            if (f.Tired)
            {
                f.Actor.Moving = false;
                if (Phase != HabitatPhase.Probe)
                {
                    f.Hp = Mathf.Min(f.MaxHp, f.Hp + 0.8f * dt);
                    if (f.Hp >= f.MaxHp * FierceRules.RecoverAt)
                    {
                        f.Tired = false;
                        f.Aware = true;
                        Warn(Hud.Text("habitat.fierce_up", "사나운 라비가 다시 일어났어요!"));
                    }
                }
                return;
            }

            // 알아채기: 플레이어나 동료가 인식 범위 안에 들어오면.
            if (!f.Aware)
            {
                // 알아채는 거리 배율은 거리를 나눠서 적용한다(배율 1.4면 1.4배 먼 곳까지 알아챈다).
                double pd = Units.ToProto(Vector2.Distance(Player.transform.position, fp)) / aware;
                // 달빛 자장가: 사나운 괴물이 졸려 덜 알아챈다(거리를 더 멀게 쳐서 인식 범위가 약 0.6배).
                if (MoonSong) pd /= 0.6;
                bool notice = FierceRules.NoticesPlayer(pd, Sneaking);
                foreach (var c in Companions)
                    if (!c.Down && FierceRules.NoticesCompanion(Units.ToProto(Vector2.Distance(c.Actor.transform.position, fp)) / aware, Sneaking)) notice = true;
                if (notice)
                {
                    f.Aware = true;
                    AudioService.PlaySfx(SoundKeys.FierceNotice);
                    AudioService.PlaySfx(SoundKeys.MonsterCall(f.Spec.Id), 0.8f);
                    AudioService.PlayMusic(SoundKeys.MusicBattle, 0.5f);
                    Warn(Hud.Format("habitat.fierce_noticed", "{0} 알아챘어요! 동료가 맞서 싸워요. Space로 응원!", HintText.J(HintText.MonsterName(f.Spec.Id), "이", "가")));
                }
                else
                {
                    if (style.Wanders) Wander(f, dt, speed * 0.4f);
                    else f.Actor.Moving = false; // 늪악어: 진흙 속에서 가만히 기다린다
                    return;
                }
            }

            // 도움말 카드는 사나운 라비가 화면에 다 보일 때 부른다(화면 밖에서 알아채고 달려오는 중이면 기다린다).
            if (!fierceCardAsked && FullyInView(f.Actor.Body))
            {
                fierceCardAsked = true;
                Tutorial.Report(TutorialSignal.FierceNoticed);
            }

            // 싸우기: 가장 가까운 동료(없으면 플레이어)에게 다가가 문다.
            Transform target = Player.transform;
            CompanionState targetC = null;
            float best = float.MaxValue;
            foreach (var c in Companions)
            {
                if (c.Down) continue;
                float d = Vector2.Distance(c.Actor.transform.position, fp);
                if (d < best)
                {
                    best = d;
                    target = c.Actor.transform;
                    targetC = c;
                }
            }
            Vector2 to = (Vector2)target.position - fp;
            if (to.magnitude > FierceAttackRange * 0.8f)
            {
                var step = fp + to.normalized * speed * dt;
                if (!Blocked(step)) f.Actor.transform.position = step;
                f.Actor.Moving = true;
                f.Actor.Face(to);
            }
            else f.Actor.Moving = false;

            f.Cooldown -= dt;
            // 공격은 움츠려 예고(0.35초, 소리와 함께) → 덮치기 순서라, 보고 피하거나 응원할 틈이 있다.
            if (f.Windup > 0)
            {
                f.Windup -= dt;
                if (f.Windup > 0) return;
            }
            else if (to.magnitude <= FierceAttackRange && f.Cooldown <= 0)
            {
                f.Windup = (float)style.Windup;
                f.Actor.PlayAction("attack", f.Windup);
                AudioService.PlaySfx(SoundKeys.FierceWindup);
                return;
            }
            if (to.magnitude <= FierceAttackRange * 1.3f && f.Cooldown <= 0)
            {
                f.Cooldown = Mathf.Max(0.6f, 1.6f - f.Spec.BaseSpeed * 0.1f);
                if (targetC != null)
                {
                    targetC.Hp -= AbilityRules.FierceDamage(f.Spec.BaseAttack, HasAbility(CompanionAbility.Shield));
                    AudioService.PlaySfx(SoundKeys.BattleHitHeavy, 1f, 0.05f);
                    Shake(0.18f);
                    HabitatFx.Hit(transform, targetC.Actor.transform.position);
                    if (targetC.Hp <= 0) CompanionDown(targetC);
                }
                else
                {
                    // 동료가 없으면 플레이어가 놀라 서식지에서 도망친다.
                    Say(Hud.Text("habitat.player_fled", "사나운 라비에게 쫓겨 서식지를 빠져나왔어요."));
                    summary.ChasedOut = true;
                    Leave();
                }
            }
        }

        private void Wander(FierceState f, float dt, float speed)
        {
            f.WanderTimer -= dt;
            Vector2 fp = f.Actor.transform.position;
            if (f.WanderTimer <= 0 || Vector2.Distance(fp, f.WanderTarget) < 0.3f)
            {
                f.WanderTimer = 2 + (float)random.NextDouble() * 3;
                f.WanderTarget = fp + new Vector2((float)random.NextDouble() * 6 - 3, (float)random.NextDouble() * 6 - 3);
            }
            Vector2 to = f.WanderTarget - fp;
            var step = fp + to.normalized * speed * dt;
            if (to.magnitude > 0.3f && !Blocked(step))
            {
                f.Actor.transform.position = step;
                f.Actor.Moving = true;
                f.Actor.Face(to);
            }
            else
            {
                f.Actor.Moving = false;
                f.WanderTimer = 0;
            }
        }

        /// <summary>지금 E로 사나운 라비를 달랠 수 있는지: 지친 사나운 라비 곁, 또는 길목지기가 알아채는 거리 바로 밖.</summary>
        private bool CanCalmFierceHere()
        {
            if (Fierce == null || Fierce.Tamed) return false;
            float d = Vector2.Distance(Player.transform.position, Fierce.Actor.transform.position);
            if (Fierce.Guard) return d < (float)GuardRules.WatchRadius + 1f;
            return Fierce.Tired && d < InteractRange + 0.5f;
        }

        private Sprite guardDoze0, guardDoze1;

        private void SpawnGuard()
        {
            var spec = MonsterCatalog.Get(Guard.SpeciesId);
            if (spec == null)
            {
                Guard = null;
                return;
            }
            fierceSpawned = true;
            var at = new Vector2(Guard.At.X + 0.5f, Guard.At.Y + 0.3f);
            int max = FierceRules.MaxHpOnDay(spec, save.Day);
            Fierce = new FierceState { Spec = spec, MaxHp = max, Hp = max, WanderTarget = at, Guard = true };
            Fierce.Actor = Actor.Create(transform, "Guard", "monster." + spec.Id, at, "l");
            Fierce.Ring = HabitatFx.Ring(Fierce.Actor.transform, (float)GuardRules.WatchRadius);
            // 조는 표시(작은 z): 그림은 미리 찾아 두고 매 프레임 켜고 끄기만 한다(작업 규칙 1번).
            guardDoze0 = SpriteRegistry.Frame("fx.doze", "loop", 0);
            guardDoze1 = SpriteRegistry.Frame("fx.doze", "loop", 1);
            var dz = new GameObject("Doze");
            dz.transform.SetParent(Fierce.Actor.transform, false);
            dz.transform.localPosition = new Vector3(0.6f, 1.5f, 0);
            Fierce.Doze = dz.AddComponent<SpriteRenderer>();
            Fierce.Doze.sprite = guardDoze0;
            Fierce.Doze.sortingOrder = 60;
            Fierce.Doze.enabled = false;
            Say(Hud.Format("guard.appear", "{0} 길목을 지키고 있어요. 졸 때 살금살금 지나가거나, 다가가 [{1}]로 달래 보세요.", HintText.J(HintText.MonsterName(spec.Id), "이", "가"), PlayInput.KeyName("Interact")));
        }

        /// <summary>
        /// 길목지기: 제자리에서 졸았다 깼다 한다. 깨어 있을 때 알아채는 거리 안에 들어오면 목동을 원 밖으로 밀어낸다.
        /// 졸 때 살금살금이면 지나가고, 졸 때 뛰면 깬다. 차분한 동료가 있으면 자장가로 재워 그날은 늘 지나간다.
        /// </summary>
        private void UpdateGuard(FierceState f)
        {
            Vector2 fp = f.Actor.transform.position;
            f.Actor.Moving = false;
            bool dozing = f.Lulled || GuardRules.Dozing(Elapsed, f.WakeOffset);
            if (f.Doze != null)
            {
                f.Doze.enabled = dozing;
                if (dozing) f.Doze.sprite = ((int)(Elapsed * 2f)) % 2 == 0 ? guardDoze0 : guardDoze1;
            }
            if (Phase != HabitatPhase.Explore) return;
            Vector2 p = Player.transform.position;
            float d = Vector2.Distance(p, fp);
            if (!f.Lulled && d < GuardRules.WatchRadius + 1.5f && HasAbility(CompanionAbility.Calm))
            {
                f.Lulled = true;
                Reward(Hud.Text("guard.lulled", "차분한 동료의 자장가에 길목지기가 깊이 잠들었어요. 지나가도 돼요."));
                return;
            }
            if (dozing && !f.Lulled && !Sneaking && Player.Moving && d < GuardRules.WatchRadius)
            {
                // 졸 때 뛰면 발소리에 깬다: 지금부터 깨어 있는 시간을 처음부터 센다.
                f.WakeOffset = Elapsed;
                dozing = false;
            }
            if (!GuardRules.Blocks(d, dozing, Sneaking, f.Lulled)) return;
            Vector2 dir = p - fp;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();
            var np = fp + dir * ((float)GuardRules.WatchRadius + 0.05f);
            if (!Blocked(np)) Player.transform.position = np;
            f.Actor.Face(dir);
            if (Elapsed >= f.NextBlockSay)
            {
                f.NextBlockSay = Elapsed + 4f;
                AudioService.PlaySfx(SoundKeys.MonsterCall(f.Spec.Id), 0.5f);
                WarnHere(Hud.Format("guard.block", "{0} 길을 막아요. 머리 위에 z가 뜨면 살금살금 지나가거나, [{1}]로 달래 보세요.", HintText.J(HintText.MonsterName(f.Spec.Id), "이", "가"), PlayInput.KeyName("Interact")));
            }
        }

        private void SpawnFierce()
        {
            fierceSpawned = true;
            var spec = MonsterCatalog.Get(Plan.FierceId);
            if (spec == null) return;
            // 플레이어에게서 가장 먼 덤불 근처에서 나온다.
            Vector2 at = Bushes[0].Pos;
            float far = -1;
            foreach (var b in Bushes)
            {
                float d = Vector2.Distance(Player.transform.position, b.Pos);
                if (d > far)
                {
                    far = d;
                    at = b.Pos + new Vector2(1.2f, 0);
                }
            }
            if (Blocked(at)) at += new Vector2(-2.4f, 0);
            int max = FierceRules.MaxHpOnDay(spec, save.Day);
            Fierce = new FierceState { Spec = spec, MaxHp = max, Hp = max, WanderTarget = at };
            Fierce.Actor = Actor.Create(transform, "Fierce", "monster." + spec.Id, at, "l");
            Fierce.Ring = HabitatFx.Ring(Fierce.Actor.transform, Units.FromProto(FierceRules.AwareRadius));
            Say(Hud.Format("habitat.fierce_appear", "어디선가 {0}의 울음소리가 들려요. 점선 원 안에 들어가면 알아채요.", HintText.MonsterName(spec.Id)));
        }

        private void CompanionDown(CompanionState c)
        {
            c.Down = true;
            root.Day.DownedToday.Add(c.Monster.Id);
            summary.Downed.Add(HintText.MonsterName(c.Spec.Id));
            HabitatFx.Poof(transform, c.Actor.transform.position);
            AudioService.PlaySfx(SoundKeys.BattleCompanionDown);
            c.Actor.gameObject.SetActive(false);
            Warn(Hud.Format("habitat.companion_down", "{0} 쓰러졌어요. 오늘은 더 못 데려가요.", HintText.J(HintText.MonsterName(c.Spec.Id), "이", "가")));
        }

        private void Cheer()
        {
            if (Fierce == null || !Fierce.Aware || Fierce.Tired || Fierce.Tamed) return;
            if (CheerCooldownLeft > 0) return;
            CheerCooldownLeft = CheerCooldown;
            CheerLeft = CheerDuration;
            Player.PlayAction("act.cheer", 0.8f);
            Tutorial.Report(TutorialSignal.CheerPlayed);
            AudioService.PlaySfx(SoundKeys.BattleCheer);
            foreach (var c in Companions)
            {
                if (c.Down) continue;
                c.Hp = Mathf.Min(c.Monster.Hp, c.Hp + 2);
            }
            Say(Hud.Text("habitat.cheer", "응원! 동료의 힘이 잠깐 세지고 체력이 조금 차요."));
        }

        // ---------- 동료 ----------

        private void UpdateCompanions(float dt)
        {
            if (CheerLeft > 0) CheerLeft -= dt;
            if (CheerCooldownLeft > 0) CheerCooldownLeft -= dt;
            bool fighting = Fierce != null && Fierce.Aware && !Fierce.Tired && !Fierce.Tamed && Phase != HabitatPhase.Calm;
            bool hasTire = fighting && HasAbility(CompanionAbility.Tire);
            // 길은 목동의 이번 프레임 이동(걷기, 문지기에게 밀림)이 다 끝난 여기서 적는다
            Vector2 lead = Player.transform.position;
            float leadSpeed = dt > 0f ? Mathf.Min(WalkSpeed, (lead - trailLast).magnitude / dt) : 0f;
            trailLast = lead;
            trail.Record(lead.x, lead.y);
            int n = 0;
            foreach (var c in Companions)
            {
                if (c.Down) continue;
                n++;
                Vector2 cp = c.Actor.transform.position;
                float sp = Units.FromProto(30 + c.Monster.Speed * 4);
                if (!fighting)
                {
                    FollowLeader(c, cp, n, leadSpeed, sp, dt);
                    continue;
                }
                Vector2 goal = Fierce.Actor.transform.position;
                c.Cooldown -= dt;
                float d = Vector2.Distance(cp, goal);
                if (d <= FierceAttackRange && c.Cooldown <= 0)
                {
                    c.Cooldown = Mathf.Max(0.45f, 1.5f - c.Monster.Speed * 0.1f);
                    float dmg = c.Monster.Attack * (CheerLeft > 0 ? 1.5f : 1f);
                    if (hasTire) dmg *= (float)AbilityRules.TireDamageMultiplier;
                    c.Actor.PlayAction("attack", 0.3f);
                    Fierce.Hp -= dmg;
                    AudioService.PlaySfx(SoundKeys.BattleHit, 0.8f, 0.08f);
                    HabitatFx.Hit(transform, goal);
                    if (FierceRules.IsTired(Mathf.CeilToInt(Fierce.Hp), Fierce.MaxHp))
                    {
                        Fierce.Tired = true;
                        Fierce.Hp = Mathf.Max(1, Fierce.Hp);
                        wonFight = true;
                        AudioService.PlaySfx(SoundKeys.FierceTired);
                        PlayHabitatMusic();
                        Reward(Hud.Format("habitat.fierce_tired", "{0} 지쳤어요! 다가가 [{1}]로 달래면 길들일 수 있어요.", HintText.J(HintText.MonsterName(Fierce.Spec.Id), "이", "가"), PlayInput.KeyName("Interact")));
                    }
                }
                if (d < FierceAttackRange * 0.7f) goal = cp;
                Vector2 to = goal - cp;
                if (to.magnitude > 0.15f)
                {
                    float step = Mathf.Min(to.magnitude, sp * dt * (to.magnitude > 4 ? 2f : 1f));
                    c.Actor.transform.position = cp + to.normalized * step;
                    c.Actor.Moving = true;
                    if (to.sqrMagnitude > 0.0025f) c.Actor.Face(to);
                }
                else c.Actor.Moving = false;
            }
        }

        // 구역에 들어설 때 동료가 서는 자리(BuildCompanions와 같다): 목동 왼쪽으로 한 마리마다 이만큼
        private const float StandLeft = 0.8f, StandDown = 0.4f;

        /// <summary>목동이 지나온 길을 밟아 n번째로 따라간다. 판단은 FollowTrail·FollowStep·FollowGait(테스트 FollowTrailTests).</summary>
        private void FollowLeader(CompanionState c, Vector2 cp, int n, float leadSpeed, float own, float dt)
        {
            float distance = FollowStep.HabitatSpacing * n, gx, gy;
            float left = trail.Behind(distance, out gx, out gy) / distance;
            // 아직 줄이 안 펴졌으면 처음 선 자리에서 길 쪽으로 천천히 들어온다
            gx -= StandLeft * n * left;
            gy -= StandDown * left;
            Vector2 at = cp;
            FollowStep.Toward(ref at.x, ref at.y, gx, gy, leadSpeed, own, dt);
            c.Actor.transform.position = at;
            c.Gait.Step(at.x - cp.x, at.y - cp.y, dt);
            c.Actor.Moving = c.Gait.Moving;
            if (!c.Gait.Moving) return; // 서 있을 때는 다른 코드(신남 등)가 정한 쪽을 그대로 둔다
            c.Actor.FacingX = c.Gait.Left ? -1f : 1f;
            c.Actor.FacingSuffix = c.Gait.Suffix;
        }

        // ---------- 보이는 것 ----------

        // 숨는 곳 종류마다 가만히·흔들림 그림 2장을 한 번만 찾아 둔다(매 프레임 찾지 않게).
        private readonly Sprite[] spotIdle = new Sprite[4];
        private readonly Sprite[,] spotRustle = new Sprite[4, 2];

        private Sprite SpotIdle(SpotKind kind)
        {
            int k = (int)kind;
            if (spotIdle[k] == null)
            {
                switch (kind)
                {
                    case SpotKind.Water:
                        spotIdle[k] = SpriteRegistry.Get("habitat.spot.water");
                        for (int i = 0; i < 2; i++) spotRustle[k, i] = SpriteRegistry.Frame("habitat.spot.water", "bubble", i);
                        break;
                    case SpotKind.Branch:
                        spotIdle[k] = SpriteRegistry.Get("habitat.spot.branch");
                        for (int i = 0; i < 2; i++) spotRustle[k, i] = SpriteRegistry.Frame("habitat.spot.branch", "rustle", i);
                        break;
                    case SpotKind.Crevice:
                        spotIdle[k] = SpriteRegistry.Get("habitat.spot.crevice");
                        for (int i = 0; i < 2; i++) spotRustle[k, i] = SpriteRegistry.Frame("habitat.spot.crevice", "rustle", i);
                        break;
                    default:
                        spotIdle[k] = SpriteRegistry.Get(HabitatWorld.Key(Habitat.Id, "bush"));
                        for (int i = 0; i < 2; i++) spotRustle[k, i] = SpriteRegistry.Get(HabitatWorld.Key(Habitat.Id, "bush.rustle." + i));
                        break;
                }
            }
            return spotIdle[k];
        }

        private static readonly Color TraceGlow = new Color(0.62f, 1f, 0.6f);

        private void UpdateBushVisuals()
        {
            bool clue = HasAbility(CompanionAbility.Clue);
            var marked = MarkedBush(); // 가리켜 주는 덤불은 멀리서도 흔들려 보인다
            foreach (var b in Bushes)
            {
                bool hidden = b.TargetId != null && !b.Done;
                bool calming = Phase != HabitatPhase.Explore && ActiveBush == b;
                bool rustle = (hidden && !calming && (clue || WindSong || b == marked || Vector2.Distance(Player.transform.position, b.Pos) < RustleRange)) || Elapsed < b.RustleUntil;
                bool? called = Call != null ? Call.Rustles(b) : null; // 부르는 중이면 라비가 있는 덤불만 흔들린다
                if (called.HasValue) rustle = called.Value;
                var idle = SpotIdle(b.Kind);
                var sp = rustle ? spotRustle[(int)b.Kind, (int)(Elapsed * 4) % 2] : idle;
                if (b.Renderer.sprite != sp) b.Renderer.sprite = sp;
                // 임시 그림일 때는 흔들림을 좌우로 살짝 움직여 보여 준다.
                float wobble = rustle ? Mathf.Sin(Elapsed * 18) * 0.06f : 0;
                b.Renderer.transform.position = b.Pos + new Vector2(wobble, 0);
                var tint = b.Done || (b.Examined && b.TargetId == null) ? new Color(0.8f, 0.8f, 0.8f) : Color.white;
                // 흔적 덤불 초록빛: 천천히(1.2초 주기) 옅게 오가서 번쩍임 없이 눈에 띄게 한다(작업 규칙 10번: 깜빡임 금지). 살피면 바로 끈다.
                if (Elapsed < b.TraceGlowUntil && !b.Examined)
                {
                    float g = 0.5f + 0.5f * Mathf.Sin(Elapsed * 5.2f);
                    tint = Color.Lerp(tint, TraceGlow, 0.35f + 0.25f * g);
                }
                b.Renderer.color = tint;
                if (b.Clue != null && b.Done && b.Clue.enabled) b.Clue.enabled = false;
            }
            if (Trail != null) Trail.UpdateVisuals(Elapsed);
            if (Gates != null) Gates.UpdateVisuals();
            if (Extras != null) Extras.UpdateVisuals(Elapsed);
        }

        private float shakeLeft;

        /// <summary>화면 흔들림(옵션에서 끌 수 있다). 사나운 괴물에게 물릴 때.</summary>
        private void Shake(float seconds)
        {
            if (BrambleSong.Settings.GameSettings.ScreenShake) shakeLeft = Mathf.Max(shakeLeft, seconds);
        }

        /// <summary>세계 자리 w가 지금 화면(카메라)에 margin 타일 안쪽까지 들어와 보이는지. 사건 설명을 보일 때만 띄우려고 쓴다.</summary>
        public bool InView(Vector2 w, float margin)
        {
            var cam = root != null ? root.WorldCamera : null;
            if (cam == null) return false;
            float halfW = Units.ScreenWidth / 2f / Units.PixelsPerUnit - margin;
            float halfH = Units.ScreenHeight / 2f / Units.PixelsPerUnit - margin;
            Vector2 c = cam.transform.position;
            return Mathf.Abs(w.x - c.x) <= halfW && Mathf.Abs(w.y - c.y) <= halfH;
        }

        /// <summary>
        /// 몸 전체(발 자리 + 그림 높이·너비)가 화면 안, HUD에 덮이지 않은 곳에 보이는지. 화면에 보일 때만 알리는 것(무리 등)은 이것을 쓴다.
        /// InView(한 점)만 보면 화면 끝에 몸이 잘린 채 알림이 떴다(사용자 지적).
        /// </summary>
        public bool FullyInView(Vector2 feet, float bodyW, float bodyH)
        {
            var cam = root != null ? root.WorldCamera : null;
            if (cam == null) return false;
            Vector2 c = cam.transform.position;
            if (!ViewRules.FullyInView(feet.x, feet.y, bodyW, bodyH, c.x, c.y,
                Units.ScreenWidth / 2f / Units.PixelsPerUnit, Units.ScreenHeight / 2f / Units.PixelsPerUnit)) return false;
            // 정해 둔 여백 말고도 실제로 그린 칸(왼쪽 위 정보, 오른쪽 위 안내, 아래 키 띠)에 가렸는지 본다. 글자 크기·창 비율이 달라도 맞는다.
            var view = root.View;
            if (view == null || view.ScreenRect.width <= 0) return true;
            Vector2 a = view.WorldToGui(new Vector3(feet.x - bodyW / 2, feet.y + bodyH, 0)), b = view.WorldToGui(new Vector3(feet.x + bodyW / 2, feet.y, 0));
            var sr = view.ScreenRect;
            return !HudZones.LastDrawn.HiddenByEdgePanel(a.x, a.y, b.x - a.x, b.y - a.y, sr.x, sr.y, sr.width, sr.height, ViewRules.PanelEdge * Hud.UiScale);
        }

        /// <summary>그림 전체(실제 크기)가 화면 안, HUD에 덮이지 않은 곳에 보이는지.</summary>
        public bool FullyInView(SpriteRenderer r)
        {
            if (r == null || r.sprite == null) return false;
            var b = r.bounds;
            return FullyInView(new Vector2(b.center.x, b.min.y), b.size.x, b.size.y);
        }

        private void SnapCamera(bool instant)
        {
            var cam = root.WorldCamera;
            if (cam == null || Player == null) return;
            float halfW = Units.ScreenWidth / 2f / Units.PixelsPerUnit;
            float halfH = Units.ScreenHeight / 2f / Units.PixelsPerUnit;
            Vector2 p = Player.transform.position;
            // 카메라는 플레이어를 바로 따라간다(늦게 따라가며 반올림하면 플레이어가 배경에 대해 1픽셀씩 떨려 끊겨 보였다).
            // 플레이어 그림도 같은 픽셀 격자에 맞추므로(Actor.LateUpdate) 화면 가운데에 고정되어 부드럽게 보인다.
            Vector2 c = new Vector2(Mathf.Clamp(p.x, halfW, HabitatCatalog.Width - halfW), Mathf.Clamp(p.y, halfH, HabitatCatalog.Height - halfH));
            // 픽셀 격자에 맞춰 떨림 없이(작업 규칙 10번: 픽셀이 번지지 않게).
            float ppu = Units.PixelsPerUnit; // 흔들림 크기는 설계 픽셀 기준(1~2픽셀)
            if (shakeLeft > 0)
            {
                shakeLeft -= UnityEngine.Time.deltaTime;
                // 1~2픽셀만 흔든다(픽셀 격자 그대로).
                c += new Vector2(Random.Range(-2, 3), Random.Range(-1, 2)) / ppu;
            }
            cam.transform.position = new Vector3(Units.SnapToRender(c.x), Units.SnapToRender(c.y), -10); // 캐릭터 그림(Actor)과 같은 격자
        }

        // ---------- 나가기 ----------

        /// <summary>샛길 이정표에서 이 거리(타일) 안에서 악보 곡을 불면 샛길이 열린다.</summary>
        public const float SideSongRange = 5f;

        /// <summary>이정표에 적힌 글(어디로 가는 길인지). 이정표 곁에 서면 HabitatScreen이 이정표 위에 띄운다.</summary>
        public string SignText(ZoneExit e)
        {
            return ExitPrompt(e);
        }

        private string ExitPrompt(ZoneExit e)
        {
            if (LeadsToVillage(e)) return InStarGrove ? Hud.Text("grove.prompt.home", "집으로 돌아가기") : Hud.Text("habitat.prompt.leave", "마을로 가기");
            var to = HabitatCatalog.Zone(e.ToHabitat, e.ToZone);
            string name = Hud.Text(ZoneRules.NameKey(to.Id, to.Zone), "");
            return Hud.Format("zone.prompt.go", "{0}(으)로 가기", name);
        }

        private bool LeadsToVillage(ZoneExit e)
        {
            return ZoneTravelRules.LeadsToVillage(e.Kind, root.Day.NextSlot, (int)TimeSlot.Night, InStarGrove);
        }

        /// <summary>나가는 길을 쓴다: 마을 길은 한 번 더 묻고 마을로 가고, 구역 길은 막힌 까닭이 없으면 다음 구역으로 옮긴다.</summary>
        private void UseExit(ZoneExit e)
        {
            if (e.Kind == ZoneExitKind.Village)
            {
                if (ConfirmExit(e)) Leave();
                return;
            }
            if (InStarGrove)
            {
                // 숲 안 두 구역은 늘 밤이라 시간이 흐르지 않고 자유롭게 오간다(늦은 밤 막힘·집으로 돌아가기 규칙을 쓰지 않는다).
                TravelTo(e, false);
                return;
            }
            if (e.Locked && !GateRules.CanOpen(e.LockKind, HabitatGates.Party(Companions)))
            {
                // 두 줄을 한 말풍선에(같은 자리 말풍선은 바꿔 쓰니 따로 띄우면 앞 줄이 지워진다).
                WarnHere(Hud.Text("zone.locked", "길이 막혀 있어요.") + "\n" + HabitatGates.NeedText(e.LockKind) + BoulderBest(e.LockKind));
                return;
            }
            if (!HabitatUnlockRules.IsOpen(save, e.ToHabitat))
            {
                // 샛길은 다른 서식지로 이어진다. 지도에서 잠긴 서식지는 샛길로도 들어가지 않는다(HabitatUnlockRules).
                WarnHere(Hud.Format("zone.side.habitat_locked", "{0}은(는) 아직 갈 수 없어요. 지도에서 여는 조건을 확인해 보세요.", HintText.HabitatName(e.ToHabitat)));
                return;
            }
            if (e.NeedsSong && !Exits.SideOpened)
            {
                WarnHere(Hud.Text("zone.side.need_song", "샛길이 덤불에 덮여 있어요. 이정표 곁에서 아는 악보 곡을 불어 보세요."));
                return;
            }
            // 밤에 앞 구역으로 돌아가는 길은 시간이 남지 않아 곧장 마을로 간다(깊은 구역에 갇히지 않게, ZoneTravelRules).
            if (LeadsToVillage(e))
            {
                if (!ConfirmExit(e)) return;
                Say(Hud.Text("zone.go_home_night", "날이 저물어 마을로 돌아가요."));
                Leave();
                return;
            }
            if (ZoneTravelRules.TooLate(e.Kind, root.Day.NextSlot, (int)TimeSlot.Night))
            {
                WarnHere(Hud.Text("zone.too_late", "날이 저물어 더 멀리 갈 수 없어요. 마을로 돌아가요."));
                return;
            }
            if (!ConfirmExit(e)) return;
            TravelTo(e);
        }

        // 나가는 길 확인: 시간이 흐르는 이동과 나들이를 끝내는 마을 길은 E를 한 번 더 눌러야 간다(ExitConfirmRules).
        private ZoneExit armedExit;
        private float armedExitAt = -100f;

        /// <summary>
        /// 첫 E에 "한 번 더 누르면 어디로 가요"와 그 결과(시간이 흐름, 나들이가 끝남)를 머리 위에 띄우고, 정한 시간 안에 같은 길에서 다시 눌러야 간다.
        /// 왜: 출구 가까이 덤불이 있으면 살피려던 E가 구역 이동이 되어 시간대를 하나 잃었다(되돌릴 수 없는 일은 따로 확인, 작업 규칙).
        /// </summary>
        // "마을로 가기" 버튼·키의 두 번 누르기. 출구(E)와 따로 센다: 출구를 한 번 누른 뒤 이 키를 눌러도 바로 나가지 않게.
        private readonly ConfirmTwice homeConfirm = new ConfirmTwice();

        /// <summary>걷는 중에 바로 마을로 갈 수 있는지. 별빛 숲은 집으로 가는 길이 따로 있어 뺀다.</summary>
        public bool CanGoHomeNow
        {
            get { return HomeButtonRules.Enabled && Phase == HabitatPhase.Explore && !InStarGrove && (Sound == null || !Sound.Raised); }
        }

        private void PressGoHome()
        {
            if (homeConfirm.Press(0, Elapsed))
            {
                PlayJournal.Write("서식지", "마을로 가기 버튼");
                Leave();
                return;
            }
            AudioService.PlaySfx(SoundKeys.MapSelect);
            armedExit = null; // 두 확인이 같이 걸려 있으면 보이는 안내와 다른 키로도 나가 버린다. 마지막에 누른 것만 남긴다.
            SetConfirmText("GoHome", ClickAction.GoHome, Hud.Text("zone.confirm_home", "한 번 더 누르면 마을로 가요"), Hud.Text("zone.confirm_home_sub", "오늘 나들이가 끝나요"));
        }

        /// <summary>"한 번 더 누르면…" 안내: 키 그림 옆 한 줄과 그 아래 무슨 일이 생기는지 한 줄. 누를 때 한 번 만들고 그릴 때는 읽기만 한다.</summary>
        public string ConfirmKey { get; private set; }
        public ClickAction ConfirmClick { get; private set; }
        public string ConfirmText { get; private set; }
        public string ConfirmSub { get; private set; }

        /// <summary>지금 한 번 더 누르면 나가는 때인지. 이 동안 머리 위 행동 안내 자리에 확인 안내를 대신 그린다(같은 키가 두 칸에 뜨지 않게).</summary>
        public bool ConfirmShown
        {
            get
            {
                if (Phase != HabitatPhase.Explore || (Sound != null && Sound.Raised)) return false;
                if (homeConfirm.IsArmed(0, Elapsed)) return true;
                return ExitHere != null && ExitConfirmRules.IsConfirmed(ReferenceEquals(armedExit, ExitHere), armedExitAt, Elapsed);
            }
        }

        private void SetConfirmText(string key, ClickAction click, string text, string sub)
        {
            ConfirmKey = key;
            ConfirmClick = click;
            ConfirmText = text;
            ConfirmSub = sub;
        }

        private bool ConfirmExit(ZoneExit e)
        {
            bool home = LeadsToVillage(e);
            if (!ExitConfirmRules.Enabled || (!home && !ZoneTravelRules.CostsTime(e.Kind))) return true;
            if (ExitConfirmRules.IsConfirmed(ReferenceEquals(armedExit, e), armedExitAt, Elapsed))
            {
                armedExit = null;
                return true;
            }
            armedExit = e;
            armedExitAt = Elapsed;
            homeConfirm.Cancel();
            if (home)
            {
                // 앞 구역으로 가려던 길이 밤이라 마을로 이어질 때는 까닭도 같이 알린다.
                SetConfirmText("Interact", ClickAction.Interact, Hud.Text("zone.confirm_home", "한 번 더 누르면 마을로 가요"),
                    e.Kind == ZoneExitKind.Village ? Hud.Text("zone.confirm_home_sub", "오늘 나들이가 끝나요") : Hud.Text("zone.confirm_home_night", "날이 저물어 나들이가 끝나요"));
                return false;
            }
            string zoneName = Hud.Text("zone." + e.ToHabitat.ToString().ToLowerInvariant() + "." + e.ToZone + ".name", HintText.HabitatName(e.ToHabitat));
            string when = HintText.TimeName((TimeSlot)root.Day.NextSlot);
            SetConfirmText("Interact", ClickAction.Interact, Hud.Format("zone.confirm_travel", "한 번 더 누르면 {0}(으)로 가요", zoneName),
                Hud.Format("zone.confirm_travel_sub", "이동하면 {0}이 돼요", when));
            return false;
        }

        /// <summary>
        /// 다른 구역으로 옮긴다: 시간대가 하나 흐르고(지도에서 서식지를 고를 때와 같다), 이번 나들이 결과는 그대로 이어진다.
        /// 서식지 화면을 새로 만들므로 이 함수 뒤에는 아무것도 하지 않는다.
        /// </summary>
        private void TravelTo(ZoneExit e)
        {
            TravelTo(e, ZoneTravelRules.CostsTime(e.Kind));
        }

        private void TravelTo(ZoneExit e, bool costsTime)
        {
            var arrival = e.Kind == ZoneExitKind.Side ? ZoneExitKind.Side : e.Kind == ZoneExitKind.Back ? ZoneExitKind.Back : ZoneExitKind.Next;
            MoveToZone(e.ToHabitat, e.ToZone, arrival, costsTime);
        }

        /// <summary>
        /// 다른 지역으로 옮긴다(길·지도 바로 가기 공용). 시간대가 흐르면 한 칸 쓰고, 이번 나들이 결과는 그대로 이어진다.
        /// 서식지 화면을 새로 만들므로 이 함수 뒤에는 아무것도 하지 않는다.
        /// </summary>
        private void MoveToZone(HabitatId toHabitat, int toZone, ZoneExitKind arrival, bool costsTime)
        {
            CalmSound.Current.StopMusic();
            LowerInstrument();
            Sound.Silence();
            AudioService.PlaySfx(SoundKeys.MapTravel);
            HabitatZoneTravel.Set(toZone, arrival, summary);
            root.PendingHabitat = toHabitat;
            // 구역 이동도 일지에 남긴다(시간이 왜 흘렀는지 일지로 볼 수 있게, 사용자 테스트 12-20 "갑자기 밤이 됨" 추적).
            PlayJournal.Write("구역", Habitat.Id + " " + (Habitat.Zone + 1) + "구역 → " + toHabitat + " " + (toZone + 1) + "구역" + (costsTime ? " (시간 흐름)" : ""));
            if (costsTime)
            {
                root.Day.CurrentSlot = (TimeSlot)root.Day.NextSlot;
                // 상점 도시락: 하루 한 번 이 이동은 시간대를 쓰지 않는다(나들이 +1).
                if (GearShopRules.TryUseLunchbox(save)) PlayJournal.Write("상점", "도시락 씀: 이동에 시간 안 흐름");
                else root.Day.NextSlot++;
            }
            root.StoreSave(); // 구역에 들어가는 순간 시간대를 써 버린다(껐다 켜서 다시 돌기 막기, 지도와 같다).
            root.GoTo(GameScreen.Habitat);
        }

        /// <summary>나들이를 마치고 마을로 간다. 가는 길에 MapScreen이 "다녀왔어요" 창만 보여 주고, 닫으면 지도 없이 바로 마을이다.</summary>
        private void Leave()
        {
            int exp = EncounterRules.VisitExp(wonFight, tamedFierce);
            foreach (var c in Companions)
            {
                if (c.Down) continue;
                CraftMaterial gift;
                if (AbilityRules.LeaveGift(c.Spec.Ability, out gift))
                {
                    // 이슬달팽이(이끼)·조약돌두더지(돌): 나올 때 재료 하나를 가져온다.
                    save.AddMaterial(gift, AbilityRules.GiftAmount);
                    summary.Materials[(int)gift] += AbilityRules.GiftAmount;
                }
                int ups = c.Monster.GainExp(exp, random);
                if (ups > 0) AudioService.PlaySfx(SoundKeys.JingleLevelUp, 0.6f);
                if (ups > 0) summary.LevelUps.Add(Hud.Format("habitat.level_up", "{0} 레벨 업! ({1})", HintText.MonsterName(c.Spec.Id), c.Monster.Level));
            }
            // 목장 라비는 나들이 동안 찬 노래 기운으로 일한다(돌아오는 순간 한꺼번에 센다).
            summary.RanchMade = RanchWorkRules.Run(save);
            CalmSound.Current.StopMusic();
            LowerInstrument();
            Sound.Silence();
            root.StoreSave();
            summary.CompanionIds.Clear();
            foreach (var c in Companions) summary.CompanionIds.Add(c.Spec.Id);
            MapScreen.PendingSummary = summary;
            root.GoTo(GameScreen.Map);
        }

        /// <summary>
        /// 시험용 키(테스터 버전 TesterMode에서만). F1 숨은 괴물 덤불로 순간이동, F2 멜 +50·재료 +5,
        /// F3 지금 달래기 바로 성공, F4 사나운 괴물 바로 나오기, F5 지금 사나운 괴물 지치게 하기,
        /// F6 다음 흔적(흔적 길) 앞으로 순간이동, F7 악보 곡 모두 알기, F8 다음 구역 출구 앞으로 순간이동, F9 폭풍 부르기, F10 우두머리 조건 무시, F11 별똥별, F12 루미.
        /// 출시 빌드에는 들어가지 않는다.
        /// </summary>
        private void DevKeys()
        {
#if UNITY_EDITOR || LABI_TESTER
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null || !TesterMode.On) return;
            if (k.f1Key.wasPressedThisFrame && Phase == HabitatPhase.Explore)
            {
                var t = HiddenTarget();
                if (t != null) Player.transform.position = t.Kind == SpotKind.Water ? new Vector2(t.Cell.X + 0.5f, t.Cell.Y + 0.5f) : t.Pos + new Vector2(0, -1.2f); // 물가 자리는 물 위로 보내지 않고 뭍에 세운다
                Say(t != null ? "[시험] 숨은 라비 덤불 앞으로 왔어요." : "[시험] 지금 숨은 라비가 없어요.");
            }
            if (k.f2Key.wasPressedThisFrame)
            {
                save.Coins += 50;
                for (int i = 0; i < CraftMaterials.Count; i++) save.AddMaterial((CraftMaterial)i, 5);
                Say("[시험] +50멜, 재료 +5");
            }
            if (k.f3Key.wasPressedThisFrame && Phase == HabitatPhase.Calm && Session != null)
            {
                Say("[시험] 달래기 바로 성공");
                CalmCompleted();
            }
            if (k.f4Key.wasPressedThisFrame && Fierce == null)
            {
                if (Plan.FierceId == null) Plan.FierceId = Habitat.FierceIds[0];
                SpawnFierce();
            }
            if (k.f6Key.wasPressedThisFrame && Phase == HabitatPhase.Explore)
            {
                Vector2 at = Vector2.zero;
                bool ok = Trail != null && Trail.NextUnreadPos(out at);
                if (ok) Player.transform.position = at + new Vector2(0, -1.2f);
                Say(ok ? "[시험] 다음 흔적 앞으로 왔어요." : "[시험] 지금 따라갈 흔적이 없어요.");
            }
            if (k.f10Key.wasPressedThisFrame)
            {
                // 우두머리 출현 조건 무시(시험용, 잠금 규칙을 새로 만들면 시험 길도 둔다). 이미 끝난 흔적이면 그 덤불도 다시 정한다.
                devBossAnyway = !devBossAnyway;
                Say(devBossAnyway ? "[시험] 우두머리 출현 조건을 무시해요." : "[시험] 우두머리 출현 조건을 다시 따져요.");
                if (Trail != null && Trail.Finished) DecideTrailBoss(Bushes[Trail.Plan.DenSpotIndex]);
            }
            if (k.f11Key.wasPressedThisFrame)
            {
                // 별빛 숲 시험: 다음 보통 구역(1·3구역)에 별똥별이 꼭 떨어지게(시간·레벨 무시). 한 번 더 누르면 끈다.
                DevForceMeteor = !DevForceMeteor;
                Say(DevForceMeteor ? "[시험] 다음에 들어가는 1·3구역에 별똥별이 떨어져요." : "[시험] 별똥별을 평소대로(밤·Lv·확률) 정해요.");
            }
            if (k.f12Key.wasPressedThisFrame)
            {
                // 루미 시험: 켜 두면 테이밍한 라비가 늘 루미가 된다. 한 번 더 누르면 끈다.
                DevForceLumi = !DevForceLumi;
                Say(DevForceLumi ? "[시험] 이제 테이밍한 라비는 루미가 돼요." : "[시험] 루미를 평소 확률로 정해요.");
            }
            if (k.f9Key.wasPressedThisFrame && Phase == HabitatPhase.Explore && Storm != null)
            {
                // 폭풍매 퀘스트 시험: 소문·깃털·방울을 채우고 지금 여기에 폭풍을 부른다(레벨·날짜 무시).
                StormQuestRules.ReadyForTest(save);
                Storm.BeginStorm();
                Say("[시험] 이 자리에 폭풍을 불렀어요. 잠시 뒤 폭풍매가 내려앉아요.");
            }
            if (k.f7Key.wasPressedThisFrame)
            {
                foreach (var id in SongRules.All)
                {
                    SongRules.MarkHeard(save, id);
                    if (!SongRules.Known(save, id)) save.KnownSongs.Add((int)id);
                }
                Say("[시험] 악보 곡을 모두 알게 됐어요.");
            }
            if (k.f8Key.wasPressedThisFrame && Phase == HabitatPhase.Explore)
            {
                // 다음 구역 길(없으면 샛길) 끝으로 순간이동. 누를 때마다 다음 출구로 돈다.
                int n = Exits.Exits.Count;
                for (int step = 1; step <= n; step++)
                {
                    var e = Exits.Exits[(devExitIndex + step) % n];
                    if (e.Kind == ZoneExitKind.Village) continue;
                    devExitIndex = Exits.Exits.IndexOf(e);
                    float ox = e.Side == 2 ? 1.6f : e.Side == 3 ? -1.6f : 0, oy = e.Side == 1 ? -1.6f : e.Side == 0 ? 1.6f : 0;
                    Player.transform.position = new Vector2(e.At.X + 0.5f + ox, e.At.Y + 0.5f + oy);
                    Say("[시험] 구역 출구 앞으로 왔어요.");
                    break;
                }
            }
            if (k.f5Key.wasPressedThisFrame && Fierce != null && !Fierce.Tamed)
            {
                Fierce.Aware = true;
                Fierce.Tired = true;
                Fierce.Hp = Fierce.MaxHp * 0.2f;
                wonFight = true;
                Say("[시험] 사나운 라비가 지쳤어요.");
            }
#endif
        }

        /// <summary>물건 머리 위 특수 알림 말풍선(막힌 길·사건·노래 자리). 화면이 그린다.</summary>
        public readonly WorldNoticeLog Notices = new WorldNoticeLog();

        /// <summary>
        /// 무엇에 대한 알림인지 분명한 중요한 알림은 오른쪽 아래 줄이 아니라 그 물건 머리 위(top, 세계 좌표)에 띄운다.
        /// 오른쪽 아래에 뜨면 눈이 멀리 가야 해서 못 보고 지나쳤다(사용자 지적: 막힌 길 바위 알림).
        /// </summary>
        public void SayAt(string text, Vector2 top)
        {
            Notices.Add(text, top.x, top.y, Elapsed);
            PlayJournal.Write("알림", text);
        }

        /// <summary>그림 위 끝 가운데(말풍선 꼬리 자리). 그림이 없으면 발 자리에서 fallbackHeight 위.</summary>
        public static Vector2 TopOf(SpriteRenderer r, Vector2 feet, float fallbackHeight)
        {
            if (r != null && r.sprite != null)
            {
                var b = r.bounds;
                return new Vector2(b.center.x, b.max.y);
            }
            return new Vector2(feet.x, feet.y + fallbackHeight);
        }

        /// <summary>노래 자리(확성기 기둥, 그림 3칸) 위.</summary>
        private Vector2 PoleTop()
        {
            var at = Extras != null ? Extras.PolePos : (Vector2)Player.transform.position;
            return new Vector2(at.x, at.y + 3f);
        }

        /// <summary>라비·목동 머리 위.</summary>
        public static Vector2 TopOf(Actor a)
        {
            if (a == null) return Vector2.zero;
            return TopOf(a.Body, a.transform.position, 1.6f) + new Vector2(0f, a.FloatHeight);
        }

        /// <summary>
        /// 경고(막힌 길·못 하는 일·위험)를 목동 머리 위 주황 띠 말풍선으로 띄운다.
        /// 왜: 오른쪽 아래 알림 줄은 눈이 잘 안 가서 "바위를 밀 수 없어요" 같은 경고를 놓쳤다(사용자 지적).
        /// 단순 수집("갈대 +1")·덜 중요한 알림은 그대로 Say(오른쪽 아래)로 둔다.
        /// </summary>
        public void Warn(string text)
        {
            Warn(text, false);
        }

        /// <summary>지금 이 자리(막힌 출구·길목지기)에 대한 경고. 목동이 자리를 떠나면 사라진다.</summary>
        public void WarnHere(string text)
        {
            Warn(text, true);
        }

        private void Warn(string text, bool here)
        {
            if (string.IsNullOrEmpty(text)) return;
            // 같은 경고가 되풀이되면 세 번째부터 첫 문장만 짧게 띄운다(RepeatNoticeTracker, 12-20 친구 테스트에서 같은 경고 9번).
            int count = repeatWarns.Count(text, Elapsed);
            if (!RepeatNoticeTracker.IsShort(count)) { NotifyPlayer(text, NoticeTone.Warn, here); return; }
            string shortText = RepeatNoticeTracker.ShortForm(text);
            if (Player == null || Phase == HabitatPhase.Calm) { Say(shortText); return; }
            var top = TopOf(Player);
            Notices.Add(shortText, top.x, top.y, Elapsed, NoticeTone.Warn, RepeatNoticeTracker.ShortShowSeconds, !here);
            PlayJournal.Write("경고", shortText + " (" + count + "번째, 짧게)");
        }

        private readonly RepeatNoticeTracker repeatWarns = new RepeatNoticeTracker();

        /// <summary>특수한 행동으로 얻은 보상(곡의 힘, 길목지기 비킴, 덤불 좋아하는 가락 등)을 목동 머리 위 금빛 띠 말풍선으로.</summary>
        public void Reward(string text)
        {
            Notify(text, NoticeTone.Reward);
        }

        /// <summary>흔적 알림(메아리·라비 흔적)을 목동 머리 위 초록 띠 말풍선으로.</summary>
        public void TrailNote(string text)
        {
            Notify(text, NoticeTone.Trail);
        }

        /// <summary>방금 살핀 덤불·흔적에 대한 알림. 목동이 자리를 떠나면 사라진다.</summary>
        public void TrailNoteHere(string text)
        {
            NotifyHere(text, NoticeTone.Trail);
        }

        /// <summary>자리와 상관없는 알림(보상·쉬기 결과 등). 목동 머리 위를 따라다니며 시간이 지나면 사라진다.</summary>
        public void Notify(string text, NoticeTone tone)
        {
            NotifyPlayer(text, tone, false);
        }

        /// <summary>지금 서 있는 자리(출구 등)에 대한 알림. 목동이 자리를 떠나면 사라진다.</summary>
        public void NotifyHere(string text, NoticeTone tone)
        {
            NotifyPlayer(text, tone, true);
        }

        /// <summary>목동 머리 위 갈래 말풍선. 테이밍 화면에서는 말풍선이 안 그려지니 알림 줄로 보낸다.</summary>
        private void NotifyPlayer(string text, NoticeTone tone, bool here)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Player == null || Phase == HabitatPhase.Calm) { Say(text); return; }
            AddNotice(text, TopOf(Player), tone, !here);
        }

        /// <summary>물건(at 자리)에 대한 갈래 말풍선. 목동이 멀어지면 사라진다.</summary>
        public void NotifyAt(string text, Vector2 top, NoticeTone tone)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Phase == HabitatPhase.Calm) { Say(text); return; }
            AddNotice(text, top, tone, false);
        }

        private void AddNotice(string text, Vector2 top, NoticeTone tone, bool followsPlayer)
        {
            Notices.Add(text, top.x, top.y, Elapsed, tone, WorldNoticeLog.ShowSeconds, followsPlayer);
            PlayJournal.Write(tone == NoticeTone.Warn ? "경고" : tone == NoticeTone.Reward ? "보상" : "흔적", text);
        }

        public void Say(string text)
        {
            messages.Add(new HabitatMessage { Text = text, At = Elapsed });
            if (messages.Count > 5) messages.RemoveAt(0);
        }

        private System.Func<bool> escBlocker;

        private void OnDestroy()
        {
            if (escBlocker != null) BrambleSong.UI.PauseService.EscBlockers.Remove(escBlocker);
            if (mapPanel != null) mapPanel.Dispose();
            DexPanel.Close(); // 도감을 연 채 서식지를 떠나도 다음 화면에 남지 않게
            CalmSound.Current.StopMusic();
            // 달래기 도중 화면을 떠나도 다음 화면(마을·지도)의 배경음악이 막히지 않게 풀어 둔다.
            AudioService.EndCalmFocus(false);
        }
    }

    public struct HabitatMessage
    {
        public string Text;
        public float At;
    }
}
