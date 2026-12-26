// 역할: 무대를 처음 지은 뒤 무대 창을 열면 "박자 맞춰 보기"를 한 번 하게 할지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). StagePanel이 창을 그릴 때 묻는다.
// 왜: 소리 지연 보정은 기기마다 다르고, 공연 결과로 추천하면 값이 끝까지 밀렸다(BandTimingLog.OffsetAdviceEnabled).
//     그래서 공연을 시작하기 전에, 무대가 생긴 때 한 번 소리만 듣고 맞추게 한다(사용자 12-17 "첫 무대를 해금하면 한번 시켜").
//     튜토리얼을 건너뛰었거나 끈 사람(2회차 등)에게는 띄우지 않는다(사용자 12-17 "스킵한 사람은 안 시켜도 괜찮아"). 그 사람은 첫 공연 전 안내(CalibrationDone)만 받는다.
//     무대 도움말 카드가 먼저 뜨므로, 카드·다른 메뉴가 다 닫히고 창이 잠깐 열려 있은 뒤에 띄운다(창 위에 겹쳐 뜨지 않게).
namespace BrambleSong.Logic
{
    public static class StageCalibrationRules
    {
        /// <summary>창을 연 뒤 이만큼(초) 지나서 띄운다. 창 열림 알림으로 도움말 카드가 먼저 올라올 틈을 준다.</summary>
        public const double OpenDelaySeconds = 0.4;

        public static bool ShouldAsk(bool stageBuilt, bool alreadyAsked, bool tutorialSkipped, bool tutorialCardPending, bool otherScreenOpen, bool concertActive, double secondsOpen)
        {
            if (!stageBuilt || alreadyAsked || tutorialSkipped) return false;
            if (tutorialCardPending || otherScreenOpen || concertActive) return false;
            return secondsOpen >= OpenDelaySeconds;
        }
    }
}
