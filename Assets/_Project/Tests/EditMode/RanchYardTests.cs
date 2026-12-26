// 역할: 목장 작업 마당 테스트(모든 작업대에 걸어갈 수 있음, 일하는 라비가 물건 속에 안 섬, 서로 안 겹침, 나르는 길이 트임, 표시 까닭).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchYardTests
    {
        private static SaveData Full()
        {
            var s = new SaveData();
            s.SetLevel(BuildingId.Ranch, 3);
            s.RanchStations.Clear();
            foreach (StationKind k in Enum.GetValues(typeof(StationKind))) s.RanchStations.Add(new RanchStation { Kind = (int)k, Slot = (int)k });
            return s;
        }

        // 마을 장식까지 함께 막힌 표. 작업대만 보면 장식 나무와 겹친 자리를 못 잡는다.
        private static List<DecorItem> Solids(SaveData s)
        {
            var list = new List<DecorItem>(VillageDecor.Generate(VillageDecor.VillageSeed));
            RanchYardRules.AddSolids(s, list);
            return list;
        }

        [Test]
        public void EveryStationHasItsOwnPlace()
        {
            foreach (StationKind k in Enum.GetValues(typeof(StationKind))) Assert.AreEqual(k, RanchYardRules.Of(k).Kind, k.ToString());
            Assert.AreEqual(Enum.GetValues(typeof(StationKind)).Length, RanchYardRules.All.Count);
        }

        [Test]
        public void VillageStaysReachableWithEveryStationBuilt()
        {
            Assert.IsTrue(VillageDecor.AllReachable(Solids(Full())));
        }

        [Test]
        public void StationsAndWorkersDoNotOverlap()
        {
            var all = RanchYardRules.All;
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                {
                    bool sameRow = Math.Abs(all[i].Y - all[j].Y) < 1.5f;
                    if (sameRow) Assert.Greater(Math.Abs(all[i].X - all[j].X), all[i].HalfWidth + all[j].HalfWidth + 0.3f, all[i].Kind + " · " + all[j].Kind);
                    float dx = all[i].WorkX - all[j].WorkX, dy = all[i].WorkY - all[j].WorkY;
                    Assert.Greater(dx * dx + dy * dy, 1f, "라비끼리 " + all[i].Kind + " · " + all[j].Kind);
                }
        }

        [Test]
        public void ShepherdCanStandNearEveryStation()
        {
            var s = Full();
            var solid = Solids(s);
            foreach (var st in RanchYardRules.All)
            {
                Assert.IsFalse(VillageLayout.IsBlocked(st.PickX, st.PickY, 0.3f, solid), "짐 싣는 자리 " + st.Kind);
                if (st.Kind == StationKind.SongPerch) continue; // 노래하는 라비는 그루터기 위에 선다
                Assert.IsFalse(VillageLayout.IsBlocked(st.WorkX, st.WorkY, 0.1f, solid), "일하는 자리 " + st.Kind);
            }
        }

        [Test]
        public void EveryStationCanBeOpened()
        {
            var s = Full();
            foreach (var st in RanchYardRules.All)
                Assert.AreEqual((int)st.Kind, RanchYardRules.Nearest(s, st.X, st.Y - 0.4f).Kind, st.Kind.ToString());
            // 일하는 라비 바깥쪽에 서도 닿는다
            Assert.AreEqual((int)StationKind.Saw, RanchYardRules.Nearest(s, 15.6f, -8.3f).Kind);
            Assert.IsNull(RanchYardRules.Nearest(s, 16.3f, -4.5f), "마당 밖 길에서는 안 뜬다");
        }

        [Test]
        public void CarrierRoutesAreClear()
        {
            var s = Full();
            var solid = Solids(s);
            var path = new List<float>();
            foreach (var st in RanchYardRules.All)
            {
                RanchYardRules.RouteToBarn(st.Kind, path);
                Clear(path, solid, "헛간 " + st.Kind);
                Assert.AreEqual(RanchYardRules.BarnX, path[path.Count - 2]);
                RanchYardRules.RouteFromBarn(st.Kind, path);
                Assert.AreEqual(st.PickX, path[path.Count - 2]);
                Assert.AreEqual(st.PickY, path[path.Count - 1]);
            }
        }

        private static void Clear(List<float> path, List<DecorItem> solid, string who)
        {
            for (int i = 0; i + 3 < path.Count; i += 2)
                for (float t = 0; t <= 1f; t += 0.05f)
                {
                    float x = path[i] + (path[i + 2] - path[i]) * t, y = path[i + 1] + (path[i + 3] - path[i + 1]) * t;
                    Assert.IsFalse(VillageLayout.IsBlocked(x, y, 0.15f, solid), who + " (" + x + ", " + y + ")");
                }
        }

        [Test]
        public void SignTellsWhyTheStationRests()
        {
            var s = Full();
            foreach (CraftMaterial m in Enum.GetValues(typeof(CraftMaterial))) s.AddMaterial(m, 99);
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "squirrel", Level = 1 });
            var saw = RanchWorkRules.StationOf(s, StationKind.Saw);
            Assert.AreEqual(YardSign.NeedLabi, RanchYardRules.SignOf(s, saw));
            Assert.IsTrue(RanchWorkRules.Assign(s, saw, 1));
            s.SongEnergy = 3;
            Assert.AreEqual(YardSign.Progress, RanchYardRules.SignOf(s, saw));
            s.SongEnergy = 0;
            Assert.AreEqual(YardSign.NeedEnergy, RanchYardRules.SignOf(s, saw));
            s.AddMaterial(CraftMaterial.Wood, -99);
            Assert.AreEqual(YardSign.NeedInput, RanchYardRules.SignOf(s, saw));
        }

        [Test]
        public void NothingStandsBeforeTheRanchIsBuilt()
        {
            var s = Full();
            s.SetLevel(BuildingId.Ranch, 0);
            Assert.IsNull(RanchYardRules.Nearest(s, 13f, -8.5f));
        }
    }
}
