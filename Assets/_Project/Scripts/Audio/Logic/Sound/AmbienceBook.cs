// 역할: 서식지·마을의 환경음(바람, 물, 개구리, 물방울, 비, 밤벌레). 20초 안팎을 이음매 없이 되풀이한다.
// 붙이는 곳: 없음 (엔진 없는 코드). SoundBank가 목록을 돈다.
// 이음매: 깔린 소음은 끝과 처음을 겹쳐 서서히 바꾸고(교차 페이드), 짹·똑 같은 낱소리는 넘친 꼬리를 처음에 더한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    public static class AmbienceBook
    {
        private const double LoopSeconds = 24;
        private const double Overlap = 2;

        public static IEnumerable<SoundEntry> Entries()
        {
            yield return Amb(SoundKeys.AmbGlade, -33, 0.35f, (bed, ev, rng) =>
            {
                Wind(bed, 500, 0.8f, 1);
                for (int i = 0; i < 7; i++) Bird(ev, rng.Next01() * LoopSeconds, ref rng);
            });
            yield return Amb(SoundKeys.AmbSpring, -31, 0.3f, (bed, ev, rng) =>
            {
                // 물 흐르는 소리: 가운데 높이가 천천히 흔들리는 대역 소음 두 겹.
                Fx.Noise(bed, 0, bed.Length / (double)SoundMath.SampleRate, 1300, 900, 0.9, 0.5f, 1.0, 2);
                Fx.Noise(bed, 0, bed.Length / (double)SoundMath.SampleRate, 600, 800, 0.9, 0.5f, 1.0, 3);
                Flatten(bed);
                for (int i = 0; i < 90; i++)
                {
                    double t = rng.Next01() * LoopSeconds;
                    double f = 500 + rng.Next01() * 700;
                    Fx.Tone(ev, t, 0.03, f, f * 1.8, 0.08f + rng.Next01() * 0.08f, 80);
                }
            });
            yield return Amb(SoundKeys.AmbSwamp, -32, 0.3f, (bed, ev, rng) =>
            {
                Wind(bed, 280, 0.6f, 4);
                for (int i = 0; i < 9; i++) Frog(ev, rng.Next01() * LoopSeconds, 140 + rng.Next01() * 80, ref rng);
                // 멀리서 우는 벌레: 아주 작게.
                for (int i = 0; i < 5; i++)
                {
                    double t = rng.Next01() * LoopSeconds;
                    for (int k = 0; k < 20; k++) Fx.Tone(ev, t + k * 0.035, 0.02, 1900, 1950, 0.03f, 60);
                }
            });
            yield return Amb(SoundKeys.AmbCave, -34, 0.75f, (bed, ev, rng) =>
            {
                Wind(bed, 180, 1f, 5);
                for (int i = 0; i < 11; i++)
                {
                    double t = rng.Next01() * LoopSeconds;
                    double f = 900 + rng.Next01() * 900;
                    Fx.Tone(ev, t, 0.06, f * 1.6, f, 0.35f, 45);
                }
            });
            yield return Amb(SoundKeys.AmbRain, -30, 0.25f, (bed, ev, rng) =>
            {
                double len = bed.Length / (double)SoundMath.SampleRate;
                Fx.Noise(bed, 0, len, 3000, 3000, 0.7, 0.6f, 1.0, 6);
                Fx.Noise(bed, 0, len, 900, 900, 0.7, 0.4f, 1.0, 7);
                Flatten(bed);
                for (int i = 0; i < 160; i++)
                {
                    double t = rng.Next01() * LoopSeconds;
                    Fx.Noise(ev, t, 0.012, 2500 + rng.Next01() * 2000, 2000, 2, 0.15f, 0.001, 100u + (uint)i);
                }
            });
            // 폭풍: 낮게 웅웅대는 바람(천천히 세졌다 약해짐)에 굵은 빗소리. 높은 쉭 소리는 작게 둔다(귀 피로 규칙).
            yield return Amb(SoundKeys.AmbStorm, -27, 0.3f, (bed, ev, rng) =>
            {
                double len = bed.Length / (double)SoundMath.SampleRate;
                Fx.Noise(bed, 0, len, 2400, 2400, 0.7, 0.45f, 1.0, 31);
                Fx.Noise(bed, 0, len, 700, 700, 0.7, 0.5f, 1.0, 32);
                Flatten(bed);
                // 휘몰아치는 바람: 높이가 오르내리는 대역 소음을 엇갈려 겹친다.
                for (int i = 0; i < 7; i++)
                {
                    double t = i * LoopSeconds / 7 + rng.Next01() * 1.5;
                    double f = 260 + rng.Next01() * 160;
                    Fx.Noise(ev, t, 2.6, f, f * 1.7, 5, 0.5f, 1.2, 300u + (uint)i);
                    Fx.Noise(ev, t + 1.6, 2.4, f * 1.6, f * 0.8, 5, 0.4f, 0.8, 320u + (uint)i);
                }
            });
            yield return Amb(SoundKeys.AmbNight, -35, 0.3f, (bed, ev, rng) =>
            {
                Wind(bed, 350, 0.5f, 8);
                // 귀뚜라미: 짧은 펄스 세 번을 0.7초마다. 높은 소리라 아주 작게 둔다(귀 피로 규칙).
                for (double t = 0.2; t < LoopSeconds; t += 0.7 + rng.Next01() * 0.15)
                {
                    for (int k = 0; k < 3; k++) Fx.Tone(ev, t + k * 0.03, 0.022, 3600, 3600, 0.05f, 90);
                }
                for (double t = 0.5; t < LoopSeconds; t += 1.1 + rng.Next01() * 0.3)
                {
                    for (int k = 0; k < 4; k++) Fx.Tone(ev, t + k * 0.028, 0.02, 3100, 3100, 0.035f, 90);
                }
            });
            yield return Amb(SoundKeys.AmbVillage, -34, 0.35f, (bed, ev, rng) =>
            {
                Wind(bed, 450, 0.6f, 9);
                for (int i = 0; i < 4; i++) Bird(ev, rng.Next01() * LoopSeconds, ref rng);
                // 바람 종: 5음 음계(장조 펜타토닉)라 아무렇게 울려도 어울린다.
                int[] chime = { 79, 81, 84, 86, 88 };
                for (int i = 0; i < 6; i++)
                {
                    double t = rng.Next01() * LoopSeconds;
                    Fx.Note(ev, t, Voice.Bell, chime[(int)(rng.Next01() * chime.Length) % chime.Length], 0.5, 0.06f, 200u + (uint)i);
                }
            });
        }

        private delegate void Draw(float[] bed, float[] events, NoiseRng rng);

        private static SoundEntry Amb(string key, double rmsDb, float reverb, Draw draw)
        {
            return new SoundEntry
            {
                Key = key,
                Category = SoundCategory.Ambience,
                Render = () =>
                {
                    int sr = SoundMath.SampleRate;
                    int loop = (int)(LoopSeconds * sr);
                    int over = (int)(Overlap * sr);
                    var bed = new float[loop + over];
                    var ev = new float[loop + sr * 3];
                    // GetHashCode는 실행마다 달라질 수 있어 글자로 직접 씨앗을 만든다(같은 코드 = 같은 소리).
                    uint seed = 7;
                    foreach (char c in key) seed = seed * 31 + c;
                    var rng = new NoiseRng(seed);
                    draw(bed, ev, rng);

                    // 왼쪽·오른쪽을 조금 다르게(낱소리는 자리를 흩뿌린다) 넓게 들리게 한다.
                    var outL = new float[ev.Length];
                    var outR = new float[ev.Length];
                    new Reverb(0.7f).Process(ev, ev, outL, outR, reverb * 3f);
                    var stereo = new float[loop * 2];
                    for (int i = 0; i < loop; i++)
                    {
                        float b = bed[i];
                        if (i < over)
                        {
                            // 같은 힘 교차 페이드: 끝 부분(loop+i)이 처음 부분(i)으로 서서히 넘어간다.
                            double x = (double)i / over;
                            b = (float)(bed[i] * Math.Sin(x * Math.PI / 2) + bed[loop + i] * Math.Cos(x * Math.PI / 2));
                        }
                        float l = ev[i] + outL[i];
                        float r = ev[i] * 0.8f + outR[i];
                        // 한 바퀴 뒤로 넘친 낱소리 꼬리를 처음에 더한다.
                        for (int k = i + loop; k < ev.Length; k += loop)
                        {
                            l += ev[k] + outL[k];
                            r += ev[k] * 0.8f + outR[k];
                        }
                        stereo[i * 2] = b + l;
                        stereo[i * 2 + 1] = b * 0.97f + r;
                    }
                    Mixer.Normalize(stereo, rmsDb);
                    return new RenderedSound { Samples = stereo, Channels = 2 };
                },
            };
        }

        /// <summary>천천히 세기가 오르내리는 낮은 바람.</summary>
        private static void Wind(float[] b, double hz, float gain, uint seed)
        {
            int sr = SoundMath.SampleRate;
            var rng = new NoiseRng(seed);
            var f = new StateVariableFilter(hz, 0.7);
            var lfo = new NoiseRng(seed + 99);
            double a = 0.6, target = 0.6;
            for (int i = 0; i < b.Length; i++)
            {
                if (i % (sr / 2) == 0) target = 0.35 + lfo.Next01() * 0.65;
                a += (target - a) * 0.00002;
                if ((i & 255) == 0) f.Set(hz * (0.7 + a * 0.6), 0.7);
                f.Process(rng.NextSigned());
                b[i] += (float)(f.Low * a * gain);
            }
        }

        /// <summary>Fx.Noise는 끝으로 갈수록 작아지므로, 깔린 소리로 쓸 때 고르게 펴 준다.</summary>
        private static void Flatten(float[] b)
        {
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / b.Length;
                double env = Math.Pow(1 - t, 2);
                b[i] = (float)(b[i] / Math.Max(0.05, env));
            }
        }

        private static void Bird(float[] b, double t, ref NoiseRng rng)
        {
            int syllables = 2 + (int)(rng.Next01() * 3);
            double baseHz = 2300 + rng.Next01() * 900;
            for (int k = 0; k < syllables; k++)
            {
                double up = rng.Next01() < 0.5 ? 1.25 : 0.8;
                Fx.Tone(b, t + k * 0.11, 0.07, baseHz, baseHz * up, 0.07f, 30, 0.01);
            }
        }

        private static void Frog(float[] b, double t, double hz, ref NoiseRng rng)
        {
            // 개구리: 낮은 음을 빠르게 여러 번 끊어 "꾸룩" 소리를 만든다.
            int pulses = 6 + (int)(rng.Next01() * 6);
            for (int k = 0; k < pulses; k++) Fx.Tone(b, t + k * 0.03, 0.025, hz * 1.1, hz, 0.25f, 60);
        }
    }
}
