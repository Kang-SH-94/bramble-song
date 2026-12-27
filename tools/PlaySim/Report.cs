// 역할: 성향마다 여러 판을 돌려 진행 속도·헛날·같은 라비 반복·재료·멜·목장 일 결과를 표로 묶는다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Program이 부른다.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BrambleSong.Logic;

static class Report
{
    public static bool HarpAtWorkshop1, ReleaseWhenFull;
    public static double HarpPathCoinScale = 1;
    public static bool UseNews = true;
    /// <summary>못 만나는 일 줄이기(MeetingRules). --no-meeting으로 끄고 전후를 견준다.</summary>
    public static bool UseMeeting = true;
    /// <summary>마중 자리(WelcomeRules)를 쓴다. --no-welcome으로 끄고 견준다.</summary>
    public static bool UseWelcome = true;
    /// <summary>나들이 채비(OutingRules)를 쓴다. --no-outing으로 끄고 견준다.</summary>
    public static bool UseOuting = true;
    public static bool RealRanch = true; // 기본은 진짜 목장 일 규칙(부품 값이 게임에 들어가 목장 일 없이는 건물이 막힌다)
    public static void Run(StringBuilder sb, int days, int runs, int weight, bool ranchWork, bool tutorial, bool daily)
    {
        int tameable = MonsterCatalog.All.Values.Count(s => !s.IsTrailBoss && !s.GroveOnly && !s.IsLegend);
        sb.AppendLine("## 성향별 결과 (중앙값, 판 " + runs + "개)");
        sb.AppendLine();
        sb.AppendLine("지금 길들일 수 있는 라비(우두머리·별빛 숲·전설 뺌): " + tameable + "종. 시간은 친구 테스트(7일 49분)에 맞춘 어림이에요.");
        sb.AppendLine();
        foreach (var persona in Persona.All())
        {
            var sims = new List<Sim>();
            RealRanchWork.NoRawBy.Clear(); RealRanchWork.NoWorkerBy.Clear();
            for (int r = 0; r < runs; r++)
            {
                var cfg = new SimConfig { UntamedWeight = weight, DayOffset = r * 37, Tutorial = tutorial, RanchWork = ranchWork ? (RealRanch ? new RealRanchWork() : new RanchWorkModel()) : null, HarpAtWorkshop1 = HarpAtWorkshop1, HarpPathCoinScale = HarpPathCoinScale, ReleaseWhenFull = ReleaseWhenFull, UseNews = UseNews };
                var sim = new Sim(persona, cfg, 1000 + r);
                sim.Run(days);
                sims.Add(sim);
            }
            PersonaBlock(sb, persona, sims, days, ranchWork);
            if (RealRanch && ranchWork)
                sb.AppendLine("- 작업대별 쉼(40판 합): 원재료 없음 " + string.Join(", ", RealRanchWork.NoRawBy.Select(k => k.Key + " " + k.Value)) + " / 맡을 라비 없음 " + string.Join(", ", RealRanchWork.NoWorkerBy.Select(k => k.Key + " " + k.Value)));
            if (daily) Daily(sb, sims[0]);
        }
    }

