// 역할: 오두막 창. 자고 내일로 넘어가기(하루 결과 보기)와 상점(장비, 동료 칸).
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 오두막 문 앞에서 E를 누르면 연다.
using System.Text;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class CabinPanel : VillagePanel
    {
        private string reportText;

        /// <summary>"도감 보기"를 눌렀다. VillageScreen이 보고 오두막 창을 닫고 도감을 연다.</summary>
        public bool DexRequested;

        public CabinPanel(VillageContext ctx) : base(ctx) { }

        public override string Title { get { return VillageText.Get("village.cabin.name", "오두막"); } }

        protected override string[] Tabs
        {
            get { return new[] { VillageText.Get("village.tab.rest", "쉬기"), VillageText.Get("village.tab.shop", "상점") }; }
        }

        public override void Open()
        {
            base.Open();
            reportText = null;
            DexRequested = false;
        }

        // 쉬기·상점 글은 저장 값이나 남은 나들이가 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private string dayText, incomeText, eggsText, sleepText, sleepConfirmText, dexText, instrumentsText, ownedText;
        private readonly string[] itemNames = new string[3], itemDescs = new string[3], itemPrices = new string[3];
        private readonly bool[] itemOwned = new bool[3];
        private readonly int[] itemPriceValues = new int[3];
        private const float ShopCardH = 40;

        private void Rebuild()
        {
            var save = Ctx.Save;
            var day = Ctx.Root.Day;
            int now = VillageGui.Stamp(save) * 31 + day.NextSlot;
            if (now == stamp) return;
            stamp = now;
            int left = Mathf.Max(0, (int)TimeSlot.Night + 1 - day.NextSlot);
            dayText = VillageText.Format("village.cabin.day", "{0}일째 · 오늘 남은 나들이 {1}번", save.Day, left);
            incomeText = VillageText.Format("village.cabin.income", "오늘 밤 목장 수입 {0}냥", DayFlow.TotalIncome(save));
            eggsText = save.Eggs.Count > 0 ? VillageText.Format("village.cabin.eggs", "알 {0}개가 내일 아침에 깨요", save.Eggs.Count) : null;
            sleepText = VillageText.Get("village.cabin.sleep", "자고 내일로");
            sleepConfirmText = VillageText.Format("village.cabin.sleep_confirm", "아직 {0}번 더 나갈 수 있어요. 한 번 더 누르면 자요", left);
            dexText = VillageText.Get("village.cabin.dex", "괴물 도감 보기");
            ownedText = VillageText.UpgradeReason(UpgradeResult.AlreadyOwned);
            itemNames[0] = VillageText.Get("item.soft_boots.name", "부드러운 신발");
            itemDescs[0] = VillageText.Get("item.soft_boots.desc", "뛸 때 발소리가 절반으로 줄어요");
            itemOwned[0] = save.HasSoftBoots;
            itemPriceValues[0] = ShopRules.SoftBootsPrice;
            itemNames[1] = VillageText.Get("item.moss_cloak.name", "이끼 망토");
            itemDescs[1] = VillageText.Get("item.moss_cloak.desc", "경계가 덜 올라요");
            itemOwned[1] = save.HasMossCloak;
            itemPriceValues[1] = ShopRules.MossCloakPrice;
            itemNames[2] = VillageText.Format("item.companion_slot.name", "동료 칸 ({0}/{1})", save.CompanionSlots, ShopRules.MaxCompanionSlots);
            itemDescs[2] = VillageText.Get("item.companion_slot.desc", "서식지에 함께 데려갈 동료가 한 마리 늘어요");
            itemOwned[2] = save.CompanionSlots >= ShopRules.MaxCompanionSlots;
            itemPriceValues[2] = ShopRules.CompanionSlotPrice(save.CompanionSlots);
            for (int i = 0; i < 3; i++) itemPrices[i] = itemPriceValues[i].ToString();
            // 악기는 팔지 않고 공방에서 만든다. 상점에서 악기를 찾는 사람이 많아(테스트 지적) 흐린 글이 아니라 보통 글로 어디로 가야 하는지 적는다.
            instrumentsText = save.LevelOf(BuildingId.Workshop) <= 0
                ? VillageText.Get("village.shop.instruments_build", "악기는 팔지 않아요. 마을 위쪽 빈 터에 악기 공방을 지으면 만들 수 있어요")
                : VillageText.Get("village.shop.instruments", "악기는 악기 공방에서 만들어요");
        }

        protected override float ContentHeight(float width)
        {
            float s = VillageGui.S;
            Rebuild();
            if (Tab == 1) return (4 + 3 * (ShopCardH + 4) + 24) * s;
            if (reportText != null)
            {
                // 하루 결과는 줄 수가 바뀐다(알에서 나온 괴물 수). 글 높이를 재서 창을 늘린다(작업 규칙: 길이가 바뀌는 글은 높이를 고정하지 않는다).
                return ReportHeight(width) + (8 + 30) * s;
            }
            return (4 + 64 + 8 + 26 + 6 + 24 + 4) * s;
        }

        private readonly GUIContent reportContent = new GUIContent();
        private float reportWidth = -1, reportHeight;
        private string reportMeasured;

        private float ReportHeight(float width)
        {
            // 글과 너비가 같으면 잰 값을 다시 쓴다(매 프레임 재지 않게).
            if (ReferenceEquals(reportMeasured, reportText) && reportWidth == width) return reportHeight;
            reportMeasured = reportText;
            reportWidth = width;
            reportContent.text = reportText;
            reportHeight = Hud.Style(VillageGui.BodySize, TextAnchor.UpperLeft).CalcHeight(reportContent, width - 28 * VillageGui.S);
            return reportHeight;
        }

        protected override void DrawContent(Rect r)
        {
            Rebuild();
            if (Tab == 1) DrawShop(r);
            else DrawRest(r);
        }

        private void DrawRest(Rect r)
        {
            float s = VillageGui.S;
            var root = Ctx.Root;
            float y = r.y + 4 * s;
            if (reportText != null)
            {
                float h = ReportHeight(r.width);
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, h + 8 * s);
                VillageGui.Card(card);
                VillageGui.Wrapped(new Rect(card.x + 8 * s, card.y + 4 * s, card.width - 16 * s, h), reportText, VillageGui.Ink);
                y = card.yMax + 8 * s;
                if (VillageGui.Button(new Rect(r.x + 6 * s, y, Mathf.Max(130 * s, VillageGui.TextWidth(dexText) + 24 * s), 22 * s), dexText))
                    DexRequested = true;
                return;
            }
            // 오늘 상황 카드
            var info = new Rect(r.x + 6 * s, y, r.width - 12 * s, 64 * s);
            VillageGui.Card(info);
            VillageGui.Label(new Rect(info.x + 8 * s, info.y + 4 * s, info.width - 16 * s, 18 * s), dayText, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Chip(info.x + 8 * s, new Rect(info.x, info.y + 23 * s, info.width, 18 * s), VillageGui.CoinIcon, incomeText);
            if (eggsText != null)
                VillageGui.Label(new Rect(info.x + 8 * s, info.y + 42 * s, info.width - 16 * s, 18 * s), eggsText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y = info.yMax + 8 * s;

            // 자기: 나들이가 남았으면 두 번 눌러야 잔다. 버튼 너비는 긴 확인 글에 맞춰 잰다.
            bool armed = PendingConfirm == "sleep";
            float bw = Mathf.Max(130 * s, VillageGui.TextWidth(armed ? sleepConfirmText : sleepText) + 24 * s);
            var btn = new Rect(r.x + 6 * s, y, Mathf.Min(bw, r.width - 12 * s), 26 * s);
            bool ok = root.Day.IsOver ? VillageGui.Button(btn, sleepText) : ConfirmButton(btn, "sleep", sleepText, sleepConfirmText);
            if (ok) Sleep();
            y += 32 * s;
            if (VillageGui.Button(new Rect(r.x + 6 * s, y, Mathf.Max(130 * s, VillageGui.TextWidth(dexText) + 24 * s), 22 * s), dexText))
                DexRequested = true;
        }

        private void Sleep()
        {
            var report = Ctx.Root.EndDay();
            AudioService.PlaySfx(SoundKeys.JingleDayEnd);
            if (report.Income > 0) AudioService.PlaySfx(SoundKeys.Coin);
            if (report.Hatched.Count > 0) AudioService.PlaySfx(SoundKeys.EggHatch);
            var sb = new StringBuilder();
            sb.Append(VillageText.Format("village.report.morning", "{0}일째 아침이에요", Ctx.Save.Day)).Append('\n');
            sb.Append(VillageText.Format("village.report.income", "목장 수입 +{0}냥", report.Income)).Append('\n');
            foreach (var baby in report.Hatched)
                sb.Append(VillageText.Format("village.report.hatched", "{0}이(가) 알에서 나왔어요!", VillageText.MonsterName(baby.SpeciesId) + (baby.IsVariant ? " ★" : ""))).Append('\n');
            if (report.TrainedLevelUps > 0)
                sb.Append(VillageText.Format("village.report.trained", "훈련으로 {0}마리가 레벨이 올랐어요", report.TrainedLevelUps)).Append('\n');
            reportText = sb.ToString();
            Ctx.Toast(VillageText.Format("village.report.income", "목장 수입 +{0}냥", report.Income));
            // EndDay가 이미 저장했다. 새로 깬 괴물을 목장에 놓으려고 그림만 다시 놓는다.
            if (Ctx.WorldChanged != null) Ctx.WorldChanged();
        }

        private void DrawShop(Rect r)
        {
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            for (int i = 0; i < 3; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, ShopCardH * s);
                VillageGui.Card(card);
                var btn = new Rect(card.xMax - 104 * s, card.y + 9 * s, 96 * s, 22 * s);
                float tw = btn.x - card.x - 16 * s;
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 3 * s, tw, 18 * s), itemNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 20 * s, tw, 16 * s), itemDescs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                if (itemOwned[i])
                    VillageGui.Label(new Rect(btn.x - 40 * s, btn.y, btn.width + 40 * s, btn.height), ownedText, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                else if (VillageGui.Button(btn, itemPrices[i], Ctx.Save.Coins >= itemPriceValues[i], false, VillageGui.CoinIcon))
                    Buy(i);
                y += (ShopCardH + 4) * s;
            }
            VillageGui.Label(new Rect(r.x + 10 * s, y + 2 * s, r.width - 20 * s, 18 * s), instrumentsText, VillageGui.BodySize);
        }

        private void Buy(int item)
        {
            var result = item == 0 ? ShopRules.BuySoftBoots(Ctx.Save) : item == 1 ? ShopRules.BuyMossCloak(Ctx.Save) : ShopRules.BuyCompanionSlot(Ctx.Save);
            if (result != BuyResult.Bought) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.bought", "{0}을(를) 샀어요", itemNames[item]));
            stamp = int.MinValue;
            Ctx.Commit();
        }
    }
}
