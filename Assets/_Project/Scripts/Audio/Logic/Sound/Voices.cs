// 역할: 악기 음색 하나하나를 숫자로 만들어 내는 곳(음 하나를 그려 float 배열로 돌려준다).
// 붙이는 곳: 없음 (엔진 없는 코드). Mixer가 곡의 음마다 부른다.
// 녹음한 소리 없이 코드로만 만들어서 저작권 문제가 없고, 저장소에는 코드만 올라간다.
using System;

namespace BrambleSong.Logic.Sound
{
    /// <summary>음색 종류. 곡 데이터에만 쓰고 저장 파일에는 안 들어가지만, 그래도 끝에만 추가한다.</summary>
    public enum Voice
    {
        Flute = 0,      // 피리: 부드러운 사인 + 숨소리 + 늦게 들어오는 떨림
        Harp = 1,       // 하프: 줄 뜯는 소리(Karplus-Strong)
        HandDrum = 2,   // 플레이어의 북: 음 높이가 있는 손북
        Bass = 3,       // 뜯는 베이스
        Pad = 4,        // 깔리는 화음(느리게 커지는 부드러운 소리)
        Bell = 5,       // 종(FM 합성)
        Marimba = 6,    // 나무 실로폰
        Kalimba = 7,    // 엄지 피아노
        Reed = 8,       // 아코디언 비슷한 리드 소리 (마을)
        Strings = 9,    // 현악 합주 비슷한 소리
        Hum = 10,       // 괴물이 같이 부르는 콧노래 (어울림)
        Kick = 11,      // 큰북(부드럽게)
        Rim = 12,       // 테두리 치는 소리
        Shaker = 13,    // 셰이커
        FrameDrum = 14, // 테 북(낮고 둥근 소리)
        Tick = 15,      // 박자 소리
        Pluck = 16,     // 짧게 뜯는 높은 줄(피치카토)
        Snap = 17,      // 손가락 튕기기 비슷한 소리
        MusicBox = 18,  // 오르골
        Ocarina = 19,   // 녹음 오카리나(SampleLibrary). 녹음이 없으면 Flute로 낸다
        FolkHarp = 20,  // 녹음 민속 하프(SampleLibrary). 없으면 Harp
        EPiano = 21,    // 녹음 전자 피아노(TX81Z 피아노 1, SampleLibrary). 2단계 하프. 없으면 Kalimba
        SynthLead = 22, // 부드러운 신스(두 겹 사각파를 낮은 쪽만). 3단계 피리·하프
        ElectricOrgan = 23, // 전자 오르간(배음 넷 + 누를 때 짧은 딸깍). 2단계 피리
        DrumMachine = 24,   // 전자 드럼(드럼 머신): 둥 = 킥, 딱 = 스네어, 탁 = 박수, 그 밖 높이는 전자 탐. 전자 버전 북
        SynthDrum = 25,     // 신스 드럼: 음 높이가 있는 짧은 신스 소리(사각파 조금 + 사인). 신시사이저 버전 북
        SynthPluck = 26,    // 뜯는 신스: 배음이 빨리 닫히는 톱니파 두 겹. 신시사이저 버전 하프
        PowerGuitar = 27,   // 일그러진 전기 기타 파워 코드(적은 음 = 근음, 5음·옥타브를 함께 친다). 짧게 치면 손바닥으로 막은 소리
        LeadGuitar = 28,    // 일그러진 전기 기타 한 줄(가락)
        Snare = 29,         // 드럼 세트 작은북
        Crash = 30,         // 드럼 세트 크래시 심벌(부분이 바뀌는 첫 박)
        HiHat = 31,         // 하이햇: 음 46 = 열린 소리, 그 밖은 닫힌 소리
        SynthBass = 32,     // 신스 베이스: 톱니파를 낮은 쪽만, 칠 때마다 살짝 열린다
        SuperSaw = 33,      // 여러 겹 톱니파: 춤곡 후렴의 넓고 벅찬 화음
    }

