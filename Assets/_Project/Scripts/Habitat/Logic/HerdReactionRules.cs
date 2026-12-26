// 역할: 지나가는 무리가 가락을 들었을 때 어떻게 뛰고 무엇을 머리 위에 띄우는지 정하는 계산(엔진 없음).
// 붙이는 곳: 없음. Habitat/HerdReaction(화면·소리)이 부른다. 테스트 HerdReactionRulesTests.
// 왜: 무리가 멈추기만 하고 아무 반응이 없어 연주가 먹히는지 알 수 없었다(사용자 지적 12-26).
namespace BrambleSong.Logic
{
    /// <summary>무리의 반응. 저장하지 않는 값이다.</summary>
    public enum HerdMood
    {
        None = 0,
        /// <summary>귀 기울임: 한 마리씩 차례로 뛰고 음표.</summary>
        Listens = 1,
        /// <summary>좋아하는 가락: 다 같이 크게 뛰고 하트.</summary>
        Loves = 2,
        /// <summary>이미 들은 가락: 뛰지 않고 물음표.</summary>
        Puzzled = 3,
        /// <summary>하트가 다 참: 곁에 와서 계속 춤추고 하트.</summary>
        Dances = 4,
    }

    public static class HerdReactionRules
    {
        /// <summary>반응이 이어지는 박 수. 춤은 무리가 곁에 머무는 동안 이어진다.</summary>
        public const double ReactBeats = 4;
        public const double DanceBeats = 12;
        // 뛰는 높이(설계 픽셀, Actor.Hop과 같은 단위). 동료 춤(3)보다 커야 떨어진 무리에서도 보인다.
        public const float HopListen = 4;
        public const float HopLove = 7;

        public static double BeatsOf(HerdMood mood)
        {
            return mood == HerdMood.None ? 0 : mood == HerdMood.Dances ? DanceBeats : ReactBeats;
        }

        /// <summary>index번째 라비가 지금(반응을 시작한 뒤 beat박) 뛰는 높이. 귀 기울일 때는 박마다 한 마리씩 차례로 뛴다.</summary>
        public static float Hop(HerdMood mood, double beat, int index, int count)
        {
            if (count <= 0 || beat < 0 || beat >= BeatsOf(mood) || mood == HerdMood.Puzzled) return 0;
            if (mood == HerdMood.Listens) return (int)beat % count == index ? CompanionMusicRules.HopHeight(beat, HopListen) : 0;
            return CompanionMusicRules.HopHeight(beat, HopLove);
        }

        /// <summary>이 라비 머리 위에 표시(음표·하트·물음표)를 띄울 때인지. 귀 기울일 때는 뛰는 차례부터 켜진다.</summary>
        public static bool ShowsMark(HerdMood mood, double beat, int index)
        {
            if (beat < 0 || beat >= BeatsOf(mood)) return false;
            return mood != HerdMood.Listens || beat >= index;
        }
    }
}
