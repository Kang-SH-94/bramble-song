// 역할: 경계 게이지(0~100). 가득 차면 괴물이 달아난다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
using System;

namespace BrambleSong.Logic
{
    /// <summary>경계를 줄여 주는 것들. 장비와 동료 능력에서 온다.</summary>
    public struct AlertModifiers
    {
        public bool HasCloak;          // 이끼 망토(옛 1단계): 25% 덜 오른다. CloakLevel이 있으면 그쪽을 쓴다
        public int CloakLevel;         // 망토 단계 1~3(GearShopRules.CloakAlert). 0이면 HasCloak만 본다
        public bool HasCalmCompanion;  // 이끼거북 동료: 30% 덜 오른다
        public bool SwampHelperInSwamp; // 늪에서 버섯두꺼비 동료: 절반
        public bool GlowHelper;        // 저녁·밤에 반딧불나방 동료
        public bool RainHelper;        // 비 오는 날 진흙도롱뇽 동료
        public int LevelGap;           // 목동 레벨이 라비 레벨보다 모자란 만큼(TameLevelRules). 0이면 그대로

        public double Multiplier
        {
            get
            {
                double m = 1.0;
                if (CloakLevel > 0) m *= GearShopRules.AlertMultiplier(CloakLevel);
                else if (HasCloak) m *= 0.75;
                if (HasCalmCompanion) m *= 0.7;
                if (SwampHelperInSwamp) m *= 0.5;
                if (GlowHelper) m *= AbilityRules.GlowAlertMultiplier;
                if (RainHelper) m *= AbilityRules.RainAlertMultiplier;
                m *= TameLevelRules.AlertMultiplier(LevelGap);
                return m;
            }
        }
    }

    public static class AlertPenalty
    {
        public const double MissedBeat = 4;
        /// <summary>근처에 음표가 없는데 눌렀을 때. 리듬게임처럼 가볍게 둔다.</summary>
        public const double Stray = 3;
        public const double WrongTiming = 6;
        public const double WrongNote = 10;
        public const double WrongInstrumentProbe = 8;
        /// <summary>달래는 중 괴물에게서 너무 멀어졌을 때 초당.</summary>
        public const double TooFarPerSecond = 40;
    }

    public sealed class AlertGauge
    {
        public const double Max = 100;
        public double Value { get; private set; }
        public bool IsFull { get { return Value >= Max; } }

        /// <summary>경계를 올리고, 가득 찼으면 true.</summary>
        public bool Add(double amount, AlertModifiers modifiers)
        {
            Value = Math.Min(Max, Value + amount * modifiers.Multiplier);
            return IsFull;
        }

        public void Decay(double amount)
        {
            Value = Math.Max(0, Value - amount);
        }

        public void Reset()
        {
            Value = 0;
        }
    }

    /// <summary>
    /// 덤불 주변에서 뛸 때의 발소리 경계.
    /// 거리는 "타일" 단위(시험판의 픽셀 값 ÷ 16)가 아니라 시험판 픽셀 값 그대로 쓴다. Unity 쪽에서 단위를 바꿔 넘긴다.
    /// </summary>
    public static class FootstepRules
    {
        /// <summary>이 거리 안에서 뛰면 경계가 오른다.</summary>
        public const double HearingRange = 80;
        /// <summary>경고 문구를 띄우는 경계 값.</summary>
        public const double WarnAt = 60;

        /// <summary>초당 오르는 양. 가까울수록 빠르다. 범위 밖이면 0.</summary>
        public static double RisePerSecond(double distance, bool hasSoftBoots, bool hasCloak)
        {
            if (distance >= HearingRange) return 0;
            double r = 12 + 38 * (1 - distance / HearingRange);
            if (hasSoftBoots) r *= 0.5;
            if (hasCloak) r *= 0.75;
            return r;
        }

        /// <summary>망토·동료까지 더한 초당 상승량. 망토는 modifiers 쪽에서 한 번만 센다.</summary>
        public static double Rise(double distance, bool hasSoftBoots, AlertModifiers modifiers)
        {
            return RisePerSecond(distance, hasSoftBoots, false) * modifiers.Multiplier;
        }

        /// <summary>신발 단계(0~3, GearShopRules.BootsFootstep)로 줄인 초당 상승량. 망토·동료는 modifiers에서 센다.</summary>
        public static double Rise(double distance, int bootsLevel, AlertModifiers modifiers)
        {
            return RisePerSecond(distance, false, false) * GearShopRules.FootstepMultiplier(bootsLevel) * modifiers.Multiplier;
        }

        /// <summary>뛰지 않을 때 초당 내려가는 양. 덤불 가까이 있으면 천천히 내려간다.</summary>
        public static double DecayPerSecond(double distance)
        {
            return distance < HearingRange ? 3 : 8;
        }
    }
}
