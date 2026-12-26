// 역할: 입력 경로("<Keyboard>/leftShift")를 안내 글·키 그림 칸에 넣을 짧은 이름("Shift")으로 바꾸고,
//       키를 바꿀 때 이미 다른 행동이 쓰는 키인지 찾는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 GameInput이 부른다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>키를 언제 쓰는지. 걷기와 노트 치기는 같은 키를 나눠 쓴다.</summary>
    public enum KeyUse { Other = 0, Walk = 1, Notes = 2 }

    public static class KeyNames
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static readonly Dictionary<string, string> special = new Dictionary<string, string>
        {
            { "leftshift", "Shift" }, { "rightshift", "Shift" }, { "shift", "Shift" },
            { "leftctrl", "Ctrl" }, { "rightctrl", "Ctrl" }, { "ctrl", "Ctrl" },
            { "leftalt", "Alt" }, { "rightalt", "Alt" }, { "alt", "Alt" },
            { "space", "Space" }, { "enter", "Enter" }, { "numpadenter", "Enter" }, { "escape", "Esc" },
            { "tab", "Tab" }, { "backspace", "Back" }, { "capslock", "Caps" },
            { "uparrow", "↑" }, { "downarrow", "↓" }, { "leftarrow", "←" }, { "rightarrow", "→" },
            { "backquote", "`" }, { "quote", "'" }, { "semicolon", ";" }, { "comma", "," }, { "period", "." },
            { "slash", "/" }, { "backslash", "\\" }, { "leftbracket", "[" }, { "rightbracket", "]" },
            { "minus", "-" }, { "equals", "=" },
            { "leftbutton", "LMB" }, { "rightbutton", "RMB" }, { "middlebutton", "MMB" },
        };

        /// <summary>
        /// "&lt;Keyboard&gt;/e" -> "E", "&lt;Keyboard&gt;/leftShift" -> "Shift", "&lt;Keyboard&gt;/1" -> "1", "&lt;Keyboard&gt;/f5" -> "F5".
        /// 모르는 경로면 마지막 조각을 그대로 쓴다. 키 그림 칸이 좁아 짧게 쓴다.
        /// </summary>
        public static string Short(string controlPath)
        {
            if (string.IsNullOrEmpty(controlPath)) return string.Empty;
            int slash = controlPath.LastIndexOf('/');
            string last = slash >= 0 ? controlPath.Substring(slash + 1) : controlPath;
            string lower = last.ToLowerInvariant();
            string name;
            if (special.TryGetValue(lower, out name)) return name;
            if (lower.StartsWith("numpad") && lower.Length > 6) return "Num" + Short(lower.Substring(6));
            if (lower.StartsWith("digit") && lower.Length > 5) return lower.Substring(5);
            return lower.ToUpperInvariant();
        }

        /// <summary>
        /// 처음부터 같은 키를 나눠 쓰는 두 묶음인지. 걷기(WASD)와 노트 치기(A S D …)는 동시에 하지 않아 기본 키부터 겹친다.
        /// 이걸 겹침으로 보면 노트 키를 S로 바꿨을 때 "아래로 걷기"가 엉뚱한 키로 바뀐다.
        /// </summary>
        public static bool CanShareKey(KeyUse a, KeyUse b)
        {
            return (a == KeyUse.Walk && b == KeyUse.Notes) || (a == KeyUse.Notes && b == KeyUse.Walk);
        }

        /// <summary>FindConflict와 같지만, 같은 키를 나눠 써도 되는 묶음(CanShareKey)의 칸은 겹침으로 보지 않는다. uses는 paths와 같은 순서다.</summary>
        public static int FindConflict(IList<string> paths, IList<KeyUse> uses, int changing, string newPath)
        {
            if (string.IsNullOrEmpty(newPath)) return -1;
            for (int i = 0; i < paths.Count; i++)
            {
                if (i == changing || CanShareKey(uses[i], uses[changing])) continue;
                if (string.Equals(paths[i], newPath, System.StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        /// <summary>
        /// 키를 바꿀 때, 새 키를 이미 쓰는 다른 칸 번호를 찾는다. 없으면 -1.
        /// paths는 바꿀 수 있는 칸들의 지금 키, changing은 바꾸는 칸 번호.
        /// 찾으면 두 칸의 키를 서로 바꿔서 한 키가 두 행동을 하지 않게 한다 (옵션 화면이 안내 글을 띄운다).
        /// </summary>
        public static int FindConflict(IList<string> paths, int changing, string newPath)
        {
            if (string.IsNullOrEmpty(newPath)) return -1;
            for (int i = 0; i < paths.Count; i++)
            {
                if (i == changing) continue;
                if (string.Equals(paths[i], newPath, System.StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }
    }
}
