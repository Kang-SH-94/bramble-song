// 역할: 게임에 들어간 진짜 목장 일 규칙(RanchWorkRules·WorkAptitudeRules, PR 463)으로 목장 일을 돌리는 어댑터.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). --ranchwork real로 켠다.
// 진짜 규칙: 처음 작업대(제재대·먹이밭), 작업대 짓기 값, 적성 ★, 노래 기운(테이밍 4·부르기 4·저녁 연주 2·공연 3~6, 상한 30),
//   아침 먹이(배고프면 그날 쉼), 일 점수(★×4, 4점에 한 번), 나르기 없으면 옆에 5개까지.
// 부품을 받는 건물·악기 값은 게임 규칙(BuildCost.Parts)을 그대로 쓴다.
using System;
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;

sealed class RealRanchWork : RanchWorkModel
{
    SaveData save;
    public override string Title { get { return "진짜 목장 일 규칙 + 부품 값(PR 473)"; } }

    // 짓는 차례: 엮기대 → 나르기 자리 → 돌 작업대 → 노래 자리 → 물레 → 조율대.
    static readonly StationKind[] BuildOrder = { StationKind.Weaver, StationKind.CarryPost, StationKind.StoneBench, StationKind.SongPerch, StationKind.Spinner, StationKind.Tuner };

    public override void Reset() { base.Reset(); save = null; }

    void Gain(SaveData s, int amount)
    {
        save = s;
        int got = RanchWorkRules.GainEnergy(s, amount);
        if (s.LevelOf(BuildingId.Ranch) > 0) EnergyWasted += amount - got;
    }

    // 부른 라비만 테이밍하므로 부르기 기운도 여기서 같이 준다.
    public override void OnTame(SaveData s) { Gain(s, RanchWorkRules.EnergyFromTame + (CallRules.Enabled ? RanchWorkRules.EnergyFromCall : 0)); }
    public override void OnBushes(SaveData s, int bushes) { if (!CallRules.Enabled) Gain(s, RanchWorkRules.EnergyFromBush * bushes); }
    public override void OnConcert(SaveData s) { Gain(s, RanchWorkRules.ConcertEnergy(0.6f)); }

    protected override bool HasBench(int part)
    {
        if (save == null) return false;
        var k = part == 0 ? StationKind.Saw : part == 1 ? StationKind.Weaver : part == 2 ? StationKind.StoneBench : StationKind.Garden;
        return RanchWorkRules.StationOf(save, k) != null;
    }

    // 부품 값은 이제 게임 규칙(BuildCost.Parts, PR 473)에 들어 있어 임시 비율로 바꾸지 않는다.
    public override BuildCost AdjustCost(BuildCost c, int level) { return c; }

    public override bool CanPayParts(BuildCost c)
    {
        if (c == null || c.Parts == null || save == null) return true;
        foreach (var p in c.Parts) if (RanchWorkRules.PartCount(save, p.Kind) < p.Amount) return false;
        return true;
    }

    public override string PartsNeedText(BuildCost c)
    {
        if (c == null || c.Parts == null || save == null) return "";
        string[] n = { "판", "줄", "공명돌", "먹이", "실", "맞춘 결정" };
        return string.Join(" ", c.Parts.Select(p => n[(int)p.Kind] + RanchWorkRules.PartCount(save, p.Kind) + "/" + p.Amount));
    }

    public override void PayParts(BuildCost c)
    {
        if (c == null || c.Parts == null || save == null) return;
        foreach (var p in c.Parts)
        {
            RanchWorkRules.AddPart(save, p.Kind, -p.Amount);
            if ((int)p.Kind < Used.Length) Used[(int)p.Kind] += p.Amount;
        }
    }

