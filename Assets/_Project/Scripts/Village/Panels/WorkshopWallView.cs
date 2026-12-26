// 역할: 악기 공방 화면(화면 전체). 벽에 악기를 걸어 두고, 고른 악기 하나만 오른쪽 액자에 크게 설명한다. 악보·공방 넓히기는 아래 단추로 연다.
// 붙이는 곳: 없음 (일반 C# 클래스). WorkshopPanel이 그리고, 눌린 일을 받아 처리한다. 배치·상태는 WorkshopLayout·WorkshopSlotRules.
// 왜: 악기마다 이름·설명·드는 것 줄이 이어져 글만 많았다(사용자 지적). 벽에는 그림만 두고 긴 글과 재료는 고른 것 하나만 보인다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum WorkshopAction { None = 0, Craft = 1, Refine = 2, CraftBell = 3, PickSound = 4, Songs = 5, Grow = 6, Leave = 7 }

    public sealed class WorkshopWallView
    {
        private const string BackPath = "LetterStory/window", LockPath = "Cabin/icon_lock", BellPath = "Cabin/item_bell";
        private const int Bell = WorkshopLayout.Bell, Slots = WorkshopLayout.Slots, Versions = InstrumentVersionRules.Count;
        // 벽 그림에는 못과 줄까지 들어 있다(공중에 떠 보이지 않게). 코드로 그린 임시 그림이라 새로 그리면 파일만 바꾼다.
        private static readonly string[] WallPictures = { "Workshop/wall_flute", "Workshop/wall_harp", "Workshop/wall_drum", BellPath };
        private static readonly Color BackTint = new Color(0.86f, 0.86f, 0.86f, 1f);
        private static readonly Color NotYet = new Color(0.52f, 0.5f, 0.52f, 1f);     // 아직 없는 악기는 그늘에 있는 것처럼 어둡게
        private static readonly Color LockedSound = new Color(0.62f, 0.6f, 0.58f, 0.8f);

        private WorkshopLayout layout;
        private int layoutW, layoutH;
        private bool layoutBell;

        /// <summary>고른 자리(0 피리, 1 하프, 2 북, 3 폭풍 방울)와 누른 소리 버전.</summary>
        public int Selected { get; private set; }
        public int PickedVersion { get; private set; }

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private bool bell, bellReady, canGrow, soundsOn;
        private readonly WorkshopSlotState[] states = new WorkshopSlotState[WorkshopLayout.Instruments];
        private readonly CostView[] costs = { new CostView(), new CostView(), new CostView(), new CostView() };
        private readonly string[] names = new string[Slots], tags = new string[Slots], descs = new string[Slots], gos = new string[Slots], ranges = new string[Slots];
        private readonly string[] nextRanges = new string[Slots], pictures = new string[Slots];
        private readonly int[] grades = new int[Slots], versions = new int[Slots];
        private readonly string[][] costNotes = new string[Slots][], shorts = new string[Slots][];
        private readonly string[] versionNames = new string[Versions];
        private readonly bool[] versionOpen = new bool[Versions];
        private string title, coins, soundText, songsText, growText, leaveText, hintText, newSongs, rangeText;

        public WorkshopWallView()
        {
            for (int i = 0; i < Slots; i++) { costNotes[i] = new string[WorkshopLayout.MaxCosts]; shorts[i] = new string[WorkshopLayout.MaxCosts]; }
        }

        /// <summary>창을 열 때: 지금 할 수 있는 것을 먼저 골라 둔다.</summary>
        public void Open(SaveData save)
        {
            Rebuild(save);
            Selected = bellReady ? Bell : WorkshopSlotRules.FirstPick(states, states.Length);
        }

        private static Instrument At(int i) { return WorkshopSlotRules.Order[i]; }
        public Instrument SelectedInstrument { get { return At(Selected); } }

        public void Rebuild(SaveData save)
        {
            title = VillageText.BuildingName(BuildingId.Workshop);
            coins = save.Coins.ToString();
            soundText = VillageText.Get("village.workshop.version", "소리");
            rangeText = VillageText.Get("workshop.range", "부르는 거리");
            leaveText = VillageText.Get("cabin.leave", "나가기");
            hintText = VillageText.Get("village.cost.red", "빨간 칸을 더 모아야 해요");
            int known = 0, pending = SongRules.PendingCraftCount(save);
            for (int i = 0; i < SongRules.All.Length; i++) if (SongRules.Known(save, SongRules.All[i])) known++;
            songsText = VillageText.Format("workshop.songs", "악보 {0}장", known);
            newSongs = pending > 0 ? "+" + pending : null; // 악보로 만들 가락이 있으면 단추 귀퉁이에 주홍 표
            canGrow = save.LevelOf(BuildingId.Workshop) < BuildingRules.MaxLevel;
            growText = VillageText.Get("workshop.grow", "공방 넓히기");
            soundsOn = InstrumentVersionRules.Enabled;
            for (int v = 1; v <= Versions; v++)
            {
                versionOpen[v - 1] = InstrumentVersionRules.IsOpen(save, v);
                versionNames[v - 1] = versionOpen[v - 1]
                    ? VillageText.Get("workshop.sound." + v, WorkshopPanel.VersionName(v))
                    : VillageText.Format("workshop.level", "공방 {0}레벨", InstrumentVersionRules.WorkshopLevelFor(v));
            }
            for (int i = 0; i < states.Length; i++) BuildInstrument(save, i);
            bell = StormQuestRules.BellCardVisible(save);
            bellReady = bell && StormQuestRules.CanCraftBell(save);
            if (bell) BuildBell(save);
            else if (Selected == Bell) Selected = 0; // 방울을 만들고 나면 벽에서 사라진다
        }

        private void BuildInstrument(SaveData save, int i)
        {
            var inst = At(i);
            var st = states[i] = WorkshopSlotRules.StateOf(save, inst);
            bool owned = WorkshopSlotRules.Owned(st);
            int grade = grades[i] = save.InstrumentGradeOf(inst);
            versions[i] = InstrumentVersionRules.Current(save, inst);
            names[i] = VillageText.InstrumentName(inst);
            pictures[i] = PictureOf(inst, owned ? versions[i] : InstrumentVersionRules.Wood);
            descs[i] = VillageText.Get("workshop.new_instrument", "이 소리를 좋아하는 라비를\n새로 부를 수 있어요");
            ranges[i] = VillageText.Format("workshop.tiles", "{0}칸", CallRules.RangeFor(grade));
            bool grows = owned && st != WorkshopSlotState.Done;
            nextRanges[i] = grows ? VillageText.Format("workshop.tiles", "{0}칸", CallRules.RangeFor(grade + 1)) : null;
            costs[i].Set(st == WorkshopSlotState.Done ? null : owned ? BuildingRules.InstrumentGradeCost(inst, grade + 1) : BuildingRules.InstrumentCost(inst), save);
            CostTexts(i);
            switch (st)
            {
                case WorkshopSlotState.LockedCraft:
                    tags[i] = VillageText.Format("workshop.level", "공방 {0}레벨", BuildingRules.WorkshopLevelFor(inst));
                    gos[i] = VillageText.Format("village.workshop.needs_level", "공방 {0}레벨에서 만들어요", BuildingRules.WorkshopLevelFor(inst));
                    break;
                case WorkshopSlotState.CanCraft:
                    tags[i] = VillageText.Get("workshop.can_craft", "만들 수 있어요");
                    gos[i] = VillageText.Get("village.workshop.craft", "만들기");
                    break;
                case WorkshopSlotState.ShortCraft:
                    tags[i] = VillageText.Get("workshop.gathering", "재료 모으는 중");
                    gos[i] = VillageText.Get("village.workshop.craft", "만들기");
                    break;
                case WorkshopSlotState.LockedRefine:
                    gos[i] = VillageText.Format("shop.state.needs_level", "목동 Lv{0} 필요", ShepherdLevelRules.LevelForGrade(grade + 1));
                    break;
                case WorkshopSlotState.Done:
                    gos[i] = BuildingRules.RefineOpen ? VillageText.Get("village.workshop.grade_max", "가장 높은 등급이에요") : null;
                    break;
                default:
                    gos[i] = VillageText.Get("village.workshop.upgrade", "다듬기");
                    break;
            }
        }

        private void BuildBell(SaveData save)
        {
            names[Bell] = VillageText.Get("storm.bell.name", "폭풍 방울");
            descs[Bell] = VillageText.Get("storm.bell.desc", "폭풍이 오는 날과 서식지를 울려서 알려 줘요");
            pictures[Bell] = BellPath;
            gos[Bell] = VillageText.Get("village.workshop.craft", "만들기");
            int have = StormQuestRules.FeatherCount(save);
            string feathers = VillageText.Format("storm.bell.feathers", "깃털 {0}/{1}", have, StormQuestRules.FeathersNeeded);
            tags[Bell] = bellReady ? VillageText.Get("workshop.can_craft", "만들 수 있어요") : feathers;
            costs[Bell].Clear();
            costs[Bell].Add("clue.feather", VillageText.Get("storm.feather", "폭풍매 깃털"), have, StormQuestRules.FeathersNeeded);
            costs[Bell].AddItems(StormQuestRules.BellCost(), save); // 멜은 들지 않는다
            CostTexts(Bell);
        }

        private void CostTexts(int i)
        {
            for (int c = 0; c < costs[i].Count; c++)
            {
                costNotes[i][c] = VillageText.CostReason(costs[i], c);
                shorts[i][c] = costs[i].Enough[c] ? null : VillageText.Format("village.cost.short", "{0} 부족", costs[i].Short[c]);
            }
        }

        /// <summary>고른 소리에 맞는 악기 그림(전자: 건반·일렉 기타, 신시사이저).</summary>
        internal static string PictureOf(Instrument inst, int version)
        {
            if (version >= InstrumentVersionRules.Synth) return "Workshop/item_synth";
            if (version == InstrumentVersionRules.Electric) return inst == Instrument.Harp ? "Workshop/item_guitar" : "Workshop/item_keyboard";
            return inst == Instrument.Drum ? "Workshop/item_drum" : inst == Instrument.Harp ? "Workshop/item_harp" : "Workshop/item_flute";
        }

        /// <summary>악보·공방 넓히기 창 뒤에 까는 같은 방(어둡게).</summary>
        public static void DrawBack(float bright)
        {
            MenuDraw.Backdrop(UiSkin.ShelfSeam); // 그림을 읽는 첫 프레임에 마을이 비쳐 번쩍이지 않게
            HudZones.NewLayer();
            var tint = BackTint * bright;
            tint.a = 1f;
            PictureCache.DrawCover(MenuDraw.ToScreen(new UiRect(0, 0, MenuDraw.LogicalWidth, MenuDraw.LogicalHeight)), PictureCache.Get(BackPath), tint);
        }

        public WorkshopAction Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h || layoutBell != bell) layout = WorkshopLayout.For(layoutW = w, layoutH = h, layoutBell = bell);
            var l = layout;
            DrawBack(1f);
            DrawBoard(l.Board);
            if (bell) DrawShelf(l.Shelf);
            int count = bell ? Slots : Slots - 1;
            for (int i = 0; i < count; i++) DrawSlot(l, i);
            GladeGui.Sign(l.SignX, l.SignY, title);
            DrawCoins(l.Coins, coins);
            CabinRoomView.IconButton(l.Songs, songsText, "Workshop/icon_sheet", 20, UiPart.Button, 16);
            if (newSongs != null) GladeGui.NewTag(l.Songs.Right - 34, l.Songs.Y - 5, newSongs, 18);
            if (canGrow) CabinRoomView.IconButton(l.Grow, growText, "Workshop/icon_up", 20, UiPart.Button, 16);
            DrawPicked(l);
            bool leave = CabinRoomView.BackKey(w, h, leaveText);
            DrawCostNote(l);

            for (int i = 0; i < count; i++)
                if (CabinRoomView.Pressed(l.Hits[i]) && i != Selected)
                {
                    Selected = i;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                }
            if (leave) return WorkshopAction.Leave;
            if (CabinRoomView.Pressed(l.Songs)) return WorkshopAction.Songs;
            if (canGrow && CabinRoomView.Pressed(l.Grow)) return WorkshopAction.Grow;
            if (ShowsSounds)
                for (int v = 1; v <= Versions; v++)
                    if (versionOpen[v - 1] && CabinRoomView.Pressed(l.Medals[v - 1]) && versions[Selected] != v)
                    {
                        PickedVersion = v;
                        return WorkshopAction.PickSound;
                    }
            if (Ready && CabinRoomView.Pressed(l.Go))
                return Selected == Bell ? WorkshopAction.CraftBell : WorkshopSlotRules.Owned(states[Selected]) ? WorkshopAction.Refine : WorkshopAction.Craft;
            return WorkshopAction.None;
        }

        private bool Ready { get { return Selected == Bell ? bellReady : WorkshopSlotRules.Ready(states[Selected]); } }
        private bool OwnsSelected { get { return Selected != Bell && WorkshopSlotRules.Owned(states[Selected]); } }
        private bool ShowsSounds { get { return soundsOn && OwnsSelected; } }

        // ---------- 벽 ----------

        /// <summary>널빤지를 댄 벽(수집 기록 진열장도 같이 쓴다).</summary>
        internal static void DrawBoard(UiRect c, int firstSeam = 73, int seamStep = 74)
        {
            HudZones.Mark(MenuDraw.ToScreen(c));
            MenuDraw.Fill(new UiRect(c.X - 7, c.Y - 7, c.W + 14, c.H + 14), UiSkin.Outline);
            MenuDraw.Fill(new UiRect(c.X - 6, c.Y - 6, c.W + 12, c.H + 12), UiSkin.Wood);
            MenuDraw.Fill(new UiRect(c.X - 6, c.Y - 6, c.W + 12, 2), UiSkin.WoodLight);
            MenuDraw.Fill(c, UiSkin.WallBoard);
            for (int x = c.X + firstSeam; x < c.Right - 20; x += seamStep) // 널빤지 이음매. 글과 겹치면 부르는 쪽이 자리를 옮긴다
            {
                MenuDraw.Fill(new UiRect(x, c.Y, 1, c.H), UiSkin.ShelfSeam);
                MenuDraw.Fill(new UiRect(x + 1, c.Y, 1, c.H), UiSkin.WallShine);
            }
            MenuDraw.Fill(new UiRect(c.X, c.Y, c.W, 5), UiSkin.ShelfShade); // 위 테가 드리운 그늘
        }

        private static void DrawShelf(UiRect b)
        {
            MenuDraw.Fill(new UiRect(b.X, b.Bottom, b.W, 5), UiSkin.ShelfShade);
            MenuDraw.Fill(new UiRect(b.X - 1, b.Y - 1, b.W + 2, b.H + 2), UiSkin.Outline);
            MenuDraw.Fill(b, UiSkin.Wood);
            MenuDraw.Fill(new UiRect(b.X, b.Y, b.W, 2), UiSkin.WoodLight);
            MenuDraw.Fill(new UiRect(b.X, b.Bottom - 3, b.W, 3), UiSkin.WoodDark);
        }

        private void DrawSlot(WorkshopLayout l, int i)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var r = MenuDraw.ToScreen(l.Pictures[i]);
            bool on = i == Selected, hover = MenuDraw.ToScreen(l.Hits[i]).Contains(Event.current.mousePosition);
            if (on || hover) ResultFx.Glow(new Rect(r.x - 10 * s, r.y - 6 * s, r.width + 20 * s, r.height + 24 * s), UiSkin.Selected, on ? 2.4f : 1f);
            bool have = i == Bell ? bellReady : WorkshopSlotRules.Owned(states[i]) || states[i] == WorkshopSlotState.CanCraft;
            PictureCache.DrawFit(r, PictureCache.Get(WallPictures[i]), have ? Color.white : NotYet);
            GladeGui.Big(l.Names[i], names[i], i == Bell ? 15 : 20, UiSkin.AccentOnDark, TextAnchor.MiddleCenter);
            if (i != Bell && WorkshopSlotRules.Owned(states[i])) DrawGradeTag(MenuDraw.ToScreen(l.Tags[i]), grades[i], on);
            else DrawTextTag(MenuDraw.ToScreen(l.Tags[i]), tags[i], i != Bell && states[i] == WorkshopSlotState.LockedCraft, on);
        }

        private static void DrawGradeTag(Rect at, int grade, bool on)
        {
            if (!BuildingRules.RefineOpen) return;
            float s = MenuDraw.Scale, w = (BuildingRules.MaxInstrumentGrade * 13 + 11) * s;
            var t = new Rect(Mathf.Round(at.center.x - w / 2), at.y + 2 * s, w, 16 * s);
            UiSkin.Round(t, 8 * s, on ? UiSkin.Selected : UiSkin.PanelFill);
            DrawPips(t.x + 7 * s, t.center.y, grade, BuildingRules.MaxInstrumentGrade);
        }

        /// <summary>단계 동그라미. x·centerY는 화면 픽셀, 한 칸은 13(논리 픽셀).</summary>
        internal static void DrawPips(float x, float centerY, int filled, int count)
        {
            float s = MenuDraw.Scale;
            for (int i = 0; i < count; i++)
            {
                var o = new Rect(x + i * 13 * s, centerY - 5 * s, 10 * s, 10 * s);
                UiSkin.Round(o, 5 * s, UiSkin.SwitchOffEdge);
                UiSkin.Round(new Rect(o.x + 1.6f * s, o.y + 1.6f * s, o.width - 3.2f * s, o.height - 3.2f * s), 3.4f * s, i < filled ? UiSkin.AccentFill : UiSkin.PanelFill);
            }
        }

        private static void DrawTextTag(Rect at, string text, bool locked, bool on)
        {
            float s = MenuDraw.Scale, lead = locked ? 15 * s : 0;
            var st = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float tw = Mathf.Min(Hud.TextWidth(text, st), at.width - lead - 14 * s), w = tw + lead + 14 * s;
            var t = new Rect(Mathf.Round(at.center.x - w / 2), at.y, w, at.height);
            UiSkin.Round(t, 9 * s, locked ? UiSkin.RoleLock : on ? UiSkin.Selected : UiSkin.PanelFill);
            if (locked) PictureCache.DrawFit(new Rect(t.x + 6 * s, t.y + 4 * s, 11 * s, 12 * s), PictureCache.Get(LockPath), Color.white);
            FitScreen(new Rect(t.x + 6 * s + lead, t.y, tw + 3 * s, t.height), text, locked ? UiSkin.RoleLockText : UiSkin.Text);
        }

        // ---------- 고른 악기 ----------

        internal static void DrawCoins(UiRect r, string coins)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + 12, r.Y + 6, 16, 16)), VillageGui.CoinIcon, 2);
            GladeGui.Fit(new UiRect(r.X + 32, r.Y, r.W - 42, r.H), coins, UiSkin.Text, TextAnchor.MiddleLeft);
        }

        private void DrawPicked(WorkshopLayout l)
        {
            int i = Selected;
            float s = MenuDraw.Scale;
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Name, names[i], 22, UiSkin.Accent, TextAnchor.MiddleCenter);
            var p = MenuDraw.ToScreen(OwnsSelected ? l.Picture : l.BigPicture);
            UiSkin.FootShadow(new Vector2(p.center.x, p.yMax - 3 * s), p.width * 0.6f);
            PictureCache.DrawFit(p, PictureCache.Get(pictures[i]), Color.white);
            if (OwnsSelected)
            {
                DrawRange(MenuDraw.ToScreen(l.Range), ranges[i], nextRanges[i]);
                if (soundsOn) DrawSounds(l, i);
            }
            else GladeGui.TwoLines(l.Desc, descs[i], UiSkin.Text);

            var cost = costs[i];
            for (int c = 0; c < cost.Count; c++) DrawCost(l.Cost(c, cost.Count), cost, c, shorts[i][c]);
            DrawGo(l, i);
        }

        private void DrawGo(WorkshopLayout l, int i)
        {
            if (gos[i] == null) return;
            var st = i == Bell ? (bellReady ? WorkshopSlotState.CanCraft : WorkshopSlotState.ShortCraft) : states[i];
            if (st == WorkshopSlotState.Done)
            {
                // 다 다듬은 것: 누를 것이 없으니 단추 대신 초록 글
                var g = new UiRect(l.Go.X + 20, l.Go.Y + 8, l.Go.W - 40, 28);
                UiSkin.Round(MenuDraw.ToScreen(g), 13 * MenuDraw.Scale, UiSkin.SwitchOnEdge);
                GladeGui.Fit(new UiRect(g.X + 8, g.Y, g.W - 16, g.H), gos[i], UiSkin.TextOnDark);
                return;
            }
            bool locked = st == WorkshopSlotState.LockedCraft || st == WorkshopSlotState.LockedRefine, ready = WorkshopSlotRules.Ready(st);
            CabinRoomView.IconButton(l.Go, gos[i], locked ? LockPath : null, 18, ready ? UiPart.ButtonGo : UiPart.ButtonLock, locked ? 16 : 20);
            // 여러 개가 모자라도 한 줄이면 된다. 무엇이 몇 개 모자란지는 빨간 칸마다 적혀 있다(이름을 늘어놓으면 잘린다는 지적)
            if (WorkshopSlotRules.Short(st)) GladeGui.Fit(l.Hint, hintText, UiSkin.Warn);
        }

        // "부르는 거리 9칸 → 11칸"
        private void DrawRange(Rect r, string now, string next)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            var big = GladeGui.Round(now, 18, TextAnchor.MiddleLeft);
            float a = Hud.TextWidth(rangeText, st), b = Hud.TextWidth(now, big), c = next != null ? Hud.TextWidth(next, GladeGui.Round(next, 18, TextAnchor.MiddleLeft)) : 0;
            float gap = 7 * s, arrow = next != null ? 16 * s + 2 * gap : 0, x = r.center.x - (a + gap + b + arrow + c) / 2;
            UiSkin.Label(new Rect(x, r.y, a + 2 * s, r.height), rangeText, st, UiSkin.Text);
            x += a + gap;
            UiSkin.Label(new Rect(x, r.y, b + 2 * s, r.height), now, GladeGui.Round(now, 18, TextAnchor.MiddleLeft), UiSkin.Accent);
            if (next == null) return;
            x += b + gap;
            float cy = Mathf.Round(r.center.y);
            UiSkin.Fill(new Rect(x, cy - s, 10 * s, 2 * s), UiSkin.RoleGo);
            for (int k = 0; k < 6; k++) UiSkin.Fill(new Rect(x + (10 + k) * s, cy - (6 - k) * s, s, (12 - 2 * k) * s), UiSkin.RoleGo);
            x += 16 * s + gap;
            UiSkin.Label(new Rect(x, r.y, c + 2 * s, r.height), next, GladeGui.Round(next, 18, TextAnchor.MiddleLeft), UiSkin.Good);
        }

        private void DrawSounds(WorkshopLayout l, int i)
        {
            GladeGui.Head(l.SoundHead.X, l.SoundHead.Y, l.SoundHead.W, soundText);
            float s = MenuDraw.Scale;
            for (int v = 0; v < Versions; v++)
            {
                var r = MenuDraw.ToScreen(l.Medals[v]);
                bool on = versions[i] == v + 1, open = versionOpen[v];
                float t = (on ? 3 : 2) * s, rad = r.width / 2;
                if (on) ResultFx.Glow(new Rect(r.x - 9 * s, r.y - 9 * s, r.width + 18 * s, r.height + 18 * s), UiSkin.AccentFill, 0.9f);
                UiSkin.Round(r, rad, on ? UiSkin.AccentFill : open ? UiSkin.WoodLight : UiSkin.RoleLockEdge);
                UiSkin.Round(new Rect(r.x + t, r.y + t, r.width - 2 * t, r.height - 2 * t), rad - t,
                    on ? UiSkin.Selected : !open ? UiSkin.RoleLock : r.Contains(Event.current.mousePosition) ? UiSkin.KeyFaceHover : UiSkin.PanelFill);
                PictureCache.DrawFit(new Rect(r.x + 8 * s, r.y + 8 * s, r.width - 16 * s, r.height - 16 * s), PictureCache.Get(PictureOf(At(i), v + 1)), open ? Color.white : LockedSound);
                if (!open) PictureCache.DrawFit(new Rect(r.xMax - 15 * s, r.yMax - 16 * s, 15 * s, 16 * s), PictureCache.Get(LockPath), Color.white);
                GladeGui.Fit(l.MedalTexts[v], versionNames[v], on ? UiSkin.Accent : open ? UiSkin.Text : UiSkin.Dim);
            }
        }

        /// <summary>드는 것 한 칸. 모자라면 빨간 칸에 몇 개 모자란지 적는다.</summary>
        internal static void DrawCost(UiRect r, CostView cost, int c, string lack)
        {
            float s = MenuDraw.Scale;
            if (lack != null)
            {
                var sr = MenuDraw.ToScreen(r);
                UiSkin.Round(sr, 7 * s, UiSkin.Warn);
                UiSkin.Round(new Rect(sr.x + 1.5f * s, sr.y + 1.5f * s, sr.width - 3 * s, sr.height - 3 * s), 5.5f * s, VillageGui.WarnFill);
            }
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + (r.W - 24) / 2, r.Y + 4, 24, 24)), cost.Icons[c]);
            GladeGui.Fit(new UiRect(r.X + 2, r.Y + 28, r.W - 4, 16), cost.Counts[c], lack != null ? UiSkin.Text : UiSkin.Good);
            if (lack != null) GladeGui.Fit(new UiRect(r.X + 2, r.Y + 42, r.W - 4, 16), lack, UiSkin.Warn);
        }

        // 재료 칸에 마우스를 올리면 이름과 어디서 얻는지를 쪽지로 띄운다. 늘 적어 두면 다시 글만 많아진다.
        private void DrawCostNote(WorkshopLayout l)
        {
            if (Event.current.type != EventType.Repaint) return;
            var cost = costs[Selected];
            for (int c = 0; c < cost.Count; c++)
            {
                if (!MenuDraw.ToScreen(l.Cost(c, cost.Count)).Contains(Event.current.mousePosition)) continue;
                HudZones.BeginAllowEdge(); // 액자 위에 잠깐 겹쳐 뜨는 쪽지다
                GladeGui.WrappedNote(l.Costs.X, l.Costs.Y - 56, l.Costs.W, costNotes[Selected][c], 0);
                HudZones.EndAllowEdge();
                return;
            }
        }

        internal static void FitScreen(Rect r, string text, Color color)
        {
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            int full = st.fontSize;
            while (st.fontSize > full * 0.6f && Hud.TextWidth(text, st) > r.width) st.fontSize--;
            UiSkin.Label(r, text, st, color);
            st.fontSize = full; // 스타일은 다른 글과 같이 쓴다
        }
    }
}
