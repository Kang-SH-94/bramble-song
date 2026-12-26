// 역할: 부화장 화면(화면 전체). 나무 선반 위 칸에 품은 알(둥지 셋), 아래 칸에 자라는 새끼, 오른쪽 액자에 짝짓기.
// 붙이는 곳: 없음 (일반 C# 클래스). NurseryPanel이 그리고, 눌린 일을 받아 처리한다. 배치는 NurseryLayout, 고르는 규칙은 NurseryPairs.
// 왜: 예전 창은 알도 새끼도 글 줄뿐이고, 누구와 누구가 짝이 되는지 골라 보기 전에는 알 수 없었다(사용자 지적).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum NurseryAction { None = 0, Breed = 1, Grow = 2, Leave = 3 }

    public sealed class NurseryShelfView
    {
        private const string BackPath = "Nursery/barn", NestBack = "Nursery/nest_back", NestFront = "Nursery/nest_front";
        private const float BackBright = 0.6f, EggH = 88f;
        private static readonly Color Faded = new Color(0.72f, 0.7f, 0.68f, 0.5f); // 오늘 짝이 안 되는 라비
        private static readonly Color EggGlow = new Color(1f, 0.89f, 0.6f);

        private NurseryLayout layout;
        private int layoutW, layoutH, stamp = int.MinValue;
        private readonly NurseryPairs pairs = new NurseryPairs();
        private readonly List<MonsterInstance> choices = new List<MonsterInstance>();
        private string species;
        private int fatherId = -1, motherId = -1, kindPage, rowPage, kidPage;
        private LabiGender listing = LabiGender.None; // 부모 바꾸기 목록이 열린 쪽(None이면 종 카드)

        public MonsterInstance Father { get; private set; }
        public MonsterInstance Mother { get; private set; }
        /// <summary>하루가 저물수록 1에 가까워진다(0~1). 알이 더 밝고 자주 흔들린다. NurseryPanel이 그리기 전에 넣는다.</summary>
        public float Warmth;

        // 글과 그림 이름은 저장 값이나 고른 것이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private sealed class Face
        {
            public string Picture, Fallback, Name, Line, Note;
            public bool Male, Lumi, On, Off;
        }

        private readonly Face[] parents = { new Face(), new Face() };
        private readonly List<Face> cards = new List<Face>(), rows = new List<Face>(), kids = new List<Face>();
        private readonly string[] eggPictures = new string[NurseryLayout.Nests], eggNames = new string[NurseryLayout.Nests];
        private readonly int[] kidGrown = new int[NurseryLayout.KidsPerPage];
        private readonly string[] counts = new string[NurseryLayout.CardsPerPage * 2];
        private string title, coins, eggHead, eggMore, eggWhen, kidHead, kidNote, kidEmpty, growText, leaveText, pairTitle, swapText, pickText, backText;
        private string gainText, gainAttack, gainHp, gainLumi, listName, goText, lumiText, pagesKinds, pagesRows, pagesKids, nobodyText;
        private int kindPages, rowPages, kidPages, cardFrom, rowFrom;
        private bool canGrow, ready;

        public void Open(SaveData save)
        {
            species = null;
            fatherId = motherId = -1;
            kindPage = rowPage = kidPage = 0;
            listing = LabiGender.None;
            stamp = int.MinValue;
            Rebuild(save);
        }

        /// <summary>방금 짝지은 두 라비는 오늘 쉬니, 그 종에 다른 짝이 있으면 그 둘을 골라 둔다.</summary>
        public void EggLaid()
        {
            fatherId = motherId = -1;
            stamp = int.MinValue;
        }

        /// <summary>부모 바꾸기 목록이 열려 있으면 그것만 닫는다.</summary>
        public bool StepBack()
        {
            if (listing == LabiGender.None) return false;
            listing = LabiGender.None;
            stamp = int.MinValue;
            return true;
        }

        // ---------- 글 만들기 ----------

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save);
            if (now == stamp) return;
            stamp = now;
            pairs.Rebuild(save);
            if (pairs.Kinds.FindIndex(k => k.SpeciesId == species) < 0) { species = pairs.Kinds.Count > 0 ? pairs.Kinds[0].SpeciesId : null; kindPage = 0; }
            Father = PickParent(save, LabiGender.Male, ref fatherId);
            Mother = PickParent(save, LabiGender.Female, ref motherId);
            Labels(save);
            BuildEggs(save);
            BuildKids();
            BuildParent(save, 0, Father, LabiGender.Male);
            BuildParent(save, 1, Mother, LabiGender.Female);
            BuildGain(save);
            if (listing == LabiGender.None) BuildCards(); else BuildRows(save);
        }

        // 고른 부모가 아직 있으면 그대로, 없으면 가장 센 라비(오늘 되는 라비 먼저)
        private MonsterInstance PickParent(SaveData save, LabiGender gender, ref int id)
        {
            if (species == null) return null;
            NurseryPairs.Fill(save, species, gender, choices);
            foreach (var m in choices) if (m.Id == id) return m;
            var best = choices.Count > 0 ? choices[0] : null;
            id = best != null ? best.Id : -1;
            return best;
        }

        private void Labels(SaveData save)
        {
            title = VillageText.BuildingName(BuildingId.Nursery);
            coins = save.Coins.ToString();
            growText = VillageText.Get("nursery.grow", "부화장 넓히기");
            canGrow = save.LevelOf(BuildingId.Nursery) < BuildingRules.MaxLevel;
            leaveText = VillageText.Get("cabin.leave", "나가기");
            pairTitle = VillageText.Get("village.tab.breed", "짝짓기");
            swapText = VillageText.Get("nursery.swap", "바꾸기");
            pickText = VillageText.Get("nursery.pick", "라비 고르기");
            backText = VillageText.Get("nursery.back_to_kinds", "다른 라비");
            lumiText = VillageText.Get("nursery.lumi", "루미");
            nobodyText = VillageText.Get("nursery.nobody", "짝을 지을 라비가 아직 없어요");
        }

        private void BuildEggs(SaveData save)
        {
            int n = save.Eggs.Count;
            eggHead = VillageText.Format("village.nursery.eggs", "품은 알 {0}개", n);
            eggWhen = VillageText.Get("nursery.egg_when", "내일 아침에 깨요");
            // 세 개 제한이 생기기 전 저장에는 알이 더 있을 수 있다. 버리지 않고 모두 깨어난다.
            eggMore = n > NurseryLayout.Nests ? VillageText.Format("nursery.eggs_more", "알 {0}개도 내일 아침에 깨요", n - NurseryLayout.Nests) : null;
            for (int i = 0; i < NurseryLayout.Nests; i++)
            {
                bool has = i < n;
                eggPictures[i] = has ? "Nursery/egg_" + save.Eggs[i].SpeciesId : null;
                eggNames[i] = has ? VillageText.MonsterName(save.Eggs[i].SpeciesId) : null;
            }
        }

        private void BuildKids()
        {
            int n = pairs.Kids.Count;
            kidHead = VillageText.Format("nursery.kids", "자라는 새끼 {0}", n);
            kidNote = VillageText.Get("nursery.kids_note", "다 크면 짝짓기·동료·일을 할 수 있어요");
            kidEmpty = VillageText.Get("nursery.kids_empty", "알에서 깬 새끼가 여기서 자라요");
            kidPages = NurseryPairs.PageCount(n, NurseryLayout.KidsPerPage);
            kidPage = Mathf.Clamp(kidPage, 0, kidPages - 1);
            pagesKids = (kidPage + 1) + " / " + kidPages;
            kids.Clear();
            for (int i = kidPage * NurseryLayout.KidsPerPage; i < n && kids.Count < NurseryLayout.KidsPerPage; i++)
            {
                var m = pairs.Kids[i];
                int nights = LabiGrowthRules.NightsLeft(m);
                kidGrown[kids.Count] = LabiGrowthRules.GrowNights - nights;
                kids.Add(new Face
                {
                    Picture = Portrait(LabiPickerScreen.FrontPath(m.SpeciesId), m.IsVariant, true),
                    Fallback = Portrait(LabiPickerScreen.AlertPath(m.SpeciesId), m.IsVariant, true),
                    Male = m.Gender == LabiGender.Male,
                    Line = nights <= 1 ? VillageText.Get("nursery.night_one", "내일 다 커요") : VillageText.Format("nursery.nights", "{0}밤 뒤 다 커요", nights),
                });
            }
        }

        private static string Portrait(string path, bool lumi, bool kid) { return path + (kid ? PictureCache.Kid : PictureCache.Cut) + (lumi ? PictureCache.Lumi : ""); }

        private void BuildParent(SaveData save, int side, MonsterInstance m, LabiGender gender)
        {
            var f = parents[side];
            f.Male = gender == LabiGender.Male;
            f.Picture = f.Fallback = null;
            f.Lumi = m != null && m.IsVariant;
            f.Off = m != null && !LabiGrowthRules.ReadyToPair(save, m);
            f.On = listing == gender;
            if (m == null)
            {
                f.Name = f.Male ? VillageText.Get("nursery.no_male", "수컷이 없어요") : VillageText.Get("nursery.no_female", "암컷이 없어요");
                f.Line = null;
                return;
            }
            f.Picture = Portrait(LabiPickerScreen.FrontPath(m.SpeciesId), m.IsVariant, false);
            f.Fallback = Portrait(LabiPickerScreen.AlertPath(m.SpeciesId), m.IsVariant, false);
            f.Name = VillageText.Format("village.level", "{0}레벨", m.Level);
            f.Line = f.Off ? VillageText.Get("nursery.bred_today", "오늘 짝짓기 했어요") : VillageText.Format("nursery.stats", "힘 {0} · 체력 {1}", m.Attack, m.Hp);
        }

        private void BuildGain(SaveData save)
        {
            var check = Father != null && Mother != null ? VillageRules.CheckBreed(save, Father, Mother) : BreedCheck.SameGender;
            ready = check == BreedCheck.Ok;
            goText = species == null ? nobodyText : ready ? VillageText.Format("village.nursery.breed", "짝짓기 {0}멜", RanchRules.BreedCost) : VillageText.BreedReason(check);
            gainText = null;
            if (Father == null || Mother == null) return;
            int attack, hp, lumi;
            NurseryPairs.Preview(save, Father, Mother, out attack, out hp, out lumi);
            // 물려받을 것이 없으면 "+0" 대신 어떻게 하면 강해지는지 알린다.
            gainText = attack + hp > 0 ? VillageText.Get("nursery.gain", "새끼는") : VillageText.Get("nursery.gain_none", "부모를 키우면 새끼가 더 강해요");
            gainAttack = attack > 0 ? VillageText.Format("nursery.gain_attack", "힘 +{0}", attack) : null;
            gainHp = hp > 0 ? VillageText.Format("nursery.gain_hp", "체력 +{0}", hp) : null;
            gainLumi = VillageText.Format("nursery.gain_lumi", "루미 {0}%", lumi);
        }

        private void BuildCards()
        {
            kindPages = NurseryPairs.PageCount(pairs.Kinds.Count, NurseryLayout.CardsPerPage);
            kindPage = Mathf.Clamp(kindPage, 0, kindPages - 1);
            pagesKinds = (kindPage + 1) + " / " + kindPages;
            cardFrom = kindPage * NurseryLayout.CardsPerPage;
            cards.Clear();
            for (int i = cardFrom; i < pairs.Kinds.Count && cards.Count < NurseryLayout.CardsPerPage; i++)
            {
                var k = pairs.Kinds[i];
                counts[cards.Count * 2] = k.Males.ToString();
                counts[cards.Count * 2 + 1] = k.Females.ToString();
                cards.Add(new Face
                {
                    Picture = Portrait(LabiPickerScreen.FrontPath(k.SpeciesId), false, false),
                    Fallback = Portrait(LabiPickerScreen.AlertPath(k.SpeciesId), false, false),
                    Name = VillageText.MonsterName(k.SpeciesId), On = k.SpeciesId == species, Off = !k.Ready,
                });
            }
        }

        private void BuildRows(SaveData save)
        {
            NurseryPairs.Fill(save, species, listing, choices);
            rowPages = NurseryPairs.PageCount(choices.Count, NurseryLayout.RowsPerPage);
            rowPage = Mathf.Clamp(rowPage, 0, rowPages - 1);
            pagesRows = (rowPage + 1) + " / " + rowPages;
            rowFrom = rowPage * NurseryLayout.RowsPerPage;
            listName = VillageText.MonsterName(species);
            rows.Clear();
            var picked = listing == LabiGender.Male ? Father : Mother;
            for (int i = rowFrom; i < choices.Count && rows.Count < NurseryLayout.RowsPerPage; i++)
            {
                var m = choices[i];
                bool off = !LabiGrowthRules.ReadyToPair(save, m);
                rows.Add(new Face
                {
                    Picture = Portrait(LabiPickerScreen.FrontPath(m.SpeciesId), m.IsVariant, false),
                    Fallback = Portrait(LabiPickerScreen.AlertPath(m.SpeciesId), m.IsVariant, false),
                    Name = VillageText.Format("village.level", "{0}레벨", m.Level),
                    Line = VillageText.Format("nursery.stats", "힘 {0} · 체력 {1}", m.Attack, m.Hp),
                    Lumi = m.IsVariant, On = m == picked, Off = off,
                    Note = off ? VillageText.Get("nursery.bred_today", "오늘 짝짓기 했어요") : m == picked ? VillageText.Get("nursery.picked", "고름")
                        : save.CompanionIds.Contains(m.Id) ? VillageText.Get("nursery.companion", "동료") : null,
                });
            }
        }

        // ---------- 그리기 ----------

        /// <summary>둥지가 있는 헛간. 그림을 읽는 첫 프레임에 마을이 비쳐 번쩍이지 않게 나무색을 먼저 깐다.</summary>
        public static void DrawBack(float bright)
        {
            MenuDraw.Backdrop(UiSkin.ShelfSeam);
            HudZones.NewLayer();
            PictureCache.DrawCover(MenuDraw.ToScreen(new UiRect(0, 0, MenuDraw.LogicalWidth, MenuDraw.LogicalHeight)), PictureCache.Get(BackPath), new Color(bright, bright, bright, 1f));
        }

        public NurseryAction Draw(SaveData save)
        {
            Rebuild(save);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = NurseryLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            DrawBack(BackBright);
            DrawShelves(l);
            for (int i = 0; i < NurseryLayout.Nests; i++) DrawNest(l, i);
            DrawKids(l);
            GladeGui.Sign(l.SignX, l.SignY, title);
            if (canGrow) CabinRoomView.IconButton(l.Grow, growText, "Workshop/icon_up", 16, UiPart.Button, 14);
            DrawCoins(l.Coins);

            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Title, pairTitle, 20, UiSkin.Accent, TextAnchor.MiddleCenter);
            DrawParent(l, 0);
            DrawParent(l, 1);
            DrawHeart(l.Heart);
            DrawGain(l.Gain);
            if (listing == LabiGender.None) DrawCards(l); else DrawRows(l);
            CabinRoomView.IconButton(l.Go, goText, ready ? VillageGui.CoinIcon : null, 20, ready ? UiPart.ButtonGo : UiPart.ButtonLock, ready ? 20 : 15);
            bool leave = CabinRoomView.BackKey(w, h, leaveText);
            return leave ? NurseryAction.Leave : Presses(l);
        }

        private NurseryAction Presses(NurseryLayout l)
        {
            if (canGrow && CabinRoomView.Pressed(l.Grow)) return NurseryAction.Grow;
            if (ready && CabinRoomView.Pressed(l.Go)) return NurseryAction.Breed;
            for (int side = 0; side < 2; side++)
                if (parents[side].Picture != null && CabinRoomView.Pressed(l.Parents[side]))
                {
                    var g = side == 0 ? LabiGender.Male : LabiGender.Female;
                    rowPage = 0;
                    listing = listing == g ? LabiGender.None : g;
                    Changed();
                }
            if (kidPages > 1) Turn(l.KidPager, ref kidPage, kidPages);
            if (listing == LabiGender.None)
            {
                if (kindPages > 1) Turn(l.PickPager, ref kindPage, kindPages);
                for (int i = 0; i < cards.Count; i++)
                    if (CabinRoomView.Pressed(l.Cards[i]) && !cards[i].On)
                    {
                        species = pairs.Kinds[cardFrom + i].SpeciesId;
                        fatherId = motherId = -1;
                        Changed();
                        break;
                    }
                return NurseryAction.None;
            }
            if (rowPages > 1) Turn(l.ListPager, ref rowPage, rowPages);
            if (CabinRoomView.Pressed(l.ListBack)) { listing = LabiGender.None; Changed(); }
            for (int i = 0; i < rows.Count; i++)
                if (!rows[i].Off && CabinRoomView.Pressed(l.Rows[i]) && !rows[i].On)
                {
                    int id = choices[rowFrom + i].Id;
                    if (listing == LabiGender.Male) fatherId = id; else motherId = id;
                    Changed();
                    break;
                }
            return NurseryAction.None;
        }

        private void Changed()
        {
            stamp = int.MinValue; // 다음 그리기에서 글을 다시 만든다
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        private void Turn(UiRect r, ref int page, int pages)
        {
            int to = page;
            if (page > 0 && CabinRoomView.Pressed(new UiRect(r.X, r.Y, 30, r.H))) to--;
            if (page < pages - 1 && CabinRoomView.Pressed(new UiRect(r.Right - 30, r.Y, 30, r.H))) to++;
            if (to == page) return;
            page = to;
            Changed();
        }

        private static void Pager(UiRect r, string text, int page, int pages, Color ink)
        {
            if (page > 0) GladeGui.Arrow(new UiRect(r.X + 3, r.Y, 24, r.H), false);
            if (page < pages - 1) GladeGui.Arrow(new UiRect(r.Right - 27, r.Y, 24, r.H), true);
            GladeGui.Fit(new UiRect(r.X + 30, r.Y, r.W - 60, r.H), text, ink);
        }

        // ---------- 선반 ----------

        private void DrawShelves(NurseryLayout l)
        {
            var c = l.Cabinet;
            HudZones.Mark(MenuDraw.ToScreen(new UiRect(l.EggBoard.X, c.Y, l.EggBoard.W, c.H)));
            MenuDraw.Fill(new UiRect(c.X - 5, c.Y - 5, c.W + 10, c.H + 10), UiSkin.Outline);
            MenuDraw.Fill(new UiRect(c.X - 4, c.Y - 4, c.W + 8, c.H + 8), UiSkin.Wood);
            MenuDraw.Fill(new UiRect(c.X - 4, c.Y - 4, c.W + 8, 1), UiSkin.WoodLight);
            MenuDraw.Fill(c, UiSkin.ShelfBack);
            for (int x = c.X + 65; x < c.Right - 20; x += 65) // 뒤판 널빤지 이음매
            {
                MenuDraw.Fill(new UiRect(x, c.Y, 1, c.H), UiSkin.ShelfSeam);
                MenuDraw.Fill(new UiRect(x + 1, c.Y, 1, c.H), UiSkin.ShelfShine);
            }
            MenuDraw.Fill(new UiRect(c.X, c.Y, c.W, 5), UiSkin.ShelfShade);
            Board(l.EggBoard);
            Board(l.KidBoard);
            GladeGui.Big(l.EggHead, eggHead, 15, UiSkin.AccentOnDark);
            if (eggMore != null) GladeGui.Fit(l.EggMore, eggMore, UiSkin.TextOnDark, TextAnchor.MiddleRight);
            GladeGui.Big(l.KidHead, kidHead, 15, UiSkin.AccentOnDark);
        }

        private static void Board(UiRect b)
        {
            MenuDraw.Fill(new UiRect(b.X + 10, b.Bottom, b.W - 20, 6), UiSkin.ShelfShade);
            MenuDraw.Fill(new UiRect(b.X - 1, b.Y - 1, b.W + 2, b.H + 2), UiSkin.Outline);
            MenuDraw.Fill(b, UiSkin.Wood);
            MenuDraw.Fill(new UiRect(b.X, b.Y, b.W, 2), UiSkin.WoodLight);
            MenuDraw.Fill(new UiRect(b.X, b.Bottom - 4, b.W, 4), UiSkin.WoodDark);
        }

        // 둥지는 늘 셋. 빈 둥지는 알도 이름표도 없이 그대로 둔다(사용자 결정).
        private void DrawNest(NurseryLayout l, int i)
        {
            if (Event.current.type != EventType.Repaint) return;
            var n = MenuDraw.ToScreen(l.NestAt[i]);
            float s = MenuDraw.Scale;
            UiSkin.FootShadow(new Vector2(n.center.x, n.yMax - 2 * s), n.width * 0.8f);
            PictureCache.DrawStretch(new Rect(n.x + n.width * 0.045f, n.y + n.height * 0.13f, n.width * 0.88f, n.height * 0.44f), PictureCache.Get(NestBack), Color.white);
            if (eggPictures[i] != null) DrawEgg(n, i, s);
            PictureCache.DrawStretch(n, PictureCache.Get(NestFront), Color.white);
            if (eggPictures[i] == null) return;

            var t = MenuDraw.ToScreen(l.EggTags[i]);
            UiSkin.Round(t, 9 * s, UiSkin.PanelFill);
            GladeGui.Fit(new UiRect(l.EggTags[i].X + 6, l.EggTags[i].Y + 1, l.EggTags[i].W - 12, 17), eggNames[i], UiSkin.Text);
            GladeGui.Fit(new UiRect(l.EggTags[i].X + 6, l.EggTags[i].Y + 17, l.EggTags[i].W - 12, 17), eggWhen, UiSkin.Accent);
        }

        // 깰 때가 가까울수록 밝게 빛나고 가끔 살짝 흔들린다. 금은 그리지 않는다(사용자 결정).
        private void DrawEgg(Rect nest, int i, float s)
        {
            float t = Time.unscaledTime, h = EggH * s, bottom = nest.y + nest.height * 0.78f;
            var at = new Rect(nest.center.x - h / 2, bottom - h, h, h);
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 1.6f + i * 2.1f);
            ResultFx.Glow(new Rect(at.x - h * 0.3f, at.y - h * 0.25f, h * 1.6f, h * 1.5f), EggGlow, 0.7f + Warmth * (1.3f + 0.4f * breath));
            float burst = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.8f + i * 2.3f)), 8f), angle = Mathf.Sin(t * 11f) * burst * Warmth * 4f;
            var old = GUI.matrix;
            if (angle != 0f) GUIUtility.RotateAroundPivot(angle, new Vector2(nest.center.x, bottom));
            PictureCache.DrawFit(at, PictureCache.Get(eggPictures[i]), Color.white);
            GUI.matrix = old;
        }

        private void DrawKids(NurseryLayout l)
        {
            if (kids.Count == 0) { GladeGui.Fit(l.KidEmpty, kidEmpty, UiSkin.DimOnDark); return; }
            if (kidPages > 1) Pager(l.KidPager, pagesKids, kidPage, kidPages, UiSkin.TextOnDark);
            else GladeGui.Fit(l.KidNote, kidNote, UiSkin.TextOnDark, TextAnchor.MiddleRight);
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            bool big = kids.Count <= NurseryLayout.BigKids;
            for (int i = 0; i < kids.Count; i++)
            {
                var f = kids[i];
                var r = MenuDraw.ToScreen(l.Kid(i, kids.Count));
                float hop = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 2.2f + i * 1.7f)) * 0.02f; // 숨쉬듯 살짝 커졌다 작아진다
                float small = 1f - (LabiGrowthRules.GrowNights - 1 - Mathf.Min(LabiGrowthRules.GrowNights - 1, kidGrown[i])) * 0.07f; // 어릴수록 조금 작다
                float h = r.height * small * (1f + hop);
                UiSkin.FootShadow(new Vector2(r.center.x, r.yMax - 2 * s), r.width * 0.55f * small);
                PictureCache.DrawFit(new Rect(r.x, r.yMax - h, r.width, h), PictureCache.Get(f.Picture, f.Fallback), Color.white);
                DrawKidTag(MenuDraw.ToScreen(l.KidTag(i, kids.Count)), f, kidGrown[i], big, s);
            }
        }

        private static void DrawKidTag(Rect at, Face f, int grown, bool big, float s)
        {
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float dots = LabiGrowthRules.GrowNights * 11 * s, tw = big ? Hud.TextWidth(f.Line, st) + 6 * s : 0f, w = 22 * s + dots + tw + 8 * s;
            var t = new Rect(Mathf.Round(at.center.x - w / 2), at.y, w, at.height);
            UiSkin.Round(t, 9 * s, UiSkin.PanelFill);
            Gender(new Rect(t.x + 3 * s, t.y + 2 * s, 14 * s, 14 * s), f.Male);
            for (int k = 0; k < LabiGrowthRules.GrowNights; k++)
            {
                var o = new Rect(t.x + (22 + k * 11) * s, t.center.y - 4.5f * s, 9 * s, 9 * s);
                UiSkin.Round(o, 4.5f * s, UiSkin.SwitchOffEdge);
                UiSkin.Round(new Rect(o.x + 1.5f * s, o.y + 1.5f * s, o.width - 3 * s, o.height - 3 * s), 3 * s, k < grown ? UiSkin.SwitchOn : UiSkin.PanelFill);
            }
            if (big) UiSkin.Label(new Rect(t.x + 24 * s + dots, t.y, tw, t.height), f.Line, st, UiSkin.Text);
        }

        /// <summary>암수 표: 둥근 색 판에 기호. 색을 구분하기 어려운 사람도 기호로 알 수 있다.</summary>
        internal static void Gender(Rect r, bool male)
        {
            if (Event.current.type != EventType.Repaint) return;
            UiSkin.Round(r, r.height / 2, male ? UiSkin.GenderMale : UiSkin.GenderFemale);
            var st = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            int full = st.fontSize;
            st.fontSize = Mathf.Max(8, Mathf.RoundToInt(r.height * 0.86f));
            HudZones.BeginAllowEdge(); // 기호 글 칸은 둥근 판과 크기가 같아 글 높이 검사에 걸린다
            UiSkin.Label(r, VillageText.GenderMark(male ? LabiGender.Male : LabiGender.Female), st, Color.white);
            HudZones.EndAllowEdge();
            st.fontSize = full;
        }

        // ---------- 짝짓기 액자 ----------

        private void DrawCoins(UiRect r)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            VillageGui.Icon(MenuDraw.ToScreen(new UiRect(r.X + 12, r.Y + 6, 16, 16)), VillageGui.CoinIcon, 2);
            GladeGui.Fit(new UiRect(r.X + 32, r.Y, r.W - 42, r.H), coins, UiSkin.Text, TextAnchor.MiddleLeft);
        }

        private void DrawParent(NurseryLayout l, int side)
        {
            var f = parents[side];
            var r = l.Parents[side];
            float s = MenuDraw.Scale;
            GladeGui.Paper(r, f.On);
            HudZones.Mark(MenuDraw.ToScreen(r));
            var name = l.ParentNames[side];
            if (f.Picture == null)
            {
                Gender(MenuDraw.ToScreen(new UiRect(r.X + r.W / 2 - 16, r.Y + 30, 32, 32)), f.Male);
                GladeGui.Fit(name, f.Name, UiSkin.Dim);
                return;
            }
            var p = MenuDraw.ToScreen(l.ParentPictures[side]);
            UiSkin.FootShadow(new Vector2(p.center.x, p.yMax - s), p.height * 0.8f);
            PictureCache.DrawFit(p, PictureCache.Get(f.Picture, f.Fallback), f.Off ? Faded : Color.white, side == 1);
            if (Event.current.type == EventType.Repaint)
            {
                // 암수 표 + 레벨 + 루미 표를 한 덩어리로 가운데에
                var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
                float tw = Hud.TextWidth(f.Name, st), lw = f.Lumi ? Hud.TextWidth(lumiText, st) + 14 * s : 0f, total = 20 * s + tw + lw;
                var at = MenuDraw.ToScreen(name);
                float x = Mathf.Round(at.center.x - total / 2);
                Gender(new Rect(x, at.y + s, 16 * s, 16 * s), f.Male);
                UiSkin.Label(new Rect(x + 20 * s, at.y, tw + 2 * s, at.height), f.Name, st, UiSkin.Text);
                if (f.Lumi) Tag(new Rect(x + 25 * s + tw, at.y + s, lw - 5 * s, 16 * s), lumiText, UiSkin.LumiBadge);
            }
            GladeGui.Fit(l.ParentStats[side], f.Line, f.Off ? UiSkin.Warn : UiSkin.Dim);
            CabinRoomView.IconButton(l.Swaps[side], swapText, null, 0, UiPart.Button, 13);
        }

        private static void Tag(Rect r, string text, Color fill)
        {
            UiSkin.Round(r, r.height / 2, fill);
            UiSkin.Label(r, text, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Text);
        }

        private void DrawHeart(UiRect r)
        {
            float beat = ready ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
            var sr = MenuDraw.ToScreen(r);
            PictureCache.DrawFit(new Rect(sr.center.x - sr.width * beat / 2, sr.center.y - sr.height * beat / 2, sr.width * beat, sr.height * beat), PictureCache.Get("Nursery/heart"), ready ? Color.white : Faded);
        }

        private void DrawGain(UiRect r)
        {
            if (gainText == null || Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var st = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            var at = MenuDraw.ToScreen(r);
            float w0 = Hud.TextWidth(gainText, st) + 4 * s, w1 = TagWidth(gainAttack, st, s), w2 = TagWidth(gainHp, st, s), w3 = TagWidth(gainLumi, st, s);
            float x = Mathf.Round(at.center.x - (w0 + w1 + w2 + w3) / 2);
            UiSkin.Label(new Rect(x, at.y, w0, at.height), gainText, st, UiSkin.Text);
            x += w0;
            if (gainAttack != null) Tag(new Rect(x + 5 * s, at.y + s, w1 - 5 * s, 18 * s), gainAttack, UiSkin.SectionFill);
            x += w1;
            if (gainHp != null) Tag(new Rect(x + 5 * s, at.y + s, w2 - 5 * s, 18 * s), gainHp, UiSkin.SectionFill);
            x += w2;
            Tag(new Rect(x + 5 * s, at.y + s, w3 - 5 * s, 18 * s), gainLumi, UiSkin.LumiBadge);
        }

        // 앞 칸과의 틈(5)까지 더한 너비. 글이 없으면 자리도 없다.
        private static float TagWidth(string text, GUIStyle st, float s) { return text == null ? 0f : Hud.TextWidth(text, st) + 21 * s; }

        private void DrawCards(NurseryLayout l)
        {
            GladeGui.Big(l.PickHead, pickText, 14, UiSkin.Accent);
            if (kindPages > 1) Pager(l.PickPager, pagesKinds, kindPage, kindPages, UiSkin.Text);
            float s = MenuDraw.Scale;
            for (int i = 0; i < cards.Count; i++)
            {
                var f = cards[i];
                var r = l.Cards[i];
                GladeGui.Paper(r, f.On);
                PictureCache.DrawFit(MenuDraw.ToScreen(new UiRect(r.X + 6, r.Y + 3, r.W - 12, 27)), PictureCache.Get(f.Picture, f.Fallback), f.Off ? Faded : Color.white);
                GladeGui.Fit(new UiRect(r.X + 4, r.Y + 29, r.W - 8, 14), f.Name, f.Off ? UiSkin.Dim : UiSkin.Text);
                if (Event.current.type != EventType.Repaint) continue;
                var c = MenuDraw.ToScreen(new UiRect(r.X, r.Y + 42, r.W, 13));
                Count(c.x + 12 * s, c.y, s, true, counts[i * 2], f.Off);
                Count(c.x + 42 * s, c.y, s, false, counts[i * 2 + 1], f.Off);
            }
        }

        private static void Count(float x, float y, float s, bool male, string n, bool off)
        {
            Gender(new Rect(x, y, 12 * s, 12 * s), male);
            HudZones.BeginAllowEdge();
            UiSkin.Label(new Rect(x + 14 * s, y - 2 * s, 14 * s, 16 * s), n, MenuDraw.Style(1, TextAnchor.MiddleLeft), off ? UiSkin.Dim : UiSkin.Text);
            HudZones.EndAllowEdge();
        }

        private void DrawRows(NurseryLayout l)
        {
            var g = MenuDraw.ToScreen(new UiRect(l.ListHead.X, l.ListHead.Y + 1, 17, 17));
            Gender(g, listing == LabiGender.Male);
            GladeGui.Big(new UiRect(l.ListHead.X + 21, l.ListHead.Y, l.ListHead.W - 21 + (rowPages > 1 ? 0 : l.ListPager.W), l.ListHead.H), listName, 14, UiSkin.Accent);
            if (rowPages > 1) Pager(l.ListPager, pagesRows, rowPage, rowPages, UiSkin.Text);
            CabinRoomView.IconButton(l.ListBack, backText, null, 0, UiPart.Button, 13);
            for (int i = 0; i < rows.Count; i++)
            {
                var f = rows[i];
                var r = l.Rows[i];
                GladeGui.Paper(r, f.On);
                PictureCache.DrawFit(MenuDraw.ToScreen(new UiRect(r.X + 8, r.Y + 3, 34, 22)), PictureCache.Get(f.Picture, f.Fallback), f.Off ? Faded : Color.white);
                var ink = f.Off ? UiSkin.Dim : UiSkin.Text;
                GladeGui.Fit(new UiRect(r.X + 46, r.Y, 44, r.H), f.Name, ink, TextAnchor.MiddleLeft);
                GladeGui.Fit(new UiRect(r.X + 92, r.Y, 96, r.H), f.Line, ink, TextAnchor.MiddleLeft);
                if (f.Lumi && Event.current.type == EventType.Repaint) Tag(MenuDraw.ToScreen(new UiRect(r.X + 190, r.Y + 6, 36, 16)), lumiText, UiSkin.LumiBadge);
                int left = f.Lumi ? 228 : 190;
                GladeGui.Fit(new UiRect(r.X + left, r.Y, r.W - left - 10, r.H), f.Note, f.Off ? UiSkin.Warn : UiSkin.Accent, TextAnchor.MiddleRight);
            }
        }
    }
}
