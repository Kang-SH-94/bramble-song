// 역할: 공연 결과 창 시간표 테스트(순서, 점수가 끝 값을 넘지 않음, 소식 줄이 많으면 더 늦게 끝남).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandResultRulesTests
    {
        [Test]
        public void PartsAppearInOrder()
        {
            Assert.Greater(BandResultRules.SeatAtOf(0), BandResultRules.OpenSeconds);
            Assert.Greater(BandResultRules.RankAt, BandResultRules.SeatAtOf(4));
            Assert.Greater(BandResultRules.CardAt(0), BandResultRules.RankAt);
            Assert.Greater(BandResultRules.NoteAt(0), BandResultRules.CardAt(BandResultRules.CardCount - 1));
            Assert.Greater(BandResultRules.DoneAt(6), BandResultRules.DoneAt(1));
        }

        [Test]
        public void ScoreCountsUpToTarget()
        {
            Assert.AreEqual(0, BandResultRules.ScoreValue(98765, BandResultRules.ScoreAt));
            int prev = 0;
            for (double t = BandResultRules.ScoreAt; t < BandResultRules.ScoreAt + 2; t += 0.05)
            {
                int v = BandResultRules.ScoreValue(98765, t);
                Assert.GreaterOrEqual(v, prev);
                Assert.LessOrEqual(v, 98765);
                prev = v;
            }
            Assert.AreEqual(98765, prev);
        }

        [Test]
        public void StampShrinksToOne()
        {
            Assert.AreEqual(0, BandResultRules.StampScale(BandResultRules.RankAt - 0.01));
            Assert.AreEqual(2.2, BandResultRules.StampScale(BandResultRules.RankAt), 1e-9);
            Assert.AreEqual(1.0, BandResultRules.StampScale(BandResultRules.RankAt + 3), 1e-9);
        }

        [Test]
        public void StageFiguresStayInsideAndApart([Range(1, 5)] int labis)
        {
            // 라비가 여섯 자리 한 줄로 서서 칸 밖으로 나가고 겹치던 버그(공연 소감).
            foreach (float aspect in new[] { 0.6f, 0.8f, 1f, 1.2f })
                for (int a = 0; a <= labis; a++)
                {
                    int rowA, rowB;
                    float xa, wa, ha, xb, wb, hb;
                    BandResultStage.Place(a, labis, aspect, out rowA, out xa, out wa, out ha);
                    Assert.GreaterOrEqual(xa - wa / 2, 0, a + "번 왼쪽");
                    Assert.LessOrEqual(xa + wa / 2, 1, a + "번 오른쪽");
                    Assert.GreaterOrEqual(BandResultStage.FloorOf(rowA, labis) - ha, 0, a + "번 위");
                    Assert.LessOrEqual(ha, BandResultStage.RiseOf(labis), a + "번이 윗단을 덮는다");
                    for (int b = a + 1; b <= labis; b++)
                    {
                        BandResultStage.Place(b, labis, aspect, out rowB, out xb, out wb, out hb);
                        if (rowA == rowB) Assert.GreaterOrEqual(System.Math.Abs(xa - xb) + 0.0001f, (wa + wb) / 2, a + "번과 " + b + "번이 겹친다");
                    }
                }
        }
    }
}
