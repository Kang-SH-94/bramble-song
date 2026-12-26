// 역할: 마을 화면에 쓰는 글자를 번역표 키로 꺼낸다. 표에 아직 없으면 한국어 기본 글자를 쓴다.
// 붙이는 곳: 없음 (정적 도구). 괴물·악기·재료 이름 키는 번역표(Strings.txt) 약속을 따른다.
using BrambleSong.Logic;

namespace BrambleSong.Village
{
    public static class VillageText
    {
        public static string Get(string key, string korean)
        {
            return Hud.Text(key, korean);
        }

        public static string Format(string key, string korean, params object[] args)
        {
            return Hud.Format(key, korean, args);
        }

        public static string BuildingName(BuildingId b)
        {
            switch (b)
            {
                case BuildingId.Ranch: return Get(BuildingRules.NameKey(b), "목장");
                case BuildingId.Workshop: return Get(BuildingRules.NameKey(b), "악기 공방");
                case BuildingId.Nursery: return Get(BuildingRules.NameKey(b), "부화장");
                case BuildingId.Stage: return Get(BuildingRules.NameKey(b), "무대");
                default: return Get(BuildingRules.NameKey(b), b.ToString());
            }
        }

        /// <summary>레벨별 효과 한 줄. 숫자는 BuildingRules에서 꺼내 넣어 표와 어긋나지 않게 한다. 이미 만든 악기는 말하지 않는다.</summary>
        public static string Effect(BuildingId b, int level, SaveData save)
        {
            string key = VillageRules.EffectKey(b, level, save);
            if (level <= 0) return Get("building.effect.none", "아직 짓지 않았어요");
            switch (b)
            {
                case BuildingId.Ranch:
                    return Format(key, level == 1 ? "라비 {0}마리, 건초·꽃밭 쉼터" : level == 2 ? "라비 {0}마리, 물·그늘 쉼터 열림" : "라비 {0}마리, 바위·등불 쉼터 열림",
                        BuildingRules.RanchCapacity(level));
                case BuildingId.Workshop:
                    return Get(key, level == 1 ? "나무 악기 소리" : level == 2 ? "전자 악기 소리 열림" : "신시사이저 소리 열림");
                case BuildingId.Nursery:
                    return Format(key, level == 1 ? "같은 종 두 마리로 알을 얻어요" : "루미가 나올 확률 +{0}%",
                        UnityEngine.Mathf.RoundToInt((float)(BuildingRules.VariantBonus(level) * 100)));
                case BuildingId.Stage:
                    return Format(key, "라비 악단 {0}자리", BandRules.SeatCount(level));
            }
            return key;
        }

        public static string MaterialName(CraftMaterial m)
        {
            string ko = m == CraftMaterial.Wood ? "나무" : m == CraftMaterial.Reed ? "갈대" : m == CraftMaterial.Stone ? "돌" : m == CraftMaterial.Moss ? "이끼"
                : m == CraftMaterial.Down ? "솜털" : m == CraftMaterial.Scale ? "비늘" : m == CraftMaterial.SongCrystal ? "노래 결정" : "송곳니";
            return Get(VillageRules.MaterialNameKey(m), ko);
        }

        public static string InstrumentName(Instrument i)
        {
            string ko = i == Instrument.Flute ? "피리" : i == Instrument.Drum ? "북" : "하프";
            return Get("instrument." + i.ToString().ToLowerInvariant() + ".name", ko);
        }

        public static string FoodName(Food f)
        {
            string ko = f == Food.Meat ? "고기" : f == Food.Berry ? "열매" : "꿀";
            return Get("food." + f.ToString().ToLowerInvariant() + ".name", ko);
        }

        /// <summary>괴물 이름. 번역표 키(monster.&lt;id&gt;.name)가 아직 없으면 시험판 3의 이름을 쓴다.</summary>
        public static string MonsterName(string speciesId)
        {
            var spec = MonsterCatalog.Get(speciesId);
            string key = spec != null ? spec.NameKey : "monster." + speciesId + ".name";
            return Get(key, KoreanMonsterName(speciesId));
        }

        private static string KoreanMonsterName(string id)
        {
            switch (id)
            {
                case "mouse": return "솜털쥐";
                case "fox": return "가시여우";
                case "bird": return "바람참새";
                case "bear": return "꿀곰";
                case "toad": return "버섯두꺼비";
                case "bat": return "동굴박쥐";
                case "turtle": return "이끼거북";
                case "deer": return "반딧불사슴";
                case "wolf": return "그림자늑대";
                case "boar": return "성난 멧돼지";
                case "snake": return "가시뱀";
                default: return id;
            }
        }

        public static string UpgradeReason(UpgradeResult r)
        {
            switch (r)
            {
                case UpgradeResult.MaxLevel: return Get("village.reason.max_level", "가장 높은 레벨이에요");
                case UpgradeResult.NotEnoughCoins: return Get("village.reason.coins", "멜이 모자라요");
                case UpgradeResult.NotEnoughMaterials: return Get("village.reason.materials", "재료가 모자라요. 서식지에서 주워 와요");
                case UpgradeResult.NeedsWorkshop: return Get("village.reason.workshop", "악기 공방을 먼저 지어요");
                case UpgradeResult.AlreadyOwned: return Get("village.reason.owned", "이미 가지고 있어요");
                case UpgradeResult.NeedsLevel: return Get("village.reason.level", "목동 레벨이 더 높아야 해요");
                default: return string.Empty;
            }
        }

