// 역할: 서식지 머리 위 안내(말풍선)가 어떤 키로 하는 일인지 정하는 표(엔진 없음).
// 어디에 쓰나: HabitatController.InteractPrompt가 안내 종류를 정하고, HabitatScreen.DrawPrompt가 키 칸(E 또는 R)을 고른다.
namespace BrambleSong.Logic
{
    /// <summary>머리 위 안내 종류. 저장되지 않는 값이지만 숫자를 직접 적는다(작업 규칙 9번).</summary>
    public enum HabitatPrompt
    {
        None = 0, Exit = 1, Tame = 2, Stone = 3, Node = 4, Pole = 5, Gate = 6, Bush = 7, Play = 8, Rest = 9, Storm = 10,
    }

    public static class PromptKeyRules
    {
        /// <summary>
        /// 악기를 꺼내기만 하는 안내는 악기 키(기본 R)로 보인다. 나머지(살피기·줍기·출구·달래기·돌·합주)는 E.
        /// 노래 자리(확성기) 안내가 E로 남아 있던 버그(사용자 지적: "악기 꺼내기는 R 아니야?") 때문에 표로 모았다.
        /// </summary>
        public static bool UsesInstrumentKey(HabitatPrompt prompt)
        {
            return prompt == HabitatPrompt.Pole || prompt == HabitatPrompt.Play;
        }

        /// <summary>
        /// 머리 위 "악기 꺼내기" 안내를 띄울지. 가락을 들을 것(흔적·무리·길 잃은 라비·반딧불·숨은 라비 덤불)이 가까이 있을 때만 띄운다.
        /// 무리는 구역 어딘가에 있기만 해도 안내가 떠서, 아무것도 없는 평지에서도 "악기 꺼내기"가 계속 보였다(사용자 지적 12-17).
        /// herdDistance: 꾈 수 있는 무리 중 가장 가까운 한 마리까지 거리(없으면 double.MaxValue). nearestBush: 무언가 숨은 덤불까지 거리(없으면 double.MaxValue).
        /// </summary>
        public static bool ShowPlayPrompt(bool trailNear, double herdDistance, bool lostNear, bool fireflyNear, double nearestBush)
        {
            return ShowPlayPrompt(trailNear, herdDistance, lostNear, fireflyNear, nearestBush, HabitatPhraseBook.HearRange);
        }

        /// <summary>위와 같되 가락이 닿는 거리(hearRange)를 받는다. 바람참새(Reach)가 있으면 더 먼 덤불에도 안내를 띄운다.</summary>
        public static bool ShowPlayPrompt(bool trailNear, double herdDistance, bool lostNear, bool fireflyNear, double nearestBush, double hearRange)
        {
            if (trailNear || lostNear || fireflyNear) return true;
            if (herdDistance <= HabitatEventRules.LureRange) return true;
            return nearestBush < hearRange;
        }
    }
}
