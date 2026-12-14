// 역할: 서식지에 들어갈 때 누가 어디 숨는지, 흐린 흔적, 사나운 괴물이 나올지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 같은 날·같은 시간대·같은 서식지면 늘 같은 결과(씨앗)라 버그를 재현할 수 있다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>괴물이 지금 나오지 않는 이유. 흔적을 살피면 이 이유가 단서로 도감에 남는다.</summary>
    public enum AbsenceReason
    {
        WrongTime = 0,
        WrongWeather = 1,
        NeedsCompanion = 2,
        FledToday = 3,
        NeedsRanchArea = 4,
    }

    public sealed class FaintTrace
    {
        public GridPoint Spot;
        /// <summary>null이면 아무것도 없는 덤불(바람 소리).</summary>
        public string SpeciesId;
        public AbsenceReason Reason;
    }

    public sealed class VisitPlan
    {
        public HabitatId Habitat;
        public TimeSlot Time;
        /// <summary>숨어 있는 괴물. 없으면 null.</summary>
        public string TargetId;
        public GridPoint TargetSpot;
        public List<FaintTrace> Traces = new List<FaintTrace>();
        /// <summary>사나운 괴물이 들어온 뒤 몇 초에 나타나는지. 안 나오면 -1.</summary>
        public double FierceAt = -1;
        public string FierceId;
    }

    /// <summary>방문 때 알아야 하는 플레이어 쪽 상황.</summary>
    public sealed class VisitContext
    {
        public int Day;
        public TimeSlot Time;
        public Weather Weather;
        public ICollection<string> CompanionSpecies = new List<string>();
        /// <summary>오늘 놀라 달아난 괴물(서식지별).</summary>
        public ICollection<string> FledToday = new List<string>();
        public ICollection<RanchArea> RanchAreas = new List<RanchArea>();
    }

    public static class EncounterRules
    {
        /// <summary>
        /// 덤불을 [E]로 살폈을 때 무슨 일이 생기는지. false면 안내 글·가까운 덤불 고르기에서 뺀다
        /// (이미 살핀 빈 덤불에 [E] 안내가 떠도 누르면 아무 일도 없던 버그).
        /// </summary>
        /// <param name="hasActiveTarget">아직 달래지 않은 숨은 괴물이 있다</param>
        /// <param name="hasTrace">흔적(단서)이 있다. 흔적은 다시 읽을 수 있다</param>
        /// <param name="gatheredToday">오늘 이 자리의 재료를 이미 주웠다</param>
        /// <param name="examined">이번 방문에서 이미 살폈다</param>
        public static bool BushHasSomething(bool hasActiveTarget, bool hasTrace, bool gatheredToday, bool examined)
        {
            return hasActiveTarget || hasTrace || !gatheredToday || !examined;
        }

        /// <summary>
        /// 서식지에 사는 괴물인지, 지금 나올 수 있는지. 서식지에 안 살면 null,
        /// 나올 수 있으면 빈 목록, 못 나오면 이유 목록.
        /// </summary>
        public static List<AbsenceReason> Eligibility(MonsterSpec s, HabitatId habitat, VisitContext ctx)
        {
            if (s.IsFierce || System.Array.IndexOf(s.Habitats, habitat) < 0) return null;
            var why = new List<AbsenceReason>();
            if (s.Times.Length > 0 && System.Array.IndexOf(s.Times, ctx.Time) < 0) why.Add(AbsenceReason.WrongTime);
            if (s.Weathers.Length > 0 && System.Array.IndexOf(s.Weathers, ctx.Weather) < 0) why.Add(AbsenceReason.WrongWeather);
            if (s.RequiredCompanionId != null && !ctx.CompanionSpecies.Contains(s.RequiredCompanionId)) why.Add(AbsenceReason.NeedsCompanion);
            if (s.RequiredArea != RanchArea.None && !ctx.RanchAreas.Contains(s.RequiredArea)) why.Add(AbsenceReason.NeedsRanchArea);
            if (ctx.FledToday.Contains(FledKey(habitat, s.Id))) why.Add(AbsenceReason.FledToday);
            return why;
        }

        public static string FledKey(HabitatId habitat, string speciesId)
        {
            return habitat + ":" + speciesId;
        }

        public static int Seed(int day, TimeSlot time, HabitatId habitat)
        {
            return unchecked(day * 977 + (int)time * 131 + (int)habitat * 7 + 1);
        }

        public static VisitPlan Plan(HabitatSpec habitat, VisitContext ctx)
        {
            var rng = new SeededRandom(Seed(ctx.Day, ctx.Time, habitat.Id));
            var plan = new VisitPlan { Habitat = habitat.Id, Time = ctx.Time };
            var spots = new List<GridPoint>(habitat.Spots);

            var ready = new List<MonsterSpec>();
            var faint = new List<KeyValuePair<MonsterSpec, AbsenceReason>>();
            // Dictionary 순서에 기대지 않게 Id 순으로 돈다 (같은 씨앗이면 같은 결과).
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                var why = Eligibility(s, habitat.Id, ctx);
                if (why == null) continue;
                if (why.Count == 0) ready.Add(s);
                else faint.Add(new KeyValuePair<MonsterSpec, AbsenceReason>(s, why[0]));
            }

            if (ready.Count > 0)
            {
                // 드문 괴물을 앞에 두고, 절반은 맨 앞(드문 괴물 우선), 절반은 무작위.
                ready.Sort((a, b) => (b.IsRare ? 1 : 0).CompareTo(a.IsRare ? 1 : 0));
                var pick = rng.NextDouble() < 0.5 ? ready[0] : ready[(int)(rng.NextDouble() * ready.Count)];
                plan.TargetId = pick.Id;
                plan.TargetSpot = Take(spots, rng);
            }
            foreach (var f in faint)
            {
                if (spots.Count == 0) break;
                plan.Traces.Add(new FaintTrace { Spot = Take(spots, rng), SpeciesId = f.Key.Id, Reason = f.Value });
            }
            foreach (var p in spots) plan.Traces.Add(new FaintTrace { Spot = p, SpeciesId = null });

            if (rng.NextDouble() < habitat.Danger(ctx.Time))
            {
                plan.FierceAt = 6 + rng.NextDouble() * 8;
                plan.FierceId = habitat.FierceIds[(int)(rng.NextDouble() * habitat.FierceIds.Length)];
            }
            return plan;
        }

        private static GridPoint Take(List<GridPoint> spots, SeededRandom rng)
        {
            int i = (int)(rng.NextDouble() * spots.Count);
            var p = spots[i];
            spots.RemoveAt(i);
            return p;
        }

        /// <summary>서식지를 떠날 때 동료가 얻는 경험치.</summary>
        public static int VisitExp(bool wonFight, bool tamedFierce)
        {
            return 6 + (wonFight ? 12 : 0) + (tamedFierce ? 8 : 0);
        }
    }
}
