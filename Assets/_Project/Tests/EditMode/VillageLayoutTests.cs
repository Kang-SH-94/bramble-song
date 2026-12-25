// 역할: 마을 배치 테스트(모든 문·출구로 갈 수 있음, 장식이 보호 구역에 없음, 같은 씨앗이면 같은 배치).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageLayoutTests
    {
        [Test]
        public void EveryDoorAndExitReachableForManySeeds()
        {
            for (int seed = 1; seed <= 30; seed++)
                Assert.IsTrue(VillageDecor.AllReachable(VillageDecor.Generate(seed)), "씨앗 " + seed);
        }

        [Test]
        public void ReachableWithoutDecor()
        {
            Assert.IsTrue(VillageDecor.AllReachable(null));
        }

        [Test]
        public void DecorNeverOnProtectedSpots()
        {
            for (int seed = 1; seed <= 30; seed++)
                foreach (var d in VillageDecor.Generate(seed))
                    // 좁은 구석을 메우는 나무만 건물 뒤 틈(밑동 0.5~1타일)에 설 수 있다(VillageRoominess). 길·문·물가 보호는 그대로.
                    Assert.IsFalse(VillageLayout.IsProtected(d.X, d.Y, d.Kind == DecorKind.Tree ? VillageDecor.PocketTreeBuildingMargin : 1f), "씨앗 " + seed + " " + d.Kind + " " + d.X + "," + d.Y);
        }

        [Test]
        public void SameSeedSameDecor()
        {
            var a = VillageDecor.Generate(7);
            var b = VillageDecor.Generate(7);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].X, b[i].X);
                Assert.AreEqual(a[i].Y, b[i].Y);
            }
        }

        [Test]
        public void VillageHasPlentyOfDecorAndForestOutsideFences()
        {
            var list = VillageDecor.Generate(1);
            Assert.Greater(list.Count, 100, "장식은 풍부하게");
            int outsideTrees = 0;
            foreach (var d in list)
                if (d.Kind == DecorKind.Tree && !VillageLayout.InsideFences(d.X, d.Y)) outsideTrees++;
            Assert.Greater(outsideTrees, 100, "울타리 밖은 숲으로 두른다");
        }

        [Test]
        public void DoorsAreOnPathsAndNotBlocked()
        {
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                float x, y;
                VillageLayout.DoorOf((VillageSpot)i, out x, out y);
                Assert.IsFalse(VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, null), ((VillageSpot)i).ToString());
                Assert.IsTrue(VillageLayout.IsOnPath(x, y), ((VillageSpot)i) + " 문이 길 위에 있어야 한다");
            }
        }

        [Test]
        public void BuildingsInsideFencesAndWorld()
        {
            Assert.IsTrue(Contains(VillageLayout.RanchFence, VillageLayout.Pen), "방목 풀밭은 목장 울타리 안");
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                var f = VillageLayout.Footprint((VillageSpot)i);
                if ((VillageSpot)i == VillageSpot.Ranch) Assert.IsTrue(Contains(VillageLayout.RanchFence, f), "헛간은 목장 울타리 안");
                else Assert.IsTrue(InTown(f), (VillageSpot)i + " 마을 울타리 안");
                Assert.LessOrEqual(f.YMax + 3f, VillageLayout.HalfHeight, "건물 지붕까지 세계 안");
            }
            foreach (var h in VillageLayout.Houses) Assert.IsTrue(InTown(h), "이웃 집은 마을 울타리 안");
        }

        [Test]
        public void BuildingsAndRoofsStayInsideTheirBlocks()
        {
            // 사용자 지적(12-21): 구조물이 구획 밖으로 튀어나온다 → 건물·집의 밑동부터 지붕(약 2.8타일)까지, 그림 폭(밑동 + 양쪽 0.4)이
            // 길·광장 위에 걸치지 않고, 다른 건물 밑동과도 겹치지 않는다.
            var rects = new System.Collections.Generic.List<TileRect>();
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                rects.Add(VillageLayout.Footprint((VillageSpot)i));
                names.Add(((VillageSpot)i).ToString());
            }
            for (int i = 0; i < VillageLayout.Houses.Length; i++) { rects.Add(VillageLayout.Houses[i]); names.Add("집" + i); }
            rects.Add(VillageLayout.StopFoot); names.Add("Stop");
            for (int i = 0; i < rects.Count; i++)
            {
                var f = rects[i];
                float roof = names[i] == "Board" ? 1.4f : names[i] == "Stall" ? 2.0f : names[i] == "Stop" ? 2.3f : 2.8f;
                // 게시판·좌판 그림은 밑동 폭 그대로, 건물 그림은 처마가 양쪽으로 약 0.4 넓다.
                float eave = names[i] == "Board" || names[i] == "Stall" || names[i] == "Stop" ? 0f : 0.4f;
                // 정류장은 길가에 서는 물건이라 왼쪽 버스 표지판 기둥과 의자 앞 끝은 길에 닿아도 된다. 지붕과 의자가 길을 덮지만 않으면 된다.
                float left = names[i] == "Stop" ? 0.7f : -eave, front = names[i] == "Stop" ? 0.3f : 0f;
                for (float x = f.X + left; x <= f.XMax + eave; x += 0.1f)
                    for (float y = f.Y + front; y <= f.Y + roof; y += 0.1f)
                        Assert.IsFalse(VillageLayout.IsOnPath(x, y), names[i] + " 그림이 길 위로 나온다 " + x + "," + y);
                for (int j = 0; j < rects.Count; j++)
                    if (i != j) Assert.IsFalse(Overlap(rects[i], rects[j]), names[i] + "·" + names[j] + " 밑동 겹침");
            }
        }

        [Test]
        public void BusStopHasRoomInFrontAndACherryTreeBeside()
        {
            if (!VillageLayout.HasStop) Assert.Ignore("새 화풍 마을이 꺼져 있다");
            // 편지 이야기에서 목동과 소소가 나란히 서서 시간표를 본다: 앞이 트여 있고 길에서 바로 닿아야 한다.
            var s = VillageLayout.StopFoot;
            var decor = VillageDecor.Generate(VillageDecor.VillageSeed);
            for (float x = s.X + 0.4f; x <= s.XMax - 0.4f; x += 0.2f)
                Assert.IsFalse(VillageLayout.IsBlocked(x, s.Y - 0.5f, VillageLayout.BodyRadius, decor), "정류장 앞 " + x);
            Assert.IsTrue(VillageLayout.IsBlocked(s.CenterX, s.Y + 0.3f, VillageLayout.BodyRadius, decor), "의자·뒤 울타리는 막힌다");
            // 대사 "정류장 옆 벚나무"가 가리키는 나무가 실제로 곁에 있다.
            Assert.IsTrue(System.Array.Exists(VillageLayout.Props, d => d.Kind == DecorKind.Cherry && d.X > s.X - 1f && d.X < s.XMax + 1f && d.Y > s.Y && d.Y < s.YMax + 1.5f));
        }

        [Test]
        public void FencesKeepWalkersOutOfTheForest()
        {
            // 울타리 밖(숲)으로 걸어 나갈 수 없다: 시작 자리에서 닿는 모든 칸이 울타리 안(마을·목장·두 길)이다.
            const float step = 0.25f;
            var seen = VillageRoominess.Reach(null, VillageLayout.BodyRadius, step);
            for (int i = 0; i < seen.GetLength(0); i++)
                for (int j = 0; j < seen.GetLength(1); j++)
                {
                    if (!seen[i, j]) continue;
                    float x = i * step - VillageLayout.HalfWidth, y = j * step - VillageLayout.HalfHeight;
                    Assert.IsTrue(VillageLayout.InsideFences(x, y), "울타리 밖으로 나감 " + x + "," + y);
                }
        }

        [Test]
        public void GatesAreWide()
        {
            // 문 틈(울타리 두께를 뺀 폭)은 넉넉한 몸 두 개가 엇갈릴 만큼 넓다(끼임 지적).
            float open = VillageLayout.GateHalf * 2 - VillageLayout.FenceHalfThickness * 2;
            Assert.GreaterOrEqual(open, VillageRoominess.RoomyRadius * 4);
            Assert.GreaterOrEqual(VillageLayout.SpokeHalf * 2, VillageRoominess.RoomyRadius * 2.5f, "갈래 길도 넉넉한 몸보다 넓다");
        }

        /// <summary>밑동 네 귀퉁이와 지붕 위 끝(약 3타일)까지 마을 울타리 안인지.</summary>
        private static bool InTown(TileRect f)
        {
            return VillageLayout.InsideTown(f.X, f.Y) && VillageLayout.InsideTown(f.XMax, f.Y)
                && VillageLayout.InsideTown(f.X, f.Y + 3f) && VillageLayout.InsideTown(f.XMax, f.Y + 3f);
        }

        private static bool Contains(TileRect outer, TileRect inner)
        {
            return inner.X >= outer.X && inner.XMax <= outer.XMax && inner.Y >= outer.Y && inner.YMax <= outer.YMax;
        }

        private static bool Overlap(TileRect a, TileRect b)
        {
            return a.X < b.XMax && b.X < a.XMax && a.Y < b.YMax && b.Y < a.YMax;
        }

        [Test]
        public void RanchDoorIsOutsidePen()
        {
            float x, y;
            VillageLayout.DoorOf(VillageSpot.Ranch, out x, out y);
            Assert.IsFalse(VillageLayout.Pen.ContainsWithMargin(x, y, VillageLayout.BodyRadius), "목동이 들어가는 옆문은 방목지 밖");
        }

        [Test]
        public void StreamBlocksExceptOnBridge()
        {
            var b = VillageLayout.Bridge;
            Assert.IsFalse(VillageLayout.IsBlocked(b.CenterX, b.Y + b.H / 2, VillageLayout.BodyRadius, null), "다리 위는 지나간다");
            Assert.IsTrue(VillageLayout.IsOnPath(b.CenterX, b.Y + b.H / 2), "다리는 길(발소리)");
            // 다리에서 멀리 떨어진 개울 표본 가운데는 막힌다.
            var w = VillageLayout.StreamSamples;
            int checkedCount = 0;
            for (int i = 0; i < w.Length; i += 3)
            {
                if (System.Math.Abs(w[i + 1] - b.Y) < 3f || System.Math.Abs(w[i + 1]) > VillageLayout.HalfHeight - 1f) continue;
                Assert.IsTrue(VillageLayout.IsBlocked(w[i], w[i + 1], VillageLayout.BodyRadius, null), "개울 " + w[i] + "," + w[i + 1]);
                checkedCount++;
            }
            Assert.Greater(checkedCount, 10);
        }

        [Test]
        public void BridgeCoversStreamWidth()
        {
            // 다리 바닥 가운데 줄을 따라 걸으면 물에 한 번도 빠지지 않고 양쪽 길에 닿는다.
            var b = VillageLayout.Bridge;
            float y = b.Y + b.H / 2;
            Assert.IsTrue(VillageLayout.IsOnPath(b.X - 0.2f, y), "다리 서쪽 끝이 길과 이어진다");
            Assert.IsTrue(VillageLayout.IsOnPath(b.XMax + 0.2f, y), "다리 동쪽 끝이 길과 이어진다");
            Assert.IsTrue(VillageLayout.InSamples(VillageLayout.StreamSamples, b.CenterX, y, 0f), "다리는 개울 위에 있다");
        }

        [Test]
        public void RingRoadCirclesTreePlazaAndSpokesReachGates()
        {
            // 마을 6판(12-21 사용자 "마을 구조 자체가 마을처럼 안 보인다"): 큰 나무 잔디 광장을 고리 길이 한 바퀴 감싸고,
            // 갈래 길이 남쪽 문(서식지)·동쪽 문(목장)까지 끊기지 않고 이어진다. 광장 가운데는 길이 아닌 잔디다.
            for (int i = 0; i < 72; i++)
            {
                double a = i * 2 * System.Math.PI / 72;
                float x = VillageLayout.PlazaX + VillageLayout.RingRX * (float)System.Math.Cos(a);
                float y = VillageLayout.PlazaY + VillageLayout.RingRY * (float)System.Math.Sin(a);
                Assert.IsTrue(VillageLayout.IsOnPath(x, y), "고리 길 " + i);
                Assert.IsFalse(VillageLayout.InPlaza(x, y, 0f), "고리 길은 잔디 광장 밖 " + i);
            }
            Assert.IsFalse(VillageLayout.IsOnPath(VillageLayout.PlazaX + 1.5f, VillageLayout.PlazaY), "광장 안은 잔디");
            Assert.IsTrue(VillageLayout.IsOnPath(VillageLayout.SouthGateX, VillageLayout.TownBottomY), "남쪽 문에 길");
            Assert.IsTrue(VillageLayout.IsOnPath(2.5f, VillageLayout.EastGateY), "동쪽 문에 길");
            float ex = VillageLayout.Exit.CenterX, ey = VillageLayout.Exit.YMax;
            Assert.IsTrue(VillageLayout.IsOnPath(ex, ey), "출구까지 길");
        }

        [Test]
        public void BridgeRoadIsAsWideAsTheDeck()
        {
            // 다리 양쪽 흙길 폭 = 다리 판자 바닥 폭(난간 빼고). 길이 다리 앞에서 넓어지거나 좁아지면 비율이 어색하다(12-21 사용자 지적).
            var b = VillageLayout.Bridge;
            float edge = 0.1f;   // 목장 쪽 길은 반폭이 ±8% 흔들린다(밟아 낸 길)
            foreach (float x in new[] { b.X - 0.6f, b.XMax + 0.6f })
            {
                Assert.IsTrue(VillageLayout.IsOnPath(x, b.Y + edge), "다리 아래 끝 높이에 길 x=" + x);
                Assert.IsTrue(VillageLayout.IsOnPath(x, b.YMax - edge), "다리 위 끝 높이에 길 x=" + x);
                Assert.IsFalse(VillageLayout.IsOnPath(x, b.Y - 0.2f), "길이 다리 바닥보다 아래로 넓다 x=" + x);
                Assert.IsFalse(VillageLayout.IsOnPath(x, b.YMax + 0.2f), "길이 다리 바닥보다 위로 넓다 x=" + x);
            }
            Assert.GreaterOrEqual(b.H, VillageRoominess.RoomyRadius * 2f, "다리 바닥은 넉넉한 몸이 지나갈 폭");
        }

        [Test]
        public void TownFenceBendsWithTheLand()
        {
            // 마을 울타리는 반듯한 네모가 아니라 굽는다: 가로·세로가 아닌 비스듬한 줄이 여럿 있다.
            int slanted = 0;
            for (int i = 0; i < VillageLayout.FenceCount; i++)
            {
                float dx = VillageLayout.FenceRuns[i * 4 + 2] - VillageLayout.FenceRuns[i * 4];
                float dy = VillageLayout.FenceRuns[i * 4 + 3] - VillageLayout.FenceRuns[i * 4 + 1];
                if (System.Math.Abs(dx) > 0.5f && System.Math.Abs(dy) > 0.5f) slanted++;
            }
            Assert.GreaterOrEqual(slanted, 6);
        }

        [Test]
        public void PropsAreNotOnDoorsOrPaths()
        {
            foreach (var d in VillageLayout.Props)
            {
                for (int i = 0; i < VillageLayout.SpotCount; i++)
                {
                    float x, y;
                    VillageLayout.DoorOf((VillageSpot)i, out x, out y);
                    Assert.Greater((d.X - x) * (d.X - x) + (d.Y - y) * (d.Y - y), 1f, d.Kind + " 가 문 앞을 막는다 " + (VillageSpot)i);
                }
                if (d.Kind == DecorKind.Lamp)
                    Assert.IsFalse(VillageLayout.IsOnPath(d.X, d.Y), "가로등은 길가에 선다(길 한가운데 아님) " + d.X + "," + d.Y);
                Assert.IsFalse(VillageLayout.InWater(d.X, d.Y, 0.2f), d.Kind + " 물 위");
            }
        }

        [Test]
        public void ForestEdgeIsUneven()
        {
            // 맵 경계는 반듯한 줄이 아니라 들쭉날쭉한 숲(작업 규칙 10번): 빽빽한 띠가 끝나는 자리가 위치마다 1타일 넘게 달라진다.
            float min = float.MaxValue, max = float.MinValue;
            for (float y = -14f; y <= 14f; y += 0.25f)
            {
                float d = 0f;
                while (VillageDecor.ForestDensity(-VillageLayout.HalfWidth + d, y) > 0.9f && d < 10f) d += 0.05f;
                if (d < min) min = d;
                if (d > max) max = d;
            }
            Assert.Greater(max - min, 1f);
        }
    }
}
