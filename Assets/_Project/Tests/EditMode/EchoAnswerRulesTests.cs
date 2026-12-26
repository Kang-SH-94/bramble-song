// 역할: 따라 부르기(동료와 합주, 노래하는 돌)에서 누른 키를 세는 규칙과, 빠르게 이어 누른 키를 받는 규칙 테스트.
// 붙이는 곳: 없음 (EditMode 자동 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class EchoAnswerRulesTests
    {
        // 여우와 흙더미: 3(통통) 1(내려옴)
        private static readonly PhraseKind[] Fox = HabitatPhraseBook.CompanionCall(GateKind.Burrow);

        private static int Press(PhraseKind[] call, int answered, bool expectWrong, PhraseKind kind)
        {
            bool wrong;
            int next = EchoAnswerRules.Next(call, answered, kind, out wrong);
            Assert.AreEqual(expectWrong, wrong);
            return next;
        }

        [Test]
        public void FoxMoundOpensWithThreeThenOne()
        {
            int n = Press(Fox, 0, false, PhraseKind.Bounce);
            Assert.AreEqual(1, n);
            Assert.AreEqual(2, Press(Fox, n, false, PhraseKind.Fall));
        }

        [Test]
        public void PressingTheFirstKeyTwiceStillCountsAsStarted()
        {
            int n = Press(Fox, 0, false, PhraseKind.Bounce);
            n = Press(Fox, n, false, PhraseKind.Bounce);
            Assert.AreEqual(1, n, "3 3 1도 3 1로 받는다");
            Assert.AreEqual(2, Press(Fox, n, false, PhraseKind.Fall));
        }

        [Test]
        public void WrongKeyStartsOver()
        {
            Assert.AreEqual(0, Press(Fox, 0, true, PhraseKind.Fall));
            Assert.AreEqual(0, Press(Fox, 1, true, PhraseKind.Trill));
        }

        [Test]
        public void OnlyTheFirstKeyStartsAnAnswerWhileTheCallIsPlaying()
        {
            Assert.IsTrue(EchoAnswerRules.StartsAnswer(Fox, PhraseKind.Bounce));
            Assert.IsFalse(EchoAnswerRules.StartsAnswer(Fox, PhraseKind.Fall));
            Assert.IsFalse(EchoAnswerRules.StartsAnswer(null, PhraseKind.Fall));
        }

        [Test]
        public void QuickSecondKeyIsNotDroppedWhileTheFirstWaitsForItsBeat()
        {
            // 84박: 토막 1.43초, 반 박 0.36초. 3을 누르고 0.05초 뒤 1을 누르면 3은 아직 울리기 전이라 1.43초보다 많이 남아 1이 버려졌다.
            double phrase = 1.43, half = 0.36;
            Assert.IsFalse(HabitatPhraseBook.AcceptsPhrase(half + phrase - 0.05, phrase), "예전 규칙은 버렸다");
            Assert.IsTrue(HabitatPhraseBook.AcceptsPhrase(half + phrase - 0.05, phrase, half));
            Assert.IsFalse(HabitatPhraseBook.AcceptsPhrase(half + phrase * 2 - 0.1, phrase, half), "하나가 이미 기다리면 셋째는 받지 않는다");
        }
    }
}
