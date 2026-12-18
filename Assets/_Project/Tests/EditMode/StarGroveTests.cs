// 역할: 별빛 숲 규칙(StarGroveRules)을 지킨다. 별똥별이 밤에만·적당히 떨어지는지, 숲 두 구역이 걸어서 닿고 2구역 위 길이 없는지,
//       들어온 서식지 난이도에 맞춰 라비를 고르는지, 미루의 서브 이야기 단계(귀띔 → 별 조각 → 전설 → 가락)가 차례대로인지.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StarGroveTests
    {
        private static VisitContext Ctx(int day, TimeSlot time, int level)
        {
            return new VisitContext { Day = day, Time = time, Weather = Weather.Sun, ShepherdLevel = level };
        }

        [Test]
        public void MeteorsFallOnlyAtNightInNormalZones()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Glade, 0);
            var grove = HabitatCatalog.Zone(HabitatId.Glade, StarGroveRules.FirstZone);
            for (int day = 1; day <= 300; day++)
            {
                Assert.IsFalse(StarGroveRules.MeteorFalls(zone, Ctx(day, TimeSlot.Day, 20)), "낮에 별똥별이 떨어졌어요");
                Assert.IsFalse(StarGroveRules.MeteorFalls(zone, Ctx(day, TimeSlot.Evening, 20)), "저녁에 별똥별이 떨어졌어요");
                Assert.IsFalse(StarGroveRules.MeteorFalls(grove, Ctx(day, TimeSlot.Night, 20)), "별빛 숲 안에 별똥별이 떨어졌어요");
                Assert.IsFalse(StarGroveRules.MeteorFalls(zone, Ctx(day, TimeSlot.Night, StarGroveRules.MinLevel - 1)), "레벨이 되기 전에 떨어졌어요");
            }
        }

        [Test]
        public void MeteorChanceIsModerateAndRepeatable()
        {
            int fell = 0, n = 0;
            for (int day = 1; day <= 400; day++)
                foreach (HabitatId h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                    for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                    {
                        var spec = HabitatCatalog.Zone(h, z);
                        if (z == HabitatEventRules.RoamingZone)
                        {
                            Assert.IsFalse(StarGroveRules.MeteorFalls(spec, Ctx(day, TimeSlot.Night, 20)), "늘 라비가 돌아다니는 2구역에 별똥별이 떨어졌어요");
                            continue;
                        }
                        bool a = StarGroveRules.MeteorFalls(spec, Ctx(day, TimeSlot.Night, 20));
                        Assert.AreEqual(a, StarGroveRules.MeteorFalls(spec, Ctx(day, TimeSlot.Night, 20)), "같은 밤·구역인데 결과가 달라요");
                        if (a) fell++;
                        n++;
                    }
            double rate = fell / (double)n;
            Assert.That(rate, Is.InRange(StarGroveRules.MeteorChance * 0.7, StarGroveRules.MeteorChance * 1.3), "별똥별 확률이 정한 값과 너무 달라요: " + rate);
        }

        [Test]
        public void MeteorEventUsesTheConstellationPhrase()
        {
            bool found = false;
            for (int day = 1; day <= 200 && !found; day++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Spring, 0);
                var ctx = Ctx(day, TimeSlot.Night, 20);
                if (!StarGroveRules.MeteorFalls(spec, ctx)) continue;
                var plan = HabitatEventRules.Plan(spec, HabitatLayout.Generate(spec), ctx, new List<GridPoint>());
                Assert.IsNotNull(plan);
                Assert.AreEqual(HabitatEventKind.StarMeteor, plan.Kind);
                CollectionAssert.AreEqual(StarGroveRules.ConstellationPhrase(), plan.Phrase);
                found = true;
            }
            Assert.IsTrue(found, "200일 동안 샘가 1구역에 별똥별이 한 번도 안 떨어졌어요");
        }

        [Test]
        public void GroveHasTwoWalkableZonesWithAWayHome()
        {
            foreach (HabitatId h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                var z0 = HabitatCatalog.Zone(h, StarGroveRules.FirstZone);
                var z1 = HabitatCatalog.Zone(h, StarGroveRules.FirstZone + 1);
                Assert.AreEqual(StarGroveRules.FirstZone, z0.Zone);
                Assert.AreEqual(StarGroveRules.FirstZone + 1, z1.Zone);
                Assert.AreEqual(h, z0.Id, "숲은 들어온 서식지 몫이어야 해요(나들이 결과·저장)");
                // 1구역: 아래 = 집으로(마을 길), 위 = 2구역. 2구역: 아래 = 1구역, 위 길 없음(숲은 두 구역).
                Assert.AreEqual(2, z0.Exits.Length);
                Assert.AreEqual(ZoneExitKind.Village, z0.Exits[0].Kind);
                Assert.AreEqual(ZoneExitKind.Next, z0.Exits[1].Kind);
                Assert.AreEqual(StarGroveRules.FirstZone + 1, z0.Exits[1].ToZone);
                Assert.AreEqual(h, z0.Exits[1].ToHabitat);
                Assert.IsFalse(z0.Exits[1].Locked, "숲 안 길은 잠기지 않아요");
                Assert.AreEqual(1, z1.Exits.Length);
                Assert.AreEqual(ZoneExitKind.Back, z1.Exits[0].Kind);
                Assert.AreEqual(StarGroveRules.FirstZone, z1.Exits[0].ToZone);
                foreach (var z in new[] { z0, z1 })
                {
                    var seen = ZoneRules.Reach(z.Map, z.Entrance);
                    foreach (var e in z.Exits)
                    {
                        int x = e.At.X, y = e.Side == 1 ? ZoneMap.H - 2 : 1;
                        Assert.IsTrue(seen[x, y], h + " 숲 " + z.Zone + "구역 " + e.Kind + " 출구에 못 가요");
                    }
                    Assert.AreEqual(ZoneRules.SpotsPerZone, z.Spots.Length, "숲 덤불 수");
                    foreach (var p in z.Spots) Assert.IsTrue(seen[p.X, p.Y], "숲 덤불에 못 가요: " + p.X + "," + p.Y);
                    Assert.GreaterOrEqual(z.SpotOffset, StarGroveRules.SpotOffsetBase, "숲 덤불 번호가 서식지 덤불 번호와 겹쳐요");
                }
            }
        }

        [Test]
        public void GroveZoneNamesComeFromTheObservatoryRegion()
        {
            Assert.AreEqual("region.observatory.zone0", ZoneRules.NameKey(HabitatId.Glade, StarGroveRules.FirstZone));
            Assert.AreEqual("region.observatory.zone1", ZoneRules.NameKey(HabitatId.Cave, StarGroveRules.FirstZone + 1));
            Assert.AreEqual("zone.glade.0.name", ZoneRules.NameKey(HabitatId.Glade, 0), "보통 구역 이름 키가 바뀌었어요");
        }

        [Test]
        public void PoolFollowsTheEnteredHabitatDifficulty()
        {
            foreach (HabitatId h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                var pool = StarGroveRules.Pool(h, ShepherdLevelRules.MaxLevel);
                Assert.IsNotEmpty(pool, h + "에서 들어간 숲에 나올 라비가 없어요");
                bool star = false;
                foreach (var s in pool)
                {
                    Assert.IsFalse(s.IsFierce || s.IsLegend || s.IsTrailBoss, s.Id + "는 숲 덤불에 숨지 않아요");
                    bool isStar = ElementRules.ElementOf(s.Id) == LabiElement.Star;
                    if (isStar) star = true;
                    else Assert.LessOrEqual(s.Grade, StarGroveRules.MaxGradeFor(h), h + "에서 들어간 숲에 너무 높은 등급: " + s.Id);
                }
                Assert.IsTrue(star, h + "에서 들어간 숲에 별 라비가 없어요");
            }
            // 레벨이 낮으면 높은 등급(별 라비 ★4 포함)은 아직 안 나온다.
            foreach (var s in StarGroveRules.Pool(HabitatId.Cave, 1))
                Assert.LessOrEqual(ShepherdLevelRules.RecommendedLevel(s.Grade), 1, s.Id);
        }

        [Test]
        public void GrovePlanPicksFromThePool()
        {
            for (int day = 1; day <= 60; day++)
                foreach (HabitatId h in new[] { HabitatId.Glade, HabitatId.Cave })
                    for (int k = 0; k < StarGroveRules.ZoneCount; k++)
                    {
                        var grove = HabitatCatalog.Zone(h, StarGroveRules.FirstZone + k);
                        var ctx = Ctx(day, TimeSlot.Night, ShepherdLevelRules.MaxLevel);
                        var plan = StarGroveRules.PlanVisit(grove, ctx);
                        Assert.IsNotNull(plan.TargetId);
                        Assert.IsTrue(StarGroveRules.Pool(h, ctx.ShepherdLevel).Exists(s => s.Id == plan.TargetId), plan.TargetId);
                        Assert.AreEqual(ZoneRules.SpotsPerZone - 1, plan.Traces.Count);
                        if (plan.FierceId != null) Assert.AreEqual("panther", plan.FierceId);
                    }
            // 레벨이 낮으면 숲의 사나운 라비가 안 나온다.
            for (int day = 1; day <= 60; day++)
                Assert.IsNull(StarGroveRules.PlanVisit(HabitatCatalog.Zone(HabitatId.Cave, StarGroveRules.FirstZone), Ctx(day, TimeSlot.Night, 2)).FierceId);
        }

        [Test]
        public void MiruQuestGoesStepByStep()
        {
            var save = new SaveData();
            bool first;
            Assert.IsNull(StarGroveRules.MiruLine(save, out first), "별라비를 테이밍하기 전에는 별 이야기를 하지 않아요");

            save.Dex.Add(new DexEntry { SpeciesId = "rabbit", Caught = true }); // 별라비(달빛토끼)를 처음 테이밍
            Assert.AreEqual("neighbor.miru.star.hint", StarGroveRules.MiruLine(save, out first));
            Assert.IsTrue(first, "처음 귀띔은 맨 앞");
            Assert.IsTrue(StarGroveRules.MarkMiruLine(save, "neighbor.miru.star.hint"));
            StarGroveRules.MiruLine(save, out first);
            Assert.IsFalse(first, "들은 귀띔은 뒤로");

            // 별똥별 곁: 처음엔 별 조각을 줍는다(한 번만).
            var party = new List<string>();
            Assert.AreEqual(MeteorHint.Fragment, StarGroveRules.HintAt(save, party));
            Assert.IsTrue(StarGroveRules.PickFragment(save));
            Assert.IsFalse(StarGroveRules.PickFragment(save));
            Assert.AreEqual(MeteorHint.ShowMiru, StarGroveRules.HintAt(save, party));

            Assert.AreEqual("neighbor.miru.star.legend", StarGroveRules.MiruLine(save, out first));
            Assert.IsTrue(first, "전설은 새 소식이라 맨 앞");
            Assert.IsTrue(StarGroveRules.MarkMiruLine(save, "neighbor.miru.star.legend"));
            Assert.AreEqual("neighbor.miru.star.remind", StarGroveRules.MiruLine(save, out first));
            Assert.AreEqual(MeteorHint.NeedKeyLabi, StarGroveRules.HintAt(save, party));
            Assert.IsFalse(StarGroveRules.CanOpen(save, party));

            party.Add(StarGroveRules.KeyLabi);
            Assert.IsTrue(StarGroveRules.CanOpen(save, party), "전설 속 라비가 곁에 있으면 열 수 있어요");
            Assert.AreEqual(MeteorHint.CanOpen, StarGroveRules.HintAt(save, party));

            Assert.IsTrue(StarGroveRules.LearnMelody(save));
            Assert.IsFalse(StarGroveRules.LearnMelody(save), "두 번째부터는 새로 배우지 않아요");
            Assert.AreEqual(2, save.StarGroveVisits);
            Assert.IsTrue(StarGroveRules.CanOpen(save, new List<string>()), "가락을 배운 뒤에는 라비 없이 열어요");
            Assert.AreEqual("neighbor.miru.star.after", StarGroveRules.MiruLine(save, out first));
        }

        [Test]
        public void OnlyStarLabiStartMirusStory()
        {
            var save = new SaveData();
            save.Dex.Add(new DexEntry { SpeciesId = "mouse", Caught = true });
            save.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse", IsVariant = true });
            Assert.IsFalse(StarGroveRules.HasTamedStarLabi(save), "색 다른 라비·다른 속성 라비는 별 이야기와 상관없어요");
            save.Dex.Add(new DexEntry { SpeciesId = "deer", Caught = false });
            Assert.IsFalse(StarGroveRules.HasTamedStarLabi(save), "만나기만 한 별라비는 세지 않아요");
            save.Dex.Add(new DexEntry { SpeciesId = "panther", Caught = true });
            Assert.IsTrue(StarGroveRules.HasTamedStarLabi(save));
        }

        [Test]
        public void KeyLabiExistsAndIsAStarLabi()
        {
            Assert.IsNotNull(MonsterCatalog.Get(StarGroveRules.KeyLabi));
            Assert.AreEqual(LabiElement.Star, ElementRules.ElementOf(StarGroveRules.KeyLabi), "전설 속 \"작은 빛을 단 라비\"는 별 라비여야 해요");
        }
    }
}
