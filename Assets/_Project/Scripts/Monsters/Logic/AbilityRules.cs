// 역할: 31종으로 늘리며 더한 동료 능력의 숫자와 계산. 서식지 두뇌(HabitatController)가 이 값을 불러 쓴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 숫자를 여기 한 곳에 모아 테스트하고 조절한다.
namespace BrambleSong.Logic
{
    public static class AbilityRules
    {
        /// <summary>솔방울다람쥐(Forage): 재료를 주울 때 더 얻는 개수.</summary>
        public const int ForageExtra = 1;
        /// <summary>광석너구리(Coins): 달래기에 성공하면 더 받는 멜.</summary>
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

        /// <summary>
        /// 바람참새(Reach): 서식지에서 분 가락이 더 닿는 거리(타일). 동료가 따라 불러 넓어진 거리에도 더한다.
        /// 판정 폭을 넓히던 옛 능력(Slow) 대신이다. 판정은 동료·건물로 바꾸지 않는다(사용자 12-19).
        /// </summary>
        public const double ReachExtra = 1.2;

        /// <summary>가락이 덤불·흔적·숨은 라비에 닿는 거리. baseRange는 혼자(3.6) 또는 따라 부름(4.5) 거리.</summary>
        public static double HearRange(double baseRange, bool reach)
        {
            return reach ? baseRange + ReachExtra : baseRange;
        }

        /// <summary>이끼양(Warmth): 달래기를 이만큼(0~100) 찬 편안함으로 시작.</summary>
        public const double WarmthStartCalm = 20;
        /// <summary>달빛토끼(Harmony): 어울림이 시작되는 콤보를 이만큼 줄인다.</summary>
        public const int HarmonyComboCut = 2;
        /// <summary>덤불노래새(Chorus): 편안함이 차는 양 배율.</summary>
        public const double ChorusGainMultiplier = 1.25;

        /// <summary>함께 간 동료 능력(쓰러진 동료 제외)으로 달래기 도움 값을 만든다. 같은 능력은 한 번만 센다.</summary>
        public static CalmBoosts Boosts(bool warmth, bool harmony, bool chorus)
        {
            return new CalmBoosts
            {
                StartCalm = warmth ? WarmthStartCalm : 0,
                HarmonyComboCut = harmony ? HarmonyComboCut : 0,
                GainMultiplier = chorus ? ChorusGainMultiplier : 1,
            };
        }

        /// <summary>이슬달팽이·조약돌두더지가 서식지를 나올 때 가져오는 재료 수(도감 능력 글 "1개"와 같아야 한다, RuleTextNumbersTests).</summary>
        public const int GiftAmount = 1;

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
