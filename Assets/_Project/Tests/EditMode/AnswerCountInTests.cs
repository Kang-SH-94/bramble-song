// 역할: 부름과 대답 사이 세기 마디(4·3·2·1) 규칙 테스트.
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 부름 바로 뒤 대답 첫 박을 잡기 어려웠다.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AnswerCountInTests
    {
        private static CalmSession New(string id)
        {
            return new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, default(CalmBoosts));
        }

        [Test]
        public void CycleIsCallThenCountBarThenAnswer()
        {
            Assume.That(GestureRules.AnswerCountInEnabled, "세기 마디 스위치가 꺼져 있다");
            Assert.AreEqual(4, GestureRules.CallBeats);
            Assert.AreEqual(8, GestureRules.AnswerStart, "부름 4박 + 세기 4박 뒤에 대답");
            Assert.AreEqual(12, GestureRules.CycleBeats, "마디(4박) 단위라 곡의 마디 흐름이 어긋나지 않는다");
        }

        [Test]
        public void EveryAnswerNoteFallsInTheAnswerBar()
        {
            var s = New("hawk");
            double spb = s.SecondsPerBeat;
            s.Tick(s.CycleStart(3));
            foreach (var n in s.Notes)
            {
                int cycle;
                double beat = s.CycleBeat(n.Time + 1e-6, out cycle);
                Assert.GreaterOrEqual(beat, GestureRules.AnswerStart - 1e-3);
                Assert.Less(beat, GestureRules.CycleBeats);
                Assert.AreEqual(n.Cycle, cycle);
            }
        }

        [Test]
        public void CountLeftGoesFourToOneOnlyBetweenCallAndAnswer()
        {
            var s = New("mouse");
            double spb = s.SecondsPerBeat;
            double c0 = s.CycleStart(0);
            Assert.AreEqual(0, s.AnswerCountLeft(c0 + 0.5 * spb), "부름 마디에는 숫자가 없다");
            Assert.AreEqual(4, s.AnswerCountLeft(c0 + 4.1 * spb));
            Assert.AreEqual(3, s.AnswerCountLeft(c0 + 5.1 * spb));
            Assert.AreEqual(2, s.AnswerCountLeft(c0 + 6.1 * spb));
            Assert.AreEqual(1, s.AnswerCountLeft(c0 + 7.9 * spb));
            Assert.AreEqual(0, s.AnswerCountLeft(c0 + 8.1 * spb), "대답 마디에는 숫자가 없다");
            Assert.AreEqual(s.CycleStart(0) + 4 * spb, s.CountInStartOf(0), 1e-9);
        }

        [Test]
        public void PressingDuringCountBarIsNotPunished()
        {
            // ★5(벌점 있음)에서도 세기 마디에 누른 것은 판정·경계 없이 지나간다.
            var s = New("hawk");
            Assume.That(s.Tier.InterruptPenalty > 0);
            double spb = s.SecondsPerBeat;
            double at = s.CycleStart(0) + 5 * spb;
            s.Tick(at - 0.01);
            double alert = s.Alert.Value;
            var o = s.Play(0, at);
            Assert.AreEqual(Judgement.Ignored, o.Judgement);
            Assert.AreEqual(alert, s.Alert.Value, 1e-9);
            Assert.IsTrue(s.Notes.All(n => !n.Judged), "대답 노트를 미리 써 버리지 않는다");
        }

        [Test]
        public void PressingJustBeforeAnswerSaysTooEarly()
        {
            // 솜털쥐 로그(12-17): 대답 첫 박보다 0.15~0.25초 일찍 누른 것이 아무 표시 없이 버려져 성공이 안 났다.
            var s = New("mouse");
            double spb = s.SecondsPerBeat;
            double answerAt = s.CycleStart(0) + GestureRules.AnswerStart * spb;
            s.Tick(answerAt - 0.3);
            double alert = s.Alert.Value;
            var o = s.Play(0, answerAt - 0.2);
            Assert.AreEqual(Judgement.Stray, o.Judgement, "일찍 누른 것을 알려야 한다");
            Assert.Less(o.Offset, -0.1, "빠름으로 알린다");
            Assert.IsFalse(o.Failed);
            Assert.AreEqual(alert, s.Alert.Value, 1e-9, "세기 마디라 벌점은 없다");
            Assert.IsTrue(s.Notes.All(n => !n.Judged), "대답 노트는 남아 있어 다시 누를 수 있다");
        }
    }
}
