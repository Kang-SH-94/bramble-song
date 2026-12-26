// 역할: 서식지에 갔는데 라비를 하나도 못 만나는 일이 드물게, 숨은 라비 계획을 도와준다(빈 시간대 채우기 · 새 서식지 첫 만남 · 못 만난 다음 구역).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController.Begin이 EncounterRules.Plan·FirstLabiRules 바로 뒤에 부른다. 가상 플레이(tools/PlaySim)도 같은 함수를 쓴다.
// 왜: 샘가는 저녁·밤 내내(12가지 시간·날씨 중 7가지) 나올 라비가 0종이라 처음 가서 2구역까지 돌아도 하나도 못 봤고,
//     빈터는 늘 한 마리가 있어도 입구에서 40칸 넘게 떨어져 지나치기 쉬웠다(사용자 지적 12-26, 플레이 일지 19:22).
// 드문 라비(★4 이상)와 사나운 라비는 여기서 절대 더 나오지 않는다: 귀한 라비는 제때를 맞춰 찾아야 한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>이번 구역에서 도와준 것(여럿이 함께 켜질 수 있다).</summary>
    [Flags]
    public enum MeetingHelp
    {
        None = 0,
        /// <summary>지금 시간·날씨에 나올 라비가 없어, 제때가 아닌 흔한 라비가 대신 나왔다.</summary>
        Filled = 1,
        /// <summary>이 서식지에서 아직 아무도 못 만나, 새 라비가 마중 나왔다.</summary>
        Newcomer = 2,
        /// <summary>도착한 자리에서 가까운 덤불로 옮기고 자리를 가리켜 준다.</summary>
        Nearby = 4,
    }

    public static class MeetingRules
    {
        /// <summary>기능 스위치. 끄면 예전처럼 빈 시간대에는 아무도 안 나온다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>이만큼 이어서 라비를 못 만났으면 다음 구역에서 도와준다. 1 = 한 구역 헛걸음하면 바로 다음 구역.</summary>
        public const int HelpAfterMisses = 1;

        /// <summary>제때가 아닌 라비로 먼저 고르는 등급. ★3은 이보다 쉬운 라비가 없을 때만 나와 제 시간대에 찾을 까닭이 남는다.</summary>
        public const int EasyGrade = 2;

        /// <summary>대신 나올 수 있는 가장 높은 등급.</summary>
        public const int MaxGrade = 3;

        /// <summary>
        /// 이 서식지에 사는 라비를 아직 하나도 못 만났는지. 지역 기억(만난 라비)에 없고, 이 서식지에만 사는 라비를 길들인 적도 없으면 true.
        /// 가 본 적이 있는 저장도 못 만났으면 도와준다(이미 샘가를 헛걸음한 저장).
        /// </summary>
        public static bool IsNewcomer(SaveData save, HabitatId habitat)
        {
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.IsFierce || Array.IndexOf(s.Habitats, habitat) < 0) continue;
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                    if (ZoneMemoryRules.HasMet(save, habitat, z, s.Id)) return false;
                if (s.Habitats.Length > 1) continue; // 다른 서식지에서 길들였을 수 있다(불나방은 빈터와 늪 둘 다)
                foreach (var d in save.Dex) if (d.Caught && d.SpeciesId == s.Id) return false;
            }
            return true;
        }

        /// <summary>구역에 들어왔다. 지난 구역까지 이어서 못 만난 수를 돌려주고 하나 올린다(만나면 Met이 0으로 되돌린다).</summary>
        public static int Enter(SaveData save)
        {
            int before = save.LabiMissStreak;
            // 오래 못 만나도 숫자가 끝없이 커질 까닭이 없다.
            if (before < 99) save.LabiMissStreak = before + 1;
            return before;
        }

        /// <summary>라비가 모습을 드러냈다: 헛걸음 세기를 처음으로.</summary>
        public static void Met(SaveData save)
        {
            save.LabiMissStreak = 0;
        }

        /// <summary>계획을 고치고 무엇을 도왔는지 돌려준다.</summary>
        /// <param name="owned">가진 악기. 부를 수 있는 라비만 대신 나온다.</param>
        /// <param name="newcomer">IsNewcomer 결과</param>
        /// <param name="misses">Enter 결과(이어서 못 만난 구역 수)</param>
        /// <param name="from">목동이 도착한 칸. 가까운 덤불을 이 칸에서 잰다.</param>
        public static MeetingHelp Apply(VisitPlan plan, HabitatSpec habitat, VisitContext ctx, ICollection<Instrument> owned, bool newcomer, int misses, GridPoint from)
        {
            if (!Enabled || owned == null) return MeetingHelp.None;
            // 난수는 이 구역·시간대마다 따로 만든다: EncounterRules의 난수를 더 쓰면 다른 결과까지 바뀐다.
            var rng = new SeededRandom(EncounterRules.Mix(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 31 + habitat.Zone * 7393 + 5));
            var help = MeetingHelp.None;
            var now = plan.TargetId != null ? MonsterCatalog.Get(plan.TargetId) : null;
            bool stuck = misses >= HelpAfterMisses;

            if (newcomer && !(now != null && IsNew(now, ctx) && Callable(now, habitat.Id, owned)))
            {
                var pick = Pick(habitat, ctx, owned, true, rng);
                if (pick != null)
                {
                    if (!IsReady(pick, habitat.Id, ctx)) help |= MeetingHelp.Filled;
                    SetTarget(plan, pick.Id);
                    now = pick;
                }
            }
            else if (now == null || (stuck && !now.IsRare && !owned.Contains(now.LikedInstrument)))
            {
                // 없는 악기를 좋아하는 라비는 한 번은 그대로 둔다(다음 악기를 만들 까닭). 이어서 헛걸음일 때만 바꾼다.
                var pick = Pick(habitat, ctx, owned, false, rng);
                if (pick != null)
                {
                    if (!IsReady(pick, habitat.Id, ctx)) help |= MeetingHelp.Filled;
                    SetTarget(plan, pick.Id);
                    now = pick;
                }
            }
            if (now == null) return MeetingHelp.None;

            bool callable = owned.Contains(now.LikedInstrument);
            if (newcomer && callable)
            {
                help |= MeetingHelp.Newcomer;
                // 새 서식지에서 처음 만나는 동안 사나운 라비가 끼어들지 않게 한다(FirstLabiRules와 같은 까닭).
                plan.FierceId = null;
                plan.FierceAt = -1;
            }
            // 드문 라비의 자리는 가리켜 주지 않는다: 찾아내는 것이 그 라비의 재미다.
            if (callable && !now.IsRare && (newcomer || stuck))
            {
                help |= MeetingHelp.Nearby;
                MoveTarget(plan, FirstLabiRules.NearSpot(habitat, ZoneRules.PreferredSpot(now.Id), from));
            }
            else if (plan.TargetSpotPending)
            {
                MoveTarget(plan, AnySpot(habitat, ZoneRules.PreferredSpot(now.Id), rng));
            }
            return help;
        }

        /// <summary>
        /// 대신 나올 라비: 이 서식지에 살고, 지금 목동 레벨과 악기로 부를 수 있는 흔한 라비. 시간·날씨는 따지지 않는다.
        /// 새 서식지 첫 만남이면 아직 못 길들인 라비 가운데 지금이 제때인 라비 먼저. 그 밖에는 제때인 라비, 쉬운 등급, 못 길들인 라비(두 배) 차례.
        /// </summary>
        private static MonsterSpec Pick(HabitatSpec habitat, VisitContext ctx, ICollection<Instrument> owned, bool newcomer, SeededRandom rng)
        {
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(StringComparer.Ordinal); // Dictionary 순서에 기대지 않게(같은 씨앗이면 같은 결과)
            var pool = new List<MonsterSpec>();
            int bestRank = int.MaxValue;
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!Callable(s, habitat.Id, owned) || !EncounterRules.LevelAllows(s, habitat.Id, ctx.ShepherdLevel)) continue;
                // 오늘 놀라 달아난 라비는 다시 나오지 않는다는 약속("오늘 이 서식지에서는 다시 안 나와요")을 지킨다.
                if (ctx.FledToday.Contains(EncounterRules.FledKey(habitat.Id, id))) continue;
                int rank = (newcomer && !IsNew(s, ctx) ? 4 : 0) + (IsReady(s, habitat.Id, ctx) ? 0 : 2) + (s.Grade <= EasyGrade ? 0 : 1);
                if (rank > bestRank) continue;
                if (rank < bestRank) { pool.Clear(); bestRank = rank; }
                pool.Add(s);
            }
            if (pool.Count == 0) return null;
            int total = 0;
            foreach (var s in pool) total += EncounterRules.PickWeight(s, ctx.CaughtSpecies, ctx.TracedSpecies);
            double roll = rng.NextDouble() * total;
            foreach (var s in pool)
            {
                roll -= EncounterRules.PickWeight(s, ctx.CaughtSpecies, ctx.TracedSpecies);
                if (roll < 0) return s;
            }
            return pool[pool.Count - 1];
        }

        private static bool Callable(MonsterSpec s, HabitatId habitat, ICollection<Instrument> owned)
        {
            if (s.Grade > MaxGrade || s.IsTrailBoss) return false;
            return FirstLabiRules.Suitable(s, habitat, owned);
        }

        private static bool IsNew(MonsterSpec s, VisitContext ctx)
        {
            return ctx.CaughtSpecies == null || !ctx.CaughtSpecies.Contains(s.Id);
        }

        private static bool IsReady(MonsterSpec s, HabitatId habitat, VisitContext ctx)
        {
            var why = EncounterRules.Eligibility(s, habitat, ctx);
            return why != null && why.Count == 0;
        }

        private static void SetTarget(VisitPlan plan, string id)
        {
            if (plan.TargetId == null) plan.TargetSpotPending = true;
            plan.TargetId = id;
            // 여기 숨은 라비가 다른 덤불에서 "낮에 다시 와요"라고 말하지 않게 그 흔적은 빈 덤불로 바꾼다.
            foreach (var t in plan.Traces)
                if (t.SpeciesId == id) t.SpeciesId = null;
        }

        /// <summary>숨은 라비를 옮긴다. 덤불마다 라비나 흔적이 정확히 하나씩 남게, 그 자리 흔적은 비는 자리로 간다.</summary>
        private static void MoveTarget(VisitPlan plan, GridPoint spot)
        {
            bool pending = plan.TargetSpotPending;
            var old = plan.TargetSpot;
            plan.TargetSpot = spot;
            plan.TargetSpotPending = false;
            if (!pending && old.X == spot.X && old.Y == spot.Y) return;
            FaintTrace here = null, empty = null;
            foreach (var t in plan.Traces)
            {
                if (t.Spot.X == spot.X && t.Spot.Y == spot.Y) here = t;
                else if (t.SpeciesId == null && empty == null) empty = t;
            }
            if (here == null) return;
            if (!pending) { here.Spot = old; return; }
            // 빈 구역을 채울 때는 덤불이 하나 모자란다: 뜻 있는 흔적은 빈 덤불 자리로 옮겨 단서를 잃지 않는다.
            if (here.SpeciesId != null && empty != null)
            {
                here.Spot = empty.Spot;
                plan.Traces.Remove(empty);
            }
            else plan.Traces.Remove(here);
        }

        private static GridPoint AnySpot(HabitatSpec habitat, SpotKind want, SeededRandom rng)
        {
            var good = new List<int>();
            for (int i = 0; i < habitat.Spots.Length; i++) if (habitat.KindOf(i) == want) good.Add(i);
            if (good.Count == 0) return habitat.Spots[(int)(rng.NextDouble() * habitat.Spots.Length)];
            return habitat.Spots[good[(int)(rng.NextDouble() * good.Count)]];
        }
    }
}
