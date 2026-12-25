// 역할: 새 화풍 마을의 꽃밭·꽃덤불·텃밭 배치 표. 땅에 굽는 흙밭(Beds), 그 위와 집 둘레에 심는 것(Plants), 텃밭 앞 낮은 울타리(Fences).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 그림을 놓고, VillageLayout이 울타리 막힘과 장식 보호 구역에 쓴다.
// 왜: 네모난 생울타리·꽃 상자·테두리 친 밭이 풀밭에 따로 붙인 것처럼 떠 보였다(사용자 지적). 흙밭은 가장자리를 땅에 녹여 굽고,
//     꽃과 덤불은 한 포기씩 들쭉날쭉 심는다. 집집마다 모양을 섞는다: 집에 붙은 꽃밭, 길가 꽃덤불, 울타리 텃밭.
//     배치를 바꾸면 땅 그림을 다시 굽는다(VillageArtTests가 알려 준다).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class VillageGardens
    {
        /// <summary>흙밭 하나. 이랑(Rows)은 위에서 아래로, 이랑마다 Crops를 차례로 심는다. 밟고 지나갈 수 있다.</summary>
        public struct Bed
        {
            public float CenterX, CenterY, W, H;
            public DecorKind[] Crops;
        }

        private static readonly DecorKind[] Vegetables = { DecorKind.CropLettuce, DecorKind.CropLeaf, DecorKind.CropCabbage };

        public static readonly Bed[] Beds = !NewArtRules.VillageEnabled ? new Bed[0] : new[]
        {
            new Bed { CenterX = -15.9f, CenterY = -11.3f, W = 3.3f, H = 1.5f, Crops = Vegetables },    // 내 집 앞
            new Bed { CenterX = -7.3f, CenterY = -11.55f, W = 2.5f, H = 1.45f, Crops = Vegetables },    // 보리네
            new Bed { CenterX = -2.0f, CenterY = 2.2f, W = 3.7f, H = 1.45f, Crops = Vegetables },      // 다온네 울타리 텃밭
            new Bed { CenterX = -22.9f, CenterY = 2.75f, W = 2.5f, H = 1.45f,                           // 미루의 약초밭
                Crops = new[] { DecorKind.CropLeaf, DecorKind.FlowerPurple, DecorKind.CropLeaf } },
        };

        /// <summary>텃밭 앞 낮은 울타리 줄(x0, y0, x1, y1). 가로로만 놓는다. 가운데를 비워 밭으로 들어간다.</summary>
        public static readonly float[] Fences = !NewArtRules.VillageEnabled ? new float[0] : new[]
        {
            -4.0f, 3.35f, -2.0f, 3.35f,
            -0.8f, 3.35f, 0.2f, 3.35f,
        };

        public static readonly DecorItem[] Plants = NewArtRules.VillageEnabled ? BuildPlants() : new DecorItem[0];

        private const float CropSpacing = 0.56f, BedEdge = 0.42f;

        private static DecorItem[] BuildPlants()
        {
            var list = new List<DecorItem>();
            for (int b = 0; b < Beds.Length; b++) PlantCrops(list, Beds[b], b);

            // 내 집: 벽에 붙은 꽃밭. 문 앞은 비운다.
            Add(list, DecorKind.ShrubPink, -21.0f, -8.35f, DecorKind.ShrubWhite, -16.75f, -8.38f);
            Add(list, DecorKind.FlowerPink, -20.5f, -8.33f, DecorKind.FlowerWhite, -20.12f, -8.4f, DecorKind.FlowerYellow, -19.7f, -8.33f);
            Add(list, DecorKind.FlowerPink, -17.95f, -8.4f, DecorKind.FlowerWhite, -17.55f, -8.33f, DecorKind.FlowerPurple, -17.2f, -8.4f);
            Add(list, DecorKind.FlowerPink, -18.95f, -11.1f, DecorKind.FlowerWhite, -18.4f, -11.25f, DecorKind.Fern, -18.05f, -11.85f);

            // 보리네: 집 옆 한 무더기, 길 건너 꽃덤불.
            Add(list, DecorKind.ShrubWhite, -3.4f, -8.45f, DecorKind.FlowerYellow, -3.95f, -8.72f, DecorKind.FlowerPink, -3.05f, -8.55f);
            Add(list, DecorKind.ShrubPink, -5.0f, -10.95f, DecorKind.Fern, -4.3f, -11.1f, DecorKind.ShrubWhite, -3.6f, -10.85f);
            Add(list, DecorKind.FlowerWhite, -4.65f, -10.8f, DecorKind.FlowerPink, -4.0f, -10.8f, DecorKind.FlowerYellow, -3.05f, -10.75f, DecorKind.FlowerWhite, -2.6f, -10.6f);

            // 미루네: 벽에 붙은 꽃밭, 약초밭 곁 고사리.
            Add(list, DecorKind.FlowerPurple, -21.1f, 6.28f, DecorKind.FlowerWhite, -20.75f, 6.2f, DecorKind.FlowerPurple, -19.2f, 6.2f);
            Add(list, DecorKind.FlowerWhite, -18.8f, 6.28f, DecorKind.ShrubWhite, -17.55f, 6.2f, DecorKind.FlowerYellow, -18.2f, 6.18f);
            Add(list, DecorKind.Fern, -24.3f, 3.35f);

            // 다온네: 벽에 붙은 꽃, 텃밭 울타리 곁.
            Add(list, DecorKind.FlowerYellow, -9.45f, 5.92f, DecorKind.FlowerPink, -9.05f, 5.98f, DecorKind.FlowerWhite, -7.5f, 5.98f);
            Add(list, DecorKind.FlowerYellow, -7.05f, 5.92f, DecorKind.ShrubPink, -6.0f, 5.95f);
            Add(list, DecorKind.ShrubPink, -4.6f, 3.3f, DecorKind.FlowerYellow, -3.6f, 3.2f, DecorKind.FlowerWhite, -3.1f, 3.22f);
            Add(list, DecorKind.FlowerPurple, -2.45f, 3.2f, DecorKind.FlowerWhite, -0.5f, 3.2f, DecorKind.FlowerPink, -0.05f, 3.22f);

            // 윗마을 풀밭 길가: 굽은 길을 따라 비스듬한 꽃덤불.
            Add(list, DecorKind.ShrubWhite, -17.5f, 5.0f, DecorKind.FlowerPink, -17.05f, 4.72f, DecorKind.Fern, -16.6f, 4.55f);
            Add(list, DecorKind.ShrubPink, -16.1f, 4.15f, DecorKind.FlowerWhite, -15.6f, 3.8f, DecorKind.FlowerYellow, -15.2f, 3.45f, DecorKind.FlowerPink, -14.5f, 3.15f);
            return list.ToArray();
        }

        private static void Add(List<DecorItem> list, params object[] kindXY)
        {
            // (종류, x, y)를 한 줄에 여러 개 적어 무더기가 한눈에 보이게 한다. 시작할 때 한 번만 돈다.
            for (int i = 0; i < kindXY.Length; i += 3)
                list.Add(new DecorItem { Kind = (DecorKind)kindXY[i], X = (float)kindXY[i + 1], Y = (float)kindXY[i + 2] });
        }

        /// <summary>이랑마다 고르게 심되 조금씩 흔들고 가끔 한 포기를 비운다. 밭 번호로 정한 난수라 늘 같은 모양이다.</summary>
        private static void PlantCrops(List<DecorItem> list, Bed bed, int seed)
        {
            var rng = new SeededRandom(seed * 7919 + 30);
            int n = (int)((bed.W - 0.5f) / CropSpacing);
            float rowHeight = bed.H / bed.Crops.Length;
            for (int row = 0; row < bed.Crops.Length; row++)
                for (int i = 0; i < n; i++)
                {
                    float jx = (float)(rng.NextDouble() - 0.5) * 0.1f, jy = (float)(rng.NextDouble() - 0.5) * 0.06f;
                    if (rng.NextDouble() < 0.06) continue;
                    float x = bed.CenterX - bed.W / 2 + BedEdge + i * (bed.W - BedEdge * 2) / (n - 1) + jx;
                    list.Add(new DecorItem { Kind = bed.Crops[row], X = x, Y = bed.CenterY + bed.H / 2 - (row + 0.5f) * rowHeight - 0.2f + jy });
                }
        }

        /// <summary>낮은 울타리에 몸(반지름 radius)이 닿는지. 매 걸음 불리므로 메모리를 만들지 않는다.</summary>
        public static bool TouchesFence(float x, float y, float radius)
        {
            float reach = radius + VillageLayout.FenceHalfThickness;
            for (int i = 0; i < Fences.Length; i += 4)
            {
                float dx = x < Fences[i] ? Fences[i] - x : x > Fences[i + 2] ? x - Fences[i + 2] : 0f;
                float dy = y - Fences[i + 1];
                if (dx * dx + dy * dy < reach * reach) return true;
            }
            return false;
        }

        /// <summary>무작위 장식(꽃·풀·나무)을 두면 겹쳐 보이는 자리: 흙밭, 심은 것 둘레, 울타리.</summary>
        public static bool Covers(float x, float y)
        {
            for (int i = 0; i < Beds.Length; i++)
                if (System.Math.Abs(x - Beds[i].CenterX) < Beds[i].W / 2 + 0.4f && System.Math.Abs(y - Beds[i].CenterY) < Beds[i].H / 2 + 0.4f) return true;
            for (int i = 0; i < Plants.Length; i++)
                if ((x - Plants[i].X) * (x - Plants[i].X) + (y - Plants[i].Y) * (y - Plants[i].Y) < 0.36f) return true;
            return TouchesFence(x, y, 0.5f);
        }
    }
}
