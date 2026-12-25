// 역할: 몸 그림(SpriteRenderer) 대신 뼈대로 그리는 것(목동 ShepherdRig, 라비 LabiRig)의 공통 창구.
// 붙이는 곳: 없음(약속만). 발밑 그림자(GroundBlend)와 동작 이펙트(RabiMotionFx)가 "지금 화면에 보이는지"를 여기에 묻는다:
//   뼈대가 그리는 동안 몸 그림은 그리기가 꺼져 isVisible이 늘 false다.
using UnityEngine;

namespace BrambleSong.Art
{
    public interface IRigBody
    {
        /// <summary>지금 뼈대로 그리는지.</summary>
        bool Active { get; }
        /// <summary>실제로 그리는 것.</summary>
        Renderer DrawnBy { get; }
        /// <summary>몸 오브젝트는 땅에 둔 채 그물만 떠 있는 높이(타일). 그림자가 옅어지고 머리 위 표시가 이만큼 올라간다.</summary>
        float FloatHeight { get; }
    }
}
