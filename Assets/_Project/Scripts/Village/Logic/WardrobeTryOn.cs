// 역할: 옷장에서 아직 안 가진 색을 부위마다 입어 보는 상태와, 입어 본 것을 한 번에 사는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). WardrobeSection(옷장 탭)이 하나 들고 있다. 저장하지 않는다: 창을 닫으면 원래 옷이다.
// 왜 부위마다 따로 남기나: 다른 부위를 누를 때 앞에 입어 본 것이 벗겨지면 전체 차림을 미리 볼 수 없다(사용자 지적).
namespace BrambleSong.Logic
{
    public sealed class WardrobeTryOn
    {
        // 부위마다 입어 보는 색. -1이면 입은 색 그대로.
        private readonly int[] trying = { -1, -1, -1 };

        /// <summary>입어 보는 색. 없으면 -1. 그 사이 가진 색이 됐으면 입어 보는 것으로 치지 않는다(값을 두 번 받지 않게).</summary>
        public int Color(SaveData save, OutfitPart part)
        {
            int c = trying[(int)part];
            return c >= 0 && !WardrobeRules.IsOwned(save, part, c) ? c : -1;
        }

        /// <summary>큰 그림에 보여 줄 색: 입어 보는 색, 없으면 입은 색.</summary>
        public int Shown(SaveData save, OutfitPart part)
        {
            int c = Color(save, part);
            return c >= 0 ? c : WardrobeRules.Worn(save, part);
        }

        /// <summary>
        /// 색 칸을 눌렀다. 안 가진 색은 입어 보고, 입어 보던 색을 다시 누르면 벗는다. 가진 색은 바로 입는다.
        /// 다른 부위에서 입어 보던 것은 그대로 둔다. 입은 옷(저장)이 바뀌었으면 true.
        /// </summary>
        public bool Pick(SaveData save, OutfitPart part, int color)
        {
            if (!WardrobeRules.Valid(color)) return false;
            if (!WardrobeRules.IsOwned(save, part, color))
            {
                trying[(int)part] = trying[(int)part] == color ? -1 : color;
                return false;
            }
            trying[(int)part] = -1;
            return WardrobeRules.Worn(save, part) != color && WardrobeRules.Wear(save, part, color);
        }

        public void Clear()
        {
            for (int i = 0; i < trying.Length; i++) trying[i] = -1;
        }

        /// <summary>살 색의 수.</summary>
        public int Count(SaveData save)
        {
            int n = 0;
            for (int p = 0; p < WardrobeRules.PartCount; p++) if (Color(save, (OutfitPart)p) >= 0) n++;
            return n;
        }

        /// <summary>입어 본 것 모두의 값(실타래).</summary>
        public int Cost(SaveData save) { return Count(save) * WardrobeRules.Price; }

        /// <summary>모자란 실타래. 넉넉하면 0.</summary>
        public int Short(SaveData save) { return System.Math.Max(0, Cost(save) - save.Threads); }

        public bool CanBuy(SaveData save) { return Count(save) > 0 && Short(save) == 0; }

        /// <summary>입어 본 것을 모두 사서 입는다. 합계가 모자라면 하나도 사지 않는다. 쓴 실타래를 돌려준다(0 = 못 삼).</summary>
        public int BuyAll(SaveData save)
        {
            if (!CanBuy(save)) return 0;
            int cost = Cost(save);
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                int c = Color(save, (OutfitPart)p);
                if (c >= 0) WardrobeRules.Buy(save, (OutfitPart)p, c);
            }
            Clear();
            return cost;
        }
    }
}
