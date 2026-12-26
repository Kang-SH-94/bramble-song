// 역할: 게임 전체의 뿌리. 저장 데이터, 오늘의 진행(시간대, 달아난 괴물), 화면 넘기기(마을 ↔ 지도 ↔ 서식지), 창 포커스 일시정지.
// 붙이는 곳: 직접 붙이지 않는다. Play를 누르면 어떤 씬에서든 스스로 하나 만들어진다(RuntimeInitializeOnLoadMethod).
// 화면은 각 스레드가 ScreenFactories에 등록한다. 예: GameRoot.ScreenFactories[GameScreen.Village] = parent => VillageScreen.Create(parent);
using System;
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    /// <summary>저장되지 않지만 숫자를 직접 적어 둔다(작업 규칙 9번 습관).</summary>
    public enum GameScreen { Village = 0, Map = 1, Habitat = 2 }

    /// <summary>오늘 하루 동안만 기억하는 것. 저장할 때 SaveData의 Day* 칸에 함께 적어서, 껐다 켜도 이어진다.</summary>
    public sealed class DayProgress
    {
        /// <summary>다음에 갈 시간대(0 아침 ~ 3 밤). 4면 오늘은 끝.</summary>
        public int NextSlot;
        public readonly List<string> FledToday = new List<string>();
        /// <summary>오늘 쓰러진 동료(괴물 Id). 그날은 동료로 못 데려간다.</summary>
        public readonly List<int> DownedToday = new List<int>();
        /// <summary>지금 다녀오는 시간대. 지도에서 서식지를 고를 때 정한다.</summary>
        public TimeSlot CurrentSlot;

        public bool IsOver { get { return NextSlot > (int)TimeSlot.Night; } }

        public static DayProgress FromSave(SaveData save)
        {
            var d = new DayProgress { NextSlot = save.DayNextSlot };
            if (save.DayFled != null) d.FledToday.AddRange(save.DayFled);
            if (save.DayDowned != null) d.DownedToday.AddRange(save.DayDowned);
            return d;
        }

        public void WriteTo(SaveData save)
        {
            save.DayNextSlot = NextSlot;
            save.DayFled.Clear();
            save.DayFled.AddRange(FledToday);
            save.DayDowned.Clear();
            save.DayDowned.AddRange(DownedToday);
        }
    }

    public sealed class GameRoot : MonoBehaviour
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static GameRoot Instance { get; private set; }

        /// <summary>화면 만들기 함수. 받은 부모 아래에 화면 오브젝트를 만들어 돌려준다.</summary>
        [NoAutoStaticsCleanup] // 비우지 않는다: 각 화면이 Play마다 BeforeSceneLoad에서 같은 칸에 다시 덮어쓴다
        public static readonly Dictionary<GameScreen, Func<Transform, GameObject>> ScreenFactories = new Dictionary<GameScreen, Func<Transform, GameObject>>();

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            // ScreenFactories는 비우지 않는다: 각 화면이 BeforeSceneLoad에서 같은 칸에 다시 덮어쓴다.
        }

        public SaveData Save { get; private set; }
        public DayProgress Day { get; private set; }
        public GameScreen Current { get; private set; }
        public Camera WorldCamera { get; private set; }
        public LowResView View { get; private set; }

        /// <summary>
        /// 게임이 멈춘 상태(창 포커스 잃음, Esc 메뉴, 타이틀, 튜토리얼 설명). 화면들은 이때 입력과 시간을 멈춘다 (작업 규칙 2번).
        /// 멈춤은 UI 쪽 PauseService 한곳에서 정한다. 이름은 처음 만든 그대로 둔다(화면 코드가 이미 읽고 있어서).
        /// </summary>
        public bool FocusPaused { get { return BrambleSong.UI.PauseService.IsPaused; } }

        /// <summary>서식지 화면이 받을 인자(어느 서식지로 가는지).</summary>
        public HabitatId PendingHabitat { get; set; }

        private GameObject screenRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("GameRoot");
            DontDestroyOnLoad(go);
            go.AddComponent<GameRoot>();
        }

        private void Awake()
        {
            Instance = this;
            // 프레임 제한·수직동기화는 옵션(GameSettings)이 씬보다 먼저 정한다. 여기서 덮어쓰지 않는다.
            Save = SaveService.Load();
            Day = DayProgress.FromSave(Save);
            // 악기 음색은 공방에서 고른 버전(나무·전자·신시)을 따른다. 저장 칸을 바꿔 불러와도 늘 지금 Save를 보게 함수로 넘긴다.
            AudioService.InstrumentVersion = InstrumentVersionNow;
            SetupCamera();
        }

        private int InstrumentVersionNow(Instrument instrument)
        {
            return InstrumentVersionRules.Current(Save, instrument);
        }

        private void Start()
        {
            // 마을 화면이 아직 없으면(마을 스레드 작업 전) 지도부터 시작한다.
            GoTo(ScreenFactories.ContainsKey(GameScreen.Village) ? GameScreen.Village : GameScreen.Map);
        }

        public void GoTo(GameScreen screen)
        {
            if (screenRoot != null) Destroy(screenRoot);
            Current = screen;
            Func<Transform, GameObject> factory;
            if (!ScreenFactories.TryGetValue(screen, out factory))
            {
                Debug.LogError("[GameRoot] 이 화면을 만드는 코드가 등록되지 않았어요: " + screen);
                return;
            }
            screenRoot = factory(transform);
        }

        public void StoreSave()
        {
            Day.WriteTo(Save);
            SaveService.Store(Save);
        }

        /// <summary>하루를 끝낸다: 수입, 알 깨기, 날짜 넘기기, 저장. 마을 화면이 결과를 보여 준다.</summary>
        public DayEndReport EndDay()
        {
            PlayJournal.Write("하루", Save.Day + "일째 끝내기");
            var report = DayFlow.EndDay(Save, new SeededRandom(Save.Day * 7919 + 13));
            Day = new DayProgress();
            StoreSave();
            return report;
        }

        /// <summary>
        /// 오두막에서 오늘 뒤 시간대까지 쉰다. 날짜는 그대로고 그 사이 나들이만 건너뛴다. 못 가는 때면 아무 일도 하지 않고 false.
        /// 단추만 막지 않고 여기서도 규칙을 다시 본다(작업 규칙 2번: 잠금은 실제로 일을 하는 곳에서도).
        /// </summary>
        public bool RestUntil(TimeSlot slot, bool tutorialRunning)
        {
            if (!CabinRestRules.CanRest(slot, Day.NextSlot, tutorialRunning)) return false;
            PlayJournal.Write("하루", Save.Day + "일째 오두막에서 쉬기: " + Day.NextSlot + " → " + (int)slot);
            Day.NextSlot = (int)slot;
            StoreSave();
            return true;
        }

        /// <summary>지금 목장 레벨로 열린 구역(괴물 등장 조건 검사용).</summary>
        public HashSet<RanchArea> RanchAreas()
        {
            return BuildingRules.OpenAreas(Save.LevelOf(BuildingId.Ranch));
        }

        private void SetupCamera()
        {
            var camGo = new GameObject("WorldCamera");
            camGo.transform.SetParent(transform, false);
            WorldCamera = camGo.AddComponent<Camera>();
            WorldCamera.orthographic = true;
            WorldCamera.orthographicSize = Units.ScreenHeight / 2f / Units.PixelsPerUnit;
            WorldCamera.clearFlags = CameraClearFlags.SolidColor;
            WorldCamera.backgroundColor = new Color(0.08f, 0.1f, 0.09f);
            WorldCamera.transform.position = new Vector3(0, 0, -10);
            // 탑뷰라 아래쪽(y가 낮은) 물체가 앞에 오게 한다 (작업 규칙 10번).
            // 주의: URP 2D 렌더러는 카메라의 이 값을 무시하고 렌더러 에셋(Rendering/URP2D_Renderer.asset)의 정렬 축을 쓴다.
            // 두 곳 값을 같게 둔다(자동 검사 check_render_pipeline.py). 카메라 값은 Built-in으로 돌아갈 때를 위해 남긴다.
            WorldCamera.transparencySortMode = TransparencySortMode.CustomAxis;
            WorldCamera.transparencySortAxis = new Vector3(0, 1, 0);
            View = camGo.AddComponent<LowResView>();

            // 왜: WorldCamera는 그림판(RenderTexture)에만 그려서 화면에 직접 그리는 카메라가 없다.
            // 그러면 에디터 Game 창 가운데에 "Display 1 No cameras rendering" 안내가 떠서 타이틀 메뉴를 가린다.
            // 아무것도 찍지 않고(cullingMask 0) 화면만 검게 지우는 카메라를 하나 둔다. 그림은 그대로 LowResView가 OnGUI로 올린다.
            var screenGo = new GameObject("ScreenClearCamera");
            screenGo.transform.SetParent(transform, false);
            var screenCam = screenGo.AddComponent<Camera>();
            screenCam.cullingMask = 0;
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.depth = -100;
        }

        // 포커스 잃음 감지와 "누르면 이어서" 안내는 UI 쪽 UiRoot가 맡는다 (멈춤 이유를 한곳에서 세려고).

        /// <summary>
        /// 새로 시작: 저장을 지우고 첫날 아침으로. 타이틀의 "새로 시작"이 부른다.
        /// 판을 새로 시작할 때 되돌릴 상태는 모두 여기서 되돌린다 (작업 규칙 2번: 되돌리기는 한곳에서).
        /// </summary>
        public void NewGame()
        {
            NewGame(ShepherdGender.Male);
        }

        /// <summary>새로 시작 + 고른 목동(남녀). 타이틀의 목동 고르기 창(ShepherdPickScreen)이 부른다.</summary>
        public void NewGame(ShepherdGender gender)
        {
            PlayJournal.Write("저장", gender == ShepherdGender.Female ? "새로 시작 (여자 목동)" : "새로 시작 (남자 목동)");
            SaveService.Delete();
            BrambleSong.Guide.Tutorial.ResetForNewGame(); // 새로 시작하면 튜토리얼도 처음부터
            // 튜토리얼로 시작하면 숲속 빈터만 열고 배우는 순서대로 연다 (건너뛰면 Tutorial.SkipAll이 건너뛰기 방식으로 바꾼다).
            // 새 판은 목동 레벨 0부터라 옛 저장 어림(InitFromProgress)을 돌리지 않는다.
            Save = new SaveData { HabitatUnlock = (int)HabitatUnlockMode.Tutorial, ShepherdVersion = 1, WardrobeVersion = 1, ShepherdGender = (int)gender };
            Day = new DayProgress();
            StoreSave();
            GoTo(ScreenFactories.ContainsKey(GameScreen.Village) ? GameScreen.Village : GameScreen.Map);
        }

        /// <summary>
        /// 지금 진행을 직접 저장 칸(1~5)에 쓴다 (일시정지 메뉴의 "저장하기"). 자동 저장 칸도 같은 내용으로 맞춘다.
        /// 잘 썼으면 true.
        /// </summary>
        public bool SaveToSlot(int slot)
        {
            if (!SaveSlotRules.IsManual(slot)) return false;
            StoreSave();
            bool ok = SaveService.Store(Save, slot);
            if (ok) BrambleSong.Guide.Tutorial.StoreForSlot(slot); // 튜토리얼 진행도 칸마다 따로(불러올 때 저장과 짝이 맞게)
            PlayJournal.Write("저장", "칸 " + slot + "에 저장 " + (ok ? "성공" : "실패"));
            return ok;
        }

        /// <summary>
        /// 고른 칸(자동 또는 1~5)을 불러와 그 저장의 마을부터 이어 한다 (타이틀의 "이어하기").
        /// 직접 저장 칸을 불렀으면 자동 저장 칸도 곧바로 그 내용으로 쓴다:
        /// 안 그러면 "타이틀로"(자동 칸에서 다시 불러오기)가 고르기 전의 옛 진행으로 돌아간다.
        /// </summary>
        public void LoadSlot(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return;
            PlayJournal.Write("저장", "칸 " + slot + " 불러오기");
            Save = SaveService.Load(slot);
            Day = DayProgress.FromSave(Save);
            BrambleSong.Guide.Tutorial.LoadForSlot(slot); // 그 칸의 튜토리얼 진행으로(새로 시작 뒤 앞선 칸을 불러도 첫 안내가 다시 뜨지 않게)
            if (slot != SaveSlotRules.AutoSlot) StoreSave();
            GoTo(ScreenFactories.ContainsKey(GameScreen.Village) ? GameScreen.Village : GameScreen.Map);
        }

        /// <summary>저장 파일에서 다시 불러와 마지막으로 저장한 때로 (일시정지 메뉴의 "타이틀로"가 부른다).</summary>
        public void ReloadFromSave()
        {
            PlayJournal.Write("저장", "자동 저장에서 다시 불러오기(타이틀로)");
            Save = SaveService.Load();
            Day = DayProgress.FromSave(Save);
            GoTo(ScreenFactories.ContainsKey(GameScreen.Village) ? GameScreen.Village : GameScreen.Map);
        }
    }
}
