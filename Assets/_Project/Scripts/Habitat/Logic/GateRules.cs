// 역할: 서식지의 "막힌 자리" 규칙. 동료 능력(또는 힘)이 있어야 여는 곳과, 열면 얻는 것을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 HabitatGates가 그림을 놓고 이 함수를 부른다.
// 왜: 서식지마다 "오늘은 누구를 데려갈까"를 고민하게 하고, 동료 능력·먹이(힘)를 서식지 탐험과 잇는다
//     (피크민의 색깔별 장애물 참고). 자리는 서식지마다 고정이라 외울 수 있고, 하루에 한 번씩 다시 채워진다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>막힌 자리 종류. 저장·번역 키에 쓰므로 숫자를 직접 적고 끝에만 더한다(작업 규칙 9번).</summary>
    public enum GateKind
    {
        Burrow = 0,   // 파묻힌 흙더미: 코 좋은 동료(단서 능력)가 냄새로 찾아 판다
        HighNest = 1, // 높은 가지 둥지: 날쌘 동료(박자 능력: 바람참새·반딧불사슴)가 올라간다
        DeepMud = 2,  // 깊은 진흙 웅덩이: 늪 동료(버섯두꺼비)가 건너간다
        Hive = 3,     // 잠든 벌집: 차분한 동료(이끼거북)가 깨우지 않고 꿀을 덜어 온다
        Boulder = 4,  // 무거운 바위: 힘이 센 동료가 밀어낸다
    }

    public struct GateSpot
    {
        public GateKind Kind;
        public GridPoint At;

        public GateSpot(GateKind kind, int x, int y)
        {
            Kind = kind;
            At = new GridPoint(x, y);
        }
    }

    /// <summary>막힌 자리를 열었을 때 얻은 것.</summary>
    public sealed class GateReward
    {
        public int Coins;
        public readonly List<MaterialCost> Materials = new List<MaterialCost>();
        /// <summary>둥지에서 찾은 알의 종(없으면 null). 알은 하루가 끝날 때 깬다.</summary>
        public string EggSpecies;
    }

    /// <summary>지금 함께 다니는 동료(쓰러지지 않은)의 능력과 힘.</summary>
    public sealed class PartyInfo
    {
        public readonly List<CompanionAbility> Abilities = new List<CompanionAbility>();
        public int MaxAttack;
        /// <summary>함께 다니는 동료의 종 Id(큰 바위는 힘센 종만 민다).</summary>
        public readonly List<string> Species = new List<string>();
    }

    public static class GateRules
    {
        /// <summary>바위를 밀 수 있는 힘. 꿀곰(기본 4)은 고기를 한두 번 먹이면 닿고, 성난 멧돼지·그림자늑대는 처음부터 닿는다.</summary>
        public const int BoulderStrength = 5;

        /// <summary>
        /// 기능 스위치: 큰 바위는 힘 수치가 아니라 "힘센 종"이나 미는 능력(Push) 동료만 민다.
        /// 왜: 사용자 결정(12-21) — 먹이·레벨로 힘을 올리면 아무 라비로나 열려서, 특정 라비가 있어야 풀리게 바꿨다.
        /// </summary>
        public static readonly bool BoulderNeedsStrongSpecies = true;

        // 몸집이 크고 힘센 종(곰·멧돼지·늑대·코뿔소·악어·엘크·큰곰·표범). 새 종을 더하면 여기에 넣는다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly HashSet<string> StrongSpecies = new HashSet<string> { "bear", "boar", "bison", "wolf", "rhino", "croc", "elk", "ursa", "panther" };

        /// <summary>그 종이 큰 바위를 밀 수 있는지(힘센 종이거나 미는 능력).</summary>
        public static bool CanPushBoulder(string speciesId, CompanionAbility ability)
        {
            return ability == CompanionAbility.Push || (speciesId != null && StrongSpecies.Contains(speciesId));
        }

        /// <summary>큰 바위를 미는 종 목록(안내 글). 미는 능력 종이 앞.</summary>
        public static List<string> BoulderPushers()
        {
            var r = SpeciesWith(CompanionAbility.Push);
            var strong = new List<string>(StrongSpecies); strong.Sort(System.StringComparer.Ordinal);
            foreach (var id in strong) if (!r.Contains(id) && MonsterCatalog.Get(id) != null) r.Add(id);
            return r;
        }
        /// <summary>오늘 연 자리 기록(SaveData.GatheredSpots)에서 덤불 자리(0~49)와 겹치지 않게 50부터 쓴다.</summary>
        public const int SpotIndexBase = 50;

        /// <summary>여는 데 필요한 능력. 바위는 능력 대신 힘이라 None.</summary>
        public static CompanionAbility AbilityFor(GateKind k)
        {
            switch (k)
            {
                case GateKind.Burrow: return CompanionAbility.Clue;
                case GateKind.HighNest: return CompanionAbility.Reach;
                case GateKind.DeepMud: return CompanionAbility.Swamp;
                case GateKind.Hive: return CompanionAbility.Calm;
                default: return CompanionAbility.None;
            }
        }

        /// <summary>
        /// 그 능력 말고도 열 수 있는 두 번째 능력. 깊은 진흙은 물을 건너는 갈대수달(Wade)도, 무거운 바위는 미는 바위게(Push)도 연다.
        /// 없으면 None.
        /// </summary>
        public static CompanionAbility AltAbilityFor(GateKind k)
        {
            switch (k)
            {
                case GateKind.DeepMud: return CompanionAbility.Wade;
                case GateKind.Boulder: return CompanionAbility.Push;
                default: return CompanionAbility.None;
            }
        }

        public static bool CanOpen(GateKind k, PartyInfo party)
        {
            var alt = AltAbilityFor(k);
            if (alt != CompanionAbility.None && party.Abilities.Contains(alt)) return true;
            if (k == GateKind.Boulder)
            {
                if (!BoulderNeedsStrongSpecies) return party.MaxAttack >= BoulderStrength;
                foreach (var id in party.Species) if (CanPushBoulder(id, CompanionAbility.None)) return true;
                return false;
            }
            return party.Abilities.Contains(AbilityFor(k));
        }

        /// <summary>이 능력을 가진 괴물 종 Id(안내 글에 "버섯두꺼비 같은 동료"로 이름을 보여 주려고).</summary>
        public static List<string> SpeciesWith(CompanionAbility a)
        {
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            var r = new List<string>();
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!s.IsFierce && s.Ability == a) r.Add(id);
            }
            return r;
        }

        /// <summary>높은 둥지 그림 종류(갈래 나무·옆가지 끝·부러진 고목). 사용자가 셋 다 쓰기로 함.</summary>
        public static readonly string[] NestKeys = { "gate.nest", "gate.nest2", "gate.nest3" };

        /// <summary>
        /// 자리별 그림 키. 높은 둥지는 자리(타일)에 따라 세 그림 중 하나를 고른다.
        /// 자리로 고르니 같은 맵(같은 씨앗)이면 늘 같은 그림이다(버그 재현용, 작업 규칙 10번).
        /// </summary>
        public static string SpriteKey(GateKind k, int x, int y)
        {
            if (k != GateKind.HighNest) return SpriteKey(k);
            int h = (x * 7 + y * 13) % NestKeys.Length;
            if (h < 0) h += NestKeys.Length;
            return NestKeys[h];
        }

        public static string SpriteKey(GateKind k)
        {
            switch (k)
            {
                case GateKind.Burrow: return "gate.burrow";
                case GateKind.HighNest: return "gate.nest";
                case GateKind.DeepMud: return "gate.mud";
                case GateKind.Hive: return "gate.hive";
                default: return "gate.boulder";
            }
        }

        /// <summary>
        /// 지나갈 수 없는 칸 수(가로, 자리 칸을 가운데로). 보이는 모양에 맞춘다(작업 규칙 10번):
        /// 흙더미는 넘어갈 수 있고, 나무 줄기·그루터기는 한 칸, 바위는 두 칸, 진흙 웅덩이는 세 칸.
        /// </summary>
        public static int Footprint(GateKind k)
        {
            switch (k)
            {
                case GateKind.Burrow: return 0;
                case GateKind.DeepMud: return 3;
                case GateKind.Boulder: return 2;
                default: return 1;
            }
        }

        /// <summary>자리 칸과 막히는 칸 목록.</summary>
        public static List<GridPoint> BlockedCells(GateSpot g)
        {
            var r = new List<GridPoint>();
            int n = Footprint(g.Kind);
            int x0 = g.At.X - (n - 1) / 2;
            for (int i = 0; i < n; i++) r.Add(new GridPoint(x0 + i, g.At.Y));
            return r;
        }

        public static bool OpenedToday(SaveData save, HabitatId h, int gateIndex)
        {
            return VillageRules.IsSpotGathered(save, h, SpotIndexBase + gateIndex);
        }

        /// <summary>
        /// 막힌 자리를 연다: 오늘 연 것으로 적고 보상을 창고·멜·알에 넣는다. 오늘 이미 열었으면 null.
        /// 능력 검사는 부르는 쪽이 CanOpen으로 먼저 한다.
        /// </summary>
        public static GateReward Open(SaveData save, HabitatId h, int gateIndex, GateKind k, IRandom random)
        {
            if (!VillageRules.MarkSpot(save, h, SpotIndexBase + gateIndex)) return null;
            var r = new GateReward();
            var mats = BuildingRules.MaterialsOf(h);
            switch (k)
            {
                case GateKind.Burrow:
                    // 묻어 둔 것: 누가 숨긴 멜 몇 닢과 그 서식지 재료
                    r.Coins = 4 + (int)(random.NextDouble() * 4);
                    Add(r, mats[(int)(random.NextDouble() * mats.Length)], 2);
                    break;
                case GateKind.HighNest:
                    r.EggSpecies = NestEgg(h, random);
                    if (r.EggSpecies != null && LabiGrowthRules.HasEggRoom(save))
                    {
                        var s = MonsterCatalog.Get(r.EggSpecies);
                        save.Eggs.Add(new EggData { SpeciesId = s.Id, Hp = s.BaseHp, Attack = s.BaseAttack, Speed = s.BaseSpeed });
                    }
                    else
                    {
                        // 목장이나 둥지가 가득 차면 알은 두고 둥지 재료만(알을 깨뜨리지 않게)
                        r.EggSpecies = null;
                        Add(r, CraftMaterial.Reed, 2);
                        Add(r, CraftMaterial.Wood, 1);
                    }
                    break;
                case GateKind.DeepMud:
                    Add(r, CraftMaterial.Moss, 2);
                    Add(r, CraftMaterial.Reed, 2);
                    break;
                case GateKind.Hive:
                    // 꿀은 마을에 팔아 멜로
                    r.Coins = 8 + (int)(random.NextDouble() * 5);
                    break;
                default:
                    Add(r, CraftMaterial.Stone, 3);
                    if (random.NextDouble() < 0.35) Add(r, CraftMaterial.Fang, 1);
                    break;
            }
            save.Coins += r.Coins;
            foreach (var m in r.Materials) save.AddMaterial(m.Kind, m.Amount);
            return r;
        }

        /// <summary>둥지 알: 그 서식지에 사는 흔한 괴물(드문·사나운 괴물은 빼고). 없으면 null.</summary>
        public static string NestEgg(HabitatId h, IRandom random)
        {
            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            var pool = new List<string>();
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (s.IsFierce || s.IsRare || System.Array.IndexOf(s.Habitats, h) < 0) continue;
                pool.Add(id);
            }
            if (pool.Count == 0) return null;
            return pool[(int)(random.NextDouble() * pool.Count)];
        }

        private static void Add(GateReward r, CraftMaterial m, int n)
        {
            r.Materials.Add(new MaterialCost(m, n));
        }
    }
}
