// 역할: 오두막 상점 화면(화면 전체). 나무 진열대에 물건 그림을 올려 두고, 고른 물건 하나만 오른쪽 액자에 크게 설명한다.
// 붙이는 곳: 없음 (일반 C# 클래스). CabinPanel이 그리고, 사기 단추가 눌리면 물건 번호를 돌려준다. 배치는 CabinShopLayout, 값·규칙은 GearShopRules.
// 왜: 물건마다 이름과 설명 줄만 이어져 글만 많았다(사용자 지적). 진열대에는 그림과 값만 두고 긴 글은 고른 것 하나만 보인다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class CabinShopView
    {
        private const float BackBright = 0.5f; // 같은 달밤을 어둡게: 진열대가 앞으로 나와 보인다
        private const int Count = CabinShopLayout.ItemCount;
        // GearShopRules.Order 순서
        private static readonly string[] Pictures =
        {
            "Cabin/item_boots", "Cabin/item_cloak", "Cabin/item_bag",
            "Cabin/item_fork", "Cabin/item_stand", "Cabin/item_bell",
            "Cabin/item_lunch", "Cabin/item_snack", "Cabin/item_lamp",
            "Cabin/item_slot", "Cabin/item_orgel",
        };
        private static readonly Color LockedTint = new Color(0.6f, 0.58f, 0.62f, 0.8f); // 아직 못 사는 물건은 어둡게
        private static readonly Color UsedTint = new Color(1f, 1f, 1f, 0.5f);            // 오늘 쓴 물건은 흐리게

        private CabinShopLayout layout;
        private int layoutW, layoutH;
        private int selected;

        // 글은 저장 값이 바뀔 때만 다시 만든다.
        private readonly string[] names = new string[Count], descs = new string[Count], tags = new string[Count], reasons = new string[Count], buys = new string[Count];
        private readonly ShopState[] states = new ShopState[Count];
        private readonly bool[] affordable = new bool[Count];
        private readonly int[] steps = new int[Count], maxSteps = new int[Count];
        private readonly string[] heads = new string[4];
        private string title, coins, noteText, leaveText;

        /// <summary>그림을 미리 읽어 둔다(오두막 첫 화면이 부른다). PictureCache가 한 프레임에 한 장만 읽는다.</summary>
        public static void Warm()
        {
            for (int i = 0; i < Count; i++) PictureCache.Get(Pictures[i]);
            PictureCache.Get("Cabin/icon_lock");
        }

        public void Open() { selected = 0; }

        public void Rebuild(SaveData save, string instrumentNote)
        {
            title = VillageText.Get("village.tab.shop", "상점");
            coins = save.Coins.ToString();
            noteText = instrumentNote;
            leaveText = VillageText.Get("wardrobe.back", "오두막으로");
            heads[0] = VillageText.Get("shop.shelf.gear", "장비");
            heads[1] = VillageText.Get("shop.shelf.tool", "연주 도구");
            heads[2] = VillageText.Get("shop.shelf.daily", "오늘만 써요");
            heads[3] = VillageText.Get("shop.section.slot", "동료");
            for (int i = 0; i < Count; i++)
            {
                var item = GearShopRules.Order[i];
                var kind = GearShopRules.KindOf(item);
                var st = states[i] = GearShopRules.State(save, item);
                int price = GearShopRules.Price(save, item), level = GearShopRules.LevelNeeded(save, item);
                affordable[i] = save.Coins >= price;
                names[i] = CabinPanel.PlainName(item);
                descs[i] = CabinPanel.ItemDesc(save, item);
                steps[i] = kind == ShopKind.Slot ? save.CompanionSlots : GearShopRules.TierOf(save, item);
                maxSteps[i] = kind == ShopKind.Slot ? ShopRules.MaxCompanionSlots : kind == ShopKind.Tiered ? GearShopRules.MaxTier : 0;
                reasons[i] = null;
                switch (st)
                {
                    case ShopState.NeedsLevel:
                        tags[i] = "Lv" + level;
                        buys[i] = VillageText.Format("shop.state.needs_level", "목동 Lv{0} 필요", level);
                        break;
                    case ShopState.Maxed:
                        // 단계가 있는 것은 "끝까지 올림", 한 번 사는 도구는 "가진 것"
                        buys[i] = tags[i] = maxSteps[i] > 0 ? VillageText.Get("shop.tag.max", "다 올림") : VillageText.Get("shop.tag.owned", "가진 것");
                        break;
                    case ShopState.HaveToday: buys[i] = tags[i] = VillageText.Get("shop.state.have_today", "오늘 것 있어요"); break;
                    case ShopState.UsedToday: buys[i] = tags[i] = VillageText.Get("shop.state.used_today", "오늘 썼어요"); break;
                    default:
                        tags[i] = price.ToString();
                        buys[i] = VillageText.Format("shop.buy", "{0}멜로 사기", price);
                        if (!affordable[i]) reasons[i] = VillageText.Format("shop.short", "{0}멜이 모자라요", price - save.Coins);
                        break;
                }
            }
        }

        /// <summary>그리고 누름을 받는다. 산 물건 번호를 bought에(없으면 -1), "오두막으로"를 눌렀으면 true.</summary>
        public bool Draw(UiRect back, TimeSlot slot, out int bought)
        {
            bought = -1;
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = CabinShopLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            CabinRoomView.DrawBack(back, BackBright, slot);
            DrawCabinet(l);
            for (int i = 0; i < Count; i++) DrawItem(l, i);
            GladeGui.Sign(l.SignX, l.SignY, title);
            DrawCoins(l.Coins);
            DrawPicked(l);
            bool leave = CabinRoomView.BackKey(w, h, leaveText);

            for (int i = 0; i < Count; i++)
                if (CabinRoomView.Pressed(l.Hits[i]) && i != selected)
                {
                    selected = i;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                }
            if (CanBuy(selected) && CabinRoomView.Pressed(l.Buy)) bought = selected;
            return leave;
        }

        private bool CanBuy(int i) { return states[i] == ShopState.CanBuy && affordable[i]; }

        // ---------- 진열대 ----------

        private void DrawCabinet(CabinShopLayout l)
        {
            var c = l.Cabinet;
            HudZones.Mark(MenuDraw.ToScreen(new UiRect(l.Boards[0].X, c.Y, l.Boards[0].W, c.H)));
            MenuDraw.Fill(new UiRect(c.X - 5, c.Y - 5, c.W + 10, c.H + 10), UiSkin.Outline);
            MenuDraw.Fill(new UiRect(c.X - 4, c.Y - 4, c.W + 8, c.H + 8), UiSkin.Wood);
            MenuDraw.Fill(new UiRect(c.X - 4, c.Y - 4, c.W + 8, 1), UiSkin.WoodLight);
            MenuDraw.Fill(c, UiSkin.ShelfBack);
            for (int x = c.X + 77; x < c.Right - 20; x += 78) // 뒤판 널빤지 이음매
            {
                MenuDraw.Fill(new UiRect(x, c.Y, 1, c.H), UiSkin.ShelfSeam);
                MenuDraw.Fill(new UiRect(x + 1, c.Y, 1, c.H), UiSkin.ShelfShine);
            }
            MenuDraw.Fill(new UiRect(c.X, c.Y, c.W, 5), UiSkin.ShelfShade); // 위 판이 드리운 그늘
            for (int r = 0; r < CabinShopLayout.Rows; r++)
            {
                var b = l.Boards[r];
                if (b.Bottom + 6 <= c.Bottom) MenuDraw.Fill(new UiRect(c.X, b.Bottom, c.W, 6), UiSkin.ShelfShade);
                MenuDraw.Fill(new UiRect(b.X - 1, b.Y - 1, b.W + 2, b.H + 2), UiSkin.Outline);
                MenuDraw.Fill(b, UiSkin.Wood);
                MenuDraw.Fill(new UiRect(b.X, b.Y, b.W, 2), UiSkin.WoodLight);
                MenuDraw.Fill(new UiRect(b.X, b.Bottom - 4, b.W, 4), UiSkin.WoodDark);
                GladeGui.Big(l.Heads[r], heads[r], 14, UiSkin.AccentOnDark);
            }
            GladeGui.Big(l.SlotHead, heads[3], 14, UiSkin.AccentOnDark, TextAnchor.MiddleCenter);
            // 악기를 상점에서 찾는 사람이 많아(테스트 지적) 어디로 가야 하는지 쪽지로 붙여 둔다
            if (noteText != null) GladeGui.WrappedNote(l.InstrumentNote.X, l.InstrumentNote.Y, l.InstrumentNote.W, noteText, 0); // 악기를 다 가졌으면 안내가 없다
        }

        private void DrawItem(CabinShopLayout l, int i)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = MenuDraw.ToScreen(l.Items[i]);
            float s = MenuDraw.Scale;
            bool on = i == selected, hover = MenuDraw.ToScreen(l.Hits[i]).Contains(Event.current.mousePosition);
            if (on || hover) ResultFx.Glow(new Rect(r.x - 34 * s, r.y - 30 * s, r.width + 68 * s, r.height + 50 * s), UiSkin.Selected, on ? 2.6f : 1.1f);
            UiSkin.FootShadow(new Vector2(r.center.x, r.yMax - s), r.width * 0.7f);
            var tint = states[i] == ShopState.NeedsLevel ? LockedTint : states[i] == ShopState.UsedToday ? UsedTint : Color.white;
            // 그림 아래 여백만큼 내려 바닥이 선반에 닿게 한다
            PictureCache.DrawFit(new Rect(r.x, r.y + r.height * GroundGap(i), r.width, r.height), PictureCache.Get(Pictures[i]), tint);
            DrawTag(MenuDraw.ToScreen(l.Tags[i]), i, on);
        }

        // 물건 그림(256칸) 아래에 비어 있는 몫. 그림을 새로 그려 넣으면 다시 잰다.
        private static readonly float[] gaps = { 0.098f, 0.125f, 0.137f, 0.086f, 0.051f, 0.016f, 0.156f, 0.117f, 0.125f, 0.113f, 0.098f };
        private static float GroundGap(int i) { return gaps[i]; }

        // 선반 턱의 표: 단계 점(있으면) + 값(동전) / 자물쇠와 레벨 / 초록 "가진 것"
        private void DrawTag(Rect at, int i, bool on)
        {
            float s = MenuDraw.Scale, dots = maxSteps[i] > 0 ? (maxSteps[i] * 11 + 9) * s : 0;
            var st = states[i];
            bool buy = st == ShopState.CanBuy, locked = st == ShopState.NeedsLevel;
            var style = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float icon = buy || locked ? 14 * s : 0, tw = Hud.TextWidth(tags[i], style), w = tw + icon + 12 * s;
            float gap = dots > 0 ? 4 * s : 0, x = Mathf.Round(at.center.x - (dots + gap + w) / 2);
            if (dots > 0)
            {
                var d = new Rect(x, at.y, dots, at.height);
                UiSkin.Round(d, 7 * s, UiSkin.PanelFill);
                Dots(d.x + 5 * s, d.center.y, 9 * s, 11 * s, steps[i], maxSteps[i]);
                x += dots + gap;
            }
            var t = new Rect(x, at.y, w, at.height);
            UiSkin.Round(t, 7 * s, locked ? UiSkin.RoleLock : buy ? (on ? UiSkin.Selected : UiSkin.PanelFill) : UiSkin.SwitchOnEdge);
            if (buy) VillageGui.Icon(new Rect(t.x + 4 * s, t.y + 2 * s, 12 * s, 12 * s), VillageGui.CoinIcon, 1);
            else if (locked) PictureCache.DrawFit(new Rect(t.x + 5 * s, t.y + 2 * s, 11 * s, 12 * s), PictureCache.Get("Cabin/icon_lock"), Color.white);
            UiSkin.Label(new Rect(t.x + 5 * s + icon, t.y, tw + 3 * s, t.height), tags[i], style, locked ? UiSkin.RoleLockText : buy ? (affordable[i] ? UiSkin.Text : UiSkin.Warn) : UiSkin.TextOnDark);
        }

        /// <summary>단계 점: 올린 만큼 금빛으로 찬다("0/3단계" 글 대신).</summary>
        private static void Dots(float x, float cy, float size, float step, int filled, int max)
        {
            for (int i = 0; i < max; i++)
            {
                var o = new Rect(x + i * step, cy - size / 2, size, size);
                float t = size * 0.17f;
                UiSkin.Round(o, size / 2, UiSkin.SwitchOffEdge);
                UiSkin.Round(new Rect(o.x + t, o.y + t, size - 2 * t, size - 2 * t), size / 2 - t, i < filled ? UiSkin.AccentFill : UiSkin.PanelFill);
            }
        }

        // ---------- 고른 물건 ----------

        private void DrawCoins(UiRect r)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + 12, r.Y + 6, 16, 16)), VillageGui.CoinIcon, 2);
            GladeGui.Fit(new UiRect(r.X + 32, r.Y, r.W - 42, r.H), coins, UiSkin.Text, TextAnchor.MiddleLeft);
        }

        private void DrawPicked(CabinShopLayout l)
        {
            int i = selected;
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Name, names[i], 20, UiSkin.Accent, TextAnchor.MiddleCenter);
            var p = MenuDraw.ToScreen(l.Picture);
            float s = MenuDraw.Scale;
            UiSkin.FootShadow(new Vector2(p.center.x, p.yMax - 2 * s), p.width * 0.66f);
            PictureCache.DrawFit(new Rect(p.x, p.y + p.height * GroundGap(i), p.width, p.height), PictureCache.Get(Pictures[i]), Color.white);
            if (maxSteps[i] > 0 && Event.current.type == EventType.Repaint)
            {
                var r = MenuDraw.ToScreen(l.Pips);
                float step = 17 * s;
                Dots(r.center.x - (maxSteps[i] * step - 4 * s) / 2, r.center.y, 13 * s, step, steps[i], maxSteps[i]);
            }
            GladeGui.TwoLines(l.Desc, descs[i], UiSkin.Text);
            if (reasons[i] != null) GladeGui.Fit(l.Reason, reasons[i], UiSkin.Warn);

            bool locked = states[i] == ShopState.NeedsLevel;
            if (states[i] == ShopState.CanBuy) CabinRoomView.IconButton(l.Buy, buys[i], VillageGui.CoinIcon, 24, affordable[i] ? UiPart.ButtonGo : UiPart.ButtonLock, 18);
            else if (locked) CabinRoomView.IconButton(l.Buy, buys[i], "Cabin/icon_lock", 18, UiPart.ButtonLock, 16);
            else
            {
                // 이미 가진 것: 누를 것이 없으니 단추 대신 초록 글
                var r = MenuDraw.ToScreen(new UiRect(l.Buy.X + 24, l.Buy.Y + 11, l.Buy.W - 48, 26));
                UiSkin.Round(r, 12 * s, UiSkin.SwitchOnEdge);
                GladeGui.Fit(new UiRect(l.Buy.X + 30, l.Buy.Y + 11, l.Buy.W - 60, 26), buys[i], UiSkin.TextOnDark);
            }
        }
    }
}
