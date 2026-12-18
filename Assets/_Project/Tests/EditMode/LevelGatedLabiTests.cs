// 역할: 높은 등급 라비가 목동 레벨이 그 등급이 나올 레벨(RegionPlan.AppearLevel)에 닿기 전엔 숨는지 확인한다.
// 왜: 이른 지역에서 높은 등급 라비를 먼저 만나면 테이밍할 수 없어 헛걸음이 된다(사용자 결정 12-18 "추천 레벨 전엔 숨김").
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LevelGatedLabiTests
    {
        [Test]
        public void HighGradesHideUntilTheirLevel()
        {
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.IsFierce || s.IsTrailBoss) continue; // 우두머리는 흔적 길 끝에서만(TrailBossRules.RequiredLevel)
                foreach (var h in s.Habitats)
                {
                    int need = RegionPlan.AppearLevel((int)h, s.Grade);
                    var ctx = new VisitContext { ShepherdLevel = need };
                    Assert.IsNotNull(EncounterRules.Eligibility(s, h, ctx), s.Id + " 은 Lv" + need + "에 " + h + "에서 나와야 한다");
                    if (need <= 1) continue;
                    ctx = new VisitContext { ShepherdLevel = need - 1 };
                    Assert.IsNull(EncounterRules.Eligibility(s, h, ctx), s.Id + " 은 Lv" + (need - 1) + "에 숨어야 한다");
                }
            }
        }

        [Test]
        public void LowLevelPlansNeverPickHiddenGrades()
        {
            // 빈터 Lv1: ★1~2만 숨는다. 한 달 동안 아침·낮·밤 모두 돌려 본다.
            var glade = HabitatCatalog.Get(HabitatId.Glade);
            for (int day = 1; day <= 30; day++)
                foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                {
                    var plan = EncounterRules.Plan(glade, new VisitContext { Day = day, Time = t, ShepherdLevel = 1 });
                    if (plan.TargetId != null) Assert.LessOrEqual(MonsterCatalog.Get(plan.TargetId).Grade, 2, plan.TargetId);
                    foreach (var tr in plan.Traces)
                        if (tr.SpeciesId != null) Assert.LessOrEqual(MonsterCatalog.Get(tr.SpeciesId).Grade, 2, tr.SpeciesId);
                }
        }

        [Test]
        public void EveryOpenRegionHasSomethingAtItsUnlockLevel()
        {
            // 지역이 열리는 레벨에 그 지역에서 나올 라비가 한 종도 없으면 안 된다(빈 지역).
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                int lv = RegionPlan.UnlockLevel((int)h);
                int count = 0;
                foreach (var s in MonsterCatalog.All.Values)
                    if (!s.IsFierce && System.Array.IndexOf(s.Habitats, h) >= 0 && EncounterRules.LevelAllows(s, h, lv)) count++;
                Assert.Greater(count, 0, h.ToString());
            }
        }
    }
}
