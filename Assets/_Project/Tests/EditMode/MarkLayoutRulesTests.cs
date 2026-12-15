// 역할: 몸짓 방울이 모두 같은 크기이고 박 줄 밖으로 나가지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 큰 방울(마지막 엇박)과 나타날 때 커지는 방울이 게임 화면 밖으로 나갔다(시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MarkLayoutRulesTests
    {
        [Test]
        public void EveryBeatStaysInsideRow()
        {
            const float rowX = 100, rowW = 400, slotW = rowW / 4f;
            float d = MarkLayoutRules.Diameter(slotW, 40);
            for (double beat = 0; beat <= 3.5; beat += 0.5)
            {
                float cx = MarkLayoutRules.CenterX(rowX, rowW, slotW, beat, d);
                float half = d * MarkLayoutRules.MaxPop / 2f;
                Assert.GreaterOrEqual(cx - half, rowX - 1e-3, "박 " + beat + " 방울이 왼쪽 밖");
                Assert.LessOrEqual(cx + half, rowX + rowW + 1e-3, "박 " + beat + " 방울이 오른쪽 밖");
            }
        }

        [Test]
        public void HalfBeatNeighborsDoNotOverlap()
        {
            const float slotW = 100;
            float d = MarkLayoutRules.Diameter(slotW, 999);
            Assert.Less(d, slotW * 0.5f, "반 박 이웃 방울끼리 겹친다");
        }

        [Test]
        public void DiameterFitsRowHeight()
        {
            Assert.AreEqual(30f, MarkLayoutRules.Diameter(200, 30), 1e-4);
        }
    }
}