    public static class Voices
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        /// <summary>음이 끝난 뒤에도 울림이 남는 시간(초). 이만큼 더 그린다.</summary>
        public static double TailSeconds(Voice voice)
        {
            switch (voice)
            {
                case Voice.Harp: return 2.2;
                case Voice.FolkHarp: return 1.6;
                case Voice.EPiano: return 1.1;
                case Voice.SynthLead: return 0.25;
                case Voice.ElectricOrgan: return 0.15;
                case Voice.DrumMachine: return 0.45;
                case Voice.SynthDrum: return 0.4;
                case Voice.SynthPluck: return 1.0;
                case Voice.Ocarina: return 0.15;
                case Voice.PowerGuitar: return 0.12;
                case Voice.LeadGuitar: return 0.18;
                case Voice.Snare: return 0.35;
                case Voice.Crash: return 1.8;
                case Voice.HiHat: return 0.3;
                case Voice.SynthBass: return 0.1;
                case Voice.SuperSaw: return 0.3;
                case Voice.Bell: return 2.5;
                case Voice.MusicBox: return 1.8;
                case Voice.Kalimba: return 1.4;
                case Voice.Marimba: return 0.9;
                case Voice.Pad: return 0.9;
                case Voice.Strings: return 0.5;
                case Voice.Bass: return 0.6;
                case Voice.Pluck: return 0.6;
                case Voice.HandDrum: return 0.7;
                case Voice.FrameDrum: return 0.9;
                case Voice.Kick: return 0.5;
                default: return 0.25;
            }
        }

        /// <param name="midi">음 높이. 타악기는 음 높이로 음색을 조금 바꾼다.</param>
        /// <param name="seconds">누르고 있는 시간(초).</param>
        /// <param name="velocity">세기 0~1.</param>
        /// <param name="seed">숨소리·뜯는 소리에 쓰는 난수 씨앗(같은 값이면 같은 소리).</param>
        public static float[] Render(Voice voice, double midi, double seconds, float velocity, uint seed)
        {
            double hz = SoundMath.MidiToHz(midi);
            int length = (int)((seconds + TailSeconds(voice)) * SoundMath.SampleRate);
            var buffer = new float[Math.Max(1, length)];
            int held = (int)(seconds * SoundMath.SampleRate);
            var rng = new NoiseRng(seed * 2654435761u + 17u);
            // 녹음 음색은 녹음이 있으면 녹음으로, 없으면 비슷한 코드 음색으로 낸다(자동 검사·녹음 폴더가 없는 경우).
            if (voice == Voice.Ocarina || voice == Voice.FolkHarp || voice == Voice.EPiano)
            {
                if (SampleLibrary.Has(voice)) SampleLibrary.Render(voice, buffer, midi, held, voice == Voice.Ocarina ? 0.12 : 0.3, voice == Voice.Ocarina);
                else if (voice == Voice.Ocarina) Flute(buffer, hz, held, ref rng, 0.04f, true);
                else if (voice == Voice.FolkHarp) PluckedString(buffer, hz, ref rng, 0.996, 3500, 0.5f);
                else Fm(buffer, hz, 7.0, 1.5, 0.7, 0.05);
            }
            else switch (voice)
            {
                case Voice.Flute: Flute(buffer, hz, held, ref rng, 0.04f, true); break;
                case Voice.SynthLead: SynthLead(buffer, hz, held); break;
                case Voice.ElectricOrgan: ElectricOrgan(buffer, hz, held, ref rng); break;
                case Voice.DrumMachine: DrumMachine(buffer, midi, hz, ref rng); break;
                case Voice.SynthDrum: SynthDrum(buffer, midi, hz); break;
                case Voice.SynthPluck: SynthPluck(buffer, hz); break;
                case Voice.Hum: Flute(buffer, hz, held, ref rng, 0.01f, false); break;
                case Voice.Harp: PluckedString(buffer, hz, ref rng, 0.996, 3500, 0.5f); break;
                case Voice.Pluck: PluckedString(buffer, hz, ref rng, 0.985, 2500, 0.65f); break;
                case Voice.Bass: Bass(buffer, hz, held); break;
                case Voice.HandDrum: HandDrum(buffer, hz, ref rng, 0.32); break;
                case Voice.FrameDrum: HandDrum(buffer, hz, ref rng, 0.45); break;
                case Voice.Pad: Pad(buffer, hz, held, 0.45, 0.8, 1400, ref rng); break;
                case Voice.Strings: Pad(buffer, hz, held, 0.12, 0.4, 2600, ref rng); break;
                case Voice.Reed: Reed(buffer, hz, held); break;
                case Voice.Bell: Fm(buffer, hz, 3.5, 2.2, 1.6, 0.9); break;
                case Voice.MusicBox: Fm(buffer, hz, 5.0, 1.2, 1.1, 0.25); break;
                case Voice.Kalimba: Fm(buffer, hz, 7.0, 1.5, 0.7, 0.05); break;
                case Voice.Marimba: Marimba(buffer, hz, ref rng); break;
                case Voice.Kick: Kick(buffer); break;
                case Voice.Rim: Rim(buffer, ref rng); break;
                case Voice.Shaker: NoiseHit(buffer, ref rng, 6000, 0.7, 0.008, 0.07); break;
                case Voice.Snap: NoiseHit(buffer, ref rng, 2200, 2.0, 0.002, 0.05); break;
                case Voice.Tick: Tick(buffer, hz); break;
                case Voice.PowerGuitar: Guitar(buffer, hz, held, ref rng, true); break;
                case Voice.LeadGuitar: Guitar(buffer, hz, held, ref rng, false); break;
                case Voice.Snare: Snare(buffer, ref rng); break;
                case Voice.Crash: Cymbal(buffer, ref rng, 0.55, 5200); break;
                case Voice.HiHat: Cymbal(buffer, ref rng, Math.Round(midi) == 46 ? 0.09 : 0.022, 7000); break;
                case Voice.SynthBass: SawStack(buffer, hz, held, ref rng, 2, 0.004, 320, 1500, 0.12, 0.05); break;
                case Voice.SuperSaw: SawStack(buffer, hz, held, ref rng, 7, 0.011, 3200, 2200, 0.25, 0.22); break;
            }
            if (velocity != 1f)
            {
                for (int i = 0; i < buffer.Length; i++) buffer[i] *= velocity;
            }
            return buffer;
        }