    static void PersonaBlock(StringBuilder sb, Persona p, List<Sim> sims, int days, bool ranchWork)
    {
        sb.AppendLine("### " + p.Ko + " (" + p.Name + ")");
        sb.AppendLine();
        // 레벨에 닿은 날과 어림 시간.
        var lvRow = new List<string>();
        foreach (int lv in new[] { 2, 3, 4, 5, 7, 9 })
        {
            var ds = sims.Select(s => s.Days.FirstOrDefault(d => d.Level >= lv)).ToList();
            int reached = ds.Count(d => d != null);
            if (reached < sims.Count / 2) { lvRow.Add("Lv" + lv + " 못 감(" + reached + "/" + sims.Count + ")"); continue; }
            var dayVals = ds.Where(d => d != null).Select(d => d.Day).ToList();
            var minVals = sims.Select(s => MinutesUntil(s, lv)).Where(m => m >= 0).ToList();
            lvRow.Add("Lv" + lv + " " + Med(dayVals) + "일째(~" + (int)Math.Round(Med(minVals)) + "분)");
        }
        sb.AppendLine("- 레벨: " + string.Join(", ", lvRow));
        // 서식지 열림.
        var openRow = new List<string>();
        foreach (int n in new[] { 2, 3, 4 })
        {
            var ds = sims.Select(s => s.Days.FirstOrDefault(d => d.OpenCount >= n)).ToList();
            int reached = ds.Count(d => d != null);
            string name = n == 2 ? "샘가" : n == 3 ? "늪" : "동굴";
            openRow.Add(reached < sims.Count / 2 ? name + " 못 엶(" + reached + "/" + sims.Count + ")" : name + " " + Med(ds.Where(d => d != null).Select(d => d.Day).ToList()) + "일째");
        }
        sb.AppendLine("- 서식지 열림: " + string.Join(", ", openRow));
        // 레벨은 됐는데 다른 조건에 막힌 날.
        var blocked = sims.SelectMany(s => s.Days.Where(d => d.Blocked != null).Select(d => d.Blocked.Split('(')[0] + "(" + d.Blocked.Split('(')[1])).GroupBy(x => x).OrderByDescending(g => g.Count()).Take(3).ToList();
        if (blocked.Count > 0)
        {
            double perRun = sims.Average(s => s.Days.Count(d => d.Blocked != null));
            sb.AppendLine("- 레벨은 됐는데 조건에 막힌 날: 판마다 평균 " + perRun.ToString("0.0") + "일 — " + string.Join(", ", blocked.Select(g => g.Key + " " + g.Count() + "번")));
        }
        // 도감.
        // 처음 7일 하루 새 종 수(날마다 중앙값): 새 라비를 빨리 만나는지(사용자 12-21 "새 것을 빨리 경험").
        sb.AppendLine("- 처음 7일 하루 새 종: " + string.Join(" / ", Enumerable.Range(0, Math.Min(7, days)).Select(d => Med(sims.Select(s => s.Days[d].Species - (d > 0 ? s.Days[d - 1].Species : 0)).ToList()).ToString())) + (sims[0].NewsVisits > 0 || UseNews ? " (소식 보고 간 나들이 판마다 평균 " + sims.Average(x => x.NewsVisits).ToString("0.0") + "번)" : ""));
        sb.AppendLine("- 목장 가득: 결과 창 바꾸기 판마다 평균 " + sims.Average(x => x.SwapCount).ToString("0.0") + "번, 겹치는 라비가 없어 마을에서 직접 판 것 " + sims.Average(x => x.ManualSellCount).ToString("0.0") + "번");
        sb.AppendLine("- ★3+ 목장 산물 30일(받음/씀 중앙): 솜털 " + Med(sims.Select(x => x.MatIn[(int)CraftMaterial.Down]).ToList()) + "/" + Med(sims.Select(x => x.MatOut[(int)CraftMaterial.Down]).ToList()) + ", 비늘 " + Med(sims.Select(x => x.MatIn[(int)CraftMaterial.Scale]).ToList()) + "/" + Med(sims.Select(x => x.MatOut[(int)CraftMaterial.Scale]).ToList()) + ", 노래 결정 " + Med(sims.Select(x => x.MatIn[(int)CraftMaterial.SongCrystal]).ToList()) + "/" + Med(sims.Select(x => x.MatOut[(int)CraftMaterial.SongCrystal]).ToList()));
        sb.AppendLine("- 친구 종 수: " + string.Join(", ", new[] { 1, 3, 7, 14, days }.Where(d => d <= days).Distinct().Select(d => d + "일 " + Med(sims.Select(s => s.Days[d - 1].Species).ToList()))));
        // 같은 라비 반복과 헛걸음.
        int attempts = sims.Sum(s => s.Days.Sum(d => d.Attempts));
        int repeats = sims.Sum(s => s.Days.Sum(d => d.RepeatTames));
        int tames = sims.Sum(s => s.TameCount.Values.Sum());
        int visits = sims.Sum(s => s.Days.Sum(d => d.SlotsUsed));
        int empty = sims.Sum(s => s.Days.Sum(d => d.EmptyVisits));
        int knownOnly = sims.Sum(s => s.Days.Sum(d => d.KnownOnlyVisits));
        sb.AppendLine("- 테이밍 " + Pct(repeats, tames) + "가 이미 친구인 종(7일까지 " + Pct(sims.Sum(s => s.Days.Take(7).Sum(d => d.RepeatTames)), sims.Sum(s => s.Days.Take(7).Sum(d => d.RepeatTames + d.NewToday))) + ")");
        var topRepeat = sims.Select(s => s.TameCount.OrderByDescending(kv => kv.Value).First()).ToList();
        sb.AppendLine("- 가장 많이 다시 잡은 종(판마다): 중앙 " + Med(topRepeat.Select(kv => kv.Value).ToList()) + "번, 자주 나온 종 " + string.Join(", ", topRepeat.GroupBy(kv => kv.Key).OrderByDescending(g => g.Count()).Take(3).Select(g => g.Key + "(" + g.Count() + "판)")));
        var top7 = sims.Select(s => RepeatsUntil(s, 7)).ToList();
        sb.AppendLine("- 7일까지 한 종을 가장 많이 잡은 수: 중앙 " + Med(top7) + "번 (친구 테스트 9번)");
        sb.AppendLine("- 구역 방문 " + visits + "번 중 숨은 라비 없음 " + Pct(empty, visits) + ", 이미 친구인 종만 숨음 " + Pct(knownOnly, visits));
        foreach (int n in new[] { 7, days }.Where(d => d <= days).Distinct())
        {
            var part = sims.SelectMany(s => s.Days.Take(n)).ToList();
            int zones = part.Sum(d => d.ZoneVisits), met = part.Sum(d => d.Attempts);
            sb.AppendLine("- " + n + "일까지 라비를 못 만난 구역 " + Pct(zones - met, zones) + ", 하루 종일 못 만난 날 " + Pct(part.Count(d => d.ZoneVisits > 0 && d.Attempts == 0), part.Count(d => d.ZoneVisits > 0)));
        }
        sb.AppendLine("- 새 서식지에서 첫 라비를 만나기까지 들어간 구역: 평균 " + (sims.Sum(s => s.Days.Sum(d => d.FirstVisits)) / Math.Max(1.0, sims.Sum(s => s.Days.Sum(d => d.FirstMet)))).ToString("0.0") + "곳");
        // 부르기: 악기가 없어 못 부른 방문이 초반에 몰리면 덤불을 찾아도 할 일이 없다.
        foreach (int n in new[] { 3, 7, days }.Where(d => d <= days).Distinct())
        {
            var part = sims.SelectMany(s => s.Days.Take(n)).ToList();
            int calls = part.Sum(d => d.Calls), noInst = part.Sum(d => d.NoInstrument);
            sb.AppendLine("- " + n + "일까지 찾은 라비 " + (calls + noInst) + "마리 중 악기가 없어 못 부름 " + Pct(noInst, calls + noInst) + ", 부르다 달아남 " + Pct(part.Sum(d => d.CallFled), calls));
        }
        foreach (var q in new[] { "편지 끝", "나래 끝" })
        {
            var ds = sims.Select(s => s.Days.FirstOrDefault(d => d.Notes.Contains(q))?.Day ?? 0).Where(x => x > 0).ToList();
            sb.AppendLine("- " + q + ": " + ds.Count + "/" + sims.Count + "판, 중앙 " + Med(ds) + "일째");
        }
        var noNew = sims.Select(s => s.Days.Count(d => d.NoNewPossible && d.Species < Tameable())).ToList();
        var noNewDays = sims.SelectMany(s => s.Days.Where(d => d.NoNewPossible && d.Species < Tameable()).Select(d => d.Day)).GroupBy(d => d).OrderByDescending(g => g.Count()).Take(5).Select(g => g.Key + "일째(" + g.Count() + "판)");
        sb.AppendLine("- 갈 수 있는 어디에도 못 잡은 종이 안 나오는 날(헛날): 판마다 중앙 " + Med(noNew) + "일 — 자주: " + string.Join(", ", noNewDays));
        var zeroNewDays = sims.Select(s => s.Days.Take(14).Count(d => d.NewToday == 0 && d.Species < Tameable())).ToList();
        sb.AppendLine("- 14일 중 새 친구가 0인 날: 중앙 " + Med(zeroNewDays) + "일");
        // 재료와 멜.
        var mat7In = sims.Select(s => s.Days.Take(7).Sum(d => d.MatGained)).ToList();
        var mat7Out = sims.Select(s => s.Days.Take(7).Sum(d => d.MatSpent)).ToList();
        var stock7 = sims.Select(s => s.Days[Math.Min(6, s.Days.Count - 1)].MatStock).ToList();
        sb.AppendLine("- 재료 7일: 받음 " + Med(mat7In) + ", 씀 " + Med(mat7Out) + ", 남음 " + Med(stock7) + " (친구 테스트 285 받고 38 씀)");
        var matInAll = sims.Select(s => s.Days.Sum(d => d.MatGained)).ToList();
        var matOutAll = sims.Select(s => s.Days.Sum(d => d.MatSpent)).ToList();
        sb.AppendLine("- 재료 " + days + "일: 받음 " + Med(matInAll) + ", 씀 " + Med(matOutAll) + ", 남음 " + Med(sims.Select(s => s.Days.Last().MatStock).ToList()) + " — 남는 재료: " + Leftover(sims));
        sb.AppendLine("- 멜: 7일째 " + Med(sims.Select(s => s.Days[Math.Min(6, s.Days.Count - 1)].Coins).ToList()) + ", " + days + "일째 " + Med(sims.Select(s => s.Days.Last().Coins).ToList()) + ", 하루 벌이 중앙 " + Med(sims.SelectMany(s => s.Days.Take(7)).Select(d => d.CoinsGained).ToList()) + "(1~7일) / " + Med(sims.SelectMany(s => s.Days.Skip(7)).Select(d => d.CoinsGained).ToList()) + "(8일~)");
        var src = sims.SelectMany(x => x.CoinSources).GroupBy(kv => kv.Key).Select(g => (g.Key, g.Sum(kv => kv.Value))).OrderByDescending(t => t.Item2).ToList();
        int srcTotal = src.Sum(t => t.Item2);
        sb.AppendLine("- 멜 벌이 나눔: " + string.Join(", ", src.Select(t => t.Key + " " + Pct(t.Item2, srcTotal))));
        var sink = sims.SelectMany(x => x.CoinSinks).GroupBy(kv => kv.Key).Select(g => (g.Key, g.Sum(kv => kv.Value))).OrderByDescending(t => t.Item2).ToList();
        sb.AppendLine("- 멜 쓴 곳: " + string.Join(", ", sink.Select(t => t.Key + " " + Pct(t.Item2, sink.Sum(x => x.Item2)))));
        sb.AppendLine("- 테이밍 성공(진짜 판정으로 쳐 봄): " + string.Join(", ", Enumerable.Range(1, 6).Where(g => sims.Sum(x => x.TameTries[g]) > 0).Select(g => "★" + g + " " + Pct(sims.Sum(x => x.TameWins[g]), sims.Sum(x => x.TameTries[g])) + "(" + sims.Sum(x => x.TameTries[g]) + "번)")));
        sb.AppendLine("- 공연 등급(" + p.ConcertDifficulty + "): " + string.Join(", ", Enumerable.Range(0, 6).Select(r => (BandRank)r + " " + Pct(sims.Sum(x => x.ConcertRanks[r]), sims.Sum(x => x.ConcertRanks.Sum())))) + ", 판마다 " + sims.Average(x => x.ConcertRanks.Sum()).ToString("0.0") + "번");
        EarlyBlock(sb, sims);
        // 건물.
        sb.AppendLine("- 지은 날(중앙): " + Builds(sims));
        var blockers = sims.SelectMany(x => x.BuildBlockers()).GroupBy(x => x).OrderByDescending(g => g.Count()).Take(5).Select(g => g.Key + "(" + g.Count() + "판)");
        sb.AppendLine("- 판 끝에 못 지은 건물과 모자란 것: " + string.Join(", ", blockers));
        int full = sims.Sum(s => s.Days.Sum(d => d.RanchFullLost));
        if (full > 0) sb.AppendLine("- 목장이 가득해 못 데려간 테이밍: 판마다 평균 " + (full / (double)sims.Count).ToString("0.0") + "번 (첫 날 " + Med(sims.Select(s => s.Days.FirstOrDefault(d => d.RanchFullLost > 0)?.Day ?? 0).Where(x => x > 0).ToList()) + "일째)");
        if (UseWelcome)
            sb.AppendLine("- 나들이 채비: 판마다 쓴 횟수 간식·도시락·다리·줄사다리·울림돌 " + string.Join("·", Enumerable.Range(0, 5).Select(i => sims.Average(s => s.OutingUses[i]).ToString("0.0"))) + ", 끝에 남은 먹이 " + sims.Average(s => RanchWorkRules.PartCount(s.Save, RanchPart.LabiFood)).ToString("0"));
            sb.AppendLine("- 마중 자리: 판마다 차린 것 " + sims.Average(s => s.GuestPlaced).ToString("0.0") + "번, 초대한 라비를 만난 것 " + sims.Average(s => s.GuestMeets).ToString("0.0") + "번, 친구가 된 것 " + sims.Average(s => s.GuestFriends).ToString("0.0") + "번, 놓은 부품 판·줄·공명돌·먹이·실·결정 " + string.Join("·", Enumerable.Range(0, 6).Select(i => sims.Average(s => s.GuestParts[i]).ToString("0"))));
        sb.AppendLine("- 하루 걸린 시간 어림: " + Med(sims.SelectMany(s => s.Days).Select(d => d.Minutes).ToList()).ToString("0.0") + "분, " + days + "일 합 " + (int)Med(sims.Select(s => s.TotalMinutes).ToList()) + "분");
        if (ranchWork) RanchWorkLines(sb, sims);
        sb.AppendLine();
    }

