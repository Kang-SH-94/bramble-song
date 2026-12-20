// 역할: 목장 일(팰월드식) 모형. 아직 게임 코드에 없는 기획이라 정해진 틀(사용자 12-21 확정) 위에 "제안 수치"를 얹어 시뮬레이터로 시험한다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). --ranchwork로 켠다.
// 정해진 틀: 일 적성은 종마다 고정(Lv1~3), 작업대는 목장 1·2·3단계에 3·5·7곳, 한 마리 한 작업대,
//   일하는 힘 = 노래 기운(테이밍·덤불 답함·공연·저녁 연주로 참, 부품 하나에 1, 통 상한), 원재료 → 부품(다듬은 판·갈대 줄·공명돌·라비 먹이),
//   건물 2단계+·악기에 부품, 덤불 재료 줄임, 배고프면 일만 쉼(먹이밭 필요).
// 제안 수치(아래 상수): 목장 스레드가 부품 개수·속도 표를 정하면 그 값으로 바꾼다.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BrambleSong.Logic;

enum WorkPart { Plank = 0, Rope = 1, Resonant = 2, Food = 3 }

class RanchWorkModel
{
    // ---- 제안 수치 ----
    public const int EnergyTame = 2;
    public const int EnergyConcert = 3;
    public const int EnergyBushVisit = 1;
    public const int EnergyEvening = 2;
    public static int CapBase = 6, CapPerLevel = 3;
    public static int EnergyCap(int ranchLevel) { return ranchLevel <= 0 ? 0 : CapBase + CapPerLevel * ranchLevel; }
    /// <summary>적성 레벨 하나가 하룻밤에 만드는 부품 수.</summary>
    public static int PartsPerLevel = 2;
    /// <summary>덤불 재료 배율(부품을 만들 원재료가 목장에서도 돌게 덤불은 줄인다).</summary>
    public static double BushFactor = 0.6;
    /// <summary>부품 하나에 드는 원재료 수.</summary>
    public const int RawPerPart = 2;
    /// <summary>건물·악기 2단계 이상: 나무·갈대·돌 a개 중 ceil(a/PartShare)개를 부품으로 받고 그만큼(×RawPerPart) 원재료를 뺀다.</summary>
    public static int PartShare2 = 6, PartShare3 = 4;
    /// <summary>먹이밭은 적성 레벨마다 먹이 2(원재료 없이, 기운 1).</summary>
    public const int FoodPerLevel = 2;
    /// <summary>작업대 종류(목장 1·2·3단계에 3·5·7곳).</summary>
    static readonly WorkPart[][] BenchesByLevel =
    {
        new WorkPart[0],
        new[] { WorkPart.Plank, WorkPart.Rope, WorkPart.Food },
        new[] { WorkPart.Plank, WorkPart.Rope, WorkPart.Food, WorkPart.Resonant, WorkPart.Plank },
        new[] { WorkPart.Plank, WorkPart.Rope, WorkPart.Food, WorkPart.Resonant, WorkPart.Plank, WorkPart.Rope, WorkPart.Food },
    };

    // ---- 상태·기록 ----
    public int Energy;
    public int[] Parts = new int[4];
    public int[] Made = new int[4];
    public int[] Used = new int[4];
    static RanchWorkModel() { Override["butterfly"] = WorkPart.Food; }

    public int EnergyWasted, HungryRests, IdleNoEnergy, IdleNoRaw, IdleNoWorker, BenchNights;
    protected int cap;
    readonly ConditionalWeakTable<BuildCost, int[]> partCosts = new ConditionalWeakTable<BuildCost, int[]>();

    public virtual void Reset()
    {
        Energy = 0; Parts = new int[4]; Made = new int[4]; Used = new int[4];
        EnergyWasted = HungryRests = IdleNoEnergy = IdleNoRaw = IdleNoWorker = BenchNights = 0;
    }

    public virtual void AddEnergy(int amount)
    {
        if (cap <= 0) return;
        int room = cap - Energy;
        int add = Math.Min(room, amount);
        Energy += add;
        EnergyWasted += amount - add;
    }

