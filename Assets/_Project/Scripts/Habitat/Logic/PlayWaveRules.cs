// 역할: 연주할 때 목동 둘레로 퍼지는 물결의 크기·진하기와 그림 픽셀을 정하는 계산(엔진 없음).
// 붙이는 곳: 없음. Habitat/PlayWave(그리기)가 부른다. 테스트 PlayWaveRulesTests.
// 왜: 승인된 부르기 시안은 소리가 물결로 퍼졌는데 게임은 네모 점을 이은 원이었다(사용자 지적 12-26).
using System;

namespace BrambleSong.Logic
{
    public static class PlayWaveRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 점선 원으로 범위를 보여 준다.</summary>
        public static readonly bool Enabled = true;
        /// <summary>한 번에 퍼지는 물결 수와, 1초에 범위의 몇 배를 가는지(시안과 같음).</summary>
        public const int Count = 3;
        public const float Speed = 0.45f;
        /// <summary>물결이 이만큼 간 뒤부터 사라진다. 끝까지 뚜렷해야 사라지는 자리가 범위 끝으로 읽힌다.</summary>
        public const float FadeFrom = 0.85f;
        /// <summary>연주 중 진하기와, 악기만 들고 있을 때 진하기(범위를 미리 보는 용도라 옅게).</summary>
        public const float PlayingAlpha = 0.6f, IdleAlpha = 0.3f;
        /// <summary>물결 그림 한 변(픽셀)과 고리 두께(반지름의 몇 배).</summary>
        public const int Size = 256;
        private const float Band = 0.045f;

        /// <summary>index번째 물결이 범위의 어디까지 갔는지(0~1).</summary>
        public static float Reach(float time, int index)
        {
            float q = time * Speed + index / (float)Count;
            return q - (float)Math.Floor(q);
        }

        /// <summary>물결의 진하기. playing: 연주 중인 정도(0 = 들고만 있음, 1 = 연주 중). 들고만 있을 때는 한 겹만 옅게 퍼진다.</summary>
        public static float Alpha(float reach, int index, float playing)
        {
            float strength = index == 0 ? IdleAlpha + (PlayingAlpha - IdleAlpha) * playing : PlayingAlpha * playing;
            float born = Math.Min(1f, reach / 0.08f);
            float fade = reach <= FadeFrom ? 1f : Math.Max(0f, (1f - reach) / (1f - FadeFrom));
            return strength * born * fade * (1f - 0.35f * reach);
        }

        /// <summary>부드러운 고리 그림(RGBA). 금빛 띠의 안팎에 옅은 어두운 테를 둘러 밝은 잔디와 밤에 모두 보인다.</summary>
        public static byte[] Pixels()
        {
            var px = new byte[Size * Size * 4];
            float half = Size / 2f;
            float middle = 1f - Band * 1.6f; // 어두운 테까지 그림 안에 들어오게
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                    float off = Math.Abs((float)Math.Sqrt(dx * dx + dy * dy) - middle) / Band;
                    float light = Math.Max(0f, 1f - off);
                    float dark = Math.Max(0f, 1f - off / 1.6f) * 0.45f;
                    float a = Math.Max(light, dark);
                    if (a <= 0f) continue;
                    float k = light / a; // 1 = 금빛, 0 = 어두운 테
                    int i = (y * Size + x) * 4;
                    px[i] = (byte)(60 + (250 - 60) * k);
                    px[i + 1] = (byte)(46 + (224 - 46) * k);
                    px[i + 2] = (byte)(24 + (142 - 24) * k);
                    px[i + 3] = (byte)(255 * a);
                }
            return px;
        }
    }
}
