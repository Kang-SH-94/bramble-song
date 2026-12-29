// 역할: 목장 산물 규칙. 목장에 둔 라비가 멜 대신 매일 아침 종류·등급에 맞는 재료를 낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). DayFlow.EndDay가 날짜를 넘기기 전에 Collect를 부르고, 목장·오두막 창은 Tonight로 미리 보여 준다.
// 왜: 사용자 결정(12-17) — 목장 라비는 종류마다 다른 재료를 만들고, 높은 등급은 새 재료(솜털·비늘·노래 결정)나 더 많이 준다.
//     예전의 하루 멜 수입(RanchRules.DailyIncome)과 아침 선물(RanchGiftRules)을 이 한 곳으로 합쳤다.
// 참고: 팰월드 목장(팰마다 정해진 산물), 슬라임 랜처(종마다 다른 산물, 귀한 종일수록 값짐), 스타듀 밸리(잘 돌보면 더 나옴).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>한 라비의 하루 산물: 첫 재료(보너스가 붙는 쪽) + 덤 재료(없을 수 있음).</summary>
    public struct RanchProduce
    {
        public CraftMaterial Main;
        public int MainAmount;
        public CraftMaterial Extra;
        /// <summary>0이면 덤 재료 없음.</summary>
        public int ExtraAmount;

        public RanchProduce(CraftMaterial main, int mainAmount, CraftMaterial extra = CraftMaterial.Wood, int extraAmount = 0)
        {
            Main = main; MainAmount = mainAmount; Extra = extra; ExtraAmount = extraAmount;
        }
    }

    /// <summary>한 라비가 밤사이 가져온 것과 덤이 붙은 까닭. 아침 창이 "누가 왜 가져왔는지"를 보여 줄 때 쓴다.</summary>
    public struct RanchGift
    {
        public string SpeciesId;
        public bool IsVariant;
        /// <summary>덤 +1이 붙은 까닭: 기분 좋음 / 오늘 먹이를 먹음 (변종이면 IsVariant).</summary>
        public bool Happy, Fed;
        public RanchProduce Made;

        /// <summary>이 재료를 가져왔는지.</summary>
        public bool Brought(CraftMaterial m)
        {
            return (Made.MainAmount > 0 && Made.Main == m) || (Made.ExtraAmount > 0 && Made.Extra == m);
        }
    }

    public static class RanchProduceRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 목장 라비가 아무것도 내지 않는다.</summary>
        public static readonly bool Enabled = true;

        // 종류별 기본 산물(사용자 승인 표 12-17). 앞 재료가 첫 재료라 기분 좋음·변종·먹이 보너스가 여기에 붙는다.
        // 새 종을 더하면 이 표에도 넣는다(테스트 EveryTameableSpeciesHasProduce). 표에 없으면 등급으로 정한 기본값을 쓴다.
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static Dictionary<string, RanchProduce> table;

        private static Dictionary<string, RanchProduce> Table
        {
            get
            {
                if (table != null) return table;
                var t = new Dictionary<string, RanchProduce>();
                // ★1: 기본 재료 1개
                t["mouse"] = P(CraftMaterial.Reed, 1);
                t["squirrel"] = P(CraftMaterial.Wood, 1);
                t["snail"] = P(CraftMaterial.Moss, 1);
                t["moth"] = P(CraftMaterial.Moss, 1);
                t["mole"] = P(CraftMaterial.Stone, 1);
                t["butterfly"] = P(CraftMaterial.Reed, 1);
                // ★2: 기본 재료 2개
                t["fox"] = P(CraftMaterial.Wood, 2);
                t["bird"] = P(CraftMaterial.Reed, 2);
                t["bat"] = P(CraftMaterial.Stone, 2);
                t["toad"] = P(CraftMaterial.Moss, 2);
                t["otter"] = P(CraftMaterial.Reed, 2);
                t["hedgehog"] = P(CraftMaterial.Wood, 2);
                t["newt"] = P(CraftMaterial.Moss, 2);
                t["carp"] = P(CraftMaterial.Stone, 2);
                // ★3: 새 재료(솜털·비늘) 1 + 기본 1
                t["bear"] = P(CraftMaterial.Down, 1, CraftMaterial.Wood, 1);
                t["turtle"] = P(CraftMaterial.Scale, 1, CraftMaterial.Moss, 1);
                t["owl"] = P(CraftMaterial.Down, 1, CraftMaterial.Wood, 1);
                t["sheep"] = P(CraftMaterial.Down, 1, CraftMaterial.Reed, 1);
                t["crab"] = P(CraftMaterial.Scale, 1, CraftMaterial.Stone, 1);
                t["raccoon"] = P(CraftMaterial.Down, 1, CraftMaterial.Stone, 1);
                // ★4: 노래 결정 1 + 하나 더
                t["deer"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["wolf"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["rabbit"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["lizard"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Scale, 1);
                t["wisp"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Moss, 2);
                // ★5: 사나운 라비는 송곳니 2 + 결정 1, 전설 노래새는 결정 2 + 솜털 1
                foreach (var id in new[] { "boar", "snake", "hawk", "bison", "panther", "croc" })
                    t[id] = P(CraftMaterial.Fang, 2, CraftMaterial.SongCrystal, 1);
                t["songbird"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Down, 1);
                // 흔적 우두머리: 그 등급 표를 따르고, ★6 주인은 노래 결정 2 + 비늘 1(사용자 승인 표 12-17의 ★6 칸)
                t["flowerbadger"] = P(CraftMaterial.Down, 1, CraftMaterial.Wood, 1);
                t["mistheron"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["mooncatfish"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Moss, 1);
                t["crystalpangolin"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Scale, 1);
                // 별빛 숲 라비(12-20): 같은 등급 표를 따른다. ★6 전설은 노래 결정 2 + 하나.
                t["ladybug"] = P(CraftMaterial.Reed, 2);
                t["starcat"] = P(CraftMaterial.Wood, 2);
                t["kiwi"] = P(CraftMaterial.Down, 1, CraftMaterial.Reed, 1);
                t["chameleon"] = P(CraftMaterial.Scale, 1, CraftMaterial.Wood, 1);
                t["sloth"] = P(CraftMaterial.Down, 1, CraftMaterial.Moss, 1);
                t["cometbird"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["tapir"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["rhino"] = P(CraftMaterial.Fang, 2, CraftMaterial.SongCrystal, 1);
                t["scorpion"] = P(CraftMaterial.Fang, 2, CraftMaterial.SongCrystal, 1);
                t["elk"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Down, 1);
                t["skymanta"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Scale, 1);
                t["ursa"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Down, 1);
                t["galaxyturtle"] = P(CraftMaterial.SongCrystal, 2, CraftMaterial.Scale, 1);
                // 동물이 아닌 라비(12-28)
                t["dandelion"] = P(CraftMaterial.Reed, 1);
                t["catkin"] = P(CraftMaterial.Wood, 1);
                t["mushtrio"] = P(CraftMaterial.Down, 1, CraftMaterial.Moss, 1);
                t["echoling"] = P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
                t["geode"] = P(CraftMaterial.Scale, 1, CraftMaterial.Stone, 1);
                t["konpeito"] = P(CraftMaterial.Stone, 2);
                t["crackle"] = P(CraftMaterial.Scale, 1, CraftMaterial.Wood, 1);
                table = t;
                return table;
            }
        }

        /// <summary>표에 그 종이 있는지(테스트용).</summary>
        public static bool HasEntry(string speciesId) { return Table.ContainsKey(speciesId); }

        /// <summary>그 종의 하루 기본 산물(보너스 전).</summary>
        public static RanchProduce BaseOf(MonsterSpec spec)
        {
            RanchProduce p;
            if (Table.TryGetValue(spec.Id, out p)) return p;
            // 표에 없는 새 종: 등급으로 정한다(고향 서식지의 첫 재료).
            var home = spec.Habitats.Length > 0 ? BuildingRules.MaterialsOf(spec.Habitats[0])[0] : CraftMaterial.Fang;
            if (spec.Grade <= 1) return P(home, 1);
            if (spec.Grade == 2) return P(home, 2);
            if (spec.Grade == 3) return P(CraftMaterial.Down, 1, home, 1);
            if (spec.Grade == 4) return P(CraftMaterial.SongCrystal, 1, CraftMaterial.Down, 1);
            return P(CraftMaterial.Fang, 2, CraftMaterial.SongCrystal, 1);
        }

        /// <summary>그 재료를 만드는 가장 낮은 라비 등급(건물 창 "★3 이상 라비를 두면" 안내).</summary>
        public static int MinGradeFor(CraftMaterial m)
        {
            return m == CraftMaterial.SongCrystal ? 4 : m == CraftMaterial.Down || m == CraftMaterial.Scale ? 3 : 1;
        }

        /// <summary>오늘 먹이를 먹은 라비가 다음 아침에 더 만드는 재료 수(목장 창 글도 이 값을 쓴다).</summary>
        public const int FedBonus = 1;
        /// <summary>기분 좋은 라비(좋아하는 쉼터가 있거나 저녁 연주를 들음)가 더 만드는 재료 수(넓히기 화면 글도 이 값을 쓴다).</summary>
        public const int HappyBonus = 1;

        /// <summary>
        /// 이 라비가 오늘 밤 낼 산물. 기분 좋음(좋아하는 구역·저녁 연주), 변종, 오늘 먹이를 먹음 — 각각 첫 재료 +1(좋아하는 먹이면 먹이 몫 +2).
        /// </summary>
        public static RanchProduce Of(MonsterInstance m, MonsterSpec spec, bool isHappy, int today)
        {
            var p = BaseOf(spec);
            if (isHappy) p.MainAmount += HappyBonus;
            if (m.IsVariant) p.MainAmount++;
            if (m.LastFedDay == today) p.MainAmount += FedBonus + (m.LastFedFavorite && RanchRules.FavoriteFoodEnabled ? RanchRules.FavoriteExtra : 0);
            return p;
        }

        /// <summary>
        /// 오늘 밤 목장 전체 산물을 재료 번호별로 counts에 더한다(창고에는 안 넣음). 합계를 돌려준다.
        /// 목장 창·오두막 창의 "내일 아침" 미리 보기와 Collect가 같은 계산을 쓴다.
        /// </summary>
        public static int Tonight(SaveData save, int[] counts)
        {
            return Tonight(save, counts, null);
        }

        /// <summary>위와 같은 계산에, 라비마다 무엇을 왜 가져왔는지도 gifts에 적는다(null이면 안 적음).</summary>
        public static int Tonight(SaveData save, int[] counts, List<RanchGift> gifts)
        {
            if (!Enabled) return 0;
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            int total = 0;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null) continue;
                bool happy = SerenadeRules.IsHappy(save, spec, areas);
                var p = Of(m, spec, happy, save.Day);
                if (gifts != null) gifts.Add(new RanchGift { SpeciesId = m.SpeciesId, IsVariant = m.IsVariant, Happy = happy, Fed = m.LastFedDay == save.Day, Made = p });
                total += Add(counts, p.Main, p.MainAmount) + Add(counts, p.Extra, p.ExtraAmount);
            }
            return total;
        }

        /// <summary>날짜를 넘기기 전에 부른다: 오늘 밤 산물을 창고에 넣고 counts(아침 소식용)에 더한다. 합계를 돌려준다.</summary>
        public static int Collect(SaveData save, int[] counts)
        {
            return Collect(save, counts, null);
        }

        /// <summary>위와 같고, 라비마다 가져온 것도 gifts에 적는다(아침 창의 까닭 설명용).</summary>
        public static int Collect(SaveData save, int[] counts, List<RanchGift> gifts)
        {
            var got = new int[CraftMaterials.Count];
            int total = Tonight(save, got, gifts);
            for (int i = 0; i < got.Length; i++)
            {
                if (got[i] == 0) continue;
                save.AddMaterial((CraftMaterial)i, got[i]);
                if (counts != null && i < counts.Length) counts[i] += got[i];
            }
            return total;
        }

        /// <summary>재료 번호별 개수에서 가장 많은 재료(목장·오두막 칸 아이콘). 모두 0이면 나무.</summary>
        public static CraftMaterial Most(int[] counts)
        {
            int best = 0;
            for (int i = 1; i < counts.Length; i++) if (counts[i] > counts[best]) best = i;
            return (CraftMaterial)best;
        }

        private static int Add(int[] counts, CraftMaterial m, int amount)
        {
            if (amount <= 0) return 0;
            if (counts != null && (int)m < counts.Length) counts[(int)m] += amount;
            return amount;
        }

        private static RanchProduce P(CraftMaterial main, int amount, CraftMaterial extra = CraftMaterial.Wood, int extraAmount = 0)
        {
            return new RanchProduce(main, amount, extra, extraAmount);
        }
    }
}
