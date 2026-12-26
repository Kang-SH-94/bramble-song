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
        /// <summary>전설 괴물: 다른 괴물을 모두 길들여야 나온다.</summary>
        NeedsAllFriends = 5,
        /// <summary>드문 라비는 서식지 깊은 구역에서만 나온다.</summary>
        TooShallow = 6,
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
        /// <summary>숨은 라비는 정했는데 자리를 아직 안 정했다(MeetingRules가 빈 구역을 채우는 동안만 켜진다).</summary>
        internal bool TargetSpotPending;
        public List<FaintTrace> Traces = new List<FaintTrace>();
        /// <summary>사나운 괴물이 들어온 뒤 몇 초에 나타나는지. 안 나오면 -1.</summary>
        public double FierceAt = -1;
        public string FierceId;
        /// <summary>마중 자리로 초대한 라비(WelcomeRules). 지금 와 있지 않으면 null. 우연히 숨은 라비(TargetId)와 따로다.</summary>
        public string GuestId;
        /// <summary>초대한 라비의 덤불 칸. HasGuestSpot이 켜졌을 때만 쓴다(와 있지 않아도 자리는 있다).</summary>
        public GridPoint GuestSpot;
        public bool HasGuestSpot;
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
        /// <summary>도감에서 길들인 종. 전설 괴물이 나올지 정할 때만 쓴다.</summary>
        public ICollection<string> CaughtSpecies = new List<string>();
        /// <summary>지금 구역 번호(0~2). -1이면 구역을 따지지 않는다(지도 미리 보기, 구역을 끈 옛 한 판).</summary>
        public int Zone = -1;
        /// <summary>목동 레벨. 첫 서식지는 낮은 레벨에서 사나운 라비가 안 나온다(FierceGateRules). 기본값은 최대라 따지지 않는다.</summary>
        public int ShepherdLevel = ShepherdLevelRules.MaxLevel;
        /// <summary>시험용(F11): 보통 구역에 들어가면 시간·레벨·확률과 상관없이 별똥별이 떨어진다.</summary>
        public bool ForceMeteor;
        /// <summary>이 지역에서 흔적을 읽은 라비. 고를 때 무게가 TraceRestRules.TracedWeight배(사용자 요청).</summary>
        public ICollection<string> TracedSpecies = new List<string>();
        /// <summary>
        /// 튜토리얼 판에서 아직 돌의 노래를 못 배웠다(HabitatUnlockRules.StoneSongPending). 켜지면 첫 서식지 구역마다 노래하는 돌이 꼭 놓인다.
        /// 왜: 돌은 우연한 사건이라 다음에 왔을 때 안 나올 수 있었다. 샘가를 여는 조건(돌의 노래)을 다시 배울 길이 막혔다(사용자 테스트 12-20).
        /// </summary>
        public bool NeedStoneSong;
        /// <summary>오늘 밤 이 구역 언덕에서 나래가 노래한다(NaraeSongRules.SingsHere). 켜지면 우연한 사건 대신 나래가 나온다.</summary>
        public bool NaraeSings;
    }

    public static class EncounterRules
    {
        /// <summary>
        /// 덤불을 [E]로 살폈을 때 무슨 일이 생기는지. false면 안내 글·가까운 덤불 고르기에서 뺀다
        /// (이미 살핀 빈 덤불에 [E] 안내가 떠도 누르면 아무 일도 없던 버그).
        /// </summary>
        /// <param name="hasActiveTarget">아직 달래지 않은 숨은 괴물이 있다</param>
        /// <param name="hasTrace">흔적(단서)이 있다. 이번 방문에 한 번 읽으면 도감에 남으니 다시 띄우지 않는다</param>
        /// <param name="gatheredToday">오늘 이 자리의 재료를 이미 주웠다</param>
        /// <param name="examined">이번 방문에서 이미 살폈다</param>
        public static bool BushHasSomething(bool hasActiveTarget, bool hasTrace, bool gatheredToday, bool examined)
        {
            // 재료를 오늘 이미 주웠고 흔적도 이번에 읽었으면 더 얻을 것이 없다. 예전엔 흔적 덤불이면
            // 늘 true여서 다 뒤진 덤불에 "[E] 덤불 살피기"가 남았다(사용자 지적). 또 같은 날 다시 들렀을 때
            // 재료를 이미 준 빈 덤불도 "처음 살핌"이라는 이유만으로 안내가 떴는데, 얻을 것이 없으니 뺀다.
            if (hasActiveTarget) return true;
            if (!gatheredToday) return true;
            return hasTrace && !examined;
        }

        /// <summary>
        /// 연주한 토막에 덤불이 답하는지(흔들림·재료·흔적 글). 처음 살필 때나 오늘 재료가 남았을 때만.
        /// 흔적은 한 번 읽으면 도감에 남으므로 토막마다 다시 답하지 않는다.
        /// </summary>
        public static bool BushAnswersPhrase(bool examined, bool gatheredToday)
        {
            return !examined || !gatheredToday;
        }

        /// <summary>
        /// 서식지에 사는 괴물인지, 지금 나올 수 있는지. 서식지에 안 살면 null,
        /// 나올 수 있으면 빈 목록, 못 나오면 이유 목록.
        /// </summary>
        public static List<AbsenceReason> Eligibility(MonsterSpec s, HabitatId habitat, VisitContext ctx)
        {
            // 흔적 우두머리는 흔적 길 끝(TrailBossRules.SpeciesFor)에서만 나온다: 덤불·흔적·사건 후보에서 뺀다.
            if (s.IsFierce || s.IsTrailBoss || System.Array.IndexOf(s.Habitats, habitat) < 0) return null;
            // 목동 레벨이 그 등급이 나올 레벨(RegionPlan.AppearLevel)보다 낮으면 아예 숨긴다(흔적도 안 남김).
            // 이른 지역에서 높은 등급 라비를 먼저 만나 테이밍 못 하고 헛걸음하지 않게(사용자 결정 12-18).
            if (!LevelAllows(s, habitat, ctx.ShepherdLevel)) return null;
            var why = new List<AbsenceReason>();
            if (s.Times.Length > 0 && System.Array.IndexOf(s.Times, ctx.Time) < 0) why.Add(AbsenceReason.WrongTime);
            if (s.Weathers.Length > 0 && System.Array.IndexOf(s.Weathers, ctx.Weather) < 0) why.Add(AbsenceReason.WrongWeather);
            if (s.RequiredCompanionId != null && !ctx.CompanionSpecies.Contains(s.RequiredCompanionId)) why.Add(AbsenceReason.NeedsCompanion);
            if (s.RequiredArea != RanchArea.None && !ctx.RanchAreas.Contains(s.RequiredArea)) why.Add(AbsenceReason.NeedsRanchArea);
            if (ctx.FledToday.Contains(FledKey(habitat, s.Id))) why.Add(AbsenceReason.FledToday);
            if (s.IsLegend && !AllFriendsCaught(ctx.CaughtSpecies)) why.Add(AbsenceReason.NeedsAllFriends);
            if (ctx.Zone >= 0 && ctx.Zone < MinZoneOf(s)) why.Add(AbsenceReason.TooShallow);
            return why;
        }

        /// <summary>기능 스위치: 끄면 레벨과 상관없이 모든 등급이 나온다(예전 동작).</summary>
        public static readonly bool LevelGateEnabled = true;

        /// <summary>이 라비가 지금 목동 레벨에서 이 서식지에 나올 수 있는지. 등급이 나올 레벨 = max(지역 열림, 등급 추천 레벨).</summary>
        public static bool LevelAllows(MonsterSpec s, HabitatId habitat, int shepherdLevel)
        {
            if (!LevelGateEnabled) return true;
            return shepherdLevel >= RegionPlan.AppearLevel((int)habitat, s.Grade);
        }

        /// <summary>전설이 아닌 모든 괴물(사나운 괴물 포함)을 길들였는지. 전설 괴물이 나오는 조건.</summary>
        public static bool AllFriendsCaught(ICollection<string> caught)
        {
            foreach (var s in MonsterCatalog.All.Values)
                // 우두머리(흔적 길 운)와 별빛 숲 라비(별똥별 밤에만 가는 숲)는 전설 조건에 넣지 않는다.
                if (!s.IsLegend && !s.IsTrailBoss && !s.GroveOnly && !caught.Contains(s.Id)) return false;
            return true;
        }

        /// <summary>함께 간 동료 중 이 능력을 가진 종이 있는지.</summary>
        public static bool PartyHas(ICollection<string> party, CompanionAbility ability)
        {
            foreach (var id in party)
            {
                var spec = MonsterCatalog.Get(id);
                if (spec != null && spec.Ability == ability) return true;
            }
            return false;
        }

        /// <summary>깊이: 드문 라비는 2구역부터, 전설 라비는 3구역에서만 나온다(깊이 들어갈 이유).</summary>
        public static int MinZoneOf(MonsterSpec s)
        {
            if (s.IsLegend) return 2;
            return s.IsRare ? 1 : 0;
        }

        /// <summary>구역이 깊을수록 조건이 맞은 드문 라비가 먼저 뽑힐 확률이 오른다.</summary>
        public const double RareChancePerZone = 0.15;

        /// <summary>늪불 정령(Ward)이 함께 있으면 사나운 괴물이 나올 확률이 절반.</summary>
        public const double WardFierceMultiplier = 0.5;

        public static string FledKey(HabitatId habitat, string speciesId)
        {
            return habitat + ":" + speciesId;
        }

        /// <summary>
        /// 씨앗 섞기(murmur3 마무리). 날짜만 다른 씨앗은 서로 가까워서 첫 난수가 비슷하게 나왔다
        /// (맑은 아침 샘가에서 늘 Id 순 첫 괴물만 골라져 이끼양이 3주 내내 안 나온 문제).
        /// </summary>
        public static int Mix(int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h ^= h >> 16;
                h *= 0x85EBCA6B;
                h ^= h >> 13;
                h *= 0xC2B2AE35;
                h ^= h >> 16;
                return (int)h;
            }
        }

        public static int Seed(int day, TimeSlot time, HabitatId habitat)
        {
            return unchecked(day * 977 + (int)time * 131 + (int)habitat * 7 + 1);
        }

        public static VisitPlan Plan(HabitatSpec habitat, VisitContext ctx)
        {
            // 구역마다 숨는 라비·흔적이 달라지게 구역 번호를 섞는다(1구역은 예전과 같은 씨앗).
            var rng = new SeededRandom(Mix(Seed(ctx.Day, ctx.Time, habitat.Id) + habitat.Zone * 7393));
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
                // 드문 괴물을 앞에 두고, 드문 괴물이 있으면 RareFirstChance만큼 그 괴물. 나머지는 무작위로 고르되
                // 아직 못 길들인 괴물을 두 배로 뽑는다(모으는 재미: 새 괴물을 만날 기회가 더 많다).
                // 예전에는 드문 괴물이 없어도 절반을 맨 앞(Id 순 첫 괴물)으로 골라, 한 서식지에 괴물이 많아지자
                // Id가 뒤인 괴물(toad 등)이 3주 내내 안 나왔다.
                ready.Sort((a, b) => (b.IsRare ? 1 : 0).CompareTo(a.IsRare ? 1 : 0));
                MonsterSpec pick;
                double rareChance = RareFirstChance + RareChancePerZone * System.Math.Max(0, ctx.Zone);
                if (ready[0].IsRare && rng.NextDouble() < rareChance) pick = ready[0];
                else pick = WeightedPick(ready, ctx.CaughtSpecies, ctx.TracedSpecies, rng);
                plan.TargetId = pick.Id;
                // 그 종이 좋아하는 숨는 곳(물가·나뭇가지·바위 틈)이 구역에 있으면 그중에서 고른다. 난수는 한 번만 쓴다(뒤 결과가 예전과 같게).
                plan.TargetSpot = TakePreferred(spots, habitat, ZoneRules.PreferredSpot(pick.Id), rng);
            }
            foreach (var f in faint)
            {
                if (spots.Count == 0) break;
                plan.Traces.Add(new FaintTrace { Spot = Take(spots, rng), SpeciesId = f.Key.Id, Reason = f.Value });
            }
            foreach (var p in spots) plan.Traces.Add(new FaintTrace { Spot = p, SpeciesId = null });

            double danger = habitat.Danger(ctx.Time);
            if (PartyHas(ctx.CompanionSpecies, CompanionAbility.Ward)) danger *= WardFierceMultiplier;
            // 난수는 그대로 한 번 뽑는다(같은 씨앗이면 뒤 결과가 레벨과 상관없이 같게).
            if (!FierceGateRules.Allows(habitat.Id, ctx.ShepherdLevel)) danger = 0;
            if (rng.NextDouble() < danger)
            {
                plan.FierceAt = 6 + rng.NextDouble() * 8;
                plan.FierceId = habitat.FierceIds[(int)(rng.NextDouble() * habitat.FierceIds.Length)];
            }
            return plan;
        }

        /// <summary>못 길들인 라비 2, 길들인 라비 1. 이 지역에서 흔적을 읽은 라비는 그 배수(지금 시간대에 나올 수 있을 때만 ready에 든다).</summary>
        public static int PickWeight(MonsterSpec s, ICollection<string> caught, ICollection<string> traced)
        {
            int w = caught != null && caught.Contains(s.Id) ? 1 : 2;
            if (traced != null && traced.Contains(s.Id)) w *= TraceRestRules.TracedWeight;
            return w;
        }

        /// <summary>조건이 맞은 드문 괴물이 먼저 뽑힐 확률. 0.5였는데 서식지에 괴물이 많아지자 드문 괴물이 방문을 독차지했다.</summary>
        public const double RareFirstChance = 0.35;

        /// <summary>못 길들인 괴물 2, 길들인 괴물 1의 무게로 하나 고른다.</summary>
        private static MonsterSpec WeightedPick(List<MonsterSpec> ready, ICollection<string> caught, ICollection<string> traced, SeededRandom rng)
        {
            int total = 0;
            foreach (var s in ready) total += PickWeight(s, caught, traced);
            double roll = rng.NextDouble() * total;
            foreach (var s in ready)
            {
                roll -= PickWeight(s, caught, traced);
                if (roll < 0) return s;
            }
            return ready[ready.Count - 1];
        }

        private static GridPoint TakePreferred(List<GridPoint> spots, HabitatSpec habitat, SpotKind want, SeededRandom rng)
        {
            if (habitat.SpotKinds == null || want == SpotKind.Bush) return Take(spots, rng);
            var good = new List<int>();
            for (int i = 0; i < spots.Count; i++)
                if (habitat.KindOf(IndexOf(habitat.Spots, spots[i])) == want) good.Add(i);
            if (good.Count == 0) return Take(spots, rng);
            int k = good[(int)(rng.NextDouble() * good.Count)];
            var p = spots[k];
            spots.RemoveAt(k);
            return p;
        }

        private static int IndexOf(GridPoint[] all, GridPoint p)
        {
            for (int i = 0; i < all.Length; i++) if (all[i].X == p.X && all[i].Y == p.Y) return i;
            return -1;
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