    /// <summary>초반(새 게임 ~ "별보다 크게" 끝)만 잘라 본다: 이야기가 끝난 날의 시간·레벨·멜과, 날마다 저녁에 남은 멜·새 친구.</summary>
    static void EarlyBlock(StringBuilder sb, List<Sim> sims)
    {
        var ends = sims.Select(s => s.Days.FirstOrDefault(d => d.Notes.Contains("나래 끝"))).Where(d => d != null).ToList();
        var byDay = sims.Select(s => (s, end: s.Days.FirstOrDefault(d => d.Notes.Contains("나래 끝")))).Where(t => t.end != null).ToList();
        if (ends.Count > 0)
            sb.AppendLine("- 초반 끝(별보다 크게 끝): " + ends.Count + "/" + sims.Count + "판, 날 " + Spread(ends.Select(d => (double)d.Day)) + ", 분 " + Spread(byDay.Select(t => t.s.Days.Where(d => d.Day <= t.end.Day).Sum(d => d.Minutes))) + ", 레벨 " + Spread(ends.Select(d => (double)d.Level)) + ", 멜 " + Spread(ends.Select(d => (double)d.Coins)) + ", 친구 " + Spread(ends.Select(d => (double)d.Species)) + " (낮은 10% / 가운데 / 높은 10%)");
        int days = Math.Min(14, sims[0].Days.Count);
        sb.AppendLine("| 날 | " + string.Join(" | ", Enumerable.Range(1, days)) + " |");
        sb.AppendLine("|---|" + string.Concat(Enumerable.Repeat("---|", days)));
        Row(sb, "레벨", sims, days, d => d.Level);
        Row(sb, "번 멜", sims, days, d => d.CoinsGained);
        Row(sb, "쓴 멜", sims, days, d => d.CoinsSpent);
        Row(sb, "남은 멜", sims, days, d => d.Coins);
        Row(sb, "친구 종", sims, days, d => d.Species);
        Row(sb, "분", sims, days, d => d.Minutes);
        Mean(sb, "끝낸 의뢰(평균)", sims, days, d => d.RequestsDone);
        Mean(sb, "남은 의뢰: 아직 못 구하는 재료", sims, days, d => d.StuckNoSource);
        Mean(sb, "남은 의뢰: 재료 모자람", sims, days, d => d.StuckMaterial);
        Mean(sb, "남은 의뢰: 라비 데려오기", sims, days, d => d.StuckLabi);
        Mean(sb, "남은 의뢰: 먹이·기분", sims, days, d => d.StuckOther);
        Mean(sb, "목장이 차서 못 데려온 새 종", sims, days, d => d.RanchFullLostNew);
        sb.AppendLine("| 새 친구 없는 판 | " + string.Join(" | ", Enumerable.Range(0, days).Select(i => Pct(sims.Count(s => s.Days[i].NewToday == 0), sims.Count))) + " |");
        foreach (int d in new[] { 5, 8, 11 }.Where(x => x <= days))
            sb.AppendLine("| 목장2를 막은 것 " + d + "일째: " + string.Join(", ", sims.Where(s => s.Days[d - 1].Ranch2Missing != null).GroupBy(s => s.Days[d - 1].Ranch2Missing).OrderByDescending(g => g.Count()).Take(4).Select(g => (g.Key == "" ? "없음" : g.Key) + " " + Pct(g.Count(), sims.Count))) + " |");
        sb.AppendLine("| 아무것도 안 산 판 | " + string.Join(" | ", Enumerable.Range(0, days).Select(i => Pct(sims.Count(s => s.Days[i].CoinsSpent == 0), sims.Count))) + " |");
        sb.AppendLine();
    }

