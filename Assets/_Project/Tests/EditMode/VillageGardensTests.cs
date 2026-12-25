// 역할: 마을 꽃밭·텃밭(VillageGardens)이 길·문·이웃을 가리거나 막지 않는지 확인한다.
// 붙이는 곳: 없음 (Unity Test Runner와 자동 검사가 돌린다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageGardensTests
    {
        [SetUp]
        public void OnlyNewArt()
        {
            if (!NewArtRules.VillageEnabled) Assert.Ignore("새 화풍 마을이 꺼져 있다");
        }

        [Test]
        public void PlantsCanBeWalkedThrough()
        {
            foreach (var p in VillageGardens.Plants) Assert.IsFalse(VillageDecor.Blocks(p.Kind), p.Kind.ToString());
        }

        [Test]
        public void PlantsAndBedsStayOffRoadsAndWater()
        {
            foreach (var p in VillageGardens.Plants)
            {
                // 집 벽에 붙은 꽃은 문 앞길 가장자리에 살짝 걸쳐도 된다(걷는 길 가운데가 아니라 벽 밑이다).
                if (!AgainstWall(p.X, p.Y)) Assert.IsFalse(VillageLayout.IsOnPath(p.X, p.Y), "길 위: " + p.Kind + " " + p.X + "," + p.Y);
                Assert.IsFalse(VillageLayout.InWater(p.X, p.Y, 0.3f), "물 위: " + p.Kind + " " + p.X + "," + p.Y);
            }
            foreach (var b in VillageGardens.Beds)
                for (float x = b.CenterX - b.W / 2; x <= b.CenterX + b.W / 2; x += 0.1f)
                    for (float y = b.CenterY - b.H / 2; y <= b.CenterY + b.H / 2; y += 0.1f)
                        Assert.IsFalse(VillageLayout.IsOnPath(x, y), "길 위 흙밭: " + x + "," + y);
        }

        /// <summary>건물·이웃 집 앞벽에서 0.35타일 안.</summary>
        private static bool AgainstWall(float x, float y)
        {
            for (int i = 0; i < VillageLayout.SpotCount; i++)
                if (InFront(VillageLayout.Footprint((VillageSpot)i), x, y)) return true;
            foreach (var h in VillageLayout.Houses)
                if (InFront(h, x, y)) return true;
            return false;
        }

        private static bool InFront(TileRect r, float x, float y)
        {
            return x > r.X && x < r.XMax && y <= r.Y && y > r.Y - 0.35f;
        }

        [Test]
        public void PlantsLeaveDoorsAndNeighborsClear()
        {
            foreach (var p in VillageGardens.Plants)
            {
                for (int s = 0; s < VillageLayout.SpotCount; s++)
                {
                    float dx, dy;
                    VillageLayout.DoorOf((VillageSpot)s, out dx, out dy);
                    Assert.IsTrue(System.Math.Abs(p.X - dx) > 0.55f || System.Math.Abs(p.Y - dy) > 1f, (VillageSpot)s + " 문 앞: " + p.X + "," + p.Y);
                }
                for (int i = 0; i < NeighborRules.Count; i++)
                {
                    float nx, ny;
                    NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                    Assert.IsTrue(System.Math.Abs(p.X - nx) > 0.8f || System.Math.Abs(p.Y - ny) > 0.8f, (NeighborId)i + "와 겹침: " + p.X + "," + p.Y);
                }
            }
        }

        [Test]
        public void GardenFenceBlocksButItsGapIsOpen()
        {
            var f = VillageGardens.Fences;
            Assert.IsTrue(VillageLayout.IsBlocked((f[0] + f[2]) / 2, f[1], VillageLayout.BodyRadius, null));
            Assert.IsFalse(VillageLayout.IsBlocked((f[2] + f[4]) / 2, f[1], VillageLayout.BodyRadius, null), "텃밭 울타리 사이로 들어갈 수 없음");
        }
    }
}
