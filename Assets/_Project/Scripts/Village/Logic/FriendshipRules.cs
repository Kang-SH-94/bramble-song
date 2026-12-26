// 역할: 마을 이웃과 친해지기. 이웃이 낸 의뢰를 마칠 때마다 그 이웃의 친밀도(코드 이름 Hearts)가 1 오르고, 3마다 선물을 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RequestRules.Complete가 부르고, 의뢰 게시판(RequestPanel)이 친밀도와 다음 선물을 보여 준다.
// 왜: 의뢰가 멜·재료로 끝나면 금방 같은 일의 반복이 된다. 누구의 부탁을 들어줬는지가 쌓여 이웃마다 다른 선물과
//     새 이야기(약초꾼 미루는 드문 괴물 소문)로 이어지게 해서 오래 가는 목표를 하나 더 둔다.
// 참고: Stardew Valley 친밀도 하트(선물·부탁으로 오르고 단계마다 편지·선물), Animal Crossing 주민 우정.
namespace BrambleSong.Logic
{
    /// <summary>이웃 선물 하나: 멜과 재료 한 가지.</summary>
    public struct FriendGift
    {
        public int Coins;
        public CraftMaterial Material;
        public int Amount;
    }

    public static class FriendshipRules
    {
        /// <summary>의뢰 하나를 끝내면 오르는 친밀도.</summary>
        public const int HeartsPerRequest = 1;
        /// <summary>선물 한 번에 필요한 마음 수.</summary>
        public const int HeartsPerGift = 3;
        /// <summary>마음 최대치(선물 세 번).</summary>
        public const int MaxHearts = 9;
        /// <summary>약초꾼 미루가 드문 괴물 소문도 알려 주기 시작하는 마음 수.</summary>
        public const int MiruRareRumorHearts = 3;

        public static int Hearts(SaveData save, NeighborId id)
        {
            int i = (int)id;
            return save.NeighborHearts != null && i < save.NeighborHearts.Count ? save.NeighborHearts[i] : 0;
        }

        /// <summary>
        /// 이웃의 마음을 하나 올린다. 세 개째마다 선물을 창고에 넣고 단계(1~3)를 돌려준다. 선물이 없으면 0.
        /// 의뢰인 번호가 이웃 수를 넘으면(옛 저장 등) 아무것도 하지 않는다.
        /// </summary>
        public static int AddHeart(SaveData save, NeighborId id, out FriendGift gift)
        {
            gift = default(FriendGift);
            int i = (int)id;
            if (i < 0 || i >= NeighborRules.Count) return 0;
            while (save.NeighborHearts.Count < NeighborRules.Count) save.NeighborHearts.Add(0);
            if (save.NeighborHearts[i] >= MaxHearts) return 0;
            int hearts = save.NeighborHearts[i] += HeartsPerRequest;
            if (hearts % HeartsPerGift != 0) return 0;
            int tier = hearts / HeartsPerGift;
            gift = ScaledGift(save, id, tier);
            save.Coins += gift.Coins;
            if (gift.Amount > 0) save.AddMaterial(gift.Material, gift.Amount);
            return tier;
        }

        /// <summary>지금 목동 레벨로 실제 받는 선물. 미리 보여 주는 화면과 주는 셈이 같은 함수를 써야 숫자가 어긋나지 않는다.</summary>
        private static FriendGift ScaledGift(SaveData save, NeighborId id, int tier)
        {
            var gift = GiftOf(id, tier);
            gift.Coins = ShepherdLevelRules.ScaleIncome(gift.Coins, ShepherdLevelRules.Level(save));
            return gift;
        }

        /// <summary>의뢰를 하나 끝내면 친밀도가 오르는지(이웃 번호가 맞고 아직 최대가 아님).</summary>
        public static bool CanGrow(SaveData save, NeighborId id)
        {
            int i = (int)id;
            return i >= 0 && i < NeighborRules.Count && Hearts(save, id) < MaxHearts;
        }

        /// <summary>다음 선물과 그때까지 끝낼 의뢰 수. 선물을 모두 받았으면 0.</summary>
        public static int LeftToGift(SaveData save, NeighborId id, out FriendGift gift)
        {
            gift = default(FriendGift);
            if (!CanGrow(save, id)) return 0;
            int hearts = Hearts(save, id);
            int tier = hearts / HeartsPerGift + 1;
            gift = ScaledGift(save, id, tier);
            return tier * HeartsPerGift - hearts;
        }

        /// <summary>이웃마다 일에 맞는 선물. 단계가 오를수록 드문 재료(돌·송곳니)와 멜이 는다.</summary>
        public static FriendGift GiftOf(NeighborId id, int tier)
        {
            switch (id)
            {
                // 12-17 재화 개편: 멜을 약 절반으로(받을 때 목동 레벨 배율을 곱한다, AddHeart). 재료는 그대로.
                case NeighborId.Bori:
                    return tier == 1 ? Gift(0, CraftMaterial.Wood, 6) : tier == 2 ? Gift(20, CraftMaterial.Stone, 4) : Gift(40, CraftMaterial.Fang, 2);
                case NeighborId.Miru:
                    return tier == 1 ? Gift(0, CraftMaterial.Moss, 4) : tier == 2 ? Gift(20, CraftMaterial.Reed, 6) : Gift(40, CraftMaterial.Fang, 2);
                case NeighborId.Daon:
                    return tier == 1 ? Gift(10, CraftMaterial.Reed, 4) : tier == 2 ? Gift(20, CraftMaterial.Moss, 3) : Gift(40, CraftMaterial.Stone, 4);
                default:
                    return tier == 1 ? Gift(15, CraftMaterial.Stone, 2) : tier == 2 ? Gift(25, CraftMaterial.Wood, 5) : Gift(50, CraftMaterial.Fang, 2);
            }
        }

        private static FriendGift Gift(int coins, CraftMaterial m, int amount)
        {
            return new FriendGift { Coins = coins, Material = m, Amount = amount };
        }

        /// <summary>미루가 드문 괴물(전설 포함, 사나운 괴물은 빼고)의 소문도 알려 주는지.</summary>
        public static bool MiruTellsRare(SaveData save)
        {
            return Hearts(save, NeighborId.Miru) >= MiruRareRumorHearts;
        }
    }
}
