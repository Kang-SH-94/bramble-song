// 역할: 마을 건물 효과를 다른 규칙(포획, 번식, 재료 줍기, 마을 화면)에 이어 주는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 값 표는 BuildingRules에 있고, 여기서는 "지금 저장 상태로 무엇을 할 수 있는지"만 판단한다.
// 포획·번식·서식지·마을 화면은 이 함수를 불러 목장 자리, 부화장, 재료 자리를 확인한다. 직접 계산하지 않는다.
namespace BrambleSong.Logic
{
    public enum BreedCheck
    {
        Ok = 0,
        NoNursery = 1,     // 부화장을 아직 안 지었다
        RanchFull = 2,     // 목장(품은 알 포함)이 가득 찼다
        NotAPair = 3,      // 같은 종 두 마리가 아니다
        NotEnoughCoins = 4,
        SameGender = 5,    // 같은 종이지만 둘 다 수컷이거나 둘 다 암컷이다
        StillKid = 6,      // 아직 자라는 새끼가 있다
        RestingToday = 7,  // 오늘 이미 짝짓기를 한 라비가 있다
        NestsFull = 9,     // 둥지가 모두 찼다(LabiGrowthRules.MaxEggs)
        NeverPairs = 8,    // 우두머리·전설은 짝을 짓지 않는다
    }

    public static class VillageRules
    {
        /// <summary>첫 버전에서 마을에 보이는 건물. 나머지(먹이 창고, 훈련장, 망루)는 업데이트로 연다.</summary>
        public static readonly BuildingId[] FirstVersionBuildings = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery };

        /// <summary>
        /// 마을에 그리고 짓는 건물: 첫 버전 셋 + 무대(하모니 밴드, 기능 스위치 BandRules.Enabled).
        /// 무대는 성장 필수 건물이 아니라 즐길 거리라 FirstVersionBuildings(성장 균형 테스트 기준)에는 넣지 않는다.
        /// </summary>
        public static readonly BuildingId[] VisibleBuildings = BandRules.Enabled
            ? new[] { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage }
            : new[] { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery };

        /// <summary>공방에서 만들 수 있는 악기 (피리는 처음부터 있다).</summary>
        public static readonly Instrument[] CraftableInstruments = { Instrument.Drum, Instrument.Harp };

        // ---------- 목장 ----------

        public static int RanchCapacity(SaveData save)
        {
            return BuildingRules.RanchCapacity(save.LevelOf(BuildingId.Ranch));
        }

        /// <summary>
        /// 목장에 한 마리 더 들일 수 있는지. 친해지기·길들이기 결과를 목장에 넣기 전에 부른다.
        /// 품은 알도 다음 날 목장에 들어오므로 자리를 미리 잡은 것으로 센다(알이 깨면서 넘치지 않게).
        /// </summary>
        public static bool HasRanchRoom(SaveData save)
        {
            return save.Ranch.Count + save.Eggs.Count < RanchCapacity(save);
        }

        /// <summary>
        /// 마을 출구에서 "목장이 가득 찼어요" 경고를 띄울지. 가득 차 있고 아직 이번에 경고하지 않았으면 true.
        /// 한 번 경고한 뒤 다시 출구로 가면 그대로 나간다(재료만 모으러 갈 수도 있으니 막지는 않는다).
        /// </summary>
        public static bool ExitNeedsRanchWarning(SaveData save, bool alreadyWarned)
        {
            return !alreadyWarned && !HasRanchRoom(save);
        }

        /// <summary>이 구역이 열리는 목장 레벨. 어느 레벨에서도 안 열리면 0.</summary>
        public static int RanchLevelFor(RanchArea area)
        {
            for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                if (BuildingRules.OpenAreas(lv).Contains(area)) return lv;
            return 0;
        }

        // ---------- 부화장 ----------

