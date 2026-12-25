// 역할: 부르기 도움말 카드("흔들리는 덤불에 라비가 숨어 있어요")를 띄울 거리를 정하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음. HabitatController.CheckHiddenSeen이 부른다. 화면에 다 보이는지는 ViewRules가 따로 본다.
// 왜: 부름 범위를 넓힌 뒤에도 카드는 덤불 3.6칸 안에서만 떠서, 멀리서 부르는 사람은 세 번째 라비에서야 봤다(사용자 지적).
namespace BrambleSong.Logic
{
    public static class HiddenIntroRules
    {
        /// <summary>이 거리 안의 숨은 덤불이 보이면 카드를 띄운다. 걷는 중에는 덤불이 흔들리는 거리, 악기를 꺼냈으면 부름이 들리는 거리까지.</summary>
        public static float SeenRange(bool callEnabled, bool instrumentOut, float rustleRange, float callRange, float phraseRange)
        {
            if (!callEnabled) return phraseRange;
            return instrumentOut && callRange > rustleRange ? callRange : rustleRange;
        }
    }
}
