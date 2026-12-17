// 역할: 서식지 머리 위 안내(말풍선)가 어떤 키로 하는 일인지 정하는 표(엔진 없음).
// 어디에 쓰나: HabitatController.InteractPrompt가 안내 종류를 정하고, HabitatScreen.DrawPrompt가 키 칸(E 또는 R)을 고른다.
namespace BrambleSong.Logic
{
    /// <summary>머리 위 안내 종류. 저장되지 않는 값이지만 숫자를 직접 적는다(작업 규칙 9번).</summary>
    public enum HabitatPrompt
    {
        None = 0, Exit = 1, Tame = 2, Stone = 3, Node = 4, Pole = 5, Gate = 6, Bush = 7, Play = 8, Rest = 9,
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
    }
}
