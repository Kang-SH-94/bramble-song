// 역할: 몸짓 달래기 박 칸이 언제, 얼마나 밝아지는지 정하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음 (정적 도구). GestureCalmHud.DrawSlots가 칸마다 부른다.
// 왜 따로 두나: 예전엔 칸이 박 반 박 앞에서 밝아져(박 앞뒤 반 박을 밝힘) 화면이 바뀌는 순간이 가이드 박 소리 사이(엇박)였다.
// 귀는 박에서 소리를 듣는데 눈은 반 박 앞에서 바뀌어 "화면 움직임과 가이드 박이 안 맞는다"는 소감이 나왔다.
// 이제 칸은 정확히 박 순간에 가장 밝게 번쩍이고 그 박 동안 흐려진다. 테스트로 박 순간에 바뀌는지 지킨다.
namespace BrambleSong.Logic
{
    public static class BeatGlowRules
    {
        /// <summary>박이 아닌 칸의 밝기.</summary>
        public const float BaseGlow = 0.04f;
        /// <summary>박 순간 번쩍임의 밝기.</summary>
        public const float FlashGlow = 0.22f;
        /// <summary>박이 지난 뒤에도 남는 밝기(지금 박 칸 표시).</summary>
        public const float HoldGlow = 0.1f;
        /// <summary>번쩍임이 HoldGlow까지 줄어드는 데 걸리는 박 수.</summary>
        public const double FlashBeats = 0.35;

        /// <summary>지금 박 칸인가: 박 i가 온 순간부터 다음 박 직전까지. current는 마디 안 박 위치(0~4), 아니면 음수.</summary>
        public static bool IsCurrent(double current, int slot)
        {
            return current >= slot && current < slot + 1;
        }

        /// <summary>칸 밝기(0~1). 박 순간에 가장 밝고, 박 전에는 바탕 밝기다.</summary>
        public static float Glow(double current, int slot)
        {
            if (!IsCurrent(current, slot)) return BaseGlow;
            double phase = current - slot;
            if (phase >= FlashBeats) return HoldGlow;
            double k = 1.0 - phase / FlashBeats;
            return (float)(HoldGlow + (FlashGlow - HoldGlow) * k);
        }
    }
}