        // 끝을 짧게 줄여서 뚝 끊기는 소리(딸깍)가 나지 않게 한다.
        private static void FadeEdges(float[] b, int fadeIn, int fadeOut)
        {
            fadeIn = Math.Min(fadeIn, b.Length);
            for (int i = 0; i < fadeIn; i++) b[i] *= (float)i / fadeIn;
            fadeOut = Math.Min(fadeOut, b.Length);
            for (int i = 0; i < fadeOut; i++) b[b.Length - 1 - i] *= (float)i / fadeOut;
        }

        private static void Flute(float[] b, double hz, int held, ref NoiseRng rng, float breath, bool vibrato)
        {
            int sr = SoundMath.SampleRate;
            double phase = 0;
            int attack = (int)(0.05 * sr);
            int release = (int)(0.14 * sr);
            var breathFilter = new StateVariableFilter(hz * 2, 2);
            var tone = new OnePoleLowpass(Math.Min(6000, hz * 5));
            for (int i = 0; i < b.Length; i++)
            {
                float env;
                if (i < attack) env = (float)i / attack;
                else if (i < held) env = 1f - 0.12f * Math.Min(1f, (float)(i - attack) / sr);
                else env = Math.Max(0f, 0.88f * (1f - (float)(i - held) / release));
                if (env <= 0 && i > held) break;
                double vib = 0;
                double t = (double)i / sr;
                // 떨림(비브라토)은 음이 길 때만 늦게 들어온다. 처음부터 떨면 음 높이가 흐리게 들린다.
                if (vibrato && t > 0.18) vib = 0.0035 * Math.Min(1.0, (t - 0.18) * 3) * Math.Sin(TwoPi * 5.2 * t);
                phase += TwoPi * hz * (1 + vib) / sr;
                float s = (float)(Math.Sin(phase) + 0.22 * Math.Sin(2 * phase) + 0.07 * Math.Sin(3 * phase));
                breathFilter.Process(rng.NextSigned());
                // 숨소리는 처음에 조금 더 크다(불기 시작하는 소리).
                float chiff = i < attack * 2 ? 2.5f : 1f;
                b[i] = tone.Process(s * 0.8f + breathFilter.Band * breath * chiff * 6f) * env;
            }
        }

