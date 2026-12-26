// 역할: 지도에서 여는 "누구를 초대할까요?" 창. 만났거나 흔적을 읽은 라비를 카드로 놓고, 고르면 어디에 언제 오는지와 드는 부품을 보여 준다.
// 붙이는 곳: 없음(평범한 클래스). WelcomeDesk가 들고 그리며, 고른 일을 돌려받는다.
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public enum WelcomePick { None = 0, Place = 1, Clear = 2, Close = 3 }

    public sealed class WelcomePicker
    {
        private static readonly Color Shade = new Color(0.03f, 0.05f, 0.04f, 0.62f);
        private static readonly Color Unmet = new Color(0.16f, 0.14f, 0.12f, 0.92f);   // 흔적만 읽은 라비는 그림자로
        private static readonly Color Asleep = new Color(1f, 1f, 1f, 0.45f);          // 지금은 초대할 수 없는 라비

        private readonly struct CostText
        {
            public readonly RanchPart Part;
            public readonly string Name, Count;
            public readonly bool Enough;
            public CostText(RanchPart part, string name, string count, bool enough) { Part = part; Name = name; Count = count; Enough = enough; }
        }

        private List<WelcomeOption> options = new List<WelcomeOption>();
        private readonly List<string> names = new List<string>();
        private readonly List<CostText> costs = new List<CostText>();
        private int index;
        private bool lumi, stickMoved, stale = true;
        private Language lang;
        private string titleText, subText, slotsText, pageText, whereText, whenText, messageText, goText, lumiText, lumiNote;
        private bool messageBad, met;

        public WelcomeOption Current { get { return options.Count > 0 ? options[Mathf.Clamp(index, 0, options.Count - 1)] : null; } }
        public bool Lumi { get { return lumi; } }

        public void Open(SaveData save)
        {
            index = 0;
            lumi = false;
            stickMoved = true; // 지도에서 누르고 있던 방향키가 그대로 넘어오지 않게
            Reload(save, null);
            // 이미 차린 라비가 아니라 지금 바로 초대할 수 있는 라비부터 고른 채 연다.
            for (int i = options.Count - 1; i >= 0; i--) if (options[i].Block == WelcomeBlock.None) index = i;
        }

        /// <summary>차리거나 치운 뒤 목록을 다시 읽는다. keep = 고른 채로 둘 라비.</summary>
        public void Reload(SaveData save, string keep)
        {
            options = WelcomeRules.Options(save);
            for (int i = 0; i < options.Count; i++) if (options[i].Spec.Id == keep) index = i;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, options.Count - 1));
            stale = true;
        }

        private bool CanGo(SaveData save)
        {
            var o = Current;
            return o != null && o.Block == WelcomeBlock.None && WelcomeRules.CanAfford(save, o.Spec, lumi);
        }

        public WelcomePick Update(SaveData save)
        {
            if (PlayInput.Back || PlayInput.Instrument) return WelcomePick.Close;
            var move = PlayInput.Move;
            if (move.sqrMagnitude < 0.16f) stickMoved = false;
            else if (!stickMoved)
            {
                stickMoved = true;
                Select(Mathf.Abs(move.x) >= Mathf.Abs(move.y) ? index + (move.x > 0 ? 1 : -1) : index + (move.y > 0 ? -WelcomeLayout.Columns : WelcomeLayout.Columns));
            }
            var o = Current;
            if (o == null) return WelcomePick.None;
            if (PlayInput.SwitchInstrument && o.Block != WelcomeBlock.Placed) ToggleLumi();
            if (!PlayInput.Interact && !PlayInput.Confirm) return WelcomePick.None;
            if (o.Block == WelcomeBlock.Placed) return WelcomePick.Clear;
            if (CanGo(save)) return WelcomePick.Place;
            AudioService.PlaySfx(SoundKeys.UiError); // 까닭은 오른쪽 칸에 늘 적혀 있다
            return WelcomePick.None;
        }

        private void ToggleLumi()
        {
            lumi = !lumi;
            stale = true;
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        private void Select(int i)
        {
            if (i < 0 || i >= options.Count || i == index) return;
            index = i;
            stale = true;
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        // 글은 고른 라비·가진 부품·언어가 바뀔 때만 만든다(매 프레임 글 합치기 금지).
        private void Rebuild(SaveData save)
        {
            var now = BrambleSong.Localization.Loc.Current;
            if (!stale && now == lang) return;
            stale = false;
            lang = now;
            titleText = Hud.Text("welcome.pick.title", "누구를 초대할까요?");
            subText = Hud.Text("welcome.pick.sub", "자리를 차리면 그 라비가 제시간에 꼭 와 있어요. 친구가 될 때까지 기다려요.");
            slotsText = Hud.Format("welcome.pick.slots", "자리 {0}/{1}", WelcomeRules.List(save).Count, WelcomeRules.Slots(save));
            pageText = Hud.Format("welcome.pick.page", "{0}/{1}쪽", Page + 1, Pages);
            names.Clear();
            foreach (var o in options) names.Add(HintText.MonsterName(o.Spec.Id));
            costs.Clear();
            var c = Current;
            if (c == null) return;
            met = c.Caught || ZoneMemoryRules.HasMet(save, c.Habitat, c.Zone, c.Spec.Id);
            whereText = HintText.HabitatName(c.Habitat) + " " + Hud.Text(ZoneRules.NameKey(c.Habitat, c.Zone), "");
            whenText = c.Spec.Times.Length == 0 ? Hud.Text("welcome.pick.anytime", "아무 때나 와 있어요") : Hud.Format("welcome.pick.when", "{0}에 와요", HintText.Times(c.Spec.Times));
            bool placed = c.Block == WelcomeBlock.Placed;
            bool showLumi = placed ? WelcomeRules.Of(save, c.Spec.Id).Lumi : lumi;
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart)))
            {
                int need = WelcomeRules.Need(c.Spec, p, showLumi);
                if (need == 0) continue;
                int have = RanchWorkRules.PartCount(save, p);
                costs.Add(new CostText(p, Hud.Text(RanchWorkRules.PartNameKey(p), p.ToString()), placed ? "" + need : have + "/" + need, placed || have >= need));
            }
            lumiText = Hud.Text("welcome.pick.lumi", "루미를 부르는 솜실과 결정 더 놓기");
            lumiNote = Hud.Format("welcome.pick.lumi_note", "색이 다른 루미일 확률이 {0}%에서 {1}%로 올라요",
                Mathf.RoundToInt((float)RanchRules.WildVariantChance * 100), Mathf.RoundToInt((float)WelcomeRules.LumiChance * 100));
            goText = placed ? Hud.Text("welcome.pick.clear", "자리 치우기") : Hud.Text("welcome.pick.go", "초대하기");
            BuildMessage(save, c);
        }

        private void BuildMessage(SaveData save, WelcomeOption o)
        {
            messageBad = true;
            switch (o.Block)
            {
                case WelcomeBlock.Placed:
                    messageBad = false;
                    messageText = Hud.Text("welcome.pick.placed", "자리를 차려 뒀어요. 치우면 놓은 부품을 모두 돌려받아요.");
                    return;
                case WelcomeBlock.NeedsInstrument:
                    messageText = Hud.Format("welcome.pick.instrument", "와도 부를 악기가 없어요. 먼저 공방에서 {0}을(를) 만들어요.", HintText.InstrumentName(o.Spec.LikedInstrument));
                    return;
                case WelcomeBlock.NoSlot:
                    messageText = WelcomeRules.Slots(save) < WelcomeRules.MaxSlots
                        ? Hud.Text("welcome.pick.no_slot", "자리를 모두 썼어요. 하나를 치우거나 목장을 키우면 더 차릴 수 있어요.")
                        : Hud.Text("welcome.pick.no_slot_max", "자리를 모두 썼어요. 하나를 치우면 새로 차릴 수 있어요.");
                    return;
                case WelcomeBlock.ZoneTaken:
                    messageText = Hud.Text("welcome.pick.zone_taken", "그 지역에는 이미 다른 라비의 자리가 있어요. 한 지역에 하나만 차릴 수 있어요.");
                    return;
            }
            if (!WelcomeRules.CanAfford(save, o.Spec, lumi))
            {
                messageText = PartsMessage(save, o);
                return;
            }
            if (o.Spec.RequiredCompanionId != null)
            {
                messageText = Hud.Format("welcome.pick.companion", "{0}과(와) 함께 가야 나와요. 동료로 데려가요.", HintText.MonsterName(o.Spec.RequiredCompanionId));
                messageBad = false;
                return;
            }
            if (!VillageRules.HasRanchRoom(save))
            {
                messageText = Hud.Text("welcome.pick.ranch_full", "목장이 가득 찼어요. 만나기 전에 자리를 비워 두면 좋아요.");
                return;
            }
            messageBad = false;
            messageText = Hud.Text("welcome.pick.ready", "날씨가 나빠도 와요. 놀라 달아나도 다음 날 다시 와요.");
        }

        // 무엇이 모자라고 어떻게 하면 생기는지까지 적는다. "부품이 모자라요"만으로는 작업대를 지어야 하는지, 기다리면 되는지 모른다.
        private string PartsMessage(SaveData save, WelcomeOption o)
        {
            var part = WelcomeRules.MissingPart(save, o.Spec, lumi);
            if (part == null) return "";
            var station = RanchWorkRules.RecipeOfPart(part.Value);
            string name = Hud.Text(RanchWorkRules.PartNameKey(part.Value), part.Value.ToString());
            if (RanchWorkRules.StationOf(save, station.Kind) != null)
                return Hud.Format("welcome.pick.parts", "{0}이(가) 모자라요. 목장에서 라비가 일하면 모여요. 맡긴 라비가 있는지 봐요.", name);
            if (save.LevelOf(BuildingId.Ranch) < station.RanchLevel)
                return Hud.Format("welcome.pick.parts_ranch", "{0}이(가) 모자라요. 목장을 {1}레벨로 키우면 만들 수 있어요.", name, station.RanchLevel);
            return Hud.Format("welcome.pick.parts_build", "{0}이(가) 모자라요. 목장 '일 맡기기'에서 '{1}' 작업대를 지어요.", name, BrambleSong.Village.WorkSection.StationName(station.Kind));
        }

        private int Page { get { return index / WelcomeLayout.PageSize; } }
        private int Pages { get { return Mathf.Max(1, (options.Count + WelcomeLayout.PageSize - 1) / WelcomeLayout.PageSize); } }

        public void Draw(SaveData save)
        {
            Rebuild(save);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var l = WelcomeLayout.For(w, h);
            MenuDraw.Backdrop(Shade);
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Title, titleText, 21, UiSkin.Accent);
            GladeGui.Fit(l.Slots, slotsText, UiSkin.Accent, TextAnchor.MiddleRight);
            GladeGui.Fit(l.Sub, subText, UiSkin.Dim, TextAnchor.MiddleLeft);
            if (VillageGui.Button(MenuDraw.ToScreen(l.Close), Hud.Text("village.close_short", "닫기"))) PlayInput.Click(ClickAction.Back);

            int first = Page * WelcomeLayout.PageSize;
            for (int i = 0; i < WelcomeLayout.PageSize && first + i < options.Count; i++)
            {
                DrawCard(l.Card[i], save, first + i);
                if (CabinRoomView.Pressed(l.Card[i])) Select(first + i);
            }
            if (Pages > 1)
            {
                GladeGui.Arrow(l.Prev, false);
                GladeGui.Arrow(l.Next, true);
                GladeGui.Fit(l.PageText, pageText, UiSkin.Dim);
                if (CabinRoomView.Pressed(l.Prev)) Select(Mathf.Max(0, first - WelcomeLayout.PageSize));
                if (CabinRoomView.Pressed(l.Next)) Select(Mathf.Min(options.Count - 1, first + WelcomeLayout.PageSize));
            }
            if (Current != null) DrawSide(l, save, Current);
            DrawKeys(w, h, save);
        }

        private void DrawCard(UiRect r, SaveData save, int i)
        {
            var o = options[i];
            GladeGui.Paper(r, i == index);
            if (Event.current.type != EventType.Repaint) return;
            bool known = o.Caught || ZoneMemoryRules.HasMet(save, o.Habitat, o.Zone, o.Spec.Id);
            bool can = o.Block == WelcomeBlock.None || o.Block == WelcomeBlock.Placed || o.Block == WelcomeBlock.NeedsParts;
            DrawFace(new UiRect(r.X + 21, r.Y + 8, 60, 60), o.Spec.Id, known, can);
            GladeGui.Fit(new UiRect(r.X + 5, r.Y + 73, r.W - 10, 18), names[i], can ? UiSkin.Text : UiSkin.Dim);
            var mark = MenuDraw.ToScreen(new UiRect(r.Right - 20, r.Y + 8, 12, 12));
            if (o.Block == WelcomeBlock.Placed) UiSkin.Icon(mark, UiIcon.Check, UiSkin.Good);
            else if (o.Block == WelcomeBlock.NeedsInstrument) UiSkin.Icon(mark, UiIcon.Lock, UiSkin.Dim);
            else if (o.Caught) UiSkin.Icon(mark, UiIcon.Heart, UiSkin.Accent);
        }

        private static void DrawFace(UiRect r, string species, bool known, bool can)
        {
            var tex = PictureCache.Get(LabiPickerScreen.FrontPath(species), LabiPickerScreen.AlertPath(species));
            PictureCache.DrawFit(MenuDraw.ToScreen(r), tex, !known ? Unmet : can ? Color.white : Asleep);
        }

        private void DrawSide(WelcomeLayout l, SaveData save, WelcomeOption o)
        {
            bool placed = o.Block == WelcomeBlock.Placed;
            GladeGui.Paper(l.Side, false);
            if (Event.current.type == EventType.Repaint)
            {
                DrawFace(l.Picture, o.Spec.Id, met, true);
                GladeGui.Big(l.Name, names[index], 17, UiSkin.Accent);
                for (int g = 0; g < o.Spec.Grade; g++) UiSkin.Icon(MenuDraw.ToScreen(new UiRect(l.Grade.X + g * 14, l.Grade.Y + 2, 12, 12)), UiIcon.Star, UiSkin.AccentFill);
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(l.Where.X, l.Where.Y + 3, 12, 12)), UiIcon.Pin, UiSkin.Accent);
                GladeGui.Fit(new UiRect(l.Where.X + 17, l.Where.Y, l.Where.W - 17, l.Where.H), whereText, UiSkin.Text, TextAnchor.MiddleLeft);
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(l.When.X, l.When.Y + 3, 12, 12)), UiIcon.Sun, UiSkin.Accent);
                GladeGui.Fit(new UiRect(l.When.X + 17, l.When.Y, l.When.W - 17, l.When.H), whenText, UiSkin.Text, TextAnchor.MiddleLeft);
                GladeGui.Head(l.CostHead.X, l.CostHead.Y, l.CostHead.W, placed ? Hud.Text("welcome.pick.cost_placed", "차려 놓은 부품") : Hud.Text("welcome.pick.cost", "자리에 놓을 부품"));
                for (int i = 0; i < costs.Count && i < l.Cost.Length; i++) DrawCost(l.Cost[i], costs[i]);
                MenuDraw.Wrapped(l.Message, messageText, messageBad ? UiSkin.Warn : UiSkin.Dim);
            }
            if (!placed)
            {
                GladeGui.Switch(l.Lumi, lumiText, lumi, false);
                GladeGui.Fit(l.LumiNote, lumiNote, UiSkin.Dim, TextAnchor.MiddleLeft);
                if (CabinRoomView.Pressed(l.Lumi)) PlayInput.Click(ClickAction.SwitchInstrument);
                bool can = CanGo(save);
                GladeGui.Go(l.Go, goText, false, can);
                if (can && CabinRoomView.Pressed(l.Go)) PlayInput.Click(ClickAction.Interact);
            }
            // 치우기는 창의 주 단추가 아니라 되돌리는 일이라 나무색 단추로 둔다.
            else if (VillageGui.Button(MenuDraw.ToScreen(new UiRect(l.Go.X, l.Go.Y + 4, l.Go.W, 34)), goText)) PlayInput.Click(ClickAction.Interact);
        }

        private static void DrawCost(UiRect r, CostText c)
        {
            MenuDraw.Fill(r, UiSkin.Line);
            MenuDraw.Fill(new UiRect(r.X + 1, r.Y + 1, r.W - 2, r.H - 2), UiSkin.SectionFill);
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + 4, r.Y + 5, 24, 24)), VillageGui.PartIcon(c.Part), 2);
            GladeGui.Fit(new UiRect(r.X + 31, r.Y + 1, r.W - 34, 16), c.Name, UiSkin.Text, TextAnchor.MiddleLeft);
            GladeGui.Fit(new UiRect(r.X + 31, r.Y + 16, r.W - 34, 16), c.Count, c.Enough ? UiSkin.Good : UiSkin.Warn, TextAnchor.MiddleLeft);
        }

        private void DrawKeys(int w, int h, SaveData save)
        {
            var o = Current;
            string move = PlayInput.KeyName("Move"), pick = Hud.Text("find.key.move", "옮기기"), close = Hud.Text("village.close_short", "닫기");
            string go = PlayInput.KeyName("Interact"), q = PlayInput.KeyName("SwitchInstrument"), lumiKey = Hud.Text("welcome.key.lumi", "루미 부르기");
            bool act = o != null && (o.Block == WelcomeBlock.Placed || CanGo(save)), lumiOn = o != null && o.Block != WelcomeBlock.Placed;
            int total = GladeGui.KeyWidth(move, pick) + GladeGui.KeyWidth("Esc", close) + (act ? GladeGui.KeyWidth(go, goText) : 0) + (lumiOn ? GladeGui.KeyWidth(q, lumiKey) : 0);
            int x = (w - total) / 2, y = h - 27;
            x = GladeGui.Key(x, y, move, pick);
            if (act) x = GladeGui.Key(x, y, go, goText);
            if (lumiOn) x = GladeGui.Key(x, y, q, lumiKey);
            GladeGui.Key(x, y, "Esc", close);
        }
    }
}
