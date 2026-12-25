// 역할: 사나운 괴물 규칙(인식 범위, 지침, 길들이기 실패 뒤 회복).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 거리 단위는 시험판 픽셀 값이고 Unity 쪽에서 바꿔 넘긴다.
namespace BrambleSong.Logic
{
    public static class FierceRules
    {
        public const double AwareRadius = 56;
        public const double SneakAwareRadius = 32;
        /// <summary>동료는 플레이어보다 덜 눈에 띈다.</summary>
        public const double CompanionRadiusFactor = 0.7;
        /// <summary>체력이 이 비율 아래로 내려가면 지친다(달래서 길들일 수 있다).</summary>
        public const double TiredAt = 0.3;
        /// <summary>지친 뒤 이 비율을 넘게 회복하면 다시 날뛴다.</summary>
        public const double RecoverAt = 0.5;
        /// <summary>길들이기에 실패하면 체력이 이만큼으로 돌아온다.</summary>
        public const double HpAfterFailedTaming = 0.6;

        public static double AwareRadiusFor(bool sneaking)
        {
            return sneaking ? SneakAwareRadius : AwareRadius;
        }

        public static bool NoticesPlayer(double distance, bool sneaking)
        {
            return distance < AwareRadiusFor(sneaking);
        }

        public static bool NoticesCompanion(double distance, bool sneaking)
        {
            return distance < AwareRadiusFor(sneaking) * CompanionRadiusFactor;
        }

        public static bool IsTired(int hp, int maxHp)
        {
            return hp <= maxHp * TiredAt;
        }

        /// <summary>
        /// 종마다 다른 싸움 버릇. 이름·설정과 맞게(작업 규칙 10번: 습성은 설정과 맞아야 한다):
        /// 폭풍매는 하늘에서 멀리 보고 빠르게 내리꽂지만 예고가 길고, 그림자표범은 가까이 와야 알아채지만 빠르게 덮치고,
        /// 늪악어는 진흙 속에서 움직이지 않고 기다리다 가까이 오면 느리게 쫓는다. 예고는 모두 0.35초 이상이라 보고 피할 수 있다.
        /// </summary>
        public static FierceStyle StyleOf(string speciesId)
        {
            switch (speciesId)
            {
                case "hawk": return new FierceStyle { AwareMultiplier = 1.4, SpeedMultiplier = 1.3, Windup = 0.7, Wanders = true };
                // 돌개바람들소: 넓은 들을 보고 있어 조금 멀리서 알아채지만, 앞발로 땅을 긁는 예고가 길고 곧게 돌진한다.
                case "bison": return new FierceStyle { AwareMultiplier = 1.1, SpeedMultiplier = 1.15, Windup = 0.8, Wanders = true };
                case "panther": return new FierceStyle { AwareMultiplier = 0.8, SpeedMultiplier = 1.2, Windup = 0.4, Wanders = true };
                case "croc": return new FierceStyle { AwareMultiplier = 0.7, SpeedMultiplier = 0.6, Windup = 0.6, Wanders = false };
                // 운석코뿔소: 멀리서는 못 보지만 한번 보면 곧게 돌진(예고 길게). 전갈자리전갈: 별빛에 숨어 가까이 와야 알아채고 재빨리 찌른다.
                case "rhino": return new FierceStyle { AwareMultiplier = 0.8, SpeedMultiplier = 1.1, Windup = 0.8, Wanders = true };
                case "scorpion": return new FierceStyle { AwareMultiplier = 0.7, SpeedMultiplier = 1.1, Windup = 0.45, Wanders = false };
                default: return FierceStyle.Plain;
            }
        }

        /// <summary>날이 갈수록 사나운 괴물의 체력이 조금씩 는다(이틀마다 +2).</summary>
        public static int MaxHpOnDay(MonsterSpec spec, int day)
        {
            return spec.BaseHp + (day / 2) * 2;
        }
    }

    /// <summary>사나운 괴물 한 종의 싸움 버릇(FierceRules.StyleOf).</summary>
    public struct FierceStyle
    {
        /// <summary>알아채는 거리 배율.</summary>
        public double AwareMultiplier;
        /// <summary>움직이는 빠르기 배율.</summary>
        public double SpeedMultiplier;
        /// <summary>덮치기 전 움츠리는(예고) 시간, 초.</summary>
        public double Windup;
        /// <summary>알아채기 전에 어슬렁거리는지(false면 제자리에서 기다린다).</summary>
        public bool Wanders;

        public static readonly FierceStyle Plain = new FierceStyle { AwareMultiplier = 1, SpeedMultiplier = 1, Windup = 0.5, Wanders = true };
    }
}
