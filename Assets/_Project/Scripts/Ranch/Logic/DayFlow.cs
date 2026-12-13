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
    }

    public static class DayFlow
    {
        /// <summary>하루 수입 합계. 기분 좋은 괴물은 25% 더 번다.</summary>
        public static int TotalIncome(SaveData save)
        {
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            int sum = 0;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null) continue;
                bool happy = spec.FavoriteArea != RanchArea.None && areas.Contains(spec.FavoriteArea);
                sum += RanchRules.DailyIncome(m, spec, happy);
            }
            return sum;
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
            int nursery = save.LevelOf(BuildingId.Nursery);
            foreach (var egg in save.Eggs)
            {
                var baby = RanchRules.Hatch(save.NextMonsterId++, egg, random, BuildingRules.VariantBonus(nursery));
                save.Ranch.Add(baby);
                report.Hatched.Add(baby);
            }
            save.Eggs.Clear();
            save.Day++;
            save.ClearToday();
            return report;
        }
    }
}
