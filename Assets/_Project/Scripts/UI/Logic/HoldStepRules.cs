// 역할: 숫자를 1씩 바꾸는 줄(소리 지연 보정)을 꾹 누르고 있으면 점점 크게 바뀌게 하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). AudioOffsetPick이 한 칸 옮길 때마다 묻는다.
// 왜: 5씩만 바뀌면 딱 맞출 수 없고(테스터 지적), 1씩만 바뀌면 -125에서 0까지 너무 오래 걸린다.
namespace BrambleSong.Logic
{
    public sealed class HoldStepRules
    {
        /// <summary>앞 걸음과 이 시간(초) 안에 이어지면 꾹 누르고 있는 것으로 본다. 메뉴의 되풀이 간격(0.09초)에 느린 프레임 여유를 더했다.</summary>
        public const double SameHoldSeconds = 0.15;
        /// <summary>꾹 누른 채 이만큼 1씩 옮긴 뒤부터 크게 옮긴다.</summary>
        public const int SmallSteps = 10;
        public const int BigStep = 5;

        private double lastAt = double.NegativeInfinity;
        private int lastDirection, run;

        /// <summary>이번에 옮길 크기. 톡톡 누르면 늘 1, 꾹 누르고 있으면 SmallSteps번 뒤부터 BigStep.</summary>
        public int NextSize(double now, int direction)
        {
            bool holding = direction == lastDirection && now >= lastAt && now - lastAt <= SameHoldSeconds;
            run = holding ? run + 1 : 0;
            lastAt = now;
            lastDirection = direction;
            return run >= SmallSteps ? BigStep : 1;
        }
    }
}
