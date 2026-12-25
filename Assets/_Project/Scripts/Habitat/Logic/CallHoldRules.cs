// 역할: 부름 키를 "꾹 누르기"로 쓸지 "한 번 눌러 켜고 끄기"로 쓸지에 따라, 이번 프레임에 불고 있는지를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatControllerCalling이 매 프레임 부른다. 고르는 곳은 옵션의 게임 탭이다.
namespace BrambleSong.Logic
{
    public static class CallHoldRules
    {
        /// <summary>
        /// 이번 프레임에 부는지. was = 앞 프레임에 불고 있었는지, pressed = 이번에 새로 누름, held = 누르고 있음,
        /// can = 부를 수 있는 때(사나운 라비가 덤비면 같은 키가 응원이라 저절로 꺼진다).
        /// </summary>
        public static bool Blowing(bool toggle, bool was, bool pressed, bool held, bool can)
        {
            if (!can) return false;
            if (!toggle) return held;
            return pressed ? !was : was;
        }

        /// <summary>
        /// 이 일이 일어난 뒤에도 켜 둔 연주가 이어지는지. 놀라 달아난 뒤에는 끈다:
        /// 한 번 멈춰야 다시 듣는데, 켜진 채 두면 끄고 켜느라 두 번 눌러야 한다. 다 왔으면 테이밍이 시작되니 끈다.
        /// </summary>
        public static bool StaysOn(CallCue cue) { return cue != CallCue.Startled && cue != CallCue.Bored && cue != CallCue.Arrived; }
    }
}
