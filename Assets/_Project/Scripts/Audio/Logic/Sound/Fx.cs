// 역할: 음 높이가 없는 효과음(발소리, 덤불, 휙 소리, 두드림)을 그리는 작은 도구.
// 붙이는 곳: 없음 (엔진 없는 코드). SfxBook과 AmbienceBook이 쓴다.
using System;

namespace BrambleSong.Logic.Sound
{
    public static class Fx
    {
        private const double TwoPi = Math.PI * 2;

        public static float[] Buffer(double seconds)
        {
            return new float[(int)(seconds * SoundMath.SampleRate)];
        }

        /// <summary>
        /// 대역 소음 한 번. 가운데 높이가 fromHz에서 toHz로 미끄러진다.
        /// crackle이 0보다 크면 작은 알갱이로 끊어(바스락) 들리게 한다.
        /// </summary>
        public static void Noise(float[] b, double start, double seconds, double fromHz, double toHz, double resonance,
            float gain, double attack, uint seed, float crackle = 0f, bool lowpassOnly = false)
        {
            int sr = SoundMath.SampleRate;
            int s0 = (int)(start * sr);
            int n = (int)(seconds * sr);
            var rng = new NoiseRng(seed);
            var f = new StateVariableFilter(fromHz, resonance);
            float grain = 1f;
            int grainLeft = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                double t = (double)i / n;
                if ((i & 31) == 0) f.Set(fromHz + (toHz - fromHz) * t, resonance);
                f.Process(rng.NextSigned());
                double env = i < attack * sr ? i / (attack * sr) : Math.Pow(1 - t, 2);
                if (crackle > 0)
                {
                    if (grainLeft-- <= 0)
                    {
                        grainLeft = (int)(sr * (0.004 + rng.Next01() * 0.02));
                        grain = rng.Next01() < crackle ? 0.15f : 0.6f + rng.Next01() * 0.6f;
                    }
                }
                float v = lowpassOnly ? f.Low : f.Band;
                if (s0 + i >= 0) b[s0 + i] += (float)(v * env * gain * grain);
            }
        }

        /// <summary>미끄러지는 사인음 한 번(쿵, 똑, 짹). decay는 초 단위로 줄어드는 빠르기.</summary>
        public static void Tone(float[] b, double start, double seconds, double fromHz, double toHz, float gain, double decay, double attack = 0.002)
        {
            int sr = SoundMath.SampleRate;
            int s0 = (int)(start * sr);
            int n = (int)(seconds * sr);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                double t = (double)i / sr;
                double k = (double)i / n;
                // 높이를 지수 모양으로 바꿔야 귀에 고르게 미끄러진다.
                double hz = fromHz * Math.Pow(toHz / fromHz, k);
                phase += TwoPi * hz / sr;
                double env = t < attack ? t / attack : Math.Exp(-(t - attack) * decay);
                env *= Math.Min(1, (n - i) / (0.004 * sr));
                if (s0 + i >= 0) b[s0 + i] += (float)(Math.Sin(phase) * env * gain);
            }
        }

        /// <summary>나무를 두드리는 소리(망치, 문, 나무 발판).</summary>
        public static void Knock(float[] b, double start, double hz, float gain, uint seed)
        {
            Tone(b, start, 0.12, hz * 1.3, hz, gain, 40);
            Tone(b, start, 0.06, hz * 2.7, hz * 2.5, gain * 0.4f, 70);
            Noise(b, start, 0.03, hz * 4, hz * 3, 1.5, gain * 0.8f, 0.001, seed);
        }

        /// <summary>음 하나를 정해진 음색으로 더한다(효과음 안에 짧은 가락을 넣을 때).</summary>
        public static void Note(float[] b, double start, Voice voice, double midi, double seconds, float gain, uint seed)
        {
            var note = Voices.Render(voice, midi, seconds, 1f, seed);
            int s0 = (int)(start * SoundMath.SampleRate);
            for (int i = 0; i < note.Length && s0 + i < b.Length; i++) b[s0 + i] += note[i] * gain;
        }

        /// <summary>마무리: 살짝 울림을 더하고, 끝의 조용한 부분을 자르고, 최고 크기를 맞춘다. 한 채널(모노) 소리.</summary>
        public static RenderedSound Finish(float[] b, float reverb, float peak, float roomSize = 0.4f)
        {
            if (reverb > 0)
            {
                var outL = new float[b.Length];
                var outR = new float[b.Length];
                new Reverb(roomSize).Process(b, b, outL, outR, 1f);
                for (int i = 0; i < b.Length; i++) b[i] += (outL[i] + outR[i]) * 0.5f * reverb * 2f;
            }
            var lp = new OnePoleLowpass(11000);
            for (int i = 0; i < b.Length; i++) b[i] = lp.Process(b[i]);
            int end = b.Length;
            while (end > 1 && Math.Abs(b[end - 1]) < 0.0004f) end--;
            var trimmed = new float[Math.Max(1, end)];
            Array.Copy(b, trimmed, trimmed.Length);
            int fade = Math.Min(trimmed.Length, SoundMath.SampleRate / 100);
            for (int i = 0; i < fade; i++) trimmed[trimmed.Length - 1 - i] *= (float)i / fade;
            Mixer.NormalizePeak(trimmed, peak);
            return new RenderedSound { Samples = trimmed, Channels = 1 };
        }
    }
}