    static void Mean(StringBuilder sb, string name, List<Sim> sims, int days, Func<DayLog, double> pick)
    {
        sb.AppendLine("| " + name + " | " + string.Join(" | ", Enumerable.Range(0, days).Select(i => sims.Average(s => pick(s.Days[i])).ToString("0.0"))) + " |");
    }

    static void Row(StringBuilder sb, string name, List<Sim> sims, int days, Func<DayLog, double> pick)
    {
        sb.AppendLine("| " + name + " | " + string.Join(" | ", Enumerable.Range(0, days).Select(i => Med(sims.Select(s => pick(s.Days[i])).ToList()).ToString("0"))) + " |");
    }

    static string Spread(IEnumerable<double> values)
    {
        var v = values.OrderBy(x => x).ToList();
        return v[v.Count / 10].ToString("0") + "/" + v[v.Count / 2].ToString("0") + "/" + v[v.Count * 9 / 10].ToString("0");
    }

    static void RanchWorkLines(StringBuilder sb, List<Sim> sims)
    {
        // RanchWorkModel은 판마다 SimConfig에 들어 있다. Sim이 cfg를 숨기므로 리플렉션 없이 Made 합계만 Sim에서 꺼낸다.
        var models = sims.Select(s => s.RanchWork).Where(m => m != null).ToList();
        if (models.Count == 0) return;
        string[] names = { "다듬은 판", "갈대 줄", "공명돌", "라비 먹이" };
        sb.AppendLine("- " + models[0].Title + " (판마다 중앙): " + string.Join(", ", Enumerable.Range(0, 4).Select(i => names[i] + " 만듦 " + Med(models.Select(m => m.Made[i]).ToList()) + "/씀 " + Med(models.Select(m => m.Used[i]).ToList()))));
        sb.AppendLine("- 작업대 밤 " + Med(models.Select(m => m.BenchNights).ToList()) + "번 중: 맡을 라비 없음 " + Med(models.Select(m => m.IdleNoWorker).ToList()) + ", 배고파 쉼 " + Med(models.Select(m => m.HungryRests).ToList()) + ", 노래 기운 모자람 " + Med(models.Select(m => m.IdleNoEnergy).ToList()) + ", 원재료 모자람 " + Med(models.Select(m => m.IdleNoRaw).ToList()) + ", 통이 차서 버린 기운 " + Med(models.Select(m => m.EnergyWasted).ToList()));
    }

