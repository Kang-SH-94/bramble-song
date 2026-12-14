// 역할: 목장 창. 괴물 목록(동료 고르기, 먹이 주기, 팔기)과 목장 레벨 올리기.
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

        private readonly BuildingSection building;
        // 괴물 줄 글자는 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly List<string> rowTexts = new List<string>();
        private readonly List<string> moodTexts = new List<string>();
        private readonly List<string> foodLabels = new List<string>();
        private readonly List<string> statTexts = new List<string>();
        private readonly List<string> incomeTexts = new List<string>();
        private readonly List<string> levelTexts = new List<string>();
        private readonly List<string> sellLabels = new List<string>();
        private readonly List<string> portraitKeys = new List<string>();
        private readonly List<bool> happyFlags = new List<bool>();
        private readonly List<string> sellIds = new List<string>();
        private string tonight;
        private string header;
        private int builtForVersion = -1;
        private int version;

        public RanchPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Ranch);
        }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Ranch); } }

        protected override string[] Tabs
        {
            get { return new[] { VillageText.Get("village.tab.monsters", "괴물"), VillageText.Get("village.tab.building", "건물") }; }
        }

        public override void Open()
        {
            base.Open();
            version++;
        }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Ranch; } }

        // 괴물 카드 칸(논리 픽셀). 오른쪽 250은 버튼 두 줄(동료·팔기 / 먹이 셋), 왼쪽은 그림 칸과 글 세 줄.
        private const float CardH = 58, ButtonsW = 250;
        private float RowHeight { get { return (CardH + 4) * VillageGui.S; } }

        protected override float ContentHeight(float width)
        {
            if (Tab == 1) return building.Height;
            return 26 * VillageGui.S + Mathf.Max(1, Ctx.Save.Ranch.Count) * RowHeight;
        }

        private void Rebuild()
        {
            var save = Ctx.Save;
            int stamp = VillageGui.Stamp(save) * 31 + version;
            if (builtForVersion == stamp) return;
            builtForVersion = stamp;
            header = VillageText.Format("village.ranch.header", "괴물 {0}/{1}마리 · 동료 {2}/{3}",
                save.Ranch.Count, VillageRules.RanchCapacity(save), save.CompanionIds.Count, save.CompanionSlots);
            tonight = VillageText.Format("village.ranch.tonight", "오늘 밤 +{0}", DayFlow.TotalIncome(save));
            var areas = Ctx.Root.RanchAreas();
            rowTexts.Clear();
            statTexts.Clear();
            incomeTexts.Clear();
            moodTexts.Clear();
            happyFlags.Clear();
            levelTexts.Clear();
            sellIds.Clear();
            portraitKeys.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                bool happy = spec != null && spec.FavoriteArea != RanchArea.None && areas.Contains(spec.FavoriteArea);
                int income = spec != null ? RanchRules.DailyIncome(m, spec, happy) : 0;
                // 기분이 좋으면 그렇다고, 아니면 좋아하는 구역과 그 구역이 열리는 목장 레벨을 알려 목장을 키울 이유를 보여 준다.
                string mood = "";
                if (happy) mood = VillageText.Get("village.ranch.happy", "기분 좋음");
                else if (spec != null && spec.FavoriteArea != RanchArea.None)
                    mood = VillageText.Format("village.ranch.wants", "{0} 구역을 좋아해요(목장 {1}레벨)",
                        HintText.AreaName(spec.FavoriteArea), VillageRules.RanchLevelFor(spec.FavoriteArea));
                rowTexts.Add(VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : ""));
                statTexts.Add(VillageText.Format("village.ranch.stats", "체력 {0} · 힘 {1} · 빠르기 {2}", m.Hp, m.Attack, m.Speed));
                incomeTexts.Add(VillageText.Format("village.ranch.income_day", "+{0} /일", income));
                levelTexts.Add(VillageText.Format("village.level", "{0}레벨", m.Level));
                moodTexts.Add(mood);
                happyFlags.Add(happy);
                sellIds.Add("sell" + m.Id);
                portraitKeys.Add("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0");
            }
            foodLabels.Clear();
            int pantry = save.LevelOf(BuildingId.Pantry);
            foreach (var f in Foods) foodLabels.Add(VillageText.FoodName(f) + " " + RanchRules.FoodCost(f, pantry));
            sellLabels.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                sellLabels.Add(VillageText.Format("village.ranch.sell", "팔기 {0}냥", spec != null ? RanchRules.SellPrice(m, spec) : 0));
            }
        }

        protected override void DrawContent(Rect r)
        {
            if (Tab == 1) { building.Draw(r); return; }
            Rebuild();
            float s = VillageGui.S;
            var save = Ctx.Save;
            var top = new Rect(r.x + 8 * s, r.y + 2 * s, r.width - 16 * s, 20 * s);
            VillageGui.Label(top, header, VillageGui.BodySize);
            float tw = VillageGui.TextWidth(tonight) + 14 * s;
            VillageGui.Chip(top.xMax - tw, top, VillageGui.CoinIcon, tonight);
            float y = r.y + 26 * s;
            if (save.Ranch.Count == 0)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 20 * s), VillageText.Get("village.ranch.empty", "아직 목장에 괴물이 없어요. 서식지에서 달래 데려와요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                return;
            }
            string confirm = VillageText.Get("village.ranch.sell_confirm", "한 번 더 누르면 팔아요");
            // 목록을 도는 중에 팔기로 목록이 바뀌면 안 되므로, 누른 일은 기억했다가 다 그린 뒤 한다.
            int sellId = -1;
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
                // 이름 + 레벨, 오른쪽 끝에 하루 수입
                float nameW = VillageGui.TextWidth(rowTexts[i], VillageGui.BodySize, true);
                VillageGui.Label(new Rect(tx, card.y + 3 * s, nameW + 2 * s, 18 * s), rowTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx + nameW + 6 * s, card.y + 3 * s, 60 * s, 18 * s), levelTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                float iw = VillageGui.TextWidth(incomeTexts[i]) + 14 * s;
                VillageGui.Chip(tx + textW - iw, new Rect(tx, card.y + 3 * s, textW, 18 * s), VillageGui.CoinIcon, incomeTexts[i]);
                VillageGui.Label(new Rect(tx, card.y + 20 * s, textW, 16 * s), statTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                VillageGui.Label(new Rect(tx, card.y + 37 * s, textW, 16 * s), moodTexts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, happyFlags[i] ? VillageGui.Good : VillageGui.Dim);

                // 오늘 서식지에서 쓰러진 괴물은 그날은 쉰다(동료로 못 고른다). 이미 동료였다면 빼기만 할 수 있다.
                bool downed = Ctx.Root.Day.DownedToday.Contains(m.Id);
                string companionLabel = downed && !isCompanion ? VillageText.Get("village.ranch.resting", "오늘은 쉬어요")
                    : isCompanion ? VillageText.Get("village.ranch.companion_on", "함께 가요") : VillageText.Get("village.ranch.companion_off", "동료로");
                // 버튼 너비는 네 언어 중 가장 긴 글에 맞춘다 (tools/fonts/check_text_widths.py의 마을 버튼 표와 같이 고친다).
                if (VillageGui.Button(new Rect(bx, card.y + 5 * s, 96 * s, 20 * s), companionLabel, !downed || isCompanion, isCompanion))
                    ToggleCompanion(m);
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (ConfirmButton(new Rect(bx + 100 * s, card.y + 5 * s, 150 * s, 20 * s), sellIds[i], sellLabels[i], confirm, spec != null))
                    sellId = m.Id;

                float by = card.y + 31 * s;
                if (m.LastFedDay == save.Day)
                {
                    VillageGui.Label(new Rect(bx, by, ButtonsW * s, 20 * s), VillageText.Get("village.ranch.full", "오늘은 배불러요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                }
                else
                {
                    for (int f = 0; f < Foods.Length; f++)
                    {
                        if (VillageGui.Button(new Rect(bx + f * 84 * s, by, 82 * s, 20 * s), foodLabels[f], true, false, FoodIcon(Foods[f]))) Feed(m, Foods[f]);
                    }
                }
                y += RowHeight;
            }
            if (sellId >= 0) Sell(sellId);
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
                string stat = food == Food.Meat ? VillageText.Get("village.stat.attack", "힘")
                    : food == Food.Berry ? VillageText.Get("village.stat.hp", "체력") : VillageText.Get("village.stat.speed", "빠르기");
                int amount = food == Food.Berry ? 2 : 1;
                Ctx.Toast(VillageText.Format("village.toast.fed", "{0}의 {1} +{2}", VillageText.MonsterName(m.SpeciesId), stat, amount));
                // 오늘 처음 먹이를 줬으면 아침 선물(RanchGiftRules)을 한 번 알려 준다(돌보기의 보답이 있다는 걸 알게).
                int fedToday = 0;
                foreach (var x in save.Ranch) if (x.LastFedDay == save.Day) fedToday++;
                if (fedToday == 1) Ctx.Toast(VillageText.Get("village.toast.gift_hint", "먹이를 먹은 괴물은 다음 아침에 재료를 물어 오기도 해요"));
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
            AudioService.PlaySfx(SoundKeys.Sell);
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.sold", "{0}을(를) 보냈어요. +{1}냥", name, price));
            version++;
            Ctx.Commit(true);
        }
    }
}
