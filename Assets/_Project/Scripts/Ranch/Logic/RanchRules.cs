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
            "dandelion", "konpeito", "echoling", // 꽃과 단것을 좋아하는 라비(12-28)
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

        /// <summary>
        /// 짝짓기: 돈을 빼고 알을 만든다. 알은 다음 날 아침에 깨어난다.
        /// 알에는 종 기본값 + 부모에게서 물려받은 몫(LabiGrowthRules.Inherit)을 적는다.
        /// </summary>
        public static EggData Breed(MonsterInstance a, MonsterInstance b, ref int coins)
        {
            coins -= BreedCost;
            var spec = MonsterCatalog.Get(a.SpeciesId);
            return new EggData
            {
                SpeciesId = a.SpeciesId,
                Hp = EggStat((a.Hp + b.Hp) / 2.0, spec != null ? spec.BaseHp : 0),
                Attack = EggStat((a.Attack + b.Attack) / 2.0, spec != null ? spec.BaseAttack : 0),
                Speed = EggStat((a.Speed + b.Speed) / 2.0, spec != null ? spec.BaseSpeed : 0),
                ParentVariant = a.IsVariant || b.IsVariant,
                BothParentsVariant = a.IsVariant && b.IsVariant,
            };
        }

        private static double EggStat(double parentAverage, int speciesBase)
        {
            return speciesBase + LabiGrowthRules.Inherit(parentAverage, speciesBase);
        }

        // 색 다른 라비(루미)가 너무 흔하면 귀한 맛이 없어서 낮게 둔다. 새끼가 자라는 며칠과 암수를 맞추는 수고가 생겨
        // 보통 부모는 조금 올리고, 루미끼리 짝을 맞추면 한 단계 더 높다(사용자 12-26).
        /// <summary>서식지에서 테이밍한 라비가 변종일 확률(흔적 길 끝 라비는 따로 늘 변종).</summary>
        public const double WildVariantChance = 0.03;
        /// <summary>부모 둘 다 변종이 아닐 때 새끼가 변종일 확률.</summary>
        public const double HatchVariantChance = 0.08;
        /// <summary>부모 중 한쪽만 변종일 때 새끼가 변종일 확률.</summary>
        public const double HatchVariantChanceFromVariantParent = 0.2;
        /// <summary>부모 둘 다 변종일 때 새끼가 변종일 확률.</summary>
        public const double HatchVariantChanceFromBothVariant = 0.35;

        /// <summary>새끼가 루미일 확률. 부화장 창이 보여 주는 숫자도 이 함수로 센다.</summary>
        public static double LumiChance(bool parentVariant, bool bothVariant, double nurseryBonus)
        {
            return (bothVariant ? HatchVariantChanceFromBothVariant : parentVariant ? HatchVariantChanceFromVariantParent : HatchVariantChance) + nurseryBonus;
        }

        /// <summary>
        /// 새끼: 종 기본값에서 ±10% 흔들리고(변종이면 20% 강하다), 물려받은 몫을 그대로 더한다.
        /// 태어나면 며칠 동안 새끼다(LabiGrowthRules.GrowNights). 암수는 목장에 넣을 때 정한다(GiveGender).
        /// </summary>
        /// <param name="variantBonus">부화장 레벨로 오르는 변종 확률(0~).</param>
        public static MonsterInstance Hatch(int id, EggData egg, IRandom random, double variantBonus = 0)
        {
            bool variant = random.NextDouble() < LumiChance(egg.ParentVariant, egg.BothParentsVariant, variantBonus);
            double f = variant ? 1.2 : 1.0;
            var spec = MonsterCatalog.Get(egg.SpeciesId);
            return new MonsterInstance
            {
                Id = id,
                SpeciesId = egg.SpeciesId,
                IsVariant = variant,
                Hp = BornStat(egg.Hp, spec != null ? spec.BaseHp : 0, f, random),
                Attack = BornStat(egg.Attack, spec != null ? spec.BaseAttack : 0, f, random),
                Speed = BornStat(egg.Speed, spec != null ? spec.BaseSpeed : 0, f, random),
                GrowLeft = LabiGrowthRules.Enabled ? LabiGrowthRules.GrowNights : 0,
            };
        }

        private static int BornStat(double eggStat, int speciesBase, double factor, IRandom random)
        {
            return MonsterInstance.Roll(speciesBase, factor, random) + (int)Math.Round(LabiGrowthRules.CapBonus(eggStat - speciesBase, speciesBase));
        }
    }
}
