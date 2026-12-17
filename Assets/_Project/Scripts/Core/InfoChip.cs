// 역할: 상단 정보 줄의 작은 칸(아이콘 + [흐린 이름] + 값)을 그린다. 마을 위 줄(날짜·멜·재료)과 서식지 왼쪽 위 칸(시간·날씨·동료)이 같이 쓴다.
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다.
// 왜 한곳에: 정보 칸 모양(칸 바탕·테·아이콘 자리·글 간격)이 화면마다 달라지지 않게 한다(사용자 요청: 숫자만 나열하지 말고 칸을 나눠 아이콘과 함께).
using UnityEngine;

namespace BrambleSong
{
    public static class InfoChip
    {
        /// <summary>칸 높이(설계 픽셀). 12px 글꼴 한 줄(16) + 위아래 1씩.</summary>
        public const float Height = 18f;
        /// <summary>그림 아이콘 크기(설계 픽셀). 24×24 두 배 그림이 12픽셀로 꼭 맞는다.</summary>
        public const float IconSize = 12f;
        /// <summary>칸과 칸 사이(설계 픽셀).</summary>
        public const float Gap = 3f;
        private const float PadLeft = 4f, IconTextGap = 4f, PadRight = 6f, NameValueGap = 4f;

        /// <summary>칸 너비(화면 픽셀). name이 비면 이름 없이 아이콘 + 값만.</summary>
        public static float Width(string name, string value, GUIStyle style, float s)
        {
            float w = (PadLeft + IconSize + IconTextGap + PadRight) * s + Hud.TextWidth(value, style);
            if (!string.IsNullOrEmpty(name)) w += Hud.TextWidth(name, style) + NameValueGap * s;
            return Mathf.Ceil(w);
        }

        /// <summary>그림(스프라이트) 아이콘 칸. 다음 칸의 x(화면 픽셀)를 돌려준다.</summary>
        public static float Draw(float x, float y, float s, Sprite icon, string name, string value, Color valueColor, GUIStyle style)
        {
            var r = new Rect(x, y, Width(name, value, style, s), Height * s);
            UiSkin.Section(r, s, null, null);
            if (icon != null) DrawSprite(new Rect(r.x + PadLeft * s, r.y + (Height - IconSize) / 2 * s, IconSize * s, IconSize * s), icon);
            DrawTexts(r, s, name, value, valueColor, style);
            return r.xMax + Gap * s;
        }

        /// <summary>8×8 픽셀 아이콘(UiIcon) 칸. 그림 아이콘이 없는 항목(날씨·동료)용.</summary>
        public static float Draw(float x, float y, float s, UiIcon icon, Color iconColor, string value, Color valueColor, GUIStyle style)
        {
            var r = new Rect(x, y, Width(null, value, style, s), Height * s);
            UiSkin.Section(r, s, null, null);
            // 8×8 아이콘을 12칸 자리 가운데에 둔다(그림 아이콘 칸과 글 시작이 같게).
            UiSkin.Icon(new Rect(r.x + (PadLeft + 2) * s, r.y + (Height - 8) / 2 * s, 8 * s, 8 * s), icon, iconColor);
            DrawTexts(r, s, null, value, valueColor, style);
            return r.xMax + Gap * s;
        }

        private static void DrawTexts(Rect r, float s, string name, string value, Color valueColor, GUIStyle style)
        {
            float tx = r.x + (PadLeft + IconSize + IconTextGap) * s;
            if (!string.IsNullOrEmpty(name))
            {
                float nw = Hud.TextWidth(name, style);
                UiSkin.Label(new Rect(tx, r.y, nw + 1, r.height), name, style, UiSkin.Dim);
                tx += nw + NameValueGap * s;
            }
            UiSkin.Label(new Rect(tx, r.y, r.xMax - tx, r.height), value, style, valueColor);
        }

        private static void DrawSprite(Rect box, Sprite sp)
        {
            if (Event.current.type != EventType.Repaint || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, box.width, box.height); // 1배·2배 그림이 같은 크기로
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.center.y - h / 2), w, h);
            var tex = sp.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv);
        }
    }
}
