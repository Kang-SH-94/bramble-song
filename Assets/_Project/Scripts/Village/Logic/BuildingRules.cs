// 역할: 마을 건물 규칙(짓기·레벨 올리기 비용, 레벨별 효과, 악기 만들기, 재료 모으기).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 화면은 이 함수만 부르고 효과 숫자를 직접 쓰지 않는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public struct MaterialCost
    {
        public CraftMaterial Kind;
        public int Amount;

        public MaterialCost(CraftMaterial material, int amount)
        {
            Kind = material;
            Amount = amount;
        }
    }

    public sealed class BuildCost
    {
        public int Coins;
        public MaterialCost[] Materials = new MaterialCost[0];
        /// <summary>목장 부품(RanchWorkRules가 만듦). 건물 2단계부터·악기 단계에 든다(사용자 결정 12-21).</summary>
        public PartCost[] Parts = new PartCost[0];
    }

    public struct PartCost
    {
        public RanchPart Kind;
        public int Amount;
        public PartCost(RanchPart kind, int amount) { Kind = kind; Amount = amount; }
    }

    public enum UpgradeResult { Done = 0, MaxLevel = 1, NotEnoughCoins = 2, NotEnoughMaterials = 3, NeedsWorkshop = 4, AlreadyOwned = 5, NeedsLevel = 6 }

    public static class BuildingRules
    {
        public const int MaxLevel = 3;

        public static string NameKey(BuildingId b)
        {
            return "building." + b.ToString().ToLowerInvariant() + ".name";
        }

        /// <summary>다음 레벨로 올리는 비용. 최고 레벨이면 null.</summary>
        public static BuildCost CostToReach(BuildingId b, int nextLevel)
        {
            if (nextLevel < 1 || nextLevel > MaxLevel) return null;
            int n = nextLevel; // 1, 2, 3
            // 12-17 재화 개편(사용자 승인): 일지에서 실제 플레이 20분대에 여러 건물이 2단계까지 올라 너무 빨랐다.
            // 튜토리얼에서 짓는 목장 1·공방 1은 예전 값 그대로 두고, 그 밖은 단계마다 멜 약 2배, 재료는 1단계 약 2배·2·3단계 약 1.5배.
            // 2·3단계는 목장에서만 나는 재료(솜털·비늘·노래 결정, RanchProduceRules)를 받는다.
            // 4·5단계를 더할 때는 같은 비율(단계마다 멜 약 2배)로 잇고, 재료는 지역 5~8의 새 재료로 받는다.
            switch (b)
            {
                case BuildingId.Ranch:
                    if (n == 1) return Cost(20, M(CraftMaterial.Wood, 4), M(CraftMaterial.Stone, 2));
                    // 12-21 목장 일: 2단계부터 원재료 일부를 부품으로 바꿨다(나무 → 다듬은 판 등). 칸 수(멜+재료+부품)는 6 이하(CostView).
                    if (n == 2) return With(Cost(90, M(CraftMaterial.Wood, 12), M(CraftMaterial.Stone, 8), M(CraftMaterial.Down, 3)), P(RanchPart.Plank, 6), P(RanchPart.ReedCord, 3));
                    return With(Cost(180, M(CraftMaterial.Stone, 14), M(CraftMaterial.Down, 5), M(CraftMaterial.SongCrystal, 3)), P(RanchPart.Plank, 10), P(RanchPart.ResoStone, 5));
                case BuildingId.Workshop:
                    if (n == 1) return Cost(15, M(CraftMaterial.Wood, 3), M(CraftMaterial.Reed, 2));
                    // 공방 2레벨은 하프를 여는 단계라(샘가에 가기 전에 필요) 목장 재료를 받지 않는다:
                    // 비늘은 늪·동굴 라비가 만들어서, 받으면 샘가 → 늪으로 가는 길이 막힌다(HabitatUnlockRulesTests.KeyInstrumentIsReadyBeforeHabitat).
                    // 멜은 60 → 30(가상 플레이테스트 12-21): 하루 벌이가 적은 사람(12~40멜)은 Lv3이 된 뒤에도
                    // 공방 2 + 하프 멜(95)을 모으느라 샘가가 4~12일 늦게 열려 같은 빈터 라비만 잡았다(친구 테스트 3일째 헛날).
                    if (n == 2) return Cost(30, M(CraftMaterial.Wood, 14), M(CraftMaterial.Reed, 10));
                    return With(Cost(150, M(CraftMaterial.Wood, 16), M(CraftMaterial.Scale, 6), M(CraftMaterial.SongCrystal, 3)), P(RanchPart.Plank, 8), P(RanchPart.ReedCord, 6));
                case BuildingId.Nursery:
                    if (n == 1) return Cost(50, M(CraftMaterial.Moss, 6), M(CraftMaterial.Reed, 4));
                    if (n == 2) return With(Cost(100, M(CraftMaterial.Moss, 10), M(CraftMaterial.Down, 3)), P(RanchPart.ReedCord, 4), P(RanchPart.LabiFood, 6));
                    return With(Cost(180, M(CraftMaterial.Moss, 16), M(CraftMaterial.Down, 6), M(CraftMaterial.SongCrystal, 3)), P(RanchPart.Plank, 8), P(RanchPart.LabiFood, 10));
                case BuildingId.Pantry:
                    return Cost(24 * n, M(CraftMaterial.Wood, 3 * n), M(CraftMaterial.Reed, 3 * n));
                case BuildingId.TrainingYard:
                    return Cost(36 * n, M(CraftMaterial.Stone, 5 * n), M(CraftMaterial.Fang, n));
                case BuildingId.Stage:
                    if (n == 1) return Cost(60, M(CraftMaterial.Wood, 8), M(CraftMaterial.Reed, 6));
                    // 무대 2는 ★3 산물(비늘) 없이 부품만으로: 가상 테스트(12-21)에서 2단계 건물이 모두 솜털·비늘에도 막혀 판·줄을 쌓기만 하고 못 썼다.
                    if (n == 2) return With(Cost(120, M(CraftMaterial.Wood, 12)), P(RanchPart.Plank, 10), P(RanchPart.ReedCord, 6));
                    return With(Cost(220, M(CraftMaterial.Down, 4), M(CraftMaterial.SongCrystal, 4)), P(RanchPart.Plank, 14), P(RanchPart.ReedCord, 10));
                case BuildingId.Lookout:
                    return Cost(30 * n, M(CraftMaterial.Wood, 5 * n), M(CraftMaterial.Stone, 3 * n));
            }
            return null;
        }

        public static bool CanAfford(SaveData save, BuildCost cost)
        {
            if (save.Coins < cost.Coins) return false;
            return HasItems(save, cost);
        }

        /// <summary>재료와 부품이 모두 있는지(멜은 따로 본다). 값을 보는 곳은 모두 이것을 쓴다(부품을 빠뜨리지 않게).</summary>
        public static bool HasItems(SaveData save, BuildCost cost)
        {
            foreach (var m in cost.Materials) if (save.MaterialCount(m.Kind) < m.Amount) return false;
            if (cost.Parts != null) foreach (var p in cost.Parts) if (RanchWorkRules.PartCount(save, p.Kind) < p.Amount) return false;
            return true;
        }

        public static UpgradeResult Upgrade(SaveData save, BuildingId b)
        {
            int next = save.LevelOf(b) + 1;
            var cost = CostToReach(b, next);
            if (cost == null) return UpgradeResult.MaxLevel;
            var r = Pay(save, cost);
            if (r != UpgradeResult.Done) return r;
            save.SetLevel(b, next);
            // 목장을 처음 지으면 처음 작업대(제재대·먹이밭)를 바로 놓는다(목장 일, RanchWorkRules).
            if (b == BuildingId.Ranch) RanchWorkRules.EnsureStarters(save);
            return UpgradeResult.Done;
        }

        // ---------- 목장 ----------

        /// <summary>목장에 둘 수 있는 괴물 수.</summary>
        public static int RanchCapacity(int ranchLevel)
        {
            // 8/14/20: 목장 일이 생겨 일꾼 라비도 목장 칸을 쓴다. 가상 테스트(12-21)에서 6/10/16이면
            // 목장이 가득해 못 데려간 테이밍이 판마다 25~85번이었다.
            return ranchLevel <= 1 ? 8 : ranchLevel == 2 ? 14 : 20;
        }

        /// <summary>목장 레벨마다 열리는 구역. 괴물마다 좋아하는 구역이 열려 있으면 기분이 좋아 수입이 는다.</summary>
        public static HashSet<RanchArea> OpenAreas(int ranchLevel)
        {
            var s = new HashSet<RanchArea>();
            if (ranchLevel >= 1) { s.Add(RanchArea.Hay); s.Add(RanchArea.Flowers); }
            if (ranchLevel >= 2) { s.Add(RanchArea.Water); s.Add(RanchArea.Shade); }
            if (ranchLevel >= 3) { s.Add(RanchArea.Rocks); s.Add(RanchArea.Light); }
            return s;
        }

        // ---------- 악기 공방 ----------

        /// <summary>악기를 만들려면 필요한 공방 레벨. 피리는 처음부터 있다(0). 하프 1, 북 2.</summary>
        public static int WorkshopLevelFor(Instrument i)
        {
            // 12-25 하프를 먼저(공방 1), 북을 나중에(공방 2): 부르기 가락이 나무 피리·나무 하프만 있고 북은 아직 없다.
            // 하프 재료(나무·갈대)는 첫 서식지(빈터)에서 나고, 북 재료(돌)는 샘가부터 나서 이 순서가 길도 맞는다.
            return i == Instrument.Harp ? 1 : i == Instrument.Drum ? 2 : 0;
        }

        /// <summary>
        /// 샘가로 가는 길(공방 2 + 하프)에 드는 멜 합의 상한. 테스트가 지킨다(BuildingRulesTests.SpringPathIsCheap).
        /// 가상 플레이테스트(tools/PlaySim)에서 50멜 안이면 대충 하는 사람도 Lv3 무렵 샘가가 열렸다.
        /// </summary>
        public const int SpringPathCoinsMax = 50;

        public static BuildCost InstrumentCost(Instrument i)
        {
            // 하프는 튜토리얼 악기(공방 1)라 예전 북 값(10멜)에 빈터 재료로, 북은 공방 2 악기라 샘가 돌을 쓴다(12-25 순서 바꿈).
            // 샘가 가는 길(공방 + 하프) 멜 합은 SpringPathCoinsMax 안(가상 플레이테스트 12-21: 95멜이면 샘가가 며칠씩 막혔다).
            if (i == Instrument.Harp) return Cost(10, M(CraftMaterial.Wood, 4), M(CraftMaterial.Reed, 4));
            if (i == Instrument.Drum) return Cost(18, M(CraftMaterial.Wood, 6), M(CraftMaterial.Stone, 6));
            return Cost(0);
        }

        /// <summary>
        /// 악기를 만들 수 있는 때인지(값 빼고): 공방이 그 악기 레벨 이상(하프 1, 북 2).
        /// 사용자 결정(12-17): 악기는 공방 단계로 연다("공방을 안 올렸는데 하프를 만들 수 있다" 지적). 키 수(다듬기)만 목동 레벨로 연다.
        /// </summary>
        public static UpgradeResult InstrumentGate(SaveData save, Instrument i)
        {
            if (save.LevelOf(BuildingId.Workshop) < WorkshopLevelFor(i)) return UpgradeResult.NeedsWorkshop;
            return UpgradeResult.Done;
        }

        public static UpgradeResult CraftInstrument(SaveData save, Instrument i)
        {
            if (save.OwnedInstruments.Contains(i)) return UpgradeResult.AlreadyOwned;
            var gate = InstrumentGate(save, i);
            if (gate != UpgradeResult.Done) return gate;
            var r = Pay(save, InstrumentCost(i));
            if (r != UpgradeResult.Done) return r;
            save.OwnedInstruments.Add(i);
            return UpgradeResult.Done;
        }

        // ---------- 악기 등급 = 키 수 (1 4키 → 2 6키 → 3 8키). 소리(나무·전자·신시)는 InstrumentVersionRules가 따로 정한다 ----------

        public const int MaxInstrumentGrade = 3;

        /// <summary>악기 등급의 키 수. 키 하나 = 가락 토막 하나라 등급이 오르면 부를 수 있는 가락이 는다.</summary>
        public static int KeyCountFor(int grade)
        {
            return grade >= 3 ? 8 : grade == 2 ? 6 : 4;
        }

        /// <summary>그 등급으로 올리는 값. 없으면(이미 최고) null.</summary>
        public static BuildCost InstrumentGradeCost(Instrument i, int nextGrade)
        {
            if (nextGrade < 2 || nextGrade > MaxInstrumentGrade) return null;
            // 2등급: 공방 기술로 전자 부품을 단다. 3등급: 신시사이저로 바꾼다. 악기마다 재료 하나가 다르다.
            var special = i == Instrument.Drum ? CraftMaterial.Stone : i == Instrument.Harp ? CraftMaterial.Reed : CraftMaterial.Wood;
            // 목장 재료를 받는다(12-17). 재화 개편으로 멜 2배, 재료 약 1.5배(6키 Lv5 무렵, 8키 Lv9 무렵 목표).
            // 12-21 목장 일: 부품을 더하고 원재료를 줄였다. 악기 단계는 목장 단계와 따로 오르므로 목장 1단계 작업대 부품만 받는다.
            if (nextGrade == 2) return With(Cost(60, M(special, 8), M(CraftMaterial.Moss, 4), M(CraftMaterial.Down, 3)), P(RanchPart.Plank, 4));
            return With(Cost(140, M(special, 12), M(CraftMaterial.Fang, 3), M(CraftMaterial.Scale, 4), M(CraftMaterial.SongCrystal, 4)), P(RanchPart.ReedCord, 6));
        }

        public static UpgradeResult CheckInstrumentGrade(SaveData save, Instrument i)
        {
            if (!save.OwnedInstruments.Contains(i)) return UpgradeResult.NeedsWorkshop;
            int next = save.InstrumentGradeOf(i) + 1;
            var cost = InstrumentGradeCost(i, next);
            if (cost == null) return UpgradeResult.MaxLevel;
            // 악기 단계는 목동 레벨로 연다(2단계 Lv5, 3단계 Lv9). 공방은 있어야 한다.
            if (save.LevelOf(BuildingId.Workshop) < 1) return UpgradeResult.NeedsWorkshop;
            if (ShepherdLevelRules.Level(save) < ShepherdLevelRules.LevelForGrade(next)) return UpgradeResult.NeedsLevel;
            if (save.Coins < cost.Coins) return UpgradeResult.NotEnoughCoins;
            if (!HasItems(save, cost)) return UpgradeResult.NotEnoughMaterials;
            return UpgradeResult.Done;
        }

        public static UpgradeResult UpgradeInstrumentGrade(SaveData save, Instrument i)
        {
            var check = CheckInstrumentGrade(save, i);
            if (check != UpgradeResult.Done) return check;
            int next = save.InstrumentGradeOf(i) + 1;
            var r = Pay(save, InstrumentGradeCost(i, next));
            if (r != UpgradeResult.Done) return r;
            save.SetInstrumentGrade(i, next);
            return UpgradeResult.Done;
        }

        /// <summary>
        /// 공방의 "다듬기"(악기 단계 올리기)를 지금 할 수 있는지. 다듬어서 얻는 것(더 먼 부름 또는 테이밍 키)이 하나라도 있을 때만 연다.
        /// 안 그러면 멜과 재료를 내고 아무것도 얻지 못한다. 이미 다듬은 단계는 저장에 그대로 남는다.
        /// </summary>
        public static bool RefineOpen { get { return (CallRules.Enabled && CallRules.RangeGrowsWithRefine) || TamingStarRules.KeysFollowInstrument; } }

        /// <summary>공방 화면이 부르는 다듬기. 닫혀 있으면 아무것도 받지 않고 MaxLevel을 돌려준다.</summary>
        public static UpgradeResult RefineInstrument(SaveData save, Instrument i)
        {
            return RefineOpen ? UpgradeInstrumentGrade(save, i) : UpgradeResult.MaxLevel;
        }

        /// <summary>쓰지 않음: 판정 폭은 공방 레벨로 바꾸지 않는다(사용자 12-19). 늘 0. 다음 버전에 지운다.</summary>
        [System.Obsolete("판정 보너스는 없앴다. 부르지 않는다.")]
        public static double TuningWindowBonus(int workshopLevel)
        {
            return 0;
        }

        // ---------- 부화장, 먹이 창고, 훈련장, 망루 ----------

        public static bool CanBreed(int nurseryLevel)
        {
            return nurseryLevel >= 1;
        }

        /// <summary>부화장 2레벨부터 변종이 더 잘 나온다(변종이 흔해지지 않게 예전 8%·15%의 반쯤).</summary>
        public static double VariantBonus(int nurseryLevel)
        {
            return nurseryLevel >= 3 ? 0.08 : nurseryLevel >= 2 ? 0.04 : 0;
        }

        /// <summary>훈련장: 서식지에 안 데려간 괴물이 하루에 받는 경험치.</summary>
        public static int TrainingExp(int trainingLevel)
        {
            return trainingLevel <= 0 ? 0 : trainingLevel == 1 ? 3 : trainingLevel == 2 ? 6 : 10;
        }

        /// <summary>망루 1레벨: 지도에서 지금 숨은 괴물이 있는 서식지를 표시.</summary>
        public static bool ShowsHiddenMonsters(int lookoutLevel)
        {
            return lookoutLevel >= 1;
        }

        /// <summary>망루 2레벨: 드문 괴물이 숨어 있으면 따로 표시.</summary>
        public static bool ShowsRareMonsters(int lookoutLevel)
        {
            return lookoutLevel >= 2;
        }

        /// <summary>망루 3레벨: 내일 날씨를 미리 본다.</summary>
        public static bool ShowsTomorrowWeather(int lookoutLevel)
        {
            return lookoutLevel >= 3;
        }

        // ---------- 재료 ----------

        /// <summary>서식지마다 나오는 재료.</summary>
        public static CraftMaterial[] MaterialsOf(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Glade: return new[] { CraftMaterial.Wood, CraftMaterial.Reed };
                case HabitatId.Spring: return new[] { CraftMaterial.Stone, CraftMaterial.Reed };
                case HabitatId.Swamp: return new[] { CraftMaterial.Reed, CraftMaterial.Moss };
                default: return new[] { CraftMaterial.Stone, CraftMaterial.Moss };
            }
        }

        /// <summary>
        /// 이 재료가 나오는 서식지들(MaterialsOf를 거꾸로 찾은 것). 송곳니처럼 덤불에서 안 나오는 재료는 빈 배열.
        /// 건물 창이 "돌은 샘가 · 동굴 입구에서 나와요"를 알려 줄 때 쓴다(테스트 지적: 돌이 어디서 나오는지 몰랐다).
        /// </summary>
        public static HabitatId[] HabitatsWith(CraftMaterial m)
        {
            var found = new System.Collections.Generic.List<HabitatId>();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                if (System.Array.IndexOf(MaterialsOf(h), m) >= 0) found.Add(h);
            return found.ToArray();
        }

        /// <summary>
        /// 덤불에서 재료가 2개 나올 확률. 12-17 재화 개편: 35% → 20% (한 번 나들이에 20~30개가 쌓여 건물이 너무 빨리 올랐다).
        /// 맵을 넓혀 덤불이 늘면 건물 값 대신 이 값과 ZoneGatherRules.AmountOf만 덤불 수에 맞춰 내린다.
        /// </summary>
        /// 12-21 목장 일: 20% → 5%. 이제 원재료는 목장 작업대가 부품으로 바꿔 쓰는데, 친구 테스트·가상 테스트 모두 덤불 재료가 크게 남았다.
        public const double BushDoubleChance = 0.05;

        /// <summary>덤불·흔적을 살피면 재료 1~2개. 같은 자리는 한 번만.</summary>
        public static MaterialCost Gather(HabitatId h, IRandom random)
        {
            var list = MaterialsOf(h);
            var m = list[(int)(random.NextDouble() * list.Length)];
            return new MaterialCost(m, random.NextDouble() < BushDoubleChance ? 2 : 1);
        }

        /// <summary>사나운 괴물을 지치게 하면 송곳니를 얻는다.</summary>
        public const int FangsFromFierce = 1;

        // ---------- 내부 ----------

        private static UpgradeResult Pay(SaveData save, BuildCost cost)
        {
            if (save.Coins < cost.Coins) return UpgradeResult.NotEnoughCoins;
            if (!HasItems(save, cost)) return UpgradeResult.NotEnoughMaterials;
            save.Coins -= cost.Coins;
            foreach (var m in cost.Materials) save.AddMaterial(m.Kind, -m.Amount);
            if (cost.Parts != null) foreach (var p in cost.Parts) RanchWorkRules.AddPart(save, p.Kind, -p.Amount);
            return UpgradeResult.Done;
        }

        private static BuildCost Cost(int coins, params MaterialCost[] materials)
        {
            return new BuildCost { Coins = coins, Materials = materials };
        }

        /// <summary>값에 부품을 붙인다. 부품은 그 단계 전에 열린 작업대의 것만(PartCostRulesTests): 아니면 영영 못 짓는다(가상 테스트 12-21).</summary>
        private static BuildCost With(BuildCost c, params PartCost[] parts) { c.Parts = parts; return c; }

        private static PartCost P(RanchPart p, int amount) { return new PartCost(p, amount); }

        private static MaterialCost M(CraftMaterial m, int amount)
        {
            return new MaterialCost(m, amount);
        }
    }
}
