// 역할: 마중 자리 규칙(WelcomeRules) 테스트: 누구를 초대할 수 있는지, 드는 부품, 제시간에 꼭 오는지, 자리가 길을 막거나 다른 것과 겹치지 않는지.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WelcomeRulesTests
    {
        private static readonly HabitatId[] Main = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        private static SaveData Save(int ranch = 3, int parts = 30)
        {
            var s = new SaveData { ShepherdExp = 1000000 };
            s.SetLevel(BuildingId.Ranch, ranch);
            foreach (Instrument i in Enum.GetValues(typeof(Instrument))) if (!s.OwnedInstruments.Contains(i)) s.OwnedInstruments.Add(i);
            foreach (RanchPart p in Enum.GetValues(typeof(RanchPart))) RanchWorkRules.AddPart(s, p, parts);
            return s;
        }

        private static void Meet(SaveData s, string id, HabitatId h, int zone)
        {
            ZoneMemoryRules.MarkVisited(s, h, zone);
            ZoneMemoryRules.RecordMet(s, h, zone, id);
        }

        private static WelcomeOption Find(SaveData s, string id)
        {
            foreach (var o in WelcomeRules.Options(s)) if (o.Spec.Id == id) return o;
            return null;
        }

        private static IEnumerable<MonsterSpec> Guests()
        {
            foreach (var s in MonsterCatalog.All.Values) if (!s.IsFierce && !s.IsTrailBoss && !s.GroveOnly) yield return s;
        }

        [Test]
        public void UnknownLabiAreNotListed()
        {
            var s = Save();
            Assert.IsFalse(WelcomeRules.Available(s));
            Assert.AreEqual(0, WelcomeRules.Options(s).Count);
            Meet(s, "mouse", HabitatId.Glade, 0);
            Assert.IsTrue(WelcomeRules.Available(s));
            Assert.AreEqual(1, WelcomeRules.Options(s).Count);
        }

        [Test]
        public void ReadingATraceIsEnoughToInvite()
        {
            var s = Save();
            ZoneMemoryRules.MarkVisited(s, HabitatId.Glade, 1);
            TraceRestRules.RecordTrace(s, HabitatId.Glade, 1, "mouse");
            var o = Find(s, "mouse");
            Assert.IsNotNull(o);
            Assert.AreEqual(1, o.Zone);
            Assert.IsFalse(WelcomeRules.IsKnown(s, "mouse"), "흔적만 읽은 라비는 그림자와 ???로 가린다");
            ZoneMemoryRules.RecordMet(s, HabitatId.Spring, 0, "mouse");
            Assert.IsTrue(WelcomeRules.IsKnown(s, "mouse"), "다른 지역에서 만났어도 아는 라비다");
        }

        [Test]
        public void NoRanchMeansNoSpots()
        {
            var s = Save(0);
            Meet(s, "mouse", HabitatId.Glade, 0);
            Assert.IsFalse(WelcomeRules.Available(s));
            Assert.IsNull(WelcomeRules.Place(s, "mouse", false));
        }

        [Test]
        public void FierceBossAndGroveLabiNeverCome()
        {
            var s = Save();
            foreach (var m in MonsterCatalog.All.Values)
                foreach (var h in m.Habitats) for (int z = 0; z < 3; z++) Meet(s, m.Id, h, z);
            foreach (var o in WelcomeRules.Options(s)) Assert.IsFalse(o.Spec.IsFierce || o.Spec.IsTrailBoss || o.Spec.GroveOnly, o.Spec.Id);
        }

        [Test]
        public void PlacingPaysAndClearingGivesEverythingBack()
        {
            foreach (var lumi in new[] { false, true })
            {
                var s = Save();
                Meet(s, "mouse", HabitatId.Glade, 0);
                var spec = MonsterCatalog.Get("mouse");
                var w = WelcomeRules.Place(s, "mouse", lumi);
                Assert.IsNotNull(w);
                foreach (RanchPart p in Enum.GetValues(typeof(RanchPart)))
                    Assert.AreEqual(30 - WelcomeRules.Need(spec, p, lumi), RanchWorkRules.PartCount(s, p), p.ToString());
                Assert.IsNull(WelcomeRules.Place(s, "mouse", lumi), "같은 라비를 두 번 초대했어요");
                Assert.IsTrue(WelcomeRules.Clear(s, w));
                Assert.IsFalse(WelcomeRules.Clear(s, w), "한 자리를 두 번 치워 부품이 늘었어요");
                foreach (RanchPart p in Enum.GetValues(typeof(RanchPart))) Assert.AreEqual(30, RanchWorkRules.PartCount(s, p), p.ToString());
            }
        }

        [Test]
        public void MissingPartsTakeNothing()
        {
            var s = Save(3, 2);
            Meet(s, "mouse", HabitatId.Glade, 0);
            Assert.AreEqual(WelcomeBlock.NeedsParts, Find(s, "mouse").Block);
            Assert.IsNull(WelcomeRules.Place(s, "mouse", false));
            Assert.AreEqual(2, RanchWorkRules.PartCount(s, RanchPart.LabiFood));
        }

        [Test]
        public void MissingPartWithoutItsStationIsToldFirst()
        {
            var s = Save(3, 0);
            var spec = new MonsterSpec { Grade = 4 }; // 먹이 + 갈대 줄 + 공명돌
            RanchWorkRules.EnsureStarters(s);
            s.RanchStations.Add(new RanchStation { Kind = (int)StationKind.Weaver, Slot = 2 });
            Assert.AreEqual(RanchPart.ResoStone, WelcomeRules.MissingPart(s, spec, false), "돌 작업대가 없으면 기다려도 안 생긴다: 엮기대가 만들고 있는 줄보다 먼저 알린다");
            RanchWorkRules.AddPart(s, RanchPart.ResoStone, 30);
            Assert.AreEqual(RanchPart.ReedCord, WelcomeRules.MissingPart(s, spec, false));
            RanchWorkRules.AddPart(s, RanchPart.ReedCord, 30);
            Assert.AreEqual(RanchPart.LabiFood, WelcomeRules.MissingPart(s, spec, false));
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, 30);
            Assert.IsNull(WelcomeRules.MissingPart(s, spec, false));
        }

        [Test]
        public void LabiWithoutItsInstrumentCannotBeInvited()
        {
            var s = Save();
            Meet(s, "mouse", HabitatId.Glade, 0);
            s.OwnedInstruments.Remove(MonsterCatalog.Get("mouse").LikedInstrument);
            Assert.AreEqual(WelcomeBlock.NeedsInstrument, Find(s, "mouse").Block);
            Assert.IsNull(WelcomeRules.Place(s, "mouse", false));
        }

        [Test]
        public void SlotsFollowRanchLevelAndZonesHoldOne()
        {
            var s = Save(1);
            var two = new List<string>();
            foreach (var m in Guests())
                if (m.Grade <= 2 && Array.IndexOf(m.Habitats, HabitatId.Glade) >= 0 && two.Count < 2) { two.Add(m.Id); Meet(s, m.Id, HabitatId.Glade, 0); }
            Assert.IsNotNull(WelcomeRules.Place(s, two[0], false));
            Assert.AreEqual(WelcomeBlock.NoSlot, Find(s, two[1]).Block);
            s.SetLevel(BuildingId.Ranch, 2);
            Assert.AreEqual(WelcomeBlock.ZoneTaken, Find(s, two[1]).Block);
            Meet(s, two[1], HabitatId.Glade, 1); // 다른 지역에서도 만났으면 그쪽에 차린다
            Assert.AreEqual(WelcomeBlock.None, Find(s, two[1]).Block);
            Assert.AreEqual(1, WelcomeRules.Place(s, two[1], false).Zone);
        }

        [Test]
        public void HarderLabiNeedMorePartsAndFirstOneNeedsOnlyStarterWork()
        {
            for (int g = 1; g <= 5; g++)
            {
                var spec = new MonsterSpec { Grade = g };
                int sum = 0;
                foreach (var c in WelcomeRules.CostOf(spec)) sum += c.Amount;
                if (g > 1)
                {
                    int before = 0;
                    foreach (var c in WelcomeRules.CostOf(new MonsterSpec { Grade = g - 1 })) before += c.Amount;
                    Assert.Greater(sum, before, "★" + g);
                }
                foreach (var c in WelcomeRules.CostOf(spec)) Assert.LessOrEqual(WelcomeRules.Need(spec, c.Kind, true), RanchWorkRules.PartStockCap, "창고보다 많이 들면 영영 못 차려요");
            }
            // 방법을 익히는 ★1·★2는 거저 받는 작업대(제재대·먹이밭)가 만드는 부품으로만 된다.
            for (int g = 1; g <= 2; g++)
                foreach (var c in WelcomeRules.CostOf(new MonsterSpec { Grade = g }))
                    Assert.IsTrue(Array.IndexOf(RanchWorkRules.StarterStations, RanchWorkRules.RecipeOfPart(c.Kind).Kind) >= 0, c.Kind.ToString());
        }

        [Test]
        public void GuestIsThereAtItsTimeInAnyWeatherAndNoBushIsLostOrDoubled()
        {
            foreach (var h in Main)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    foreach (var spec in Guests())
                    {
                        if (Array.IndexOf(spec.Habitats, h) < 0 || EncounterRules.MinZoneOf(spec) > z) continue;
                        var w = new WelcomeSpot { SpeciesId = spec.Id, Habitat = (int)h, Zone = z };
                        foreach (TimeSlot t in Enum.GetValues(typeof(TimeSlot)))
                            foreach (Weather weather in Enum.GetValues(typeof(Weather)))
                            {
                                string where = h + " " + z + " " + spec.Id + " " + t + " " + weather;
                                var ctx = new VisitContext { Day = 9, Time = t, Weather = weather, Zone = z };
                                if (spec.RequiredArea != RanchArea.None) ctx.RanchAreas.Add(spec.RequiredArea);
                                if (spec.RequiredCompanionId != null) ctx.CompanionSpecies.Add(spec.RequiredCompanionId);
                                var plan = EncounterRules.Plan(zone, ctx);
                                string before = plan.TargetId;
                                bool here = WelcomeRules.StateOf(w, ctx, t) == WelcomeState.Here;
                                Assert.AreEqual(WelcomeRules.ComesAt(spec, t), here, where);
                                WelcomeRules.AddGuest(plan, zone, w, here);
                                Assert.AreEqual(here ? spec.Id : null, plan.GuestId, where);
                                if (!here) continue;
                                if (before != spec.Id) Assert.AreEqual(before, plan.TargetId, where + ": 우연히 숨은 라비가 사라졌어요");
                                var seen = new HashSet<int> { plan.GuestSpot.X * 100 + plan.GuestSpot.Y };
                                if (plan.TargetId != null) Assert.IsTrue(seen.Add(plan.TargetSpot.X * 100 + plan.TargetSpot.Y), where + ": 두 라비가 한 덤불에 있어요");
                                foreach (var tr in plan.Traces)
                                {
                                    Assert.IsTrue(seen.Add(tr.Spot.X * 100 + tr.Spot.Y), where + ": 흔적이 겹쳐요");
                                    Assert.AreNotEqual(spec.Id, tr.SpeciesId, where + ": 와 있는 라비가 다른 때 오라고 해요");
                                }
                                Assert.AreEqual(zone.Spots.Length, seen.Count, where + ": 덤불 수가 바뀌었어요");
                            }
                    }
                }
        }

        [Test]
        public void BushDoesNotDependOnTheDayAndCanBeKeptFree()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Glade, 0);
            int a = WelcomeRules.BushIndex(zone, "mouse");
            Assert.AreEqual(a, WelcomeRules.BushIndex(zone, "mouse"));
            Assert.AreNotEqual(a, WelcomeRules.BushIndex(zone, "mouse", zone.Spots[a]));
        }

        [Test]
        public void StartledGuestComesBackTomorrow()
        {
            var w = new WelcomeSpot { SpeciesId = "mouse", Habitat = 0, Zone = 0 };
            var spec = MonsterCatalog.Get("mouse");
            var ctx = new VisitContext { FledToday = new List<string> { EncounterRules.FledKey(HabitatId.Glade, "mouse") } };
            var t = spec.Times.Length > 0 ? spec.Times[0] : TimeSlot.Day;
            Assert.AreEqual(WelcomeState.Startled, WelcomeRules.StateOf(w, ctx, t));
            Assert.AreEqual(WelcomeState.Here, WelcomeRules.StateOf(w, new VisitContext(), t));
        }

        [Test]
        public void MatHasAnOpenPlaceInEveryZoneForEveryGuest()
        {
            var problems = new List<string>();
            foreach (var h in Main)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    var done = new HashSet<int>();
                    foreach (var spec in Guests())
                    {
                        if (Array.IndexOf(spec.Habitats, h) < 0 || EncounterRules.MinZoneOf(spec) > z) continue;
                        int i = WelcomeRules.BushIndex(zone, spec.Id);
                        if (!done.Add(i)) continue;
                        var c = WelcomeRules.MatCell(zone, layout, zone.Spots[i]);
                        if (!c.HasValue) problems.Add(h + " " + z + " " + spec.Id + " (" + zone.Spots[i].X + "," + zone.Spots[i].Y + ")");
                        else for (int dx = -1; dx <= 1; dx++) Assert.IsFalse(layout.IsBlocked(c.Value.X + dx, c.Value.Y));
                    }
                }
            Assert.AreEqual(0, problems.Count, "자리를 놓을 트인 땅이 없어요: " + string.Join(", ", problems));
        }

        [Test]
        public void OldSaveStartsWithNoSpotsAndBrokenOnesAreDropped()
        {
            var s = new SaveData { WelcomeSpots = null };
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.AreEqual(0, s.WelcomeSpots.Count);
            s.WelcomeSpots.Add(new WelcomeSpot { SpeciesId = "없는라비" });
            s.WelcomeSpots.Add(new WelcomeSpot { SpeciesId = "mouse" });
            SaveMigrator.Migrate(s);
            Assert.AreEqual(1, s.WelcomeSpots.Count);
        }
    }
}