        // 부드러운 신스: 살짝 어긋난 두 겹 사각파(홀수 배음 1·3·5·7)를 한 극 거르개로 낮은 쪽만 남긴다.
        // 왜: 칩 소리 같은 날카로운 사각파는 귀가 피로하다(소리 규칙). 떨림은 늦게, 작게.
        private static void SynthLead(float[] b, double hz, int held)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(0.015 * sr), release = (int)(0.2 * sr);
            var lp = new OnePoleLowpass(2500);
            double p1 = 0, p2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                double vib = 1 + 0.004 * Math.Sin(TwoPi * 5 * t) * Math.Max(0, Math.Min(1, (t - 0.15) * 3));
                p1 += TwoPi * hz * 0.997 * vib / sr;
                p2 += TwoPi * hz * 1.003 * vib / sr;
                double s = 0;
                for (int k = 1; k <= 7; k += 2)
                {
                    double w = 1.0 / Math.Pow(k, 1.6);
                    s += w * (Math.Sin(k * p1) + Math.Sin(k * p2));
                }
                float env = i < attack ? (float)i / attack : (i < held ? 1f : Math.Max(0f, 1f - (float)(i - held) / release));
                if (env <= 0 && i > held) break;
                b[i] = lp.Process((float)(s * 0.35)) * env;
            }
        }

        // 전자 오르간(드로바): 1·2·3·4배음 사인을 더하고, 아주 느린 떨림 + 누를 때 짧은 딸깍(건반 접점 소리).
        private static void ElectricOrgan(float[] b, double hz, int held, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(0.008 * sr), release = (int)(0.1 * sr);
            double phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                phase += TwoPi * hz * (1 + 0.0015 * Math.Sin(TwoPi * 6.5 * t)) / sr;
                double s = Math.Sin(phase) + 0.6 * Math.Sin(2 * phase) + 0.35 * Math.Sin(3 * phase) + 0.2 * Math.Sin(4 * phase);
                float click = (float)(Math.Exp(-t / 0.004) * rng.NextSigned() * 0.08);
                float env = i < attack ? (float)i / attack : (i < held ? 1f : Math.Max(0f, 1f - (float)(i - held) / release));
                if (env <= 0 && i > held) break;
                b[i] = ((float)(s * 0.4) + click) * env;
            }
        }

        // 전자 드럼(드럼 머신). 북 곡의 네 줄(둥·덩·딱·탁 = PhraseBook.DrumLow/Mid/High/Slap)이 킥·탐·스네어·박수로 들리게 나눈다.
        // 그 밖의 높이(대답 음 등)는 그 높이의 전자 탐이라 화음에 맞는 음도 낼 수 있다. 소리 규칙: 날카로운 고음은 거른다.
        private static void DrumMachine(float[] b, double midi, double hz, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            int m = (int)Math.Round(midi);
            if (m == BrambleSong.Logic.PhraseBook.DrumLow)
            {
                // 킥: 높이가 빠르게 내려가는 사인.
                double p = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    double t = (double)i / sr;
                    p += TwoPi * (48 + 90 * Math.Exp(-t * 28)) / sr;
                    b[i] = (float)(Math.Sin(p) * Math.Exp(-t / 0.22) * 0.9);
                }
            }
            else if (m == BrambleSong.Logic.PhraseBook.DrumHigh || m == BrambleSong.Logic.PhraseBook.DrumSlap)
            {
                // 스네어(딱): 소음 + 짧은 몸통 음. 박수(탁): 소음 세 번 빠르게 겹치기.
                bool clap = m == BrambleSong.Logic.PhraseBook.DrumSlap;
                var bp = new StateVariableFilter(clap ? 1400 : 2600, clap ? 1.2 : 0.8);
                var soft = new OnePoleLowpass(6000);
                for (int i = 0; i < b.Length; i++)
                {
                    double t = (double)i / sr;
                    bp.Process(rng.NextSigned());
                    double env;
                    if (clap) env = t < 0.024 ? Math.Exp(-(t % 0.012) / 0.004) : Math.Exp(-(t - 0.024) / 0.09);
                    else env = Math.Exp(-t / 0.07);
                    double body = clap ? 0 : Math.Sin(TwoPi * 190 * t) * Math.Exp(-t / 0.05) * 0.45;
                    b[i] = soft.Process((float)((bp.Band * 1.4 * env) + body)) * 0.85f;
                }
            }
            else
            {
                // 전자 탐: 그 높이에서 살짝 위에서 내려오는 사인.
                double p = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    double t = (double)i / sr;
                    p += TwoPi * hz * (1 + 0.5 * Math.Exp(-t * 20)) / sr;
                    b[i] = (float)(Math.Sin(p) * Math.Exp(-t / 0.15) * 0.85);
                }
            }
            FadeEdges(b, 8, 200);
        }

        // 신스 드럼: 음 높이가 있는 짧은 소리. 사각파는 조금만 섞어 칩 소리처럼 날카롭지 않게 한다. 낮은 북(둥)은 킥을 겹친다.
        private static void SynthDrum(float[] b, double midi, double hz)
        {
            int sr = SoundMath.SampleRate;
            int m = (int)Math.Round(midi);
            bool low = m <= BrambleSong.Logic.PhraseBook.DrumLow;
            // 높은 줄일수록 짧게(딱·탁은 똑 끊기는 소리).
            double decay = low ? 0.14 : m >= BrambleSong.Logic.PhraseBook.DrumSlap ? 0.05 : m >= BrambleSong.Logic.PhraseBook.DrumHigh ? 0.08 : 0.13;
            // 둥 줄은 낮은 도(36) 높이로, 나머지는 그 음 높이 그대로.
            double f0 = low ? SoundMath.MidiToHz(36) : hz;
            var lp = new OnePoleLowpass(3200);
            double p = 0, kp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                p += TwoPi * f0 * (1 + 0.25 * Math.Exp(-t * 60)) / sr;
                double s = Math.Sin(p) + 0.35 * Math.Sign(Math.Sin(p));
                double v = s * Math.Exp(-t / decay) * Math.Min(1, t / 0.002);
                if (low)
                {
                    kp += TwoPi * (48 + 90 * Math.Exp(-t * 28)) / sr;
                    v = v * 0.35 + Math.Sin(kp) * Math.Exp(-t / 0.2) * 0.8;
                }
                b[i] = lp.Process((float)(v * 0.7));
            }
            FadeEdges(b, 8, 200);
        }

        // 뜯는 신스: 살짝 어긋난 두 겹 톱니파(배음 1~8). 높은 배음일수록 빨리 사라져 "뿅" 하고 맑게 잦아든다.
        private static void SynthPluck(float[] b, double hz)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(0.004 * sr);
            double p1 = 0, p2 = 0;
            int top = Math.Max(1, Math.Min(8, (int)(7000 / hz)));
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                p1 += TwoPi * hz / sr;
                p2 += TwoPi * hz * 1.004 / sr;
                double s = 0;
                for (int k = 1; k <= top; k++)
                {
                    double e = Math.Exp(-t * (3 + k * 2.2)) / k;
                    s += e * (Math.Sin(k * p1) + 0.6 * Math.Sin(k * p2));
                }
                float env = i < attack ? (float)i / attack : 1f;
                b[i] = (float)(s * 0.42) * env;
            }
            FadeEdges(b, 0, 200);
        }

        // Karplus-Strong: 소음 한 덩어리를 짧은 지연 줄에 넣고 평균을 내며 돌리면 줄 뜯는 소리가 된다.
        private static void PluckedString(float[] b, double hz, ref NoiseRng rng, double decay, double brightness, float pickPosition)
        {
            int sr = SoundMath.SampleRate;
            // 평균 내기가 반 샘플을 늦추므로 0.5를 빼서 음 높이를 맞춘다.
            double delay = sr / hz - 0.5;
            int size = (int)delay + 2;
            var line = new float[size];
            var soft = new OnePoleLowpass(brightness);
            // 처음 줄 모양: 손가락으로 당긴 세모 모양 + 약한 소음. 소음만 쓰면 높은 음에서 기본음이 약해질 때가 있다.
            float peakAt = Math.Max(1, size * pickPosition * 0.5f);
            for (int i = 0; i < size; i++)
            {
                float tri = i < peakAt ? i / peakAt : (size - i) / (size - peakAt);
                line[i] = soft.Process((tri - 0.5f) * 1.6f + rng.NextSigned() * 0.35f);
            }
            // 평균을 0으로 맞춘다(한쪽으로 치우친 값이 남으면 끝에 낮은 웅 소리가 남는다).
            float mean = 0;
            for (int i = 0; i < size; i++) mean += line[i];
            mean /= size;
            for (int i = 0; i < size; i++) line[i] -= mean;
            int whole = (int)Math.Floor(delay);
            double frac = delay - whole;
            int write = 0;
            float prev = 0;
            // 높은 음은 빨리 사라지므로 음 높이에 따라 줄어드는 정도를 맞춘다.
            float fb = (float)Math.Pow(decay, 220.0 / Math.Max(60, hz) * 0.5 + 0.5);
            for (int i = 0; i < b.Length; i++)
            {
                // whole 칸 전과 whole+1 칸 전 사이를 섞어 읽어(소수 지연) 높은 음도 음 높이가 맞게 한다.
                float a0 = line[(write - whole + size * 2) % size];
                float a1 = line[(write - whole - 1 + size * 2) % size];
                float x = (float)(a0 * (1 - frac) + a1 * frac);
                float y = 0.5f * (x + prev) * fb;
                prev = x;
                line[write] = y;
                write = (write + 1) % size;
                b[i] = x;
            }
            FadeEdges(b, 16, (int)(0.05 * sr));
        }

        private static void Bass(float[] b, double hz, int held)
        {
            int sr = SoundMath.SampleRate;
            double phase = 0;
            int release = (int)(0.08 * sr);
            var lp = new OnePoleLowpass(900);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                float env = (float)Math.Exp(-t * 2.2);
                if (i > held) env *= Math.Max(0f, 1f - (float)(i - held) / release);
                phase += TwoPi * hz / sr;
                // 사인에 약한 배음을 더해 작은 스피커에서도 들리게 한다.
                double s = Math.Sin(phase) + 0.35 * Math.Sin(2 * phase) * Math.Exp(-t * 6) + 0.1 * Math.Sin(3 * phase) * Math.Exp(-t * 10);
                b[i] = lp.Process((float)s) * env;
            }
            FadeEdges(b, 40, 200);
        }

        private static void HandDrum(float[] b, double hz, ref NoiseRng rng, double decaySeconds)
        {
            int sr = SoundMath.SampleRate;
            double phase = 0;
            var slap = new StateVariableFilter(hz * 4, 1.5);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                // 북은 치는 순간 음이 조금 높았다가 내려온다.
                double f = hz * (1 + 0.5 * Math.Exp(-t * 60));
                phase += TwoPi * f / sr;
                float body = (float)(Math.Sin(phase) + 0.25 * Math.Sin(phase * 1.59) * Math.Exp(-t * 18));
                slap.Process(rng.NextSigned());
                float hit = slap.Band * (float)Math.Exp(-t * 120) * 1.2f;
                b[i] = (body * (float)Math.Exp(-t / decaySeconds * 3) + hit) * 0.9f;
            }
            FadeEdges(b, 8, 200);
        }

        private static void Pad(float[] b, double hz, int held, double attackSec, double releaseSec, double cutoff, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(attackSec * sr);
            int release = (int)(releaseSec * sr);
            // 살짝 다르게 맞춘 톱니파 셋을 겹쳐 넓게 퍼지는 소리를 만들고, 필터로 날카로움을 깎는다.
            double[] detune = { 1.0, 1.0042, 0.9961 };
            var phase = new double[3];
            for (int k = 0; k < 3; k++) phase[k] = rng.Next01();
            var lp1 = new OnePoleLowpass(cutoff);
            var lp2 = new OnePoleLowpass(cutoff);
            for (int i = 0; i < b.Length; i++)
            {
                float env;
                if (i < attack) env = (float)i / attack;
                else if (i < held) env = 1f;
                else env = Math.Max(0f, 1f - (float)(i - held) / release);
                if (i > held && env <= 0) break;
                float s = 0;
                for (int k = 0; k < 3; k++)
                {
                    phase[k] += hz * detune[k] / sr;
                    phase[k] -= Math.Floor(phase[k]);
                    s += (float)(phase[k] * 2 - 1);
                }
                b[i] = lp2.Process(lp1.Process(s * 0.33f)) * env;
            }
        }

        private static void Reed(float[] b, double hz, int held)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(0.03 * sr);
            int release = (int)(0.1 * sr);
            double p1 = 0, p2 = 0.3;
            var lp = new OnePoleLowpass(2200);
            var lp2 = new OnePoleLowpass(3000);
            for (int i = 0; i < b.Length; i++)
            {
                float env;
                if (i < attack) env = (float)i / attack;
                else if (i < held) env = 1f;
                else env = Math.Max(0f, 1f - (float)(i - held) / release);
                if (i > held && env <= 0) break;
                p1 += hz / sr; p1 -= Math.Floor(p1);
                p2 += hz * 1.003 / sr; p2 -= Math.Floor(p2);
                // 폭이 좁은 펄스파 두 개(살짝 어긋난 높이)가 아코디언처럼 맥놀이를 낸다.
                float s = (p1 < 0.3 ? 1f : -0.43f) + (p2 < 0.3 ? 1f : -0.43f);
                b[i] = lp2.Process(lp.Process(s * 0.4f)) * env;
            }
        }

        // FM 합성: 사인파의 위상을 다른 사인파로 흔들어 종·오르골·칼림바 같은 쇠 소리를 낸다.
        private static void Fm(float[] b, double hz, double ratio, double index, double decaySeconds, double indexDecay)
        {
            int sr = SoundMath.SampleRate;
            double pc = 0, pm = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                double idx = index * Math.Exp(-t / Math.Max(0.02, indexDecay));
                pm += TwoPi * hz * ratio / sr;
                pc += TwoPi * hz / sr;
                double env = Math.Exp(-t / decaySeconds * 2.5);
                b[i] = (float)(Math.Sin(pc + idx * Math.Sin(pm)) * env);
            }
            FadeEdges(b, 30, 400);
        }

        private static void Marimba(float[] b, double hz, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            double p = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                p += TwoPi * hz / sr;
                // 나무 건반은 기본음 + 약 4배 높이 배음이 빨리 사라지는 소리다.
                double s = Math.Sin(p) * Math.Exp(-t * 4.5) + 0.25 * Math.Sin(p * 3.93) * Math.Exp(-t * 28);
                float click = i < 200 ? rng.NextSigned() * 0.08f * (1 - i / 200f) : 0f;
                b[i] = (float)s + click;
            }
            FadeEdges(b, 20, 300);
        }

        private static void Kick(float[] b)
        {
            int sr = SoundMath.SampleRate;
            double p = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                double f = 48 + 70 * Math.Exp(-t * 35);
                p += TwoPi * f / sr;
                b[i] = (float)(Math.Sin(p) * Math.Exp(-t * 9));
            }
            FadeEdges(b, 30, 300);
        }

        private static void Rim(float[] b, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            var bp = new StateVariableFilter(1800, 3);
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                bp.Process(rng.NextSigned());
                b[i] = (float)((Math.Sin(TwoPi * 820 * t) * 0.6 + bp.Band * 1.5) * Math.Exp(-t * 70));
            }
            FadeEdges(b, 4, 100);
        }

        private static void NoiseHit(float[] b, ref NoiseRng rng, double centerHz, double resonance, double attackSec, double decaySec)
        {
            int sr = SoundMath.SampleRate;
            var bp = new StateVariableFilter(centerHz, resonance);
            int attack = Math.Max(1, (int)(attackSec * sr));
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                bp.Process(rng.NextSigned());
                double env = i < attack ? (double)i / attack : Math.Exp(-(t - attackSec) / decaySec * 3);
                b[i] = (float)(bp.Band * env * 1.6);
            }
        }

