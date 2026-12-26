// 역할: 시간대·날씨·서식지에 맞춰 화면 전체 빛(주변광) 색을 천천히 바꾼다.
// 붙이는 곳: 화면(마을·서식지)을 만드는 코드가 AddComponent로 붙이고 SetTarget을 부른다.
// 왜 Light 2D가 아닌가: 지금 화면은 URP 없이 480×270 그림판(LowResView)에 그린다. 그래서 그림판을 화면에 옮길 때
// 색을 곱하는 방식으로 주변광을 낮춘다(검은 판을 덮지 않는다, 작업 규칙 10번). URP 2D로 바꾸면 같은 규칙 값을 Global Light 2D에 넣는다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public sealed class AmbientLightController : MonoBehaviour
    {
        [SerializeField, Tooltip("다음 빛으로 바뀌는 데 걸리는 시간(초)")] private float blendSeconds = 1.5f;

        [SerializeField, Tooltip("시간대가 바뀌어 들어올 때 빛이 이전 시간대에서 새 시간대로 바뀌는 시간(초). 하늘 띠 연출과 같은 길이")]
        private float timeChangeSeconds = DayTransitionView.DurationSeconds;

        // 마지막으로 보여 준 시간대(-1 = 아직 없음). 화면이 바뀌어도 기억해야 해서 정적 값이다.
        [NoAutoStaticsCleanup] // 빠른 Play: 아래 ResetStatics가 Play마다 직접 되돌린다
        private static int lastShownSlot = -1;

        // 지금 화면 빛을 정하는 화면. 옛 화면이 늦게 지워지며 새 화면의 빛을 지우지 않게 한다(AmbientTintOwner 설명 참고).
        [NoAutoStaticsCleanup] // 빠른 Play: 아래 ResetStatics가 Play마다 직접 되돌린다
        private static readonly AmbientTintOwner tintOwner = new AmbientTintOwner();

        // 빠른 Play(도메인 다시 읽기 끔)에서 지난 Play의 시간대가 남지 않게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastShownSlot = -1;
            tintOwner.Clear();
        }

        private AmbientLight from;
        private AmbientLight to;
        private float t = 1f;
        private DayTransitionView transitionView;
        // 지금 시간대·날씨 빛(폭풍을 얹기 전)과 폭풍 어둠·번개 빛. 폭풍 값은 StormEffects가 매 프레임 준다.
        private AmbientLight shown = new AmbientLight(1f, 1f, 1f, 1f);
        private float stormDark, stormLight;

        /// <summary>폭풍 어둠(0~1)과 번개 빛(0~1)을 시간대 빛 위에 얹는다. 둘 다 0이면 평소 빛.</summary>
        public void SetStorm(float dark, float light)
        {
            if (dark == stormDark && light == stormLight) return;
            stormDark = dark;
            stormLight = light;
            Apply(shown);
        }

        /// <summary>하늘 띠 연출이 화면에 떠 있는 중인지. 화면은 이 동안 위쪽 알림을 미뤄 띠와 겹치지 않게 한다.</summary>
        public bool TransitionPlaying { get { return transitionView != null && transitionView.enabled; } }

        /// <summary>하늘 띠를 바로 끝낸다. 화면 전체를 쓰는 창(오두막 등)을 띠가 도는 사이에 열면 띠가 창의 글을 덮는다.</summary>
        public void HideTransition()
        {
            if (TransitionPlaying) transitionView.enabled = false;
        }

        public void SetTarget(TimeSlot time, Weather weather, HabitatId habitat, bool instant)
        {
            from = Current();
            tintOwner.Claim(this);
            to = AmbientLightRules.For(time, weather, habitat);
            t = instant ? 1f : 0f;
            Apply(instant ? to : from);
        }

        /// <summary>
        /// 화면에 들어올 때 부른다. 지난번에 보여 준 시간대와 다르면(낮 → 밤 등) 이전 시간대 빛에서 천천히 바꾸고
        /// 해·달이 움직이는 하늘 띠를 잠깐 보여 준다. 같거나 처음이면 바로 그 빛으로 둔다.
        /// </summary>
        public void EnterTime(TimeSlot time, Weather weather, HabitatId habitat)
        {
            tintOwner.Claim(this);
            int previous = lastShownSlot;
            lastShownSlot = (int)time;
            if (!SkyArcRules.ShouldAnimate(previous, time))
            {
                SetTarget(time, weather, habitat, true);
                return;
            }
            from = AmbientLightRules.For((TimeSlot)previous, weather, habitat);
            to = AmbientLightRules.For(time, weather, habitat);
            blendSeconds = timeChangeSeconds;
            t = 0f;
            Apply(from);
            transitionView = gameObject.AddComponent<DayTransitionView>();
            transitionView.Begin((TimeSlot)previous, time);
        }

        private void Update()
        {
            if (t >= 1f) return;
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, blendSeconds);
            // 하늘 띠와 같은 부드러운 곡선으로 바꿔 해가 지는 것과 빛이 어두워지는 것이 맞아 보이게 한다
            Apply(AmbientLight.Lerp(from, to, SkyArcRules.Ease(t)));
        }

        private void OnDestroy()
        {
            // 화면이 사라지면 다음 화면이 정할 때까지 원래 밝기로 둔다.
            // 새 화면이 이미 빛을 정했으면 건드리지 않는다: OnDestroy는 새 화면이 만들어진 뒤 그 프레임 끝에 불린다.
            if (tintOwner.Release(this)) LowResView.AmbientTint = Color.white;
        }

        private AmbientLight Current()
        {
            // 폭풍이 얹힌 화면 색이 아니라 얹기 전 빛에서 이어 간다(폭풍 어둠이 두 번 곱해지지 않게).
            if (stormDark > 0 || stormLight > 0) return shown;
            var c = LowResView.AmbientTint;
            return new AmbientLight(c.r, c.g, c.b, 1f);
        }

        private void Apply(AmbientLight a)
        {
            shown = a;
            if (!tintOwner.Owns(this)) return; // 이미 다른 화면이 빛을 정한다
            // 색 × 세기를 그대로 곱한다. 세기는 규칙 코드가 최소값을 지켜 완전히 깜깜해지지 않는다
            float r = a.R * a.Intensity, g = a.G * a.Intensity, b = a.B * a.Intensity;
            StormSkyRules.Apply(ref r, ref g, ref b, stormDark, stormLight);
            LowResView.AmbientTint = new Color(r, g, b, 1f);
        }
    }
}
