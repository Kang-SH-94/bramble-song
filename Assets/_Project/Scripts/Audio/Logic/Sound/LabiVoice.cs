// 역할: 라비가 뜻 없는 말("라", "루", "음~")로 노래하는 목소리를 코드로 만든다.
// 붙이는 곳: 없음 (엔진 없는 코드). Voices.Render가 LabiLa·LabiLu·LabiHum 음마다 부른다.
// 왜 코드로 만드나: 녹음·AI 목소리는 이용 조건과 비용이 따로 들고 언어마다 다시 만들어야 한다.
//     뜻 없는 말은 번역이 필요 없고, 음 높이를 마음대로 바꿔 어느 완성곡에나 붙일 수 있다.
// 만드는 법: 사람·동물 목소리는 성대 소리(배음 여럿)가 입안을 지나며 몇 군데(포먼트)가 커진 소리다.
//     배음을 하나씩 더하면서, 입 모양에 맞는 자리의 배음을 키운다. 입 모양이 "ㄹ"에서 "ㅏ"로 바뀌면 "라"로 들린다.
using System;

namespace BrambleSong.Logic.Sound
{
    public static class LabiVoice
    {
        private const double TwoPi = Math.PI * 2.0;
        /// <summary>입 모양을 다시 계산하는 간격(표본). 짧을수록 매끈하지만 느리다(64 = 약 1.5ms).</summary>
        private const int Block = 64;
        /// <summary>이보다 높은 배음은 만들지 않는다. 날카로운 고음은 귀가 피로하다(소리 규칙).</summary>
        private const double TopHz = 7000;

        // 입 모양: 포먼트 넷의 높이(Hz)와 크기. 사람 어른보다 조금 높여(작은 몸집) 작은 짐승 같은 귀여운 목소리로 둔다.
        private static double FormantHz(int shape, int i)
        {
            switch (shape * 4 + i)
            {
                case 0: return 430;  case 1: return 1350; case 2: return 3050; case 3: return 4100;  // ㄹ (혀가 닿은 순간)
                case 4: return 900;  case 5: return 1480; case 6: return 3100; case 7: return 4200;  // ㅏ
                case 8: return 430;  case 9: return 960;  case 10: return 2850; case 11: return 3900; // ㅜ
                default: return i == 0 ? 300 : i == 1 ? 1150 : i == 2 ? 2500 : 3700;                   // ㅁ (입 다묾)
            }
        }

        private static double FormantGain(int shape, int i)
        {
            switch (shape)
            {
                case 0: return i == 0 ? 0.7 : i == 1 ? 0.18 : i == 2 ? 0.1 : 0.04;
                case 1: return i == 0 ? 1.0 : i == 1 ? 0.62 : i == 2 ? 0.2 : 0.1;
                case 2: return i == 0 ? 1.0 : i == 1 ? 0.3 : i == 2 ? 0.06 : 0.03;
                default: return i == 0 ? 0.8 : i == 1 ? 0.08 : i == 2 ? 0.03 : 0.01;
            }
        }

        private static readonly double[] Width = { 130, 160, 240, 320 };

