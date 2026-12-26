// 역할: 핵심 놀이 화면이 읽는 입력 한곳. 키를 직접 읽지 않고 GameInput(옵션에서 바꿀 수 있는 행동)을 읽는다.
// 붙이는 곳: 없음 (정적 도구). 행동 정의와 키 변경은 Scripts/Input/GameInput.cs.
// 매 프레임 호출되므로 메모리 할당을 하지 않는다 (작업 규칙 1번).
using BrambleSong.Controls;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    /// <summary>마우스로 누를 수 있는 행동. 키 안내 칸(Hud.KeyCap)이나 고르기 칸을 누르면 이 행동을 한 번 누른 것으로 친다.</summary>
    public enum ClickAction
    {
        None = 0,
        Interact = 1,
        Back = 2,
        SwitchInstrument = 3,
        Cheer = 4,
        Instrument = 5,
        Map = 6,
        Party = 7,
        GoHome = 8,
        Journal = 9,
        Music = 14,
        /// <summary>숨은 라비 부르기(누르고 있는 동안). 마우스 단추를 뗄 때까지 이어진다(PlayInput.CallHeld).</summary>
        Call = 15,
        CallSong = 16,
        Dex = 17,
        Ranch = 18,
        Stage = 19,
        Cabin = 28,
        Note0 = 10, Note1 = 11, Note2 = 12, Note3 = 13,
        // 달래기 키 칸을 마우스로 누름(리듬 키 0~7).
        Rhythm0 = 20, Rhythm1 = 21, Rhythm2 = 22, Rhythm3 = 23, Rhythm4 = 24, Rhythm5 = 25, Rhythm6 = 26, Rhythm7 = 27,
    }

    public static class PlayInput
    {
        // 마우스 클릭은 OnGUI(프레임 끝)에서 들어오고, 화면은 Update(다음 프레임 앞)에서 입력을 읽는다.
        // 그래서 "다음 프레임에 이 행동이 눌렸다"로 적어 두고 그 프레임에만 참이 되게 한다(키보드 입력과 같은 길로 처리).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static ClickAction clicked;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int clickedFrame = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool mouseCalling;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            clicked = ClickAction.None;
            clickedFrame = -1;
            mouseCalling = false;
        }

        /// <summary>마우스로 행동을 눌렀다(OnGUI에서 부른다). 다음 프레임의 Update가 키를 누른 것처럼 읽는다.</summary>
        public static void Click(ClickAction action)
        {
            clicked = action;
            clickedFrame = Time.frameCount + 1;
            if (action == ClickAction.Call) mouseCalling = true;
            PlayJournal.Write("클릭", action.ToString()); // 플레이 일지(출시 빌드에서는 이 줄이 빠진다)
        }

        private static bool Clicked(ClickAction action)
        {
            return clicked == action && Time.frameCount == clickedFrame;
        }

        public static Vector2 Move
        {
            get
            {
                var v = GameInput.Move.ReadValue<Vector2>();
                return v.sqrMagnitude > 1 ? v.normalized : v;
            }
        }

        public static bool Sneak { get { return GameInput.Sneak.IsPressed(); } }

        /// <summary>이번 프레임에 이동 키를 새로 눌렀는지. 악기를 든 채 걷기 시작하면 악기를 넣는 데 쓴다. 할당하지 않는다.</summary>
        public static bool MoveStarted { get { return GameInput.MoveStarted; } }

        /// <summary>이번 프레임에 누른 연주 키(0 도, 1 레, 2 미, 3 솔). 없으면 -1.</summary>
        public static int NotePressed
        {
            get
            {
                for (int i = 0; i < 4; i++)
                    if (GameInput.Play[i].WasPressedThisFrame() || Clicked(ClickAction.Note0 + i)) return i;
                return -1;
            }
        }

        /// <summary>
        /// 리듬 키 앞 keyCount개(악기 키 수 4·6·8) 중 이번 프레임에 누른 키 번호. 키 칸을 마우스로 눌러도 된다. 없으면 -1.
        /// 6·8키에서만 S·A 같은 이동 키 자리를 읽는다(달래기 밖에서는 늘 4키로 부른다).
        /// </summary>
        public static int RhythmPressedFor(int keyCount)
        {
            var keys = GameInput.Rhythm;
            int n = keys == null ? 0 : System.Math.Min(keyCount, keys.Length);
            for (int i = 0; i < n; i++)
                if (keys[i].WasPressedThisFrame() || Clicked(ClickAction.Rhythm0 + i)) return i;
            return -1;
        }

        /// <summary>
        /// 리듬 키 앞 keyCount개 중 이번 프레임에 뗀 키 번호(길게 누르는 몸짓용). 없으면 -1.
        /// 마우스로 누른 키 칸은 뗌을 알 수 없어 끝까지 이은 것으로 본다(마우스로도 할 수 있게).
        /// </summary>
        public static int RhythmReleasedFor(int keyCount)
        {
            var keys = GameInput.Rhythm;
            int n = keys == null ? 0 : System.Math.Min(keyCount, keys.Length);
            for (int i = 0; i < n; i++)
                if (keys[i].WasReleasedThisFrame()) return i;
            return -1;
        }

        /// <summary>
        /// 리듬 키 앞 keyCount개 중 이번 프레임에 누른 키 모두를 비트로(1 &lt;&lt; 키 번호). 없으면 0.
        /// 왜: RhythmPressedFor는 한 프레임에 키 하나만 돌려준다. 공연의 동시 노트(화음)를 같은 프레임에 함께 누르면
        ///     둘째 키가 사라져 놓침이 됐다. 빽빽한 곡·낮은 프레임(30)일수록 잦다. 공연·달래기·노래 테스트가 이 함수로 모든 키를 판정한다(RhythmKeyMask로 하나씩 꺼냄).
        /// </summary>
        public static int RhythmPressedMask(int keyCount)
        {
            var keys = GameInput.Rhythm;
            int n = keys == null ? 0 : System.Math.Min(keyCount, keys.Length);
            int mask = 0;
            for (int i = 0; i < n; i++)
                if (keys[i].WasPressedThisFrame() || Clicked(ClickAction.Rhythm0 + i)) mask |= 1 << i;
            return mask;
        }

        /// <summary>리듬 키 앞 keyCount개 중 이번 프레임에 뗀 키 모두를 비트로. 없으면 0(홀드 여러 개를 같은 프레임에 떼도 다 센다).</summary>
        public static int RhythmReleasedMask(int keyCount)
        {
            var keys = GameInput.Rhythm;
            int n = keys == null ? 0 : System.Math.Min(keyCount, keys.Length);
            int mask = 0;
            for (int i = 0; i < n; i++)
                if (keys[i].WasReleasedThisFrame()) mask |= 1 << i;
            return mask;
        }

        public static bool SwitchInstrument { get { return GameInput.SwitchInstrument.WasPressedThisFrame() || Clicked(ClickAction.SwitchInstrument); } }
        public static bool Interact { get { return GameInput.Interact.WasPressedThisFrame() || Clicked(ClickAction.Interact); } }
        /// <summary>부름 가락 바꾸기.</summary>
        public static bool CallSong { get { return GameInput.CallSong.WasPressedThisFrame() || Clicked(ClickAction.CallSong); } }

        /// <summary>
        /// 부름 키를 누르고 있는지. 응원과 같은 키(기본 스페이스)를 쓴다: 응원은 사나운 라비가 덤빌 때만 쓰여 겹치지 않는다.
        /// 화면의 부름 칸을 마우스로 누르고 있어도 된다. 창이 포커스를 잃으면 놓은 것으로 친다.
        /// </summary>
        public static bool CallHeld
        {
            get
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouseCalling && (mouse == null || !mouse.leftButton.isPressed || !Application.isFocused)) mouseCalling = false;
                return mouseCalling || GameInput.Cheer.IsPressed();
            }
        }

        /// <summary>부름 키를 이번 프레임에 새로 눌렀는지(한 번 눌러 켜고 끄기에서 쓴다).</summary>
        public static bool CallPressed { get { return GameInput.Cheer.WasPressedThisFrame() || Clicked(ClickAction.Call); } }

        public static bool Cheer { get { return GameInput.Cheer.WasPressedThisFrame() || Clicked(ClickAction.Cheer); } }
        /// <summary>악기 꺼내기·넣기(기본 R).</summary>
        public static bool Instrument { get { return GameInput.Instrument.WasPressedThisFrame() || Clicked(ClickAction.Instrument); } }
        /// <summary>지도 열기·닫기(기본 M). 키 안내 칸을 눌러도 된다.</summary>
        public static bool Map { get { return (GameInput.Map != null && GameInput.Map.WasPressedThisFrame()) || Clicked(ClickAction.Map); } }
        public static bool GoHome { get { return (GameInput.GoHome != null && GameInput.GoHome.WasPressedThisFrame()) || Clicked(ClickAction.GoHome); } }
        /// <summary>목장 창 바로 열기·닫기(기본 G). 마을에서만 읽는다.</summary>
        public static bool Ranch { get { return (GameInput.Ranch != null && GameInput.Ranch.WasPressedThisFrame()) || Clicked(ClickAction.Ranch); } }
        /// <summary>무대 창 바로 열기·닫기(기본 T). 마을에서만 읽는다.</summary>
        public static bool Stage { get { return (GameInput.Stage != null && GameInput.Stage.WasPressedThisFrame()) || Clicked(ClickAction.Stage); } }
        /// <summary>오두막 창 바로 열기·닫기(기본 Z). 마을에서만 읽는다.</summary>
        public static bool Cabin { get { return (GameInput.Cabin != null && GameInput.Cabin.WasPressedThisFrame()) || Clicked(ClickAction.Cabin); } }
        /// <summary>도감 열기·닫기(기본 B). 마을·지도·서식지에서 같은 키.</summary>
        public static bool Dex { get { return (GameInput.Dex != null && GameInput.Dex.WasPressedThisFrame()) || Clicked(ClickAction.Dex); } }
        public static bool Party { get { return (GameInput.Party != null && GameInput.Party.WasPressedThisFrame()) || Clicked(ClickAction.Party); } }
        /// <summary>이야기 수첩 열기·닫기(기본 N). 키 안내 칸이나 화면 구석의 이야기 칸을 눌러도 된다.</summary>
        public static bool Music { get { return (GameInput.Music != null && GameInput.Music.WasPressedThisFrame()) || Clicked(ClickAction.Music); } }
        public static bool Journal { get { return (GameInput.Journal != null && GameInput.Journal.WasPressedThisFrame()) || Clicked(ClickAction.Journal); } }
        public static bool Confirm { get { return GameInput.Confirm.WasPressedThisFrame(); } }
        public static bool Back { get { return GameInput.Cancel.WasPressedThisFrame() || Clicked(ClickAction.Back); } }

        /// <summary>안내 글에 넣을 키 이름(지금 설정된 키). 미리 만든 글자라 매 프레임 불러도 된다.</summary>
        public static string KeyName(string action)
        {
            switch (action)
            {
                case "Interact": return GameInput.KeyLabel(GameInput.Interact);
                case "Sneak": return GameInput.KeyLabel(GameInput.Sneak);
                case "CallSong": return GameInput.KeyLabel(GameInput.CallSong);
                case "Cheer": return GameInput.KeyLabel(GameInput.Cheer);
                case "Instrument": return GameInput.KeyLabel(GameInput.Instrument);
                case "Map": return GameInput.KeyLabel(GameInput.Map);
                case "Dex": return GameInput.KeyLabel(GameInput.Dex);
                case "Party": return GameInput.KeyLabel(GameInput.Party);
                case "Music": return GameInput.KeyLabel(GameInput.Music);
                case "Journal": return GameInput.KeyLabel(GameInput.Journal);
                case "GoHome": return GameInput.KeyLabel(GameInput.GoHome);
                case "Ranch": return GameInput.KeyLabel(GameInput.Ranch);
                case "Stage": return GameInput.KeyLabel(GameInput.Stage);
                case "Cabin": return GameInput.KeyLabel(GameInput.Cabin);
                case "SwitchInstrument": return GameInput.KeyLabel(GameInput.SwitchInstrument);
                case "Move": return GameInput.KeyLabel(GameInput.Move);
                case "Pause": return GameInput.KeyLabel(GameInput.Pause);
                case "Play": return GameInput.PlayKeysLabel;
                case "Rhythm": return GameInput.RhythmKeysLabel;
                default: return action;
            }
        }
    }
}