        /// <summary>
        /// 이유 글. 재료가 모자라면 무슨 재료를 어디서 구하는지까지 알려 준다(테스트 지적: 북에 쓸 돌이 어디서 나오는지 몰랐다).
        /// 저장 값이 바뀔 때만 불린다(창이 글을 만들어 둔다).
        /// </summary>
        public static string UpgradeReason(UpgradeResult r, CostView cost)
        {
            if (r != UpgradeResult.NotEnoughMaterials || cost == null) return UpgradeReason(r);
            if (cost.FirstShortMaterial != null) return MaterialReason(cost.FirstShortMaterial.Value);
            return cost.FirstShortPart != null ? PartReason(cost.FirstShortPart.Value) : UpgradeReason(r);
        }

        /// <summary>드는 것 한 칸의 설명: 모자라면 어디서 얻는지, 넉넉하면 이름과 수.</summary>
        public static string CostReason(CostView cost, int i)
        {
            if (cost.Enough[i]) return cost.Texts[i];
            if (cost.MaterialOf[i] != null) return MaterialReason(cost.MaterialOf[i].Value);
            if (cost.PartOf[i] != null) return PartReason(cost.PartOf[i].Value);
            return cost.Icons[i] == VillageGui.CoinIcon ? UpgradeReason(UpgradeResult.NotEnoughCoins) : cost.Texts[i];
        }

        /// <summary>모자란 목장 부품: 줍는 것이 아니라 라비에게 일을 맡겨 만든다.</summary>
        private static string PartReason(RanchPart p)
        {
            return Format("village.reason.part", "{0}이(가) 모자라요. 목장 '일 맡기기'에서 라비가 만들어요", Get(RanchWorkRules.PartNameKey(p), p.ToString()));
        }

        private static string MaterialReason(CraftMaterial m)
        {
            // 목장에서만 나는 재료(솜털·비늘·노래 결정)는 어떤 등급 라비를 목장에 두면 되는지 알려 준다.
            if (CraftMaterials.IsRanchOnly(m))
                return Format("village.reason.material_ranch", "{0}이(가) 모자라요. 목장에 ★{1} 이상 라비를 두면 만들어요", MaterialName(m), RanchProduceRules.MinGradeFor(m));
            var where = BuildingRules.HabitatsWith(m);
            if (where.Length == 0)
                return Format("village.reason.material_fierce", "{0}이(가) 모자라요. 사나운 라비를 지치게 하면 얻어요", MaterialName(m));
            string names = "";
            for (int i = 0; i < where.Length; i++) names += (i > 0 ? " · " : "") + BrambleSong.HintText.HabitatName(where[i]);
            return Format("village.reason.material_where", "{0}이(가) 모자라요. {1}에서 주워 와요", MaterialName(m), names);
        }

        /// <summary>암수 기호. 색으로만 나누지 않게 이름 곁에 늘 기호를 적는다. 정하지 않은 라비(우두머리·전설)는 빈 글.</summary>
        public static string GenderMark(LabiGender g)
        {
            return g == LabiGender.Male ? "♂" : g == LabiGender.Female ? "♀" : "";
        }

        /// <summary>목록에 적는 라비 이름: 이름 + 암수 기호 + 루미 별.</summary>
        public static string LabiName(MonsterInstance m)
        {
            string mark = GenderMark(m.Gender);
            return MonsterName(m.SpeciesId) + (mark.Length > 0 ? " " + mark : "") + (m.IsVariant ? " ★" : "");
        }

        public static string BreedReason(BreedCheck r)
        {
            switch (r)
            {
                case BreedCheck.NoNursery: return Get("village.reason.no_nursery", "부화장을 먼저 지어요");
                case BreedCheck.RanchFull: return Get("village.reason.ranch_full", "목장이 가득 찼어요 (알도 자리를 차지해요)");
                case BreedCheck.NotAPair: return Get("village.reason.not_pair", "같은 종 두 마리를 골라요");
                case BreedCheck.SameGender: return Get("village.reason.same_gender", "수컷과 암컷이 한 마리씩 있어야 해요");
                case BreedCheck.StillKid: return Get("village.reason.still_kid", "아직 자라는 중이에요. 다 크면 짝을 지을 수 있어요");
                case BreedCheck.RestingToday: return Get("village.reason.bred_today", "오늘은 이미 알을 품었어요. 내일 다시 할 수 있어요");
                case BreedCheck.NestsFull: return Format("village.reason.nests_full", "둥지가 가득 찼어요. 알은 {0}개까지 품을 수 있어요", LabiGrowthRules.MaxEggs);
                case BreedCheck.NeverPairs: return Get("village.reason.never_pairs", "이 라비는 짝을 짓지 않아요");
                case BreedCheck.NotEnoughCoins: return Get("village.reason.coins", "멜이 모자라요");
                default: return string.Empty;
            }
        }
    }
}
