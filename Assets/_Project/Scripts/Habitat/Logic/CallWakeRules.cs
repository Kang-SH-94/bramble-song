// 역할: 숨은 라비가 풀숲을 지나갈 때 둘레의 풀이 얼마나 또렷이 보이는지 정하는 계산(엔진 없음).
// 붙이는 곳: 없음. HabitatCallView가 부른다. 테스트 CallWakeRulesTests.
// 왜: 지나간 풀이 두 칸 뒤까지 또렷이 남아, 라비가 어디까지 왔는지 안 보이고 이상했다(사용자 지적 12-26).
//     시간이 아니라 거리로 재서, 빠른 라비와 느린 라비의 꼬리 길이가 같다.
using System;

namespace BrambleSong.Logic
{
    public static class CallWakeRules
    {
        /// <summary>라비 앞에서 풀이 움직이기 시작하는 거리, 지나간 뒤 다 가라앉는 거리(타일).</summary>
        public const float Ahead = 0.7f, Behind = 0.8f;
        /// <summary>한 구간의 끝 이만큼(0~1)에서는 꼬리를 줄인다: 멈추는 순간 남은 풀이 뚝 사라지지 않게.</summary>
        public const float SettlePart = 0.25f;

        /// <summary>풀의 또렷함(0~1). passed: 지나간 거리(타일, 음수면 아직 앞), t: 이 구간을 간 정도(0~1).</summary>
        public static float Show(float passed, float t)
        {
            if (passed < 0)
            {
                // 흐린 채로 있으면 잔디에 묻히니 앞쪽은 빨리 또렷해진다.
                return Math.Max(0f, Math.Min(1f, 2.5f * (1f + passed / Ahead)));
            }
            float tail = Behind * Math.Min(1f, (1f - t) / SettlePart);
            if (passed >= tail) return passed > 0f ? 0f : 1f;
            float k = passed / tail;
            return 1f - k * k * (3f - 2f * k); // 부드럽게 눕는다
        }
    }
}
