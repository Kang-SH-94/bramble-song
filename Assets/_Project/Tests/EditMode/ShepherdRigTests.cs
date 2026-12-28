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

        // 남녀 × 의상(평상복, 별빛 무대, 벨벳 밤무대): 새 의상을 더하면 여기에도 더한다
        private static readonly (bool female, OutfitSet set)[] Looks = { (false, OutfitSet.None), (true, OutfitSet.None), (false, OutfitSet.StarStage), (true, OutfitSet.StarStage), (false, OutfitSet.VelvetNight), (true, OutfitSet.VelvetNight) };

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
            foreach (var (female, set) in Looks)
                for (int v = 0; v < ShepherdRigView.Count; v++)
                {
                    var names = new HashSet<string>();
                    foreach (var p in ShepherdRigView.PartsOf(female, set))
                    {
                        if (p.View != v) continue;
                        Assert.IsTrue(names.Add(p.Name), "같은 부위가 두 번: " + p.Name);
                        int height = ShepherdRigView.HeightOf(female, set);
                        foreach (int u in new[] { p.U, p.LeftU }) Assert.LessOrEqual(u + p.W * ShepherdRigTable.Scale, ShepherdRigTable.Width);
                        foreach (int t in new[] { p.V, p.LeftV }) Assert.LessOrEqual(t + p.H * ShepherdRigTable.Scale, height);
                    }
                    var need = new List<string> { "body", "head" };
                    need.AddRange(v == ShepherdRigView.Side ? new[] { "arm", "armf", "lnl", "lfl" } : new[] { "al", "ar", "ll", "lr" });
                    if (v != ShepherdRigView.Back) need.Add("lid"); // 뒷모습은 눈이 안 보인다
                    if (!female && set == OutfitSet.None) need.Add("pack");
                    Assert.IsTrue(names.IsSupersetOf(need), (female ? "여자 " : "남자 ") + set + v + " 부위 빠짐");
                }
        }

        [Test]
        public void StandingShepherdIsAsTallAsTheOldSprite()
        {
            foreach (var (female, set) in Looks)
                foreach (var view in ShepherdRigView.Build(female, set))
                {
                    var bones = new RigAffine[ShepherdRigView.BoneCount];
                    for (int i = 0; i < bones.Length; i++) bones[i] = RigAffine.Identity;
                    var x = new float[view.VertexCount];
                    var y = new float[view.VertexCount];
                    view.Skin(bones, ShepherdRigView.GameHeight / ShepherdRigView.SourceHeight, true, x, y);
                    float top = float.MinValue, low = float.MaxValue;
                    foreach (var v in y) { top = Math.Max(top, v); low = Math.Min(low, v); }
                    // 움직이지 않은 뼈로는 원본 그림 그대로다(무게 합이 1). 여백까지 약 95칸, 발밑은 0 근처.
                    Assert.AreEqual(set == OutfitSet.None ? 94f : 92f, top, 3f); // 공연 의상은 모자가 없어 그만큼 낮다
                    Assert.AreEqual(-1f, low, 2f);
                }
        }

        [Test]
        public void OneFootIsAlwaysOnTheGround()
        {
            foreach (var (female, set) in Looks)
                foreach (float speed in new[] { 0.45f, 1f })
                {
                    var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side, set);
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
            foreach (var (female, set) in Looks)
            {
                var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side, set);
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
            foreach (var (female, set) in Looks)
            {
                var views = ShepherdRigView.Build(female, set);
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

        private static IEnumerable<HeldInstrument> Instruments()
        {
            for (int i = 1; i <= ShepherdPlayPose.InstrumentCount; i++) yield return (HeldInstrument)i;
        }

        [Test]
        public void EveryInstrumentActionHasAPlayingPose()
        {
            // 뼈대로 바꾸며 연주 자세가 빠져, 부르는 동안 목동이 가만히 서 있던 버그(12-26 사용자 지적)
            var seen = new HashSet<HeldInstrument>();
            foreach (var act in new[] { "act.flute", "act.drum", "act.harp", "act.guitar", "act.keyboard", "act.synth" }) seen.Add(ShepherdPlayPose.Of(act));
            Assert.IsFalse(seen.Contains(HeldInstrument.None));
            Assert.AreEqual(ShepherdPlayPose.InstrumentCount, seen.Count);
            Assert.AreEqual(HeldInstrument.None, ShepherdPlayPose.Of("act.pickup"));
            Assert.AreEqual(HeldInstrument.None, ShepherdPlayPose.Of(null));
            foreach (var (female, set) in Looks)
            {
                var names = new List<string>();
                foreach (var p in ShepherdRigView.HeldOf(female, set)) names.Add(p.Name + p.View);
                foreach (var i in Instruments()) Assert.Contains("held" + (int)i, names);
            }
        }

        [Test]
        public void HandsMoveWithTheBeatAndStayOnTheInstrument()
        {
            foreach (var (female, set) in Looks)
                foreach (var held in Instruments())
                    for (int view = 0; view < ShepherdRigView.Count; view++)
                    {
                        var j = ShepherdRigView.JointsOf(female, view, set);
                        var spot = ShepherdPlayPose.Spot(held, view);
                        var m = new ShepherdRigMotion();
                        float moved = 0f, rested = 0f;
                        RigPoint last = default(RigPoint);
                        for (int f = 0; f < 240; f++)
                        {
                            bool sounding = f >= 120;
                            m.Hold(held, sounding, f * Frame * 1.6f);
                            m.Step(Frame, 0f, view, false);
                            if (f < 60) continue; // 꺼내 드는 동안
                            var b = PoseOf(m, j);
                            for (int n = 0; n < 2; n++)
                            {
                                var hand = b[(int)RigBone.Fore1 + n * 2].Apply(n == 0 ? j.Hand1 : j.Hand2);
                                var grip = n == 0 ? spot.Hand1 : spot.Hand2;
                                var on = b[(int)RigBone.Held].Apply(grip);
                                float gap = (float)Math.Sqrt((hand.X - on.X) * (hand.X - on.X) + (hand.Y - on.Y) * (hand.Y - on.Y));
                                Assert.Less(gap, sounding ? 75f : 30f, held + " 방향 " + view + " 손 " + n + (female ? " 여자 " : " 남자 ") + set + ": 손이 악기에서 떨어졌다");
                                if (n != 0) continue;
                                float step = Math.Abs(hand.X - last.X) + Math.Abs(hand.Y - last.Y);
                                if (f > 60 && f < 120) rested = Math.Max(rested, step);
                                if (f > 180) moved = Math.Max(moved, step);
                                last = hand;
                            }
                        }
                        Assert.Greater(moved, rested + 0.5f, held + " 방향 " + view + ": 연주해도 손이 안 움직인다");
                    }
        }

        [Test]
        public void HandsPressTheKeysFromAboveWithoutCoveringThem()
        {
            // 건반을 치는 손이 악기 한가운데를 덮어 손과 악기가 겹쳐 보이던 버그(12-26 사용자 지적).
            // 손 가운데는 늘 판의 위쪽 끝보다 위에 있어야 손끝만 건반에 닿는다.
            foreach (var (female, set) in Looks)
                foreach (var held in Instruments())
                    foreach (int view in new[] { ShepherdRigView.Side, ShepherdRigView.Front })
                    {
                        if (!ShepherdPlayPose.IsKeys(held)) continue;
                        var j = ShepherdRigView.JointsOf(female, view, set);
                        var m = new ShepherdRigMotion();
                        for (int f = 0; f < 300; f++)
                        {
                            m.Hold(held, f >= 100, f * Frame * 1.6f);
                            m.Step(Frame, 0f, view, false);
                            if (f < 60) continue; // 꺼내 드는 동안
                            var b = PoseOf(m, j);
                            float top = b[(int)RigBone.Held].Apply(new RigPoint(0f, view == ShepherdRigView.Side ? -12f : -30f)).Y;
                            for (int n = 0; n < 2; n++)
                                Assert.Less(b[(int)RigBone.Fore1 + n * 2].Apply(n == 0 ? j.Hand1 : j.Hand2).Y, top, held + " 방향 " + view + " 손 " + n + ": 손이 건반을 덮는다");
                        }
                    }
        }

        [Test]
        public void ArmsAreNotStretchedLikeRubberWhilePlaying()
        {
            foreach (var (female, set) in Looks)
                foreach (var held in Instruments())
                {
                    var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side, set);
                    var m = new ShepherdRigMotion();
                    for (int f = 0; f < 240; f++)
                    {
                        m.Hold(held, true, f * Frame * 1.6f);
                        m.Step(Frame, 0f, ShepherdRigView.Side, false);
                        var b = PoseOf(m, j);
                        for (int n = 0; n < 2; n++)
                        {
                            RigPoint from = n == 0 ? j.Elbow1 : j.Elbow2, to = n == 0 ? j.Hand1 : j.Hand2;
                            var fore = b[(int)RigBone.Fore1 + n * 2];
                            RigPoint p = fore.Apply(from), q = fore.Apply(to);
                            double len = Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y)), was = Math.Sqrt((from.X - to.X) * (from.X - to.X) + (from.Y - to.Y) * (from.Y - to.Y));
                            Assert.LessOrEqual(len / was, ShepherdRigMotion.MaxReach + 0.02, held + " 팔이 늘어났다");
                        }
                    }
                }
        }

        [Test]
        public void PuttingTheInstrumentAwayGoesBackToThePlainBody()
        {
            var j = ShepherdRigView.JointsOf(true, ShepherdRigView.Side);
            var m = new ShepherdRigMotion();
            for (int f = 0; f < 60; f++) { m.Hold(HeldInstrument.Harp, true, f * 0.03f); m.Step(Frame, 0f, ShepherdRigView.Side, false); }
            m.Hold(HeldInstrument.None, false, 0f);
            for (int f = 0; f < 60; f++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
            Assert.AreEqual(HeldInstrument.None, m.Held);
            var hand = PoseOf(m, j)[(int)RigBone.Fore1].Apply(j.Hand1);
            Assert.AreEqual(j.Hand1.X, hand.X, 25f, "팔이 내려오지 않았다");
        }

        [Test]
        public void PlayingMakesNoNewMemory()
        {
            var views = ShepherdRigView.BuildHeld(false, HeldInstrument.Keyboard);
            var bones = new RigAffine[ShepherdRigView.BoneCount];
            var x = new float[3000];
            var y = new float[3000];
            var m = new ShepherdRigMotion();
            Action run = () =>
            {
                for (int i = 0; i < 300; i++)
                {
                    m.Hold(HeldInstrument.Keyboard, i % 100 < 80, i * 0.03f);
                    m.Step(Frame, 0f, i / 50 % 3, false);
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
        public void PickingUpReachesTheGroundAndStandsUpAgainInTime()
        {
            // 줍는 동안 그냥 서 있던 버그: 허리를 굽혀 손이 땅 가까이 가고, 정한 시간 안에 다시 선다
            foreach (var (female, set) in Looks)
                for (int view = 0; view < ShepherdRigView.Count; view++)
                {
                    var j = ShepherdRigView.JointsOf(female, view, set);
                    var m = new ShepherdRigMotion();
                    for (int f = 0; f < 30; f++) m.Step(Frame, 0f, view, false);
                    float head = PoseOf(m, j)[(int)RigBone.Head].Apply(j.Head).Y, headLow = head, handLow = 0f;
                    m.Pick(true);
                    for (float t = 0f; t < ShepherdRigMotion.PickSeconds; t += Frame)
                    {
                        m.Step(Frame, 0f, view, false);
                        var b = PoseOf(m, j);
                        headLow = Math.Max(headLow, b[(int)RigBone.Head].Apply(j.Head).Y);
                        handLow = Math.Max(handLow, b[(int)RigBone.Fore1].Apply(j.Hand1).Y);
                    }
                    Assert.Greater(headLow, head + 50f, "방향 " + view + ": 몸을 굽히지 않는다");
                    if (view != ShepherdRigView.Back) Assert.Greater(handLow, j.Foot.Y - 130f, "방향 " + view + ": 손이 땅에 닿지 않는다");
                    Assert.Less(m.Picking, 0.05f, "방향 " + view + ": 일어서는 데 너무 오래 걸린다");
                }
        }

        [Test]
        public void WalkingCancelsThePickUpAtOnce()
        {
            // 줍자마자 걸으면 기다리게 하지 않는다: 0.15초 안에 거의 일어선다
            var m = new ShepherdRigMotion();
            m.Pick(true);
            for (int f = 0; f < 6; f++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
            Assert.Greater(m.Picking, 0.5f);
            for (float t = 0f; t < 0.15f; t += Frame) m.Step(Frame, 1f, ShepherdRigView.Side, false);
            Assert.Less(m.Picking, 0.05f);
        }

        [Test]
        public void LongClothesStayAboveTheGroundWhilePickingUp()
        {
            // 별빛 무대 의상 치마·코트 자락이 신발을 덮고 땅 밑으로 내려가던 버그: 서 있을 때보다 낮아지지 않는다
            int longClothes = 0;
            foreach (var (female, set) in Looks)
                for (int view = 0; view < ShepherdRigView.Count; view++)
                {
                    var j = ShepherdRigView.JointsOf(female, view, set);
                    if (j.Hem == null) continue;
                    longClothes++;
                    float rest = float.MinValue;
                    foreach (var p in j.Hem) rest = Math.Max(rest, p.Y);
                    var m = new ShepherdRigMotion();
                    for (int f = 0; f < 30; f++) m.Step(Frame, 0f, view, false);
                    m.Pick(true);
                    for (int f = 0; f < 30; f++)
                    {
                        m.Step(Frame, 0f, view, false);
                        if (m.Picking < 0.3f) continue;
                        var b = PoseOf(m, j);
                        foreach (var p in j.Hem) Assert.Less(b[(int)RigBone.Skirt].Apply(p).Y, rest + 2f, "방향 " + view + ": 옷자락이 땅 밑으로 내려간다");
                    }
                }
            Assert.AreEqual((OutfitSetRules.Count - 1) * 2 * ShepherdRigView.Count, longClothes, "긴 의상(의상마다 남·여 × 세 방향)에 옷자락 자리가 빠졌다");
        }

        [Test]
        public void TrousersDoNotPokeOutBehindWhilePickingUp()
        {
            // 남자 목동이 굽히면 바지 윗부분 뒤쪽 모서리가 웃옷 밖으로 뾰족하게 나오던 버그
            var j = ShepherdRigView.JointsOf(false, ShepherdRigView.Side);
            var m = new ShepherdRigMotion();
            for (int f = 0; f < 30; f++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
            m.Pick(true);
            RigPoint trousers = new RigPoint(268f, 532f), coatTop = new RigPoint(244f, 480f), coatHem = new RigPoint(244f, 576f); // 그림판에서 잰 뒤쪽 가장자리
            for (int f = 0; f < 30; f++)
            {
                m.Step(Frame, 0f, ShepherdRigView.Side, false);
                var b = PoseOf(m, j);
                RigPoint p = b[(int)RigBone.Leg1].Apply(trousers), top = b[(int)RigBone.Torso].Apply(coatTop), hem = b[(int)RigBone.Skirt].Apply(coatHem);
                float back = RigMath.Lerp(top.X, hem.X, RigMath.Clamp((p.Y - top.Y) / (hem.Y - top.Y), 0f, 1f));
                Assert.Greater(p.X, back, "바지가 엉덩이 뒤로 삐져나온다: " + f);
            }
        }

        [Test]
        public void ShoesStayFlatWhilePickingUp()
        {
            foreach (var (female, set) in Looks)
            {
                var j = ShepherdRigView.JointsOf(female, ShepherdRigView.Side, set);
                var m = new ShepherdRigMotion();
                for (int f = 0; f < 30; f++) m.Step(Frame, 0f, ShepherdRigView.Side, false);
                m.Pick(true);
                for (int f = 0; f < 12; f++)
                {
                    m.Step(Frame, 0f, ShepherdRigView.Side, false);
                    if (m.Picking < 0.3f) continue;
                    var shin = PoseOf(m, j)[(int)RigBone.Shin1];
                    Assert.Less(Math.Abs(shin.B), 0.02f, "신발이 까치발로 선다");
                    Assert.AreEqual(j.Ankle1.Y, shin.Apply(j.Ankle1).Y, 3f, "발이 땅에서 뜬다");
                }
            }
        }

        [Test]
        public void PickingUpMakesNoNewMemory()
        {
            var views = ShepherdRigView.BuildHeld(true, HeldInstrument.None);
            var bones = new RigAffine[ShepherdRigView.BoneCount];
            var x = new float[3000];
            var y = new float[3000];
            var m = new ShepherdRigMotion();
            Action run = () =>
            {
                for (int i = 0; i < 300; i++)
                {
                    if (i % 40 == 0) m.Pick(i % 80 == 0);
                    m.Step(Frame, 0f, i / 50 % 3, false);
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
        public void EveryCallSongTellsItsBeats()
        {
            // 0이면 노래가 흘러도 몸이 안 움직이고, 4의 배수가 아니면 되풀이하는 순간 몸이 튄다
            foreach (Instrument i in Enum.GetValues(typeof(Instrument)))
                for (int v = 1; v <= InstrumentVersionRules.Count; v++)
                    foreach (var song in CallRules.SongsFor(i, v))
                    {
                        Assert.Greater(song.LoopBeats, 0, song.Id);
                        Assert.AreEqual(0, song.LoopBeats % 4, song.Id);
                    }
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
