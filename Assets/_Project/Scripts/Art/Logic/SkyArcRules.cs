// 역할: 시간대가 바뀔 때(낮 → 저녁 → 밤 → 다음 날 아침) 보여 주는 "하늘 띠"의 규칙. 해·달의 자리와 하늘 색을 계산한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). DayTransitionView가 매 프레임 부르고, 테스트가 값을 확인한다.
// 하루를 각도 하나로 센다: 0~1은 해가 떠 있는 동안(0 해 뜸, 0.5 한낮, 1 해 짐), 1~2는 달이 떠 있는 동안. 2는 다음 날 해 뜸(=0).
namespace BrambleSong.Logic
{
    public struct SkyBody
    {
        /// <summary>하늘 띠 안 가로 위치 0(왼쪽, 동쪽)~1(오른쪽, 서쪽).</summary>
        public float X;
        /// <summary>지평선 위 높이 0~1. 0 이하이면 지평선 아래라 안 보인다.</summary>
        public float Height;
        public bool Visible;
    }

    public static class SkyArcRules
    {
        /// <summary>시간대가 하늘에서 차지하는 각도. 밤은 달이 높이 뜬 때(1.5)가 아니라 막 오른 때로 둬서 저녁 → 밤이 짧게 이어진다.</summary>
        public static float AngleOf(TimeSlot slot)
        {
            switch (slot)
            {
                case TimeSlot.Morning: return 0.15f;
                case TimeSlot.Day: return 0.5f;
                case TimeSlot.Evening: return 0.85f;
                default: return 1.4f;
            }
        }

        /// <summary>
        /// 이전 시간대에서 다음 시간대로 갈 때 지나갈 각도 구간. 해·달은 늘 앞으로(동 → 서) 움직인다.
        /// 다음이 이전보다 앞이면(밤 → 아침) 하루를 넘겼으니 2를 더한다.
        /// </summary>
        public static void Span(TimeSlot from, TimeSlot to, out float start, out float end)
        {
            start = AngleOf(from);
            end = AngleOf(to);
            if (end <= start) end += 2f;
        }

        /// <summary>이전 시간대와 다른 시간대로 들어갈 때만 바뀜 연출을 한다. 처음 들어가는 화면은 그대로 보여 준다.</summary>
        public static bool ShouldAnimate(int previousSlot, TimeSlot next)
        {
            return previousSlot >= 0 && previousSlot != (int)next;
        }

        /// <summary>연출 진행 0~1을 부드럽게(처음과 끝을 느리게) 바꾼다. 갑자기 움직이지 않게.</summary>
        public static float Ease(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        public static SkyBody Sun(float angle)
        {
            return Body(Wrap(angle));
        }

        public static SkyBody Moon(float angle)
        {
            return Body(Wrap(angle - 1f));
        }

        private static SkyBody Body(float phase)
        {
            var b = new SkyBody();
            if (phase < 0f || phase > 1f) return b;
            b.X = phase;
            b.Height = (float)System.Math.Sin(System.Math.PI * phase);
            b.Visible = true;
            return b;
        }

        /// <summary>각도를 0 이상 2 미만으로.</summary>
        public static float Wrap(float angle)
        {
            float a = angle % 2f;
            if (a < 0f) a += 2f;
            return a;
        }

        // 하늘 색 표: 각도 0(새벽), 0.5(한낮), 1(해 질 녘), 1.5(한밤), 2(새벽). 채도를 낮춰 눈이 편하게 (작업 규칙 10번).
        private static readonly float[] KeyAngles = { 0f, 0.5f, 1f, 1.5f, 2f };
        private static readonly float[,] KeyColors =
        {
            { 0.88f, 0.70f, 0.58f }, // 새벽: 옅은 살구
            { 0.55f, 0.72f, 0.82f }, // 한낮: 옅은 하늘
            { 0.82f, 0.52f, 0.40f }, // 해 질 녘: 흐린 주황
            { 0.16f, 0.17f, 0.30f }, // 한밤: 남색 (검정이 아니다)
            { 0.88f, 0.70f, 0.58f },
        };

        /// <summary>각도에 맞는 하늘 색(0~1).</summary>
        public static void SkyColor(float angle, out float r, out float g, out float b)
        {
            float a = Wrap(angle);
            int i = 0;
            while (i < KeyAngles.Length - 2 && a > KeyAngles[i + 1]) i++;
            float t = (a - KeyAngles[i]) / (KeyAngles[i + 1] - KeyAngles[i]);
            r = KeyColors[i, 0] + (KeyColors[i + 1, 0] - KeyColors[i, 0]) * t;
            g = KeyColors[i, 1] + (KeyColors[i + 1, 1] - KeyColors[i, 1]) * t;
            b = KeyColors[i, 2] + (KeyColors[i + 1, 2] - KeyColors[i, 2]) * t;
        }
    }
}
