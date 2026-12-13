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
    }

    public static class VillageRules
    {
        /// <summary>첫 버전에서 마을에 보이는 건물. 나머지(먹이 창고, 훈련장, 망루)는 업데이트로 연다.</summary>
        public static readonly BuildingId[] FirstVersionBuildings = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery };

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

        // ---------- 부화장 ----------

        /// <summary>번식 버튼을 흐리게 할지, 안 되면 왜 안 되는지 화면에 알릴 때 쓴다.</summary>
        public static BreedCheck CheckBreed(SaveData save, MonsterInstance a, MonsterInstance b)
        {
            if (!BuildingRules.CanBreed(save.LevelOf(BuildingId.Nursery))) return BreedCheck.NoNursery;
            if (a == null || b == null || a.Id == b.Id || a.SpeciesId != b.SpeciesId) return BreedCheck.NotAPair;
            if (!HasRanchRoom(save)) return BreedCheck.RanchFull;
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
            foreach (var m in cost.Materials)
                if (save.MaterialCount(m.Kind) < m.Amount) return UpgradeResult.NotEnoughMaterials;
            return UpgradeResult.Done;
        }

        /// <summary>악기 만들기 가능 여부(값을 내지 않음). Done이면 만들 수 있다.</summary>
        public static UpgradeResult CheckCraft(SaveData save, Instrument i)
        {
            if (save.OwnedInstruments.Contains(i)) return UpgradeResult.AlreadyOwned;
            if (save.LevelOf(BuildingId.Workshop) < BuildingRules.WorkshopLevelFor(i)) return UpgradeResult.NeedsWorkshop;
            var cost = BuildingRules.InstrumentCost(i);
            if (save.Coins < cost.Coins) return UpgradeResult.NotEnoughCoins;
            foreach (var m in cost.Materials)
                if (save.MaterialCount(m.Kind) < m.Amount) return UpgradeResult.NotEnoughMaterials;
            return UpgradeResult.Done;
        }

        /// <summary>레벨별 효과 한 줄 설명의 번역표 키 (예: building.ranch.effect.2). 0레벨은 "아직 안 지음".</summary>
        public static string EffectKey(BuildingId b, int level)
        {
            return "building." + b.ToString().ToLowerInvariant() + ".effect." + level;
        }

        public static string MaterialNameKey(CraftMaterial m)
        {
            return "material." + m.ToString().ToLowerInvariant() + ".name";
        }

        // ---------- 달래기 ----------

        /// <summary>
        /// 달래기 박자 판정 시간(초, 한쪽). 동료 Slow 능력과 공방 3레벨 조율이 겹치면 둘 다 더한다.
        /// CalmSession을 만들 때 이 값을 넘긴다.
        /// </summary>
        public static double BeatWindow(SaveData save, bool hasSlowCompanion)
        {
            double w = hasSlowCompanion ? CalmSession.WideWindow : CalmSession.NormalWindow;
            return w + BuildingRules.TuningWindowBonus(save.LevelOf(BuildingId.Workshop));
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

        private static int SpotKey(HabitatId habitat, int spotIndex)
        {
            return (int)habitat * 100 + spotIndex;
        }
    }
}
