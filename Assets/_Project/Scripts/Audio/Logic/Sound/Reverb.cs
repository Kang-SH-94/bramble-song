// 역할: 소리에 공간의 울림(리버브)을 더한다. Freeverb 방식(빗살 필터 여럿 + 전역 통과 필터)을 작게 줄인 것.
// 붙이는 곳: 없음 (엔진 없는 코드). Mixer가 곡 하나를 다 섞은 뒤 한 번 쓴다.
// 게임 안에서 실시간으로 울림을 돌리지 않고 파일에 미리 굽는다(실행 중 CPU를 안 쓰려고, 성능 규칙).
namespace BrambleSong.Logic.Sound
{
    public sealed class Reverb
    {
        private sealed class Comb
        {
            private readonly float[] buf;
            private int idx;
            private float store;
            public float Feedback;
            public float Damp;

            public Comb(int size) { buf = new float[size]; }

            public float Process(float x)
            {
                float y = buf[idx];
                store = y * (1 - Damp) + store * Damp;
                buf[idx] = x + store * Feedback;
                if (++idx >= buf.Length) idx = 0;
                return y;
            }
        }

        private sealed class AllPass
        {
            private readonly float[] buf;
            private int idx;

            public AllPass(int size) { buf = new float[size]; }

            public float Process(float x)
            {
                float b = buf[idx];
                float y = -x + b;
                buf[idx] = x + b * 0.5f;
                if (++idx >= buf.Length) idx = 0;
                return y;
            }
        }

        // 44.1kHz 기준 Freeverb 길이. 왼쪽·오른쪽을 조금 다르게 해서 넓게 들리게 한다.
        private static readonly int[] CombSizes = { 1116, 1188, 1277, 1356, 1422, 1491 };
        private static readonly int[] AllPassSizes = { 556, 441, 341 };
        private const int StereoSpread = 23;

        private readonly Comb[] left;
        private readonly Comb[] right;
        private readonly AllPass[] apLeft;
        private readonly AllPass[] apRight;

        /// <param name="roomSize">0~1. 클수록 울림이 오래 남는다.</param>
        public Reverb(float roomSize, float damping = 0.45f)
        {
            left = new Comb[CombSizes.Length];
            right = new Comb[CombSizes.Length];
            for (int i = 0; i < CombSizes.Length; i++)
            {
                left[i] = new Comb(CombSizes[i]) { Feedback = 0.7f + roomSize * 0.27f, Damp = damping };
                right[i] = new Comb(CombSizes[i] + StereoSpread) { Feedback = 0.7f + roomSize * 0.27f, Damp = damping };
            }
            apLeft = new AllPass[AllPassSizes.Length];
            apRight = new AllPass[AllPassSizes.Length];
            for (int i = 0; i < AllPassSizes.Length; i++)
            {
                apLeft[i] = new AllPass(AllPassSizes[i]);
                apRight[i] = new AllPass(AllPassSizes[i] + StereoSpread);
            }
        }

        /// <summary>send(왼쪽·오른쪽 섞인 입력)를 받아 울림만 out에 더한다.</summary>
        public void Process(float[] sendL, float[] sendR, float[] outL, float[] outR, float wet)
        {
            for (int n = 0; n < sendL.Length; n++)
            {
                float input = (sendL[n] + sendR[n]) * 0.08f;
                float l = 0, r = 0;
                for (int i = 0; i < left.Length; i++)
                {
                    l += left[i].Process(input);
                    r += right[i].Process(input);
                }
                for (int i = 0; i < apLeft.Length; i++)
                {
                    l = apLeft[i].Process(l);
                    r = apRight[i].Process(r);
                }
                outL[n] += l * wet;
                outR[n] += r * wet;
            }
        }
    }
}
