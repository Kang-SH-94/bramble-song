// 역할: 목장 규칙(먹이, 판매 값, 번식). 하루 산물은 RanchProduceRules.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 화면은 이 함수들만 부르고 직접 계산하지 않는다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>저장되는 값이라 숫자를 직접 적는다.</summary>
    public enum Food { Meat = 0, Berry = 1, Honey = 2 }

    public enum FeedResult { Fed, AlreadyFedToday, NotEnoughCoins }

    public static class RanchRules
    {
        /// <param name="pantryLevel">먹이 창고 레벨. 2 이상이면 1멜 싸다.</param>
        public static int FoodCost(Food food, int pantryLevel = 1)
        {
            // 열매 3, 고기 4, 꿀 5: 좋아하는 먹이가 비쌀수록 덤(+2)의 값이 커서 "누구에게 무엇을 줄지" 고를 까닭이 생긴다.
            int cost = food == Food.Berry ? 3 : food == Food.Meat ? 4 : 5;
            return pantryLevel >= 2 ? cost - 1 : cost;
        }

        /// <summary>기능 스위치(작업 규칙 9번): 끄면 좋아하는 먹이가 없고 어떤 먹이든 재료 +1.</summary>
        public static readonly bool FavoriteFoodEnabled = true;

        // 라비마다 좋아하는 먹이(12-25). 고기·열매·꿀이 값만 다르고 효과가 같아서, 실제 동물 식성에 맞춰 나눴다
        // (사냥하는 짐승·벌레 먹는 짐승 = 고기, 꽃·꿀 좋아하는 짐승 = 꿀, 풀·열매 먹는 짐승 = 열매). 표에 없으면 열매.
        // 참고: 스타듀 밸리 선물(좋아하는 선물이면 호감이 더 오름), 팰월드 먹이 상자(종마다 먹는 것이 다름).
        private static readonly string[] MeatLovers =
        {
            "fox", "wolf", "snake", "hawk", "panther", "croc", "owl", "otter", "bat", "crab", "newt", "toad", "mole",
            "hedgehog", "lizard", "chameleon", "scorpion", "mistheron", "mooncatfish", "crystalpangolin", "kiwi", "starcat",
        };
        private static readonly string[] HoneyLovers =
        {
            "bear", "butterfly", "moth", "songbird", "ladybug", "ursa", "cometbird", "wisp", "flowerbadger",
        };

        /// <summary>그 종이 좋아하는 먹이. 목장 창은 이 먹이 버튼을 켜진 모양으로 보여 준다.</summary>
        public static Food FavoriteFood(string speciesId)
        {
            if (Array.IndexOf(MeatLovers, speciesId) >= 0) return Food.Meat;
            if (Array.IndexOf(HoneyLovers, speciesId) >= 0) return Food.Honey;
            return Food.Berry;
        }

        /// <summary>좋아하는 먹이를 먹으면 다음 아침 첫 재료에 더 붙는 수(보통 먹이 +1에 더해서).</summary>
        public const int FavoriteExtra = 1;

        /// <summary>이 먹이를 먹으면 다음 아침 재료가 몇 개 더 나오는지(목장 창·알림 글이 같은 값을 쓴다).</summary>
        public static int ProduceBonus(string speciesId, Food food)
        {
            return RanchProduceRules.FedBonus + (IsFavorite(speciesId, food) ? FavoriteExtra : 0);
        }

        public static bool IsFavorite(string speciesId, Food food)
        {
            return FavoriteFoodEnabled && FavoriteFood(speciesId) == food;
        }

        /// <summary>
        /// 기능 스위치: 먹이가 능력치(힘·체력·빠르기)를 올리는지. 끔(12-21 사용자 결정): 먹여서 힘을 올리면
        /// 힘이 필요한 막힘(큰 바위)이 아무 라비로나 풀려서. 먹이는 이제 기분·산물(먹은 날 +1)에만 쓴다.
        /// </summary>
        public static readonly bool FeedRaisesStats = false;

        /// <summary>
        /// 괴물마다 하루 한 번만 먹일 수 있다. 성공하면 돈을 빼고 먹은 날을 적는다(다음 아침 재료 +1, RanchProduceRules).
        /// FeedRaisesStats를 켜면 능력치도 오른다: 고기 힘 +1, 열매 체력 +2, 꿀 빠르기 +1.
        /// </summary>
        public static FeedResult Feed(MonsterInstance monster, Food food, int today, ref int coins, int pantryLevel = 1)
        {
            if (monster.LastFedDay == today) return FeedResult.AlreadyFedToday;
            int cost = FoodCost(food, pantryLevel);
            if (coins < cost) return FeedResult.NotEnoughCoins;
            coins -= cost;
            monster.LastFedDay = today;
            monster.LastFedFavorite = IsFavorite(monster.SpeciesId, food);
            // 먹이 창고 3레벨: 먹이 효과가 하나 더 크다.
            int extra = pantryLevel >= 3 ? 1 : 0;
            if (!FeedRaisesStats) return FeedResult.Fed;
            switch (food)
            {
                case Food.Meat: monster.Attack += 1 + extra; break;
                case Food.Berry: monster.Hp += 2 + extra; break;
                case Food.Honey: monster.Speed += 1 + extra; break;
            }
            return FeedResult.Fed;
        }

        /// <summary>판매 값: 종류 기본값 ×3 + 레벨당 3 + 변종 15.</summary>
        public static int SellPrice(MonsterInstance monster, MonsterSpec spec)
        {
            return spec.RanchValue * 3 + (monster.Level - 1) * 3 + (monster.IsVariant ? 15 : 0);
        }

        public const int BreedCost = 5;

        /// <summary>같은 종 두 마리만 짝지을 수 있다.</summary>
        public static bool CanBreed(MonsterInstance a, MonsterInstance b, int coins)
        {
            return a != null && b != null && a.Id != b.Id && a.SpeciesId == b.SpeciesId && coins >= BreedCost;
        }

        /// <summary>짝짓기: 돈을 빼고 알을 만든다. 알은 다음 날 아침에 깨어난다.</summary>
        public static EggData Breed(MonsterInstance a, MonsterInstance b, ref int coins)
        {
            coins -= BreedCost;
            return new EggData
            {
                SpeciesId = a.SpeciesId,
                Hp = (a.Hp + b.Hp) / 2.0,
                Attack = (a.Attack + b.Attack) / 2.0,
                Speed = (a.Speed + b.Speed) / 2.0,
                ParentVariant = a.IsVariant || b.IsVariant,
            };
        }

        // 색 다른 라비(변종)가 너무 흔하면 귀한 맛이 없어서 낮게 둔다(사용자 12-17: 부모가 변종이면 20%, 나머지는 예전의 반).
        /// <summary>서식지에서 테이밍한 라비가 변종일 확률(흔적 길 끝 라비는 따로 늘 변종).</summary>
        public const double WildVariantChance = 0.03;
        /// <summary>부모 둘 다 변종이 아닐 때 새끼가 변종일 확률.</summary>
        public const double HatchVariantChance = 0.06;
        /// <summary>부모 중 하나라도 변종일 때 새끼가 변종일 확률.</summary>
        public const double HatchVariantChanceFromVariantParent = 0.2;

        /// <summary>
        /// 새끼: 부모 능력치 평균에서 ±10% 흔들린다. 변종은 6%(부모 중 변종이 있으면 20%) 확률에 부화장 보너스를 더해 나오고 20% 강하다.
        /// </summary>
        /// <param name="variantBonus">부화장 레벨로 오르는 변종 확률(0~).</param>
        public static MonsterInstance Hatch(int id, EggData egg, IRandom random, double variantBonus = 0)
        {
            bool variant = random.NextDouble() < (egg.ParentVariant ? HatchVariantChanceFromVariantParent : HatchVariantChance) + variantBonus;
            double f = variant ? 1.2 : 1.0;
            return new MonsterInstance
            {
                Id = id,
                SpeciesId = egg.SpeciesId,
                IsVariant = variant,
                Hp = MonsterInstance.Roll(egg.Hp, f, random),
                Attack = MonsterInstance.Roll(egg.Attack, f, random),
                Speed = MonsterInstance.Roll(egg.Speed, f, random),
            };
        }
    }
}
