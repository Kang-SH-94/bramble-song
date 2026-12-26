// 역할: 하루가 끝날 때의 규칙(목장 산물, 알 깨기, 날짜 넘기기).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public sealed class DayEndReport
    {
        public List<MonsterInstance> Hatched = new List<MonsterInstance>();
        /// <summary>밤사이 다 자란 새끼(LabiGrowthRules).</summary>
        public List<MonsterInstance> GrownUp = new List<MonsterInstance>();
        /// <summary>훈련장에서 경험치를 받아 레벨이 오른 괴물 수.</summary>
        public int TrainedLevelUps;
        /// <summary>목장 라비가 밤사이 만든 재료(재료 번호별 개수, RanchProduceRules). 목장은 멜 대신 재료를 낸다(사용자 12-17).</summary>
        public int[] Produce = new int[CraftMaterials.Count];
        /// <summary>그 재료를 어느 라비가 왜 가져왔는지(동료 포함 모든 라비). 합치면 Produce와 같다.</summary>
        public List<RanchGift> Gifts = new List<RanchGift>();
        /// <summary>아침 먹이를 못 먹어 오늘 일을 쉬는 목장 라비 수(RanchWorkRules.MorningFeed).</summary>
        public int RanchHungry;
    }

    public static class DayFlow
    {
        /// <summary>오늘 밤 알이 깰 수 있는지. 부화장(1레벨 이상)이 있어야 한다. 오두막 안내 글도 이것을 본다.</summary>
        public static bool CanHatch(SaveData save)
        {
            return save.LevelOf(BuildingId.Nursery) > 0;
        }

        public static DayEndReport EndDay(SaveData save, IRandom random)
        {
            var report = new DayEndReport();
            // 훈련장: 오늘 동료로 안 나간 괴물도 경험치를 받는다.
            int trainExp = BuildingRules.TrainingExp(save.LevelOf(BuildingId.TrainingYard));
            if (trainExp > 0)
            {
                foreach (var m in save.Ranch)
                {
                    if (save.CompanionIds.Contains(m.Id)) continue;
                    if (m.GainExp(trainExp, random) > 0) report.TrainedLevelUps++;
                }
            }
            // 목장 산물: 라비마다 종류·등급에 맞는 재료를 낸다(먹이를 먹은 라비는 하나 더).
            // 날짜를 넘기기 전에(LastFedDay가 오늘인 동안) 센다. 난수를 안 써서 알 깨기 난수 순서와 엮이지 않는다.
            RanchProduceRules.Collect(save, report.Produce, report.Gifts);
            // 새끼 자라기: 오늘 밤 태어날 라비가 태어나자마자 하룻밤 자라지 않게 알보다 먼저 센다.
            bool serenade = SerenadeRules.PlayedToday(save);
            foreach (var m in save.Ranch) if (LabiGrowthRules.GrowOneNight(m, serenade)) report.GrownUp.Add(m);
            int nursery = save.LevelOf(BuildingId.Nursery);
            // 알은 부화장이 있어야 깬다. 부화장 전에 얻은 알(둥지·상인·공연 보상)은 버리지 않고
            // 그대로 두었다가 부화장을 지은 다음 아침에 깬다(부화장 없이 알이 깨던 버그).
            if (CanHatch(save))
            {
                foreach (var egg in save.Eggs)
                {
                    var baby = RanchRules.Hatch(save.NextMonsterId++, egg, random, BuildingRules.VariantBonus(nursery));
                    LabiGrowthRules.GiveGender(save, baby, random);
                    save.Ranch.Add(baby);
                    report.Hatched.Add(baby);
                }
                save.Eggs.Clear();
            }
            save.Day++;
            save.ClearToday();
            // 목장 일: 목장이 있으면 처음 작업대를 놓고(옛 저장 포함), 아침 먹이를 먹인다(못 먹은 라비는 오늘 일만 쉼).
            RanchWorkRules.EnsureStarters(save);
            RanchWorkRules.MorningFeed(save);
            report.RanchHungry = save.RanchHungryIds.Count;
            return report;
        }
    }
}
