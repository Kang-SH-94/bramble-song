// 역할: 목장 일 규칙. 작업대 짓기·라비 맡기기·노래 기운·부품 만들기·아침 먹이(배고픔)를 한곳에서 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을·목장 화면이 Run·Collect·MorningFeed를 부르고, 서식지·공연·저녁 연주가 GainEnergy를 부른다.
// 왜: 사용자 결정(12-21) — 재료가 쌓이기만 하고 목장에 라비를 둘 이유가 없었다(친구 테스트). 팰월드처럼
//     필요(건물·악기에 부품) → 건축(작업대) → 목장 라비 조합(적성)으로 잇는다.
//     일하는 힘은 시간(시간대 건너뛰기·실제 시간)이 아니라 "노래 기운": 테이밍·덤불·공연·저녁 연주를 해야 찬다.
//     배고픔은 부드럽게: 먹이가 없으면 그날 일만 쉬고, 아프거나 떠나지 않는다.
// 참고: 팰월드 거점(팰 일 적성·작업대), 스타듀 밸리 가공 기계(재료 → 물건).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>작업대 하나의 표: 넣는 것 → 나오는 것, 맞는 일, 여는 목장 단계, 짓는 값.</summary>
    public sealed class StationRecipe
    {
        public StationKind Kind;
        public WorkKind Work;
        public int RanchLevel;
        /// <summary>한 번 만들 때 쓰는 재료(없으면 None 칸 0개).</summary>
        public CraftMaterial InMaterial; public int InAmount;
        /// <summary>재료 말고 함께 쓰는 부품(조율대의 공명돌). 0이면 없음.</summary>
        public RanchPart InPart; public int InPartAmount;
        public RanchPart Out; public int OutAmount;
        /// <summary>짓는 값(원재료). 처음부터 주는 작업대는 0.</summary>
        public MaterialCost[] Cost;
        public bool Makes { get { return OutAmount > 0; } }
    }

    [NoAutoStaticsCleanup] // 정적 칸은 바뀌지 않는 표(작업대 표·처음 작업대)뿐이라 빠른 Play에서 남아도 된다
    public static class RanchWorkRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 노래 기운이 차지 않고 작업대가 일하지 않는다.</summary>
        public static readonly bool Enabled = true;

        // ── 노래 기운 ──
        // 12-21 가상 테스트: 통이 차서 버린 기운이 30일에 245~961이라 브레이크가 안 됐다 → 통 20, 테이밍 +3.
        public const int EnergyCap = 20;
        /// <summary>이만큼 이하로 남으면 목장 창이 올리는 방법을 알려 준다.</summary>
        public const int EnergyLow = 5;
        public static bool EnergyIsLow(SaveData s) { return s.SongEnergy <= EnergyLow; }
        public const int EnergyFromTame = 3;
        /// <summary>옛 부르기(CallRules.Enabled 끔)에서 덤불이 가락에 답할 때.</summary>
        public const int EnergyFromBush = 1;
        /// <summary>숨은 라비를 끝까지 불러냈을 때. 가락으로 덤불을 뒤지던 몫을 여기로 옮겼다.</summary>
        public const int EnergyFromCall = 4;
        public const int EnergyFromSerenade = 2;
        public const int EnergyFromConcertMin = 3;
        public const int EnergyFromConcertMax = 6;

        // ── 일 속도: 기운 1을 쓸 때 작업대가 받는 점수 = ★ × 4 + 노래 자리 ★(25%씩). 점수 8이 모이면 한 번 만든다 ──
        // ★1은 부품 하나에 기운 2. 가상 테스트(12-21): 부품 하나에 기운 1이면 기운이 늘 남아 버려져 의미가 없었다.
        public const int PointsPerStar = 4;
        public const int PointsPerCraft = 8;
        /// <summary>나르기 라비가 없으면 작업대 옆에 이만큼 쌓이면 멈춘다.</summary>
        public const int StockCapWithoutCarrier = 5;
        /// <summary>
        /// 창고에 같은 부품이 이만큼 있으면 그 작업대는 쉰다(가득). 가상 테스트(12-21): 공명돌을 148개 만들고 5개만 써서
        /// 노래 기운이 쓸 데 없는 부품에 다 들어갔다. 멈춘 작업대 몫의 기운은 다른 작업대가 쓴다.
        /// </summary>
        public const int PartStockCap = 30;

        /// <summary>목장 단계별 작업대 자리 수(1·2·3단계 = 3·5·7). 4단계 이상은 7 그대로(새 지역 때 늘림).</summary>
        public static int SlotsFor(int ranchLevel)
        {
            if (ranchLevel <= 0) return 0;
            if (ranchLevel == 1) return 3;
            if (ranchLevel == 2) return 5;
            return 7;
        }

        /// <summary>작업대 자리가 늘어나는 다음 목장 단계(더 안 늘면 0). 목장 창이 "몇 레벨로 올리면 더 지을 수 있어요"에 쓴다.</summary>
        public static int NextSlotLevel(int ranchLevel)
        {
            for (int lv = ranchLevel + 1; lv <= BuildingRules.MaxLevel; lv++) if (SlotsFor(lv) > SlotsFor(ranchLevel)) return lv;
            return 0;
        }

        private static readonly StationRecipe[] Recipes =
        {
            // 처음 두 대(제재대·먹이밭)는 목장을 지으면 거저 준다(StarterStations): 방식을 익히는 극초반은 적게.
            R(StationKind.Saw, WorkKind.Wood, 1, CraftMaterial.Wood, 2, RanchPart.Plank, 1),
            R(StationKind.Garden, WorkKind.Farm, 1, CraftMaterial.Moss, 1, RanchPart.LabiFood, 2),
            R(StationKind.Weaver, WorkKind.Weave, 1, CraftMaterial.Reed, 3, RanchPart.ReedCord, 1, Cost(CraftMaterial.Wood, 6, CraftMaterial.Reed, 4)),
            R(StationKind.StoneBench, WorkKind.Stone, 2, CraftMaterial.Stone, 2, RanchPart.ResoStone, 1, Cost(CraftMaterial.Wood, 6, CraftMaterial.Stone, 8)),
            R(StationKind.Spinner, WorkKind.Weave, 3, CraftMaterial.Down, 2, RanchPart.Yarn, 1, Cost(CraftMaterial.Wood, 10, CraftMaterial.Reed, 6)),
            new StationRecipe { Kind = StationKind.Tuner, Work = WorkKind.Stone, RanchLevel = 3, InMaterial = CraftMaterial.SongCrystal, InAmount = 1,
                InPart = RanchPart.ResoStone, InPartAmount = 1, Out = RanchPart.TunedCrystal, OutAmount = 1, Cost = Cost(CraftMaterial.Stone, 10, CraftMaterial.SongCrystal, 2) },
            new StationRecipe { Kind = StationKind.CarryPost, Work = WorkKind.Carry, RanchLevel = 1, Cost = Cost(CraftMaterial.Wood, 4) },
            new StationRecipe { Kind = StationKind.SongPerch, Work = WorkKind.Song, RanchLevel = 2, Cost = Cost(CraftMaterial.Wood, 4, CraftMaterial.Reed, 2) },
        };

        private static StationRecipe R(StationKind k, WorkKind w, int lv, CraftMaterial inM, int inN, RanchPart o, int oN, MaterialCost[] cost = null)
        {
            return new StationRecipe { Kind = k, Work = w, RanchLevel = lv, InMaterial = inM, InAmount = inN, Out = o, OutAmount = oN, Cost = cost ?? new MaterialCost[0] };
        }

        private static MaterialCost[] Cost(CraftMaterial a, int na, CraftMaterial b = CraftMaterial.Wood, int nb = 0)
        {
            return nb > 0 ? new[] { new MaterialCost(a, na), new MaterialCost(b, nb) } : new[] { new MaterialCost(a, na) };
        }

        public static StationRecipe RecipeOf(StationKind k)
        {
            foreach (var r in Recipes) if (r.Kind == k) return r;
            return null;
        }

        public static IReadOnlyList<StationRecipe> AllRecipes { get { return Recipes; } }

        /// <summary>그 부품을 만드는 작업대 표.</summary>
        public static StationRecipe RecipeOfPart(RanchPart p)
        {
            foreach (var r in Recipes) if (r.Makes && r.Out == p) return r;
            return null;
        }

        /// <summary>부품 이름 번역표 키(예: ranch.part.plank).</summary>
        public static string PartNameKey(RanchPart p) { return "ranch.part." + p.ToString().ToLowerInvariant(); }

        /// <summary>목장을 처음 지으면 거저 놓는 작업대.</summary>
        public static readonly StationKind[] StarterStations = { StationKind.Saw, StationKind.Garden };

        // ── 저장 칸 도우미 ──
        public static int PartCount(SaveData s, RanchPart p)
        {
            int i = (int)p; return s.RanchParts != null && i < s.RanchParts.Count ? s.RanchParts[i] : 0;
        }

        public static void AddPart(SaveData s, RanchPart p, int amount)
        {
            if (s.RanchParts == null) s.RanchParts = new List<int>();
            int i = (int)p; while (s.RanchParts.Count <= i) s.RanchParts.Add(0);
            s.RanchParts[i] = System.Math.Max(0, s.RanchParts[i] + amount);
        }

        /// <summary>목장이 있는데 작업대가 하나도 없으면 처음 작업대를 놓는다(옛 저장도 여기서 받는다). 놓았으면 true.</summary>
        public static bool EnsureStarters(SaveData s)
        {
            if (!Enabled || s.LevelOf(BuildingId.Ranch) <= 0) return false;
            if (s.RanchStations == null) s.RanchStations = new List<RanchStation>();
            if (s.RanchStations.Count > 0) return false;
            foreach (var k in StarterStations) s.RanchStations.Add(new RanchStation { Kind = (int)k, Slot = FreeSlot(s) });
            return true;
        }

        private static int FreeSlot(SaveData s)
        {
            for (int slot = 0; ; slot++)
            {
                bool used = false;
                foreach (var st in s.RanchStations) if (st.Slot == slot) { used = true; break; }
                if (!used) return slot;
            }
        }

        public enum BuildResult { Ok = 0, Disabled = 1, RanchTooLow = 2, NoSlot = 3, CantAfford = 4, AlreadyBuilt = 5 }

        /// <summary>작업대를 지을 수 있는지(값을 내지 않고 보기만).</summary>
        public static BuildResult CanBuild(SaveData s, StationKind k)
        {
            if (!Enabled) return BuildResult.Disabled;
            var r = RecipeOf(k);
            int lv = s.LevelOf(BuildingId.Ranch);
            if (r == null || lv < r.RanchLevel) return BuildResult.RanchTooLow;
            // 같은 작업대는 한 대씩: 자리가 적어 무엇을 놓을지 고르는 것이 조합의 재미라서.
            if (s.RanchStations != null) foreach (var st in s.RanchStations) if (st.Kind == (int)k) return BuildResult.AlreadyBuilt;
            if ((s.RanchStations == null ? 0 : s.RanchStations.Count) >= SlotsFor(lv)) return BuildResult.NoSlot;
            foreach (var c in r.Cost) if (s.MaterialCount(c.Kind) < c.Amount) return BuildResult.CantAfford;
            return BuildResult.Ok;
        }

        public static BuildResult Build(SaveData s, StationKind k)
        {
            var res = CanBuild(s, k);
            if (res != BuildResult.Ok) return res;
            foreach (var c in RecipeOf(k).Cost) s.AddMaterial(c.Kind, -c.Amount);
            if (s.RanchStations == null) s.RanchStations = new List<RanchStation>();
            s.RanchStations.Add(new RanchStation { Kind = (int)k, Slot = FreeSlot(s) });
            return BuildResult.Ok;
        }

        public static RanchStation StationOf(SaveData s, StationKind k)
        {
            if (s.RanchStations != null) foreach (var st in s.RanchStations) if (st.Kind == (int)k) return st;
            return null;
        }

        /// <summary>라비가 맡은 작업대(없으면 null). 한 마리는 한 작업대만 맡는다.</summary>
        public static RanchStation StationOfWorker(SaveData s, int monsterId)
        {
            if (monsterId == 0 || s.RanchStations == null) return null;
            foreach (var st in s.RanchStations) if (st.WorkerId == monsterId) return st;
            return null;
        }

        /// <summary>그 라비가 그 작업대 일을 몇 ★로 하는지(못 하면 0).</summary>
        public static int StarsAt(SaveData s, RanchStation st)
        {
            if (st == null || st.WorkerId == 0) return 0;
            var m = s.FindMonster(st.WorkerId);
            if (m == null) return 0;
            var r = RecipeOf((StationKind)st.Kind);
            return r == null ? 0 : StarsFor(m.SpeciesId, (StationKind)st.Kind);
        }

        /// <summary>
        /// 그 종이 그 작업대에서 몇 ★로 일하는지. 먹이밭만은 누구나 ★1로 일한다(밭 가꾸기 적성이면 그 ★).
        /// 왜: 가상 테스트(12-21) — 첫 서식지(빈터)에는 밭 적성 라비가 거의 없어, 먹이밭이 막히면 배고픔 때문에 목장 일이 아예 시작되지 않았다.
        /// </summary>
        public static int StarsFor(string speciesId, StationKind k)
        {
            var r = RecipeOf(k);
            if (r == null) return 0;
            int stars = WorkAptitudeRules.StarsFor(speciesId, r.Work);
            if (k == StationKind.Garden && stars < 1) stars = 1;
            return stars;
        }

        /// <summary>
        /// 라비를 작업대에 맡긴다. 그 일을 못 하는 라비(★0)는 맡길 수 없다. 다른 작업대를 맡고 있었으면 옮긴다(한 마리 한 작업대).
        /// 목장 라비만 맡을 수 있다(동료로 데려간 라비는 목장에 없다).
        /// </summary>
        public static bool Assign(SaveData s, RanchStation st, int monsterId)
        {
            if (st == null) return false;
            if (monsterId == 0) { st.WorkerId = 0; return true; }
            var m = s.FindMonster(monsterId);
            if (m == null || !s.Ranch.Contains(m) || (s.CompanionIds != null && s.CompanionIds.Contains(monsterId))) return false;
            if (LabiGrowthRules.IsKid(m)) return false; // 새끼는 다 클 때까지 일하지 않는다
            var r = RecipeOf((StationKind)st.Kind);
            if (r == null || StarsFor(m.SpeciesId, (StationKind)st.Kind) <= 0) return false;
            var old = StationOfWorker(s, monsterId);
            if (old != null) old.WorkerId = 0;
            st.WorkerId = monsterId;
            return true;
        }

        /// <summary>떠난 라비(팔림·동료로 감·없어짐)가 맡던 작업대를 비운다. 목장 창을 열 때·Run 앞에서 부른다.</summary>
        public static void DropMissingWorkers(SaveData s)
        {
            if (s.RanchStations == null) return;
            foreach (var st in s.RanchStations)
            {
                if (st.WorkerId == 0) continue;
                var m = s.FindMonster(st.WorkerId);
                if (m == null || !s.Ranch.Contains(m) || (s.CompanionIds != null && s.CompanionIds.Contains(st.WorkerId))) st.WorkerId = 0;
            }
        }

        // ── 노래 기운 ──
        /// <summary>노래 기운을 채운다(상한 EnergyCap). 실제로 찬 양을 돌려준다(알림용).</summary>
        public static int GainEnergy(SaveData s, int amount)
        {
            if (!Enabled || amount <= 0) return 0;
            int before = s.SongEnergy;
            s.SongEnergy = System.Math.Min(EnergyCap, System.Math.Max(0, s.SongEnergy) + amount);
            return s.SongEnergy - before;
        }

        /// <summary>공연 점수(0~1) → 노래 기운 3~6.</summary>
        public static int ConcertEnergy(float score01)
        {
            if (score01 < 0f) score01 = 0f; if (score01 > 1f) score01 = 1f;
            return EnergyFromConcertMin + (int)System.Math.Round(score01 * (EnergyFromConcertMax - EnergyFromConcertMin));
        }

        // ── 배고픔 ──
        /// <summary>
        /// 아침 먹이: 작업대를 맡은 라비가 라비 먹이를 1개씩 먹는다. 못 먹은 라비는 오늘 일만 쉰다(RanchHungryIds).
        /// 쉬는 라비(작업대 없음)는 먹지 않는다: 일하지 않는 라비까지 먹이를 대야 하면 목장에 라비를 두는 것이 짐이 된다.
        /// </summary>
        public static int MorningFeed(SaveData s)
        {
            if (s.RanchHungryIds == null) s.RanchHungryIds = new List<int>(); else s.RanchHungryIds.Clear();
            if (!Enabled || s.RanchStations == null) return 0;
            DropMissingWorkers(s);
            int eaten = 0;
            foreach (var st in s.RanchStations)
            {
                if (st.WorkerId == 0) continue;
                // 먹이밭 라비는 제가 키운 것을 먹어 배고프지 않다. 안 그러면 먹이가 0일 때 먹이밭도 쉬어
                // 먹이가 영영 생기지 않고 목장 전체가 멈춘다(가상 테스트 12-21: 40판 모두 부품 0).
                if (st.Kind == (int)StationKind.Garden) continue;
                if (PartCount(s, RanchPart.LabiFood) > 0) { AddPart(s, RanchPart.LabiFood, -1); eaten++; }
                else s.RanchHungryIds.Add(st.WorkerId);
            }
            return eaten;
        }

        public static bool IsHungry(SaveData s, int monsterId)
        {
            return s.RanchHungryIds != null && s.RanchHungryIds.Contains(monsterId);
        }

        // ── 일하기 ──
        public static bool HasCarrier(SaveData s) { return Helper(s, StationKind.CarryPost) > 0; }

        /// <summary>노래 자리를 맡은 라비의 ★(없거나 배고프면 0).</summary>
        public static int SongBoost(SaveData s) { return Helper(s, StationKind.SongPerch); }

        private static int Helper(SaveData s, StationKind k)
        {
            var st = StationOf(s, k);
            if (st == null || st.WorkerId == 0 || IsHungry(s, st.WorkerId)) return 0;
            return StarsAt(s, st);
        }

        /// <summary>
        /// 기능 스위치: 작업대는 창고에 "다음에 지을 것 하나"에 드는 원재료를 남기고 넘치는 것만 쓴다.
        /// 왜: 가상 테스트(12-21) — 작업대가 밤마다 나무·갈대를 먹어 공방 2 + 하프를 못 모아 샘가가 며칠씩 늦었다.
        /// </summary>
        public static readonly bool KeepReserve = true;

        private static readonly BuildingId[] ReserveBuildings = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage };
        private static readonly Instrument[] ReserveInstruments = { Instrument.Drum, Instrument.Harp };

        /// <summary>
        /// 남겨 둘 그 원재료 양 = 지금 노릴 수 있는 다음 건물 단계·아직 없는 악기(공방 단계가 된 것) 값 가운데 가장 큰 양.
        /// 합이 아니라 가장 큰 하나: 다 합치면 초반엔 작업대가 거의 못 돌아서.
        /// </summary>
        public static int ReserveOf(SaveData s, CraftMaterial m)
        {
            if (!KeepReserve) return 0;
            int keep = 0;
            foreach (var b in ReserveBuildings)
            {
                var c = BuildingRules.CostToReach(b, s.LevelOf(b) + 1);
                if (c != null) foreach (var mc in c.Materials) if (mc.Kind == m && mc.Amount > keep) keep = mc.Amount;
            }
            foreach (var i in ReserveInstruments)
            {
                if (s.OwnedInstruments.Contains(i) || BuildingRules.InstrumentGate(s, i) != UpgradeResult.Done) continue;
                foreach (var mc in BuildingRules.InstrumentCost(i).Materials) if (mc.Kind == m && mc.Amount > keep) keep = mc.Amount;
            }
            return keep;
        }

        public enum StationState { Working = 0, Empty = 1, Hungry = 2, NoInput = 3, Full = 4, Helper = 5 }

        /// <summary>작업대가 지금 일할 수 있는지와 못 하는 까닭(목장 창 상태 줄이 쓴다).</summary>
        public static StationState StateOf(SaveData s, RanchStation st)
        {
            var r = RecipeOf((StationKind)st.Kind);
            if (r == null || !r.Makes) return st.WorkerId == 0 ? StationState.Empty : IsHungry(s, st.WorkerId) ? StationState.Hungry : StationState.Helper;
            if (st.WorkerId == 0 || StarsAt(s, st) <= 0) return StationState.Empty;
            if (IsHungry(s, st.WorkerId)) return StationState.Hungry;
            if (!HasCarrier(s) && st.Stock >= StockCapWithoutCarrier) return StationState.Full;
            if (PartCount(s, r.Out) + st.Stock >= PartStockCap) return StationState.Full;
            if (s.MaterialCount(r.InMaterial) - ReserveOf(s, r.InMaterial) < r.InAmount || PartCount(s, r.InPart) < r.InPartAmount) return StationState.NoInput;
            return StationState.Working;
        }

        /// <summary>
        /// 쌓인 노래 기운으로 작업대를 돌린다. 기운 1마다 일할 수 있는 작업대를 차례로 하나씩 돌려(골고루) 점수를 주고,
        /// 점수가 모이면 재료를 써서 부품을 만든다. 일할 작업대가 없으면 기운을 쓰지 않고 남긴다. 만든 부품 수를 돌려준다.
        /// </summary>
        public static int Run(SaveData s)
        {
            if (!Enabled || s.RanchStations == null || s.SongEnergy <= 0) return 0;
            DropMissingWorkers(s);
            bool carrier = HasCarrier(s);
            int boost = SongBoost(s), made = 0, turn = 0, idle = 0;
            int n = s.RanchStations.Count;
            if (n == 0) return 0;
            // 한 바퀴(n대) 내내 아무도 못 일하면 멈춘다.
            while (s.SongEnergy > 0 && idle < n)
            {
                var st = s.RanchStations[turn % n]; turn++;
                if (StateOf(s, st) != StationState.Working) { idle++; continue; }
                idle = 0;
                s.SongEnergy--;
                st.Progress += StarsAt(s, st) * PointsPerStar + boost;
                var r = RecipeOf((StationKind)st.Kind);
                while (st.Progress >= PointsPerCraft && StateOf(s, st) == StationState.Working)
                {
                    st.Progress -= PointsPerCraft;
                    s.AddMaterial(r.InMaterial, -r.InAmount);
                    if (r.InPartAmount > 0) AddPart(s, r.InPart, -r.InPartAmount);
                    if (carrier) AddPart(s, r.Out, r.OutAmount); else st.Stock += r.OutAmount;
                    made += r.OutAmount;
                }
                // 재료가 떨어져 남은 점수는 버린다: 다음에 재료가 와도 공짜로 미리 만든 것처럼 보이지 않게.
                if (StateOf(s, st) != StationState.Working) st.Progress = 0;
            }
            return made;
        }

        /// <summary>작업대 옆에 쌓인 부품을 창고로 옮긴다(목장 창을 열거나 작업대에 말을 걸 때). 옮긴 수.</summary>
        public static int Collect(SaveData s)
        {
            if (s.RanchStations == null) return 0;
            int moved = 0;
            foreach (var st in s.RanchStations)
            {
                if (st.Stock <= 0) continue;
                var r = RecipeOf((StationKind)st.Kind);
                if (r == null || !r.Makes) { st.Stock = 0; continue; }
                AddPart(s, r.Out, st.Stock); moved += st.Stock; st.Stock = 0;
            }
            return moved;
        }
    }
}
