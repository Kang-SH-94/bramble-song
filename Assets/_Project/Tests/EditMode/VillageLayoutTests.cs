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
                    Assert.IsFalse(VillageLayout.IsProtected(d.X, d.Y), "씨앗 " + seed + " " + d.Kind + " " + d.X + "," + d.Y);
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
            for (int i = 0; i <= (int)VillageSpot.Cabin; i++)
            {
                float x, y;
                VillageLayout.DoorOf((VillageSpot)i, out x, out y);
                Assert.IsFalse(VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, null), ((VillageSpot)i).ToString());
                bool onPath = false;
                foreach (var p in VillageLayout.Paths) if (p.Contains(x, y)) onPath = true;
                Assert.IsTrue(onPath, ((VillageSpot)i) + " 문이 길 위에 있어야 한다");
            }
        }

        [Test]
        public void PenAndBuildingsInsideScreen()
        {
            Assert.LessOrEqual(VillageLayout.Pen.XMax, VillageLayout.HalfWidth);
            Assert.GreaterOrEqual(VillageLayout.Pen.Y, -VillageLayout.HalfHeight);
            for (int i = 0; i <= (int)VillageSpot.Cabin; i++)
            {
                var f = VillageLayout.Footprint((VillageSpot)i);
                Assert.GreaterOrEqual(f.X, -VillageLayout.HalfWidth);
                Assert.LessOrEqual(f.XMax, VillageLayout.HalfWidth);
                Assert.LessOrEqual(f.YMax + 3f, VillageLayout.HalfHeight, "건물 지붕까지 화면 안");
            }
        }
    }
}