    public int BushAmount(int amount, Random rng)
    {
        double v = amount * BushFactor;
        int whole = (int)v;
        return whole + (rng.NextDouble() < v - whole ? 1 : 0);
    }

    /// <summary>종의 일 적성: 목장 산물 첫 재료로 정한다(나무 → 판, 갈대 → 줄, 돌 → 공명돌, 이끼 → 먹이밭). 그 밖은 나르기(-1).</summary>
    /// <summary>
    /// 산물 표와 다르게 정할 적성(제안). 첫 서식지(빈터)에 이끼를 내는 라비가 없어 먹이밭을 맡을 라비가 없으면
    /// 모든 일꾼이 배고파 쉬고 목장 일이 시작조차 안 된다(시뮬레이터에서 40판 모두). 꽃을 피우는 나비(Bloom)를 밭 가꾸기로 둔다.
    /// </summary>
    public static readonly System.Collections.Generic.Dictionary<string, WorkPart> Override = new System.Collections.Generic.Dictionary<string, WorkPart>();
    public static bool UseOverride;
    /// <summary>조정안: 먹이밭은 적성이 없는 라비도 Lv1로 맡을 수 있다(먹이밭 라비가 없어 목장 일이 아예 안 도는 판을 막음).</summary>
    public static bool FarmAnyone;

    public static int AptitudeOf(MonsterSpec s, out int level)
    {
        level = s.Grade <= 2 ? 1 : s.Grade <= 4 ? 2 : 3;
        if (UseOverride && Override.TryGetValue(s.Id, out var o)) return (int)o;
        var main = RanchProduceRules.BaseOf(s).Main;
        switch (main)
        {
            case CraftMaterial.Wood: return (int)WorkPart.Plank;
            case CraftMaterial.Reed: return (int)WorkPart.Rope;
            case CraftMaterial.Stone: return (int)WorkPart.Resonant;
            case CraftMaterial.Moss: return (int)WorkPart.Food;
            default: return -1;
        }
    }

    static CraftMaterial RawOf(WorkPart p)
    {
        return p == WorkPart.Plank ? CraftMaterial.Wood : p == WorkPart.Rope ? CraftMaterial.Reed : CraftMaterial.Stone;
    }

    /// <summary>지금 목장 단계에 그 부품 작업대가 있는지. 없는 부품은 값에 넣지 않는다(목장2 값에 공명돌을 넣으면 공명돌 작업대가 목장2에서 열려 영영 못 지었다).</summary>
    public int RanchLevelNow;
    protected virtual bool HasBench(int part)
    {
        foreach (var b in BenchesByLevel[Math.Min(3, Math.Max(0, RanchLevelNow))]) if ((int)b == part) return true;
        return false;
    }

    public virtual BuildCost AdjustCost(BuildCost c, int level)
    {
        if (c == null || level < 2) return c;
        int PartShare = level >= 3 ? PartShare3 : PartShare2;
        var parts = new int[4];
        var mats = new List<MaterialCost>();
        foreach (var m in c.Materials)
        {
            int part = m.Kind == CraftMaterial.Wood ? 0 : m.Kind == CraftMaterial.Reed ? 1 : m.Kind == CraftMaterial.Stone ? 2 : -1;
            if (part < 0 || !HasBench(part)) { mats.Add(m); continue; }
            int need = (m.Amount + PartShare - 1) / PartShare;
            parts[part] += need;
            int raw = Math.Max(0, m.Amount - need * RawPerPart);
            if (raw > 0) mats.Add(new MaterialCost(m.Kind, raw));
        }
        var nc = new BuildCost { Coins = c.Coins, Materials = mats.ToArray() };
        partCosts.Add(nc, parts);
        return nc;
    }

    public virtual bool CanPayParts(BuildCost c)
    {
        if (!partCosts.TryGetValue(c, out var need)) return true;
        for (int i = 0; i < 4; i++) if (Parts[i] < need[i]) return false;
        return true;
    }

    public virtual string PartsNeedText(BuildCost c)
    {
        if (!partCosts.TryGetValue(c, out var need)) return "";
        var t = new System.Text.StringBuilder();
        string[] n = { "판", "줄", "공명돌", "먹이" };
        for (int i = 0; i < 4; i++) if (need[i] > 0) t.Append(n[i] + Parts[i] + "/" + need[i] + " ");
        return t.ToString().Trim();
    }

