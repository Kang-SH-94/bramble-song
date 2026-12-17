// 역할: 반 박 자리 점(쉼 표시) 규칙을 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 왜: ★5에서 쉬는 반 박을 건너뛰고 먼저 들어가는 실수가 많아 쉼을 화면에 남긴다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RestDotRulesTests
    {
        [Test]
        public void QuarterThenEighthsLeavesRestsOnlyAfterQuarters()
        {
            // 악어 ★5에서 서두른 박: 0, 1, 2, 2.5, 3, 3.5
            var m = new HalfBeatMark[RestDotRules.Slots];
            RestDotRules.Clear(m);
            foreach (var b in new[] { 0, 1, 2, 2.5, 3, 3.5 }) RestDotRules.Mark(m, b, 0);
            var expect = new[] { HalfBeatMark.Note, HalfBeatMark.Rest, HalfBeatMark.Note, HalfBeatMark.Rest,
                                 HalfBeatMark.Note, HalfBeatMark.Note, HalfBeatMark.Note, HalfBeatMark.Note };
            CollectionAssert.AreEqual(expect, m);
        }

        [Test]
        public void HoldCoversFollowingHalfBeatsInsteadOfRest()
        {
            var m = new HalfBeatMark[RestDotRules.Slots];
            RestDotRules.Clear(m);
            RestDotRules.Mark(m, 1, 1.5); // 1박부터 1박 반 길게 → 1.5, 2 자리는 이어짐, 2.5는 쉼
            Assert.AreEqual(HalfBeatMark.Note, m[2]);
            Assert.AreEqual(HalfBeatMark.Held, m[3]);
            Assert.AreEqual(HalfBeatMark.Held, m[4]);
            Assert.AreEqual(HalfBeatMark.Rest, m[5]);
        }

        [Test]
        public void HoldDoesNotHideALaterNote()
        {
            var m = new HalfBeatMark[RestDotRules.Slots];
            RestDotRules.Clear(m);
            RestDotRules.Mark(m, 3, 0);
            RestDotRules.Mark(m, 2, 2); // 끝까지 이어져도 뒤 음은 음으로 남는다
            Assert.AreEqual(HalfBeatMark.Note, m[6]);
            Assert.AreEqual(HalfBeatMark.Held, m[5]);
        }

        [Test]
        public void DotLightsExactlyOnItsHalfBeat()
        {
            for (int i = 0; i < RestDotRules.Slots; i++)
            {
                double b = RestDotRules.BeatOf(i);
                Assert.IsFalse(RestDotRules.IsLit(b - 0.05, i), "반 박 " + i + " 점이 소리 전에 켜졌다");
                Assert.IsTrue(RestDotRules.IsLit(b, i));
                Assert.IsFalse(RestDotRules.IsLit(b + 0.5, i), "다음 반 박까지 켜져 있으면 안 된다");
            }
        }

        [Test]
        public void OutOfBarBeatsAreIgnored()
        {
            var m = new HalfBeatMark[RestDotRules.Slots];
            RestDotRules.Clear(m);
            RestDotRules.Mark(m, 4, 0);
            RestDotRules.Mark(m, -0.5, 0);
            foreach (var x in m) Assert.AreEqual(HalfBeatMark.Rest, x);
        }
    }
}
