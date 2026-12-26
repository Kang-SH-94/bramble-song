// 역할: 프레임을 30부터 제한 없음까지 바꿔도 노트 시계와 효과가 고르고 같은 모습인지 확인한다.
// 버그: 노트 시계가 5.3ms 계단이라 165·240프레임에서 노트가 끊겼고, 성공 하트는 165프레임에서 3분의 1만 떠올랐다.
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FrameRateTests
    {
        private static double Step(double t, double block) { return Math.Floor(t / block) * block; }

        [Test]
        public void NotesMoveTheSameAmountEveryFrame([Values(30, 60, 120, 144, 165, 240, 360)] int fps, [Values(256, 1024)] int buffer)
        {
            var c = new SmoothClock();
            double block = buffer / 48000.0, dt = 1.0 / fps, last = 0;
            for (int i = 0; i < fps * 8; i++)
            {
                double real = 100 + i * dt, sound = 7 + i * dt;
                double t = c.Sample(Step(sound, block), real);
                if (i > fps * 4)
                {
                    Assert.AreEqual(1.0, (t - last) / dt, 0.1, "한 장마다 같은 만큼 움직여야 한다");
                    Assert.AreEqual(sound - block / 2, t, 0.0015 + block * 0.1, "계단의 평균 자리에 있어야 전에 맞춘 보정이 맞는다");
                }
                last = t;
            }
        }

        [Test]
        public void FollowsWhenSoundClockRunsSlightlyFaster()
        {
            var c = new SmoothClock();
            double t = 0, sound = 0;
            for (int i = 0; i < 165 * 180; i++)
            {
                double real = i / 165.0;
                sound = real * 1.0002; // 3분이면 36ms 벌어진다
                t = c.Sample(Step(sound, 256.0 / 48000), real);
            }
            Assert.AreEqual(sound, t, 0.005);
        }

        [Test]
        public void JumpsAreFollowedAtOnceButNeverBackward()
        {
            var c = new SmoothClock();
            c.Sample(10, 100);
            Assert.AreEqual(12.0, c.Sample(12.0, 100.01), 1e-9, "시계가 앞으로 건너뛰면 바로 따라간다");
            double before = c.Sample(12.02, 100.03);
            double stuck = c.Sample(12.02, 100.2); // 소리 장치가 멈칫했다
            Assert.GreaterOrEqual(stuck, before);
            Assert.LessOrEqual(stuck, 12.02 + SmoothClock.JumpSeconds + 1e-9);
            Assert.GreaterOrEqual(c.Sample(12.03, 100.21), stuck);
        }

        [Test]
        public void HeartsRiseTheSameAtEveryFrameRate([Values(30, 60, 120, 144, 165, 240, 360)] int fps)
        {
            float v = 1.6f, y = 0, dt = 1f / fps;
            for (int i = 0; i < fps; i++) { y += v * FrameDamp.Travel(0.9f, dt); v *= FrameDamp.Keep(0.9f, dt); }
            Assert.AreEqual(1.6f / 6f, y, 0.002f);
        }

        [Test]
        public void DampAtSixtyIsTheOldLook()
        {
            Assert.AreEqual(0.9f, FrameDamp.Keep(0.9f, 1f / 60), 1e-5f);
            Assert.AreEqual(1f / 60, FrameDamp.Travel(0.9f, 1f / 60), 1e-5f);
        }

        [Test]
        public void StoryNotesSwayTheSameAtEveryFrameRate([Values(StoryFilmFlow.Ribbon, StoryFilmFlow.Rise)] StoryFilmFlow flow, [Values(30, 165, 240)] int fps)
        {
            var a = Swayed(flow, 60);
            var b = Swayed(flow, fps);
            Assert.AreEqual(a.X, b.X, 0.003f);
            Assert.AreEqual(a.Y, b.Y, 0.003f);
        }

        private static StoryFilmMote Swayed(StoryFilmFlow flow, int fps)
        {
            var m = new StoryFilmMote();
            for (int i = 0; i < fps; i++) StoryFilmRules.Step(flow, ref m, 1f / fps);
            return m;
        }
    }
}
