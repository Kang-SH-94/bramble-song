// 역할: 하루가 끝날 때의 규칙(목장 수입, 알 깨기, 날짜 넘기기).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public sealed class DayEndReport
    {
        public int Income;
        public List<MonsterInstance> Hatched = new List<MonsterInstance>();
        /// <summary>훈련장에서 경험치를 받아 레벨이 오른 괴물 수.</summary>
        public int TrainedLevelUps;
        /// <summary>목장 괴물이 아침에 물어 온 재료(재료 번호별 개수, RanchGiftRules).</summary>
        public int[] Gifts = new int[(int)CraftMaterial.Fang + 1];
    }

    public static class DayFlow
    {
        /// <summary>하루 수입 합계. 기분 좋은 괴물(좋아하는 구역 또는 오늘 저녁 연주를 들음, SerenadeRules.IsHappy)은 25% 더 번다.</summary>
        public static int TotalIncome(SaveData save)
        {
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            int sum = 0;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null) continue;
                bool happy = SerenadeRules.IsHappy(save, spec, areas);
                sum += RanchRules.DailyIncome(m, spec, happy);
            }
            return sum;
        }

        /// <summary>오늘 밤 알이 깰 수 있는지. 부화장(1레벨 이상)이 있어야 한다. 오두막 안내 글도 이것을 본다.</summary>
        public static bool CanHatch(SaveData save)
        {
            return save.LevelOf(BuildingId.Nursery) > 0;
        }

        public static DayEndReport EndDay(SaveData save, IRandom random)
        {
            var report = new DayEndReport { Income = TotalIncome(save) };
            save.Coins += report.Income;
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
            // 아침 선물: 오늘 먹이를 먹은 괴물이 재료를 물어 온다. 날짜를 넘기기 전에(LastFedDay가 오늘인 동안) 센다.
            // 선물은 따로 씨앗을 쓴다: 알 깨기 등 기존 결과의 난수 순서를 바꾸지 않게.
            RanchGiftRules.Collect(save, new SeededRandom(save.Day * 4099 + 7), report.Gifts);
            int nursery = save.LevelOf(BuildingId.Nursery);
            // 알은 부화장이 있어야 깬다. 부화장 전에 얻은 알(둥지·상인·공연 보상)은 버리지 않고
            // 그대로 두었다가 부화장을 지은 다음 아침에 깬다(부화장 없이 알이 깨던 버그).
            if (CanHatch(save))
            {
                foreach (var egg in save.Eggs)
                {
                    var baby = RanchRules.Hatch(save.NextMonsterId++, egg, random, BuildingRules.VariantBonus(nursery));
                    save.Ranch.Add(baby);
                    report.Hatched.Add(baby);
                }
                save.Eggs.Clear();
            }
            save.Day++;
            save.ClearToday();
            return report;
        }
    }
}
