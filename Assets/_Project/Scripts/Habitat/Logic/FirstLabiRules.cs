// 역할: 아직 라비를 한 마리도 길들이지 못한 플레이어에게, 서식지 입구 가까이에 달랠 수 있는 라비를 꼭 하나 숨겨 둔다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController.Begin이 EncounterRules.Plan 바로 뒤에 부른다.
// 왜: 튜토리얼에서 악기·달래기를 배웠는데, 첫 방문의 시간대·날씨가 안 맞거나 숨은 곳이 멀면 배운 것을 해 볼 기회가 없었다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class FirstLabiRules
    {
        /// <summary>기능 스위치. 문제가 생기면 false로 두면 예전처럼 무작위로만 숨는다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>입구에서 이 칸 수보다 가까운 자리는 피한다(들어서자마자 발밑이면 "찾는" 맛이 없다).</summary>
        public const int MinDistanceFromEntrance = 3;

        /// <summary>
        /// 이 날까지는 아직 없는 악기를 좋아하는 라비를 숨기지 않는다. 숨는 라비는 날짜로 정해져 누구에게나 같은데,
        /// 둘째 날 첫 나들이가 하프를 좋아하는 나비라 덤불을 찾아도 부를 수 없었다(하프는 공방 2단계라 며칠 뒤에 만든다).
        /// 그 뒤로는 그대로 둔다: 못 부르는 라비가 다음 악기를 만들 까닭이 된다.
        /// </summary>
        public const int CallableDays = 3;

        /// <summary>첫 며칠 동안 숨은 라비가 없는 악기를 좋아하면, 같은 자리에 지금 나올 수 있고 부를 수 있는 라비를 대신 둔다. 없으면 그대로 둔다.</summary>
        public static void KeepCallable(VisitPlan plan, HabitatSpec habitat, VisitContext ctx, ICollection<Instrument> owned)
        {
            if (!Enabled || ctx.Day > CallableDays || plan.TargetId == null || owned == null) return;
            var now = MonsterCatalog.Get(plan.TargetId);
            // 드문 라비는 바꾸지 않는다: 일찍 본 것만으로도 반가운 일이다.
            if (now == null || now.IsRare || owned.Contains(now.LikedInstrument)) return;
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            MonsterSpec best = null;
            bool bestNew = false;
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!Suitable(s, habitat.Id, owned)) continue;
                var why = EncounterRules.Eligibility(s, habitat.Id, ctx);
                if (why == null || why.Count > 0) continue;
                bool isNew = ctx.CaughtSpecies == null || !ctx.CaughtSpecies.Contains(id);
                if (best != null && (isNew == bestNew ? s.CalmNeed >= best.CalmNeed : bestNew)) continue;
                best = s;
                bestNew = isNew;
            }
            if (best != null) plan.TargetId = best.Id;
        }

        /// <summary>도움이 필요한 때: 기능이 켜져 있고, 길들인 라비가 없고, 첫 구역(또는 구역 없는 서식지)이다.</summary>
        public static bool Applies(VisitContext ctx, HabitatSpec habitat)
        {
            if (!Enabled) return false;
            if (ctx.CaughtSpecies != null && ctx.CaughtSpecies.Count > 0) return false;
            return habitat.Zone <= 0;
        }

        /// <summary>
        /// 계획을 고친다: 가진 악기로 달랠 수 있는 쉬운 라비를 입구 가까운 자리에 두고, 사나운 라비는 이번엔 나오지 않는다.
        /// 고른 라비가 없으면(가진 악기에 맞는 라비가 이 서식지에 없으면) 그대로 둔다.
        /// </summary>
        /// <param name="owned">가진 악기. 좋아하는 악기가 없으면 모습을 드러내지 않으므로 그 악기를 좋아하는 라비만 고른다.</param>
        public static void Apply(VisitPlan plan, HabitatSpec habitat, VisitContext ctx, ICollection<Instrument> owned)
        {
            if (!Applies(ctx, habitat)) return;
            var pick = PickSpecies(plan.TargetId, habitat.Id, ctx, owned);
            if (pick == null) return;

            var spot = NearSpot(habitat, ZoneRules.PreferredSpot(pick.Id));
            // 새 자리에 있던 흔적은 예전 숨은 자리(있으면)로 옮겨, 자리 하나에 둘이 겹치지 않게 한다.
            bool hadTarget = plan.TargetId != null;
            var oldSpot = plan.TargetSpot;
            for (int i = plan.Traces.Count - 1; i >= 0; i--)
            {
                var t = plan.Traces[i];
                if (t.Spot.X != spot.X || t.Spot.Y != spot.Y) continue;
                if (hadTarget) t.Spot = oldSpot;
                else plan.Traces.RemoveAt(i);
            }
            // 예전 숨은 자리가 비면 바람 소리 덤불로 남긴다(덤불 수가 그대로여야 서식지 모양이 같다).
            if (hadTarget && (oldSpot.X != spot.X || oldSpot.Y != spot.Y) && !HasTraceAt(plan, oldSpot))
                plan.Traces.Add(new FaintTrace { Spot = oldSpot, SpeciesId = null });
            // 예전 숨은 라비가 바뀌면 그 라비는 흔적에서도 빠진다(지금은 다른 라비가 숨어 있다).
            plan.TargetId = pick.Id;
            plan.TargetSpot = spot;
            // 처음 달래 보는 동안 사나운 라비가 끼어들지 않게 한다.
            plan.FierceId = null;
            plan.FierceAt = -1;
        }

        /// <summary>
        /// 고를 라비: 지금 숨은 라비가 조건에 맞으면 그대로. 아니면 이 서식지의 흔한 라비 중 가진 악기를 좋아하는 라비,
        /// 지금 시간·날씨에 맞는 라비를 먼저, 그다음 달래기 쉬운(CalmNeed 작은) 라비. 같으면 Id 순(같은 결과).
        /// </summary>
        public static MonsterSpec PickSpecies(string currentId, HabitatId habitat, VisitContext ctx, ICollection<Instrument> owned)
        {
            if (currentId != null)
            {
                var cur = MonsterCatalog.Get(currentId);
                if (cur != null && Suitable(cur, habitat, owned)) return cur;
            }
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            MonsterSpec best = null;
            bool bestReady = false;
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!Suitable(s, habitat, owned)) continue;
                var why = EncounterRules.Eligibility(s, habitat, ctx);
                bool ready = why != null && why.Count == 0;
                if (best == null || (ready && !bestReady) || (ready == bestReady && s.CalmNeed < best.CalmNeed))
                {
                    best = s;
                    bestReady = ready;
                }
            }
            return best;
        }

        internal static bool Suitable(MonsterSpec s, HabitatId habitat, ICollection<Instrument> owned)
        {
            if (s.IsFierce || s.IsRare || s.IsLegend) return false;
            if (s.RequiredCompanionId != null || s.RequiredArea != RanchArea.None) return false;
            if (System.Array.IndexOf(s.Habitats, habitat) < 0) return false;
            return owned != null && owned.Contains(s.LikedInstrument);
        }

        /// <summary>입구에서 가장 가까운 숨는 자리(MinDistanceFromEntrance 이상). 좋아하는 자리 종류가 있으면 그중에서.</summary>
        public static GridPoint NearSpot(HabitatSpec habitat, SpotKind want)
        {
            return NearSpot(habitat, want, habitat.Entrance);
        }

        /// <summary>도착한 칸(from)에서 가장 가까운 숨는 자리. 뒤 구역에서 돌아오거나 샛길로 오면 입구가 아닌 곳에 선다(MeetingRules).</summary>
        public static GridPoint NearSpot(HabitatSpec habitat, SpotKind want, GridPoint from)
        {
            int best = -1, bestDist = int.MaxValue;
            bool bestKind = false;
            for (int i = 0; i < habitat.Spots.Length; i++)
            {
                var p = habitat.Spots[i];
                int d = System.Math.Abs(p.X - from.X) + System.Math.Abs(p.Y - from.Y);
                // 너무 가까운 자리는 멀리 있는 것처럼 친다(다른 자리가 없을 때만 고르게).
                int score = d < MinDistanceFromEntrance ? 1000 + d : d;
                bool kind = habitat.SpotKinds != null && habitat.KindOf(i) == want;
                // 좋아하는 종류가 입구 근처(가장 가까운 자리 + 6칸 안)에 있으면 그쪽을 먼저 쓴다.
                if (best < 0 || Better(score, kind, bestDist, bestKind))
                {
                    best = i;
                    bestDist = score;
                    bestKind = kind;
                }
            }
            return habitat.Spots[best];
        }

        private const int KindBonus = 6;

        private static bool Better(int score, bool kind, int bestScore, bool bestKind)
        {
            int a = score - (kind ? KindBonus : 0);
            int b = bestScore - (bestKind ? KindBonus : 0);
            return a < b;
        }

        private static bool HasTraceAt(VisitPlan plan, GridPoint p)
        {
            foreach (var t in plan.Traces) if (t.Spot.X == p.X && t.Spot.Y == p.Y) return true;
            return false;
        }
    }
}
