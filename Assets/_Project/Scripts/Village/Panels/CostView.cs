// 역할: "드는 것" 한 묶음(멜·재료)의 아이콘·글("나무 6/8")·충분한지를 미리 만들어 둔다.
// 붙이는 곳: 없음 (일반 C# 클래스). 건물·악기 칸이 저장 값이 바뀔 때만 Set을 부르고, 그리기에서는 만들어 둔 글만 쓴다(매 프레임 새 글을 만들지 않으려고).
using BrambleSong.Logic;

namespace BrambleSong.Village
{
    public sealed class CostView
    {
        private const int MaxParts = 6;
        public readonly string[] Icons = new string[MaxParts];
        public readonly string[] Texts = new string[MaxParts];
        public readonly bool[] Enough = new bool[MaxParts];
        /// <summary>이름만("나무"), 수만("6/8"), 채움 비율(막대). 건물 칸이 줄마다 이름·수·막대를 따로 그릴 때 쓴다.</summary>
        public readonly string[] Names = new string[MaxParts];
        public readonly string[] Counts = new string[MaxParts];
        public readonly float[] Ratios = new float[MaxParts];
        public int Count;
        /// <summary>모자란 것의 이름(이유 글에 쓴다). 다 있으면 null.</summary>
        public string FirstShortName;
        /// <summary>모자란 첫 재료(멜이 모자란 것은 빼고). 다 있으면 null. 이유 글에 "어디서 나오는지"를 붙일 때 쓴다.</summary>
        public CraftMaterial? FirstShortMaterial;

        public void Set(BuildCost cost, SaveData save)
        {
            Count = 0;
            FirstShortName = null;
            FirstShortMaterial = null;
            if (cost == null) return;
            Add(VillageGui.CoinIcon, VillageText.Get("village.coins", "멜"), save.Coins, cost.Coins);
            foreach (var m in cost.Materials)
            {
                int have = save.MaterialCount(m.Kind);
                if (have < m.Amount && FirstShortMaterial == null) FirstShortMaterial = m.Kind;
                Add(VillageGui.MaterialIcon(m.Kind), VillageText.MaterialName(m.Kind), have, m.Amount);
            }
            // 목장 부품. 부품 그림은 재디자인 때 그리고, 그때까지는 원재료 아이콘을 빌려 쓴다(이름 글로 구분).
            if (cost.Parts != null)
                foreach (var p in cost.Parts)
                    Add(VillageGui.MaterialIcon(RanchWorkRules.RecipeOfPart(p.Kind).InMaterial), VillageText.Get(RanchWorkRules.PartNameKey(p.Kind), p.Kind.ToString()), RanchWorkRules.PartCount(save, p.Kind), p.Amount);
        }

        private void Add(string icon, string name, int have, int need)
        {
            if (Count >= MaxParts) return;
            Icons[Count] = icon;
            Names[Count] = name;
            Counts[Count] = have + "/" + need;
            Texts[Count] = name + " " + Counts[Count];
            Ratios[Count] = need <= 0 ? 1f : (float)have / need;
            Enough[Count] = have >= need;
            if (have < need && FirstShortName == null) FirstShortName = name;
            Count++;
        }
    }
}