        /// <summary>번식 버튼을 흐리게 할지, 안 되면 왜 안 되는지 화면에 알릴 때 쓴다.</summary>
        public static BreedCheck CheckBreed(SaveData save, MonsterInstance a, MonsterInstance b)
        {
            if (!BuildingRules.CanBreed(save.LevelOf(BuildingId.Nursery))) return BreedCheck.NoNursery;
            if (a == null || b == null || a.Id == b.Id || a.SpeciesId != b.SpeciesId) return BreedCheck.NotAPair;
            if (LabiGrowthRules.Enabled)
            {
                if (!LabiGrowthRules.CanPair(a.SpeciesId)) return BreedCheck.NeverPairs;
                if (LabiGrowthRules.IsKid(a) || LabiGrowthRules.IsKid(b)) return BreedCheck.StillKid;
                if (a.Gender != LabiGender.None && a.Gender == b.Gender) return BreedCheck.SameGender;
                if (LabiGrowthRules.BredToday(save, a) || LabiGrowthRules.BredToday(save, b)) return BreedCheck.RestingToday;
            }
            if (!HasRanchRoom(save)) return BreedCheck.RanchFull;
            if (!LabiGrowthRules.HasEggRoom(save)) return BreedCheck.NestsFull;
            if (save.Coins < RanchRules.BreedCost) return BreedCheck.NotEnoughCoins;
            return BreedCheck.Ok;
        }

        /// <summary>조건이 맞으면 알을 만들어 save.Eggs에 넣는다. 알은 하루가 끝날 때(DayFlow.EndDay) 깬다.</summary>
        public static BreedCheck Breed(SaveData save, MonsterInstance a, MonsterInstance b)
        {
            var check = CheckBreed(save, a, b);
            if (check != BreedCheck.Ok) return check;
            int coins = save.Coins;
            save.Eggs.Add(RanchRules.Breed(a, b, ref coins));
            save.Coins = coins;
            a.LastBredDay = b.LastBredDay = save.Day;
            return BreedCheck.Ok;
        }

        // ---------- 짓기 ----------

        /// <summary>
        /// 값을 내지 않고 레벨을 올릴 수 있는지만 본다. 마을 화면에서 버튼을 흐리게 하고 이유를 적을 때 쓴다.
        /// Done이면 올릴 수 있다는 뜻이다.
        /// </summary>
        public static UpgradeResult CheckUpgrade(SaveData save, BuildingId b)
        {
            var cost = BuildingRules.CostToReach(b, save.LevelOf(b) + 1);
            if (cost == null) return UpgradeResult.MaxLevel;
            if (save.Coins < cost.Coins) return UpgradeResult.NotEnoughCoins;
            if (!BuildingRules.HasItems(save, cost)) return UpgradeResult.NotEnoughMaterials;
            return UpgradeResult.Done;
        }

        /// <summary>악기 만들기 가능 여부(값을 내지 않음). Done이면 만들 수 있다.</summary>
        public static UpgradeResult CheckCraft(SaveData save, Instrument i)
        {
            if (save.OwnedInstruments.Contains(i)) return UpgradeResult.AlreadyOwned;
            var gate = BuildingRules.InstrumentGate(save, i);
            if (gate != UpgradeResult.Done) return gate;
            var cost = BuildingRules.InstrumentCost(i);
            if (save.Coins < cost.Coins) return UpgradeResult.NotEnoughCoins;
            if (!BuildingRules.HasItems(save, cost)) return UpgradeResult.NotEnoughMaterials;
            return UpgradeResult.Done;
        }

        /// <summary>레벨별 효과 한 줄 설명의 번역표 키 (예: building.ranch.effect.2). 0레벨은 "아직 안 지음".</summary>
        public static string EffectKey(BuildingId b, int level)
        {
            return "building." + b.ToString().ToLowerInvariant() + ".effect." + level;
        }

        /// <summary>
        /// 저장 상태에 맞춘 효과 설명 키. 공방은 그 레벨에 만드는 악기를 이미 가졌으면 악기 말을 뺀 글(….owned)을 쓴다.
        /// 왜: 북을 가졌는데 "다음: 북을 만들 수 있어요"가 나왔다(12-25에 하프와 북의 공방 레벨을 바꾸기 전에 북을 만든 저장, 만든 뒤의 "지금" 줄도 같다).
        /// </summary>
        public static string EffectKey(BuildingId b, int level, SaveData save)
        {
            string key = EffectKey(b, level);
            if (b != BuildingId.Workshop) return key;
            bool any = false;
            foreach (var i in CraftableInstruments)
            {
                if (BuildingRules.WorkshopLevelFor(i) != level) continue;
                if (!save.OwnedInstruments.Contains(i)) return key;
                any = true;
            }
            return any ? key + ".owned" : key;
        }

