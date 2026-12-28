// 역할: 의상 세트 규칙. 머리 모양까지 한 벌로 맞춘 옷("별빛 무대", "벨벳 밤무대")을 실타래로 사고 갈아입는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 옷장(WardrobeSection)과 목동 그림(NewArtSprites·ShepherdRig)이 부른다.
// 왜 세트인가: 옷과 머리를 따로 섞으면 이음새가 지저분해, 머리까지 어울리게 그린 한 벌로 정했다(사용자 12-23).
//   세트를 입으면 모자·목도리·웃옷 색은 보이지 않는다. 색은 지워지지 않고, 평상복으로 갈아입으면 그대로 돌아온다.
namespace BrambleSong.Logic
{
    /// <summary>저장에 숫자로 들어가므로 끝에만 더한다(작업 규칙 9번). 0 = 평상복(색을 바꾸는 옷).</summary>
    public enum OutfitSet { None = 0, StarStage = 1, VelvetNight = 2 }

    public static class OutfitSetRules
    {
        /// <summary>기능 스위치: 끄면 옷장에 의상 줄이 숨고, 입고 있던 사람도 평상복으로 보인다(산 기록은 남는다).</summary>
        public static readonly bool Enabled = true;

        public const int Count = 3;
        /// <summary>한 벌 값(실타래). 색 하나(2개)보다 비싸지만, 라비를 열 종쯤 만나면 모이는 만큼이다.</summary>
        public const int Price = 5;

        private static readonly string[] nameKeys = { "wardrobe.set.0", "wardrobe.set.1", "wardrobe.set.2" };
        /// <summary>번역표 키.</summary>
        public static string NameKey(int set) { return nameKeys[set]; }

        /// <summary>옷장에서 의상 이름 아래 한 줄 설명.</summary>
        public static string AboutKey(int set) { return "wardrobe.about." + set; }

        public const int ItemLines = 2;
        /// <summary>한 벌에 든 것(머리 모양, 옷). 남녀 옷이 달라 따로 적는다.</summary>
        public static string ItemKey(int set, bool female, int line) { return "wardrobe.item." + set + (female ? ".f" : ".m") + line; }

        public static bool Valid(int set) { return set >= 0 && set < Count; }

        public static bool IsOwned(SaveData save, int set)
        {
            return set == 0 || (save.OwnedOutfitSets != null && save.OwnedOutfitSets.Contains(set));
        }

        /// <summary>지금 입은 의상. 저장 값이 틀렸거나 안 산 옷이면 평상복으로 본다.</summary>
        public static OutfitSet Worn(SaveData save)
        {
            if (!Enabled || save == null || !Valid(save.OutfitSet) || !IsOwned(save, save.OutfitSet)) return OutfitSet.None;
            return (OutfitSet)save.OutfitSet;
        }

        public static bool CanBuy(SaveData save, int set)
        {
            return Enabled && Valid(set) && !IsOwned(save, set) && save.Threads >= Price;
        }

        /// <summary>실타래로 사고 바로 입는다. 못 사면 false.</summary>
        public static bool Buy(SaveData save, int set)
        {
            if (!CanBuy(save, set)) return false;
            save.Threads -= Price;
            save.OwnedOutfitSets.Add(set);
            save.OutfitSet = set;
            return true;
        }

        /// <summary>가진 의상으로 갈아입는다(0 = 평상복). 안 가진 옷이면 false.</summary>
        public static bool Wear(SaveData save, int set)
        {
            if (!Enabled || !Valid(set) || !IsOwned(save, set)) return false;
            save.OutfitSet = set;
            return true;
        }
    }
}
