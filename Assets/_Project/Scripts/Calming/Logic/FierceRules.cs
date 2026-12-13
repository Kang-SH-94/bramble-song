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

        /// <summary>날이 갈수록 사나운 괴물의 체력이 조금씩 는다(이틀마다 +2).</summary>
        public static int MaxHpOnDay(MonsterSpec spec, int day)
        {
            return spec.BaseHp + (day / 2) * 2;
        }
    }
}
