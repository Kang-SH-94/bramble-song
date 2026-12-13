// 역할: 핵심 놀이 화면이 읽는 입력 한곳. 지금은 키보드를 직접 읽는다.
// 붙이는 곳: 없음 (정적 도구). UI·옵션 스레드의 GameInput(키 변경)이 들어오면 이 파일 안만 바꾸면 된다.
// 매 프레임 호출되므로 메모리 할당을 하지 않는다 (작업 규칙 1번).
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrambleSong
{
    public static class PlayInput
    {
        public static Vector2 Move
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = 0, y = 0;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1;
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1 ? v.normalized : v;
            }
        }

        public static bool Sneak
        {
            get { var k = Keyboard.current; return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed); }
        }

        /// <summary>이번 프레임에 누른 연주 키(0 도, 1 레, 2 미, 3 솔). 없으면 -1.</summary>
        public static int NotePressed
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return -1;
                if (k.digit1Key.wasPressedThisFrame) return 0;
                if (k.digit2Key.wasPressedThisFrame) return 1;
                if (k.digit3Key.wasPressedThisFrame) return 2;
                if (k.digit4Key.wasPressedThisFrame) return 3;
                return -1;
            }
        }

        public static bool Interact { get { var k = Keyboard.current; return k != null && k.eKey.wasPressedThisFrame; } }
        public static bool Cheer { get { var k = Keyboard.current; return k != null && k.spaceKey.wasPressedThisFrame; } }
        public static bool Confirm { get { var k = Keyboard.current; return k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame); } }
        public static bool Back { get { var k = Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; } }

        /// <summary>안내 글에 넣을 키 이름(지금 설정된 키). 키 변경이 들어오면 여기서 바꾼다.</summary>
        public static string KeyName(string action)
        {
            switch (action)
            {
                case "Interact": return "E";
                case "Sneak": return "Shift";
                case "Cheer": return "Space";
                case "Play": return "1 2 3 4";
                default: return action;
            }
        }
    }
}
