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
            // 줄이지 않으면 "PRINTSCREEN"처럼 키 판 밖으로 삐져나온다
            { "pageup", "PgUp" }, { "pagedown", "PgDn" }, { "insert", "Ins" }, { "delete", "Del" }, { "home", "Home" }, { "end", "End" },
            { "printscreen", "PrtSc" }, { "scrolllock", "ScrLk" }, { "numlock", "NumLk" }, { "pause", "Pause" }, { "contextmenu", "Menu" },
            { "leftmeta", "Win" }, { "rightmeta", "Win" },
            { "numpadplus", "Num+" }, { "numpadminus", "Num-" }, { "numpadmultiply", "Num*" }, { "numpaddivide", "Num/" }, { "numpadperiod", "Num." }, { "numpadequals", "Num=" },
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

        /// <summary>Windows가 먼저 가져가는 키: Windows 키(시작 메뉴)와 Alt(Alt+Tab, 창 메뉴). 키를 기다리는 중 Alt+Tab을 하면 Alt가 새 키로 잡히던 것을 막는다.</summary>
        public static bool IsSystemKey(string path)
        {
            return path.EndsWith("Meta", System.StringComparison.OrdinalIgnoreCase) || path.EndsWith("Alt", System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>방향키는 걷기에 늘 같이 쓰인다(바꿀 수 없음). 걷기와 나눠 쓸 수 없는 행동에 주면 걸을 때마다 그 행동이 된다.</summary>
        public static bool IsArrow(string path)
        {
            string name = Short(path);
            return name == "↑" || name == "↓" || name == "←" || name == "→";
        }

        /// <summary>
        /// 칸 changing의 키를 newPath로 바꿀 때 옛 키(paths[changing])를 받아야 하는 칸들을 swaps에 담는다. paths는 바꾸기 전 키다.
        /// 돌려주는 값: 서로 바꿔도 되면 -1, 옛 키를 받을 칸이 또 다른 칸과 겹치면 그 받을 칸 번호(이때는 아무것도 바꾸지 않아야 한다).
        /// 왜: 걷기 D와 노트 D처럼 한 키를 두 칸이 나눠 쓴다. 한 칸만 보고 바꾸면 노트 D를 E로 바꿨을 때 "살피기"가 D가 되어
        /// 오른쪽으로 걸을 때마다 살피기가 되고, "살피기"를 D로 바꾸면 노트 D가 그대로 남아 한 키가 두 일을 했다(12-27 옵션 점검).
        /// </summary>
        public static int PlanSwap(IList<string> paths, IList<KeyUse> uses, int changing, string newPath, List<int> swaps)
        {
            swaps.Clear();
            string oldPath = paths[changing];
            if (Same(oldPath, newPath)) return -1;
            for (int i = 0; i < paths.Count; i++)
                if (i != changing && Same(paths[i], newPath) && !CanShareKey(uses[i], uses[changing])) swaps.Add(i);
            foreach (int taker in swaps)
            {
                if (uses[taker] == KeyUse.Other && IsArrow(oldPath)) return taker;
                for (int j = 0; j < paths.Count; j++)
                    if (j != changing && j != taker && Same(paths[j], oldPath) && !CanShareKey(uses[j], uses[taker])) return taker;
            }
            return -1;
        }

        private static bool Same(string a, string b) { return string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase); }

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
