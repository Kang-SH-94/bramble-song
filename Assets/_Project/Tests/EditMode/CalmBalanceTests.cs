// 역할: 달래기 난이도 점검. 괴물마다 "꽤 잘 치는 사람"(음표 10개 중 8개를 맞힘)이 실패 없이 친해질 수 있는지,
//       완벽하게 치면 얼마나 걸리는지 본다. 악보나 수치를 바꿨을 때 너무 어려워지는 것을 막는다.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmBalanceTests
    {
        /// <summary>음표 차례마다 hitEvery번 중 하나를 놓치고 나머지는 good 오차로 친다. 끝난 시각(초)을 돌려주고 실패면 -1.</summary>
        private static double Simulate(string id, int missEvery, double offset, int day = 5)
        {
            var s = new CalmSession(MonsterCatalog.Get(id), 0, day, 0, new AlertModifiers(), new FixedRandom(0.99));
            int count = 0;
            var skipped = new System.Collections.Generic.HashSet<int>();
            for (double t = 0; t < 300; t += 0.01)
            {
                var due = s.Notes.FirstOrDefault(x => !x.Judged && !skipped.Contains(x.Index) && x.Time + offset <= t);
                if (due != null)
                {
                    count++;
                    bool skip = missEvery > 0 && count % missEvery == 0;
                    if (skip) skipped.Add(due.Index);
                    else
                    {
                        var o = s.Play(due.Note, due.Time + offset);
                        if (o.Completed) return t;
                        if (o.Failed) return -1;
                    }
                }
                var r = s.Tick(t);
                if (r.Failed || s.IsFailed) return -1;
            }
            return s.IsCompleted ? 300 : -1;
        }

        [Test]
        public void PerfectPlayerBefriendsEveryMonsterInUnderAMinute()
        {
            foreach (var id in MonsterCatalog.All.Keys)
            {
                double t = Simulate(id, 0, 0);
                Assert.Greater(t, 0, id + ": 완벽하게 쳤는데 실패");
                Assert.Less(t, 40, id + ": 완벽하게 쳐도 40초가 넘게 걸림");
            }
        }

        [Test]
        public void GoodPlayerMissingOneInFiveStillBefriends()
        {
            // 좋아요 판정(80ms 늦게) + 5개 중 1개 놓침.
            foreach (var id in MonsterCatalog.All.Keys)
            {
                double t = Simulate(id, 5, 0.08);
                Assert.Greater(t, 0, id + ": 5개 중 4개를 맞혀도 실패");
            }
        }

        [Test]
        public void PerfectRunLetsYouHearTheSongForAWhile()
        {
            // 리듬이 중심이라 완벽하게 쳐도 10초 이상은 곡을 듣는다.
            foreach (var id in MonsterCatalog.All.Keys)
                Assert.GreaterOrEqual(Simulate(id, 0, 0), 9.5, id);
        }

        [Test]
        public void RareMonstersFailWhenHalfTheNotesAreMissed()
        {
            Assert.AreEqual(-1, Simulate("deer", 2, 0));
            Assert.AreEqual(-1, Simulate("wolf", 2, 0));
        }

        [Test]
        public void GradeRanks()
        {
            Assert.AreEqual(CalmRank.S, CalmGrade.Rank(10, 1, 0));
            Assert.AreEqual(CalmRank.A, CalmGrade.Rank(9, 1, 1));
            Assert.AreEqual(CalmRank.B, CalmGrade.Rank(4, 4, 3));
            Assert.AreEqual(CalmRank.C, CalmGrade.Rank(1, 2, 6));
            Assert.AreEqual(CalmRank.C, CalmGrade.Rank(0, 0, 0));
            Assert.AreEqual(3, CalmGrade.Bonus(CalmRank.S));
            Assert.AreEqual(0, CalmGrade.Bonus(CalmRank.C));
        }
    }
}
