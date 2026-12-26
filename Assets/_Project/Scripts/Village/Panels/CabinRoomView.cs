// 역할: 오두막 첫 화면(화면 전체). 큰 달 안에 날짜와 "자고 내일로", 왼쪽에 지금 옷을 입은 목동 일러스트, 달 아래에 오늘 뒤 시간대까지 쉬는 칸, 맨 아래에 옷장·상점·라비 도감 단추.
// 붙이는 곳: 없음 (일반 C# 클래스). CabinPanel이 글을 채우고 그린다. 배치는 CabinRoomLayout.
// 왜: 창이 거의 비어 있고 자는 단추가 도감 단추와 나란히 작게 있어, 자는 곳이라는 느낌이 없었다(사용자 지적).
using BrambleSong.Art;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum CabinRoomAction { None = 0, Sleep = 1, Wardrobe = 2, Shop = 3, Dex = 4, Leave = 5, Rest = 6 }

    public sealed class CabinRoomView
    {
        // 배경은 지금 시간대를 따른다(낮에 들어가도 달밤이라 이상하다는 지적). 밤만 큰 달이 있고, 나머지는 눈이 편한 중간 밝기로 둔다.
        private static readonly string[] BackPaths = { "Cabin/sky_morning", "Cabin/sky_day", "Cabin/sky_evening", "Cabin/moon" };
        // 그림을 읽는 첫 프레임에 까는 하늘 색
        private static readonly Color[] SkyColors = { new Color32(122, 146, 170, 255), new Color32(112, 160, 176, 255), new Color32(160, 112, 118, 255), UiSkin.MoonSky };
        // 날짜 글 색: 밤은 달 위, 나머지는 종이 위
        private static readonly Color[] InkColors = { UiSkin.Text, UiSkin.Text, UiSkin.Text, UiSkin.MoonInk };
        // 목동 일러스트에 얹는 빛
        private static readonly Color[] StandTints = { new Color(1f, 0.99f, 0.97f, 1f), Color.white, new Color(1f, 0.93f, 0.88f, 1f), new Color(0.88f, 0.9f, 0.98f, 1f) };

        /// <summary>지금 시간대. CabinPanel이 정한다.</summary>
        public TimeSlot Slot;
        private const string EggIcon = "Cabin/icon_egg";

        // 글은 CabinPanel이 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        public string DayText, LeftText, SleepText, ArmedText, NoteText, AfterText, ProduceText, ProduceIcon, EggsText, WardrobeText, ShopText, DexText, LeaveText;

        // 시간 보내기(CabinRestRules). RestStates가 null이면 칸을 그리지 않는다(기능 스위치).
        public string RestTitle, RestNowText, NowTag, RestAskText, RestSkipText;
        public RestChoice[] RestStates;
        public readonly string[] RestNames = new string[CabinRestRules.SlotCount];
        /// <summary>Rest를 돌려줄 때 누른 시간대.</summary>
        public TimeSlot PickedSlot;
        private static readonly string[] RestIcons = { "Cabin/icon_time_morning", "Cabin/icon_time_day", "Cabin/icon_time_evening", "Cabin/icon_time_night" };

        private CabinRoomLayout layout;
        private int layoutW, layoutH;

        public CabinRoomAction Draw(SaveData save, bool armed, int restArmed, bool wardrobe)
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = CabinRoomLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            DrawBack(l.Back, 1f, Slot);
            var ink = InkColors[(int)Slot];
            DrawStand(l, save);

            // 아침·낮·저녁 배경에는 큰 해가 없다(하얀 해가 눈부시다는 지적). 글은 종이 위에 적는다
            if (Slot != TimeSlot.Night) GladeGui.Paper(new UiRect(l.Day.X, l.Day.Y - 16, l.Day.W, l.Left.Bottom + 12 - l.Day.Y + 16), false);
            GladeGui.Big(l.Day, DayText, 44, ink, TextAnchor.MiddleCenter);
            GladeGui.Big(l.Left, LeftText, 16, ink, TextAnchor.MiddleCenter);

            if (armed) ResultFx.Glow(MenuDraw.ToScreen(new UiRect(l.Sleep.X - 50, l.Sleep.Y - 40, l.Sleep.W + 100, l.Sleep.H + 80)), UiSkin.RoleGold, 1.6f);
            IconButton(l.Sleep, armed ? ArmedText : SleepText, armed ? null : "Cabin/icon_moon", 24, UiPart.ButtonGo, 22);
            if (armed && NoteText != null) GladeGui.WrappedNote(l.Note.X, l.Note.Y, l.Note.W, NoteText, 0);

            DrawPaper(l.Paper);
            if (RestStates != null) DrawRest(l, restArmed);
            if (wardrobe) IconButton(l.Wardrobe, WardrobeText, "Cabin/icon_wardrobe", 18, UiPart.Button, 16);
            IconButton(l.Shop, ShopText, "Cabin/icon_shop", 18, UiPart.Button, 16);
            IconButton(l.Dex, DexText, "Cabin/icon_dex", 18, UiPart.Button, 16);
            bool leave = BackKey(w, h, LeaveText);

            if (Pressed(l.Sleep)) return CabinRoomAction.Sleep;
            if (RestStates != null)
                for (int i = 0; i < RestStates.Length; i++)
                    if (RestStates[i] == RestChoice.Ahead && Pressed(l.RestSlots[i])) { PickedSlot = (TimeSlot)i; return CabinRoomAction.Rest; }
            if (wardrobe && Pressed(l.Wardrobe)) return CabinRoomAction.Wardrobe;
            if (Pressed(l.Shop)) return CabinRoomAction.Shop;
            if (Pressed(l.Dex)) return CabinRoomAction.Dex;
            return leave ? CabinRoomAction.Leave : CabinRoomAction.None;
        }

        // ---------- 상점 화면과 같이 쓰는 그리기 ----------

        /// <summary>시간대 배경. 그림을 읽는 첫 프레임에는 하늘 색만 깐다(마을이 비쳐 번쩍이지 않게).</summary>
        internal static void DrawBack(UiRect at, float bright, TimeSlot slot)
        {
            var sky = SkyColors[(int)slot];
            MenuDraw.Backdrop(new Color(sky.r * bright, sky.g * bright, sky.b * bright, 1f));
            HudZones.NewLayer(); // 배경 위는 새 겹이라 아래 깔린 마을 화면과 겹침을 따지지 않는다
            PictureCache.DrawCover(MenuDraw.ToScreen(at), PictureCache.Get(BackPaths[(int)slot]), new Color(bright, bright, bright, 1f));
        }

        /// <summary>오른쪽 아래 "Esc 나가기" 쪽지. 눌러도 된다.</summary>
        internal static bool BackKey(int w, int h, string text)
        {
            int kw = GladeGui.KeyWidth("Esc", text), x = w - 20 - kw, y = h - 27;
            GladeGui.Key(x, y, "Esc", text);
            return Pressed(new UiRect(x, y - 3, kw - 7, MenuLayout.FooterHeight + 6));
        }

        /// <summary>나무(또는 주홍·잠김) 판 단추: 그림 + 둥근 글. 글이 길면(다른 언어) 글씨를 줄인다.</summary>
        internal static void IconButton(UiRect r, string label, string icon, int iconSize, UiPart look, int size)
        {
            if (Event.current.type != EventType.Repaint) return;
            var sr = MenuDraw.ToScreen(r);
            float s = MenuDraw.Scale;
            HudZones.Mark(sr);
            bool locked = look == UiPart.ButtonLock, on = look == UiPart.ButtonOn; // 켠 단추는 밝은 금빛이라 글과 그림을 어둡게 한다
            if (look == UiPart.Button && sr.Contains(Event.current.mousePosition)) look = UiPart.ButtonHover;
            if (!UiSkin.Plank(sr, s, look)) StageGui.Card(sr, locked ? UiSkin.RoleLock : look == UiPart.ButtonGo ? UiSkin.RoleGo : UiSkin.Wood, UiSkin.WoodDark);
            if (look == UiPart.ButtonGo && sr.Contains(Event.current.mousePosition)) MenuDraw.Fill(new UiRect(r.X + 5, r.Y + 5, r.W - 10, r.H - 11), Glow);
            float lead = icon != null ? (iconSize + 7) * s : 0;
            var st = GladeGui.Round(label, size, TextAnchor.MiddleLeft);
            while (size > 10 && Hud.TextWidth(label, st) > sr.width - lead - 30 * s) st = GladeGui.Round(label, --size, TextAnchor.MiddleLeft);
            float tw = Hud.TextWidth(label, st), x = sr.center.x - (tw + lead) / 2, cy = sr.center.y - s;
            if (icon != null)
            {
                var ir = new Rect(x, cy - iconSize * s / 2, iconSize * s, iconSize * s);
                if (icon == VillageGui.CoinIcon) VillageGui.Icon(ir, icon);
                else PictureCache.DrawFit(ir, PictureCache.Get(icon), on ? UiSkin.Text : Color.white);
            }
            UiSkin.Label(new Rect(x + lead, sr.y - s, tw + 4 * s, sr.height), label, st, locked ? UiSkin.RoleLockText : on ? UiSkin.Text : UiSkin.TextOnDark);
        }

        internal static bool Pressed(UiRect r) { return GUI.Button(MenuDraw.ToScreen(r), GUIContent.none, GUIStyle.none); }

        private static readonly Color Glow = new Color(1f, 1f, 1f, 0.12f);

        // ---------- 이 화면만의 그리기 ----------

        private void DrawStand(CabinRoomLayout l, SaveData save)
        {
            bool setsOn = OutfitSetRules.Enabled && NewArtRules.ShepherdEnabled;
            var tex = OutfitIllust.Get(ShepherdArt.Base == ShepherdLookRules.FemaleBase, setsOn ? (int)OutfitSetRules.Worn(save) : 0);
            if (tex == null || Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var foot = MenuDraw.ToScreen(new UiRect(l.StandX, l.StandFoot, 1, 1));
            float hh = l.StandH * s, ww = hh * tex.width / tex.height;
            // 밝은 낮 배경에서는 공용 발밑 그림자(FootShadow)의 겹친 테가 띠처럼 드러나, 가장자리가 옅어지는 그림자를 쓴다
            float sw = l.StandH * 0.42f * s;
            ResultFx.Glow(new Rect(foot.x - sw / 2, foot.y - 16 * s, sw, 26 * s), UiSkin.Text, 2.2f);
            var old = GUI.color;
            GUI.color = StandTints[(int)Slot];
            GUI.DrawTexture(new Rect(Mathf.Round(foot.x - ww / 2), Mathf.Round(foot.y - hh), Mathf.Round(ww), Mathf.Round(hh)), tex);
            GUI.color = old;
        }

        // "자고 나면": 자면 무엇이 좋은지. 알이 없으면 한 줄만이라 종이도 줄인다.
        private void DrawPaper(UiRect r)
        {
            if (EggsText == null) r = new UiRect(r.X, r.Y, r.W, r.H - 24);
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            GladeGui.Head(r.X + 14, r.Y + 12, r.W - 28, AfterText);
            Line(new UiRect(r.X + 14, r.Y + 38, r.W - 28, 18), ProduceIcon, ProduceText);
            if (EggsText != null) Line(new UiRect(r.X + 14, r.Y + 62, r.W - 28, 18), EggIcon, EggsText);
        }

        // 시간대 네 칸: 지난 때는 흐리게, 지금은 금빛, 뒤 시간은 눌러서 쉰다. armed = 한 번 눌러 확인을 기다리는 칸(-1이면 없음).
        private void DrawRest(CabinRoomLayout l, int armed)
        {
            GladeGui.Paper(l.Rest, false);
            HudZones.Mark(MenuDraw.ToScreen(l.Rest));
            GladeGui.Big(l.RestHead, RestTitle, 14, UiSkin.Accent);
            GladeGui.Fit(l.RestNow, RestNowText, UiSkin.Dim, TextAnchor.MiddleRight);
            for (int i = 0; i < RestStates.Length; i++)
            {
                var r = l.RestSlots[i];
                if (i == armed) ResultFx.Glow(MenuDraw.ToScreen(new UiRect(r.X - 16, r.Y - 14, r.W + 32, r.H + 28)), UiSkin.RoleGold, 1.4f);
                TimeChip(r, RestNames[i], RestIcons[i], RestStates[i], i == armed);
            }
            if (armed < 0) return;
            GladeGui.Paper(l.RestNote, false);
            HudZones.Mark(MenuDraw.ToScreen(l.RestNote));
            var n = l.RestNote;
            GladeGui.Big(new UiRect(n.X + 12, n.Y + 4, n.W - 24, 20), RestAskText, 14, UiSkin.Text, TextAnchor.MiddleCenter);
            GladeGui.Fit(new UiRect(n.X + 12, n.Y + 23, n.W - 24, 18), RestSkipText, UiSkin.Dim);
        }

        private void TimeChip(UiRect r, string label, string icon, RestChoice state, bool armed)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool ahead = state == RestChoice.Ahead, now = state == RestChoice.Now;
            var sr = MenuDraw.ToScreen(r);
            var look = armed ? UiPart.ButtonGo : now ? UiPart.ButtonOn : !ahead ? UiPart.ButtonLock : sr.Contains(Event.current.mousePosition) ? UiPart.ButtonHover : UiPart.Button;
            // 테를 얇게 그린다: 좁은 단추에서 양 끝 못 장식이 가운데에서 맞닿으면 세로 이음매가 보인다
            if (!UiParts.Draw(look, sr, MenuDraw.Scale, 0.6f)) StageGui.Card(sr, armed ? UiSkin.RoleGo : now ? UiSkin.RoleGold : ahead ? UiSkin.Wood : UiSkin.RoleLock, UiSkin.WoodDark);
            // 지금 칸은 색만으로는 뜻을 알기 어려워 그림 옆에 "지금"을 적는다
            int ix = now ? r.X + 11 : r.X + (r.W - 20) / 2;
            if (now) GladeGui.Big(new UiRect(ix + 22, r.Y + 5, r.Right - 6 - ix - 22, 18), NowTag, 12, UiSkin.Accent);
            PictureCache.DrawFit(MenuDraw.ToScreen(new UiRect(ix, r.Y + 4, 20, 20)), PictureCache.Get(icon), ahead || now ? Color.white : PastIcon);
            GladeGui.Big(new UiRect(r.X + 6, r.Y + 23, r.W - 12, 18), label, 14, now ? UiSkin.Text : ahead ? UiSkin.TextOnDark : UiSkin.RoleLockText, TextAnchor.MiddleCenter);
        }

        private static readonly Color PastIcon = new Color(1f, 1f, 1f, 0.45f);

        private static void Line(UiRect r, string icon, string text)
        {
            var at = MenuDraw.ToScreen(new UiRect(r.X, r.Y, 18, 18));
            if (icon == EggIcon) PictureCache.DrawFit(at, PictureCache.Get(icon), Color.white);
            else VillageGui.Icon(at, icon);
            GladeGui.Fit(new UiRect(r.X + 24, r.Y, r.W - 24, r.H), text, UiSkin.Text, TextAnchor.MiddleLeft);
        }
    }
}
