// 역할: 오두막 창. 자고 내일로 넘어가기(하루 결과 보기), 상점(장비, 동료 칸), 옷장(실타래로 목동 옷 색 바꾸기).
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 오두막 문 앞에서 E를 누르면 연다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class CabinPanel : VillagePanel
    {
        /// <summary>
        /// "자고 내일로"를 눌렀다. VillageScreen이 보고 오두막 창을 닫고 아침 소식(ReportLines)을 알림으로 띄운다.
        /// 예전에는 창 안에 소식을 띄워 둬서, 밤→아침 하늘 연출을 창이 가렸다.
        /// </summary>
        public bool SleepStarted;
        public readonly List<string> ReportLines = new List<string>();
        /// <summary>마지막으로 잔 밤의 결과. VillageScreen이 아침 소식 창(MorningReportWindow)에 넘긴다.</summary>
        public DayEndReport LastReport;

        /// <summary>"도감 보기"를 눌렀다. VillageScreen이 보고 오두막 창을 닫고 도감을 연다.</summary>
        public bool DexRequested;

        public CabinPanel(VillageContext ctx) : base(ctx) { }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow).</summary>
        public override TutorialSignal HelpSignal { get { return TutorialSignal.CabinOpened; } }

        public override string Title { get { return VillageText.Get("village.cabin.name", "오두막"); } }

        protected override string[] Tabs
        {
            get
            {
                bool wardrobeOn = WardrobeRules.Enabled; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
                if (!wardrobeOn) return new[] { VillageText.Get("village.tab.rest", "쉬기"), VillageText.Get("village.tab.shop", "상점") };
                return new[] { VillageText.Get("village.tab.rest", "쉬기"), VillageText.Get("village.tab.shop", "상점"), VillageText.Get("village.tab.wardrobe", "옷장") };
            }
        }

        public override void Open()
        {
            base.Open();
            DexRequested = false;
            SleepStarted = false;
            ReportLines.Clear();
            wardrobe.Open();
        }

        public override void OnClosed()
        {
            base.OnClosed();
            wardrobe.Close();
        }

        private readonly WardrobeSection wardrobe = new WardrobeSection();

        // 쉬기·상점 글은 저장 값이나 남은 나들이가 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        // 목장 산물 미리 보기 칸(재료 번호별 개수와 가장 많은 재료 아이콘). 값이 바뀔 때만 다시 센다.
        private readonly int[] produceCounts = new int[CraftMaterials.Count];
        private string produceIcon = "icon.mat.wood";
        private string dayText, incomeText, eggsText, sleepText, sleepConfirmText, dexText, instrumentsText, ownedText;
        private readonly string[] itemNames = new string[3], itemDescs = new string[3], itemPrices = new string[3];
        private readonly bool[] itemOwned = new bool[3];
        private readonly int[] itemPriceValues = new int[3];
        private const float ShopCardH = 40;
        /// <summary>동료 칸을 늘릴 목동 레벨이 아직 안 됐는지 (단추를 흐리게).</summary>
        private bool slotLocked;

        private void Rebuild()
        {
            var save = Ctx.Save;
            var day = Ctx.Root.Day;
            int now = (VillageGui.Stamp(save) * 31 + day.NextSlot) * 31 + ShepherdLevelRules.Level(save); // 레벨이 오르면 동료 칸 글을 다시 만든다
            if (now == stamp) return;
            stamp = now;
            int left = Mathf.Max(0, (int)TimeSlot.Night + 1 - day.NextSlot);
            dayText = VillageText.Format("village.cabin.day", "{0}일째 · 오늘 남은 나들이 {1}번", save.Day, left);
            System.Array.Clear(produceCounts, 0, produceCounts.Length);
            int produce = RanchProduceRules.Tonight(save, produceCounts);
            produceIcon = VillageGui.MaterialIcon(RanchProduceRules.Most(produceCounts));
            incomeText = VillageText.Format("village.cabin.produce", "내일 아침 목장 재료 {0}개", produce);
            eggsText = save.Eggs.Count == 0 ? null
                : DayFlow.CanHatch(save) ? VillageText.Format("village.cabin.eggs", "알 {0}개가 내일 아침에 깨요", save.Eggs.Count)
                : VillageText.Format("village.cabin.eggs_wait", "알 {0}개가 부화장을 기다려요", save.Eggs.Count);
            sleepText = VillageText.Get("village.cabin.sleep", "자고 내일로");
            sleepConfirmText = VillageText.Format("village.cabin.sleep_confirm", "아직 {0}번 더 나갈 수 있어요. 한 번 더 누르면 자요", left);
            dexText = VillageText.Get("village.cabin.dex", "라비 도감 보기");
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
            int slotLevel = ShepherdLevelRules.LevelForCompanionSlots(save.CompanionSlots + 1);
            slotLocked = !itemOwned[2] && ShepherdLevelRules.Level(save) < slotLevel;
            if (slotLocked) itemDescs[2] = VillageText.Format("item.companion_slot.needs_level", "목동 Lv{0}이 되면 늘릴 수 있어요", slotLevel);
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
            if (Tab == 2) return WardrobeSection.Height * s;
            return (4 + 64 + 8 + 26 + 6 + 24 + 4) * s;
        }

        protected override void DrawContent(Rect r)
        {
            Rebuild();
            if (Tab == 1) DrawShop(r);
            else if (Tab == 2) wardrobe.Draw(r, Ctx);
            else DrawRest(r);
        }

        private void DrawRest(Rect r)
        {
            float s = VillageGui.S;
            var root = Ctx.Root;
            float y = r.y + 4 * s;
            // 오늘 상황 카드
            var info = new Rect(r.x + 6 * s, y, r.width - 12 * s, 64 * s);
            VillageGui.Card(info);
            VillageGui.Label(new Rect(info.x + 8 * s, info.y + 4 * s, info.width - 16 * s, 18 * s), dayText, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Chip(info.x + 8 * s, new Rect(info.x, info.y + 23 * s, info.width, 18 * s), produceIcon, incomeText);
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
            LastReport = report;
            AudioService.PlaySfx(SoundKeys.JingleDayEnd);
            if (report.Hatched.Count > 0) AudioService.PlaySfx(SoundKeys.EggHatch);
            ReportLines.Clear();
            ReportLines.Add(VillageText.Format("village.report.morning", "{0}일째 아침이에요", Ctx.Save.Day));
            foreach (var baby in report.Hatched)
                ReportLines.Add(VillageText.Format("village.report.hatched", "{0}이(가) 알에서 나왔어요!", VillageText.MonsterName(baby.SpeciesId) + (baby.IsVariant ? " ★" : "")));
            for (int i = 0; i < report.Produce.Length; i++)
                if (report.Produce[i] > 0)
                    ReportLines.Add(VillageText.Format("village.report.produce", "목장 라비들이 {0} {1}개를 만들었어요", VillageText.MaterialName((CraftMaterial)i), report.Produce[i]));
            if (report.TrainedLevelUps > 0)
                ReportLines.Add(VillageText.Format("village.report.trained", "훈련으로 {0}마리가 레벨이 올랐어요", report.TrainedLevelUps));
            SleepStarted = true;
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
                else if (VillageGui.Button(btn, itemPrices[i], Ctx.Save.Coins >= itemPriceValues[i] && !(i == 2 && slotLocked), false, VillageGui.CoinIcon))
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
