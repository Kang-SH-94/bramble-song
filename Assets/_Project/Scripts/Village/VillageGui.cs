// 역할: 마을 창의 공용 그리기 도구(나무 틀, 카드, 버튼, 아이콘, 값 칩, 글).
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 스타일과 단색 그림은 한 번 만들고 다시 쓴다.
// 모양 기준(시안 /mnt/project-files/village/ui/): Stardew Valley 상점처럼 줄마다 그림·이름·값 칸,
// Moonlighter 제작 창처럼 재료 아이콘 + "가진 수/필요한 수". 모든 칸은 논리 픽셀 × 화면 배율(S)로 잡는다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillageGui
    {
        // ---------- 색 (눈이 편한 흙·나무 빛. 형광·고대비 없이, 작업 규칙 10번) ----------
        public static readonly Color Ink = new Color(0.95f, 0.92f, 0.84f);
        public static readonly Color Dim = new Color(0.69f, 0.65f, 0.55f);
        /// <summary>모자란 값: 형광 빨강 대신 눈이 편한 흙빛 주황.</summary>
        public static readonly Color Short = new Color(0.9f, 0.55f, 0.4f);
        public static readonly Color Good = new Color(0.62f, 0.82f, 0.55f);
        public static readonly Color Gold = new Color(0.98f, 0.86f, 0.55f);

        private static readonly Color FrameOut = new Color32(24, 18, 12, 255);
        private static readonly Color FrameBorder = new Color32(186, 156, 104, 255);
        private static readonly Color PanelFill = new Color32(48, 38, 28, 255);
        public static readonly Color Paper = new Color32(62, 50, 37, 255);
        private static readonly Color CardFill = new Color32(76, 62, 45, 255);
        private static readonly Color CardPicked = new Color32(92, 76, 52, 255);
        private static readonly Color CardHi = new Color32(96, 79, 58, 255);
        public static readonly Color CardLo = new Color32(44, 35, 25, 255);
        private static readonly Color ButtonFill = new Color32(70, 96, 64, 255);
        private static readonly Color ButtonHover = new Color32(84, 114, 76, 255);
        private static readonly Color ButtonHi = new Color32(98, 128, 88, 255);
        private static readonly Color ButtonLo = new Color32(40, 56, 38, 255);
        private static readonly Color ButtonOn = new Color32(150, 118, 60, 255);
        private static readonly Color ButtonOnHi = new Color32(190, 154, 86, 255);
        private static readonly Color ButtonOff = new Color32(66, 58, 47, 255);
        private static readonly Color KeyFace = new Color32(230, 220, 190, 255);
        private static readonly Color KeyText = new Color32(40, 28, 16, 255);

        /// <summary>본문 글 크기(픽셀 글꼴 12px 격자, Hud.Style 기준값). 제목은 TitleSize.</summary>
        public const int BodySize = 11;
        public const int TitleSize = 18;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 직접 되돌린다
        private static GUIStyle clickStyle;
        [NoAutoStaticsCleanup]
        private static readonly GUIContent measure = new GUIContent();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            clickStyle = null;
            measure.text = null;
        }

        public static float S { get { return Hud.UiScale; } }

        // ---------- 틀·카드 ----------

        /// <summary>창 바깥 틀: 어두운 테두리 + 밝은 나무 선 + 불투명 바탕(뒤의 마을이 비치지 않게). 모서리는 1칸 깎는다.</summary>
        public static void Frame(Rect r)
        {
            float s = S;
            Hud.Fill(new Rect(r.x + 2 * s, r.y, r.width - 4 * s, r.height), FrameOut);
            Hud.Fill(new Rect(r.x, r.y + 2 * s, r.width, r.height - 4 * s), FrameOut);
            Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), FrameOut);
            Hud.Fill(new Rect(r.x + 2 * s, r.y + 2 * s, r.width - 4 * s, r.height - 4 * s), FrameBorder);
            Hud.Fill(new Rect(r.x + 3 * s, r.y + 3 * s, r.width - 6 * s, r.height - 6 * s), PanelFill);
        }

        /// <summary>도드라진 판: 위 1줄 밝게, 아래 1줄 어둡게, 모서리 1칸 깎기.</summary>
        public static void Bevel(Rect r, Color fill, Color hi, Color lo)
        {
            float s = S;
            Hud.Fill(new Rect(r.x + s, r.y, r.width - 2 * s, r.height), fill);
            Hud.Fill(new Rect(r.x, r.y + s, r.width, r.height - 2 * s), fill);
            Hud.Fill(new Rect(r.x + s, r.y, r.width - 2 * s, s), hi);
            Hud.Fill(new Rect(r.x + s, r.yMax - s, r.width - 2 * s, s), lo);
        }

        public static void PaperBox(Rect r) { Hud.Fill(r, Paper); }

        /// <summary>오목한 칸(그림 넣는 자리).</summary>
        public static void Well(Rect r) { Bevel(r, Paper, CardLo, CardHi); }

        /// <summary>목록 한 장. picked면 밝게 + 왼쪽 금빛 줄.</summary>
        public static void Card(Rect r, bool picked = false)
        {
            Bevel(r, picked ? CardPicked : CardFill, CardHi, CardLo);
            if (picked) Hud.Fill(new Rect(r.x, r.y + 2 * S, 2 * S, r.height - 4 * S), Gold);
        }

        /// <summary>레벨 칸 ■■□. 글꼴에 없는 기호를 쓰지 않으려고 칸으로 그린다.</summary>
        public static float Pips(float x, float y, int level, int max)
        {
            float s = S;
            for (int i = 0; i < max; i++)
            {
                var r = new Rect(x + i * 9 * s, y, 7 * s, 7 * s);
                Hud.Fill(r, i < level ? Gold : CardLo);
            }
            return x + max * 9 * s;
        }

        // ---------- 그림 ----------

        /// <summary>그림을 칸 가운데에 정수 배율로 그린다(픽셀이 일그러지지 않게). maxScale로 더 키우지 않게 막는다.</summary>
        public static void Icon(Rect box, string key, int maxScale = 4)
        {
            if (Event.current.type != EventType.Repaint || key == null) return;
            var sp = SpriteRegistry.Get(key);
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Mathf.Floor(Mathf.Min(box.width / tr.width, box.height / tr.height));
            k = Mathf.Clamp(k, 1, maxScale * S);
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.center.y - h / 2), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        /// <summary>그림을 칸 아래쪽에 붙여 그린다(건물처럼 바닥에 서는 그림).</summary>
        public static void IconBottom(Rect box, string key, int scale)
        {
            if (Event.current.type != EventType.Repaint || key == null) return;
            var sp = SpriteRegistry.Get(key);
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = scale * S;
            // 칸보다 크면 한 단계씩 줄인다(잘리지 않게).
            while (k > S && (tr.width * k > box.width || tr.height * k > box.height)) k -= S;
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.yMax - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        // ---------- 글 ----------

        /// <summary>한 줄 글. 줄바꿈하지 않는다(한국어가 낱말 중간에서 끊기지 않게). 칸 너비는 tools/fonts/check_text_widths.py가 지킨다.</summary>
        public static void Label(Rect r, string text, int size = BodySize, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, Color? color = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            var st = Hud.Style(size, anchor, bold);
            var c = st.normal.textColor;
            bool wrap = st.wordWrap;
            st.wordWrap = false;
            if (color.HasValue) st.normal.textColor = color.Value;
            GUI.Label(r, text, st);
            st.normal.textColor = c;
            st.wordWrap = wrap;
        }

        /// <summary>여러 줄 글(긴 안내). 줄 수만큼 칸 높이를 잡아 둔 곳에만 쓴다.</summary>
        public static void Wrapped(Rect r, string text, Color color, int size = BodySize)
        {
            if (string.IsNullOrEmpty(text)) return;
            var st = Hud.Style(size, TextAnchor.UpperLeft, false);
            var c = st.normal.textColor;
            st.normal.textColor = color;
            GUI.Label(r, text, st);
            st.normal.textColor = c;
        }

        /// <summary>글 너비(화면 픽셀). 새 메모리를 만들지 않게 GUIContent 하나를 다시 쓴다.</summary>
        public static float TextWidth(string text, int size = BodySize, bool bold = false)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            measure.text = text;
            float w = Hud.Style(size, TextAnchor.MiddleLeft, bold).CalcSize(measure).x;
            measure.text = null;
            return w;
        }

        /// <summary>아이콘 + 글 한 덩어리("● 52/10"). 다음 덩어리를 그릴 x를 돌려준다.</summary>
        public static float Chip(float x, Rect row, string iconKey, string text, bool ok = true)
        {
            float s = S;
            Icon(new Rect(x, row.y + (row.height - 12 * s) / 2, 12 * s, 12 * s), iconKey, 1);
            float w = TextWidth(text);
            Label(new Rect(x + 14 * s, row.y, w + 2 * s, row.height), text, BodySize, TextAnchor.MiddleLeft, false, ok ? Ink : Short);
            return x + 14 * s + w + 10 * s;
        }

        // ---------- 버튼 ----------

        /// <summary>버튼. enabled가 false면 흐리게 그리고 눌리지 않는다. selected면 금빛(켜짐). 눌리면 true.</summary>
        public static bool Button(Rect r, string label, bool enabled = true, bool selected = false, string iconKey = null)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                if (!enabled) Bevel(r, ButtonOff, ButtonOff, CardLo);
                else if (selected) Bevel(r, ButtonOn, ButtonOnHi, ButtonLo);
                else Bevel(r, hover ? ButtonHover : ButtonFill, ButtonHi, ButtonLo);
                float s = S;
                float tw = TextWidth(label) + (iconKey != null ? 14 * s : 0);
                float tx = Mathf.Round(r.x + (r.width - tw) / 2);
                if (iconKey != null)
                {
                    Icon(new Rect(tx, r.y + (r.height - 12 * s) / 2, 12 * s, 12 * s), iconKey, 1);
                    tx += 14 * s;
                }
                Label(new Rect(tx, r.y, tw + 2 * s, r.height), label, BodySize, TextAnchor.MiddleLeft, false, enabled ? Ink : Dim);
            }
            bool old = GUI.enabled;
            GUI.enabled = enabled;
            bool pressed = GUI.Button(r, GUIContent.none, ClickStyle());
            GUI.enabled = old;
            return pressed && enabled;
        }

        /// <summary>키 그림 칸 + 동작 글 (예: [Esc] 닫기). 누를 수도 있다. 오른쪽 끝 x를 기준으로 그리고, 눌리면 true.</summary>
        public static bool KeyHintRight(float right, float y, string key, string action)
        {
            float s = S;
            float kw = TextWidth(key) + 8 * s, aw = TextWidth(action);
            float x = right - aw - 4 * s - kw;
            var keyRect = new Rect(x, y, kw, 16 * s);
            if (Event.current.type == EventType.Repaint)
            {
                Bevel(keyRect, KeyFace, Color.white, Dim);
                Label(keyRect, key, BodySize, TextAnchor.MiddleCenter, false, KeyText);
                Label(new Rect(x + kw + 4 * s, y, aw + 2 * s, 16 * s), action, BodySize, TextAnchor.MiddleLeft, false, Dim);
            }
            return GUI.Button(new Rect(x, y, right - x, 16 * s), GUIContent.none, ClickStyle());
        }

        private static GUIStyle ClickStyle()
        {
            if (clickStyle != null) return clickStyle;
            // 눌림만 받는 보이지 않는 버튼. 모양은 위에서 직접 그린다.
            clickStyle = new GUIStyle();
            return clickStyle;
        }

        // ---------- 값 ----------

        /// <summary>저장 값이 바뀌었는지 보는 도장. 창들이 글을 다시 만들지 정할 때 쓴다(매 프레임 새 글을 만들지 않으려고).</summary>
        public static int Stamp(SaveData save)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + save.Coins;
                h = h * 31 + save.Day;
                for (int i = 0; i <= (int)CraftMaterial.Fang; i++) h = h * 31 + save.MaterialCount((CraftMaterial)i);
                for (int i = 0; i < save.BuildingLevels.Count; i++) h = h * 31 + save.BuildingLevels[i];
                h = h * 31 + save.Ranch.Count;
                h = h * 31 + save.Eggs.Count;
                h = h * 31 + save.OwnedInstruments.Count;
                h = h * 31 + save.CompanionIds.Count;
                h = h * 31 + save.CompanionSlots;
                h = h * 31 + (save.HasSoftBoots ? 1 : 0) + (save.HasMossCloak ? 2 : 0);
                return h;
            }
        }

        public static string MaterialIcon(CraftMaterial m)
        {
            switch (m)
            {
                case CraftMaterial.Wood: return "material.wood";
                case CraftMaterial.Reed: return "material.reed";
                case CraftMaterial.Stone: return "material.stone";
                case CraftMaterial.Moss: return "material.moss";
                default: return "material.fang";
            }
        }

        public const string CoinIcon = "icon.coin";
    }
}
