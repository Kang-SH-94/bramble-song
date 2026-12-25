// 역할: 목동 뼈대 움직임 규칙 테스트 — 부위 그림이 빠짐없는지, 딛는 발이 땅에 붙어 있는지, 팔이 같은 쪽 다리와 반대로 흔들리는지,
//   방향 바꾸기·멈춤·느린 프레임에서 몸이 튀거나 사라지지 않는지, 매 프레임 새 메모리를 만들지 않는지.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ShepherdRigTests
    {
        private const float Frame = 1f / 60f;

        private static readonly bool[] Both = { false, true };

        private static RigAffine[] PoseOf(ShepherdRigMotion m, RigJoints j)
        {
            var bones = new RigAffine[ShepherdRigView.BoneCount];
            m.Pose(j, bones);
            return bones;
        }

        private static ShepherdRigMotion Walking(int view, float speed = 1f)
        {
            var m = new ShepherdRigMotion();
            for (int i = 0; i < 60; i++) m.Step(Frame, speed, view, false);
            return m;
        }

        [Test]
        public void EveryViewHasEveryPart()
        {
            foreach (var female in Both)
                for (int v = 0; v < ShepherdRigView.Count; v++)
                {
                    var names = new HashSet<string>();
                    foreach (var p in female ? ShepherdRigTable.Female : ShepherdRigTable.Male)
                    {
                        if (p.View != v) continue;
                        Assert.IsTrue(names.Add(p.Name), "같은 부위가 두 번: " + p.Name);
                        int height = female ? ShepherdRigTable.FemaleHeight : ShepherdRigTable.MaleHeight;
                        foreach (int u in new[] { p.U, p.LeftU }) Assert.LessOrEqual(u + p.W * ShepherdRigTable.Scale, ShepherdRigTable.Width);
                        foreach (int t in new[] { p.V, p.LeftV }) Assert.LessOrEqual(t + p.H * ShepherdRigTable.Scale, height);
                    }
                    var need = new List<string> { "body", "head" };
                    need.AddRange(v == ShepherdRigView.Side ? new[] { "arm", "armf", "lnl", "lfl" } : new[] { "al", "ar", "ll", "lr" });
                    if (v != ShepherdRigView.Back) need.Add("lid"); // 뒷모습은 눈이 안 보인다
                    if (!female) need.Add("pack");
                    Assert.IsTrue(names.IsSupersetOf(need), (female ? "여자 " : "남자 ") + v + " 부위 빠짐");
                }
        }

        [Test]
        public void StandingShepherdIsAsTallAsTheOldSprite()
        {
            foreach (var female in Both)
                foreach (var view in ShepherdRigView.Build(female))
                {
                    var bones = new RigAffine[ShepherdRigView.BoneCount];
                    for (int i = 0; i < bones.Length; i++) bones[i] = RigAffine.Identity;
                    var x = new float[view.VertexCount];
                    var y = new float[view.VertexCount];
                    view.Skin(bones, ShepherdRigView.GameHeight / ShepherdRigView.SourceHeight, true, x, y);
                    float top = float.MinValue, low = float.MaxValue;
                    foreach (var v in y) { top = Math.Max(top, v); low = Math.Min(low, v); }
                    // 움직이지 않은 뼈로는 원본 그림 그대로다(무게 합이 1). 여백까지 약 95칸, 발밑은 0 근처.
                    Assert.AreEqual(94f, top, 3f);
                    Assert.AreEqual(-1f, low, 2f);
                }
        }

        [Test]
        public void OneFootIsAlwaysOnTheGround()
        {
            foreach (var female in Both)
                foreach (float speed in new[] { 0.45f, 1f })
                {
                    var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side);
                    var m = Walking(ShepherdRigView.Side, speed);
                    for (int i = 0; i < 90; i++)
                    {
                        m.Step(Frame, speed, ShepherdRigView.Side, false);
                        var b = PoseOf(m, j);
                        float near = b[(int)RigBone.Shin1].Apply(j.Ankle1).Y, far = b[(int)RigBone.Shin2].Apply(j.Ankle2).Y;
                        Assert.AreEqual(j.Ankle1.Y, Math.Max(near, far), 1.5f, "두 발이 모두 떠 있다");
                        Assert.LessOrEqual(Math.Max(near, far), j.Ankle1.Y + 1.5f, "발이 땅속으로 들어갔다");
                    }
                }
        }

        [Test]
        public void ArmSwingsAgainstTheLegOnTheSameSide()
        {
            foreach (var female in Both)
            {
                var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side);
                var m = Walking(ShepherdRigView.Side);
                float together = 0f, reach = 0f;
                for (int i = 0; i < 120; i++)
                {
                    m.Step(Frame, 1f, ShepherdRigView.Side, false);
                    var b = PoseOf(m, j);
                    // 몸이 기우는 만큼은 빼고, 어깨에서 본 팔꿈치와 땅에서 본 발을 견준다
                    float elbow = b[(int)RigBone.Arm1].Apply(j.Elbow1).X - b[(int)RigBone.Torso].Apply(j.Elbow1).X;
                    float foot = b[(int)RigBone.Shin1].Apply(j.Ankle1).X - j.Ankle1.X;
                    together += elbow * foot;
                    reach = Math.Max(reach, Math.Abs(elbow));
                }
                Assert.Less(together, 0f, "팔이 같은 쪽 다리와 같이 나간다");
                Assert.Greater(reach, 15f, "팔이 눈에 띄게 흔들려야 한다");
            }
        }

        [Test]
        public void TurningAroundPassesThroughTheFrontAndEndsFacingTheNewWay()
        {
            var m = Walking(ShepherdRigView.Side);
            m.Step(Frame, 1f, ShepherdRigView.Side, true);
            Assert.AreEqual(ShepherdRigView.Front, m.View);
            for (int i = 0; i < 6; i++) m.Step(Frame, 1f, ShepherdRigView.Side, true);
            Assert.AreEqual(ShepherdRigView.Side, m.View);
            Assert.IsTrue(m.FlipX);
            m.Step(Frame, 1f, ShepherdRigView.Back, true);
            Assert.AreEqual(ShepherdRigView.Back, m.View, "위아래로는 바로 돈다");
        }

        [Test]
        public void StoppingBringsTheFeetTogether()
        {
            var j = ShepherdRigView.JointsOf(true, ShepherdRigView.Side);
            var m = Walking(ShepherdRigView.Side);
            bool stepped = false;
            for (int i = 0; i < 90; i++) { m.Step(Frame, 0f, ShepherdRigView.Side, false); stepped |= m.Stepped; }
            var b = PoseOf(m, j);
            Assert.Less(Math.Abs(b[(int)RigBone.Shin1].Apply(j.Ankle1).X - b[(int)RigBone.Shin2].Apply(j.Ankle2).X), 12f);
            Assert.IsFalse(stepped, "멈춘 뒤에 발소리가 나면 안 된다");
        }

        [Test]
        public void FootstepsMatchTheWalkSpeed()
        {
            foreach (float speed in new[] { 0.45f, 1f })
            {
                var m = Walking(ShepherdRigView.Side, speed);
                int steps = 0;
                for (int i = 0; i < 600; i++) { m.Step(Frame, speed, ShepherdRigView.Side, false); if (m.Stepped) steps++; }
                float want = 10f * 2f * RigMath.Lerp(ShepherdRigMotion.SlowCycles, ShepherdRigMotion.FastCycles, speed);
                Assert.AreEqual(want, steps, 1.5f);
            }
        }

        [Test]
        public void CheerJumpsOnceAndLands()
        {
            var m = new ShepherdRigMotion();
            m.Cheer();
            float top = 0f;
            for (int i = 0; i < 60; i++) { m.Step(Frame, 0f, ShepherdRigView.Side, false); top = Math.Max(top, m.Lift); }
            Assert.AreEqual(ShepherdRigMotion.CheerHeight, top, 3f);
            Assert.AreEqual(0f, m.Lift);
        }

        [Test]
        public void BodyStaysInOnePieceWithWildInput()
        {
            // 방향키를 마구 바꾸고 프레임이 크게 끊겨도(0.5초) 점이 몸 둘레를 벗어나지 않는다.
            foreach (var female in Both)
            {
                var views = ShepherdRigView.Build(female);
                var bones = new RigAffine[ShepherdRigView.BoneCount];
                var x = new float[2000];
                var y = new float[2000];
                var m = new ShepherdRigMotion();
                var random = new Random(12);
                int view = 0; bool flip = false; float speed = 0f;
                for (int i = 0; i < 3000; i++)
                {
                    if (random.Next(5) == 0) { view = random.Next(3); flip = random.Next(2) == 0; speed = random.Next(3) * 0.5f; }
                    if (random.Next(80) == 0) m.Cheer();
                    m.Step(random.Next(30) == 0 ? 0.5f : Frame, speed, view, flip);
                    var v = views[m.View];
                    m.Pose(v.Joints, bones);
                    v.Skin(bones, 1f, m.EyesShut, x, y);
                    for (int k = 0; k < v.VertexCount; k++)
                        if (!(Math.Abs(x[k]) < 480f && y[k] > -70f && y[k] < 860f)) Assert.Fail("점이 튀었다 " + i + ": " + x[k] + ", " + y[k]);
                }
            }
        }

        [Test]
        public void MovingMakesNoNewMemory()
        {
            var views = ShepherdRigView.Build(true);
            var bones = new RigAffine[ShepherdRigView.BoneCount];
            var x = new float[2000];
            var y = new float[2000];
            var m = new ShepherdRigMotion();
            Action run = () =>
            {
                for (int i = 0; i < 300; i++)
                {
                    m.Step(Frame, 1f, i / 50 % 3, i / 70 % 2 == 0);
                    m.Pose(views[m.View].Joints, bones);
                    views[m.View].Skin(bones, 1f, m.EyesShut, x, y);
                }
            };
            run();
            long before = GC.GetAllocatedBytesForCurrentThread();
            run();
            Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 0);
        }

        [Test]
        public void OnlyTheShepherdUsesTheRig()
        {
            // 라비는 다시 디자인하는 중이라 뼈대를 쓰지 않는다(12-25 사용자 결정).
            Assert.AreEqual(NewArtRules.ShepherdRigEnabled && NewArtRules.ShepherdEnabled, NewArtRules.UsesShepherdRig(ShepherdLookRules.MaleBase));
            Assert.AreEqual(NewArtRules.ShepherdRigEnabled && NewArtRules.ShepherdEnabled, NewArtRules.UsesShepherdRig(ShepherdLookRules.FemaleBase));
            Assert.IsFalse(NewArtRules.UsesShepherdRig("monster.fox"));
            Assert.IsFalse(NewArtRules.UsesShepherdRig(null));
        }
    }
}
