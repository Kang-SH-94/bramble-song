// 역할: 목장 창. 동료 고르기, 먹이 주기, 팔기, 저녁 연주, 일 맡기기(WorkSection), 목장 레벨 올리기.
//   첫 화면은 풀밭에 모인 라비(RanchMeadowView, 화면 전체), 일 맡기기와 목장 넓히기는 아래 단추로 연다. Esc는 한 단계씩 돌아간다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 목장 문 앞에서 E를 누르면 연다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RanchPanel : VillagePanel
    {
        private static readonly Food[] Foods = { Food.Meat, Food.Berry, Food.Honey };
        private static readonly Instrument[] Instruments = { Instrument.Flute, Instrument.Drum, Instrument.Harp };
        // 저녁 연주 가락(자장가처럼 내려앉는 여섯 음). 키 하나=가락 토막 원칙대로 음은 화음 안에서만 고른다.
        private static readonly int[] LullabyNotes = { 72, 76, 79, 76, 74, 72 };
        private const double LullabyStep = 0.32;

        private readonly BuildingSection building;
        private readonly WorkSection work;
        private const int TabWork = 1, TabBuilding = 2;
        // 괴물 줄 글자는 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly List<string> rowTexts = new List<string>();
        private readonly List<string> moodTexts = new List<string>();
        private readonly List<string> foodLabels = new List<string>();
        // 능력치 칸(아이콘 + 숫자)에 쓰는 숫자 글. 한 줄 글("체력 3 · 힘 2 …")은 칸 구분이 안 돼 아이콘 칸으로 바꿨다(12-17).
        private readonly List<string> hpTexts = new List<string>();
        private readonly List<string> attackTexts = new List<string>();
        private readonly List<string> speedTexts = new List<string>();
        // 라비마다 하루 산물 칸(첫 재료, 덤 재료). 덤이 없으면 null. 목장은 멜 대신 재료를 낸다(RanchProduceRules).
        private readonly List<string> produceIcons = new List<string>();
        private readonly List<string> produceTexts = new List<string>();
        private readonly List<string> extraIcons = new List<string>();
        private readonly List<string> extraTexts = new List<string>();
        private readonly int[] tonightCounts = new int[CraftMaterials.Count];
        private string tonightIcon = "icon.mat.wood";
        private readonly List<string> levelTexts = new List<string>();
        private readonly List<string> sellLabels = new List<string>();
        private readonly List<string> portraitKeys = new List<string>();
        private readonly List<bool> happyFlags = new List<bool>();
        private readonly List<string> sellIds = new List<string>();
        private readonly string[] serenadeLabels = new string[3];
        private readonly int[] serenadeCounts = new int[3];
        private string serenadeDone;
        // 경험치 막대: 지금 글로 적어 둔 레벨·경험치. 막대가 차오르는 동안 숫자가 바뀔 때만 글을 다시 만든다.
        private readonly List<string> expTexts = new List<string>();
        private readonly List<string> expShortTexts = new List<string>();
        private readonly List<int> shownLevels = new List<int>();
        private readonly List<int> shownExps = new List<int>();
        // 이번에 창을 연 동안 저녁 연주로 자란 라비(막대 차오름 + 무엇이 올랐는지 한 줄). 창을 다시 열면 비운다.
        private readonly List<MonsterGrowth> grown = new List<MonsterGrowth>();
        private readonly List<MonsterGrowth> rowGrowth = new List<MonsterGrowth>();
        private readonly List<string> grownTexts = new List<string>();
        private float grownAt;
        private bool levelJinglePending;
        /// <summary>막대는 자장가가 울리는 동안 천천히 차오른다(연주를 듣고 자란다는 것이 보이게).</summary>
        private static readonly float GrowSeconds = (float)(LullabyNotes.Length * LullabyStep);
        /// <summary>레벨이 오른 라비가 이보다 많으면 알림을 한 마리씩 띄우지 않고 마리 수로 묶는다.</summary>
        private const int MaxLevelToasts = 3;
        private string fullText, fullTextFavorite, serenadeHelp;
        private string tonight;
        private string header;
        private int builtForVersion = -1;
        private int version;

        public RanchPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Ranch);
            work = new WorkSection(ctx);
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal
        {
            get
            {
                int level = Ctx.Save.LevelOf(BuildingId.Ranch);
                if (level <= 0) return TutorialSignal.None;
                // "일 맡기기" 탭을 처음 열면 일·노래 기운 카드. 목장 소개 카드를 못 봤으면 그것부터(라비 탭이 먼저 열려 보통 이미 봤다).
                if (Tab == TabWork && BrambleSong.Guide.Tutorial.Flow.HasSeen(TutorialOnce.RanchIntro)) return TutorialSignal.WorkTabOpened;
                // 2레벨부터 구역이 늘어난다: 목장 소개 카드를 본 뒤에는 "구역이 무엇인지" 카드를 한 번 띄운다.
                // 창 안에서 2레벨로 올리면 VillageScreen이 매 프레임 알리므로 바로 뜬다(사용자 12-17 "처음 업그레이드할 때 도움말").
                if (level >= 2 && BrambleSong.Guide.Tutorial.Flow.HasSeen(TutorialOnce.RanchIntro)) return TutorialSignal.RanchZonesOpened;
                return TutorialSignal.RanchOpened;
            }
        }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Ranch); } }

        protected override string[] Tabs
        {
            // 풀밭 화면에서는 탭 대신 아래 단추로 여니 탭 줄이 없다
            get { return SceneOn ? null : new[] { VillageText.Get("village.tab.monsters", "라비"), VillageText.Get("ranch.work.tab", "일 맡기기"), VillageText.Get("village.tab.building", "건물") }; }
        }

        public override void Open()
        {
            base.Open();
            grown.Clear();
            fromYard = false;
            levelJinglePending = false;
            work.Open();
            version++;
            if (SceneOn) meadow.Open(Ctx.Save);
        }

        // 마당 작업대에서 바로 연 창: 닫으면 풀밭 화면을 거치지 않고 마당으로 돌아간다.
        private bool fromYard;

        /// <summary>마당의 작업대 앞에서 E: 일 맡기기를 바로 열고 그 작업대를 골라 둔다.</summary>
        public void OpenJob(StationKind kind)
        {
            Open();
            Tab = TabWork;
            work.Pick(kind);
            fromYard = true;
        }

        /// <summary>라비 큰 그림(일 맡기기 탭)은 창을 닫으면 메모리에서 내린다.</summary>
        public override void OnClosed()
        {
            base.OnClosed();
            PictureCache.ReleaseAll();
        }

        // ---------- 풀밭 화면 ----------

        /// <summary>풀밭 화면 스위치. 끄면 예전 탭 창(라비·일 맡기기·건물)으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private const float SubBackBright = 0.5f; // 일 맡기기·넓히기 창 뒤의 같은 풀밭은 어둡게
        private const int TabLabi = 0;
        /// <summary>아직 안 지었으면 라비가 살 곳이 없으니 예전 짓기 창을 쓴다.</summary>
        private bool SceneOn { get { return SceneEnabled && Ctx.Save.LevelOf(BuildingId.Ranch) > 0; } }

        private readonly RanchMeadowView meadow = new RanchMeadowView();
        private int meadowStamp = int.MinValue;

        public override bool FullScreen { get { return SceneOn || ExpandOn; } }
        protected override BuildingSection Expanding { get { return Ctx.Save.LevelOf(BuildingId.Ranch) <= 0 || Tab == TabBuilding ? building : null; } }
        protected override int JobsTab { get { return Ctx.Save.LevelOf(BuildingId.Ranch) > 0 ? TabWork : -1; } }

        public override bool StepBack()
        {
            if (!SceneOn) return base.StepBack();
            if (Tab == TabLabi) return meadow.StepBack();
            if (fromYard && Tab == TabWork) return false;
            SelectTab(TabLabi);
            version++; // 일 맡기기에서 바꾼 것(맡은 라비)이 풀밭 이름표에 바로 나오게
            return true;
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!SceneOn || ExpandOn) { base.Draw(area, out closeRequested); return; }
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 목장이 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            if (Tab != TabLabi)
            {
                RanchMeadowView.DrawBack(SubBackBright);
                bool back;
                base.Draw(area, out back);
                if (back && !StepBack()) closeRequested = true;
                return;
            }
            int now = unchecked((VillageGui.Stamp(Ctx.Save) * 31 + version) * 31 + Ctx.Root.Day.DownedToday.Count);
            if (now != meadowStamp || meadow.NeedsRebuild)
            {
                meadowStamp = now;
                meadow.NeedsRebuild = false;
                meadow.Rebuild(Ctx.Save, Ctx.Root.RanchAreas(), Ctx.Root.Day.DownedToday, grown);
            }
            var m = Ctx.Save.FindMonster(meadow.SelectedId);
            switch (meadow.Draw(GrowRatio()))
            {
                case RanchAction.Companion: if (m != null) ToggleCompanion(m); break;
                case RanchAction.Sell: if (m != null) Sell(m.Id); break;
                case RanchAction.Feed: if (m != null) Feed(m, meadow.PickedFood); break;
                case RanchAction.Serenade: Serenade(meadow.PickedInstrument); meadow.CloseSong(); break; // 라비가 자라는 모습이 보이게 쪽지를 접는다
                case RanchAction.Jobs: SelectTab(TabWork); break;
                case RanchAction.Grow: SelectTab(TabBuilding); break;
                case RanchAction.Leave: closeRequested = true; break;
            }
        }

        /// <summary>저녁 연주로 자라는 막대가 찬 정도. 다 차는 순간 레벨 업 소리를 한 번 낸다.</summary>
        private float GrowRatio()
        {
            float grow = grown.Count > 0 ? (Time.unscaledTime - grownAt) / GrowSeconds : 1f;
            if (levelJinglePending && grow >= 1f)
            {
                levelJinglePending = false;
                AudioService.PlaySfx(SoundKeys.JingleLevelUp, 0.6f);
            }
            return grow;
        }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Ranch; } }

        // 괴물 카드 칸(논리 픽셀). 오른쪽 250은 버튼 두 줄(동료·팔기 / 먹이 셋), 왼쪽은 그림 칸과 글 세 줄.
        private const float CardH = 58, ButtonsW = 250;
        private float RowHeight { get { return (CardH + 4) * VillageGui.S; } }
        // 저녁 연주 칸(제목·악기 버튼 한 줄 + 설명 한 줄) 높이.
        private const float SerenadeH = 46;

        protected override float ContentHeight(float width)
        {
            if (Tab == TabBuilding) return building.Height;
            if (Tab == TabWork) return work.Height;
            // 저녁 연주 칸은 목장에 괴물이 있을 때만 그린다(빈 목장 창에 빈 자리가 남지 않게 DrawContent와 같이 판단).
            float serenade = Ctx.Save.Ranch.Count > 0 ? (SerenadeH + 4) * VillageGui.S : 0;
            return 26 * VillageGui.S + serenade + Mathf.Max(1, Ctx.Save.Ranch.Count) * RowHeight;
        }

        private void Rebuild()
        {
            var save = Ctx.Save;
            int stamp = VillageGui.Stamp(save) * 31 + version;
            if (builtForVersion == stamp) return;
            builtForVersion = stamp;
            header = VillageText.Format("village.ranch.header", "라비 {0}/{1}마리 · 동료 {2}/{3}",
                save.Ranch.Count, VillageRules.RanchCapacity(save), save.CompanionIds.Count, save.CompanionSlots);
            System.Array.Clear(tonightCounts, 0, tonightCounts.Length);
            tonight = VillageText.Format("village.ranch.produce_tonight", "내일 아침 재료 +{0}", RanchProduceRules.Tonight(save, tonightCounts));
            tonightIcon = VillageGui.MaterialIcon(RanchProduceRules.Most(tonightCounts));
            var areas = Ctx.Root.RanchAreas();
            rowTexts.Clear();
            hpTexts.Clear();
            attackTexts.Clear();
            speedTexts.Clear();
            produceIcons.Clear();
            produceTexts.Clear();
            extraIcons.Clear();
            extraTexts.Clear();
            moodTexts.Clear();
            happyFlags.Clear();
            levelTexts.Clear();
            expTexts.Clear();
            expShortTexts.Clear();
            shownLevels.Clear();
            shownExps.Clear();
            rowGrowth.Clear();
            grownTexts.Clear();
            serenadeHelp = VillageText.Format("village.serenade.help", "좋아하는 악기 소리를 들은 라비는 오늘 기분이 좋고 경험치가 {0} 올라요", SerenadeRules.ListenExp);
            fullText = VillageText.Format("village.ranch.full_produce", "오늘은 배불러요 · 내일 재료 +{0}", RanchProduceRules.FedBonus);
            fullTextFavorite = VillageText.Format("village.ranch.full_produce", "오늘은 배불러요 · 내일 재료 +{0}", RanchProduceRules.FedBonus + RanchRules.FavoriteExtra);
            sellIds.Clear();
            portraitKeys.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                bool happy = SerenadeRules.IsHappy(save, spec, areas);
                var produce = spec != null ? RanchProduceRules.Of(m, spec, happy, save.Day) : default(RanchProduce);
                string mood = MoodText(save, spec, happy, areas);
                // 새끼는 언제 다 크는지가 가장 궁금하다: 기분 글 자리에 남은 밤을 적는다.
                if (LabiGrowthRules.IsKid(m)) mood = KidText(m);
                rowTexts.Add(VillageText.LabiName(m));
                hpTexts.Add(m.Hp.ToString());
                attackTexts.Add(m.Attack.ToString());
                speedTexts.Add(m.Speed.ToString());
                produceIcons.Add(VillageGui.MaterialIcon(produce.Main));
                produceTexts.Add(VillageText.Format("village.ranch.produce_amount", "+{0}", produce.MainAmount));
                extraIcons.Add(produce.ExtraAmount > 0 ? VillageGui.MaterialIcon(produce.Extra) : null);
                extraTexts.Add(produce.ExtraAmount > 0 ? VillageText.Format("village.ranch.produce_amount", "+{0}", produce.ExtraAmount) : null);
                levelTexts.Add(null);
                expTexts.Add(null);
                expShortTexts.Add(null);
                shownLevels.Add(-1);
                shownExps.Add(-1);
                ShowExp(shownLevels.Count - 1, m.Level, m.Exp);
                var growth = GrowthOf(m);
                rowGrowth.Add(growth);
                grownTexts.Add(growth == null ? null
                    : growth.LevelUps > 0 ? VillageText.Format("village.ranch.grew", "{0}레벨이 됐어요! {1}", m.Level, StatUps(growth))
                    : mood + " · " + VillageText.Format("village.ranch.exp_gain", "경험치 +{0}", growth.Gained));
                moodTexts.Add(mood);
                happyFlags.Add(happy);
                sellIds.Add("sell" + m.Id);
                portraitKeys.Add("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0");
            }
            for (int k = 0; k < Instruments.Length; k++)
            {
                serenadeCounts[k] = SerenadeRules.ListenerCount(save, Instruments[k]);
                serenadeLabels[k] = VillageText.Format("village.serenade.button", "{0} · {1}마리", VillageText.InstrumentName(Instruments[k]), serenadeCounts[k]);
            }
            serenadeDone = SerenadeRules.PlayedToday(save)
                ? VillageText.Format("village.serenade.done", "오늘 저녁 연주: {0} · {1}마리가 들었어요",
                    VillageText.InstrumentName(save.SerenadeInstrument), SerenadeRules.ListenerCount(save, save.SerenadeInstrument))
                : null;
            foodLabels.Clear();
            int pantry = save.LevelOf(BuildingId.Pantry);
            foreach (var f in Foods) foodLabels.Add(VillageText.FoodName(f) + " " + RanchRules.FoodCost(f, pantry));
            sellLabels.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                sellLabels.Add(VillageText.Format("village.ranch.sell", "팔기 {0}멜", spec != null ? RanchRules.SellPrice(m, spec) : 0));
            }
        }

        private MonsterGrowth GrowthOf(MonsterInstance m)
        {
            foreach (var g in grown) if (g.Monster == m) return g;
            return null;
        }

        /// <summary>기분이 좋으면 그렇다고, 아니면 좋아하는 구역과 그 구역이 열리는 목장 레벨을 알려 목장을 키울 이유를 보여 준다.</summary>
        internal static string MoodText(SaveData save, MonsterSpec spec, bool happy, HashSet<RanchArea> areas)
        {
            if (happy && SerenadeRules.Heard(save, spec) && !(spec.FavoriteArea != RanchArea.None && areas.Contains(spec.FavoriteArea)))
                return VillageText.Get("village.ranch.happy_song", "연주를 듣고 기분 좋음");
            if (happy) return VillageText.Get("village.ranch.happy", "기분 좋음");
            if (spec == null || spec.FavoriteArea == RanchArea.None) return "";
            return VillageText.Format("village.ranch.wants", "{0} 쉼터를 좋아해요(목장 {1}레벨)",
                HintText.AreaName(spec.FavoriteArea), VillageRules.RanchLevelFor(spec.FavoriteArea));
        }

        /// <summary>새끼가 다 크기까지 남은 밤.</summary>
        internal static string KidText(MonsterInstance m)
        {
            return VillageText.Format("village.ranch.growing", "새끼 · {0}밤 뒤 다 커요", LabiGrowthRules.NightsLeft(m));
        }

        /// <summary>레벨이 올라 좋아진 것: "체력 +2 · 힘 +1".</summary>
        internal static string StatUps(MonsterGrowth g)
        {
            string text = VillageText.Get("village.stat.hp", "체력") + " +" + g.HpUp;
            if (g.AttackUp > 0) text += " · " + VillageText.Get("village.stat.attack", "힘") + " +" + g.AttackUp;
            if (g.SpeedUp > 0) text += " · " + VillageText.Get("village.stat.speed", "빠르기") + " +" + g.SpeedUp;
            return text;
        }

        private void ShowExp(int row, int level, int exp)
        {
            if (shownLevels[row] == level && shownExps[row] == exp) return;
            shownLevels[row] = level;
            shownExps[row] = exp;
            levelTexts[row] = VillageText.Format("village.level", "{0}레벨", level);
            expTexts[row] = VillageText.Format("party.exp", "경험치 {0}/{1}", exp, MonsterInstance.ExpFor(level));
            expShortTexts[row] = exp + "/" + MonsterInstance.ExpFor(level);
        }

        /// <summary>경험치 막대(능력치 칸 오른쪽 빈자리). 글은 막대 위에 얹어 줄을 늘리지 않는다.</summary>
        private void DrawExpBar(Rect bar, int row, float ratio)
        {
            float s = VillageGui.S;
            Hud.Fill(bar, UiSkin.BarEmpty);
            float w = Mathf.Round(bar.width * Mathf.Clamp01(ratio));
            if (w > 0) Hud.Fill(new Rect(bar.x, bar.y, w, bar.height), UiSkin.AccentFill);
            VillageGui.Outline(bar, VillageGui.CardLo);
            // 능력치가 세 자리가 되어 막대가 좁아지면 "경험치"를 빼고 숫자만 적는다(잘리지 않게).
            string text = VillageGui.TextWidth(expTexts[row]) <= bar.width - 8 * s ? expTexts[row] : expShortTexts[row];
            VillageGui.Label(new Rect(bar.x + 2 * s, bar.y, bar.width - 4 * s, bar.height), text, VillageGui.BodySize, TextAnchor.MiddleCenter);
        }

        protected override void DrawContent(Rect r)
        {
            if (Tab == TabBuilding) { building.Draw(r); return; }
            if (Tab == TabWork) { work.Draw(r); return; }
            Rebuild();
            float s = VillageGui.S;
            var save = Ctx.Save;
            var top = new Rect(r.x + 8 * s, r.y + 2 * s, r.width - 16 * s, 20 * s);
            VillageGui.Label(top, header, VillageGui.BodySize);
            float tw = VillageGui.TextWidth(tonight) + 14 * s;
            VillageGui.Chip(top.xMax - tw, top, tonightIcon, tonight);
            float y = r.y + 26 * s;
            if (save.Ranch.Count > 0)
            {
                DrawSerenade(new Rect(r.x + 6 * s, y, r.width - 12 * s, SerenadeH * s));
                y += (SerenadeH + 4) * s;
            }
            if (save.Ranch.Count == 0)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 20 * s), VillageText.Get("village.ranch.empty", "아직 목장에 라비가 없어요. 서식지에서 달래 데려와요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                return;
            }
            string confirm = VillageText.Get("village.ranch.sell_confirm", "한 번 더 누르면 팔아요");
            // 목록을 도는 중에 팔기로 목록이 바뀌면 안 되므로, 누른 일은 기억했다가 다 그린 뒤 한다.
            int sellId = -1;
            float grow = GrowRatio();
            for (int i = 0; i < save.Ranch.Count && i < rowTexts.Count; i++)
            {
                var m = save.Ranch[i];
                bool isCompanion = save.CompanionIds.Contains(m.Id);
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card, isCompanion);
                var well = new Rect(card.x + 6 * s, card.y + 6 * s, 46 * s, 46 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, portraitKeys[i], 2);

                float bx = card.xMax - (ButtonsW + 6) * s;
                float tx = well.xMax + 8 * s, textW = bx - tx - 8 * s;
                // 저녁 연주로 자란 라비는 막대가 차오르는 중간 레벨·경험치를 보여 준다.
                int level = m.Level;
                double exp = m.Exp;
                if (rowGrowth[i] != null && grow < 1f) rowGrowth[i].At(grow, out level, out exp);
                ShowExp(i, level, (int)exp);
                bool grew = grownTexts[i] != null && grow >= 1f;
                // 이름 + 레벨, 오른쪽 끝에 하루 수입
                float nameW = VillageGui.TextWidth(rowTexts[i], VillageGui.BodySize, true);
                VillageGui.Label(new Rect(tx, card.y + 3 * s, nameW + 2 * s, 18 * s), rowTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx + nameW + 6 * s, card.y + 3 * s, 60 * s, 18 * s), levelTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                // 능력치·수입은 하나씩 테 두른 칸(아이콘 + 숫자)으로: 체력·힘·빠르기, 오른쪽 끝에 하루 수입.
                float sy = card.y + 21 * s;
                float sx = VillageGui.ChipBox(tx, sy, 16 * s, "icon.hud.hp", hpTexts[i]);
                sx = VillageGui.ChipBox(sx, sy, 16 * s, "icon.hud.power", attackTexts[i]);
                sx = VillageGui.ChipBox(sx, sy, 16 * s, "icon.hud.speed", speedTexts[i]) + 3 * s;
                DrawExpBar(new Rect(sx, sy, tx + textW - sx, 16 * s), i, (float)(exp / MonsterInstance.ExpFor(level)));
                // 오른쪽 끝: 하루 산물(첫 재료 칸, 덤 재료가 있으면 그 오른쪽에 한 칸 더)
                float ew = extraTexts[i] != null ? VillageGui.ChipBoxWidth(extraTexts[i]) + 3 * s : 0;
                float iw = VillageGui.ChipBoxWidth(produceTexts[i]) + ew;
                float px = VillageGui.ChipBox(tx + textW - iw, card.y + 3 * s, 18 * s, produceIcons[i], produceTexts[i]);
                if (extraTexts[i] != null) VillageGui.ChipBox(px, card.y + 3 * s, 18 * s, extraIcons[i], extraTexts[i]);
                VillageGui.Label(new Rect(tx, card.y + 39 * s, textW, 16 * s), grew ? grownTexts[i] : moodTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, grew || happyFlags[i] ? VillageGui.Good : VillageGui.Dim);

                // 오늘 서식지에서 쓰러진 괴물은 그날은 쉰다(동료로 못 고른다). 이미 동료였다면 빼기만 할 수 있다.
                bool downed = Ctx.Root.Day.DownedToday.Contains(m.Id);
                bool kid = LabiGrowthRules.IsKid(m);
                string companionLabel = kid ? VillageText.Get("village.ranch.companion_kid", "자라는 중") : downed && !isCompanion ? VillageText.Get("village.ranch.resting", "오늘은 쉬어요")
                    : isCompanion ? VillageText.Get("village.ranch.companion_on", "함께 가요") : VillageText.Get("village.ranch.companion_off", "동료로");
                // 버튼 너비는 네 언어 중 가장 긴 글에 맞춘다 (tools/fonts/check_text_widths.py의 마을 버튼 표와 같이 고친다).
                if (VillageGui.Button(new Rect(bx, card.y + 5 * s, 96 * s, 20 * s), companionLabel, (!downed && !kid) || isCompanion, isCompanion))
                    ToggleCompanion(m);
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (ConfirmButton(new Rect(bx + 100 * s, card.y + 5 * s, 150 * s, 20 * s), sellIds[i], sellLabels[i], confirm, spec != null))
                    sellId = m.Id;

                float by = card.y + 31 * s;
                if (m.LastFedDay == save.Day)
                {
                    VillageGui.Label(new Rect(bx, by, ButtonsW * s, 20 * s), m.LastFedFavorite && RanchRules.FavoriteFoodEnabled ? fullTextFavorite : fullText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                }
                else
                {
                    for (int f = 0; f < Foods.Length; f++)
                    {
                        // 좋아하는 먹이 버튼은 켜진 모양(selected)으로 그린다: 따로 새 표시를 만들지 않고 있는 모양을 쓴다.
                        bool favorite = RanchRules.IsFavorite(m.SpeciesId, Foods[f]);
                        if (VillageGui.Button(new Rect(bx + f * 84 * s, by, 82 * s, 20 * s), foodLabels[f], true, favorite, FoodIcon(Foods[f]))) Feed(m, Foods[f]);
                    }
                }
                y += RowHeight;
            }
            if (sellId >= 0) Sell(sellId);
        }

        /// <summary>저녁 연주 칸: 가진 악기마다 버튼(그 악기를 좋아해서 들을 괴물 수), 연주한 날은 결과 한 줄.</summary>
        private void DrawSerenade(Rect card)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            VillageGui.Card(card, false);
            var line1 = new Rect(card.x + 8 * s, card.y + 3 * s, card.width - 16 * s, 20 * s);
            var line2 = new Rect(card.x + 8 * s, card.y + 24 * s, card.width - 16 * s, 18 * s);
            VillageGui.Label(line2, serenadeHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            if (serenadeDone != null)
            {
                VillageGui.Label(line1, serenadeDone, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
                return;
            }
            string title = VillageText.Get("village.serenade.title", "저녁 연주");
            float tw = VillageGui.TextWidth(title, VillageGui.BodySize, true);
            VillageGui.Label(new Rect(line1.x, line1.y, tw + 2 * s, line1.height), title, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            float bx = line1.x + tw + 10 * s;
            for (int k = 0; k < Instruments.Length; k++)
            {
                if (!save.OwnedInstruments.Contains(Instruments[k])) continue;
                // 버튼 너비는 네 언어 중 가장 긴 글에 맞춘다 (check_text_widths.py 마을 버튼 표와 같이 고친다).
                var b = new Rect(bx, line1.y, 134 * s, 20 * s);
                if (VillageGui.Button(b, serenadeLabels[k], serenadeCounts[k] > 0, false, InstrumentIcon(Instruments[k])))
                    Serenade(Instruments[k]);
                bx += 138 * s;
            }
        }

        private static string InstrumentIcon(Instrument i)
        {
            return i == Instrument.Flute ? "icon.flute" : i == Instrument.Drum ? "icon.drum" : "icon.harp";
        }

        private void Serenade(Instrument instrument)
        {
            PendingConfirm = null;
            var save = Ctx.Save;
            int listeners, levelUps;
            grown.Clear();
            var result = SerenadeRules.Play(save, instrument, new SeededRandom(save.Day * 3371 + 13), out listeners, out levelUps, grown);
            if (result != SerenadeResult.Played)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            // 고른 악기로 짧은 자장가를 예약해 들려준다(서식지와 같은 악기 소리).
            double at = AudioSettings.dspTime + 0.05;
            for (int k = 0; k < LullabyNotes.Length; k++)
                AudioService.ScheduleNote(instrument, LullabyNotes[k], at + k * LullabyStep, 0.8f);
            Ctx.Toast(VillageText.Format("village.toast.serenade", "{0}마리가 연주를 듣고 기분이 좋아졌어요. 경험치 +{1}", listeners, SerenadeRules.ListenExp));
            if (levelUps > MaxLevelToasts) Ctx.Toast(VillageText.Format("village.toast.serenade_level", "레벨이 오른 라비 {0}마리", levelUps));
            else foreach (var g in grown)
                if (g.LevelUps > 0) Ctx.Toast(VillageText.Format("village.toast.upgraded", "{0}이(가) {1}레벨이 됐어요! {2}", VillageText.MonsterName(g.Monster.SpeciesId), g.Monster.Level, StatUps(g)));
            grownAt = Time.unscaledTime;
            levelJinglePending = levelUps > 0;
            version++;
            Ctx.Commit(true); // 울타리 괴물 위에 음표를 띄우려고 마을을 다시 놓는다
        }

        private void ToggleCompanion(MonsterInstance m)
        {
            PendingConfirm = null;
            if (!Ctx.Save.ToggleCompanion(m.Id))
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                Ctx.Toast(VillageText.Get("village.ranch.slots_full", "동료 칸이 가득 찼어요. 오두막 상점에서 늘릴 수 있어요"));
                return;
            }
            AudioService.PlaySfx(SoundKeys.UiToggle);
            work.Refresh(); // 작업대를 맡던 라비를 데려가면 그 작업대를 비운다
            if (Ctx.Save.CompanionIds.Contains(m.Id))
                BrambleSong.Guide.Tutorial.Report(BrambleSong.Logic.TutorialSignal.CompanionPicked); // 받는 곳: 튜토리얼(동료 고르기 단계)
            version++;
            Ctx.Commit(true); // 동료가 울타리에서 나와 플레이어 뒤로 오게 마을을 다시 놓는다
        }

        private static string FoodIcon(Food f)
        {
            return f == Food.Meat ? "icon.meat" : f == Food.Berry ? "icon.berry" : "icon.honey";
        }

        private void Feed(MonsterInstance m, Food food)
        {
            PendingConfirm = null;
            var save = Ctx.Save;
            int coins = save.Coins;
            var result = RanchRules.Feed(m, food, save.Day, ref coins, save.LevelOf(BuildingId.Pantry));
            save.Coins = coins;
            if (result == FeedResult.NotEnoughCoins)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                Ctx.Toast(VillageText.UpgradeReason(UpgradeResult.NotEnoughCoins));
                return;
            }
            if (result == FeedResult.Fed)
            {
                AudioService.PlaySfx(SoundKeys.Feed);
                // 먹이는 능력치·경험치를 올리지 않는다(RanchRules.FeedRaisesStats 끔). 실제로 생기는 일(다음 아침 재료)만 알린다.
                int bonus = RanchRules.ProduceBonus(m.SpeciesId, food);
                if (RanchRules.IsFavorite(m.SpeciesId, food))
                    Ctx.Toast(VillageText.Format("village.toast.fed_favorite", "{0}이(가) 제일 좋아하는 먹이예요! 다음 아침 재료 +{1}", VillageText.MonsterName(m.SpeciesId), bonus));
                else
                    Ctx.Toast(VillageText.Format("village.toast.fed_produce", "{0}이(가) 맛있게 먹었어요. 다음 아침 재료 +{1}", VillageText.MonsterName(m.SpeciesId), bonus));
            }
            version++;
            Ctx.Commit();
        }

        private void Sell(int id)
        {
            var save = Ctx.Save;
            var m = save.FindMonster(id);
            if (m == null) return;
            var spec = MonsterCatalog.Get(m.SpeciesId);
            if (spec == null) return;
            int price = RanchRules.SellPrice(m, spec);
            string name = VillageText.MonsterName(m.SpeciesId);
            if (!save.RemoveMonster(id)) return;
            save.Coins += price;
            work.Refresh();
            AudioService.PlaySfx(SoundKeys.Sell);
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.sold", "{0}을(를) 보냈어요. +{1}멜", name, price));
            version++;
            Ctx.Commit(true);
        }
    }
}
