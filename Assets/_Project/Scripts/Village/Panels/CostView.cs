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
        /// <summary>그 칸이 재료인지 목장 부품인지(멜·깃털은 둘 다 null). 칸마다 어디서 얻는지 알려 줄 때 쓴다.</summary>
        public readonly CraftMaterial?[] MaterialOf = new CraftMaterial?[MaxParts];
        public readonly RanchPart?[] PartOf = new RanchPart?[MaxParts];
        /// <summary>모자란 수(다 있으면 0).</summary>
        public readonly int[] Short = new int[MaxParts];
        public int Count;
        /// <summary>모자란 것의 이름(이유 글에 쓴다). 다 있으면 null.</summary>
        public string FirstShortName;
        /// <summary>모자란 첫 재료(멜이 모자란 것은 빼고). 다 있으면 null. 이유 글에 "어디서 나오는지"를 붙일 때 쓴다.</summary>
        public CraftMaterial? FirstShortMaterial;
        /// <summary>모자란 첫 목장 부품. 이유 글이 "서식지에서 주워 와요" 대신 만드는 곳(일 맡기기)을 알려 준다.</summary>
        public RanchPart? FirstShortPart;

        public void Set(BuildCost cost, SaveData save)
        {
            Clear();
            if (cost == null) return;
            Add(VillageGui.CoinIcon, VillageText.Get("village.coins", "멜"), save.Coins, cost.Coins);
            AddItems(cost, save);
        }

        public void Clear()
        {
            Count = 0;
            FirstShortName = null;
            FirstShortMaterial = null;
            FirstShortPart = null;
        }

        /// <summary>멜을 뺀 재료와 부품만 더한다(폭풍 방울처럼 멜이 들지 않는 것).</summary>
        public void AddItems(BuildCost cost, SaveData save)
        {
            foreach (var m in cost.Materials)
            {
                int have = save.MaterialCount(m.Kind);
                if (have < m.Amount && FirstShortMaterial == null) FirstShortMaterial = m.Kind;
                Add(VillageGui.MaterialIcon(m.Kind), VillageText.MaterialName(m.Kind), have, m.Amount, m.Kind);
            }
            // 목장 부품: "일 맡기기" 탭과 같은 그림을 써서 같은 물건으로 읽히게 한다.
            if (cost.Parts != null)
                foreach (var p in cost.Parts)
                {
                    int have = RanchWorkRules.PartCount(save, p.Kind);
                    if (have < p.Amount && FirstShortPart == null) FirstShortPart = p.Kind;
                    Add(VillageGui.PartIcon(p.Kind), VillageText.Get(RanchWorkRules.PartNameKey(p.Kind), p.Kind.ToString()), have, p.Amount, null, p.Kind);
                }
        }

        public void Add(string icon, string name, int have, int need, CraftMaterial? material = null, RanchPart? part = null)
        {
            if (Count >= MaxParts) return;
            Icons[Count] = icon;
            Names[Count] = name;
            Counts[Count] = have + "/" + need;
            Texts[Count] = name + " " + Counts[Count];
            Ratios[Count] = need <= 0 ? 1f : (float)have / need;
            Enough[Count] = have >= need;
            Short[Count] = System.Math.Max(0, need - have);
            MaterialOf[Count] = material;
            PartOf[Count] = part;
            if (have < need && FirstShortName == null) FirstShortName = name;
            Count++;
        }
    }
}
