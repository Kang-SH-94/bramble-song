// 역할: 라비 뼈대 움직임 규칙 테스트 — 표와 그림판 자리가 맞는지, 딛는 발이 땅에 있는지, 뛰면 뜨고 내려앉는지, 날개가 쉬지 않는지,
//   방향을 마구 바꾸고 프레임이 끊겨도 몸이 찢어지지 않는지, 매 프레임 새 메모리를 만들지 않는지.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LabiRigTests
    {
        private const float Frame = 1f / 60f;

        private static LabiRigMotion Walking(LabiRigEntry e, int view, float speed = 1f)
        {
            var m = new LabiRigMotion(e.Gait, 3);
            for (int i = 0; i < 90; i++) m.Step(Frame, speed, view, false);
            return m;
        }

        private static LabiRegion Region(LabiShape s, LabiBone bone)
        {
            foreach (var r in s.Regions) if (r.Bone == bone) return r;
            return null;
        }

        [Test]
        public void EveryLabiHasThreeViewsInsideTheSheet()
        {
            var seen = new HashSet<string>();
            foreach (var e in LabiRigTable.Entries)
            {
                Assert.IsTrue(seen.Add(e.Species), e.Species + " 두 번");
                Assert.IsNotNull(MonsterCatalog.Get(e.Species), e.Species + " 없는 종");
                Assert.AreEqual(3, e.Shapes.Length, e.Species);
                foreach (var s in e.Shapes)
                {
                    foreach (int x in new[] { s.AtlasX, s.LeftX }) Assert.That(x, Is.InRange(0, LabiRigTable.AtlasWidth - s.AtlasW), e.Species);
                    foreach (int y in new[] { s.AtlasY, s.LeftY }) Assert.That(y, Is.InRange(0, LabiRigTable.AtlasHeight - s.AtlasH), e.Species);
                    // 그림판 칸 크기 = 게임 키 × 촘촘함. 표만 고치고 그림을 안 다시 만들면 여기서 걸린다.
                    Assert.AreEqual(s.H / s.Tall * e.GameHeight * LabiRigTable.Dense, s.AtlasH, 1.5f, e.Species);
                }
                Assert.IsNotNull(Region(e.Shapes[ShepherdRigView.Side], LabiBone.Head), e.Species + " 머리");
            }
            Assert.LessOrEqual(LabiRigTable.AtlasHeight, 2048);
        }

        // 다람쥐 새끼 얼굴이 찌그러졌던 지적: 머리에 온전히 딸린 점들은 가로세로가 같은 배율로 커져야 한다.
        [Test]
        public void KidFaceGrowsEvenlySoItIsNotSquashed()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                var kid = LabiKidShape.Of(e.Species);
                Assert.That(kid.Size, Is.InRange(0.5f, 0.75f), e.Species);
                var s = e.Shapes[ShepherdRigView.Side];
                var v = new LabiRigView(s);
                var bones = new RigAffine[LabiRigView.BoneCount];
                for (int i = 0; i < bones.Length; i++) bones[i] = RigAffine.Identity;
                var x = new float[v.VertexCount]; var y = new float[v.VertexCount];
                var kx = new float[v.VertexCount]; var ky = new float[v.VertexCount];
                v.Skin(bones, e.GameHeight, x, y);
                v.SkinKid(bones, e.GameHeight, kid, ShepherdRigView.Side, kx, ky);
                var pivot = Region(s, LabiBone.Head).Pivot;
                float k = e.GameHeight / s.Tall, nx = (pivot.X - s.Foot.X) * k, ny = (s.Foot.Y - pivot.Y) * k;
                int face = 0;
                for (int i = 0; i < x.Length; i++)
                {
                    float wantX = nx * kid.Wide + (x[i] - nx) * kid.Head, wantY = ny * kid.Legs + (y[i] - ny) * kid.Head;
                    if (Math.Abs(kx[i] - wantX) < 0.01f && Math.Abs(ky[i] - wantY) < 0.01f) face++;
                }
                Assert.Greater(face, 15, e.Species + " 얼굴 점이 한 배율로 커지지 않는다");
            }
        }

        [Test]
        public void WithoutMotionThePictureIsUnchanged()
        {
            foreach (var e in LabiRigTable.Entries)
                foreach (var s in e.Shapes)
                {
                    var v = new LabiRigView(s);
                    var bones = new RigAffine[LabiRigView.BoneCount];
                    for (int i = 0; i < bones.Length; i++) bones[i] = RigAffine.Identity;
                    var x = new float[v.VertexCount]; var y = new float[v.VertexCount];
                    v.Skin(bones, e.GameHeight, x, y);
                    float k = e.GameHeight / s.Tall;
                    float left = float.MaxValue, right = float.MinValue, top = float.MinValue;
                    for (int i = 0; i < v.VertexCount; i++) { left = Math.Min(left, x[i]); right = Math.Max(right, x[i]); top = Math.Max(top, y[i]); }
                    Assert.AreEqual((s.X - s.Foot.X) * k, left, 0.05f, e.Species);
                    Assert.AreEqual((s.Foot.Y - s.Y) * k, top, 0.05f, e.Species);
                    Assert.AreEqual((s.X + s.W - s.Foot.X) * k, right, 0.05f, e.Species);
                }
        }

        [Test]
        public void HoppersLeaveTheGroundAndLand()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                if (e.Gait.Move != LabiMove.Hop) continue;
                var m = Walking(e, ShepherdRigView.Side);
                float top = 0f; int ground = 0;
                for (int i = 0; i < 120; i++) { m.Step(Frame, 1f, ShepherdRigView.Side, false); top = Math.Max(top, m.Lift); if (m.Lift <= 0f) ground++; }
                Assert.AreEqual(e.Gait.Height, top, 0.02f, e.Species);
                Assert.Greater(ground, 25, e.Species + " 땅을 딛는 때가 있어야 한다");
                // 멈추라고 하면 뛰던 것을 마치고 땅에 선다
                for (int i = 0; i < 60; i++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
                Assert.AreEqual(0f, m.Lift, e.Species);
            }
        }

        [Test]
        public void FourLeggedWalkKeepsAFootOnTheGround()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                if (e.Gait.Move != LabiMove.Trot) continue;
                var s = e.Shapes[ShepherdRigView.Side];
                Assert.AreEqual(4, s.Legs.Length, e.Species + " 옆모습 다리는 넷을 따로 오린다");
                var bones = new RigAffine[LabiRigView.BoneCount];
                foreach (float speed in new[] { 0.5f, 1f, LabiRigMotion.MaxWalk })
                {
                    var m = Walking(e, ShepherdRigView.Side, speed);
                    float reach = 0f;
                    for (int i = 0; i < 90; i++)
                    {
                        m.Step(Frame, speed, ShepherdRigView.Side, false);
                        m.Pose(s, bones);
                        int down = 0;
                        foreach (var leg in s.Legs)
                        {
                            var foot = leg.Ankle;
                            var at = bones[(int)leg.Bone + 8].Apply(foot);
                            float up = foot.Y - (at.Y - m.Lift * s.Tall); // 그릴 때 Lift만큼 다시 올라간다
                            Assert.GreaterOrEqual(up, -0.02f * s.Tall, e.Species + " 발이 땅속으로 들어갔다");
                            if (up < 0.015f * s.Tall) down++;
                            reach = Math.Max(reach, Math.Abs(at.X - foot.X));
                        }
                        Assert.GreaterOrEqual(down, 1, e.Species + " 네 발이 모두 떴다");
                    }
                    if (speed >= 1f) Assert.Greater(reach, 0.05f * s.Tall, e.Species + " 걸음이 눈에 보여야 한다");
                }
            }
        }

        [Test]
        public void LegsNeverGetThickerWhileWalking()
        {
            // 옆으로 걸을 때 여우 앞다리가 옆 다리에 당겨져 두꺼워졌다(12-25 지적). 다리 폭은 걸음 내내 그림 그대로여야 한다.
            foreach (var e in LabiRigTable.Entries)
            {
                if (e.Gait.Move != LabiMove.Trot) continue;
                var s = e.Shapes[ShepherdRigView.Side];
                var bones = new RigAffine[LabiRigView.BoneCount];
                foreach (float speed in new[] { 1f, LabiRigMotion.MaxWalk })
                {
                    var m = Walking(e, ShepherdRigView.Side, speed);
                    for (int i = 0; i < 90; i++)
                    {
                        m.Step(Frame, speed, ShepherdRigView.Side, false);
                        m.Pose(s, bones);
                        foreach (var leg in s.Legs)
                        {
                            CheckWidth(bones[(int)leg.Bone], leg.Hip, leg.Knee, e.Species);
                            CheckWidth(bones[(int)leg.Bone + 4], leg.Knee, leg.Ankle, e.Species);
                        }
                    }
                }
            }
        }

        /// <summary>뼈 a→b에 직각인 10칸이 옮긴 뒤에도 뼈와 직각이고 10칸인지, 뼈 길이는 조금만 늘었는지.</summary>
        private static void CheckWidth(RigAffine bone, RigPoint a, RigPoint b, string who)
        {
            float x = b.X - a.X, y = b.Y - a.Y, l = (float)Math.Sqrt(x * x + y * y);
            var p = bone.Apply(a); var q = bone.Apply(b); var w = bone.Apply(new RigPoint(a.X - y / l * 10f, a.Y + x / l * 10f));
            float bx = q.X - p.X, by = q.Y - p.Y, wx = w.X - p.X, wy = w.Y - p.Y, longer = (float)Math.Sqrt(bx * bx + by * by) / l;
            Assert.AreEqual(10f, Math.Sqrt(wx * wx + wy * wy), 0.05f, who + " 다리 굵기가 변했다");
            Assert.AreEqual(0f, (bx * wx + by * wy) / l, 0.05f, who + " 다리가 비스듬히 밀렸다");
            Assert.That(longer, Is.InRange(0.99f, 1.1f), who + " 다리 길이");
        }

        [Test]
        public void WingsNeverStop()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                if (e.Gait.Move != LabiMove.Fly) continue;
                foreach (var s in e.Shapes)
                {
                    int view = Array.IndexOf(e.Shapes, s);
                    var m = new LabiRigMotion(e.Gait, 1);
                    var bones = new RigAffine[LabiRigView.BoneCount];
                    // 날개 없이 떠다니는 종(메아리꼬마)은 날개 대신 머리의 꽃(Ear1)이 살랑거리는지 본다
                    bool winged = Array.Exists(s.Regions, r => r.Bone == LabiBone.Wing1);
                    float min = 9f, max = 0f, left = 9f, right = -9f;
                    for (int i = 0; i < 180; i++)
                    {
                        m.Step(Frame, 0f, view, false);
                        m.Pose(s, bones);
                        float width = Math.Abs(bones[(int)LabiBone.Wing1].A);
                        min = Math.Min(min, width); max = Math.Max(max, width);
                        float sway = bones[(int)LabiBone.Ear1].B;
                        left = Math.Min(left, sway); right = Math.Max(right, sway);
                        Assert.Greater(m.Lift, 0.05f, e.Species + " 땅에 떨어졌다");
                    }
                    if (winged) Assert.Greater(max - min, 0.25f, e.Species + " 날갯짓이 안 보인다");
                    else Assert.Greater(right - left, 0.03f, e.Species + " 떠 있는 동안 굳어 있다");
                }
            }
        }

        [Test]
        public void CheerJumpsAndEnds()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                var m = new LabiRigMotion(e.Gait, 5);
                for (int i = 0; i < 30; i++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
                float before = m.Lift, top = 0f;
                m.Cheer();
                for (int i = 0; i < 90; i++) { m.Step(Frame, 0f, ShepherdRigView.Side, false); top = Math.Max(top, m.Lift); }
                Assert.Greater(top - before, 0.02f, e.Species);
                for (int i = 0; i < 120; i++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
                if (e.Gait.Move != LabiMove.Fly) Assert.AreEqual(0f, m.Lift, 0.001f, e.Species + " 기쁨이 끝나면 땅에 선다");
            }
        }

        [Test]
        public void LungeWindsUpBackThenStrikesForward()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                var s = e.Shapes[ShepherdRigView.Side];
                var still = new LabiRigMotion(e.Gait, 2); var m = new LabiRigMotion(e.Gait, 2);
                var a = new RigAffine[LabiRigView.BoneCount]; var b = new RigAffine[LabiRigView.BoneCount];
                var top = new RigPoint(s.Foot.X, s.Foot.Y - s.Tall);
                const float windup = 0.35f;
                m.Lunge(windup);
                float back = 0f, hit = 0f;
                for (int i = 0; i < 60; i++)
                {
                    still.Step(Frame, 0f, ShepherdRigView.Side, false); m.Step(Frame, 0f, ShepherdRigView.Side, false);
                    still.Pose(s, a); m.Pose(s, b);
                    float dx = b[0].Apply(top).X - a[0].Apply(top).X;
                    if (i * Frame < windup) back = Math.Min(back, dx); else hit = Math.Max(hit, dx);
                }
                Assert.Less(back, -0.05f * s.Tall, e.Species + " 예고로 몸을 당겨야 한다");
                Assert.Greater(hit, 0.1f * s.Tall, e.Species + " 예고가 끝난 뒤 내질러야 한다");
            }
        }

        [Test]
        public void TurningAroundPassesThroughTheFront()
        {
            var m = Walking(LabiRigTable.Find("fox"), ShepherdRigView.Side);
            m.Step(Frame, 1f, ShepherdRigView.Side, true);
            Assert.AreEqual(ShepherdRigView.Front, m.View);
            for (int i = 0; i < 6; i++) m.Step(Frame, 1f, ShepherdRigView.Side, true);
            Assert.AreEqual(ShepherdRigView.Side, m.View);
            Assert.IsTrue(m.FlipX);
        }

        [Test]
        public void BodyStaysInOnePieceWithWildInput()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                var views = new LabiRigView[3];
                for (int i = 0; i < 3; i++) views[i] = new LabiRigView(e.Shapes[i]);
                var bones = new RigAffine[LabiRigView.BoneCount];
                var x = new float[1000]; var y = new float[1000];
                var m = new LabiRigMotion(e.Gait, 9);
                var random = new Random(12);
                int view = 0; bool flip = false; float speed = 0f;
                for (int i = 0; i < 1500; i++)
                {
                    if (random.Next(5) == 0) { view = random.Next(3); flip = random.Next(2) == 0; speed = random.Next(4) * 0.7f; }
                    if (random.Next(80) == 0) m.Cheer();
                    if (random.Next(80) == 0) m.Lunge(0.3f);
                    m.Step(random.Next(30) == 0 ? 0.5f : Frame, speed, view, flip);
                    var v = views[m.View];
                    m.Pose(v.Shape, bones);
                    v.Skin(bones, 1f, x, y);
                    float reach = v.Shape.W / v.Shape.Tall * 0.75f + 0.6f;
                    for (int k = 0; k < v.VertexCount; k++)
                        if (!(Math.Abs(x[k]) < reach && y[k] > -0.4f && y[k] < 1.75f)) Assert.Fail(e.Species + " 점이 튀었다 " + i + ": " + x[k] + ", " + y[k]);
                }
            }
        }

        [Test]
        public void MovingMakesNoNewMemory()
        {
            foreach (var name in new[] { "mouse", "fox", "butterfly", "owl" })
            {
                var e = LabiRigTable.Find(name);
                var views = new[] { new LabiRigView(e.Shapes[0]), new LabiRigView(e.Shapes[1]), new LabiRigView(e.Shapes[2]) };
                var bones = new RigAffine[LabiRigView.BoneCount];
                var x = new float[1000]; var y = new float[1000];
                var m = new LabiRigMotion(e.Gait, 4);
                Action run = () =>
                {
                    for (int i = 0; i < 300; i++)
                    {
                        m.Step(Frame, 1f, i / 50 % 3, i / 70 % 2 == 0);
                        m.Pose(views[m.View].Shape, bones);
                        views[m.View].Skin(bones, 1f, x, y);
                    }
                };
                run();
                long before = GC.GetAllocatedBytesForCurrentThread();
                run();
                Assert.LessOrEqual(GC.GetAllocatedBytesForCurrentThread() - before, 0, name);
            }
        }

        [Test]
        public void OnlyLabiInTheTableUseTheRig()
        {
            Assert.AreEqual(NewArtRules.LabiRigEnabled, NewArtRules.LabiRigOf("monster.fox") != null);
            Assert.AreEqual(NewArtRules.LabiRigEnabled, NewArtRules.LabiRigOf("monster.fox.variant") != null, "루미도 같은 뼈대");
            Assert.IsNull(NewArtRules.LabiRigOf("monster.foxglove"));
            Assert.IsNull(NewArtRules.LabiRigOf("monster.wolf"));
            Assert.IsNull(NewArtRules.LabiRigOf("player"));
            Assert.IsNull(NewArtRules.LabiRigOf(null));
        }

        [Test]
        public void LeftLightKeyFindsTheLeftPicture()
        {
            // 왼쪽 보기 빛을 물으면 오른쪽 빛 그림이 나와, 뒤집힌 라비의 햇빛이 거꾸로였다.
            Assert.AreEqual("monster.fox.idle.0.left", NewArtRules.AtlasKey("monster.fox.idle.0.left", k => true));
            Assert.AreEqual("monster.sheep.idle_down.0.left", NewArtRules.AtlasKey("monster.sheep.idle_down.0.left", k => true));
        }
    }
}
