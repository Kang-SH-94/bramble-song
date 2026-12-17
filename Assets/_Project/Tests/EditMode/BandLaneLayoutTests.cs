// 역할: 공연 6·8키 길 색(같은 손가락 같은 색, 거울 대칭)과 두 손 틈 테스트.
// 왜: 6키 이상에서 길마다 색이 달라 헷갈린다는 소감 → 승인된 시안대로 손가락 색을 쓴다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandLaneLayoutTests
    {
        [Test]
        public void SixKeysMirrorFingers()
        {
            var want = new[] { BandFinger.Ring, BandFinger.Middle, BandFinger.Index, BandFinger.Index, BandFinger.Middle, BandFinger.Ring };
            for (int c = 0; c < 6; c++) Assert.AreEqual(want[c], BandLaneLayout.FingerOf(6, c), "칸 " + c);
        }

        [Test]
        public void EightKeysMirrorFingers()
        {
            var want = new[] { BandFinger.Pinky, BandFinger.Ring, BandFinger.Middle, BandFinger.Index,
                               BandFinger.Index, BandFinger.Middle, BandFinger.Ring, BandFinger.Pinky };
            for (int c = 0; c < 8; c++) Assert.AreEqual(want[c], BandLaneLayout.FingerOf(8, c), "칸 " + c);
        }

        [Test]
        public void GapOnlySplitsHandsInWideLayouts()
        {
            Assert.IsFalse(BandLaneLayout.UsesFingerColors(4));
            for (int c = 0; c < 4; c++) Assert.AreEqual(0f, BandLaneLayout.GapBefore(4, c));
            Assert.AreEqual(0f, BandLaneLayout.TotalGap(4));
            Assert.AreEqual(0f, BandLaneLayout.GapBefore(6, 2));
            Assert.AreEqual(BandLaneLayout.HandGap, BandLaneLayout.GapBefore(6, 3));
            Assert.AreEqual(0f, BandLaneLayout.GapBefore(8, 3));
            Assert.AreEqual(BandLaneLayout.HandGap, BandLaneLayout.GapBefore(8, 4));
            Assert.AreEqual(BandLaneLayout.HandGap, BandLaneLayout.TotalGap(8));
        }
    }
}