    public virtual void PayParts(BuildCost c)
    {
        if (!partCosts.TryGetValue(c, out var need)) return;
        for (int i = 0; i < 4; i++) { Parts[i] -= need[i]; Used[i] += need[i]; }
    }

    /// <summary>밤: 저녁 연주 기운 → 먹이밭 → 배고픔 → 부품 만들기.</summary>
    // ---- 사건 고리(진짜 규칙 쪽이 덮어쓴다) ----
    public virtual void OnTame(SaveData s) { AddEnergy(EnergyTame); }
    public virtual void OnBushes(SaveData s, int bushes) { if (bushes > 0) AddEnergy(EnergyBushVisit); }
    public virtual void OnConcert(SaveData s) { AddEnergy(EnergyConcert); }
    public virtual void Morning(SaveData s, Random rng) { }
    public virtual string Title { get { return "목장 일 제안 모형"; } }

    protected bool TryNeed(BuildCost c, out int[] need) { return partCosts.TryGetValue(c, out need); }

    public virtual void Night(SaveData save, DayLog log, int[] matIn, int[] matOut)
    {
        int ranchLevel = save.LevelOf(BuildingId.Ranch);
        RanchLevelNow = ranchLevel;
        cap = EnergyCap(ranchLevel);
        if (Energy > cap) Energy = cap;
        if (save.Ranch.Count > 0) AddEnergy(EnergyEvening);
        var benches = BenchesByLevel[Math.Min(3, ranchLevel)];
        if (benches.Length == 0) return;

        // 한 마리 한 작업대: 그 작업대 적성이 가장 높은 라비를 고른다(동료로 나간 라비는 빼지 않음: 밤에 돌아온다).
        var used = new HashSet<int>();
        var workers = new (WorkPart bench, int level)[benches.Length];
        for (int b = 0; b < benches.Length; b++)
        {
            int bestLv = 0, bestId = -1;
            foreach (var m in save.Ranch)
            {
                if (used.Contains(m.Id)) continue;
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null) continue;
                int apt = AptitudeOf(spec, out int lv);
                if (apt != (int)benches[b])
                {
                    if (FarmAnyone && benches[b] == WorkPart.Food && bestLv == 0) { bestLv = 1; bestId = m.Id; }
                    continue;
                }
                if (lv > bestLv) { bestLv = lv; bestId = m.Id; }
            }
            if (bestId >= 0) used.Add(bestId);
            else IdleNoWorker++;
            workers[b] = (benches[b], bestLv);
            BenchNights++;
        }
        // 먹이밭 먼저.
        for (int b = 0; b < workers.Length; b++)
        {
            if (workers[b].bench != WorkPart.Food || workers[b].level == 0) continue;
            if (Energy <= 0) { IdleNoEnergy++; continue; }
            Energy--;
            int food = FoodPerLevel * workers[b].level;
            Parts[(int)WorkPart.Food] += food; Made[(int)WorkPart.Food] += food;
        }
        // 일하는 라비마다 먹이 하나. 없으면 그 라비는 쉰다.
        for (int b = 0; b < workers.Length; b++)
        {
            var (bench, lv) = workers[b];
            if (bench == WorkPart.Food || lv == 0) continue;
            if (Parts[(int)WorkPart.Food] <= 0) { HungryRests++; continue; }
            Parts[(int)WorkPart.Food]--; Used[(int)WorkPart.Food]++;
            var raw = RawOf(bench);
            int can = Math.Min(lv * PartsPerLevel, save.MaterialCount(raw) / RawPerPart);
            if (can <= 0) { IdleNoRaw++; continue; }
            int made = Math.Min(can, Energy);
            if (made <= 0) { IdleNoEnergy++; continue; }
            Energy -= made;
            save.AddMaterial(raw, -made * RawPerPart);
            matOut[(int)raw] += made * RawPerPart;
            log.MatSpent += made * RawPerPart;
            Parts[(int)bench] += made; Made[(int)bench] += made;
        }
    }
}
