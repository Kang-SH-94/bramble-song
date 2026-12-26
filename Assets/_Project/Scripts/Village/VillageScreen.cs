// 역할: 마을 화면. 마을을 그리고(땅, 길, 건물, 장식, 목장 괴물), 플레이어가 걸어 다니다 건물 앞에서 E로 창을 열고,
//       아래쪽 길 끝으로 나가면 서식지 지도로 간다. 위쪽에 날짜·멜·재료를 보여 주고, 얻은 것은 알림으로 띄운다.
// 붙이는 곳: 직접 붙이지 않는다. 게임이 켜질 때 GameRoot.ScreenFactories[Village]에 스스로 등록되고, GoTo(Village)가 만든다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public sealed class VillageScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("알림 한 줄이 떠 있는 시간(초)")] private float toastSeconds = 3.5f;

        // 그림 정렬 순서 표 (작업 규칙 10번: 순서가 섞이면 안 되는 것은 한 곳에 적는다).
        // 같은 순서 안에서는 카메라의 Transparency Sort Axis(0,1,0)가 아래쪽(y 낮은) 물체를 앞에 그린다.
        private const int OrderGround = -300;
        private const int OrderPath = -290;
        private const int OrderFlat = -100;   // 꽃·풀: 늘 발밑
        private const int OrderStanding = 0;  // 건물, 나무, 울타리, 괴물, 플레이어

        private VillageContext ctx;
        private VillageWalker walker;
        private List<DecorItem> decor;
        private readonly Dictionary<BuildingId, SpriteRenderer> buildingRenderers = new Dictionary<BuildingId, SpriteRenderer>();
        private readonly Dictionary<BuildingId, int> shownLevels = new Dictionary<BuildingId, int>();
        private Transform monsterRoot;
        // 걷기 막힘에 쓰는 장식(울타리 밖 숲을 뺀 것, VillageDecor.Solid). 그림은 decor 전체를 놓는다.
        private List<DecorItem> solidDecor;

        private VillagePanel[] panels;
        private VillagePanel openPanel;
        private CabinPanel cabinPanel;
        private StagePanel stagePanel;
        private BandConcert concert;
        private RanchJam ranchJam;
        private RanchYard yard; // 목장 마당 작업대
        private RanchStation nearStation;
        private int concertClosedFrame = -1;
        private int nearSpot = -1;
        // 이웃(NeighborRules): 가까운 이웃, 말 건 횟수(날이 바뀌면 처음부터), 말풍선.
        [SerializeField, Tooltip("이웃 말풍선이 떠 있는 시간(초)")] private float bubbleSeconds = 5f;
        [SerializeField, Tooltip("이웃 사연 말풍선이 떠 있는 시간(초). 사연은 길어서 더 오래 둔다")] private float storyBubbleSeconds = 9f;
        [SerializeField, Tooltip("이 거리(타일)보다 멀어지면 말풍선을 닫는다")] private float bubbleKeepDistance = 3f;
        private int nearNeighbor = -1;
        private readonly int[] talkCounts = new int[NeighborRules.Count];
        private int talkDay = -1;
        private readonly string[] neighborPrompts = new string[NeighborRules.Count];
        private string naraeTalkText, naraeWatchText;
        // 퀘스트 표시(NeighborQuestMarks): 이웃 넷 + 나래. 머리 칸은 그림을 놓을 때 한 번 잰다.
        [SerializeField, Tooltip("퀘스트 느낌표를 띄울지 다시 살피는 간격(초)")] private float questMarkCheckSeconds = 0.5f;
        private readonly bool[] questMarks = new bool[NeighborRules.Count + 1];
        private readonly VillagePeopleBoxes people = new VillagePeopleBoxes(NeighborRules.Count + 1);
        private float questMarkWait;
        private int bubbleNeighbor = -1;
        private string bubbleText;
        private float bubbleLeft, bubbleHeight, bubbleWidth, bubbleScale;
        private readonly GUIContent bubbleMeasure = new GUIContent();
        private string[] promptTexts;
        private string exitMarkerText, exitPromptText, stationPromptText;
        private string[] plotSignTexts;
        // VillageSpot 숫자별 그 자리 그림 위 끝(세계 y). 이름표를 그림 바로 위에 띄우려고 그림을 놓을 때 적어 둔다.
        private readonly float[] signTops = NewTops();

        private readonly Queue<string> toasts = new Queue<string>();
        private string currentToast;
        private float toastLeft;
        private readonly VillageTopBar topBar = new VillageTopBar();
        // 마을 빛(시간대·날씨). 쉬기(다음 날)처럼 마을 안에서 시간이 바뀌면 다시 맞춘다.
        private BrambleSong.Art.AmbientLightController ambientLight;
        private int lightSlot = -1, lightDay = -1;

        /// <summary>
        /// 건물 창이 열려 있는지(이번 프레임이나 바로 앞 프레임). 일시정지 메뉴가 창을 닫는 같은 Esc로 함께 열리지 않게 UI 쪽이 읽는다.
        /// 앞 프레임까지 보는 까닭: 어느 스크립트의 Update가 먼저 도는지 정해져 있지 않아서, 창이 닫힌 그 프레임에도 true여야 한다.
        /// </summary>
        public static bool IsPanelOpen { get { return Time.frameCount - lastPanelFrame <= 1; } }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int lastPanelFrame = -10;

        /// <summary>
        /// 마을 장식 목록(씨앗이 늘 같아 결과도 같다). 좁은 구석 메우기(VillageRoominess)가 격자를 몇 번 훑어서
        /// 마을에 들어올 때마다 다시 만들면 잠깐 멈칫한다. 한 번 만들어 두고 읽기만 한다(고치지 않는다).
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static List<DecorItem> cachedDecor;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static List<DecorItem> cachedSolid;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastPanelFrame = -10;
            cachedDecor = null;
            cachedSolid = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            lastPanelFrame = -10; // 도메인 다시 불러오기를 끈 에디터 설정에서도 지난 Play 값이 남지 않게
            GameRoot.ScreenFactories[GameScreen.Village] = Create;
        }

        private static GameObject Create(Transform parent)
        {
            var go = new GameObject("VillageScreen");
            go.transform.SetParent(parent, false);
            go.AddComponent<VillageScreen>();
            return go;
        }

        private void Start()
        {
            var root = GameRoot.Instance;
            ctx = new VillageContext { Root = root, Toast = Toast, WorldChanged = RebuildDynamic };
            panels = new VillagePanel[]
            {
                new RanchPanel(ctx), new WorkshopPanel(ctx), new NurseryPanel(ctx), cabinPanel = new CabinPanel(ctx),
                new RequestPanel(ctx), new PeddlerPanel(ctx),
                stagePanel = new StagePanel(ctx, gameObject.AddComponent<BandConcertPlayer>(), concert = gameObject.AddComponent<BandConcert>()),
            };
            concert.Setup(ctx);
            concert.Closed = OnConcertClosed;
            // 옷장에서 옷 색을 바꾸면 마을 목동 그림을 다시 받는다(그림을 미리 받아 두는 곳은 여기 하나).
            Art.OutfitSprites.Changed += OnOutfitChanged;
            gameObject.AddComponent<BandConcertHud>().Setup(concert);
            // 아침이면 게시판에 새 의뢰를 붙인다(같은 날은 한 번만). 붙였으면 바로 저장한다.
            if (RequestRules.Refill(root.Save)) root.StoreSave();
            // 마을이 자란 만큼 곡에 악기가 늘어난다(건물 레벨 합).
            int totalLevels = 0;
            foreach (BuildingId building in System.Enum.GetValues(typeof(BuildingId))) totalLevels += root.Save.LevelOf(building);
            AudioService.PlayMusic(SoundKeys.VillageMusic(totalLevels));
            AudioService.PlayAmbience(SoundKeys.AmbVillage);
            if (cachedDecor == null)
            {
                cachedDecor = VillageDecor.Generate(VillageDecor.VillageSeed);
                cachedSolid = VillageDecor.Solid(cachedDecor);
            }
            decor = cachedDecor;
            solidDecor = cachedSolid;
            // 발밑 땅(풀·흙길)은 이웃·라비·목동을 세우기 전에 정해 둔다(GroundBlend가 붙을 때 읽는다).
            Art.GroundBlend.Ground = FootGroundMap.ForVillage();
            BuildStatic();
            yard = gameObject.AddComponent<RanchYard>();
            yard.Setup(ctx, Place);
            Art.GrassTufts.Create(transform, Art.GroundBlend.Ground,
                new Rect(-VillageLayout.HalfWidth, -VillageLayout.HalfHeight, VillageLayout.HalfWidth * 2, VillageLayout.HalfHeight * 2),
                VillageDecor.VillageSeed, 0f, (x, y) => !VillageLayout.IsProtected(x, y) && !VillageLayout.IsBlocked(x, y, 0.4f, solidDecor));
            RebuildDynamic();
            letter.Place(); // 이야기 도중에 들어오면 소소는 처음부터 그 자리에 서 있다
            SpawnPlayer();
            FollowCamera();
            SpawnCompanions();
            // 목장 합주(듣기만 하는 무작위 이벤트). 공연·무대 창은 자기 소리를 내므로 그동안은 합주를 멈춘다.
            ranchJam = gameObject.AddComponent<RanchJam>();
            ranchJam.Setup(ctx, walker, () => monsterRoot, () => (concert != null && concert.Active) || openPanel == stagePanel);
            RefreshPrompts();
            GreetOnArrival();
            // 예전에는 마을에 빛 조절이 없어서 밤에도 낮처럼 밝았다(서식지만 시간대 빛을 썼다).
            ambientLight = gameObject.AddComponent<BrambleSong.Art.AmbientLightController>();
            UpdateAmbientLight(root);
#if UNITY_EDITOR || LABI_TESTER
            if (TesterMode.On)
            {
                var devKeys = gameObject.AddComponent<VillageDevKeys>();
                devKeys.Toast = Toast;
                devKeys.ForceJam = ranchJam.ForceStart;
                devKeys.StoryChanged = RebuildDynamic; // 편지 이야기는 무대도 짓는다
            }
#endif
            // 옛 저장은 지금 열려 있는 곡을 모두 들은 것으로 적는다. 아래에서 새로 여는 곡에는 NEW가 붙게 그보다 먼저 한다.
            if (NewSongRules.Prepare(ctx.Save)) ctx.Commit();
            // 퀘스트를 끝낸 뒤 업데이트로 노래 파일이 들어왔으면 그 버전도 연다(StormQuestRules.OpenSongs).
            if (StormQuestRules.OpenSongs(ctx.Save, BrambleSong.Localization.Loc.Current))
            {
                root.StoreSave();
                Toast(VillageText.Get("storm.songs_opened", "\"폭풍 추격\"의 새 노래가 열렸어요. 무대에서 골라 봐요"));
            }
            var stormAt = StormQuestRules.StormToday(ctx.Save);
            if (stormAt.HasValue && !root.Day.IsOver)
                Toast(VillageText.Format("storm.bell_rings", "폭풍 방울이 울려요! 오늘 {0}에 폭풍이 와요", HintText.HabitatName(stormAt.Value)));
            if (root.Day.IsOver)
            {
                // 저녁 약속이 남았으면 자러 가라고 하지 않는다(기다린다는 알림은 GreetOnArrival이 띄운다).
                if (!DuskPromiseRules.HoldsRestHint(ctx.Save, root.Day.NextSlot)) Toast(VillageText.Get("village.toast.evening", "오늘은 늦었어요. 오두막에서 쉬어요"));
            }
            else if (ctx.Save.Ranch.Count == 0)
                Toast(VillageText.Get("village.toast.first", "아래 길로 나가 서식지에서 라비를 달래 데려와요"));
            int newSongs = SongRules.PendingCraftCount(ctx.Save);
            // 마을 안내(VillageGuideRules)가 공방으로 이끄는 동안에는 같은 말을 알림으로 또 띄우지 않는다(한 번에 하나만).
            if (newSongs > 0 && !(BrambleSong.Guide.Tutorial.Enabled && !BrambleSong.Guide.Tutorial.Flow.IsDone) && !BrambleSong.Guide.Tutorial.Flow.GuideRunning)
                Toast(ctx.Save.LevelOf(BuildingId.Workshop) > 0
                    ? VillageText.Format("village.toast.new_song", "서식지에서 들은 가락 {0}개를 악기 공방에서 악보로 만들 수 있어요", newSongs)
                    : VillageText.Format("village.toast.new_song_build", "악보로 만들 가락이 {0}개 있어요. 먼저 악기 공방을 지어요", newSongs));
        }

        // ---------- 그림 놓기 ----------

        private SpriteRenderer Place(string key, float x, float y, int order, Transform parent = null)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = new Vector3(x, y, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VillageArt.Get(key);
            sr.sortingOrder = order;
            // 새 그림은 키가 제각각(큰 나무 151px, 울타리 24px)이라 그림 가운데로 앞뒤를 정하면 나무 뒤에 선 사람이 앞에 그려진다.
            // 모두 발밑(기준점) 높이로 비교한다.
            if (NewArtRules.VillageEnabled) sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        /// <summary>바뀌지 않는 것: 땅, 길, 장식, 울타리, 오두막, 출구 팻말.</summary>
        private void BuildStatic()
        {
            // 새 화풍: 길·개울·그림자까지 미리 구운 땅 한 장. 그림이 없거나 스위치를 끄면 옛 방식(잔디 타일 + 들어올 때 칠하기).
            if (!NewArtRules.VillageEnabled || !VillageBackdrop.Create(transform, OrderGround))
            {
                var ground = Place("village.ground", 0, 0, OrderGround);
                ground.drawMode = SpriteDrawMode.Tiled;
                ground.size = new Vector2(VillageLayout.HalfWidth * 2, VillageLayout.HalfHeight * 2 + 1);
                // 굽은 흙길·우물 돌 광장·개울은 배치 표 모양대로 들어올 때 한 장으로 칠한다(VillageGround).
                VillageGround.Create(transform, OrderPath);
            }
            // 나무다리: 개울 위 평평한 바닥이라 길 바로 위 순서(서 있는 것들보다 늘 아래).
            // 다리 그림 아래 난간(16px = 0.5칸)이 바닥 밖에 오도록 그만큼 내려 놓는다. 그래야 판자 바닥이 걷는 칸(Bridge)·흙길 폭과 겹친다.
            const float BridgeRailBelow = 0.5f;
            var bridge = VillageLayout.Bridge;
            Place("village.bridge", bridge.CenterX, bridge.Y - BridgeRailBelow, OrderPath + 1);
            foreach (var d in decor)
                Place(VillageArt.DecorKey(d.Kind), d.X, d.Y, VillageDecor.Blocks(d.Kind) || d.Kind == DecorKind.Bush ? OrderStanding : OrderFlat);
            foreach (var d in VillageLayout.Props)
                Place(VillageArt.DecorKey(d.Kind), d.X, d.Y, VillageDecor.Blocks(d.Kind) ? OrderStanding : OrderFlat);
            // 꽃밭·텃밭: 집 벽 앞과 이랑에 서 있는 것이라 사람처럼 발밑 높이로 앞뒤를 정한다(흙은 땅 그림에 구워져 있다).
            foreach (var d in VillageGardens.Plants)
                Place(VillageArt.DecorKey(d.Kind), d.X, d.Y, OrderStanding);
            for (int i = 0; i < VillageGardens.Fences.Length; i += 4) PlaceGardenFence(i);

            // 울타리(마을·목장·두 길): 줄을 따라 1타일마다 땅에 박는다. 가로에 가까운 줄은 가로 그림, 세로에 가까운 줄은 세로 그림
            // (돌려 쓰지 않는다, 작업 규칙 10번). 마을 울타리는 비스듬히 굽어 조각이 계단처럼 이어진다(그림 재디자인 때 굽은 조각으로 바꾼다).
            for (int i = 0; i < VillageLayout.FenceCount; i++)
            {
                if (NewArtRules.VillageEnabled)
                {
                    PlaceFenceRun(i);
                    continue;
                }
                float x0 = VillageLayout.FenceRuns[i * 4], y0 = VillageLayout.FenceRuns[i * 4 + 1];
                float x1 = VillageLayout.FenceRuns[i * 4 + 2], y1 = VillageLayout.FenceRuns[i * 4 + 3];
                float dx = x1 - x0, dy = y1 - y0;
                bool across = Mathf.Abs(dx) >= Mathf.Abs(dy);
                int pieces = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy)));
                for (int k = 0; k < pieces; k++)
                {
                    float t = (k + 0.5f) / pieces;
                    Place(across ? "village.fence" : "village.fence.side", x0 + dx * t, y0 + dy * t, OrderStanding);
                }
            }

            // 이웃 집: 오두막 그림에 색만 입힌 임시 그림(집마다 새 그림이 들어오기 전까지). 내 집(오두막)과 헷갈리지 않게 색을 다르게.
            for (int i = 0; i < VillageLayout.Houses.Length; i++)
            {
                var h = VillageLayout.Houses[i];
                // 새 화풍은 집마다 그림이 따로 있다(보리네 파랑, 미루네 청록, 다온네 자주 지붕).
                if (NewArtRules.VillageEnabled)
                {
                    Place("building.house." + i, h.CenterX, h.Y, OrderStanding);
                    continue;
                }
                var sr = Place("building.cabin", h.CenterX, h.Y, OrderStanding);
                sr.color = HouseTints[i % HouseTints.Length];
            }

            var cabin = VillageLayout.Footprint(VillageSpot.Cabin);
            NoteTop(VillageSpot.Cabin, Place("building.cabin", cabin.CenterX, cabin.Y, OrderStanding));
            if (VillageLayout.HasStop) Place("village.stop", VillageLayout.StopFoot.CenterX, VillageLayout.StopFoot.Y, OrderStanding);
            var exit = VillageLayout.Exit;
            // 새 화풍은 숲 나무가 커서 울타리 밖 팻말을 가린다: 남쪽 문 안쪽 길가에 세운다.
            if (NewArtRules.VillageEnabled) Place("village.sign", exit.X - 0.3f, VillageLayout.TownBottomY + 0.5f, OrderStanding);
            else Place("village.sign", exit.XMax + 1.4f, exit.YMax + 0.6f, OrderStanding);
            var board = VillageLayout.Footprint(VillageSpot.Board);
            NoteTop(VillageSpot.Board, Place("village.board", board.CenterX, board.Y, OrderStanding));

            // 이웃 넷: 제자리에서 숨쉬며 선다. 새 그림은 모두 앞(목동 쪽)을 보고, 옛 그림은 오른쪽 끝 소소만 왼쪽으로 뒤집는다.
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float nx, ny;
                NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                var sr = Place("neighbor." + ((NeighborId)i).ToString().ToLowerInvariant() + ".idle.0", nx, ny, OrderStanding);
                people.Set(i, sr);
                if ((NeighborId)i == NeighborId.Soso) letter = NewLetterQuest(sr);
                sr.gameObject.AddComponent<NeighborIdle>().Setup(((NeighborId)i).ToString().ToLowerInvariant(), !NewArtRules.NeighborsEnabled && (NeighborId)i == NeighborId.Soso, i * 0.37f);
            }
        }

        /// <summary>텃밭 앞 낮은 울타리 한 줄(가로). 1타일 조각을 잇고 오른쪽 끝에 기둥을 세운다.</summary>
        private void PlaceGardenFence(int i)
        {
            float x0 = VillageGardens.Fences[i], y = VillageGardens.Fences[i + 1], x1 = VillageGardens.Fences[i + 2];
            int pieces = Mathf.Max(1, Mathf.RoundToInt(x1 - x0));
            for (int k = 0; k < pieces; k++) Place("village.fence", x0 + (x1 - x0) * (k + 0.5f) / pieces, y, OrderStanding);
            Place("village.fence.post", x1, y, OrderStanding);
        }

        /// <summary>새 화풍 울타리 한 줄: 줄 기울기에 맞춰 그린 조각(기둥 + 가로대)을 잇고, 줄 끝에 기둥을 하나 더 세운다.</summary>
        private void PlaceFenceRun(int run)
        {
            float x0 = VillageLayout.FenceRuns[run * 4], y0 = VillageLayout.FenceRuns[run * 4 + 1];
            float dx = VillageLayout.FenceRuns[run * 4 + 2] - x0, dy = VillageLayout.FenceRuns[run * 4 + 3] - y0;
            int pieces = VillageArtLayout.FencePieces(run);
            string key = "village.fence.run." + run;
            for (int k = 0; k < pieces; k++)
            {
                // 조각 그림의 기준점은 두 끝 가운데, 낮은 쪽 기둥 밑이다.
                float a = k / (float)pieces, b = (k + 1) / (float)pieces;
                Place(key, x0 + dx * (a + b) / 2, y0 + Mathf.Min(dy * a, dy * b), OrderStanding);
            }
            Place("village.fence.post", x0 + dx, y0 + dy, OrderStanding);
        }

        /// <summary>바뀌는 것: 건물(레벨마다 그림), 목장 괴물. 짓기·팔기·알 깨기 뒤에 다시 부른다.</summary>
        private void RebuildDynamic()
        {
            var save = ctx.Save;
            foreach (var b in VillageRules.VisibleBuildings)
            {
                var foot = VillageLayout.Footprint(VillageLayout.SpotOf(b));
                SpriteRenderer sr;
                int level = save.LevelOf(b);
                if (!buildingRenderers.TryGetValue(b, out sr))
                {
                    sr = Place(VillageArt.BuildingKey(b, 0), foot.CenterX, foot.Y, OrderStanding);
                    sr.gameObject.AddComponent<BuildingBounce>();
                    buildingRenderers[b] = sr;
                    shownLevels[b] = level;
                }
                sr.sprite = VillageArt.Get(VillageArt.BuildingKey(b, level));
                NoteTop(VillageLayout.SpotOf(b), sr);
                // 방금 짓거나 올린 건물은 살짝 튀어서 바뀐 것을 눈으로 알린다.
                if (shownLevels[b] != level)
                {
                    shownLevels[b] = level;
                    sr.GetComponent<BuildingBounce>().Play();
                }
            }

            // 장터: 상인이 온 날은 차양과 물건이 있는 좌판, 아닌 날은 빈 좌판(날이 바뀌면 다시 고른다).
            var stall = VillageLayout.Footprint(VillageSpot.Stall);
            if (stallRenderer == null) stallRenderer = Place("village.stall.empty", stall.CenterX, stall.Y, OrderStanding);
            stallRenderer.sprite = VillageArt.Get(PeddlerRules.IsHere(save.Day) ? "village.stall.open" : "village.stall.empty");
            NoteTop(VillageSpot.Stall, stallRenderer);
            UpdatePeddler(PeddlerRules.StandsBesideStall(save.Day));
            UpdateNarae();

            if (monsterRoot != null) Destroy(monsterRoot.gameObject);
            monsterRoot = new GameObject("PenMonsters").transform;
            monsterRoot.SetParent(transform, false);
            var pen = VillageLayout.Pen;
            var spread = new SeededRandom(save.Ranch.Count * 31 + save.Day);
            yard.Rebuild();
            RefreshSolid();
            foreach (var m in save.Ranch)
            {
                // 동료는 울타리 안이 아니라 플레이어 뒤를 따라온다. 오늘 쓰러진 동료는 울타리에서 쉰다.
                if (IsFollowing(m.Id)) continue;
                float x = pen.X + 1f + (float)spread.NextDouble() * (pen.W - 2f);
                float y = pen.Y + 1f + (float)spread.NextDouble() * (pen.H - 2f);
                var sr = Place("monster", x, y, OrderStanding, monsterRoot);
                sr.gameObject.name = "Monster_" + m.Id;
                var labi = sr.gameObject.AddComponent<PenMonster>();
                labi.Setup(m, SerenadeRules.Heard(save, MonsterCatalog.Get(m.SpeciesId)));
                yard.Employ(m, labi); // 작업대를 맡은 라비는 풀밭 대신 일자리로
            }
            SpawnCompanions();
            RefreshPrompts();
        }

        // 장터 옆에 선 떠돌이 상인(온 날만). 온 날은 몸이 막히는 목록도 상인을 넣은 사본으로 바꾼다(함께 쓰는 cachedSolid는 건드리지 않는다).
        private GameObject peddler;

        private void UpdatePeddler(bool here)
        {
            if (here == (peddler != null)) return;
            if (here)
            {
                var sr = Place("neighbor.peddler.idle.0", PeddlerRules.StandX, PeddlerRules.StandY, OrderStanding);
                sr.gameObject.AddComponent<NeighborIdle>().Setup("peddler", false, 0.2f);
                peddler = sr.gameObject;
            }
            else
            {
                Destroy(peddler);
                peddler = null;
            }
            RefreshSolid();
        }

        /// <summary>몸이 막히는 목록: 늘 있는 물건 + 지금 와 있는 사람(상인, 나래). 함께 쓰는 cachedSolid는 건드리지 않고 사본을 만든다.</summary>
        private void RefreshSolid()
        {
            solidDecor = cachedSolid;
            bool sosoAway = letter != null && letter.SosoAway;
            bool stations = RanchYardRules.Enabled && ctx.Save.RanchStations != null && ctx.Save.RanchStations.Count > 0;
            if (peddler != null || narae != null || sosoAway || stations)
            {
                solidDecor = new List<DecorItem>(cachedSolid);
                if (stations) RanchYardRules.AddSolids(ctx.Save, solidDecor);
                if (peddler != null) solidDecor.Add(PeddlerRules.Body);
                if (narae != null) solidDecor.Add(NaraeSongRules.Body);
                if (sosoAway) solidDecor.Add(new DecorItem { Kind = DecorKind.Peddler, X = letter.SosoX, Y = letter.SosoY }); // 상인과 같은 몸 크기
            }
            if (walker != null) walker.SetDecor(solidDecor, SosoAwayIndex);
        }

        private int SosoAwayIndex { get { return letter != null && letter.SosoAway ? (int)NeighborId.Soso : -1; } }

        // ---- 부치지 못한 편지(VillageLetterQuest): 소소가 이야기 자리로 옮겨 가고, 시간표·의자를 살핀다. ----
        private VillageLetterQuest letter;
        private bool nearLook;

        private VillageLetterQuest NewLetterQuest(SpriteRenderer soso)
        {
            return new VillageLetterQuest(ctx, () => SkySlot, soso)
            {
                SosoMoved = () =>
                {
                    people.Set((int)NeighborId.Soso, soso);
                    if (bubbleNeighbor == (int)NeighborId.Soso) bubbleNeighbor = -1;
                    questMarkWait = 0; // 느낌표를 바로 새 자리에 맞춘다
                    RefreshSolid();
                },
                StageShepherd = (x, y, away) =>
                {
                    if (walker == null) return;
                    walker.Stage(x, y, away);
                    foreach (var follower in monsterRoot.GetComponentsInChildren<CompanionFollower>()) follower.StandInLine(); // 장면마다 한 번뿐이라 찾아도 가볍다
                },
                Rewarded = reward =>
                {
                    RebuildDynamic(); // 새 무대를 놓는다
                    Toast(VillageText.Get("letter.toast.open", "\"부치지 못한 편지\"가 열렸어요. 무대에서 칠 수 있고, 장면은 이야기 수첩에서 다시 볼 수 있어요"));
                    if (reward.StageBuilt) Toast(VillageText.Get("letter.toast.stage", "소소가 이웃들과 함께 무대를 지어 줬어요! 광장 무대에서 라비들과 공연할 수 있어요"));
                    else Toast(VillageText.Format("letter.toast.gift", "소소의 고마움 선물: {0}", VillageLetterQuest.GiftText(reward.Gift)));
                },
            };
        }

        // ---- 나래(별보다 크게): 고슴도치와 친구가 된 뒤 무대 곁에 와 있다. 이웃 표(NeighborId)에 넣지 않는 까닭: 의뢰·선물·마음은 없다. ----
        private const int NaraeIndex = NeighborRules.Count;
        private GameObject narae, naraeFriend;

        private void UpdateNarae()
        {
            bool here = NaraeSongRules.InVillage(ctx.Save);
            if (here == (narae != null)) return;
            if (here)
            {
                var sr = Place("neighbor.narae_smile.idle.0", NaraeSongRules.StandX, NaraeSongRules.StandY, OrderStanding);
                people.Set(NaraeIndex, sr);
                sr.gameObject.AddComponent<NeighborIdle>().Setup("narae_smile", false, 0.5f);
                narae = sr.gameObject;
                // 옆모습 그림은 오른쪽을 본다: 나래 왼쪽에 서서 나래를 바라본다.
                naraeFriend = Place("monster." + NaraeSongRules.FriendLabi + ".idle.0", NaraeSongRules.FriendX, NaraeSongRules.FriendY, OrderStanding).gameObject;
                Art.GroundBlend.Attach(naraeFriend.GetComponent<SpriteRenderer>(), naraeFriend.transform); // 발밑 그림자와 풀
            }
            else
            {
                Destroy(narae);
                Destroy(naraeFriend);
                narae = naraeFriend = null;
                people.Remove(NaraeIndex);
            }
            RefreshSolid();
        }

        /// <summary>마을 하늘에 보이는 시간대(빛과 같은 기준).</summary>
        private TimeSlot SkySlot { get { return AmbientLightRules.VillageSlot(ctx.Root.Day.NextSlot); } }

        private bool NaraeSceneOpen { get { return NaraeSongRules.SongOpen(ctx.Save) || NaraeSongRules.SceneReady(ctx.Save, SkySlot); } }

        /// <summary>나래에게 말 걸기: 무대 저녁이거나 이미 본 뒤면 장면을 열고, 아니면 한마디.</summary>
        private void TalkNarae()
        {
            if (NaraeSceneOpen)
            {
                bubbleNeighbor = -1;
                bool opened;
                if (BrambleSong.Story.StoryDirector.ShowNaraeFilm(ctx.Root, SkySlot, out opened) && opened)
                    Toast(VillageText.Get("narae.toast.open", "\"별보다 크게\"가 열렸어요. 무대에서 칠 수 있고, 장면은 이야기 수첩에서 다시 볼 수 있어요"));
                return;
            }
            string key = NaraeSongRules.NaraeLine(ctx.Save);
            ShowBubble(NaraeIndex, VillageText.Get(key, key), storyBubbleSeconds);
        }

        private void ShowBubble(int person, string text, float seconds)
        {
            bubbleText = text;
            bubbleNeighbor = person;
            bubbleLeft = seconds;
            bubbleScale = 0; // 글이 바뀌었으니 크기를 다시 잰다
            questMarkWait = 0; // 방금 들은 이야기의 느낌표를 바로 끈다
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        /// <summary>말을 걸 수 있는 사람의 자리(이웃 넷 + 나래). 소소는 편지 이야기 동안 자리를 옮긴다.</summary>
        private void PersonAt(int index, out float x, out float y)
        {
            if (index == (int)NeighborId.Soso && letter != null)
            {
                x = letter.SosoX;
                y = letter.SosoY;
                return;
            }
            if (index == NaraeIndex)
            {
                x = NaraeSongRules.StandX;
                y = NaraeSongRules.StandY;
            }
            else NeighborRules.PositionOf((NeighborId)index, out x, out y);
        }

        /// <summary>이웃 집 임시 색(곱하기 색).</summary>
        private static readonly Color[] HouseTints =
        {
            new Color(0.78f, 0.86f, 1f), new Color(0.82f, 1f, 0.84f), new Color(0.95f, 0.84f, 1f),
        };

        /// <summary>
        /// 카메라가 목동을 바로 따라간다(세계 끝에서는 멈춘다). 마을 5판은 세계(56×33)가 화면보다 커서 가로·세로로 움직인다.
        /// 카메라는 그림판 픽셀 격자에 맞춘다(서식지 카메라와 같은 방식, 작업 규칙: 카메라와 캐릭터 그림은 같은 격자).
        /// </summary>
        private void FollowCamera()
        {
            var root = GameRoot.Instance;
            if (root == null || root.WorldCamera == null || walker == null) return;
            Vector2 p = walker.transform.position;
            float cx = Mathf.Clamp(p.x, -VillageLayout.HalfWidth + VillageLayout.ViewHalfWidth, VillageLayout.HalfWidth - VillageLayout.ViewHalfWidth);
            float cy = Mathf.Clamp(p.y, -VillageLayout.HalfHeight + VillageLayout.ViewHalfHeight, VillageLayout.HalfHeight - VillageLayout.ViewHalfHeight);
            root.WorldCamera.transform.position = new Vector3(Units.SnapToRender(cx), Units.SnapToRender(cy), -10);
        }

        // 걷기(Update)가 끝난 뒤 카메라를 옮긴다. Update 순서는 정해져 있지 않아 LateUpdate에서 한다.
        private void LateUpdate()
        {
            FollowCamera();
        }

        private static float[] NewTops()
        {
            var tops = new float[VillageLayout.SpotCount];
            for (int i = 0; i < tops.Length; i++) tops[i] = float.NaN;
            return tops;
        }

        /// <summary>그림 위 끝(세계 y)을 적는다: 기준점이 밑동이라 위치 + (높이 - 기준점 y) / PPU.</summary>
        private void NoteTop(VillageSpot spot, SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null) return;
            var sp = sr.sprite;
            signTops[(int)spot] = sr.transform.position.y + (sp.rect.height - sp.pivot.y) / sp.pixelsPerUnit;
        }

        private bool IsFollowing(int monsterId)
        {
            return ctx.Save.CompanionIds.Contains(monsterId) && !ctx.Root.Day.DownedToday.Contains(monsterId);
        }

        private void SpawnCompanions()
        {
            if (walker == null) return;
            var save = ctx.Save;
            int order = 0;
            for (int i = 0; i < save.CompanionIds.Count; i++)
            {
                if (!IsFollowing(save.CompanionIds[i])) continue;
                var m = save.FindMonster(save.CompanionIds[i]);
                if (m == null) continue;
                var sr = Place("monster", walker.transform.position.x, walker.transform.position.y, OrderStanding, monsterRoot);
                sr.gameObject.name = "Companion_" + m.Id;
                sr.gameObject.AddComponent<CompanionFollower>().Setup(m, walker, order++);
            }
        }

        private void SpawnPlayer()
        {
            var sr = Place(ShepherdArt.Base, VillageLayout.SpawnX, VillageLayout.SpawnY, OrderStanding);
            sr.gameObject.name = "Player";
            walker = sr.gameObject.AddComponent<VillageWalker>();
            walker.Setup(solidDecor);
        }

        // ---------- 매 프레임 ----------

        // 자고 일어난 아침의 소식 창(수입·물어 온 재료·알에서 나온 라비)
        private readonly MorningReportWindow morning = new MorningReportWindow();

        private void TellNewFrame(GameRoot root)
        {
            var burst = RhythmBurstRules.TakeNews(root.Save);
            if (burst.HasValue)
            {
                Toast(VillageText.Format("burst.toast.quest", "새 이펙트를 받았어요: {0}. 무대 창에서 바꿔요", VillageText.Get(RhythmBurstRules.NameKey(burst.Value), burst.Value.ToString())));
                root.StoreSave();
            }
            var got = RhythmFrameRules.TakeNews(root.Save);
            if (!got.HasValue) return;
            Toast(VillageText.Format("frame.toast.quest", "새 테두리를 받았어요: {0}. 무대 창에서 갈아입어요", VillageText.Get(RhythmFrameRules.NameKey(got.Value), got.Value.ToString())));
            root.StoreSave();
        }

        private void Update()
        {
            var root = GameRoot.Instance;
            if (root == null || walker == null) return;
            UpdateAmbientLight(root);
            walker.InputLocked = openPanel != null || DexPanel.IsOpen || morning.IsOpen || (concert != null && concert.Active);
            if (walker.InputLocked) lastPanelFrame = Time.frameCount;
            // 공연(리듬 놀이) 중: 키는 공연이 모두 맡는다(Esc 멈추기 포함). 멈춤 처리도 공연이 한다.
            // 공연을 닫은 그 프레임의 Esc·E가 다시 연 무대 창을 바로 닫지 않게 한 프레임 쉰다(Update 순서는 정해져 있지 않다).
            if ((concert != null && concert.Active) || concertClosedFrame == Time.frameCount) return;
            if (root.FocusPaused) return;
            UpdateToast();
            letter.Place();
            UpdateQuestMarks();

            // 전설의 라비와 친구가 된 뒤 처음 마을에 오면 엔딩 장면(StoryDirector). 건물 창·도감이 닫혀 있을 때만.
            if (openPanel == null && !DexPanel.IsOpen && BrambleSong.Story.StoryDirector.TryShowEnding(root)) return;

            // 도감(핵심 놀이 쪽 공용 창): 열려 있는 동안 위아래 고르기와 Esc·Q 닫기는 도감이 맡는다.
            if (DexPanel.IsOpen)
            {
                DexPanel.Update();
                return;
            }

            if (openPanel != null)
            {
                // 처음 연 창의 도움말 카드(건물마다 한 번). 창이 열린 동안 매 프레임 알리는 까닭: 창 안에서 건물을 지으면 그때 바로 뜨게,
                // 다른 카드가 떠 있으면 닫힌 뒤에 뜨게. 이미 본 카드는 비트 하나 확인으로 끝나 할당이 없다.
                var help = openPanel.HelpSignal;
                BrambleSong.Guide.Tutorial.Report(help != TutorialSignal.None ? help : TutorialSignal.PanelOpened);
                // 바로 열기 키는 제 창만 닫는다. 다른 건물 창이 떠 있을 때 누르면 아무 일도 없다(보던 창을 바꿔치지 않게).
                int close = PressedShortcut();
                if (close >= 0 && openPanel == panels[close]) { ClosePanel(); return; }
                if (PlayInput.Back || PlayInput.Interact) { if (!openPanel.StepBack()) ClosePanel(); return; }
                if (BrambleSong.UI.UiRoot.Instance == null || BrambleSong.UI.UiRoot.Instance.Top == null) openPanel.Tick();
                return;
            }

            // 편지 이야기에서 저절로 이어지는 장면(자고 난 밤, 며칠 뒤 벚꽃). 밤 장면은 아침 소식 창보다 먼저 보인다.
            if (letter.TryAuto(morning.IsOpen)) return;

            // 퀘스트를 마쳐 받은 노트 길 테두리를 한 번 알린다(퀘스트마다 끝나는 코드가 달라 여기 한 곳에서 본다)
            if (!morning.IsOpen) TellNewFrame(root);

            // 아침 소식 창: 나타나는 중에 누르면 다 나온 창을 바로, 다 나온 뒤에 누르면 닫는다.
            if (morning.IsOpen)
            {
                if (PlayInput.Back || PlayInput.Interact || PlayInput.Confirm)
                {
                    if (!morning.Done) morning.Skip();
                    else morning.Close();
                }
                return;
            }

            // 지도 키(기본 M): 마을 출구까지 걷지 않고 바로 지도를 연다. 나가는 조건(늦은 밤·목장 가득)은 출구와 같다.
            if (PlayInput.Map)
            {
                LeaveForMap(true);
                return;
            }

            // 바로 열기 키(기본 목장 G·무대 T·오두막 Z): 걷지 않고 창을 연다. 목동은 그 자리에 그대로라 닫으면 하던 일을 잇는다.
            int shortcut = PressedShortcut();
            if (shortcut >= 0)
            {
                OpenByKey((VillageSpot)shortcut);
                return;
            }

            // 이야기 수첩(기본 N): 열려 있는 동안 게임이 멈추고 수첩이 키를 맡는다.
            if (PlayInput.Journal && JournalScreen.TryOpen(ctx.Save)) return;

            // 도감 키(기본 B). 예전 키(악기 바꾸기 키, 기본 Q)도 마을에서는 그대로 된다.
            if (PlayInput.Dex || PlayInput.SwitchInstrument)
            {
                DexPanel.Open();
                AudioService.PlaySfx(SoundKeys.UiTab);
                return;
            }

            var p = walker.transform.position;
            nearSpot = NearestSpot(p.x, p.y);
            // 문이 더 가까이 있으면 문이 먼저다(이웃은 문 앞을 비켜 서 있다).
            nearNeighbor = nearSpot >= 0 ? -1 : NearestNeighbor(p.x, p.y);
            UpdateBubble(p.x, p.y);
            // 살펴볼 물건(시간표·의자)이 소소보다 가까우면 그것이 먼저다.
            float look = letter.LookDistance(p.x, p.y);
            nearLook = look < VillageLayout.InteractRadius * VillageLayout.InteractRadius && (nearNeighbor < 0 || look < PersonDistance(nearNeighbor, p.x, p.y));
            if (nearLook)
            {
                nearSpot = nearNeighbor = -1;
                if (PlayInput.Interact)
                {
                    bubbleNeighbor = -1;
                    letter.Look();
                    return;
                }
            }
            // 짓지 않은 터는 위·옆에서도 열린다. 가까운 문·사람·살펴볼 물건이 있으면 그것이 먼저다(엉뚱한 창이 열리지 않게).
            else if (nearSpot < 0 && nearNeighbor < 0) nearSpot = PlotReachRules.NearestPlot(ctx.Save, p.x, p.y);
            if (nearSpot >= 0 && PlayInput.Interact)
            {
                bubbleNeighbor = -1;
                openPanel = panels[nearSpot];
                openPanel.Open();
                AudioService.PlaySfx(SoundKeys.Door);
                return;
            }
            nearStation = nearSpot < 0 && nearNeighbor < 0 && !nearLook ? RanchYardRules.Nearest(ctx.Save, p.x, p.y) : null;
            if (nearStation != null && PlayInput.Interact)
            {
                var ranch = (RanchPanel)panels[(int)VillageSpot.Ranch];
                openPanel = ranch;
                ranch.OpenJob((StationKind)nearStation.Kind);
                AudioService.PlaySfx(SoundKeys.Door);
                return;
            }
            if (nearNeighbor >= 0 && PlayInput.Interact)
            {
                if (nearNeighbor == NaraeIndex) TalkNarae();
                else Talk(nearNeighbor);
                return;
            }

            // 출구 길 끝: 밟기만 해서는 나가지 않고 E로 나간다. 밟자마자 지도가 열려, 마을 아래쪽을 걷다
            // 저절로 지도가 뜨고 Esc로 닫는 일이 반복됐다(친구 테스트 12-20, 11번). 지도 키(M)는 그대로 바로 연다.
            atExit = VillageLayout.Exit.Contains(p.x, p.y);
            if (atExit && PlayInput.Interact) LeaveForMap(true);
        }

        private VillageShortcutResult Shortcut(VillageSpot spot)
        {
            return VillageShortcutRules.Check(ctx.Save, spot, BrambleSong.Guide.Tutorial.Enabled && !BrambleSong.Guide.Tutorial.Flow.IsDone, ctx.Root.Day.IsOver);
        }

        /// <summary>이번 프레임에 누른 바로 열기 키(목장 G·무대 T·오두막 Z)의 장소. 안 눌렀으면 -1.</summary>
        private static int PressedShortcut()
        {
            if (!VillageShortcutRules.Enabled) return -1;
            if (PlayInput.Ranch) return (int)VillageSpot.Ranch;
            if (PlayInput.Stage) return (int)VillageSpot.Stage;
            if (PlayInput.Cabin) return (int)VillageSpot.Cabin;
            return -1;
        }

        private void OpenByKey(VillageSpot spot)
        {
            var result = Shortcut(spot);
            if (result == VillageShortcutResult.Off) return;
            if (result == VillageShortcutResult.Open)
            {
                bubbleNeighbor = -1;
                openPanel = panels[(int)spot];
                openPanel.Open();
                AudioService.PlaySfx(SoundKeys.Door);
                return;
            }
            AudioService.PlaySfx(SoundKeys.UiError);
            ToastNow(ShortcutReason(spot, result));
        }

        /// <summary>바로 열기 키를 눌렀지만 아직 못 여는 까닭.</summary>
        private static string ShortcutReason(VillageSpot spot, VillageShortcutResult result)
        {
            if (result == VillageShortcutResult.NotBuilt)
                return spot == VillageSpot.Stage
                    ? VillageText.Get("village.toast.stage_not_built", "무대를 먼저 지어요. 광장 오른쪽에 터가 있어요")
                    : VillageText.Get("village.toast.ranch_not_built", "목장을 먼저 지어요. 오른쪽 다리 건너에 터가 있어요");
            return spot == VillageSpot.Ranch
                ? VillageText.Get("village.toast.ranch_no_labi", "아직 목장에 라비가 없어요. 먼저 서식지에서 라비를 만나요")
                : VillageText.Get("village.toast.shortcut_no_labi", "먼저 서식지에서 라비를 만나요");
        }

        /// <summary>
        /// 아래 줄 오른쪽 끝의 바로 열기 키 칸들(목장·무대·오두막). 건물·이웃 곁에서 가운데 [E] 안내로 바뀌어도 늘 같은 자리에 있어 마우스로 바로 누른다.
        /// 못 여는 곳은 칸을 두지 않고 나머지를 오른쪽으로 붙인다.
        /// </summary>
        private void DrawShortcutKeys(Rect view, float s)
        {
            float right = view.xMax - 10 * s;
            var spots = VillageShortcutRules.Spots;
            for (int i = spots.Length - 1; i >= 0; i--)
            {
                if (Shortcut(spots[i]) != VillageShortcutResult.Open) continue;
                string key, label;
                ClickAction click;
                switch (spots[i])
                {
                    case VillageSpot.Ranch: key = PlayInput.KeyName("Ranch"); label = VillageText.Get("village.key.ranch", "목장"); click = ClickAction.Ranch; break;
                    case VillageSpot.Stage: key = PlayInput.KeyName("Stage"); label = VillageText.Get("village.key.stage", "무대"); click = ClickAction.Stage; break;
                    default: key = PlayInput.KeyName("Cabin"); label = VillageText.Get("village.key.cabin", "오두막"); click = ClickAction.Cabin; break;
                }
                right -= Hud.KeyCapWidth(key, label);
                Hud.KeyCap(right, view.yMax - 28 * s, key, label, click);
                right -= 14 * s - 4; // Hud.KeyCap이 다음 칸까지 띄우는 간격과 같게: 왼쪽 조작 안내 줄과 한 줄로 보인다
            }
        }

        // 목동이 출구 길 끝에 서 있는지(아래 안내 "[E] 서식지로 나가기"를 띄운다).
        private bool atExit;

        /// <summary>공연 결과창에서 "무대로": 무대 창을 다시 연다(편성을 바꿔 다시 도전하기 쉽게).</summary>
        private void OnConcertClosed()
        {
            concertClosedFrame = Time.frameCount;
            openPanel = stagePanel;
            openPanel.Open();
            RefreshPrompts();
        }

        private void ClosePanel()
        {
            if (openPanel != null) openPanel.OnClosed();
            openPanel = null;
            AudioService.PlaySfx(SoundKeys.Door);
            // 창 안에서 건물을 지었을 수 있으니 [E] 안내 글을 맞춘다.
            RefreshPrompts();
        }

        /// <summary>시간대나 날짜가 바뀌었을 때만 빛 목표를 다시 정한다(정수 비교만 하므로 매 프레임 불러도 가볍다).</summary>
        private void UpdateAmbientLight(GameRoot root)
        {
            if (ambientLight == null || root.Save == null) return;
            int slot = (int)AmbientLightRules.VillageSlot(root.Day.NextSlot);
            int day = root.Save.Day;
            if (slot == lightSlot && day == lightDay) return;
            lightSlot = slot;
            lightDay = day;
            // EnterTime: 지난번에 보여 준 시간대와 다르면(서식지에서 돌아와 저녁 → 밤, 쉬고 나서 밤 → 아침)
            // 하늘 띠와 함께 빛을 천천히 바꾸고, 같으면 바로 둔다. 서식지와 같은 기억을 써서 같은 바뀜을 두 번 보여 주지 않는다.
            ambientLight.EnterTime((TimeSlot)slot, DayRules.WeatherOf(day), HabitatId.Glade);
        }

        // 장터 좌판 그림(상인이 온 날·아닌 날 그림을 바꾼다).
        private SpriteRenderer stallRenderer;

        /// <summary>상인이 온 날, 마을에 처음 들어오면 한 번 알린다.</summary>
        private void GreetOnArrival()
        {
            var save = ctx.Save;
            // 저녁에 편지를 건네기로 한 소소가 기다린다고 알린다(마을에 들어올 때마다, 만날 때까지).
            if (DuskPromiseRules.WaitingNow(save, ctx.Root.Day.NextSlot) == DuskPromise.SosoLetter) Toast(VillageText.Get("promise.soso.wait", "소소가 우체통 앞에서 기다려요"));
            // 관객이 다 모인 저녁: 나래가 무대에서 기다린다고 알린다(마을에 들어올 때 한 번).
            if (NaraeSongRules.SceneReady(save, SkySlot)) Toast(VillageText.Get("narae.toast.tonight", "무대에 등불이 켜졌어요. 나래가 무대 곁에서 기다려요"));
            // 밤 언덕에 갈 일이 있는데 이제 밤이다: 하루를 마치기 전에 알려 준다(가라고 막지는 않는다).
            if (NaraeNightRules.Hint(save, ctx.Root.Day.NextSlot) == NightHint.Next)
                Toast(VillageText.Format("narae.toast.night", "밤이 됐어요. {0} 들머리에서 노랫소리가 들려올 시간이에요", HintText.HabitatName(NaraeSongRules.HillHabitat)));
            if (!PeddlerRules.IsHere(save.Day) || save.PeddlerGreetDay == save.Day) return;
            save.PeddlerGreetDay = save.Day;
            ctx.Root.StoreSave();
            Toast(VillageText.Get("village.toast.peddler", "떠돌이 상인이 왔어요. 아랫길 장터에 들러 보세요"));
        }

        private float PersonDistance(int index, float x, float y)
        {
            float nx, ny;
            PersonAt(index, out nx, out ny);
            return (x - nx) * (x - nx) + (y - ny) * (y - ny);
        }

        private int NearestNeighbor(float x, float y)
        {
            int best = -1;
            float bestD = VillageLayout.InteractRadius * VillageLayout.InteractRadius;
            int people = narae != null ? NaraeIndex + 1 : NeighborRules.Count;
            for (int i = 0; i < people; i++)
            {
                float nx, ny;
                PersonAt(i, out nx, out ny);
                float d = (x - nx) * (x - nx) + (y - ny) * (y - ny);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>이웃에게 말을 건다. 같은 날 다시 걸면 다음 말을 한다(첫마디는 늘 가장 쓸모 있는 귀띔).</summary>
        private void Talk(int index)
        {
            var save = ctx.Save;
            if (index == (int)NeighborId.Soso)
            {
                // 편지 이야기가 이어질 때면 평소 말 대신 그 장면을 연다.
                if (letter.Talk()) { bubbleNeighbor = -1; return; }
                string remind = letter.Reminder;
                if (remind != null) { ShowBubble(index, remind, bubbleSeconds); return; }
            }
            if (talkDay != save.Day)
            {
                talkDay = save.Day;
                for (int i = 0; i < talkCounts.Length; i++) talkCounts[i] = 0;
            }
            var line = NeighborRules.Line(save, (NeighborId)index, talkCounts[index]);
            // 사연은 말 건 횟수와 따로 센다: 사연 다음 말 걸기에 첫 귀띔이 그대로 나오게.
            if (line.StoryPart < 0) talkCounts[index]++;
            else if (NeighborRules.MarkStoryHeard(save, (NeighborId)index, line)) ctx.Root.StoreSave();
            // 미루의 별빛 숲 이야기(귀띔·전설)는 들은 것을 적는다(전설은 한 번만, 그 뒤 말이 바뀐다).
            if (StarGroveRules.MarkMiruLine(save, line.Key)) ctx.Root.StoreSave();
            if (StormQuestRules.MarkSosoLine(save, line.Key))
            {
                ctx.Root.StoreSave();
                PlayJournal.Write("폭풍매", "소소의 소문 들음");
            }
            bool naraeNews = NaraeSongRules.MarkNeighborLine(save, (NeighborId)index, line.Key);
            if (naraeNews)
            {
                ctx.Root.StoreSave();
                PlayJournal.Write("나래", (NeighborId)index + ": " + line.Key);
                int audience = NaraeSongRules.AudienceCount(save);
                if (audience > 0) Toast(VillageText.Format("narae.toast.audience", "나래의 노래를 들어 준 이웃 {0}/{1}", audience, NeighborRules.Count));
            }
            ShowBubble(index, NeighborText.Format(line), line.StoryPart >= 0 || naraeNews ? storyBubbleSeconds : bubbleSeconds);
        }

        /// <summary>느낌표를 띄울 이웃을 가끔만 다시 살핀다: 규칙이 저장을 훑고 글 키를 만들어서 매 프레임 부르지 않는다(작업 규칙 1번).</summary>
        private void UpdateQuestMarks()
        {
            questMarkWait -= Time.deltaTime;
            if (questMarkWait > 0) return;
            questMarkWait = questMarkCheckSeconds;
            for (int i = 0; i < NeighborRules.Count; i++) questMarks[i] = NeighborQuestMarks.ShowOver(ctx.Save, (NeighborId)i);
            questMarks[(int)NeighborId.Soso] |= NeighborQuestMarks.ShowOverSoso(ctx.Save, SkySlot);
            questMarks[NaraeIndex] = narae != null && NeighborQuestMarks.ShowOverNarae(ctx.Save, SkySlot);
        }

        private void DrawQuestMarks(LowResView view, float s)
        {
            var look = UnsentLetterRules.LookScene(ctx.Save);
            if (look != LetterScene.None)
            {
                // 살펴볼 물건에도 같은 느낌표를 띄워 어디를 볼지 알 수 있게 한다.
                float lx, ly;
                UnsentLetterRules.LookMarkAt(look, out lx, out ly);
                NeighborQuestMarker.Draw(view, s, lx, ly);
            }
            for (int i = 0; i < questMarks.Length; i++)
            {
                if (!questMarks[i] || i == bubbleNeighbor) continue; // 말하는 동안에는 말풍선이 그 자리를 쓴다
                NeighborQuestMarker.Draw(view, s, people.HeadX(i), people.HeadTop(i));
            }
        }

        /// <summary>말풍선은 시간이 지나거나 멀어지면 닫는다.</summary>
        private void UpdateBubble(float x, float y)
        {
            if (bubbleNeighbor < 0) return;
            bubbleLeft -= Time.deltaTime;
            float nx, ny;
            PersonAt(bubbleNeighbor, out nx, out ny);
            float far = bubbleKeepDistance * bubbleKeepDistance;
            if (bubbleLeft <= 0 || (x - nx) * (x - nx) + (y - ny) * (y - ny) > far) bubbleNeighbor = -1;
        }

        /// <summary>
        /// 이웃 머리 위 말풍선. 글은 칸 너비에서 줄을 바꾸고, 높이는 CalcHeight로 잰다(작업 규칙 2번: 길이가 바뀌는 글은 높이를 고정하지 않는다).
        /// 크기는 글이나 화면 배율이 바뀔 때만 잰다(OnGUI는 매 프레임 돈다).
        /// </summary>
        /// <summary>머리 위 끝과 말풍선 사이(타일). 말풍선 꼬리가 들어갈 만큼.</summary>
        private const float BubbleGap = 0.2f;

        private void DrawBubble(LowResView view, float s)
        {
            if (bubbleNeighbor < 0 || string.IsNullOrEmpty(bubbleText)) return;
            var st = Hud.Style(11, TextAnchor.MiddleLeft, false);
            if (bubbleScale != s)
            {
                bubbleScale = s;
                bubbleMeasure.text = bubbleText;
                float maxW = 240 * s;
                bubbleWidth = Mathf.Min(maxW, st.CalcSize(bubbleMeasure).x) + 2 * s;
                bubbleHeight = Hud.TextHeight(bubbleText, st, bubbleWidth); // 그릴 때와 같은 줄 나눔으로 잰다
            }
            // 그 이웃의 머리 한가운데 바로 위로 띄운다(키가 저마다 다르다). 화면 밖으로 나가지 않게 좌우를 세계 그림 영역 안으로 맞춘다.
            Vector2 anchor = view.WorldToGui(new Vector3(people.HeadX(bubbleNeighbor), people.HeadTop(bubbleNeighbor) + BubbleGap, 0));
            var rect = view.ScreenRect;
            float w = Mathf.Round(bubbleWidth + 14 * s), h = Mathf.Round(bubbleHeight + 10 * s);
            float bx = Mathf.Clamp(anchor.x - w / 2, rect.x + 4 * s, rect.xMax - w - 4 * s);
            var box = new Rect(Mathf.Round(bx), Mathf.Round(anchor.y - h), w, h);
            // 머리 위 말풍선은 서식지 알림과 같은 크림 판·금빛 테·진한 글씨(사용자 12-19).
            UiSkin.NoticeBubble(box, s, UiSkin.NoticeEdge);
            UiSkin.NoticeTail(box, Mathf.Round(Mathf.Clamp(anchor.x, box.x + 6 * s, box.xMax - 6 * s)), false, s, UiSkin.NoticeEdge);
            var tc = st.normal.textColor;
            st.normal.textColor = UiSkin.NoticeText;
            Hud.Label(new Rect(box.x + 7 * s, box.y + 5 * s, bubbleWidth, bubbleHeight), bubbleText, st);
            st.normal.textColor = tc;
        }

        private int NearestSpot(float x, float y)
        {
            int best = -1;
            float bestD = VillageLayout.InteractRadius * VillageLayout.InteractRadius;
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                if (i == (int)VillageSpot.Stage && !BandRules.Enabled) continue; // 기능 스위치를 끄면 무대 문도 없다
                float dx, dy;
                VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                float d = (x - dx) * (x - dx) + (y - dy) * (y - dy);
                if (d < bestD) { bestD = d; best = i; }
            }
            // 떠돌이 상인 곁에서도 장터 창이 열린다(사람에게 다가가 말을 거는 게 자연스럽다).
            if (peddler != null)
            {
                float px = x - PeddlerRules.StandX, py = y - PeddlerRules.StandY;
                if (px * px + py * py < bestD) best = (int)VillageSpot.Stall;
            }
            return best;
        }

        /// <summary>마을을 나가 지도로 간다. byKey면 지도 키로 연 것이라 막혀도 목동을 출구로 옮기지 않는다.</summary>
        private void LeaveForMap(bool byKey = false)
        {
            var root = GameRoot.Instance;
            if (root.Day.IsOver)
            {
                // 오늘은 더 나갈 수 없다: 길 위로 되돌려 보내고 이유를 알린다.
                var e = VillageLayout.Exit;
                if (!byKey) walker.PlaceAt(e.CenterX, e.YMax + 1f);
                AudioService.PlaySfx(SoundKeys.UiError);
                var promise = DuskPromiseRules.WaitingNow(root.Save, root.Day.NextSlot);
                Toast(promise == DuskPromise.None ? VillageText.Get("village.toast.evening", "오늘은 늦었어요. 오두막에서 쉬어요")
                    : VillageText.Format("village.toast.evening_promise", "오늘은 늦어서 더 나갈 수 없어요. {0}", VillageText.Get(DuskPromiseRules.WaitKey(promise), "")));
                return;
            }
            if (VillageRules.ExitNeedsRanchWarning(root.Save, ranchFullWarned))
            {
                // 테스트 요청: 목장이 가득 찼으면 나가기 전에 알린다. 서식지에서 괴물을 달래도 데려올 자리가 없기 때문.
                // 길 위로 한 걸음 되돌리고 알린 뒤, 다시 출구로 가면 그대로 나간다(재료만 모으러 갈 수도 있다).
                ranchFullWarned = true;
                var e = VillageLayout.Exit;
                if (!byKey) walker.PlaceAt(e.CenterX, e.YMax + 1f);
                AudioService.PlaySfx(SoundKeys.UiError);
                Toast(VillageText.Get("village.toast.ranch_full_exit", "목장이 가득 찼어요. 라비를 데려올 자리가 없어요. 그래도 가려면 다시 나가요"));
                return;
            }
            ranchFullWarned = false;
            root.StoreSave();
            root.GoTo(GameScreen.Map);
        }

        // 이번에 마을에 있는 동안 "목장이 가득 찼어요" 경고를 이미 했는지. 나갈 때 되돌린다.
        private bool ranchFullWarned;

        // ---------- 알림 ----------

        private void Toast(string text)
        {
            toasts.Enqueue(text);
            if (currentToast == null) NextToast();
        }

        /// <summary>키를 눌러 막힌 까닭처럼 바로 보여야 하는 알림. 떠 있던 알림은 뒤로 미루고, 같은 키를 여러 번 눌러도 쌓이지 않는다.</summary>
        private void ToastNow(string text)
        {
            if (currentToast != null && currentToast != text) toasts.Enqueue(currentToast);
            currentToast = text;
            toastLeft = toastSeconds;
        }

        private void NextToast()
        {
            currentToast = toasts.Count > 0 ? toasts.Dequeue() : null;
            toastLeft = toastSeconds;
        }

        private void UpdateToast()
        {
            if (currentToast == null) return;
            // 밤→아침 하늘 띠가 위쪽에 떠 있는 동안은 알림을 미룬다(같은 자리라 겹친다). 띠가 끝나면 아침 소식이 이어진다.
            if (ambientLight != null && ambientLight.TransitionPlaying) return;
            toastLeft -= Time.deltaTime;
            if (toastLeft <= 0) NextToast();
        }

        /// <summary>[E] 안내 글은 건물 레벨이 바뀔 때만 다시 만든다.</summary>
        private void RefreshPrompts()
        {
            if (promptTexts == null) promptTexts = new string[VillageLayout.SpotCount];
            if (plotSignTexts == null) plotSignTexts = new string[VillageLayout.SpotCount];
            var save = ctx.Save;
            foreach (var b in VillageRules.VisibleBuildings)
            {
                int i = (int)VillageLayout.SpotOf(b);
                plotSignTexts[i] = save.LevelOf(b) <= 0
                    ? VillageText.Format("village.plot_sign", "{0} 터", VillageText.BuildingName(b))
                    : null;
                promptTexts[i] = save.LevelOf(b) <= 0
                    ? VillageText.Format("village.prompt.build", "{0} 짓기", VillageText.BuildingName(b))
                    : VillageText.Format("village.prompt.enter", "{0} 들어가기", VillageText.BuildingName(b));
            }
            exitMarkerText = VillageText.Get("village.exit_marker", "서식지 지도");
            stationPromptText = VillageText.Get("ranch.work.tab", "일 맡기기");
            exitPromptText = VillageText.Get("village.prompt.exit", "서식지로 나가기");
            promptTexts[(int)VillageSpot.Cabin] = VillageText.Format("village.prompt.enter", "{0} 들어가기", VillageText.Get("village.cabin.name", "오두막"));
            promptTexts[(int)VillageSpot.Board] = VillageText.Get("village.prompt.board", "의뢰 게시판 보기");
            promptTexts[(int)VillageSpot.Stall] = PeddlerRules.IsHere(save.Day)
                ? VillageText.Get("village.prompt.peddler", "떠돌이 상인 보기")
                : VillageText.Get("village.prompt.stall", "빈 장터 살피기");
            plotSignTexts[(int)VillageSpot.Stall] = PeddlerRules.ShouldAnnounce(save) ? VillageText.Get("village.peddler.sign", "떠돌이 상인이 왔어요") : null;
            // 건넬 수 있는 의뢰·받을 수 있는 수집 기록 보상이 있으면 게시판 위에 알림 이름표를 띄운다(빈 터 이름표와 같은 자리·모양).
            // 둘을 한 숫자로 합치면 보상만 남아도 "끝낸 의뢰"로 보여 따로 센다(BoardSignRules).
            int readyRequests = BoardSignRules.ReadyRequests(save);
            int readyRewards = MilestoneRules.ClaimableCount(save);
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                neighborPrompts[i] = VillageText.Format("village.prompt.talk", "{0}에게 말 걸기", NeighborText.Name((NeighborId)i));
            }
            letter.RefreshTexts();
            naraeTalkText = VillageText.Format("village.prompt.talk", "{0}에게 말 걸기", VillageText.Get("narae.name", "나래"));
            naraeWatchText = NaraeSongRules.SongOpen(save) ? VillageText.Get("narae.prompt.again", "나래의 노래 다시 듣기") : VillageText.Get("narae.prompt.watch", "나래의 첫 무대 보기");
            switch (BoardSignRules.Pick(readyRequests, readyRewards))
            {
                case BoardSignKind.Requests:
                    plotSignTexts[(int)VillageSpot.Board] = VillageText.Format("village.board.ready", "끝낸 의뢰 {0}개", readyRequests);
                    break;
                case BoardSignKind.Rewards:
                    plotSignTexts[(int)VillageSpot.Board] = VillageText.Format("village.board.reward_ready", "받을 기록 보상 {0}개", readyRewards);
                    break;
                case BoardSignKind.Both:
                    plotSignTexts[(int)VillageSpot.Board] = VillageText.Format("village.board.both", "끝낸 의뢰 {0} · 보상 {1}", readyRequests, readyRewards); // 짧게: 길면 게시판 밖 우체통까지 덮는다
                    break;
                default:
                    plotSignTexts[(int)VillageSpot.Board] = null;
                    break;
            }
            // 악보로 만들 수 있는 새 가락이 있으면 지은 공방 위에 이름표(게시판 알림과 같은 모양).
            int songs = SongRules.PendingCraftCount(save);
            if (songs > 0 && save.LevelOf(BuildingId.Workshop) > 0)
                plotSignTexts[(int)VillageSpot.Workshop] = VillageText.Format("village.workshop.new_song", "♪ 악보로 만들 가락 {0}개", songs);
        }

        // ---------- 화면 글자 ----------

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // 세계 화면 위, 메뉴 아래. return보다 먼저 정한다 (GuiOrder 설명 참고).
            var root = GameRoot.Instance;
            if (root == null || ctx == null) return;
            if ((concert != null && concert.Active) || BandConcertHud.AnyActive) return; // 공연 화면(테스트 공연 포함)(BandConcertHud)이 화면 전체를 맡는다(같은 GUI 순서라 겹치지 않게)
            if (VillageLetterQuest.Showing) return; // 편지 이야기 대화 동안에는 마을 HUD가 쉰다(대사 칸과 겹치지 않게)
            var view = root.View.ScreenRect;
            float s = Hud.UiScale;
            bool fullPanel = openPanel != null && openPanel.FullScreen;
            if (fullPanel && ambientLight != null) ambientLight.HideTransition();
            if (!fullPanel || root.FocusPaused) DrawHud(view, s); // 화면 전체를 쓰는 창(무대) 아래에서는 HUD가 쉰다
            // 멈춘 동안(일시정지 메뉴, 포커스 잃음)에는 창 버튼이 눌리지 않게 위 줄만 그린다.
            if (root.FocusPaused) return;
            morning.Draw(view, s);

            if (openPanel != null)
            {
                // 창 높이는 내용에 맞춘다(빈 곳이 크게 남지 않게). 화면보다 크면 화면에 맞추고 안에서 굴려 본다.
                float w = Mathf.Min(view.width - 20 * s, VillagePanel.Width * s);
                float h = Mathf.Min(view.height - 64 * s, openPanel.PreferredHeight(w));
                var area = new Rect(Mathf.Round(view.x + (view.width - w) / 2), view.y + 50 * s, w, h);
                bool close;
                openPanel.Draw(area, out close);
                if (close) ClosePanel();
                else if (cabinPanel.SleepStarted)
                {
                    // 자고 나면 오두막 창을 닫아 밤→아침 하늘 연출이 보이게 하고, 그 뒤 아침 소식 창(MorningReportWindow)을 띄운다.
                    cabinPanel.SleepStarted = false;
                    cabinPanel.ReleaseScene();
                    openPanel = null;
                    if (cabinPanel.LastReport != null) morning.Open(cabinPanel.LastReport, ctx.Save);
                    else for (int i = 0; i < cabinPanel.ReportLines.Count; i++) Toast(cabinPanel.ReportLines[i]);
                    cabinPanel.ReportLines.Clear();
                    // 새 아침: 게시판에 새 의뢰를 붙이고 알린다.
                    if (RequestRules.Refill(ctx.Save))
                    {
                        ctx.Root.StoreSave();
                        Toast(VillageText.Get("village.toast.board_new", "의뢰 게시판에 새 의뢰가 붙었어요"));
                    }
                    RefreshPrompts();
                    GreetOnArrival();
                }
                else if (cabinPanel.RestStarted)
                {
                    // 오늘 뒤 시간대까지 쉬었다: 창을 닫아 하늘이 흐르는 연출이 보이게 하고, 그때 기다리는 이웃을 알린다.
                    cabinPanel.RestStarted = false;
                    cabinPanel.ReleaseScene();
                    openPanel = null;
                    RefreshPrompts();
                    GreetOnArrival();
                }
                else if (stagePanel.ConcertStarted)
                {
                    // 공연이 시작되면 무대 창을 닫고 공연 화면(BandConcertHud)에 자리를 넘긴다.
                    stagePanel.ConcertStarted = false;
                    stagePanel.ReleaseScene(); // 공연 화면은 제 그림을 쓴다. 돌아오면 다시 읽는다
                    openPanel = null;
                }
                else if (cabinPanel.DexRequested)
                {
                    // 오두막의 "도감 보기": 오두막 창을 닫고 도감 창을 연다(두 창을 겹쳐 그리지 않는다).
                    cabinPanel.DexRequested = false;
                    cabinPanel.ReleaseScene();
                    openPanel = null;
                    DexPanel.Open();
                }
            }
            else if (DexPanel.IsOpen)
            {
                float w = Mathf.Min(view.width - 20 * s, 560 * s), h = Mathf.Min(view.height - 40 * s, 320 * s);
                DexPanel.Draw(new Rect(view.x + (view.width - w) / 2, view.y + 30 * s, w, h), s);
            }
            else if (morning.IsOpen)
            {
                // 아침 창이 "E 계속"을 보여 주는 동안 아래 행동 안내는 쉰다(같은 E 키가 두 곳에 떠 헷갈린 지적).
            }
            else if (nearLook)
            {
                Hud.KeyCap(view.x + view.width / 2 - 70 * s, view.yMax - 34 * s, PlayInput.KeyName("Interact"), letter.LookPrompt, ClickAction.Interact);
            }
            else if (nearSpot >= 0)
            {
                Hud.KeyCap(view.x + view.width / 2 - 70 * s, view.yMax - 34 * s, PlayInput.KeyName("Interact"), promptTexts[nearSpot], ClickAction.Interact);
            }
            else if (nearStation != null)
            {
                Hud.KeyCap(view.x + view.width / 2 - 70 * s, view.yMax - 34 * s, PlayInput.KeyName("Interact"), stationPromptText, ClickAction.Interact);
            }
            else if (nearNeighbor >= 0)
            {
                Hud.KeyCap(view.x + view.width / 2 - 70 * s, view.yMax - 34 * s, PlayInput.KeyName("Interact"), nearNeighbor < NeighborRules.Count ? neighborPrompts[nearNeighbor] : NaraeSceneOpen ? naraeWatchText : naraeTalkText, ClickAction.Interact);
            }
            else if (atExit)
            {
                Hud.KeyCap(view.x + view.width / 2 - 70 * s, view.yMax - 34 * s, PlayInput.KeyName("Interact"), exitPromptText, ClickAction.Interact);
            }
            else
            {
                // 조작 안내 (작업 규칙 10번: 키 그림 칸)
                float x = view.x + 10 * s, y = view.yMax - 28 * s;
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Move"), VillageText.Get("village.help.move", "걷기"));
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Sneak"), VillageText.Get("village.help.sneak", "천천히"));
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), VillageText.Get("village.help.interact", "건물 들어가기"), ClickAction.Interact);
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Dex"), Hud.Text("map.key.dex", "도감"), ClickAction.Dex);
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Map"), Hud.Text("habitat.key.map", "지도"), ClickAction.Map);
                if (StoryJournalRules.Enabled) Hud.KeyCap(x, y, PlayInput.KeyName("Journal"), Hud.Text("journal.title", "이야기 수첩"), ClickAction.Journal);
                // 출구 표지("서식지 지도")나 길 안내 화살표가 떠 있으면 같은 자리라 겹친다. 하나만 보인다(VillageExitSignRules).
                bool signShown = !root.Day.IsOver && VillageExitMarker.Visible(root.View, s);
                if (VillageExitSignRules.TextVisible(signShown, GuideTarget(root) != VillageGuideTarget.None))
                    VillageGui.Label(new Rect(view.x + view.width / 2 - 140 * s, view.yMax - 50 * s, 280 * s, 16 * s),
                    VillageText.Get("village.help.exit", "아래쪽 길 끝에서 서식지로 나가요"), 10, TextAnchor.MiddleCenter, false, UiSkin.TextOnDark);
            }

            // 출구 표지: 창·도감이 떠 있을 때와 오늘 더 나갈 수 없을 때(저녁)는 숨긴다.
            bool windowOpen = openPanel != null || DexPanel.IsOpen || morning.IsOpen; // 창이 떠 있으면 세계 위 이름표·말풍선이 창을 덮지 않게 쉰다
            if (!windowOpen) DrawShortcutKeys(view, s);
            if (!windowOpen && !root.Day.IsOver) VillageExitMarker.Draw(root.View, s, exitMarkerText);
            if (!windowOpen)
            {
                // 이웃 말풍선과 느낌표를 먼저 그린다: 이름표는 이미 그린 칸에 걸리면 쉬므로, 말하는 동안 말풍선을 덮지 않는다.
                DrawBubble(root.View, s);
                yard.DrawSigns(root.View, s);
                DrawQuestMarks(root.View, s);
                // 빈 건물 터 이름표 (악기 공방 등 어디에 무엇을 지을 수 있는지). 이웃 얼굴과 느낌표 위로 비킨다.
                people.Refresh(root.View, s, questMarks);
                VillagePlotSigns.Draw(root.View, s, plotSignTexts, signTops, people);
                DrawGuideMarker(root, s);
            }

            if (currentToast != null && (ambientLight == null || !ambientLight.TransitionPlaying))
            {
                var st = Hud.Style(12, TextAnchor.MiddleCenter, true);
                float tw = Mathf.Min(view.width - 20 * s, Hud.TextWidth(currentToast, st) + 24 * s);
                // 화면 전체를 쓰는 창(무대)은 아래 끝까지 키 안내가 있어 창 맨 위에 붙인다(16:10은 세계 그림 위에 빈 띠가 있어 view 기준이면 간판을 가린다).
                // 창이 열려 있으면 화면 맨 아래 끝에 붙인다: 조금만 올라와도 창 아래 키 안내 줄(연습 탭의 옮기기·듣기 키)을 가린다.
                var tr = new Rect(view.x + (view.width - tw) / 2, fullPanel ? s : view.y + (openPanel != null || DexPanel.IsOpen ? view.height - 23 * s : 36 * s), tw, 22 * s);
                Hud.Box(tr, 0.9f);
                Hud.Label(tr, currentToast, st);
            }
        }

        private VillageGuideTarget GuideTarget(GameRoot root)
        {
            if (!BrambleSong.Guide.Tutorial.Enabled) return VillageGuideTarget.None;
            var target = VillageGuideRules.TargetOf(BrambleSong.Guide.Tutorial.Flow.GuideStep(ctx.Save), root.Day.IsOver);
            return target == VillageGuideTarget.Cabin && DuskPromiseRules.HoldsRestHint(ctx.Save, root.Day.NextSlot) ? VillageGuideTarget.None : target;
        }

        /// <summary>마을로 돌아온 뒤 안내가 가리키는 곳(목장·공방·출구·오두막)을 방향 표시로 보여 준다.</summary>
        private void DrawGuideMarker(GameRoot root, float s)
        {
            var target = GuideTarget(root);
            if (target == VillageGuideTarget.None) return;
            Vector2 at;
            string label;
            float lift = 0;
            if (target == VillageGuideTarget.Exit)
            {
                // 출구 표지(VillageExitMarker)가 화면 안에서는 이미 화살표로 가리킨다. 그 표지 위에 겹치지 않게 띄운다.
                at = new Vector2(VillageLayout.Exit.CenterX, VillageLayout.Exit.YMax + 1.6f);
                label = exitMarkerText;
                lift = 26 * s;
            }
            else
            {
                var spot = target == VillageGuideTarget.Ranch ? VillageSpot.Ranch : target == VillageGuideTarget.Workshop ? VillageSpot.Workshop : VillageSpot.Cabin;
                var foot = VillageLayout.Footprint(spot);
                float top = signTops[(int)spot];
                at = new Vector2(foot.CenterX, float.IsNaN(top) ? foot.YMax : top);
                label = target == VillageGuideTarget.Cabin ? VillageText.Get("village.cabin.name", "오두막")
                    : VillageText.BuildingName(target == VillageGuideTarget.Ranch ? BuildingId.Ranch : BuildingId.Workshop);
                if (plotSignTexts[(int)spot] != null) lift = 26 * s; // 건물 위 이름표를 덮지 않게
            }
            Vector2 p = walker.transform.position;
            float hx, hy;
            VillageGuideRules.Heading(p.x, at.x, at.y, out hx, out hy);
            WayMarker.Draw(root.View, s, at, new Vector2(hx, hy), p, label, lift);
        }

        private readonly NextGoalHud nextGoal = new NextGoalHud();
        private readonly StoryLineHud storyLine = new StoryLineHud();
        private readonly MusicPlayerHud musicPlayer = new MusicPlayerHud();

        private void DrawHud(Rect view, float s)
        {
            // 날짜·멜·재료를 아이콘 칸으로 나눠 그린다 (VillageTopBar 한곳).
            var bar = topBar.Draw(view, s, ctx.Save, SkySlot);
            // 목동 레벨 칸: 위 줄은 재료 칸으로 화면 너비 대부분을 쓰므로 그 바로 아래 왼쪽에 둔다.
            var lv = ShepherdLevelHud.Draw(bar.x, bar.yMax + 4 * s, s, ctx.Save);
            // 다음 목표 한 줄: 목동 레벨 칸 바로 아래(할 일을 몰라 헤맨 소감, 12-20). 건물 창이 열려 있으면 창이 가리므로 숨긴다.
            if (openPanel == null && !DexPanel.IsOpen && !morning.IsOpen)
            {
                float top = Mathf.Max(lv.yMax, ShepherdLevelHud.BannerBottom) + 4 * s; // 레벨 업 판이 떠 있는 동안은 그 아래로
                float bottom = nextGoal.Draw(lv.x, top, s, ctx.Save);
                storyLine.Draw(lv.x, bottom > top ? bottom + 4 * s : top, s, ctx.Save);
                musicPlayer.Draw(view.xMax - 8 * s, bar.yMax + 4 * s, s, ctx.Save); // 음악 플레이어: 위 줄 바로 아래 오른쪽
            }
        }

        private void OnOutfitChanged()
        {
            if (walker != null) walker.ReloadFrames();
        }

        private void OnDestroy()
        {
            Art.OutfitSprites.Changed -= OnOutfitChanged;
            // 도감은 정적 창이라 화면을 떠날 때 닫아 둔다(다음 화면에 열린 채 남지 않게).
            DexPanel.Close();
        }
    }
}
