// 역할: 테이밍 큰 라비 그림 위 반응 표시(부름 방울·음표·하트·땀방울)의 시간 규칙과 몸 눌림 크기를 검사한다.
// 왜: 표시가 안 사라지거나(지난 판 시각), 맞힘에 반응이 없거나, 몸 눌림이 커져 그림이 일그러지는 일을 막는다(12-17 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitMarkTests
    {
        [Test]
        public void HitsMakeNotesButMistakesDoNot()
        {
            // 맞힘(Perfect·Good·길게 누르기 끝까지)만 음표. 틀림은 땀방울 쪽(CalmPortraitRules.IsMistake).
            Assert.IsTrue(PortraitMarkRules.IsHit(Judgement.Perfect));
            Assert.IsTrue(PortraitMarkRules.IsHit(Judgement.Good));
            Assert.IsTrue(PortraitMarkRules.IsHit(Judgement.HoldDone));
            foreach (var j in new[] { Judgement.Miss, Judgement.WrongNote, Judgement.Interrupt, Judgement.HoldBroken, Judgement.Ignored, Judgement.Stray })
                Assert.IsFalse(PortraitMarkRules.IsHit(j), j.ToString());
        }

        [Test]
        public void MarksFadeOutAndNeverShowForNegativeAge()
        {
            foreach (PortraitMarkKind k in new[] { PortraitMarkKind.Call, PortraitMarkKind.Note, PortraitMarkKind.Heart, PortraitMarkKind.Sweat })
            {
                Assert.IsFalse(PortraitMarkRules.Alive(k, -0.01), k + ": 지난 판 시각(음수 나이)은 안 보인다");
                Assert.IsTrue(PortraitMarkRules.Alive(k, 0), k.ToString());
                Assert.IsFalse(PortraitMarkRules.Alive(k, PortraitMarkRules.Life(k)), k + ": 수명이 끝나면 사라진다");
            }
            Assert.AreEqual(1f, PortraitMarkRules.Alpha(0.1, 1.1, 0.6));
            Assert.AreEqual(0f, PortraitMarkRules.Alpha(1.1, 1.1, 0.6));
            float prev = 1f;
            for (double t = 0.6; t < 1.1; t += 0.05)
            {
                float a = PortraitMarkRules.Alpha(t, 1.1, 0.6);
                Assert.LessOrEqual(a, prev, "깜빡이지 않고 천천히 줄어든다(작업 규칙 10번)");
                prev = a;
            }
        }

        [Test]
        public void RiseGoesUpSmoothly()
        {
            Assert.AreEqual(0f, PortraitMarkRules.Rise(0, 1));
            Assert.AreEqual(1f, PortraitMarkRules.Rise(1, 1));
            float prev = 0f;
            for (double t = 0.05; t <= 1; t += 0.05)
            {
                float r = PortraitMarkRules.Rise(t, 1);
                Assert.GreaterOrEqual(r, prev);
                prev = r;
            }
        }

        [Test]
        public void SquashStaysSmall()
        {
            // 몸 눌림은 4% 아래: 그림이 일그러지거나 잘린 부위가 드러나지 않게(사용자 소감 "움직임이 크면 몸통이 잘린다").
            for (double t = -0.1; t < 0.5; t += 0.01)
            {
                float q = PortraitMarkRules.Squash(t);
                Assert.LessOrEqual(q, 0f);
                Assert.GreaterOrEqual(q, -0.04f);
            }
            Assert.AreEqual(0f, PortraitMarkRules.Squash(PortraitMarkRules.HitSquashLength));
        }

        [Test]
        public void RingKeepsLatestHitsWithoutGrowing()
        {
            var ring = new double[PortraitMarkRules.NoteSlots];
            int next = 0;
            PortraitMarkRules.Clear(ring, ref next);
            foreach (var v in ring) Assert.IsFalse(PortraitMarkRules.Alive(PortraitMarkKind.Note, 10 - v), "비운 칸은 음표가 안 보인다");
            for (int i = 0; i < 10; i++) PortraitMarkRules.Push(ring, ref next, i);
            // 마지막 NoteSlots개(6~9)만 남는다.
            var kept = new System.Collections.Generic.List<double>(ring);
            kept.Sort();
            for (int i = 0; i < ring.Length; i++) Assert.AreEqual(10 - ring.Length + i, kept[i]);
        }

        [Test]
        public void CallBubblePopsThenSettles()
        {
            Assert.AreEqual(0f, PortraitMarkRules.CallScale(-0.1));
            Assert.LessOrEqual(PortraitMarkRules.CallScale(0.06), 1.16f);
            Assert.AreEqual(1f, PortraitMarkRules.CallScale(0.3), 1e-4);
        }
    }

    public class PortraitEarTests
    {
        [Test]
        public void SmoothArtEarFollowsHead()
        {
            // 수채(매끈한) 그림의 귀 다른 모양은 밑동이 잘려 보였다(12-17 소감): 귀는 머리와 한 몸으로만 움직인다.
            Assert.IsTrue(PortraitMotion.SmoothEarFollowsHead);
        }
    }
}
