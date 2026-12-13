// 역할: 시간대·날씨·서식지에 맞춰 화면 전체 빛(주변광) 색을 천천히 바꾼다.
// 붙이는 곳: 화면(마을·서식지)을 만드는 코드가 AddComponent로 붙이고 SetTarget을 부른다.
// 왜 Light 2D가 아닌가: 지금 화면은 URP 없이 480×270 그림판(LowResView)에 그린다. 그래서 그림판을 화면에 옮길 때
// 색을 곱하는 방식으로 주변광을 낮춘다(검은 판을 덮지 않는다, 작업 규칙 10번). URP 2D로 바꾸면 같은 규칙 값을 Global Light 2D에 넣는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class AmbientLightController : MonoBehaviour
    {
        [SerializeField, Tooltip("다음 빛으로 바뀌는 데 걸리는 시간(초)")] private float blendSeconds = 1.5f;

        private AmbientLight from;
        private AmbientLight to;
        private float t = 1f;

        public void SetTarget(TimeSlot time, Weather weather, HabitatId habitat, bool instant)
        {
            from = Current();
            to = AmbientLightRules.For(time, weather, habitat);
            t = instant ? 1f : 0f;
            Apply(instant ? to : from);
        }

        private void Update()
        {
            if (t >= 1f) return;
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, blendSeconds);
            Apply(AmbientLight.Lerp(from, to, t));
        }

        private void OnDestroy()
        {
            // 화면이 사라지면 다음 화면이 정할 때까지 원래 밝기로 둔다
            LowResView.AmbientTint = Color.white;
        }

        private static AmbientLight Current()
        {
            var c = LowResView.AmbientTint;
            return new AmbientLight(c.r, c.g, c.b, 1f);
        }

        private static void Apply(AmbientLight a)
        {
            // 색 × 세기를 그대로 곱한다. 세기는 규칙 코드가 최소값을 지켜 완전히 깜깜해지지 않는다
            LowResView.AmbientTint = new Color(a.R * a.Intensity, a.G * a.Intensity, a.B * a.Intensity, 1f);
        }
    }
}
