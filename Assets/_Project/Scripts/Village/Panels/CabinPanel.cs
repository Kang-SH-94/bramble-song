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

        protected override float ContentHeight(float width)
        {
            return 200 * VillageGui.S;
        }

        protected override void DrawContent(Rect r)
        {
            if (Tab == 1) DrawShop(r);
            else DrawRest(r);
        }

        private void DrawRest(Rect r)
        {
            float s = VillageGui.S;
            var root = Ctx.Root;
            var save = Ctx.Save;
            float y = r.y;
            if (reportText != null)
            {
                VillageGui.Label(new Rect(r.x, y, r.width, r.height), reportText, 12, TextAnchor.UpperLeft);
                return;
            }
            int left = Mathf.Max(0, (int)TimeSlot.Night + 1 - root.Day.NextSlot);
            VillageGui.Label(new Rect(r.x, y, r.width, 20 * s), VillageText.Format("village.cabin.day", "{0}일째 · 오늘 남은 나들이 {1}번", save.Day, left), 12, TextAnchor.MiddleLeft, true);
            y += 24 * s;
            VillageGui.Label(new Rect(r.x, y, r.width, 20 * s), VillageText.Format("village.cabin.income", "오늘 밤 목장 수입 {0}냥", DayFlow.TotalIncome(save)), 11);
            y += 20 * s;
            if (save.Eggs.Count > 0)
            {
                VillageGui.Label(new Rect(r.x, y, r.width, 20 * s), VillageText.Format("village.cabin.eggs", "알 {0}개가 내일 아침에 깨요", save.Eggs.Count), 11);
                y += 20 * s;
            }
            y += 8 * s;
            string sleep = VillageText.Get("village.cabin.sleep", "자고 내일로");
            bool ok;
            if (root.Day.IsOver)
                ok = VillageGui.Button(new Rect(r.x, y, 130 * s, 24 * s), sleep);
            else
                ok = ConfirmButton(new Rect(r.x, y, 360 * s, 24 * s), "sleep", sleep,
                    VillageText.Format("village.cabin.sleep_confirm", "아직 {0}번 더 나갈 수 있어요. 한 번 더 누르면 자요", left));
            if (ok) Sleep();
            y += 30 * s;
            if (VillageGui.Button(new Rect(r.x, y, 130 * s, 22 * s), VillageText.Get("village.cabin.dex", "괴물 도감 보기")))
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
            var save = Ctx.Save;
            float y = r.y;
            y = ShopRow(r, y, VillageText.Get("item.soft_boots.name", "부드러운 신발"), VillageText.Get("item.soft_boots.desc", "뛸 때 발소리가 절반으로 줄어요"),
                ShopRules.SoftBootsPrice, save.HasSoftBoots, 0);
            y = ShopRow(r, y, VillageText.Get("item.moss_cloak.name", "이끼 망토"), VillageText.Get("item.moss_cloak.desc", "경계가 덜 올라요"),
                ShopRules.MossCloakPrice, save.HasMossCloak, 1);
            bool maxSlots = save.CompanionSlots >= ShopRules.MaxCompanionSlots;
            ShopRow(r, y, VillageText.Format("item.companion_slot.name", "동료 칸 ({0}/{1})", save.CompanionSlots, ShopRules.MaxCompanionSlots),
                VillageText.Get("item.companion_slot.desc", "서식지에 함께 데려갈 동료가 한 마리 늘어요"),
                ShopRules.CompanionSlotPrice(save.CompanionSlots), maxSlots, 2);
            // 악기는 팔지 않고 공방에서 만든다. 상점에서 악기를 찾는 사람이 많아(테스트 지적) 흐린 글이 아니라 보통 글로 어디로 가야 하는지 적는다.
            string where = Ctx.Save.LevelOf(BuildingId.Workshop) <= 0
                ? VillageText.Get("village.shop.instruments_build", "악기는 팔지 않아요. 마을 위쪽 빈 터에 악기 공방을 지으면 만들 수 있어요")
                : VillageText.Get("village.shop.instruments", "악기는 악기 공방에서 만들어요");
            VillageGui.Label(new Rect(r.x, r.y + 120 * s, r.width, 20 * s), where, 11, TextAnchor.MiddleLeft);
        }

        private float ShopRow(Rect r, float y, string name, string desc, int price, bool owned, int item)
        {
            float s = VillageGui.S;
            VillageGui.Label(new Rect(r.x, y, 150 * s, 18 * s), name, 12, TextAnchor.MiddleLeft, true);
            VillageGui.Label(new Rect(r.x, y + 17 * s, 300 * s, 16 * s), desc, 10, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            if (owned)
            {
                VillageGui.Label(new Rect(r.x + 310 * s, y, 120 * s, 22 * s), VillageText.UpgradeReason(UpgradeResult.AlreadyOwned), 11, TextAnchor.MiddleLeft, false, VillageGui.Good);
            }
            else if (VillageGui.Button(new Rect(r.x + 310 * s, y, 104 * s, 22 * s), VillageText.Format("village.shop.buy", "사기 {0}냥", price), Ctx.Save.Coins >= price))
            {
                var result = item == 0 ? ShopRules.BuySoftBoots(Ctx.Save) : item == 1 ? ShopRules.BuyMossCloak(Ctx.Save) : ShopRules.BuyCompanionSlot(Ctx.Save);
                if (result == BuyResult.Bought)
                {
                    AudioService.PlaySfx(SoundKeys.Coin);
                    Ctx.Toast(VillageText.Format("village.toast.bought", "{0}을(를) 샀어요", name));
                    Ctx.Commit();
                }
            }
            return y + 38 * s;
        }
    }
}
