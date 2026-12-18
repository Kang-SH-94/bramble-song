// 역할: 상점(장비, 동료 칸) 값과 사기 규칙. 악기는 악기 공방에서 만든다(BuildingRules).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
namespace BrambleSong.Logic
{
    public enum BuyResult { Bought = 0, NotEnoughCoins = 1, AlreadyOwned = 2, Unknown = 3, NeedsLevel = 4 }

    public static class ShopRules
    {
        public const int MaxCompanionSlots = 3;

        public const int SoftBootsPrice = 15;
        public const int MossCloakPrice = 50; // GearShopRules.CloakPrices[0]과 같게

        public static int CompanionSlotPrice(int currentSlots)
        {
            // 재화 개편: 2칸 60, 3칸 120(늘 때마다 두 배).
            return currentSlots <= 1 ? 60 : 120;
        }

        public static BuyResult BuySoftBoots(SaveData save)
        {
            if (save.HasSoftBoots) return BuyResult.AlreadyOwned;
            if (save.Coins < SoftBootsPrice) return BuyResult.NotEnoughCoins;
            save.Coins -= SoftBootsPrice;
            save.HasSoftBoots = true;
            return BuyResult.Bought;
        }

        public static BuyResult BuyMossCloak(SaveData save)
        {
            if (save.HasMossCloak) return BuyResult.AlreadyOwned;
            if (save.Coins < MossCloakPrice) return BuyResult.NotEnoughCoins;
            save.Coins -= MossCloakPrice;
            save.HasMossCloak = true;
            return BuyResult.Bought;
        }

        public static BuyResult BuyCompanionSlot(SaveData save)
        {
            if (save.CompanionSlots >= MaxCompanionSlots) return BuyResult.AlreadyOwned;
            // 동료 칸은 목동 레벨로 연다(2칸 Lv4, 3칸 Lv8). 연 뒤에는 지금처럼 오두막에서 멜로 산다.
            if (ShepherdLevelRules.Level(save) < ShepherdLevelRules.LevelForCompanionSlots(save.CompanionSlots + 1)) return BuyResult.NeedsLevel;
            int price = CompanionSlotPrice(save.CompanionSlots);
            if (save.Coins < price) return BuyResult.NotEnoughCoins;
            save.Coins -= price;
            save.CompanionSlots++;
            return BuyResult.Bought;
        }
    }
}
