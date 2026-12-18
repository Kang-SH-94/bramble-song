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
        public void VillageHasPlentyOfDecorAndTreesAtEdges()
        {
            var list = VillageDecor.Generate(1);
            Assert.Greater(list.Count, 40, "장식은 풍부하게");
            int edgeTrees = 0;
            foreach (var d in list)
                if (d.Kind == DecorKind.Tree && (d.Y > 6.5f || d.X < -13f || d.X > 13f || d.Y < -6.5f)) edgeTrees++;
            Assert.Greater(edgeTrees, 10, "경계는 나무 덩어리로 막는다");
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
        public void PenAndBuildingsInsideScreen()
        {
            Assert.LessOrEqual(VillageLayout.Pen.XMax, VillageLayout.HalfWidth);
            Assert.GreaterOrEqual(VillageLayout.Pen.Y, -VillageLayout.HalfHeight);
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                var f = VillageLayout.Footprint((VillageSpot)i);
                Assert.GreaterOrEqual(f.X, -VillageLayout.HalfWidth);
                Assert.LessOrEqual(f.XMax, VillageLayout.HalfWidth);
                Assert.LessOrEqual(f.YMax + 3f, VillageLayout.HalfHeight, "건물 지붕까지 화면 안");
            }
        }
    
        [Test]
        public void BarnSitsOnPenSoRanchIsOneBlock()
        {
            // 사용자 지적(12-17): 헛간과 방목지가 길 건너 떨어져 이상했다 → 헛간 밑변이 방목지 윗변이다.
            var barn = VillageLayout.Footprint(VillageSpot.Ranch);
            var pen = VillageLayout.Pen;
            Assert.AreEqual(pen.YMax, barn.Y, 0.01f, "헛간 밑변 = 방목지 윗변");
            Assert.GreaterOrEqual(barn.X, pen.X, "헛간이 방목지 위에 얹힌다");
            Assert.LessOrEqual(barn.XMax, pen.XMax);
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
        public void PathsAreCurvedNotRectangles()
        {
            // 길이 다시 반듯한 네모로 돌아가지 않게: 길 표본 줄마다 방향이 한 번 이상 바뀐다(굽은 길).
            var p = VillageLayout.PathSamples;
            int turns = 0;
            for (int i = 6; i < p.Length; i += 3)
            {
                float ax = p[i - 3] - p[i - 6], ay = p[i - 2] - p[i - 5], bx = p[i] - p[i - 3], by = p[i + 1] - p[i - 2];
                float cross = ax * by - ay * bx;
                if (System.Math.Abs(cross) > 1e-4f) turns++;
            }
            // 반듯한 네모 길이면 0. 조절점 근처는 거의 곧아서 전체의 1/10 넘게 굽으면 굽은 길로 본다.
            Assert.Greater(turns, p.Length / 30, "길 토막이 굽는다");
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
                    Assert.IsFalse(VillageLayout.InSamples(VillageLayout.PathSamples, d.X, d.Y, 0f), "가로등은 길가에 선다(길 한가운데 아님)");
                Assert.IsFalse(VillageLayout.InWater(d.X, d.Y, 0.2f), d.Kind + " 물 위");
            }
        }

        [Test]
        public void ForestEdgeIsUneven()
        {
            // 맵 경계는 반듯한 줄이 아니라 들쭉날쭉한 숲(작업 규칙 10번): 띠 깊이가 자리마다 1타일 넘게 달라진다.
            float min = float.MaxValue, max = float.MinValue;
            for (float y = -8f; y <= 8f; y += 0.25f)
            {
                float d = VillageDecor.ForestDepthSide(y);
                if (d < min) min = d;
                if (d > max) max = d;
            }
            Assert.Greater(max - min, 1f);
        }
    }
}
