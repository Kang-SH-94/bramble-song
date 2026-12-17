// 역할: 한 프레임에 여러 리듬 키를 누르거나 뗐을 때 모두 판정되는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그(12-17 사용자 "동시 입력에 버그"): 입력을 "이번 프레임에 누른 키 하나"로만 읽어
//       같은 프레임에 누른 둘째 키가 사라졌다(화음 노트 놓침, 홀드 키를 다른 키와 같이 떼면 홀드가 안 끝남).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RhythmKeyMaskTests
    {
        [Test]
        public void NextVisitsEveryKeyInOrder()
        {
            int mask = (1 << 0) | (1 << 3) | (1 << 7);
            var seen = new List<int>();
            for (int k = RhythmKeyMask.Next(mask, 0); k >= 0; k = RhythmKeyMask.Next(mask, k + 1)) seen.Add(k);
            CollectionAssert.AreEqual(new[] { 0, 3, 7 }, seen);
            Assert.AreEqual(3, RhythmKeyMask.Count(mask));
            Assert.AreEqual(-1, RhythmKeyMask.Next(0, 0));
        }

        /// <summary>공연과 같은 방식: 한 프레임의 누름 묶음을 키마다 판정한다.</summary>
        private static void PressFrame(BandPlaySession s, int mask, double now)
        {
            for (int k = RhythmKeyMask.Next(mask, 0); k >= 0; k = RhythmKeyMask.Next(mask, k + 1)) s.Press(k, now);
        }

        private static void ReleaseFrame(BandPlaySession s, int mask, double now)
        {
            for (int k = RhythmKeyMask.Next(mask, 0); k >= 0; k = RhythmKeyMask.Next(mask, k + 1)) s.Release(k, now);
        }

        /// <summary>세 길 화음을 한 프레임에 함께 누르면 셋 다 맞는다(예전엔 하나만 맞고 둘은 놓침).</summary>
        [Test]
        public void ChordPressedInOneFrameHitsEveryNote()
        {
            var chart = new List<BandChartNote>
            {
                new BandChartNote { Step = 10, Lane = 1 }, new BandChartNote { Step = 10, Lane = 3 }, new BandChartNote { Step = 10, Lane = 6 },
            };
            var s = new BandPlaySession(chart, 0.25);
            PressFrame(s, (1 << 1) | (1 << 3) | (1 << 6), 2.5);
            s.Tick(4);
            Assert.AreEqual(3, s.Perfect);
            Assert.AreEqual(0, s.Miss);
            Assert.IsTrue(s.FullCombo);
        }

        /// <summary>홀드 두 개를 같은 프레임에 일찍 떼면 둘 다 꼬리 놓침이 된다(예전엔 한쪽 뗌이 사라져 끝까지 누른 것으로 셌다).</summary>
        [Test]
        public void TwoHoldsReleasedInOneFrameBothCount()
        {
            var chart = new List<BandChartNote>
            {
                new BandChartNote { Step = 4, Lane = 0, HoldSteps = 4 }, new BandChartNote { Step = 4, Lane = 2, HoldSteps = 4 },
            };
            var s = new BandPlaySession(chart, 0.25);
            PressFrame(s, (1 << 0) | (1 << 2), 1.0);
            ReleaseFrame(s, (1 << 0) | (1 << 2), 1.2); // 끝(2.0초)보다 한참 일찍
            Assert.AreEqual(2, s.HoldBroken);
            Assert.IsFalse(s.IsHoldingLane(0));
            Assert.IsFalse(s.IsHoldingLane(2));
        }

        /// <summary>홀드를 누른 채 다른 길 노트를 쳐도 홀드는 이어지고, 같은 프레임에 홀드 키를 떼고 다른 키를 눌러도 둘 다 처리된다.</summary>
        [Test]
        public void PressWhileHoldingAndReleaseWithAnotherPress()
        {
            var chart = new List<BandChartNote>
            {
                new BandChartNote { Step = 4, Lane = 0, HoldSteps = 6 },
                new BandChartNote { Step = 6, Lane = 3 },
                new BandChartNote { Step = 10, Lane = 2 },
            };
            var s = new BandPlaySession(chart, 0.25);
            PressFrame(s, 1 << 0, 1.0);
            PressFrame(s, 1 << 3, 1.5);
            Assert.IsTrue(s.IsHoldingLane(0), "다른 길을 쳐도 홀드는 이어진다");
            // 홀드 끝(2.5초)에서 홀드 키를 떼는 같은 프레임에 다음 노트 키를 누른다: 뗌 먼저, 누름 다음.
            ReleaseFrame(s, 1 << 0, 2.5);
            PressFrame(s, 1 << 2, 2.5);
            s.Tick(4);
            Assert.AreEqual(1, s.HoldDone);
            Assert.AreEqual(3, s.Perfect);
            Assert.IsTrue(s.FullCombo);
        }
    }
}
