// 역할: 마을 창의 공용 그리기 도구(버튼, 값·재료 줄, 알림 띄우기).
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 스타일은 한 번 만들고 다시 쓴다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillageGui
    {
        public static readonly Color Ink = new Color(0.95f, 0.92f, 0.84f);
        public static readonly Color Dim = new Color(0.7f, 0.68f, 0.6f);
        /// <summary>모자란 값: 형광 빨강 대신 눈이 편한 흙빛 주황 (작업 규칙 10번).</summary>
        public static readonly Color Short = new Color(0.9f, 0.55f, 0.4f);
        public static readonly Color Good = new Color(0.62f, 0.82f, 0.55f);

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static GUIStyle button;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int buttonSize;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D buttonTex, buttonHoverTex, buttonOnTex;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            button = null;
            buttonSize = 0;
            buttonTex = buttonHoverTex = buttonOnTex = null;
        }

        public static float S { get { return Hud.UiScale; } }

        /// <summary>버튼. enabled가 false면 흐리게 그리고 눌리지 않는다. 눌리면 true.</summary>
        public static bool Button(Rect r, string label, bool enabled = true, bool selected = false)
        {
            var st = ButtonStyle();
            bool old = GUI.enabled;
            GUI.enabled = enabled;
            var bg = st.normal.background;
            if (selected) st.normal.background = buttonOnTex;
            bool pressed = GUI.Button(r, label, st);
            st.normal.background = bg;
            GUI.enabled = old;
            return pressed && enabled;
        }

        public static void Label(Rect r, string text, int size = 11, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, Color? color = null)
        {
            var st = Hud.Style(size, anchor, bold);
            var c = st.normal.textColor;
            if (color.HasValue) st.normal.textColor = color.Value;
            GUI.Label(r, text, st);
            st.normal.textColor = c;
        }

        /// <summary>값 한 줄: "냥 52/30  나무 4/6  돌 1/2" (가진 것/필요한 것). 모자란 것은 주황으로.</summary>
        public static void CostLine(Rect r, SaveData save, BuildCost cost)
        {
            float x = r.x;
            float s = S;
            x = Piece(x, r, Format2(VillageText.Get("village.coins", "냥"), cost.Coins, save.Coins), save.Coins >= cost.Coins);
            foreach (var m in cost.Materials)
            {
                int have = save.MaterialCount(m.Kind);
                x = Piece(x + 8 * s, r, Format2(VillageText.MaterialName(m.Kind), m.Amount, have), have >= m.Amount);
            }
        }

        private static string Format2(string name, int need, int have)
        {
            return name + " " + have + "/" + need;
        }

        private static float Piece(float x, Rect r, string text, bool enough)
        {
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            float w = st.CalcSize(new GUIContent(text)).x;
            Label(new Rect(x, r.y, w + 2, r.height), text, 11, TextAnchor.MiddleLeft, false, enough ? Ink : Short);
            return x + w;
        }

        private static GUIStyle ButtonStyle()
        {
            int size = Mathf.RoundToInt(11 * S);
            if (button != null && buttonSize == size) return button;
            buttonSize = size;
            if (buttonTex == null)
            {
                buttonTex = Solid(new Color(0.24f, 0.32f, 0.24f));
                buttonHoverTex = Solid(new Color(0.32f, 0.42f, 0.3f));
                buttonOnTex = Solid(new Color(0.46f, 0.4f, 0.24f));
            }
            var baseStyle = Hud.Style(11, TextAnchor.MiddleCenter);
            button = new GUIStyle(GUI.skin.button)
            {
                font = baseStyle.font,
                fontSize = size,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
            };
            button.normal.background = buttonTex;
            button.hover.background = buttonHoverTex;
            button.active.background = buttonOnTex;
            button.normal.textColor = Ink;
            button.hover.textColor = Ink;
            button.active.textColor = Ink;
            return button;
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
