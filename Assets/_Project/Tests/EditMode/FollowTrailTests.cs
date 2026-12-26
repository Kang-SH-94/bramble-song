// 역할: 따라오는 동료 라비가 떨리지 않는지 — 화면에서(목동에게서) 떨어진 자리가 프레임마다 튀지 않는지, 걷기·방향이 깜빡이지 않는지,
//   빨리 따라갈 때 너무 잦게·크게 뛰지 않는지 검사한다(12-26 "라비가 따라올 때 너무 흔들려 흐려진다").
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FollowTrailTests
    {
        private const float PerUnit = 64f; // 그림판 칸 수(Units.RenderPixelsPerUnit)

        private struct Shake { public float Worst; public int Flips; }

        /// <summary>곧게 6초 걷는 목동을 따라가며, 앞 2초(줄이 펴지는 동안)를 뺀 나머지에서 화면 속 라비가 한 프레임에 튄 가장 큰 칸 수와 걷기·방향이 바뀐 횟수.</summary>
        private static Shake Walk(float speed, int fps, float dirX, float dirY, int order)
        {
            var trail = new FollowTrail();
            var gait = new FollowGait();
            var snap = new FollowSnap();
            float px = 20.013f, py = 11.37f, x = px - 0.8f * order, y = py - 0.4f, wasX = 0f, wasY = 0f;
            trail.Reset(px, py);
            var shake = new Shake();
            string suffix = ""; bool moving = false;
            var random = new Random(5);
            for (int i = 0; i < fps * 6; i++)
            {
                float dt = (1f + (float)(random.NextDouble() - 0.5) * 0.3f) / fps; // 프레임 길이는 늘 조금씩 다르다
                px += dirX * speed * dt; py += dirY * speed * dt;
                trail.Record(px, py);
                float gx, gy, d = FollowStep.HabitatSpacing * order;
                float left = trail.Behind(d, out gx, out gy);
                gy -= left * 0.3f;
                float ox = x, oy = y;
                FollowStep.Toward(ref x, ref y, gx, gy, speed, 3.5f, dt);
                gait.Step(x - ox, y - oy, dt);
                float dx, dy;
                snap.Place(x, y, px, py, PerUnit, out dx, out dy);
                float sx = dx * PerUnit - (float)Math.Round(px * PerUnit), sy = dy * PerUnit - (float)Math.Round(py * PerUnit);
                if (i > fps * 2)
                {
                    shake.Worst = Math.Max(shake.Worst, Math.Max(Math.Abs(sx - wasX), Math.Abs(sy - wasY)));
                    if (gait.Suffix != suffix || gait.Moving != moving) shake.Flips++;
                }
                wasX = sx; wasY = sy; suffix = gait.Suffix; moving = gait.Moving;
            }
            return shake;
        }

        [Test]
        public void FollowerStaysStillOnScreenWhileWalkingTogether()
        {
            const float diagonal = 0.70710678f;
            foreach (float speed in new[] { 2f, 2.25f, 4.5f, 5.4f }) // 마을·서식지의 살금살금과 걷기
                foreach (int fps in new[] { 30, 60, 144, 165 })
                    for (int order = 1; order <= 3; order++)
                        foreach (var dir in new[] { new[] { 1f, 0f }, new[] { 0f, -1f }, new[] { -diagonal, diagonal } })
                        {
                            var s = Walk(speed, fps, dir[0], dir[1], order);
                            string at = speed + "타일 " + fps + "fps " + order + "번째 (" + dir[0] + "," + dir[1] + ")";
                            Assert.LessOrEqual(s.Worst, 0.01f, at + " 화면에서 떨린다");
                            Assert.AreEqual(0, s.Flips, at + " 걷기나 보는 쪽이 깜빡인다");
                        }
        }

        [Test]
        public void TrailMovesEveryFrameNotOnlyWhenAPointIsAdded()
        {
            var trail = new FollowTrail();
            trail.Reset(0f, 0f);
            float was = 0f;
            for (int i = 1; i <= 400; i++)
            {
                trail.Record(i * 0.03f, 0f);
                float x, y, left = trail.Behind(1.1f, out x, out y);
                if (i > 40) { Assert.AreEqual(0f, left); Assert.AreEqual(0.03f, x - was, 0.001f, "뒤따를 자리가 섰다가 건너뛰었다"); }
                was = x;
            }
        }

        [Test]
        public void TrailBendsWithThePathAndForgetsTeleports()
        {
            var trail = new FollowTrail();
            trail.Reset(0f, 0f);
            for (int i = 1; i <= 20; i++) trail.Record(i * 0.1f, 0f);
            for (int i = 1; i <= 5; i++) trail.Record(2f, i * 0.1f);
            float x, y;
            Assert.AreEqual(0f, trail.Behind(1.5f, out x, out y));
            Assert.AreEqual(1f, x, 0.01f); Assert.AreEqual(0f, y, 0.01f);
            trail.Record(30f, 9f); // 순간이동: 벽을 가로질러 끌려가지 않는다
            Assert.AreEqual(1.5f, trail.Behind(1.5f, out x, out y), 0.001f);
            Assert.AreEqual(30f, x);
            trail.Lay(8f, 0f, 0f, 0f);
            Assert.AreEqual(0f, trail.Behind(2.2f, out x, out y));
            Assert.AreEqual(2.2f, x, 0.001f);
        }

        [Test]
        public void FarFollowerCatchesUpWithoutChangingPaceSuddenly()
        {
            float x = 0f, y = 0f, lead = 9f, before = -1f;
            const float dt = 1f / 60f;
            for (int i = 0; i < 240; i++)
            {
                lead += 5.4f * dt;
                float ox = x;
                FollowStep.Toward(ref x, ref y, lead, 0f, 5.4f, 3f, dt);
                float v = (x - ox) / dt;
                // 전에는 4칸을 넘나들 때마다 두 배로 빨라졌다 느려졌다
                if (before >= 0f) Assert.LessOrEqual(Math.Abs(v - before), 2f, "빠르기가 갑자기 바뀌었다 " + i);
                before = v;
            }
            Assert.AreEqual(lead, x, 0.5f);
        }

        [Test]
        public void StandingFollowerStaysOnTheGroundAndStoppingDoesNotPop()
        {
            var snap = new FollowSnap();
            float x, y, px = 5f;
            snap.Place(3.337f, 1f, px, 1f, PerUnit, out x, out y);
            float was = x;
            for (int i = 0; i < 60; i++) { px += 0.0371f; snap.Place(3.337f, 1f, px, 1f, PerUnit, out x, out y); Assert.AreEqual(was, x, "혼자 선 라비는 땅에 붙어 있어야 한다"); }
            float lx = 3.337f;
            for (int i = 0; i < 60; i++) { px += 0.0371f; lx += 0.0371f; snap.Place(lx, 1f, px, 1f, PerUnit, out x, out y); }
            was = x;
            snap.Place(lx, 1f, px, 1f, PerUnit, out x, out y);
            Assert.AreEqual(was, x, "멈추는 순간 튀었다");
        }

        [Test]
        public void RunningLabiHopsLowAndNotTooOften()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                if (e.Gait.Move != LabiMove.Hop && e.Gait.Move != LabiMove.Waddle) continue;
                var m = new LabiRigMotion(e.Gait, 3);
                for (int i = 0; i < 120; i++) m.Step(1f / 60f, LabiRigMotion.MaxWalk, ShepherdRigView.Side, false);
                int steps = 0; float top = 0f;
                for (int i = 0; i < 300; i++) { m.Step(1f / 60f, LabiRigMotion.MaxWalk, ShepherdRigView.Side, false); if (m.Stepped) steps++; top = Math.Max(top, m.Lift); }
                float perSecond = steps / 5f / (e.Gait.Move == LabiMove.Waddle ? 2f : 1f);
                Assert.LessOrEqual(perSecond, LabiRigMotion.RunRate + 0.3f, e.Species + " 너무 잦게 뛰면 흐려 보인다");
                if (e.Gait.Move == LabiMove.Hop) Assert.That(top, Is.InRange(e.Gait.Height * 0.45f, e.Gait.Height * 0.75f), e.Species + " 달릴 때는 낮게");
            }
        }

        [Test]
        public void FollowingMakesNoNewMemory()
        {
            Walk(5.4f, 60, 1f, 0f, 1);
            var trail = new FollowTrail(); var gait = new FollowGait(); var snap = new FollowSnap();
            trail.Reset(0f, 0f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                float x, y, a, b;
                trail.Record(i * 0.05f, 0f); trail.Behind(1.3f, out x, out y);
                gait.Step(0.05f, 0f, 0.016f); snap.Place(x, y, i * 0.05f, 0f, PerUnit, out a, out b);
            }
            Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 0);
        }
    }
}
