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
                var fence = (VillageSpot)i == VillageSpot.Ranch ? VillageLayout.RanchFence : VillageLayout.TownFence;
                Assert.IsTrue(Contains(fence, f), (VillageSpot)i + " 울타리 안");
                Assert.LessOrEqual(f.YMax + 3f, VillageLayout.HalfHeight, "건물 지붕까지 세계 안");
            }
            foreach (var h in VillageLayout.Houses) Assert.IsTrue(Contains(VillageLayout.TownFence, h), "이웃 집은 마을 울타리 안");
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
            for (int i = 0; i < rects.Count; i++)
            {
                var f = rects[i];
                float roof = names[i] == "Board" ? 1.4f : names[i] == "Stall" ? 2.0f : 2.8f;
                // 게시판·좌판 그림은 밑동 폭 그대로, 건물 그림은 처마가 양쪽으로 약 0.4 넓다.
                float eave = names[i] == "Board" || names[i] == "Stall" ? 0f : 0.4f;
                for (float x = f.X - eave; x <= f.XMax + eave; x += 0.1f)
                    for (float y = f.Y; y <= f.Y + roof; y += 0.1f)
                        Assert.IsFalse(VillageLayout.IsOnPath(x, y), names[i] + " 그림이 길 위로 나온다 " + x + "," + y);
                for (int j = 0; j < rects.Count; j++)
                    if (i != j) Assert.IsFalse(Overlap(rects[i], rects[j]), names[i] + "·" + names[j] + " 밑동 겹침");
            }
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
            Assert.GreaterOrEqual(VillageLayout.MainHalf * 2, VillageRoominess.RoomyRadius * 4, "큰길도 둘이 엇갈릴 폭");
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
        public void StreetsCrossAtPlazaAndMakeBlocks()
        {
            // 마을 길 구획(12-21 사용자 "길 구획이 마을 같지 않다"): 돌 큰길 십자가 광장에서 만나고, 흙 골목이 네 구획을 두른다.
            for (float y = VillageLayout.TownFence.Y + 0.3f; y <= VillageLayout.NorthStreetY; y += 0.2f)
                Assert.IsTrue(VillageLayout.IsOnPath(VillageLayout.MainStreetX, y), "남북 큰길 " + y);
            for (float x = VillageLayout.WestLaneX; x <= VillageLayout.TownFence.XMax; x += 0.2f)
                Assert.IsTrue(VillageLayout.IsOnPath(x, VillageLayout.MainStreetY), "동서 큰길 " + x);
            for (float x = VillageLayout.WestLaneX; x <= VillageLayout.EastLaneX; x += 0.2f)
            {
                Assert.IsTrue(VillageLayout.IsOnPath(x, VillageLayout.NorthStreetY), "윗길 " + x);
                Assert.IsTrue(VillageLayout.IsOnPath(x, VillageLayout.SouthStreetY), "아랫길 " + x);
            }
            for (float y = VillageLayout.SouthStreetY; y <= VillageLayout.NorthStreetY; y += 0.2f)
            {
                Assert.IsTrue(VillageLayout.IsOnPath(VillageLayout.WestLaneX, y), "서쪽 골목 " + y);
                Assert.IsTrue(VillageLayout.IsOnPath(VillageLayout.EastLaneX, y), "동쪽 골목 " + y);
            }
            Assert.IsTrue(VillageLayout.InPlaza(VillageLayout.MainStreetX, VillageLayout.MainStreetY, 0f), "큰길이 광장에서 만난다");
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