        /// <param name="held">누르고 있는 표본 수. 그 뒤는 숨이 빠지듯 줄어든다.</param>
        /// <param name="seed">같은 값이면 같은 소리. 음마다 목소리 크기·떨림을 조금씩 다르게 해 여럿이 부르면 합창처럼 들린다.</param>
        public static void Render(Voice voice, float[] b, double hz, int held, uint seed)
        {
            int sr = SoundMath.SampleRate;
            var rng = new NoiseRng(seed * 2654435761u + 99u);
            int from = voice == Voice.LabiHum ? 3 : 0;
            int to = voice == Voice.LabiLa ? 1 : voice == Voice.LabiLu ? 2 : 3;
            double size = 1 + 0.035 * rng.NextSigned();          // 몸집(포먼트 높이) 차이
            double vibHz = 5.1 + 0.5 * rng.NextSigned();
            double vibPhase = rng.Next01() * TwoPi;
            double scoop = 0.025 + 0.012 * rng.Next01();         // 음을 아래에서 살짝 끌어올려 부르기 시작한다
            int harmonics = Math.Max(1, Math.Min(40, (int)(TopHz / hz)));
            var amp = new double[harmonics + 1];
            var target = new double[harmonics + 1];
            int attack = (int)((voice == Voice.LabiHum ? 0.09 : 0.035) * sr);
            int release = (int)(0.16 * sr);
            double phase = 0, drift = 0;
            var air = new StateVariableFilter(2600, 0.9);
            for (int start = 0; start < b.Length; start += Block)
            {
                double t = (double)start / sr;
                // ㄹ → 모음: 혀가 0.045초 붙어 있다가 0.06초 동안 떨어진다.
                double open = Smooth((t - 0.045) / 0.06);
                double power = 0;
                for (int k = 1; k <= harmonics; k++)
                {
                    double f = k * hz, a = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        double fc = (FormantHz(from, i) + (FormantHz(to, i) - FormantHz(from, i)) * open) * size;
                        double g = FormantGain(from, i) + (FormantGain(to, i) - FormantGain(from, i)) * open;
                        // 높은 음에서는 배음 사이가 넓어 포먼트를 비켜 가기 쉽다. 폭을 음 높이만큼 넓혀 소리가 비지 않게 한다.
                        double d = (f - fc) / (Width[i] + hz * 0.35);
                        a += g / (1 + d * d);
                    }
                    a /= Math.Pow(k, 0.55); // 성대 소리는 높은 배음일수록 약하다
                    target[k] = a;
                    power += a * a;
                }
                // 음 높이마다 크기가 들쭉날쭉하지 않게 고르게 맞춘다. ㄹ 순간은 조금 작다.
                double level = (0.55 + 0.45 * open) * 0.5 / Math.Sqrt(power + 1e-9);
                drift = drift * 0.995 + rng.NextSigned() * 0.00012;
                int n = Math.Min(Block, b.Length - start);
                for (int j = 0; j < n; j++)
                {
                    int s = start + j;
                    float env;
                    if (s < attack) env = (float)s / attack;
                    else if (s < held) env = 1f - 0.1f * Math.Min(1f, (float)(s - attack) / sr);
                    else env = 0.9f * Math.Max(0f, 1f - (float)(s - held) / release);
                    if (s > held && env <= 0) return;
                    double ts = (double)s / sr;
                    double vib = 0.0065 * Smooth((ts - 0.28) / 0.35) * Math.Sin(TwoPi * vibHz * ts + vibPhase);
                    double bend = -scoop * Math.Exp(-ts / 0.035);
                    phase += TwoPi * hz * (1 + vib + bend + drift) / sr;
                    if (phase > TwoPi) phase -= TwoPi;
                    double mix = (double)(j + 1) / Block, sum = 0;
                    // sin(kx)를 앞 두 값으로 이어 구한다(배음마다 Math.Sin을 부르면 곡 하나 만드는 데 몇 배 걸린다).
                    double two = 2 * Math.Cos(phase), s0 = 0, s1 = Math.Sin(phase);
                    for (int k = 1; k <= harmonics; k++)
                    {
                        sum += (start == 0 ? target[k] * level : amp[k] + (target[k] * level - amp[k]) * mix) * s1;
                        double next = two * s1 - s0;
                        s0 = s1;
                        s1 = next;
                    }
                    air.Process(rng.NextSigned());
                    b[s] = (float)(sum + air.Band * (voice == Voice.LabiHum ? 0.004 : 0.014)) * env;
                }
                for (int k = 1; k <= harmonics; k++) amp[k] = target[k] * level;
            }
        }

        private static double Smooth(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return x * x * (3 - 2 * x);
        }
    }
}
