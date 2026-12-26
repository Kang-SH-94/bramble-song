// 역할: "프레임마다 0.9배"처럼 적던 감속을, 프레임 수가 달라도 같은 모습이 되게 시간으로 계산한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). FxParticle(하트·먼지)이 쓴다.
// 왜: 프레임마다 곱하면 165프레임에서 60프레임보다 세 배 가까이 빨리 멈춰, 성공 하트가 거의 안 떠올랐다.
namespace BrambleSong.Logic
{
    public static class FrameDamp
    {
        /// <summary>효과를 만들 때 기준으로 본 프레임 수. 이 프레임에서는 예전과 똑같이 움직인다.</summary>
        public const float BaseFps = 60f;

        /// <summary>dt초 뒤 남는 빠르기의 몫. perFrame = 60프레임에서 한 장마다 남던 몫(예: 0.9).</summary>
        public static float Keep(float perFrame, float dt)
        {
            return (float)System.Math.Pow(perFrame, dt * BaseFps);
        }

        /// <summary>그 dt초 동안 간 거리 ÷ 처음 빠르기. 어떤 프레임으로 나눠 더해도 합이 60프레임 때와 같다.</summary>
        public static float Travel(float perFrame, float dt)
        {
            return (1f - Keep(perFrame, dt)) / ((1f - perFrame) * BaseFps);
        }
    }
}
