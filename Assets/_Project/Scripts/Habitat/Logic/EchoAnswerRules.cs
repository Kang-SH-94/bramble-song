// 역할: 들려준 가락을 따라 누르는 놀이(동료와 합주, 노래하는 돌·별자리·나래)에서 누른 키를 어떻게 셀지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController.DuetPhrase와 HabitatEvents.StonePhrase가 부른다.
// 왜: 부르는 동안 누른 키를 말없이 버려서, 맞게 눌러도 반응이 없고 처음부터 다시 해야 했다(사용자 지적 12-26, 여우와 흙더미).
namespace BrambleSong.Logic
{
    public static class EchoAnswerRules
    {
        /// <summary>아직 부르는 중이어도 이 키를 대답의 시작으로 받을지: 첫 가락이면 받는다.</summary>
        public static bool StartsAnswer(PhraseKind[] call, PhraseKind kind)
        {
            return call != null && call.Length > 0 && call[0] == kind;
        }

        /// <summary>
        /// 누른 뒤의 맞힌 수. 순서가 어긋나도 그 키가 첫 가락이면 틀린 것으로 치지 않고 거기서부터 다시 센다
        /// (3을 두 번 누르고 1을 눌러도 "3 1"로 받는다). 그 밖에는 wrong = true, 0부터 다시.
        /// </summary>
        public static int Next(PhraseKind[] call, int answered, PhraseKind kind, out bool wrong)
        {
            wrong = false;
            if (HabitatPhraseBook.AnswerMatches(call, answered, kind)) return answered + 1;
            if (StartsAnswer(call, kind)) return 1;
            wrong = true;
            return 0;
        }
    }
}
