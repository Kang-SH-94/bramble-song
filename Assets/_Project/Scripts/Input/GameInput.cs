// 역할: 게임의 모든 입력 행동(Input System)을 코드로 만들고, 바꾼 키를 옵션 파일에 저장·복원한다.
// 붙이는 곳: 없음 (정적 도구). Play를 누르면 씬보다 먼저 스스로 만들어진다.
// 화면 코드는 키를 직접 읽지 않고 GameInput.Interact.WasPressedThisFrame()처럼 행동을 읽는다 (작업 규칙 10번: 키는 옵션에서 바꿀 수 있어야 한다).
// .inputactions 파일 대신 코드로 만드는 이유: 행동 목록이 기획서 조작표와 한눈에 맞는지 보이고, 결과 파일이 git 변경 목록에 뜨지 않는다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Controls
{
    /// <summary>옵션 화면의 키 바꾸기 칸 하나 (행동 + 그 행동의 몇 번째 연결인지 + 칸 이름 번역 키).</summary>
    public sealed class RebindSlot
    {
        public readonly InputAction Action;
        public readonly int BindingIndex;
        public readonly string LabelKey;

        public RebindSlot(InputAction action, int bindingIndex, string labelKey)
        {
            Action = action;
            BindingIndex = bindingIndex;
            LabelKey = labelKey;
        }

        public string EffectivePath { get { return Action.bindings[BindingIndex].effectivePath; } }
    }

    /// <summary>키 바꾸기가 어떻게 끝났는지. 옵션 화면이 안내 글을 고를 때 쓴다.</summary>
    public enum RebindEnd
    {
        Done = 0,    // 바꿨거나 취소
        Swapped = 1, // 다른 칸이 쓰던 키라 서로 바꿨다
        Blocked = 2, // 서로 바꾸면 또 다른 칸과 겹쳐서 바꾸지 않았다
        Arrow = 3,   // 방향키는 걷기 전용이라 바꾸지 않았다
    }

    public static class GameInput
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputActionAsset Asset { get; private set; }

        /// <summary>놀이 행동. 일시정지 중에는 꺼져서 눌린 키가 풀린다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputActionMap Gameplay { get; private set; }

        /// <summary>메뉴 행동. 항상 켜져 있다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputActionMap Ui { get; private set; }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Move { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Sneak { get; private set; }
        /// <summary>숫자 고르기 1~4 (0~3): 지도에서 서식지 고르기, 악기 알아보기에서 악기 고르기, 서식지에서 가락 토막 불기.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction[] Play { get; private set; }
        /// <summary>
        /// 달래기(리듬) 연주 키 넷. 다른 4키 리듬게임(DJMAX, osu!mania 4K)처럼 두 손을 가운데 줄에 올리는 D F J K.
        /// 숫자 1~4(Play)는 서식지 가락 연주·고르기에 쓰고, 리듬은 따로 둔다: D가 이동(오른쪽)과 겹치지만
        /// 달래기 중에는 걷지 않으므로 부딪히지 않는다.
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction[] Rhythm { get; private set; }
        /// <summary>리듬 키 수(악기 3단계 8키).</summary>
        public const int RhythmKeyTotal = 8;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction SwitchInstrument { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Interact { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Cheer { get; private set; }
        /// <summary>부름 가락을 바꾸는 키(기본 V). 악기를 든 동안만 읽는다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction CallSong { get; private set; }
        /// <summary>서식지에서 악기를 꺼내고 넣는 키(기본 R). E(살피기·줍기)와 나눠, 원할 때만 연주한다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Instrument { get; private set; }
        /// <summary>지도 바로 열기·닫기(기본 M). 마을과 서식지 어디서나 연다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Map { get; private set; }
        /// <summary>동료 정보 창(기본 C). 서식지에서 함께 다니는 동료를 본다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Party { get; private set; }
        /// <summary>라비 도감(기본 B). 마을·지도·서식지 어디서나 같은 키다. 서식지의 Q는 악기 바꾸기라 따로 두었다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Dex { get; private set; }
        /// <summary>이야기 수첩(기본 N). 마을과 서식지에서 이어지는 이야기(퀘스트)를 본다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Journal { get; private set; }
        /// <summary>음악 플레이어 재생 목록 창(기본 P). 마을·지도·서식지에서 연다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Music { get; private set; }
        /// <summary>서식지 지도의 "마을로 돌아가기" 버튼(기본 H, 두 번 눌러야 간다).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction GoHome { get; private set; }
        /// <summary>목장 창 바로 열기·닫기(기본 G). 마을 어디서나 걷지 않고 연다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Ranch { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Stage { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): Build가 Play마다 다시 만든다(Map과 같음)
        public static InputAction Cabin { get; private set; }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Pause { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Navigate { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Confirm { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction Cancel { get; private set; }
        /// <summary>옵션 화면 탭 넘기기 (Q / E).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction TabPrev { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static InputAction TabNext { get; private set; }

        /// <summary>옵션 화면에 보여 줄 키 바꾸기 칸 목록 (순서대로 보인다). 일시정지(Esc)는 잠김을 막으려고 바꿀 수 없게 뺐다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static readonly List<RebindSlot> RebindSlots = new List<RebindSlot>();

        /// <summary>키 이름이 바뀌면(키 변경, 되돌리기) 울린다. 받는 곳: 조작 안내 칸, 옵션 화면 조작 탭.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action BindingsChanged;

        // 행동별 안내용 키 이름. 매 프레임 문자열을 만들지 않게 키가 바뀔 때만 새로 만든다 (작업 규칙 1번).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<InputAction, string> labelCache = new Dictionary<InputAction, string>();

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static InputActionRebindingExtensions.RebindingOperation activeRebind;
        // 키 바꾸기 전에 놀이 입력이 켜져 있었는지. 옵션 화면(일시정지 중)에서 바꾸면 끝난 뒤에도 꺼진 채 둬야 한다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool gameplayWasEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (activeRebind != null) { activeRebind.Dispose(); activeRebind = null; }
            gameplayWasEnabled = false;
            if (Asset != null) { Asset.Disable(); UnityEngine.Object.Destroy(Asset); }
            Asset = null;
            RebindSlots.Clear();
            labelCache.Clear();
            BindingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Build();
            LoadOverrides(GameSettings.Data.KeyBindings);
            Asset.Enable();
        }

        /// <summary>이번 프레임에 이동 키를 새로 눌렀는지(WASD·방향키 모두). 매 프레임 불려도 할당하지 않는다.</summary>
        public static bool MoveStarted
        {
            get
            {
                if (Move == null) return false;
                var moveControls = Move.controls;
                for (int i = 0; i < moveControls.Count; i++)
                {
                    var c = moveControls[i] as UnityEngine.InputSystem.Controls.ButtonControl;
                    if (c != null && c.wasPressedThisFrame) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// 위·아래 이동 키를 하나씩 읽는다(비트 1 = 위, 2 = 아래). 노래 부르기처럼 누른 순간과 쪽이 중요한 놀이가 쓴다.
        /// 왜 Move 값을 쓰지 않나: W를 떼기 전에 S를 누르면 두 값이 서로 지워져 0이 되고, S를 누른 순간을 놓친다.
        /// </summary>
        public static void ReadUpDown(out int pressed, out int held)
        {
            pressed = held = 0;
            if (Move == null || !Move.enabled) return;
            var moveControls = Move.controls;
            for (int i = 0; i < moveControls.Count; i++)
            {
                var c = moveControls[i] as UnityEngine.InputSystem.Controls.ButtonControl;
                if (c == null) continue;
                int part = Move.GetBindingIndexForControl(c) % 5; // 묶음 하나가 머리 + 위·아래·왼쪽·오른쪽 다섯 칸
                if (part != 1 && part != 2) continue;
                if (c.wasPressedThisFrame) pressed |= part;
                if (c.isPressed) held |= part;
            }
        }

        /// <summary>위·아래 이동 키 이름(지금 설정된 키).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static string MoveUpLabel { get; private set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static string MoveDownLabel { get; private set; }

        private static void Build()
        {
            Asset = ScriptableObject.CreateInstance<InputActionAsset>();
            Asset.name = "GameInput";

            // ---- 놀이 (기획서 조작표) ----
            Gameplay = Asset.AddActionMap("Gameplay");

            Move = Gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            // 첫 번째 묶음(WASD)은 바꿀 수 있고, 두 번째 묶음(방향키)은 늘 같이 쓸 수 있게 둔다.
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            Sneak = Gameplay.AddAction("Sneak", InputActionType.Button, "<Keyboard>/leftShift");
            Play = new InputAction[4];
            for (int i = 0; i < 4; i++)
                Play[i] = Gameplay.AddAction("Play" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
            // 리듬 키 8개. 0~3은 처음부터(D F J K), 4~5는 악기 2단계(6키: S L), 6~7은 3단계(8키: A ;).
            // 번호 = 가락 토막(PhraseKind) 번호라 옛 키 설정이 그대로 맞는다. 화면에는 손가락 자리 순서(A S D F J K L ;)로 놓는다.
            // S·A는 이동 키와 같지만 달래기 동안에는 걷지 않고, 6·8키 악기로 달랠 때만 읽는다(PlayInput.RhythmPressedFor).
            Rhythm = new InputAction[RhythmKeyTotal];
            string[] rhythmKeys = { "d", "f", "j", "k", "s", "l", "a", "semicolon" };
            for (int i = 0; i < RhythmKeyTotal; i++)
                Rhythm[i] = Gameplay.AddAction("Rhythm" + (i + 1), InputActionType.Button, "<Keyboard>/" + rhythmKeys[i]);
            SwitchInstrument = Gameplay.AddAction("SwitchInstrument", InputActionType.Button, "<Keyboard>/q");
            Interact = Gameplay.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            Cheer = Gameplay.AddAction("Cheer", InputActionType.Button, "<Keyboard>/space");
            // R은 WASD에 손을 둔 채 닿고, 리듬 키(D F J K S L A ;)·Q·E와 겹치지 않는다.
            Instrument = Gameplay.AddAction("Instrument", InputActionType.Button, "<Keyboard>/r");
            // V(부름 가락 바꾸기, Voice)는 악기를 든 때만 읽는다. E는 재료 얻기라 겹치지 않는 자리로 골랐다.
            CallSong = Gameplay.AddAction("CallSong", InputActionType.Button, "<Keyboard>/v");
            // M(Map)은 리듬 키·이동 키·Q·E·R과 겹치지 않는다.
            Map = Gameplay.AddAction("Map", InputActionType.Button, "<Keyboard>/m");
            // C(동료 정보 창)도 WASD에 손을 둔 채 닿고, 리듬 키·Q·E·R·M과 겹치지 않는다.
            Party = Gameplay.AddAction("Party", InputActionType.Button, "<Keyboard>/c");
            Dex = Gameplay.AddAction("Dex", InputActionType.Button, "<Keyboard>/b");
            // N(이야기 수첩, Note)은 지도(M) 바로 옆이라 같이 외우기 쉽고, 리듬 키·이동 키와 겹치지 않는다.
            Journal = Gameplay.AddAction("Journal", InputActionType.Button, "<Keyboard>/n");
            Music = Gameplay.AddAction("Music", InputActionType.Button, "<Keyboard>/p");
            // H(마을로 돌아가기)는 일부러 다른 키와 떨어진 자리: 실수로 누르지 않게(나들이가 끝나는 행동).
            GoHome = Gameplay.AddAction("GoHome", InputActionType.Button, "<Keyboard>/h");
            // G(목장 바로 열기)는 WASD에 손을 둔 채 닿고, 리듬 키·이동 키와 위의 다른 키와 겹치지 않는다. 날마다 자주 누르는 키라 가까이 둔다.
            Ranch = Gameplay.AddAction("Ranch", InputActionType.Button, "<Keyboard>/g");
            // T(무대 바로 열기, sTage)는 G 바로 위, Z(오두막 바로 열기, 쿨쿨 zZ)는 왼손 아래: 둘 다 WASD에 손을 둔 채 닿고 다른 키와 겹치지 않는다.
            Stage = Gameplay.AddAction("Stage", InputActionType.Button, "<Keyboard>/t");
            Cabin = Gameplay.AddAction("Cabin", InputActionType.Button, "<Keyboard>/z");

            // ---- 메뉴 ----
            Ui = Asset.AddActionMap("UI");
            Pause = Ui.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            Navigate = Ui.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2");
            Navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Confirm = Ui.AddAction("Confirm", InputActionType.Button, "<Keyboard>/enter");
            Confirm.AddBinding("<Keyboard>/space");
            Confirm.AddBinding("<Keyboard>/numpadEnter");
            Cancel = Ui.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            Cancel.AddBinding("<Keyboard>/backspace");
            TabPrev = Ui.AddAction("TabPrev", InputActionType.Button, "<Keyboard>/q");
            TabPrev.AddBinding("<Keyboard>/pageUp");
            TabNext = Ui.AddAction("TabNext", InputActionType.Button, "<Keyboard>/e");
            TabNext.AddBinding("<Keyboard>/pageDown");

            // ---- 옵션에서 바꿀 수 있는 칸 ----
            // Move의 연결 번호: 0 = 첫 묶음 머리, 1~4 = 위·아래·왼쪽·오른쪽 (AddCompositeBinding 순서 그대로).
            RebindSlots.Add(new RebindSlot(Move, 1, "action.move_up"));
            RebindSlots.Add(new RebindSlot(Move, 2, "action.move_down"));
            RebindSlots.Add(new RebindSlot(Move, 3, "action.move_left"));
            RebindSlots.Add(new RebindSlot(Move, 4, "action.move_right"));
            RebindSlots.Add(new RebindSlot(Sneak, 0, "action.sneak"));
            for (int i = 0; i < 4; i++) RebindSlots.Add(new RebindSlot(Play[i], 0, "action.play" + (i + 1)));
            for (int i = 0; i < RhythmKeyTotal; i++) RebindSlots.Add(new RebindSlot(Rhythm[i], 0, "action.rhythm" + (i + 1)));
            RebindSlots.Add(new RebindSlot(SwitchInstrument, 0, "action.switch_instrument"));
            RebindSlots.Add(new RebindSlot(Interact, 0, "action.interact"));
            RebindSlots.Add(new RebindSlot(Cheer, 0, "action.cheer"));
            RebindSlots.Add(new RebindSlot(Instrument, 0, "action.instrument"));
            RebindSlots.Add(new RebindSlot(CallSong, 0, "action.call_song"));
            RebindSlots.Add(new RebindSlot(Map, 0, "action.map"));
            RebindSlots.Add(new RebindSlot(Party, 0, "action.party"));
            RebindSlots.Add(new RebindSlot(Dex, 0, "action.dex"));
            RebindSlots.Add(new RebindSlot(GoHome, 0, "action.go_home"));
            RebindSlots.Add(new RebindSlot(Ranch, 0, "action.ranch"));
            RebindSlots.Add(new RebindSlot(Stage, 0, "action.stage"));
            RebindSlots.Add(new RebindSlot(Cabin, 0, "action.cabin"));
            RebindSlots.Add(new RebindSlot(Journal, 0, "action.journal"));
            RebindSlots.Add(new RebindSlot(Music, 0, "action.music"));

            RefreshLabels();
        }

        /// <summary>
        /// 안내 글에 넣을 지금 키 이름 (작업 규칙 10번: 안내에는 지금 설정된 키 이름).
        /// 미리 만들어 둔 글자를 돌려주므로 매 프레임 불러도 메모리를 새로 쓰지 않는다.
        /// </summary>
        public static string KeyLabel(InputAction action)
        {
            string label;
            return action != null && labelCache.TryGetValue(action, out label) ? label : string.Empty;
        }

        /// <summary>연주 키 넷을 한 줄로 ("1 2 3 4").</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static string PlayKeysLabel { get; private set; }

        /// <summary>리듬 키 넷을 한 줄로 ("D F J K").</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static string RhythmKeysLabel { get; private set; }

        private static void RefreshLabels()
        {
            labelCache.Clear();
            foreach (var map in Asset.actionMaps)
            {
                foreach (var action in map.actions)
                {
                    if (action == Move)
                    {
                        // 이동은 묶음 네 칸을 이어서 보여 준다 ("WASD").
                        labelCache[action] = KeyNames.Short(Move.bindings[1].effectivePath) + KeyNames.Short(Move.bindings[3].effectivePath)
                            + KeyNames.Short(Move.bindings[2].effectivePath) + KeyNames.Short(Move.bindings[4].effectivePath);
                        continue;
                    }
                    labelCache[action] = action.bindings.Count > 0 ? KeyNames.Short(FirstPlainBinding(action).effectivePath) : string.Empty;
                }
            }
            MoveUpLabel = KeyNames.Short(Move.bindings[1].effectivePath);
            MoveDownLabel = KeyNames.Short(Move.bindings[2].effectivePath);
            PlayKeysLabel = KeyLabel(Play[0]) + " " + KeyLabel(Play[1]) + " " + KeyLabel(Play[2]) + " " + KeyLabel(Play[3]);
            RhythmKeysLabel = KeyLabel(Rhythm[0]) + " " + KeyLabel(Rhythm[1]) + " " + KeyLabel(Rhythm[2]) + " " + KeyLabel(Rhythm[3]);
        }

        private static InputBinding FirstPlainBinding(InputAction action)
        {
            for (int i = 0; i < action.bindings.Count; i++)
                if (!action.bindings[i].isComposite && !action.bindings[i].isPartOfComposite) return action.bindings[i];
            return action.bindings[0];
        }

        // ---------------- 키 바꾸기 ----------------

        public static bool IsRebinding { get { return activeRebind != null; } }

        /// <summary>
        /// 키 바꾸기를 시작한다. 다음에 누른 키가 새 키가 되고, Esc는 취소다.
        /// 다른 칸이 이미 그 키를 쓰면 두 칸의 키를 서로 바꾸고, 바꿀 수 없으면 원래 키로 둔다(KeyNames.PlanSwap).
        /// onDone(끝난 모양, 누른 키, 겹친 칸)으로 알려 준다. 겹친 칸이 없으면 null.
        /// </summary>
        public static void StartRebind(RebindSlot slot, Action<RebindEnd, string, RebindSlot> onDone)
        {
            if (activeRebind != null) return;
            string oldPath = slot.EffectivePath;
            gameplayWasEnabled = Gameplay.enabled;
            Gameplay.Disable(); // 바꾸는 동안 누른 키가 놀이 행동으로 새지 않게 끈다
            activeRebind = slot.Action.PerformInteractiveRebinding(slot.BindingIndex)
                .WithControlsHavingToMatchPath("<Keyboard>")
                // Esc는 빼지 않는다: 뺀 키는 아예 후보에서 사라져 취소(WithCancelingThrough)까지 막힐 수 있다. Esc는 취소로만 쓰인다.
                // "아무 키"(anyKey)도 WithControlsExcluding으로 빼지 않는다: 경로 앞부분이 같은 키("a")까지 빠지는 버그 보고가 있어서,
                // 대신 끝난 뒤 검사해 되돌린다 (OnComplete).
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f)
                .OnComplete(op =>
                {
                    string newPath = slot.EffectivePath;
                    RebindSlot other = null;
                    RebindEnd end;
                    // 묶음 키(anyKey)나 Windows 키(누르면 시작 메뉴가 뜬다)가 잡혔으면 원래 키로
                    if (newPath.EndsWith("/anyKey", StringComparison.OrdinalIgnoreCase) || newPath.EndsWith("Meta", StringComparison.OrdinalIgnoreCase))
                    {
                        slot.Action.ApplyBindingOverride(slot.BindingIndex, oldPath);
                        end = RebindEnd.Done;
                    }
                    else end = SwapIfConflict(slot, oldPath, newPath, out other);
                    FinishRebind();
                    if (onDone != null) onDone(end, newPath, other);
                })
                .OnCancel(op =>
                {
                    FinishRebind();
                    if (onDone != null) onDone(RebindEnd.Done, oldPath, null);
                })
                .Start();
        }

        private static RebindEnd SwapIfConflict(RebindSlot changed, string oldPath, string newPath, out RebindSlot other)
        {
            other = null;
            if (UseOf(changed.Action) == KeyUse.Other && KeyNames.IsArrow(newPath))
            {
                changed.Action.ApplyBindingOverride(changed.BindingIndex, oldPath);
                return RebindEnd.Arrow;
            }
            var paths = new List<string>(RebindSlots.Count);
            var uses = new List<KeyUse>(RebindSlots.Count);
            int changedIndex = -1;
            for (int i = 0; i < RebindSlots.Count; i++)
            {
                paths.Add(RebindSlots[i] == changed ? oldPath : RebindSlots[i].EffectivePath);
                uses.Add(UseOf(RebindSlots[i].Action));
                if (RebindSlots[i] == changed) changedIndex = i;
            }
            var swaps = new List<int>();
            int blocked = KeyNames.PlanSwap(paths, uses, changedIndex, newPath, swaps);
            if (blocked >= 0)
            {
                changed.Action.ApplyBindingOverride(changed.BindingIndex, oldPath);
                other = RebindSlots[blocked];
                return RebindEnd.Blocked;
            }
            if (swaps.Count == 0) return RebindEnd.Done;
            foreach (int i in swaps) RebindSlots[i].Action.ApplyBindingOverride(RebindSlots[i].BindingIndex, oldPath);
            other = RebindSlots[swaps[0]];
            return RebindEnd.Swapped;
        }

        private static KeyUse UseOf(InputAction action)
        {
            return action == Move ? KeyUse.Walk : Array.IndexOf(Rhythm, action) >= 0 ? KeyUse.Notes : KeyUse.Other;
        }

        private static void FinishRebind()
        {
            if (activeRebind != null) { activeRebind.Dispose(); activeRebind = null; }
            if (gameplayWasEnabled) Gameplay.Enable();
            SaveOverrides();
        }

        /// <summary>모든 키를 기본값으로 되돌린다.</summary>
        public static void ResetAllBindings()
        {
            Asset.RemoveAllBindingOverrides();
            SaveOverrides();
        }

        private static void LoadOverrides(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try { Asset.LoadBindingOverridesFromJson(json); }
            catch (Exception e)
            {
                // 망가진 키 설정 때문에 게임이 안 켜지면 안 되므로 기본 키로 시작한다.
                Debug.LogWarning("[Input] 저장된 키 설정을 읽지 못해 기본 키로 시작해요: " + e.Message);
                Asset.RemoveAllBindingOverrides();
            }
            RefreshLabels();
        }

        private static void SaveOverrides()
        {
            RefreshLabels();
            GameSettings.Data.KeyBindings = Asset.SaveBindingOverridesAsJson();
            GameSettings.Commit();
            if (BindingsChanged != null) BindingsChanged();
        }
    }
}
