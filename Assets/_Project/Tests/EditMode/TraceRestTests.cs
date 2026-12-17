// 역할: 흔적 기억·쉬기·메아리 노래 규칙(TraceRestRules)과 흔적 라비 확률 올림(EncounterRules.PickWeight) 테스트.
// 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 저녁에 밤 흔적을 찾아도 그 자리에 다시 올 수 없던 문제(사용자 지적)를 고치며 생긴 규칙을 지킨다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TraceRestTests
    {
        [Test]
        public void RestSlotFindsTheEarliestLaterSlotTheLabiComesOut()
        {
            var night = new[] { TimeSlot.Night };
            Assert.AreEqual((int)TimeSlot.Night, TraceRestRules.RestSlot((int)TimeSlot.Night, night), "저녁에 찾은 밤 흔적: 밤까지 쉰다");
            Assert.AreEqual((int)TimeSlot.Night, TraceRestRules.RestSlot((int)TimeSlot.Day, night));
            var morningOrEvening = new[] { TimeSlot.Morning, TimeSlot.Evening };
            Assert.AreEqual((int)TimeSlot.Evening, TraceRestRules.RestSlot((int)TimeSlot.Day, morningOrEvening), "지난 아침은 못 간다");
            Assert.AreEqual(-1, TraceRestRules.RestSlot((int)TimeSlot.Night + 1, night), "밤도 다 썼으면 쉴 수 없다");
            Assert.AreEqual(-1, TraceRestRules.RestSlot((int)TimeSlot.Day, new[] { TimeSlot.Morning }), "오늘 다시 오지 않는 시간대");
            Assert.AreEqual(-1, TraceRestRules.RestSlot((int)TimeSlot.Day, new TimeSlot[0]), "시간 탓이 아닌 라비");
        }

        [Test]
        public void TraceIsRememberedUntilTheLabiIsMetThere()
        {
            var save = new SaveData();
            Assert.IsTrue(TraceRestRules.RecordTrace(save, HabitatId.Glade, 1, "fox"));
            Assert.IsFalse(TraceRestRules.RecordTrace(save, HabitatId.Glade, 1, "fox"), "같은 흔적은 한 번만");
            Assert.IsTrue(TraceRestRules.IsTraced(save, HabitatId.Glade, 1, "fox"));
            Assert.IsFalse(TraceRestRules.IsTraced(save, HabitatId.Glade, 0, "fox"), "다른 지역에는 없다");
            CollectionAssert.AreEqual(new[] { "fox" }, TraceRestRules.TracedIn(save, HabitatId.Glade, 1));
            ZoneMemoryRules.RecordMet(save, HabitatId.Glade, 1, "fox");
            Assert.IsFalse(TraceRestRules.IsTraced(save, HabitatId.Glade, 1, "fox"), "만나면 흔적 표시가 지워진다");
        }

        [Test]
        public void OldSaveWithoutTraceListDoesNotThrow()
        {
            var save = new SaveData();
            ZoneMemoryRules.MarkVisited(save, HabitatId.Spring, 0);
            ZoneMemoryRules.Find(save, HabitatId.Spring, 0, false).Traced = null; // 옛 저장(필드 없음)
            Assert.IsFalse(TraceRestRules.IsTraced(save, HabitatId.Spring, 0, "fox"));
            Assert.AreEqual(0, TraceRestRules.TracedIn(save, HabitatId.Spring, 0).Count);
            Assert.IsTrue(ZoneMemoryRules.RecordMet(save, HabitatId.Spring, 0, "fox"));
            Assert.IsTrue(TraceRestRules.RecordTrace(save, HabitatId.Spring, 0, "owl"));
        }

        [Test]
        public void TracedLabiWeighsMore()
        {
            var spec = new MonsterSpec { Id = "fox" };
            var none = new List<string>();
            var traced = new List<string> { "fox" };
            Assert.AreEqual(2, EncounterRules.PickWeight(spec, none, none));
            Assert.AreEqual(2 * TraceRestRules.TracedWeight, EncounterRules.PickWeight(spec, none, traced));
            Assert.AreEqual(TraceRestRules.TracedWeight, EncounterRules.PickWeight(spec, traced, traced), "길들인 라비도 흔적이면 배수");
        }

        [Test]
        public void TracedLabiIsPickedMoreOftenInThatZone()
        {
            var habitat = ZoneRules.Enabled ? HabitatCatalog.Zone(HabitatId.Glade, 0) : HabitatCatalog.Get(HabitatId.Glade);
            // 낮에 나올 수 있는 라비를 하나 골라 흔적이 있을 때와 없을 때 뽑힌 횟수를 견준다.
            string id = null;
            foreach (var sp in ZoneMemoryRules.SpeciesOf(HabitatId.Glade, 0))
                if (!sp.IsRare && (sp.Times.Length == 0 || System.Array.IndexOf(sp.Times, TimeSlot.Day) >= 0) && sp.Weathers.Length == 0) { id = sp.Id; break; }
            Assume.That(id, Is.Not.Null);
            int plain = 0, boosted = 0;
            for (int day = 1; day <= 400; day++)
            {
                var a = new VisitContext { Day = day, Time = TimeSlot.Day, Weather = Weather.Sun, Zone = 0 };
                var b = new VisitContext { Day = day, Time = TimeSlot.Day, Weather = Weather.Sun, Zone = 0, TracedSpecies = new List<string> { id } };
                if (EncounterRules.Plan(habitat, a).TargetId == id) plain++;
                if (EncounterRules.Plan(habitat, b).TargetId == id) boosted++;
            }
            Assert.Greater(boosted, plain + 20, "흔적 라비가 눈에 띄게 더 자주 나온다 (" + plain + " → " + boosted + ")");
        }

        [Test]
        public void EchoPicksOneReadyLabiThatIsNotAlreadyHidden()
        {
            var traced = new List<string> { "wolf", "fox", "owl" };
            Assert.AreEqual("fox", TraceRestRules.EchoPick(traced, new List<string>(), id => true), "Id 순 첫째(같은 저장이면 같은 라비)");
            Assert.AreEqual("owl", TraceRestRules.EchoPick(traced, new List<string> { "fox" }, id => true), "이미 숨은 라비는 빼고");
            Assert.AreEqual("wolf", TraceRestRules.EchoPick(traced, new List<string>(), id => id == "wolf"), "지금 나올 수 있는 라비만");
            Assert.IsNull(TraceRestRules.EchoPick(traced, new List<string>(), id => false));
            Assert.IsNull(TraceRestRules.EchoPick(new List<string>(), null, null));
            Assert.AreEqual(0.3, TraceRestRules.EchoChance, 1e-9, "사용자 결정 30%");
        }

        [Test]
        public void ForceTargetHidesTheTracedLabiAtTheRestBush()
        {
            var plan = new VisitPlan { TargetId = "mouse", TargetSpot = new GridPoint(3, 3) };
            plan.Traces.Add(new FaintTrace { Spot = new GridPoint(8, 5), SpeciesId = "owl", Reason = AbsenceReason.WrongTime });
            Assert.IsFalse(TraceRestRules.ForceTarget(plan, new GridPoint(8, 5), "owl", false), "지금 못 나오면(날씨 등) 그대로");
            Assert.AreEqual("mouse", plan.TargetId);
            Assert.IsTrue(TraceRestRules.ForceTarget(plan, new GridPoint(8, 5), "owl", true));
            Assert.AreEqual("owl", plan.TargetId);
            Assert.AreEqual(8, plan.TargetSpot.X);
            Assert.IsFalse(plan.Traces.Exists(t => t.Spot.X == 8 && t.Spot.Y == 5), "쉬던 덤불의 흔적은 라비로 바뀐다");
            Assert.IsTrue(plan.Traces.Exists(t => t.Spot.X == 3 && t.Spot.Y == 3 && t.SpeciesId == null), "원래 라비 자리는 빈 덤불로");
        }
    }
}
