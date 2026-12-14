// 역할: 핵심 놀이 화면이 읽는 입력 한곳. 키를 직접 읽지 않고 GameInput(옵션에서 바꿀 수 있는 행동)을 읽는다.
// 붙이는 곳: 없음 (정적 도구). 행동 정의와 키 변경은 Scripts/Input/GameInput.cs.
// 매 프레임 호출되므로 메모리 할당을 하지 않는다 (작업 규칙 1번).
using BrambleSong.Controls;
using UnityEngine;

namespace BrambleSong
{
    public static class PlayInput
    {
        public static Vector2 Move
        {
            get
            {
                var v = GameInput.Move.ReadValue<Vector2>();
                return v.sqrMagnitude > 1 ? v.normalized : v;
            }
        }

        public static bool Sneak { get { return GameInput.Sneak.IsPressed(); } }

        /// <summary>이번 프레임에 누른 연주 키(0 도, 1 레, 2 미, 3 솔). 없으면 -1.</summary>
        public static int NotePressed
        {
            get
            {
                for (int i = 0; i < 4; i++)
                    if (GameInput.Play[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        /// <summary>이번 프레임에 누른 리듬 키(달래기 전용, 기본 D F J K = 0 도 ~ 3 솔). 없으면 -1.</summary>
        public static int RhythmPressed
        {
            get
            {
                for (int i = 0; i < 4; i++)
                    if (GameInput.Rhythm[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        public static bool SwitchInstrument { get { return GameInput.SwitchInstrument.WasPressedThisFrame(); } }
        public static bool Interact { get { return GameInput.Interact.WasPressedThisFrame(); } }
        public static bool Cheer { get { return GameInput.Cheer.WasPressedThisFrame(); } }
        public static bool Confirm { get { return GameInput.Confirm.WasPressedThisFrame(); } }
        public static bool Back { get { return GameInput.Cancel.WasPressedThisFrame(); } }

        /// <summary>안내 글에 넣을 키 이름(지금 설정된 키). 미리 만든 글자라 매 프레임 불러도 된다.</summary>
        public static string KeyName(string action)
        {
            switch (action)
            {
                case "Interact": return GameInput.KeyLabel(GameInput.Interact);
                case "Sneak": return GameInput.KeyLabel(GameInput.Sneak);
                case "Cheer": return GameInput.KeyLabel(GameInput.Cheer);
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
