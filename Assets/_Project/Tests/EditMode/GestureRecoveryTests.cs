// 역할: 한 박을 놓친 뒤에도 다음 박을 맞힐 수 있는지(실수가 뒤로 번지지 않는지) 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 첫 박을 틀리면 뒤는 복구가 불가능한 수준이었다.
// 원인: 늦게 누른 앞 몸짓 키가 바로 뒤(반 박 뒤) 다른 몸짓의 판정 폭에 들어가, 뒤 몸짓까지 "틀림"으로 먹어 버렸다.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureRecoveryTests
    {
        private static CalmSession New(string id)
        {
            return new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, default(CalmBoosts));
        }

        /// <summary>같은 마디 안에서 키가 다르고 0.3초 안(반 박)에 붙은 두 대답 몸짓을 찾을 때까지 시간을 흘린다.</summary>
        private static bool FindPair(CalmSession s, out NoteEvent a, out NoteEvent b)
        {
            for (int c = 0; c < 30; c++)
            {
                s.Tick(s.CycleStart(c) + 0.001);
                var list = s.Notes.Where(n => !n.Judged).OrderBy(n => n.Time).ToList();
                for (int i = 0; i + 1 < list.Count; i++)
                {
                    if (list[i].Cycle == list[i + 1].Cycle && list[i].Note != list[i + 1].Note && list[i + 1].Time - list[i].Time <= 0.3 && !list[i].IsHold)
                    {
                        a = list[i];
                        b = list[i + 1];
                        return true;
                    }
                }
            }
            a = b = null;
            return false;
        }

        [TestCase("hawk")]
        [TestCase("panther")]
        public void LatePressOfMissedGestureDoesNotEatTheNextOne(string id)
        {
            var s = New(id);
            NoteEvent a, b;
            Assert.IsTrue(FindPair(s, out a, out b), "붙은 두 몸짓이 안 나옴");
            // 앞 몸짓 판정 폭이 막 지난 때(놓침) 앞 몸짓 키를 늦게 누른다.
            double late = a.Time + s.GoodLimit + 0.03;
            s.Tick(late);
            Assume.That(a.Result == Judgement.Miss);
            Assume.That(System.Math.Abs(late - b.Time) <= s.GoodLimit, "뒤 몸짓 판정 폭 안이어야 이 버그가 난다");
            var o = s.Play(a.Note, late);
            Assert.IsFalse(b.Judged, "늦게 누른 앞 키가 뒤 몸짓을 먹었다: " + o.Judgement);
            Assert.AreEqual(Judgement.Stray, o.Judgement);
            Assert.Greater(o.Offset, 0, "늦음으로 알려야 한다");
            // 뒤 몸짓은 제때 누르면 맞는다.
            var hit = s.Play(b.Note, b.Time);
            Assert.That(hit.Judgement == Judgement.Perfect || hit.Judgement == Judgement.Good);
        }

        [TestCase("hawk")]
        [TestCase("panther")]
        public void EarlyPressOfNextGestureDoesNotEatTheCurrentOne(string id)
        {
            var s = New(id);
            NoteEvent a, b;
            Assert.IsTrue(FindPair(s, out a, out b), "붙은 두 몸짓이 안 나옴");
            double early = b.Time - s.GoodLimit - 0.03;
            Assume.That(System.Math.Abs(early - a.Time) <= s.GoodLimit, "앞 몸짓 판정 폭 안이어야 이 버그가 난다");
            s.Tick(early);
            var o = s.Play(b.Note, early);
            Assert.IsFalse(a.Judged, "일찍 누른 뒤 키가 앞 몸짓을 먹었다: " + o.Judgement);
            Assert.AreEqual(Judgement.Stray, o.Judgement);
            Assert.Less(o.Offset, 0, "빠름으로 알려야 한다");
        }
    }
}