    public override void Morning(SaveData s, Random rng)
    {
        save = s;
        RanchWorkRules.EnsureStarters(s);
        // 차례대로만 짓는다: 앞 작업대(엮개)를 못 지은 날 뒤 작업대(나르기 기둥)가 목장 1단계 마지막 자리(3곳)를 먼저 채우면
        // 엮개를 영영 못 지어 갈대 줄이 0이 됐다(12-21 결과). 사람도 필요한 작업대부터 짓는다고 본다.
        foreach (var k in BuildOrder)
        {
            if (RanchWorkRules.StationOf(s, k) != null) continue;
            var br = RanchWorkRules.Build(s, k);
            if (br == RanchWorkRules.BuildResult.CantAfford) break;
        }
        AssignBest(s);
        RanchWorkRules.MorningFeed(s);
        HungryRests += s.RanchHungryIds.Count;
        Work(s);
    }

    public override void Night(SaveData s, DayLog log, int[] matIn, int[] matOut)
    {
        save = s;
        if (s.LevelOf(BuildingId.Ranch) <= 0) return;
        if (s.Ranch.Count > 0) Gain(s, RanchWorkRules.EnergyFromSerenade);
        Work(s);
    }

    public static readonly Dictionary<string,int> NoRawBy = new Dictionary<string,int>();
    public static readonly Dictionary<string,int> NoWorkerBy = new Dictionary<string,int>();
    void Work(SaveData s)
    {
        var mats = s.Materials.ToArray();
        var before = Enumerable.Range(0, 6).Select(i => RanchWorkRules.PartCount(s, (RanchPart)i)).ToArray();
        RanchWorkRules.Run(s);
        RanchWorkRules.Collect(s);
        for (int i = 0; i < 4; i++) Made[i] += Math.Max(0, RanchWorkRules.PartCount(s, (RanchPart)i) - before[i]);
        foreach (var st in s.RanchStations ?? new List<RanchStation>())
        {
            var r = RanchWorkRules.RecipeOf((StationKind)st.Kind);
            if (r == null || !r.Makes) continue;
            BenchNights++;
            switch (RanchWorkRules.StateOf(s, st))
            {
                case RanchWorkRules.StationState.Empty: IdleNoWorker++; NoWorkerBy[((StationKind)st.Kind).ToString()] = NoWorkerBy.GetValueOrDefault(((StationKind)st.Kind).ToString()) + 1; break;
                case RanchWorkRules.StationState.NoInput: IdleNoRaw++; NoRawBy[((StationKind)st.Kind).ToString()] = NoRawBy.GetValueOrDefault(((StationKind)st.Kind).ToString()) + 1; break;
                case RanchWorkRules.StationState.Working: if (s.SongEnergy <= 0) IdleNoEnergy++; break;
            }
        }
        Energy = s.SongEnergy;
    }

    /// <summary>작업대마다 ★가 가장 높은 라비를 맡긴다(동료는 못 맡음). 먹이밭은 누구나 ★1로 일하니(RanchWorkRules.StarsFor) 다른 작업대를 먼저 채우고 남은 라비로 채운다.</summary>
    static void AssignBest(SaveData s)
    {
        if (s.RanchStations == null) return;
        RanchWorkRules.DropMissingWorkers(s);
        var order = s.RanchStations.OrderBy(st => st.Kind == (int)StationKind.Garden ? 1 : 0).ToList();
        foreach (var st in order) st.WorkerId = 0;
        var used = new HashSet<int>();
        foreach (var st in order)
        {
            var r = RanchWorkRules.RecipeOf((StationKind)st.Kind);
            MonsterInstance best = null; int bestStars = 0;
            foreach (var m in s.Ranch)
            {
                if (used.Contains(m.Id) || s.CompanionIds.Contains(m.Id)) continue;
                int stars = RanchWorkRules.StarsFor(m.SpeciesId, (StationKind)st.Kind);
                if (stars > bestStars) { best = m; bestStars = stars; }
            }
            if (best != null && RanchWorkRules.Assign(s, st, best.Id)) used.Add(best.Id);
        }
    }
}
