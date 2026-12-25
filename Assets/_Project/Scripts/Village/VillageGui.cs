// 역할: 마을 창의 공용 그리기 도구(나무 틀, 카드, 버튼, 아이콘, 값 칩, 글).
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 스타일과 단색 그림은 한 번 만들고 다시 쓴다.
// 모양 기준(시안 /mnt/project-files/mockups/village-ui-unify/): 결과 창과 같은 UiSkin 판, Stardew Valley 상점처럼 줄마다 그림·이름·값 칸,
// Moonlighter 제작 창처럼 재료 아이콘 + "가진 수/필요한 수". 모든 칸은 논리 픽셀 × 화면 배율(S)로 잡는다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillageGui
    {
        // ---------- 색 ----------
        // 마을 창도 결과 창·메뉴와 같은 겉모습(UiSkin: 짙은 초록 판 + 나무 테)을 쓴다.
        // 예전 갈색 종이 판은 칸과 바탕 밝기가 거의 같아 칸 구분이 안 된다는 지적을 받았다(12-17).
        public static readonly Color Ink = UiSkin.Text;
        public static readonly Color Dim = UiSkin.Dim;
        /// <summary>모자란 값: 형광 빨강 대신 눈이 편한 흙빛 주황.</summary>
        public static readonly Color Short = UiSkin.Warn;
        public static readonly Color Good = UiSkin.Good;
        public static readonly Color Gold = UiSkin.Accent;

        /// <summary>내용 칸 바탕(판보다 어둡게, 선으로 둘러 칸이 또렷하게).</summary>
        public static readonly Color Paper = UiSkin.SectionFill;
        private static readonly Color CardFill = UiSkin.NoteFill;
        private static readonly Color CardPicked = UiSkin.Selected;
        private static readonly Color CardHi = new Color32(252, 244, 224, 255);
        public static readonly Color CardLo = new Color32(178, 146, 104, 255);
        private static readonly Color ButtonFill = new Color32(206, 160, 116, 255);
        private static readonly Color ButtonHover = new Color32(226, 182, 134, 255);
        private static readonly Color ButtonHi = new Color32(232, 196, 150, 255);
        private static readonly Color ButtonLo = new Color32(136, 94, 60, 255);
        private static readonly Color ButtonOn = new Color32(246, 196, 92, 255);
        private static readonly Color ButtonOnHi = new Color32(255, 224, 146, 255);
        private static readonly Color ButtonOff = new Color32(196, 190, 178, 255);
        /// <summary>못 하는 이유·경고 띠 바탕(어두운 붉은 흙빛).</summary>
        public static readonly Color WarnFill = new Color32(250, 220, 200, 255);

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
            // 모든 창과 같은 나무 테 + 짙은 초록 판(UiSkin). HudZones에도 자리를 적는다.
            HudZones.Mark(r);
            UiSkin.Frame(r, S, OpaquePanel);
        }

        public static void Bevel(Rect r, Color fill, Color hi, Color lo)
        {
            float s = S;
            Hud.Fill(new Rect(r.x + s, r.y, r.width - 2 * s, r.height), fill);
            Hud.Fill(new Rect(r.x, r.y + s, r.width, r.height - 2 * s), fill);
            Hud.Fill(new Rect(r.x + s, r.y, r.width - 2 * s, s), hi);
            Hud.Fill(new Rect(r.x + s, r.yMax - s, r.width - 2 * s, s), lo);
        }

        /// <summary>판 바탕은 불투명하게(뒤의 마을이 비치면 칸 구분이 흐려진다).</summary>
        private static readonly Color OpaquePanel = new Color(UiSkin.PanelFill.r, UiSkin.PanelFill.g, UiSkin.PanelFill.b, 1f);

        /// <summary>선으로 둘러싼 네모(1칸 두께).</summary>
        public static void Outline(Rect r, Color c)
        {
            float s = S;
            Hud.Fill(new Rect(r.x, r.y, r.width, s), c);
            Hud.Fill(new Rect(r.x, r.yMax - s, r.width, s), c);
            Hud.Fill(new Rect(r.x, r.y, s, r.height), c);
            Hud.Fill(new Rect(r.xMax - s, r.y, s, r.height), c);
        }

        /// <summary>내용 칸: 판보다 어두운 바탕 + 둘레 선.</summary>
        public static void PaperBox(Rect r)
        {
            Hud.Fill(r, Paper);
            Outline(r, UiSkin.Line);
        }

        /// <summary>오목한 칸(그림 넣는 자리): 어두운 바탕, 위·왼쪽은 그늘, 아래·오른쪽은 빛.</summary>
        public static void Well(Rect r)
        {
            Hud.Fill(r, Paper);
            float s = S;
            Hud.Fill(new Rect(r.x, r.y, r.width, s), CardLo);
            Hud.Fill(new Rect(r.x, r.y, s, r.height), CardLo);
            Hud.Fill(new Rect(r.x, r.yMax - s, r.width, s), UiSkin.Line);
            Hud.Fill(new Rect(r.xMax - s, r.y, s, r.height), UiSkin.Line);
        }

        /// <summary>목록 한 장: 얇은 나무 테 카드. picked면 밝게 + 왼쪽 금빛 줄(색만이 아니라 모양으로도 구분).</summary>
        public static void Card(Rect r, bool picked = false)
        {
            float s = S;
            UiSkin.ThinFrame(r, s, picked ? CardPicked : CardFill);
            if (picked) Hud.Fill(new Rect(r.x + 2 * s, r.y + 2 * s, 3 * s, r.height - 4 * s), Gold);
        }

        /// <summary>카드 안 제목 띠(작은 금빛 글 + 아래 선). 칸이 무엇인지 먼저 읽히게.</summary>
        public static void CardTitle(Rect r, string text, Color? color = null)
        {
            Label(new Rect(r.x + 6 * S, r.y, r.width - 12 * S, r.height), text, BodySize, TextAnchor.MiddleLeft, false, color ?? Gold);
            Hud.Fill(new Rect(r.x + 4 * S, r.yMax - S, r.width - 8 * S, S), UiSkin.Line);
        }

        /// <summary>경고 띠: 어두운 붉은 바탕 + "!" 표 + 주황 글. 못 하는 이유를 다른 글과 섞이지 않게 따로 둔다.</summary>
        public static void WarnStrip(Rect r, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            float s = S;
            Hud.Fill(r, WarnFill);
            Hud.Fill(new Rect(r.x, r.y, 2 * s, r.height), Short);
            var mark = new Rect(r.x + 6 * s, r.y + (r.height - 12 * s) / 2, 12 * s, 12 * s);
            Hud.Fill(new Rect(mark.x + s, mark.y, mark.width - 2 * s, mark.height), Short);
            Hud.Fill(new Rect(mark.x, mark.y + s, mark.width, mark.height - 2 * s), Short);
            Label(mark, "!", BodySize, TextAnchor.MiddleCenter, true, WarnFill);
            Label(new Rect(mark.xMax + 6 * s, r.y, r.xMax - mark.xMax - 10 * s, r.height), text, BodySize, TextAnchor.MiddleLeft, false, Short);
        }

        /// <summary>채움 막대(가진 수/필요한 수). 다 차면 초록, 모자라면 주황.</summary>
        public static void Bar(Rect r, float ratio, bool ok)
        {
            Hud.Fill(r, UiSkin.BarEmpty);
            float w = Mathf.Round(r.width * Mathf.Clamp01(ratio));
            if (w > 0) Hud.Fill(new Rect(r.x, r.y, w, r.height), ok ? Good : Short);
        }

        /// <summary>레벨 칸 ■■□. 글꼴에 없는 기호를 쓰지 않으려고 칸으로 그린다.</summary>
        public static float Pips(float x, float y, int level, int max)
        {
            float s = S;
            for (int i = 0; i < max; i++)
            {
                var r = new Rect(x + i * 11 * s, y, 9 * s, 9 * s);
                Hud.Fill(r, UiSkin.Outline);
                Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), i < level ? Gold : UiSkin.BarEmpty);
            }
            return x + max * 11 * s;
        }

        // ---------- 그림 ----------

        /// <summary>그림을 칸 가운데에 정수 배율로 그린다(픽셀이 일그러지지 않게). maxScale로 더 키우지 않게 막는다.</summary>
        public static void Icon(Rect box, string key, int maxScale = 4)
        {
            if (Event.current.type != EventType.Repaint || key == null) return;
            IconSprite(box, SpriteRegistry.Get(key), maxScale);
        }

        /// <summary>Icon과 같지만 그림을 직접 받는다(옷장 미리 보기처럼 키 창구에 없는 그림).</summary>
        public static void IconSprite(Rect box, Sprite sp, int maxScale = 4)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, box.width, box.height, 0f, maxScale * S); // 1배·2배 그림이 같은 크기로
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
            // 두 배 해상도 그림(res 2)은 칸이 두 배라 배율을 그만큼 나눠 같은 크기로 그린다.
            float art = Units.ArtScale(sp);
            float step = S / art;
            float k = scale * step;
            // 칸보다 크면 한 단계씩 줄인다(잘리지 않게).
            while (k > step && (tr.width * k > box.width || tr.height * k > box.height)) k -= step;
            // 한 단계로도 크면(머리줄의 작은 칸에 넓은 건물) 칸에 맞게 줄인다. 칸 밖으로 삐져나와 이름을 가리는 것보다 낫다.
            k = Mathf.Min(k, Mathf.Min(box.width / tr.width, box.height / tr.height));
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
            Hud.Label(r, text, st);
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
            Hud.Label(r, text, st);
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

        /// <summary>테 두른 값 칸(아이콘 + 숫자). 머리줄의 가진 것·능력치처럼 하나씩 떨어져 읽혀야 하는 값에 쓴다. 다음 칸 x를 돌려준다.</summary>
        public static float ChipBox(float x, float y, float h, string iconKey, string text, bool ok = true)
        {
            float s = S;
            float w = ChipBoxWidth(text);
            UiSkin.ThinFrame(new Rect(x, y, w, h), s, CardFill);
            Icon(new Rect(x + 4 * s, y + (h - 12 * s) / 2, 12 * s, 12 * s), iconKey, 1);
            Label(new Rect(x + 18 * s, y, w - 20 * s, h), text, BodySize, TextAnchor.MiddleLeft, false, ok ? Ink : Short);
            return x + w + 3 * s;
        }

        public static float ChipBoxWidth(string text) { return TextWidth(text) + 24 * S; }

        // ---------- 버튼 ----------

        /// <summary>버튼. enabled가 false면 흐리게 그리고 눌리지 않는다. selected면 금빛(켜짐). 눌리면 true.</summary>
        public static bool Button(Rect r, string label, bool enabled = true, bool selected = false, string iconKey = null)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            HudZones.CheckInside(r, label); // 에디터·개발 빌드: 창 밖으로 나간 버튼을 일지에 적는다
            if (Event.current.type == EventType.Repaint)
            {
                var look = !enabled ? UiPart.ButtonLock : selected ? UiPart.ButtonOn : hover ? UiPart.ButtonHover : UiPart.Button;
                if (UiSkin.Plank(r, S, look)) { }
                else if (!enabled) Bevel(r, ButtonOff, ButtonOff, CardLo);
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
                Label(new Rect(tx, r.y, tw + 2 * s, r.height), label, BodySize, TextAnchor.MiddleLeft, false, !enabled ? PlankOffText : selected || !UiParts.Enabled ? UiSkin.RoleGoldInk : UiSkin.TextOnDark);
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
            HudZones.CheckInside(new Rect(x, y, right - x, 16 * s), key + " " + action);
            if (Event.current.type == EventType.Repaint)
            {
                UiSkin.HintPlate(new Rect(x, y, right - x, 16 * s), s);
                UiSkin.KeyFaceRect(keyRect, s, false);
                Label(keyRect, key, BodySize, TextAnchor.MiddleCenter, false, UiSkin.KeyText);
                Label(new Rect(x + kw + 4 * s, y, aw + 2 * s, 16 * s), action, BodySize, TextAnchor.MiddleLeft, false, Dim);
            }
            return GUI.Button(new Rect(x, y, right - x, 16 * s), GUIContent.none, ClickStyle());
        }

        /// <summary>키 그림 칸 + 동작 글을 왼쪽 끝 x부터 그린다(안내만, 누르지 않는다). 다음 안내를 놓을 x를 돌려준다.</summary>
        public static float KeyHintLeft(float x, float y, string key, string action)
        {
            float s = S;
            float w = TextWidth(key) + 8 * s + 4 * s + TextWidth(action);
            if (Event.current.type == EventType.Repaint) KeyHintRight(x + w, y, key, action);
            return x + w + 8 * s;
        }

        /// <summary>잠긴 회색 판자 위 글(흐리되 읽혀야 한다).</summary>
        private static readonly Color PlankOffText = new Color32(236, 232, 224, 255);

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
                for (int i = 0; i < CraftMaterials.Count; i++) h = h * 31 + save.MaterialCount((CraftMaterial)i);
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

        // 목장 부품 그림 키 표. 매 프레임 문자열을 합치지 않게 바뀌지 않는 표로 둔다.
        [NoAutoStaticsCleanup]
        private static readonly string[] PartIcons = { "icon.part.plank", "icon.part.reedcord", "icon.part.resostone", "icon.part.labifood", "icon.part.yarn", "icon.part.tunedcrystal" };

        /// <summary>목장 부품 그림 키(RanchPart 번호 차례).</summary>
        public static string PartIcon(RanchPart p) { return PartIcons[(int)p]; }

        public static string MaterialIcon(CraftMaterial m)
        {
            switch (m)
            {
                // 위 정보 줄·결과 창과 같은 HUD 아이콘(24칸, 2배 그림). 예전 8칸 그림은 너무 작아 알아보기 어려웠다.
                case CraftMaterial.Wood: return "icon.mat.wood";
                case CraftMaterial.Reed: return "icon.mat.reed";
                case CraftMaterial.Stone: return "icon.mat.stone";
                case CraftMaterial.Moss: return "icon.mat.moss";
                case CraftMaterial.Down: return "icon.mat.down";
                case CraftMaterial.Scale: return "icon.mat.scale";
                case CraftMaterial.SongCrystal: return "icon.mat.songcrystal";
                default: return "icon.mat.fang";
            }
        }

        public const string CoinIcon = "icon.coin";
        /// <summary>실타래(옷장 꾸밈 재화) 아이콘.</summary>
        public const string ThreadIcon = "icon.thread";
    }
}
