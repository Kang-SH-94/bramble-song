// 역할: 화면 효과(번쩍임, 물결, 고리)가 "생긴 뒤 몇 초"인지로 보일지·얼마나 진할지 정하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음 (정적 도구). GestureCalmHud 등 효과 시각을 static에 들고 있는 화면 코드가 부른다.
// 왜: 서식지 시계(Elapsed)는 서식지에 들어갈 때마다 0부터 다시 센다. 앞 서식지에서 적어 둔 효과 시각이 지금 시계보다 크면
// 나이(age)가 음수가 되어 "1 - age" 진하기가 1을 훌쩍 넘었고, 금빛 물결이 노트 길 전체를 불투명하게 덮었다(달래기 창이 노랗게 고장난 버그).
// 이제 음수 나이(시계가 되돌아간 경우)는 끝난 효과로 본다.
namespace BrambleSong.Logic
{
    public static class FxTiming
    {
        /// <summary>효과가 아직 보이는가: 0 ≤ age &lt; duration.</summary>
        public static bool Alive(float age, float duration)
        {
            return age >= 0f && age < duration;
        }

        /// <summary>남은 진하기(1 → 0). 보이지 않는 때는 0. 결과는 늘 0~1이다.</summary>
        public static float Fade(float age, float duration)
        {
            if (!Alive(age, duration) || duration <= 0f) return 0f;
            return 1f - age / duration;
        }
    }
}
