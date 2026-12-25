// 역할: 영상·이야기 장면의 "꾹 눌러 건너뛰기" 규칙. 얼마나 눌렀는지 재고, 다 차면 한 번만 알린다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Story/SkipHoldKey가 장면마다 하나씩 들고 매 프레임 부른다.
// 왜 꾹 누르기인가: 한 번 누르면 바로 넘어가면 실수로 다시 보기 힘든 장면을 놓친다.

namespace BrambleSong.Logic
{
    public sealed class SkipHoldRules
    {
        /// <summary>이만큼 누르고 있어야 건너뛴다(초).</summary>
        public const float HoldSeconds = 1f;
        /// <summary>한 프레임에 더하는 시간의 최대(초). 화면이 잠깐 멈췄을 때 짧게 누른 것이 꾹 누른 것으로 세어지지 않게.</summary>
        public const float MaxStep = 0.1f;

        // 장면이 열린 뒤 한 번은 떼어야 재기 시작한다. 앞 장면을 건너뛰며 누르고 있던 키가 다음 장면까지 이어서 넘기지 않게.
        private bool ready;
        private float held;

        /// <summary>얼마나 찼는지(0~1).</summary>
        public float Progress { get { return held >= HoldSeconds ? 1f : held / HoldSeconds; } }

        /// <summary>지금 누르고 있는지와 지난 시간을 넣는다. 이번에 다 찼으면 true(다시 떼고 눌러야 또 찬다).</summary>
        public bool Step(bool pressed, float dt)
        {
            if (!pressed)
            {
                ready = true;
                held = 0f;
                return false;
            }
            if (!ready) return false;
            held += dt < MaxStep ? dt : MaxStep;
            if (held < HoldSeconds) return false;
            ready = false;
            held = 0f;
            return true;
        }
    }
}