// 전기 기타: 줄 뜯는 소리를 모아 세게 일그러뜨린(tanh) 뒤 앰프 통 소리(높은 쪽 깎기)를 낸다.
        // 왜 화음을 한 음으로 받나: 진짜 앰프는 여러 줄을 더한 다음 일그러뜨려서 파워 코드 특유의 두꺼운 소리가 난다.
        //     줄마다 따로 일그러뜨려 더하면 얇은 소리가 된다. 날카로운 끝소리는 두 번 깎는다(소리 규칙).
        private static void Guitar(float[] b, double hz, int held, ref NoiseRng rng, bool chord)
        {
            int sr = SoundMath.SampleRate;
            bool muted = chord && held < sr * 0.2; // 짧은 음 = 손바닥으로 막고 치기
            double[] ratio = chord ? new[] { 1.0, 1.4983, 2.0 } : new[] { 1.0 };
            var line = new float[b.Length];
            foreach (double q in ratio)
            {
                PluckedString(line, hz * q, ref rng, muted ? 0.97 : 0.9992, muted ? 1500 : 4200, 0.3f);
                for (int i = 0; i < b.Length; i++) b[i] += line[i];
            }
            if (!chord)
            {
                // 가락 기타: 높은 줄은 금방 사그라들어 길게 뻗는 음이 안 들린다. 앰프 되울림(피드백)처럼 이어지는 톱니파를 받쳐
                // 음이 끝까지 뻗게 하고, 긴 음에는 손가락 떨림을 늦게 넣는다.
                double p = 0;
                int top = Math.Max(1, Math.Min(9, (int)(8000 / hz)));
                for (int i = 0; i < b.Length; i++)
                {
                    double t = (double)i / sr;
                    p += TwoPi * hz * (1 + 0.005 * Math.Sin(TwoPi * 5.6 * t) * Math.Max(0, Math.Min(1, (t - 0.2) * 4))) / sr;
                    double saw = 0;
                    for (int k = 1; k <= top; k++) saw += Math.Sin(k * p) / k;
                    b[i] = b[i] * 0.7f + (float)(saw * 0.22 * Math.Min(1, t / 0.03));
                }
            }
            float drive = chord ? 5f : 6f;
            int attack = (int)(0.004 * sr), release = (int)((chord ? 0.07 : 0.12) * sr);
            var lp1 = new OnePoleLowpass(chord ? 3000 : 3400);
            var lp2 = new OnePoleLowpass(chord ? 3600 : 4200);
            var low = new OnePoleLowpass(90); // 아주 낮은 웅웅거림은 베이스 자리라 뺀다
            for (int i = 0; i < b.Length; i++)
            {
                float env = i < attack ? (float)i / attack : i < held ? 1f : Math.Max(0f, 1f - (float)(i - held) / release);
                float x = (float)Math.Tanh(b[i] * drive);
                x = lp2.Process(lp1.Process(x));
                b[i] = (x - low.Process(x)) * env * (muted ? 0.9f : 0.75f);
            }
            FadeEdges(b, 8, 100);
        }

        // 작은북: 짧게 내려오는 몸통 음 + 넓은 소음(울림줄).
        private static void Snare(float[] b, ref NoiseRng rng)
        {
            int sr = SoundMath.SampleRate;
            var low = new OnePoleLowpass(900);
            var soft = new OnePoleLowpass(7000);
            double p = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                p += TwoPi * (185 + 90 * Math.Exp(-t * 60)) / sr;
                float n = rng.NextSigned();
                float wires = n - low.Process(n);
                double v = Math.Sin(p) * Math.Exp(-t / 0.05) * 0.75 + wires * (0.45 * Math.Exp(-t / 0.018) + 0.4 * Math.Exp(-t / 0.085));
                b[i] = soft.Process((float)v);
            }
            FadeEdges(b, 6, 300);
        }

        // 심벌: 높은 쪽 소음 + 서로 안 맞는 쇠 울림 몇 개. 끝소리를 깎아 귀를 찌르지 않게 한다.
        private static void Cymbal(float[] b, ref NoiseRng rng, double decay, double cut)
        {
            int sr = SoundMath.SampleRate;
            var low1 = new OnePoleLowpass(cut * 0.6);
            var low2 = new OnePoleLowpass(cut * 0.6);
            var soft = new OnePoleLowpass(9000);
            double[] metal = { 3170, 4210, 5390, 6730 };
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                double m = 0;
                for (int k = 0; k < metal.Length; k++) m += Math.Sin(TwoPi * metal[k] * t + k);
                float x = rng.NextSigned() + (float)(m * 0.12);
                x -= low1.Process(x);
                x -= low2.Process(x);
                b[i] = soft.Process(x) * (float)Math.Exp(-t / decay) * 0.9f;
            }
            FadeEdges(b, 12, 400);
        }

        // 여러 겹 톱니파: 조금씩 어긋난 톱니파를 겹치고 거르개로 부드럽게. 칠 때 거르개가 살짝 열렸다 닫힌다(open → base).
        private static void SawStack(float[] b, double hz, int held, ref NoiseRng rng, int voices, double spread, double baseCut, double openCut, double openSec, double releaseSec)
        {
            int sr = SoundMath.SampleRate;
            int attack = (int)(0.006 * sr), release = Math.Max(1, (int)(releaseSec * sr));
            var phase = new double[voices];
            for (int k = 0; k < voices; k++) phase[k] = rng.Next01();
            float y1 = 0, y2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                float env = i < attack ? (float)i / attack : i < held ? 1f : Math.Max(0f, 1f - (float)(i - held) / release);
                if (i > held && env <= 0) break;
                double s = 0;
                for (int k = 0; k < voices; k++)
                {
                    double f = hz * (1 + spread * (voices == 1 ? 0 : 2.0 * k / (voices - 1) - 1)) / sr;
                    phase[k] += f;
                    if (phase[k] >= 1) phase[k] -= 1;
                    double v = phase[k] * 2 - 1;
                    // 꺾이는 자리를 둥글린다(polyBLEP): 안 하면 높은 음에서 쇳소리 같은 잡음이 섞인다.
                    if (phase[k] < f) { double u = phase[k] / f; v -= u + u - u * u - 1; }
                    else if (phase[k] > 1 - f) { double u = (phase[k] - 1) / f; v -= u * u + u + u + 1; }
                    s += v;
                }
                float g = (float)(1 - Math.Exp(-TwoPi * (baseCut + openCut * Math.Exp(-t / openSec)) / sr));
                y1 += g * ((float)(s / Math.Sqrt(voices)) - y1);
                y2 += g * (y1 - y2);
                b[i] = y2 * env * 0.6f;
            }
            FadeEdges(b, 0, 60);
        }

        private static void Tick(float[] b, double hz)
        {
            int sr = SoundMath.SampleRate;
            for (int i = 0; i < b.Length; i++)
            {
                double t = (double)i / sr;
                b[i] = (float)(Math.Sin(TwoPi * hz * t) * Math.Exp(-t * 90));
            }
            FadeEdges(b, 10, 50);
        }
    }
}
