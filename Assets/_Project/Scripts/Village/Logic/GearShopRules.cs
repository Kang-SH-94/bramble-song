// 역할: 오두막 상점의 새 물건 표와 사기·쓰기 규칙(단계 장비, 연주 도구, 하루 쓰는 물건).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 상점 창(CabinPanel)과 서식지(HabitatController)가 부른다.
// 값(멜)은 모두 이 파일의 표 한곳에 둔다. 재화 전체 재계산 때 이 표만 고친다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>상점 물건. 저장(OwnedTools)에 숫자가 들어가므로 끝에만 더한다.</summary>
    public enum ShopItem
    {
        Boots = 0, Cloak = 1, Bag = 2,
        TuningFork = 3, MusicStand = 4, EchoBell = 5,
        Lunchbox = 6, Snack = 7, Lamp = 8,
        CompanionSlot = 9,
        SongOrgel = 10,
    }

    /// <summary>물건 갈래: 단계 장비(1~3단계), 연주 도구(한 번 사면 계속), 하루 쓰는 물건(그날만), 동료 칸.</summary>
    public enum ShopKind { Tiered = 0, Tool = 1, Daily = 2, Slot = 3 }

    /// <summary>상점 줄 하나의 상태. 버튼을 흐리게 할지, 무엇을 적을지 정한다.</summary>
    public enum ShopState { CanBuy = 0, Maxed = 1, NeedsLevel = 2, HaveToday = 3, UsedToday = 4 }

    public static class GearShopRules
    {
        /// <summary>기능 스위치. 끄면 상점은 예전 세 줄(신발·망토·동료 칸)만 보인다.</summary>
        public const bool Enabled = true;

        public const int MaxTier = 3;

        /// <summary>상점에 보이는 순서(갈래끼리 모은다).</summary>
        public static readonly ShopItem[] Order =
        {
            ShopItem.Boots, ShopItem.Cloak, ShopItem.Bag,
            ShopItem.TuningFork, ShopItem.MusicStand, ShopItem.EchoBell,
            ShopItem.Lunchbox, ShopItem.Snack, ShopItem.Lamp,
            ShopItem.CompanionSlot,
            ShopItem.SongOrgel,
        };

        // ---------- 값 표 (재화 재계산 때 여기만 고친다) ----------
        // 단계 장비: [단계-1] = 그 단계로 올리는 값. 신발 1단계는 튜토리얼에서 사므로 싸게 둔다(재화 개편).
        public static readonly int[] BootsPrices = { 15, 80, 160 };
        public static readonly int[] CloakPrices = { 50, 110, 200 };
        public static readonly int[] BagPrices = { 40, 90, 180 };
        /// <summary>단계 장비 단계별 목동 레벨 조건([단계-1]).</summary>
        public static readonly int[] TierLevels = { 1, 4, 7 };

        public const int TuningForkPrice = 120;
        public const int MusicStandPrice = 100;
        public const int EchoBellPrice = 90;
        /// <summary>노래 오르골: 오늘의 노래를 부르기 놀이 없이 튼다. 한 번 사면 계속 쓴다.</summary>
        public const int SongOrgelPrice = 150;
        public const int TuningForkLevel = 3;
        public const int MusicStandLevel = 2;
        public const int EchoBellLevel = 2;
        public const int SongOrgelLevel = 2;

        public const int LunchboxPrice = 20;
        public const int SnackPrice = 15;
        public const int LampPrice = 18;

        // ---------- 효과 표 ----------
        /// <summary>신발 단계별 발소리 배수([단계]; 0 = 없음).</summary>
        public static readonly double[] BootsFootstep = { 1.0, 0.5, 0.35, 0.25 };
        /// <summary>망토 단계별 경계 배수([단계]).</summary>
        public static readonly double[] CloakAlert = { 1.0, 0.75, 0.62, 0.5 };
        /// <summary>가방 단계별 재료 +1 확률([단계]).</summary>
        public static readonly double[] BagExtraChance = { 0, 0.25, 0.5, 0.75 };
        /// <summary>채집 가방이 더 주는 재료 수(설명 글 숫자와 RuleTextNumbersTests로 맞춤).</summary>
        public const int BagExtraAmount = 1;
        /// <summary>소리굽쇠로 미리 아는 좋아하는 가락 토막 수.</summary>
        public const int TuningForkPhrases = 1;
        /// <summary>도시락: 하루에 시간 안 흐르는 이동 수.</summary>
        public const int LunchboxUses = 1;
        /// <summary>간식 주머니: 그날 첫 테이밍을 편안함이 이만큼 찬 채 시작.</summary>
        public const int SnackStartCalm = 15;
        /// <summary>악보 받침: 테이밍마다 봐주는 실수 수.</summary>
        public const int MusicStandForgives = 1;
        /// <summary>메아리 방울: 숨은 라비가 나오는 데 필요한 토막을 이만큼 덜고, 아무리 줄어도 이 수 아래로는 안 간다.</summary>
        public const int EchoBellLess = 1;
        public const int EchoBellMin = 2;
        /// <summary>반딧불 등: 밤에 들어간 뒤 숨은 라비 덤불이 흔들리는 초.</summary>
        public const float LampRustleSeconds = 20f;

        public static ShopKind KindOf(ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Boots: case ShopItem.Cloak: case ShopItem.Bag: return ShopKind.Tiered;
                case ShopItem.TuningFork: case ShopItem.MusicStand: case ShopItem.EchoBell: case ShopItem.SongOrgel: return ShopKind.Tool;
                case ShopItem.Lunchbox: case ShopItem.Snack: case ShopItem.Lamp: return ShopKind.Daily;
                default: return ShopKind.Slot;
            }
        }

        // ---------- 단계 ----------

        /// <summary>신발 단계. 옛 저장의 부드러운 신발(HasSoftBoots)은 1단계로 친다.</summary>
        public static int BootsLevel(SaveData save) { return Clamp(Math.Max(save.BootsLevel, save.HasSoftBoots ? 1 : 0)); }
        /// <summary>망토 단계. 옛 저장의 이끼 망토(HasMossCloak)는 1단계로 친다.</summary>
        public static int CloakLevel(SaveData save) { return Clamp(Math.Max(save.CloakLevel, save.HasMossCloak ? 1 : 0)); }
        public static int BagLevel(SaveData save) { return Clamp(save.BagLevel); }

        public static int TierOf(SaveData save, ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Boots: return BootsLevel(save);
                case ShopItem.Cloak: return CloakLevel(save);
                case ShopItem.Bag: return BagLevel(save);
                default: return 0;
            }
        }

        private static int Clamp(int level) { return level < 0 ? 0 : level > MaxTier ? MaxTier : level; }

        public static double FootstepMultiplier(int bootsLevel) { return BootsFootstep[Clamp(bootsLevel)]; }
        public static double AlertMultiplier(int cloakLevel) { return CloakAlert[Clamp(cloakLevel)]; }
        public static double BagChance(int bagLevel) { return BagExtraChance[Clamp(bagLevel)]; }

        /// <summary>가방이 재료를 하나 더 주는지. roll은 0~1 난수.</summary>
        public static int BagExtra(SaveData save, double roll)
        {
            return roll < BagChance(BagLevel(save)) ? BagExtraAmount : 0;
        }

        /// <summary>가방이 없으면 난수를 뽑지 않는다(같은 씨앗의 서식지 진행이 가방 하나로 바뀌지 않게).</summary>
        public static int BagExtra(SaveData save, IRandom random)
        {
            if (BagLevel(save) <= 0) return 0;
            return BagExtra(save, random.NextDouble());
        }

        // ---------- 값·상태 ----------

        /// <summary>지금 사면 드는 값. 다 산 단계 장비는 마지막 값.</summary>
        public static int Price(SaveData save, ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Boots: return BootsPrices[Math.Min(BootsLevel(save), MaxTier - 1)];
                case ShopItem.Cloak: return CloakPrices[Math.Min(CloakLevel(save), MaxTier - 1)];
                case ShopItem.Bag: return BagPrices[Math.Min(BagLevel(save), MaxTier - 1)];
                case ShopItem.TuningFork: return TuningForkPrice;
                case ShopItem.MusicStand: return MusicStandPrice;
                case ShopItem.EchoBell: return EchoBellPrice;
                case ShopItem.SongOrgel: return SongOrgelPrice;
                case ShopItem.Lunchbox: return LunchboxPrice;
                case ShopItem.Snack: return SnackPrice;
                case ShopItem.Lamp: return LampPrice;
                default: return ShopRules.CompanionSlotPrice(save.CompanionSlots);
            }
        }

        /// <summary>지금 사는 데 필요한 목동 레벨.</summary>
        public static int LevelNeeded(SaveData save, ShopItem item)
        {
            switch (KindOf(item))
            {
                case ShopKind.Tiered: return TierLevels[Math.Min(TierOf(save, item), MaxTier - 1)];
                case ShopKind.Tool:
                    return item == ShopItem.TuningFork ? TuningForkLevel : item == ShopItem.MusicStand ? MusicStandLevel
                        : item == ShopItem.SongOrgel ? SongOrgelLevel : EchoBellLevel;
                case ShopKind.Slot: return ShepherdLevelRules.LevelForCompanionSlots(save.CompanionSlots + 1);
                default: return 1;
            }
        }

        public static bool HasTool(SaveData save, ShopItem item)
        {
            return save.OwnedTools != null && save.OwnedTools.Contains((int)item);
        }

        public static ShopState State(SaveData save, ShopItem item)
        {
            switch (KindOf(item))
            {
                case ShopKind.Tiered:
                    if (TierOf(save, item) >= MaxTier) return ShopState.Maxed;
                    break;
                case ShopKind.Tool:
                    if (HasTool(save, item)) return ShopState.Maxed;
                    break;
                case ShopKind.Slot:
                    if (save.CompanionSlots >= ShopRules.MaxCompanionSlots) return ShopState.Maxed;
                    break;
                case ShopKind.Daily:
                    if (UsedToday(save, item)) return ShopState.UsedToday;
                    if (BoughtToday(save, item)) return ShopState.HaveToday;
                    break;
            }
            if (ShepherdLevelRules.Level(save) < LevelNeeded(save, item)) return ShopState.NeedsLevel;
            return ShopState.CanBuy;
        }

        public static BuyResult Buy(SaveData save, ShopItem item)
        {
            var st = State(save, item);
            if (st == ShopState.Maxed || st == ShopState.HaveToday || st == ShopState.UsedToday) return BuyResult.AlreadyOwned;
            if (st == ShopState.NeedsLevel) return BuyResult.NeedsLevel;
            if (item == ShopItem.CompanionSlot) return ShopRules.BuyCompanionSlot(save);
            int price = Price(save, item);
            if (save.Coins < price) return BuyResult.NotEnoughCoins;
            save.Coins -= price;
            switch (item)
            {
                case ShopItem.Boots: save.BootsLevel = BootsLevel(save) + 1; save.HasSoftBoots = true; break;
                case ShopItem.Cloak: save.CloakLevel = CloakLevel(save) + 1; save.HasMossCloak = true; break;
                case ShopItem.Bag: save.BagLevel = BagLevel(save) + 1; break;
                case ShopItem.TuningFork: case ShopItem.MusicStand: case ShopItem.EchoBell: case ShopItem.SongOrgel: save.OwnedTools.Add((int)item); break;
                case ShopItem.Lunchbox: save.LunchboxDay = save.Day; break;
                case ShopItem.Snack: save.SnackDay = save.Day; break;
                case ShopItem.Lamp: save.LampDay = save.Day; break;
            }
            return BuyResult.Bought;
        }

        // ---------- 하루 쓰는 물건 ----------

        public static bool BoughtToday(SaveData save, ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Lunchbox: return save.LunchboxDay == save.Day;
                case ShopItem.Snack: return save.SnackDay == save.Day;
                case ShopItem.Lamp: return save.LampDay == save.Day;
                default: return false;
            }
        }

        /// <summary>오늘 산 것을 이미 썼는지. 반딧불 등은 그날 밤 내내 켜져 있어 "썼다"가 없다.</summary>
        public static bool UsedToday(SaveData save, ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Lunchbox: return save.LunchboxUsedDay == save.Day && save.LunchboxDay == save.Day;
                case ShopItem.Snack: return save.SnackUsedDay == save.Day && save.SnackDay == save.Day;
                default: return false;
            }
        }

        /// <summary>
        /// 시간이 흐르는 이동 한 번을 도시락으로 공짜로 할 수 있으면 쓰고 true(시간대를 그대로 둔다 = 나들이 +1).
        /// 산 날 하루 한 번만.
        /// </summary>
        public static bool TryUseLunchbox(SaveData save)
        {
            if (!BoughtToday(save, ShopItem.Lunchbox) || UsedToday(save, ShopItem.Lunchbox)) return false;
            save.LunchboxUsedDay = save.Day;
            return true;
        }

        /// <summary>오늘 첫 테이밍이면 간식을 쓰고 더할 시작 편안함을, 아니면 0.</summary>
        public static int TryUseSnack(SaveData save)
        {
            if (!BoughtToday(save, ShopItem.Snack) || UsedToday(save, ShopItem.Snack)) return 0;
            save.SnackUsedDay = save.Day;
            return SnackStartCalm;
        }

        /// <summary>반딧불 등이 켜져 있는지: 오늘 샀고 밤이다.</summary>
        public static bool LampLit(SaveData save, TimeSlot time)
        {
            return time == TimeSlot.Night && BoughtToday(save, ShopItem.Lamp);
        }

        // ---------- 연주 도구 ----------

        /// <summary>메아리 방울을 더한 숨은 라비 필요 토막 수.</summary>
        public static int RequiredPhrases(SaveData save, int grade)
        {
            int need = HiddenListenRules.RequiredPhrases(grade);
            if (!HasTool(save, ShopItem.EchoBell)) return need;
            return Math.Max(Math.Min(need, EchoBellMin), need - EchoBellLess);
        }

        /// <summary>테이밍 시작 때 좋아하는 가락을 미리 아는지(소리굽쇠).</summary>
        public static bool KnowsMotifAtStart(SaveData save) { return HasTool(save, ShopItem.TuningFork); }

        /// <summary>테이밍마다 봐주는 실수 수(악보 받침).</summary>
        public static int Forgives(SaveData save) { return HasTool(save, ShopItem.MusicStand) ? MusicStandForgives : 0; }
    }
}
