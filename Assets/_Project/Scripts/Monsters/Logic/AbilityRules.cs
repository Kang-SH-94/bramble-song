// 역할: 31종으로 늘리며 더한 동료 능력의 숫자와 계산. 서식지 두뇌(HabitatController)가 이 값을 불러 쓴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 숫자를 여기 한 곳에 모아 테스트하고 조절한다.
namespace BrambleSong.Logic
{
    public static class AbilityRules
    {
        /// <summary>솔방울다람쥐(Forage): 재료를 주울 때 더 얻는 개수.</summary>
        public const int ForageExtra = 1;
        /// <summary>광석너구리(Coins): 달래기에 성공하면 더 받는 냥.</summary>
        public const int CoinsExtra = 1;
        /// <summary>반딧불나방(Glow): 저녁·밤 경계 배율.</summary>
        public const double GlowAlertMultiplier = 0.7;
        /// <summary>진흙도롱뇽(RainCalm): 비 오는 날 경계 배율.</summary>
        public const double RainAlertMultiplier = 0.7;
        /// <summary>꽃잎나비(Bloom): 경계가 가라앉는 빠르기 배율.</summary>
        public const double BloomDecayMultiplier = 2.0;
        /// <summary>버섯고슴도치(Shield): 사나운 괴물에게 받는 피해 배율.</summary>
        public const double ShieldDamageMultiplier = 0.5;
        /// <summary>수정도마뱀(Tire): 사나운 괴물에게 주는 피해 배율(더 빨리 지친다).</summary>
        public const double TireDamageMultiplier = 1.5;

        /// <summary>서식지를 나올 때 동료가 가져오는 재료. 없으면 false.</summary>
        public static bool LeaveGift(CompanionAbility ability, out CraftMaterial kind)
        {
            switch (ability)
            {
                case CompanionAbility.Moss: kind = CraftMaterial.Moss; return true;
                case CompanionAbility.Dig: kind = CraftMaterial.Stone; return true;
                default: kind = CraftMaterial.Wood; return false;
            }
        }

        /// <summary>나방·도롱뇽처럼 시간대·날씨에 따라 켜지는 경계 줄이기.</summary>
        public static bool GlowActive(TimeSlot time)
        {
            return time == TimeSlot.Evening || time == TimeSlot.Night;
        }

        /// <summary>사나운 괴물이 동료(또는 플레이어)에게 주는 피해.</summary>
        public static float FierceDamage(int baseAttack, bool hasShield)
        {
            return hasShield ? (float)(baseAttack * ShieldDamageMultiplier) : baseAttack;
        }
    }
}