        /// <summary>만들 수 있는 악기를 모두 가졌는지(상점의 "악기는 공방에서 만들어요" 안내를 쉬게 할 때).</summary>
        public static bool OwnsAllInstruments(SaveData save)
        {
            foreach (var i in CraftableInstruments) if (!save.OwnedInstruments.Contains(i)) return false;
            return true;
        }

        /// <summary>위 정보 줄의 날짜 아이콘 그림 키 (Art/Source/Shared/icons_hud.txt).</summary>
        public const string HudDayIconKey = "icon.hud.day";
        /// <summary>도감 아이콘 그림 키 (결과 창 "도감 단서" 카드).</summary>
        public const string HudDexIconKey = "icon.hud.dex";

        /// <summary>위 정보 줄의 재료 아이콘 그림 키 (Art/Source/Shared/icons_hud.txt). 바닥에 떨어진 재료 그림(material.*)보다 아이콘으로 또렷하게 그린 두 배 그림.</summary>
        public static string MaterialHudIconKey(CraftMaterial m)
        {
            return "icon.mat." + m.ToString().ToLowerInvariant();
        }

        public static string MaterialNameKey(CraftMaterial m)
        {
            return "material." + m.ToString().ToLowerInvariant() + ".name";
        }

        // ---------- 재료 줍기 ----------

        /// <summary>오늘 이 서식지의 이 자리를 이미 주웠는지. 서식지 장면은 주운 자리에 재료를 놓지 않는다.</summary>
        public static bool IsSpotGathered(SaveData save, HabitatId habitat, int spotIndex)
        {
            return save.GatheredDay == save.Day && save.GatheredSpots.Contains(SpotKey(habitat, spotIndex));
        }

        /// <summary>
        /// 재료 자리 하나를 줍는다: 창고에 넣고, 알림("+2 나무")에 쓸 값을 돌려준다.
        /// 오늘 이미 주운 자리면 Amount 0 (같은 서식지에 다시 들러도 두 번 줍지 못한다).
        /// </summary>
        public static MaterialCost GatherSpot(SaveData save, HabitatId habitat, int spotIndex, IRandom random)
        {
            if (save.GatheredDay != save.Day)
            {
                save.GatheredDay = save.Day;
                save.GatheredSpots.Clear();
            }
            int key = SpotKey(habitat, spotIndex);
            if (save.GatheredSpots.Contains(key)) return new MaterialCost(CraftMaterial.Wood, 0);
            save.GatheredSpots.Add(key);
            var got = BuildingRules.Gather(habitat, random);
            save.AddMaterial(got.Kind, got.Amount);
            return got;
        }

        /// <summary>
        /// 오늘 이 자리를 쓴 것으로 적는다(막힌 자리 열기 등, 재료 대신 다른 보상을 주는 자리). 오늘 이미 썼으면 false.
        /// 날이 바뀌면 목록을 비우는 것은 GatherSpot과 같다.
        /// </summary>
        public static bool MarkSpot(SaveData save, HabitatId habitat, int spotIndex)
        {
            if (save.GatheredDay != save.Day)
            {
                save.GatheredDay = save.Day;
                save.GatheredSpots.Clear();
            }
            int key = SpotKey(habitat, spotIndex);
            if (save.GatheredSpots.Contains(key)) return false;
            save.GatheredSpots.Add(key);
            return true;
        }

        /// <summary>서식지 화면용: 주웠으면 true와 주운 재료, 오늘 이미 주운 자리면 false.</summary>
        public static bool TryGather(SaveData save, HabitatId habitat, int spotIndex, IRandom random, out MaterialCost got)
        {
            got = GatherSpot(save, habitat, spotIndex, random);
            return got.Amount > 0;
        }

        private static int SpotKey(HabitatId habitat, int spotIndex)
        {
            return (int)habitat * 100 + spotIndex;
        }
    }
}