    static void Daily(StringBuilder sb, Sim s)
    {
        sb.AppendLine("<details><summary>첫 판 날마다 기록</summary>");
        sb.AppendLine();
        sb.AppendLine("| 날 | Lv | 멜 | 종 | 새 | 다시 | 빈 구역 | 재료 +/− | 일 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (var d in s.Days)
            sb.AppendLine("| " + d.Day + " | " + d.Level + " | " + d.Coins + " | " + d.Species + " | " + d.NewToday + " | " + d.RepeatTames + " | " + d.EmptyVisits + " | " + d.MatGained + "/" + d.MatSpent + " | " + string.Join(" ", d.Notes) + (d.Blocked != null ? " 막힘:" + d.Blocked : "") + " |");
        sb.AppendLine();
        sb.AppendLine("</details>");
        sb.AppendLine();
    }

    static int tameableCache = -1;
    static int Tameable()
    {
        if (tameableCache < 0) tameableCache = MonsterCatalog.All.Values.Count(s => !s.IsTrailBoss && !s.GroveOnly && !s.IsLegend);
        return tameableCache;
    }

    static int RepeatsUntil(Sim s, int day)
    {
        // TameCount는 판 끝 값이라, 날마다 테이밍 기록을 다시 세지 않고 7일 판을 따로 돌리는 대신 비율로 어림하지 않는다:
        // Sim.TameLog(날짜·종)를 쓴다.
        var counts = new Dictionary<string, int>();
        foreach (var (d, id) in s.TameLog) if (d <= day) counts[id] = counts.TryGetValue(id, out var c) ? c + 1 : 1;
        return counts.Count == 0 ? 0 : counts.Values.Max();
    }

    static double MinutesUntil(Sim s, int level)
    {
        double m = 0;
        foreach (var d in s.Days) { m += d.Minutes; if (d.Level >= level) return m; }
        return -1;
    }

    static string Builds(List<Sim> sims)
    {
        var keys = new[] { "공방1", "북 만듦", "무대1", "공방2", "하프 만듦", "목장2", "부화장1", "공방3", "목장3" };
        var parts = new List<string>();
        foreach (var k in keys)
        {
            var ds = sims.Select(s => s.Days.FirstOrDefault(d => d.Notes.Contains(k))?.Day ?? -1).ToList();
            int got = ds.Count(x => x > 0);
            parts.Add(got < sims.Count / 2 ? k + " 못 지음(" + got + "/" + sims.Count + ")" : k + " " + Med(ds.Where(x => x > 0).ToList()) + "일");
        }
        return string.Join(", ", parts);
    }

    static string Leftover(List<Sim> sims)
    {
        string[] names = { "나무", "갈대", "돌", "이끼", "송곳니", "솜털", "비늘", "노래 결정" };
        var parts = new List<string>();
        for (int i = 0; i < names.Length; i++)
        {
            var v = sims.Select(s => s.Save.MaterialCount((CraftMaterial)i)).ToList();
            int m = (int)Med(v);
            if (m > 0) parts.Add(names[i] + " " + m);
        }
        return string.Join(", ", parts);
    }

    static string Pct(int a, int b) { return b == 0 ? "0%" : (100.0 * a / b).ToString("0") + "%"; }

    static double Med(List<double> v) { if (v.Count == 0) return 0; v.Sort(); return v[v.Count / 2]; }
    static int Med(List<int> v) { if (v.Count == 0) return 0; v.Sort(); return v[v.Count / 2]; }
}
