// 역할: 다 큰 라비의 큰 수채 그림을 새끼 비율(큰 머리, 짧은 몸·다리)로 다시 그린다. 픽셀 배열만 다루는 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. PictureCache가 새끼 그림을 읽을 때 한 번 부른다. 종마다 다른 것은 턱 높이 한 줄뿐이다.
// 왜: 종이 100종까지 늘 예정이라 새끼 그림을 따로 그리지 않는다. 얼굴이 찌그러지지 않게 턱 위는 가로세로 똑같은 배율로만 키우고,
//     턱 아래 짧은 띠에서만 몸 배율로 이어 준다(다람쥐 얼굴 지적).
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class LabiKidPicture
    {
        public const float Head = 1.28f, Body = 0.86f, Legs = 0.80f, Band = 0.22f;

        // 정면 그림(front)에서 턱이 있는 높이(그림이 있는 칸의 위에서부터 0~1). 그림을 바꾸면 다시 잰다.
        // 머리와 몸이 한 덩어리거나 옆으로 누운 종(솜사탕·잉어·달팽이 등)은 적지 않는다: 모양은 그대로 두고 작게만 보인다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Dictionary<string, float> Chins = new Dictionary<string, float>
        {
            { "squirrel", 0.51f }, { "fox", 0.45f }, { "mouse", 0.46f }, { "rabbit", 0.51f }, { "bird", 0.46f }, { "hedgehog", 0.63f },
            { "butterfly", 0.59f }, { "owl", 0.43f }, { "bear", 0.46f }, { "bison", 0.50f }, { "boar", 0.58f }, { "cometbird", 0.24f },
            { "croc", 0.33f }, { "crystalpangolin", 0.35f }, { "deer", 0.39f }, { "elk", 0.42f }, { "flowerbadger", 0.37f }, { "hawk", 0.27f },
            { "ladybug", 0.50f }, { "mistheron", 0.20f }, { "mole", 0.48f }, { "moth", 0.52f }, { "otter", 0.30f }, { "panther", 0.32f },
            { "raccoon", 0.42f }, { "rhino", 0.58f }, { "sheep", 0.48f }, { "snake", 0.35f }, { "songbird", 0.34f }, { "starcat", 0.44f },
            { "tapir", 0.52f }, { "toad", 0.52f }, { "turtle", 0.38f }, { "ursa", 0.33f }, { "wolf", 0.38f },
        };

        /// <summary>턱 높이. 0이면 모양을 바꾸지 않는 종이다.</summary>
        public static float ChinOf(string species)
        {
            float c;
            return Chins.TryGetValue(species, out c) ? c : 0f;
        }

        /// <summary>
        /// 새끼 그림을 만든다. rgba는 아래 줄부터 놓인 픽셀(Unity 텍스처 순서). chin이 0이면 빈 둘레만 잘라 돌려준다.
        /// 성능: 320×256 한 장을 한 번 훑는다(그림을 읽을 때 한 번뿐, 매 프레임 부르지 않는다).
        /// </summary>
        public static byte[] Shape(byte[] rgba, int w, int h, float chin, out int outW, out int outH)
        {
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (rgba[(y * w + x) * 4 + 3] > 8)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            if (maxX < 0) { outW = w; outH = h; return rgba; }
            int bw = maxX - minX + 1, bh = maxY - minY + 1;

            // 위에서부터 줄마다의 가로·세로 배율. 세로 배율을 쌓아 새 높이를 얻는다.
            var wide = new float[bh];
            var at = new float[bh + 1];
            for (int i = 0; i < bh; i++)
            {
                float t = chin <= 0f ? 0f : Clamp01(((float)i / bh - chin) / Band);
                t = chin <= 0f ? 0f : 1f - t * t * (3f - 2f * t);
                wide[i] = chin <= 0f ? 1f : Body + (Head - Body) * t;
                at[i + 1] = at[i] + (chin <= 0f ? 1f : Legs + (Head - Legs) * t);
            }
            float mid = NeckX(rgba, w, minX, minY, bw, bh, chin);
            outH = Math.Max(1, (int)at[bh]);
            float reach = Math.Max(mid, bw - mid) * (chin <= 0f ? 1f : Head);
            outW = (int)Math.Ceiling(reach * 2f) + 2;
            var result = new byte[outW * outH * 4];
            int row = 0;
            for (int oy = 0; oy < outH; oy++)
            {
                while (row < bh - 1 && at[row + 1] <= oy) row++;
                float sy = Math.Min(bh - 1, row + (oy - at[row]) / (at[row + 1] - at[row])), scale = wide[row];
                for (int ox = 0; ox < outW; ox++)
                    Sample(rgba, w, minX, minY, bw, bh, (ox - outW / 2f) / scale + mid, sy, result, ((outH - 1 - oy) * outW + ox) * 4);
            }
            return result;
        }

        // 턱 높이에서 그림의 가운데: 여기를 축으로 키우고 줄여야 머리가 몸에서 옆으로 밀리지 않는다.
        private static float NeckX(byte[] rgba, int w, int minX, int minY, int bw, int bh, float chin)
        {
            if (chin <= 0f) return bw / 2f;
            int row = (int)(bh * chin);
            double sum = 0, weight = 0;
            for (int i = Math.Max(0, row - 4); i < Math.Min(bh, row + 6); i++)
                for (int x = 0; x < bw; x++)
                {
                    int a = rgba[((minY + bh - 1 - i) * w + minX + x) * 4 + 3];
                    sum += (double)a * x;
                    weight += a;
                }
            return weight > 0 ? (float)(sum / weight) : bw / 2f;
        }

        // 네 이웃을 섞는다. 투명한 칸의 색이 섞여 테두리가 어두워지지 않게 불투명도로 무게를 준다.
        private static void Sample(byte[] src, int w, int minX, int minY, int bw, int bh, float x, float y, byte[] dst, int o)
        {
            if (x < 0f || x > bw - 1) return;
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0, r = 0f, g = 0f, b = 0f, a = 0f;
            for (int k = 0; k < 4; k++)
            {
                int px = Math.Min(bw - 1, x0 + (k & 1)), py = Math.Min(bh - 1, y0 + (k >> 1));
                float part = ((k & 1) == 1 ? fx : 1f - fx) * (k > 1 ? fy : 1f - fy);
                int i = ((minY + bh - 1 - py) * w + minX + px) * 4;
                float pa = part * src[i + 3];
                r += src[i] * pa;
                g += src[i + 1] * pa;
                b += src[i + 2] * pa;
                a += pa;
            }
            if (a < 0.5f) return;
            dst[o] = (byte)Math.Min(255f, r / a + 0.5f);
            dst[o + 1] = (byte)Math.Min(255f, g / a + 0.5f);
            dst[o + 2] = (byte)Math.Min(255f, b / a + 0.5f);
            dst[o + 3] = (byte)Math.Min(255f, a + 0.5f);
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
