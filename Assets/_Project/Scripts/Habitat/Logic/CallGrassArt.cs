// 역할: 부르는 동안 숨은 라비 둘레에서 갈라지는 풀포기 그림의 픽셀을 만든다(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatCallView가 시작할 때 한 번 불러 Sprite로 바꾼다.
// 왜 따로 그리나: 바닥에 늘 깔린 풀(blend.tuft)과 같은 그림을 쓰면 잔디에 묻혀, 라비가 지나가도 풀이 안 보였다(사용자 지적).
//   그래서 잔디보다 짙은 잎과 밝은 잎을 섞고, 눕는 정도마다 따로 그린다(그림을 돌리거나 늘리면 픽셀이 일그러진다, 작업 규칙 10번).
using System;

namespace BrambleSong.Logic
{
    public static class CallGrassArt
    {
        /// <summary>그림 한 장 크기(두 배 촘촘 그림, 1칸 = 64픽셀). 0.75칸 × 0.56칸: 라비를 가릴 만큼이되 덤불보다 작다.</summary>
        public const int Width = 48, Height = 36;
        /// <summary>모양 가짓수와, 왼쪽으로 눕기(0)~곧게(2)~오른쪽으로 눕기(4) 단계 수.</summary>
        public const int Variants = 3, Leans = 5, Upright = 2;
        private const int Blades = 9;

        // 잎 색(RGB). 승인된 시안의 풀 색에 가장 짙은 색을 더해 밝은 잔디 위에서도 윤곽이 읽힌다.
        private static readonly int[] Colors = { 0x55792c, 0x9db455, 0x466a24, 0x7f9f42, 0x35531d };

        /// <summary>눕는 정도(-1 왼쪽 ~ 1 오른쪽)를 그림 단계로 바꾼다.</summary>
        public static int LeanStep(double lean)
        {
            return Math.Max(0, Math.Min(Leans - 1, (int)Math.Round((lean + 1) / 2 * (Leans - 1))));
        }

        /// <summary>풀포기 한 장(왼쪽 아래부터 RGBA 4바이트씩).</summary>
        public static byte[] Pixels(int variant, int leanStep)
        {
            var px = new byte[Width * Height * 4];
            double lean = (leanStep - Upright) / (double)Upright;
            for (int k = 0; k < Blades; k++)
            {
                // 가운데 잎이 가장 길고 바깥으로 갈수록 짧고 벌어진다.
                int side = k - Blades / 2;
                double length = Height - 6 - Math.Abs(side) * 2.2 - (variant * 5 + k * 7) % 6;
                int foot = (k * 3 + variant) % 4 + (Math.Abs(side) > 2 ? 2 : 0); // 밑동을 들쭉날쭉하게: 줄이 맞으면 잘라 붙인 것처럼 보인다
                double root = Width / 2.0 + side * 3.0;
                double bend = side * 1.1 + lean * 6;
                int color = Colors[(k * 2 + variant) % Colors.Length];
                for (int y = 0; y < length; y++)
                {
                    double up = y / length;
                    double middle = root + bend * up * up;
                    double half = 2.3 * (1 - up) + 0.5;
                    // 밑동은 어둡게: 땅에서 자란 것처럼 보인다.
                    double shade = 0.72 + 0.28 * Math.Min(1, up * 2.5);
                    for (int x = (int)Math.Ceiling(middle - half - 0.5); x + 0.5 <= middle + half; x++)
                    {
                        if (x < 0 || x >= Width) continue;
                        // 빛은 왼쪽 위에서 온다: 잎의 오른쪽 가장자리를 조금 어둡게.
                        double lit = x + 0.5 > middle + half * 0.3 ? shade * 0.82 : shade;
                        int i = ((y + foot) * Width + x) * 4;
                        px[i] = (byte)((color >> 16 & 255) * lit);
                        px[i + 1] = (byte)((color >> 8 & 255) * lit);
                        px[i + 2] = (byte)((color & 255) * lit);
                        px[i + 3] = 255;
                    }
                }
            }
            return px;
        }
    }
}
