// 역할: 목장 규칙(먹이, 판매 값, 하루 수입, 번식).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 화면은 이 함수들만 부르고 직접 계산하지 않는다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>저장되는 값이라 숫자를 직접 적는다.</summary>
    public enum Food { Meat = 0, Berry = 1, Honey = 2 }

    public enum FeedResult { Fed, AlreadyFedToday, NotEnoughCoins }

    public static class RanchRules
    {
        public static int FoodCost(Food food)
        {
            return food == Food.Berry ? 3 : 4;
        }

        /// <summary>
        /// 괴물마다 하루 한 번만 먹일 수 있다. 성공하면 돈을 빼고 능력치를 올린다.
        /// 고기: 힘 +1, 열매: 체력 +2, 꿀: 빠르기 +1.
        /// </summary>
        public static FeedResult Feed(MonsterInstance monster, Food food, int today, ref int coins)
        {
            if (monster.LastFedDay == today) return FeedResult.AlreadyFedToday;
            int cost = FoodCost(food);
            if (coins < cost) return FeedResult.NotEnoughCoins;
            coins -= cost;
            monster.LastFedDay = today;
            switch (food)
            {
                case Food.Meat: monster.Attack += 1; break;
                case Food.Berry: monster.Hp += 2; break;
                case Food.Honey: monster.Speed += 1; break;
            }
            return FeedResult.Fed;
        }

        /// <summary>판매 값: 종류 기본값 ×3 + 레벨당 3 + 변종 15.</summary>
        public static int SellPrice(MonsterInstance monster, MonsterSpec spec)
        {
            return spec.RanchValue * 3 + (monster.Level - 1) * 3 + (monster.IsVariant ? 15 : 0);
        }

        /// <summary>한 마리의 하루 목장 수입. 꽃밭이 있으면 20% 더.</summary>
        public static int DailyIncome(MonsterInstance monster, MonsterSpec spec, bool hasFlowerBed)
        {
            int raw = spec.RanchValue + (monster.IsVariant ? 4 : 0) + monster.Level / 3;
            return (int)Math.Round(raw * (hasFlowerBed ? 1.2 : 1.0));
        }

        public const int BreedCost = 5;

        /// <summary>같은 종 두 마리만 짝지을 수 있다.</summary>
        public static bool CanBreed(MonsterInstance a, MonsterInstance b, int coins)
        {
            return a != null && b != null && a.Id != b.Id && a.SpeciesId == b.SpeciesId && coins >= BreedCost;
        }

        /// <summary>
        /// 새끼: 부모 능력치 평균에서 ±10% 흔들린다. 변종은 12%(부모 중 변종이 있으면 30%) 확률로 나오고 20% 강하다.
        /// </summary>
        public static MonsterInstance Hatch(int id, MonsterInstance a, MonsterInstance b, IRandom random)
        {
            bool parentVariant = a.IsVariant || b.IsVariant;
            bool variant = random.NextDouble() < (parentVariant ? 0.3 : 0.12);
            double f = variant ? 1.2 : 1.0;
            return new MonsterInstance
            {
                Id = id,
                SpeciesId = a.SpeciesId,
                IsVariant = variant,
                Hp = MonsterInstance.Roll((a.Hp + b.Hp) / 2.0, f, random),
                Attack = MonsterInstance.Roll((a.Attack + b.Attack) / 2.0, f, random),
                Speed = MonsterInstance.Roll((a.Speed + b.Speed) / 2.0, f, random),
            };
        }
    }
}
