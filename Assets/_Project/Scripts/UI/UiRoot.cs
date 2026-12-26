// 역할: 메뉴 화면들(타이틀, 일시정지, 옵션, 박자 맞춰 보기)을 쌓아 두고 맨 위 화면에 입력을 주고 그린다.
//       창 포커스를 잃으면 멈추고, 돌아오면 "아무 키나 누르면 이어서" 안내를 띄운다 (작업 규칙 2번).
// 붙이는 곳: 직접 붙이지 않는다. Play를 누르면 스스로 하나 만들어진다 (RuntimeInitializeOnLoadMethod).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public sealed class UiRoot : MonoBehaviour
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static UiRoot Instance { get; private set; }

        /// <summary>타이틀 화면을 띄우지 않고 바로 놀이로 들어간다 (개발 중 빠른 확인용, Inspector가 아니라 코드 스위치).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static bool SkipTitle;

        private readonly List<MenuScreen> stack = new List<MenuScreen>();
        private bool openedThisFrame;
        // 지난 프레임에 Esc가 막혀 있었는지(창이 Esc로 닫힌 그 프레임에 메뉴가 같이 뜨지 않게).
        private bool escBlockedLastFrame;
        private string focusText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SkipTitle = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("UiRoot");
            DontDestroyOnLoad(go);
            go.AddComponent<UiRoot>();
            go.AddComponent<FocusNoticeGui>(); // "누르면 이어서" 안내는 모든 창보다 앞에서 따로 그린다
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // 알림 등록은 Start에서 한다 (작업 규칙 2번: Awake에서 끄면 Start가 밀려 등록이 안 도는 문제를 피하는 습관).
            Loc.LanguageChanged += RefreshAll;
            GameSettings.Changed += RefreshAll;
            GameInput.BindingsChanged += RefreshAll;
            RefreshAll();
            // 마을 건물 창은 Esc로 닫는다. 창이 열려 있으면 Esc로 일시정지 메뉴를 열지 않는다 (두 일이 한 번에 일어나지 않게).
            PauseService.EscBlockers.Add(VillagePanelOpen);
            if (!SkipTitle) Push(new TitleScreen());
        }

        private static bool VillagePanelOpen()
        {
            return BrambleSong.Village.VillageScreen.IsPanelOpen;
        }

        private void OnDestroy()
        {
            PauseService.EscBlockers.Remove(VillagePanelOpen);
            Loc.LanguageChanged -= RefreshAll;
            GameSettings.Changed -= RefreshAll;
            GameInput.BindingsChanged -= RefreshAll;
            if (Instance == this) Instance = null;
        }

        public MenuScreen Top { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }
        public bool IsOpen<T>() where T : MenuScreen
        {
            for (int i = 0; i < stack.Count; i++) if (stack[i] is T) return true;
            return false;
        }

        public void Push(MenuScreen screen)
        {
            screen.Attach(this);
            stack.Add(screen);
            openedThisFrame = true; // 연 그 프레임의 키(Esc 등)가 새 화면에서 또 쓰이지 않게
            screen.OnOpen();
            UpdatePauseReasons();
        }

        public void Pop(MenuScreen screen)
        {
            if (!stack.Remove(screen)) return;
            screen.OnClose();
            openedThisFrame = true;
            if (Top != null) Top.Refresh();
            UpdatePauseReasons();
        }

        /// <summary>모든 메뉴를 닫는다 (타이틀로 나가기 직전 등).</summary>
        public void CloseAll()
        {
            for (int i = stack.Count - 1; i >= 0; i--) stack[i].OnClose();
            stack.Clear();
            UpdatePauseReasons();
        }

        private void UpdatePauseReasons()
        {
            var want = PauseReason.None;
            for (int i = 0; i < stack.Count; i++) want |= stack[i].PausesFor;
            PauseService.Set(PauseReason.Menu, (want & PauseReason.Menu) != 0);
            PauseService.Set(PauseReason.Title, (want & PauseReason.Title) != 0);
            PauseService.Set(PauseReason.Tutorial, (want & PauseReason.Tutorial) != 0);
        }

        private void RefreshAll()
        {
            focusText = Loc.Get("pause.focus_lost");
            for (int i = 0; i < stack.Count; i++) stack[i].Refresh();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // 포커스를 잃으면 바로 멈춘다. 돌아왔을 때 바로 풀지 않고 "누르면 이어서"를 기다린다.
            if (!hasFocus) PauseService.Set(PauseReason.FocusLost, true);
        }

        private void Update()
        {
            GameSettings.TickScreenCheck(); // 창을 바꾸는 동안 포커스를 잃을 수 있어 멈춤 검사보다 먼저 본다
            if (PauseService.Has(PauseReason.FocusLost))
            {
                if (Application.isFocused && AnyPressThisFrame()) PauseService.Set(PauseReason.FocusLost, false);
                return; // 안내가 떠 있는 동안에는 메뉴도 움직이지 않는다
            }

            // Esc 막기는 지난 프레임 값도 본다. 왜: 창(도감·결과 창 등)이 Esc로 닫히며 막는 조건을 같은 프레임에 풀면,
            // 이 스크립트가 그 창보다 늦게 도는 프레임에는 "막을 것 없음"으로 보여 같은 Esc로 일시정지 메뉴까지 열렸다
            // (스크립트 순서는 정해져 있지 않다). 막는 함수 몇 개를 부르는 일이라 매 프레임 돌려도 가볍다(할당 없음).
            bool escBlockedNow = PauseService.EscBlocked();
            bool escBlockedBefore = escBlockedLastFrame;
            escBlockedLastFrame = escBlockedNow;

            if (openedThisFrame) { openedThisFrame = false; return; }

            var top = Top;
            if (top != null)
            {
                top.Tick();
                return;
            }

            // 놀이 중 Esc: 화면이 Esc를 쓰는 중(대화창 등)이 아니면 일시정지 메뉴를 연다.
            if (GameInput.Pause.WasPressedThisFrame() && !escBlockedNow && !escBlockedBefore)
            {
                UiAudio.Play(UiSfx.Open);
                Push(new PauseMenu());
            }
        }

        /// <summary>아무 키나 마우스 단추를 이번 프레임에 눌렀는가 (타이틀 연출 건너뛰기에도 쓴다).</summary>
        internal static bool AnyPressThisFrame()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            return (k != null && k.anyKey.wasPressedThisFrame)
                || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame));
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Menu; // 놀이 HUD와 세계 화면보다 앞
            var e = Event.current;

            if (stack.Count > 0)
            {
                // 뒤에 깔린 화면부터 그린다 (옵션이 일시정지 위에 뜨면 일시정지도 보이게).
                int first = stack.Count - 1;
                while (first > 0 && stack[first].DrawsOverPrevious) first--;
                if (e.type == EventType.Repaint)
                    for (int i = first; i < stack.Count; i++) stack[i].Draw();
                if (!PauseService.Has(PauseReason.FocusLost)) Top.HandleMouse(e);
            }
            // "누르면 이어서" 안내는 FocusNoticeGui가 모든 창보다 앞(GuiOrder.FocusNotice)에서 그린다.
        }

        /// <summary>포커스를 잃었을 때 띄우는 안내 글(언어가 바뀌면 RefreshAll이 다시 만든다).</summary>
        internal string FocusText { get { return focusText; } }
    }
}
