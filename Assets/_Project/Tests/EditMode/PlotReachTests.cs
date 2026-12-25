// 역할: 짓지 않은 터는 어느 쪽에서 다가가도 열리고, 지은 건물은 문으로만 열리는지 지키는 테스트.
// 왜: 부화장 터를 위에서 다가가면 아무 안내도 안 떴다(사용자 지적 12-26).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlotReachTests
    {
        private const float Step = 0.1f;
        private static readonly BuildingId[] Buildings = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage };

        [Test]
        public void UnbuiltPlotOpensFromEverySideYouCanWalkTo()
        {
            var save = new SaveData();
            foreach (var b in Buildings) save.SetLevel(b, 0);
            var walk = VillageRoominess.Reach(VillageDecor.Generate(VillageDecor.VillageSeed), VillageLayout.BodyRadius, Step);
            foreach (var b in Buildings)
            {
                var spot = VillageLayout.SpotOf(b);
                var f = VillageLayout.Footprint(spot);
                float gap = VillageLayout.BodyRadius + 0.15f;
                Check(walk, save, spot, f.CenterX, f.YMax + gap, "위");
                Check(walk, save, spot, f.CenterX, f.Y - gap, "아래");
                Check(walk, save, spot, f.X - gap, f.Y + f.H / 2, "왼쪽");
                Check(walk, save, spot, f.XMax + gap, f.Y + f.H / 2, "오른쪽");
            }
        }

        private static void Check(bool[,] walk, SaveData save, VillageSpot spot, float x, float y, string side)
        {
            int i = (int)System.Math.Round((x + VillageLayout.HalfWidth) / Step), j = (int)System.Math.Round((y + VillageLayout.HalfHeight) / Step);
            Assert.IsTrue(VillageRoominess.NearAny(walk, i, j, 2), spot + " 터 " + side + "쪽에 걸어서 닿지 않는다");
            Assert.AreEqual((int)spot, PlotReachRules.NearestPlot(save, x, y), spot + " 터가 " + side + "에서 안 열린다");
        }

        [Test]
        public void BuiltBuildingIsNotOpenedFromBehind()
        {
            var save = new SaveData();
            foreach (var b in Buildings) save.SetLevel(b, 1);
            foreach (var b in Buildings)
            {
                var f = VillageLayout.Footprint(VillageLayout.SpotOf(b));
                Assert.AreEqual(-1, PlotReachRules.NearestPlot(save, f.CenterX, f.YMax + 0.5f), b + " 지은 건물 뒤");
            }
        }

        [Test]
        public void FarFromPlotsNothingOpens()
        {
            Assert.AreEqual(-1, PlotReachRules.NearestPlot(new SaveData(), VillageLayout.SpawnX, VillageLayout.SpawnY));
        }
    }
}
