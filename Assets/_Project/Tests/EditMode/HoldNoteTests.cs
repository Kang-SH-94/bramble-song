// 역할: 길게 누르는 몸짓(홀드) 규칙 테스트. 음이 이어져야 할 자리에서 툭 끊기지 않게 하는 놀이.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HoldNoteTests
    {
        private static CalmSession New(string id)
        {
            // 난수 0: 몸짓 자리가 앞에서부터 차고, 비어 있는 긴 자리는 홀드가 된다.
            return new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.0), CalmStyle.GestureAnswer, default(CalmBoosts));
        }

        [Test]
        public void HoldsOnlyWhereThereIsRoomBeforeTheNextGesture()
        {
            var rules = GestureRules.ForGrade(3, 100);
            var holds = new double[8];
            GestureRules.AssignHolds(rules, new[] { 0.0, 1.0, 3.0 }, 3, new FixedRandom(0.0), holds);
            Assert.AreEqual(0, holds[0], 1e-9, "다음 몸짓까지 1박뿐이면 짧게");
            Assert.AreEqual(1.5, holds[1], 1e-9, "2박 비면 1.5박 홀드(떼고 다음을 누를 반 박)");
            Assert.AreEqual(0, holds[2], 1e-9, "마디 끝까지 1박뿐");
            GestureRules.AssignHolds(rules, new[] { 0.0 }, 1, new FixedRandom(0.0), holds);
            Assert.AreEqual(GestureRules.MaxHoldBeats, holds[0], 1e-9, "길어도 2박까지");
            GestureRules.AssignHolds(rules, new[] { 0.0 }, 1, new FixedRandom(0.99), holds);
            Assert.AreEqual(0, holds[0], 1e-9, "확률에 안 걸리면 짧게");
        }

        [Test]
        public void HoldingToTheEndGivesBonusAndKeepsPhraseClean()
        {
            var s = New("mouse");
            var n = s.Notes.First();
            Assert.IsTrue(n.IsHold);
            Assert.AreEqual(s.Cues.First().HoldBeats, n.HoldBeats, 1e-9, "부름 몸짓과 대답의 길이가 같다");
            s.Tick(n.Time - 0.01);
            s.Play(n.Note, n.Time);
            Assert.AreSame(n, s.Holding);
            double before = s.Calm;
            var r = s.Tick(n.HoldEndAt + 0.01);
            Assert.IsTrue(r.HoldDone);
            Assert.IsTrue(n.HoldDone);
            Assert.IsNull(s.Holding);
            Assert.Greater(s.Calm, before);
            // 다 이은 뒤 떼는 것은 아무 일 없음.
            Assert.AreEqual(Judgement.Ignored, s.Release(n.Note, n.HoldEndAt + 0.05).Judgement);
            var close = s.Tick(s.CycleStart(1) + 0.01);
            Assert.IsTrue(close.PhraseClean);
        }

        [Test]
        public void ReleasingJustBeforeTheEndStillCounts()
        {
            var s = New("mouse");
            var n = s.Notes.First();
            s.Tick(n.Time - 0.01);
            s.Play(n.Note, n.Time);
            var o = s.Release(n.Note, n.HoldEndAt - 0.1 * s.SecondsPerBeat);
            Assert.AreEqual(Judgement.HoldDone, o.Judgement);
        }

        [Test]
        public void EasyHoldBreakHasNoPenaltyButPhraseIsNotClean()
        {
            var s = New("mouse");
            var n = s.Notes.First();
            s.Tick(n.Time - 0.01);
            s.Play(n.Note, n.Time);
            var o = s.Release(n.Note, n.Time + 0.5 * s.SecondsPerBeat);
            Assert.AreEqual(Judgement.HoldBroken, o.Judgement);
            Assert.IsTrue(n.HoldBroken);
            Assert.AreEqual(0, s.Alert.Value, 1e-9);
            var close = s.Tick(s.CycleStart(1) + 0.01);
            Assert.IsTrue(close.PhraseEnded);
            Assert.IsFalse(close.PhraseClean);
        }

        [Test]
        public void ExactTierHoldBreakRaisesAlertAndBreaksCombo()
        {
            var s = New("turtle");
            var n = s.Notes.FirstOrDefault(x => x.IsHold);
            Assume.That(n != null, "이 씨앗에서는 홀드가 없다");
            // 앞 대답을 맞혀 콤보를 만든다.
            foreach (var m in s.Notes.Where(x => x.Time < n.Time).ToList())
            {
                s.Tick(m.Time - 0.01);
                s.Play(m.Note, m.Time);
            }
            s.Tick(n.Time - 0.01);
            s.Play(n.Note, n.Time);
            Assert.Greater(s.Combo, 0);
            double before = s.Alert.Value;
            var o = s.Release(n.Note, n.Time + 0.3 * s.SecondsPerBeat);
            Assert.AreEqual(Judgement.HoldBroken, o.Judgement);
            Assert.Greater(s.Alert.Value, before);
            Assert.AreEqual(0, s.Combo);
        }

        [Test]
        public void ReleasingAnotherKeyDoesNotBreakTheHold()
        {
            var s = New("mouse");
            var n = s.Notes.First();
            s.Tick(n.Time - 0.01);
            s.Play(n.Note, n.Time);
            Assert.AreEqual(Judgement.Ignored, s.Release((n.Note + 1) % 4, n.Time + 0.2).Judgement);
            Assert.AreSame(n, s.Holding);
        }
    }
}
