// 역할: 떠돌이 상인 화면(화면 전체). 줄무늬 차양 아래 상인이 서 있고, 판매대에 놓인 물건 셋 가운데 고른 것 하나만 오른쪽 액자에 설명한다.
//       상인이 없는 날에는 빈 좌판에 다음에 오는 날을 적은 쪽지가 매달려 있다.
// 붙이는 곳: 없음 (일반 C# 클래스). PeddlerPanel이 그리고, 눌린 일을 받아 처리한다. 배치는 PeddlerStallLayout, 값·규칙은 PeddlerRules.
// 왜: 물건마다 작은 그림과 글줄뿐이라 알이 어떻게 생겼는지도 안 보였다(사용자 지적). 물건을 크게 놓고 글은 고른 것만 보인다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum PeddlerAction { None = 0, Buy = 1, Leave = 2 }

    public sealed class PeddlerStallView
    {
        private const string BackPath = "TitleArt/glade_bg";
        private const int Count = PeddlerRules.OfferCount;
        private static readonly Color BackTint = new Color(0.9f, 0.9f, 0.9f, 1f), PickGlow = new Color(1f, 0.86f, 0.5f, 1f);
        // 바구니에 담긴 재료 네 덩이의 자리(바구니 발치에서 잰 가운데, 바구니 너비 116 기준). 뒤에서 앞으로.
        private static readonly Vector2[] Heap = { new Vector2(-24, -58), new Vector2(22, -60), new Vector2(-2, -76), new Vector2(0, -46) };

        private PeddlerStallLayout layout;
        private int layoutW, layoutH;
        public int Selected { get; private set; }

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private bool here;
        private PeddlerOffer[] offers;
        private readonly string[] names = new string[Count], line1 = new string[Count], line2 = new string[Count], prices = new string[Count], hints = new string[Count], icons = new string[Count];
        private readonly bool[] sold = new bool[Count], ready = new bool[Count];
        private string title, coins, noteText, leaveText, buyText, soldText;
        private string hangHead, hangBig, hangDay, awayTitle, awayHead, bundleText, eggText;

        public string NameOf(int i) { return names[i]; }

        /// <summary>창을 열 때: 아직 살 수 있는 것을 먼저 골라 둔다. 알이 가장 눈에 띄는 물건이라 뒤에서부터 본다.</summary>
        public void Open(SaveData save)
        {
            Rebuild(save);
            Selected = Count - 1;
            if (!here) return;
            for (int i = Count - 1; i >= 0; i--)
                if (!sold[i]) { Selected = i; return; }
        }

        public void Rebuild(SaveData save)
        {
            title = VillageText.Get("village.peddler.name", "떠돌이 상인");
            coins = save.Coins.ToString();
            leaveText = VillageText.Get("cabin.leave", "나가기");
            here = PeddlerRules.IsHere(save.Day);
            if (!here) { BuildAway(save); return; }
            noteText = VillageText.Format("village.peddler.today", "오늘만 팔아요. {0}일 뒤에 새 물건을 가져와요", PeddlerRules.VisitEvery);
            buyText = VillageText.Get("village.peddler.buy", "사기");
            soldText = VillageText.Get("village.peddler.sold", "팔렸어요");
            offers = PeddlerRules.Offers(save, save.Day);
            for (int i = 0; i < Count; i++)
            {
                var o = offers[i];
                sold[i] = PeddlerRules.IsSold(save, i);
                prices[i] = o.Price.ToString();
                if (o.Kind == PeddlerOfferKind.Egg)
                {
                    int have = save.Ranch.Count + save.Eggs.Count, room = VillageRules.RanchCapacity(save);
                    names[i] = VillageText.Format("village.peddler.egg", "{0}의 알", VillageText.MonsterName(o.SpeciesId));
                    line1[i] = VillageText.Get("village.peddler.hatch", "내일 아침에 깨어나요");
                    line2[i] = sold[i] || have >= room
                        ? VillageText.Format("village.peddler.ranch", "목장 자리 {0}/{1}", have, room)
                        : VillageText.Format("village.peddler.ranch_next", "목장 자리 {0} → {1}/{2}", have, have + 1, room);
                }
                else
                {
                    int have = save.MaterialCount(o.Material);
                    string mat = VillageText.MaterialName(o.Material);
                    names[i] = VillageText.Format("village.peddler.bundle", "{0} 꾸러미 ({1}개)", mat, o.Amount);
                    line1[i] = sold[i] ? VillageText.Get("village.peddler.bundle_done", "창고에 넣었어요") : VillageText.Get("village.peddler.bundle_desc", "창고에 바로 들어가요");
                    line2[i] = sold[i] ? mat + " " + have : VillageText.Format("village.gain.range", "{0} {1} → {2}", mat, have, have + o.Amount);
                    icons[i] = VillageGui.MaterialIcon(o.Material);
                }
                var check = PeddlerRules.Check(save, o, i);
                ready[i] = check == PeddlerBuyResult.Bought;
                hints[i] = check == PeddlerBuyResult.RanchFull ? VillageText.BreedReason(BreedCheck.RanchFull)
                    : check == PeddlerBuyResult.NotEnoughCoins ? VillageText.Format("village.peddler.short", "멜이 {0} 부족해요", o.Price - save.Coins) : null;
            }
        }

        private void BuildAway(SaveData save)
        {
            int next = PeddlerRules.NextVisit(save.Day), left = next - save.Day;
            hangHead = VillageText.Get("village.peddler.next", "다음에 오는 날");
            hangBig = left == 1 ? VillageText.Get("village.peddler.tomorrow", "내일") : VillageText.Format("village.peddler.in_days", "{0}일 뒤", left);
            hangDay = VillageText.Format("village.peddler.on_day", "{0}일째 아침", next);
            awayTitle = VillageText.Format("village.peddler.every", "{0}일마다 와요", PeddlerRules.VisitEvery);
            awayHead = VillageText.Get("village.peddler.brings", "가져오는 물건");
            bundleText = VillageText.Get("village.peddler.brings_bundle", "재료 꾸러미");
            eggText = VillageText.Get("village.peddler.brings_egg", "라비 알");
        }

        public PeddlerAction Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = PeddlerStallLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            MenuDraw.Backdrop(UiSkin.GladeDusk); // 그림을 읽는 첫 프레임에 마을이 비쳐 번쩍이지 않게
            HudZones.NewLayer();
            PictureCache.DrawCover(MenuDraw.ToScreen(new UiRect(0, 0, w, h)), PictureCache.Get(BackPath), BackTint);
            // 뒤에서 앞으로: 기둥 → 상인 → 판매대 → 물건 → 차양
            DrawPost(l.LeftPost);
            DrawPost(l.RightPost);
            if (here) PictureCache.DrawFit(MenuDraw.ToScreen(l.Peddler), PictureCache.Get("Market/peddler"), Color.white);
            PictureCache.DrawFit(MenuDraw.ToScreen(l.Counter), PictureCache.Get("Market/counter"), Color.white);
            if (here) for (int i = 0; i < Count; i++) DrawGoods(l, i);
            else DrawHanging(l);
            PictureCache.DrawFit(MenuDraw.ToScreen(l.Awning), PictureCache.Get("Market/awning"), Color.white);
            GladeGui.Sign(l.SignX, l.SignY, title);
            WorkshopWallView.DrawCoins(l.Coins, coins);
            GladeGui.Frame(l.Frame);
            if (here)
            {
                GladeGui.Note(l.Note, noteText);
                DrawPicked(l);
            }
            else DrawAway(l);
            if (CabinRoomView.BackKey(w, h, leaveText)) return PeddlerAction.Leave;
            if (!here) return PeddlerAction.None;
            for (int i = 0; i < Count; i++)
                if (CabinRoomView.Pressed(l.Hits[i]) && i != Selected)
                {
                    Selected = i;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                }
            return ready[Selected] && CabinRoomView.Pressed(l.Go) ? PeddlerAction.Buy : PeddlerAction.None;
        }

        private static void DrawPost(UiRect r)
        {
            MenuDraw.Fill(new UiRect(r.X - 1, r.Y, r.W + 2, r.H), UiSkin.Outline);
            MenuDraw.Fill(r, UiSkin.WoodDark);
            MenuDraw.Fill(new UiRect(r.X + 2, r.Y, 5, r.H), UiSkin.Wood); // 왼쪽 위에서 오는 빛
        }

        private void DrawGoods(PeddlerStallLayout l, int i)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var hit = MenuDraw.ToScreen(l.Hits[i]);
            bool on = i == Selected, hover = hit.Contains(Event.current.mousePosition);
            if (on || hover) ResultFx.Glow(new Rect(hit.x - 20 * s, hit.y - 24 * s, hit.width + 40 * s, hit.height + 20 * s), PickGlow, on ? 2.2f : 1f);
            var foot = MenuDraw.ToScreen(new UiRect(l.FootX[i], l.FootY, 0, 0));
            if (offers[i].Kind == PeddlerOfferKind.Egg) DrawNest(foot.x, foot.y, s, !sold[i]);
            else DrawBasket(foot.x, foot.y, s, sold[i] ? null : icons[i]);
            DrawPrice(MenuDraw.ToScreen(l.Prices[i]), i, on);
        }

        /// <summary>재료를 담은 바구니. x = 가운데, y = 바닥, k = 화면 배율. icon이 없으면 다 팔려 빈 바구니.</summary>
        private static void DrawBasket(float x, float y, float k, string icon)
        {
            if (icon != null)
                foreach (var p in Heap) VillageGui.Icon(new Rect(x + (p.x - 24) * k, y + (p.y - 24) * k, 48 * k, 48 * k), icon, 8);
            PictureCache.DrawFit(new Rect(x - 60 * k, y - 56 * k, 120 * k, 60 * k), PictureCache.Get("Market/basket"), Color.white);
        }

        private static void DrawNest(float x, float y, float k, bool egg)
        {
            if (egg) PictureCache.DrawFit(new Rect(x - 41 * k, y - 118 * k, 82 * k, 102 * k), PictureCache.Get("Market/egg"), Color.white);
            PictureCache.DrawFit(new Rect(x - 64 * k, y - 46 * k, 128 * k, 50 * k), PictureCache.Get("Market/nest"), Color.white);
        }

        private void DrawPrice(Rect at, int i, bool on)
        {
            float s = MenuDraw.Scale;
            string text = sold[i] ? soldText : prices[i];
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float lead = sold[i] ? 0 : 22 * s, tw = Mathf.Min(Hud.TextWidth(text, st), at.width - lead - 22 * s), w = tw + lead + 22 * s;
            var t = new Rect(Mathf.Round(at.center.x - w / 2), at.y, w, at.height);
            UiSkin.Round(t, 11 * s, sold[i] ? UiSkin.RoleLockEdge : on ? UiSkin.AccentFill : UiSkin.Line);
            UiSkin.Round(new Rect(t.x + 1.3f * s, t.y + 1.3f * s, t.width - 2.6f * s, t.height - 2.6f * s), 9.7f * s, sold[i] ? UiSkin.RoleLock : on ? UiSkin.Selected : UiSkin.PanelFill);
            if (!sold[i]) VillageGui.Icon(new Rect(t.x + 10 * s, t.center.y - 9 * s, 18 * s, 18 * s), VillageGui.CoinIcon, 8);
            WorkshopWallView.FitScreen(new Rect(t.x + 11 * s + lead, t.y, tw + 3 * s, t.height), text, sold[i] ? UiSkin.RoleLockText : UiSkin.Text);
        }

        // ---------- 고른 물건 ----------

        private void DrawPicked(PeddlerStallLayout l)
        {
            int i = Selected;
            float s = MenuDraw.Scale;
            GladeGui.Big(l.Name, names[i], 22, UiSkin.Accent, TextAnchor.MiddleCenter);
            var p = MenuDraw.ToScreen(l.Picture);
            if (offers[i].Kind == PeddlerOfferKind.Egg)
            {
                var side = MenuDraw.ToScreen(l.PictureSide);
                ResultFx.Glow(new Rect(p.x - 10 * s, p.y - 16 * s, side.xMax - p.x + 20 * s, p.height + 40 * s), PickGlow, 1.6f);
                PictureCache.DrawFit(p, PictureCache.Get("Market/egg"), Color.white);
                PictureCache.DrawFit(side, PictureCache.Get(LabiPickerScreen.FrontPath(offers[i].SpeciesId), LabiPickerScreen.AlertPath(offers[i].SpeciesId)), Color.white); // 이 알에서 나올 라비
            }
            else
            {
                float cx = MenuDraw.ToScreen(l.Frame).center.x;
                ResultFx.Glow(new Rect(cx - 110 * s, p.y - 16 * s, 220 * s, p.height + 40 * s), PickGlow, 1.6f);
                DrawBasket(cx, p.yMax - 2 * s, s * 1.3f, icons[i]);
            }
            GladeGui.Fit(l.Line1, line1[i], UiSkin.Text);
            GladeGui.Fit(l.Line2, line2[i], UiSkin.Dim);
            if (sold[i])
            {
                // 이미 산 것: 누를 것이 없으니 단추 대신 초록 표
                var g = new UiRect(l.Go.X + 30, l.Go.Y + 8, l.Go.W - 60, 30);
                UiSkin.Round(MenuDraw.ToScreen(g), 14 * s, UiSkin.SwitchOnEdge);
                GladeGui.Fit(new UiRect(g.X + 8, g.Y, g.W - 16, g.H), soldText, UiSkin.TextOnDark);
                return;
            }
            DrawBigPrice(MenuDraw.ToScreen(l.Price), prices[i], hints[i] != null && ready[i] == false);
            CabinRoomView.IconButton(l.Go, buyText, null, 0, ready[i] ? UiPart.ButtonGo : UiPart.ButtonLock, 21);
            if (hints[i] != null) GladeGui.Fit(l.Hint, hints[i], UiSkin.Warn);
        }

        private static void DrawBigPrice(Rect r, string text, bool blocked)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var st = GladeGui.Round(text, 24, TextAnchor.MiddleLeft);
            float tw = Hud.TextWidth(text, st), x = r.center.x - (tw + 38 * s) / 2;
            VillageGui.Icon(new Rect(x, r.center.y - 15 * s, 30 * s, 30 * s), VillageGui.CoinIcon, 8);
            UiSkin.Label(new Rect(x + 38 * s, r.y, tw + 4 * s, r.height), text, st, blocked ? UiSkin.Warn : UiSkin.Accent);
        }

        // ---------- 상인이 없는 날 ----------

        private void DrawHanging(PeddlerStallLayout l)
        {
            var r = l.Hanging;
            // 차양 아래에서 내려온 줄 두 가닥에 쪽지가 매달린다(공중에 떠 보이지 않게)
            MenuDraw.Fill(new UiRect(r.X + 40, l.StringTop, 2, r.Y - l.StringTop + 6), UiSkin.WoodDark);
            MenuDraw.Fill(new UiRect(r.Right - 42, l.StringTop, 2, r.Y - l.StringTop + 6), UiSkin.WoodDark);
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            GladeGui.Fit(l.HangHead, hangHead, UiSkin.Dim);
            GladeGui.Big(l.HangBig, hangBig, 34, UiSkin.Accent, TextAnchor.MiddleCenter);
            GladeGui.Fit(l.HangDay, hangDay, UiSkin.Text);
        }

        private void DrawAway(PeddlerStallLayout l)
        {
            GladeGui.Big(l.Name, awayTitle, 22, UiSkin.Accent, TextAnchor.MiddleCenter);
            PictureCache.DrawFit(MenuDraw.ToScreen(l.AwayPicture), PictureCache.Get("Market/peddler"), Color.white);
            GladeGui.Head(l.AwayHead.X, l.AwayHead.Y, l.AwayHead.W, awayHead);
            VillageGui.Icon(MenuDraw.ToScreen(l.AwayBundle), VillageGui.MaterialIcon(CraftMaterial.Wood), 8);
            GladeGui.Fit(l.AwayBundleText, bundleText, UiSkin.Text);
            PictureCache.DrawFit(MenuDraw.ToScreen(l.AwayEgg), PictureCache.Get("Market/egg"), Color.white);
            GladeGui.Fit(l.AwayEggText, eggText, UiSkin.Text);
        }
    }
}
