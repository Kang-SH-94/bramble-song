// 역할: 얻은 자리 위 떠오르는 글 기록 테스트(칸 4개 다시 쓰기, 흐려짐, 오르는 높이). 어디에 쓰나: EditMode 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GainPopupLogTests
    {
        [Test]
        public void OldestSlotIsReusedWhenFull()
        {
            var log = new GainPopupLog();
            for (int i = 0; i < GainPopupLog.MaxPopups + 1; i++) log.Add("+" + i, i, 0, i);
            // 다섯 번째는 첫 칸을 다시 쓴다
            Assert.AreEqual("+4", log.Get(0).Text);
            Assert.AreEqual("+1", log.Get(1).Text);
        }

        [Test]
        public void FadesOutAfterShowSeconds()
        {
            Assert.AreEqual(1f, GainPopupLog.Alpha(10, 10.2f));
            Assert.Greater(GainPopupLog.Alpha(10, 10 + GainPopupLog.ShowSeconds - 0.1f), 0f);
            Assert.AreEqual(0f, GainPopupLog.Alpha(10, 10 + GainPopupLog.ShowSeconds));
            var log = new GainPopupLog();
            Assert.AreEqual(0f, GainPopupLog.Alpha(log.Get(0).At, 0), "빈 칸은 보이지 않는다");
        }

        [Test]
        public void RisesUpToRiseTiles()
        {
            Assert.AreEqual(0f, GainPopupLog.Rise(5, 5));
            Assert.AreEqual(GainPopupLog.RiseTiles, GainPopupLog.Rise(5, 5 + GainPopupLog.ShowSeconds), 1e-5);
            Assert.Less(GainPopupLog.Rise(5, 5.4f), GainPopupLog.RiseTiles);
        }
    }
}
