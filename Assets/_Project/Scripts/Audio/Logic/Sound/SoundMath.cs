// 역할: 소리 합성에 쓰는 작은 도구들(음 높이 계산, 정해진 난수, 필터).
// 붙이는 곳: 없음 (엔진 없는 코드). 소리 만들기 메뉴와 미리듣기 도구가 쓴다.
using System;

namespace BrambleSong.Logic.Sound
{
    public static class SoundMath
    {
        /// <summary>모든 소리 파일의 샘플레이트. 한 값으로 맞춰야 박자 계산이 어긋나지 않는다.</summary>
        public const int SampleRate = 44100;

        public static double MidiToHz(double midi)
        {
            return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
        }

        public static double DbToGain(double db)
        {
            return Math.Pow(10.0, db / 20.0);
        }

        /// <summary>
        /// 음 이름("C4", "F#3", "Bb5")을 MIDI 번호로 바꾼다. C4 = 60.
        /// 작곡 데이터를 사람이 읽을 수 있게 음 이름으로 적으려고 쓴다.
        /// </summary>
        public static int NoteNameToMidi(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("빈 음 이름");
            int pc;
            switch (char.ToUpperInvariant(name[0]))
            {
                case 'C': pc = 0; break;
                case 'D': pc = 2; break;
                case 'E': pc = 4; break;
                case 'F': pc = 5; break;
                case 'G': pc = 7; break;
                case 'A': pc = 9; break;
                case 'B': pc = 11; break;
                default: throw new ArgumentException("알 수 없는 음 이름: " + name);
            }
            int i = 1;
            while (i < name.Length && (name[i] == '#' || name[i] == 'b'))
            {
                pc += name[i] == '#' ? 1 : -1;
                i++;
            }
            int octave = int.Parse(name.Substring(i), System.Globalization.CultureInfo.InvariantCulture);
            return (octave + 1) * 12 + pc;
        }
    }

    /// <summary>
    /// 정해진 씨앗으로 같은 순서의 난수를 내는 xorshift 난수.
    /// 같은 코드면 늘 같은 소리가 나와야 해서(결과물을 다시 만들어도 같게) System.Random 대신 쓴다.
    /// </summary>
    public struct NoiseRng
    {
        private uint state;

        public NoiseRng(uint seed)
        {
            state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        /// <summary>-1~1</summary>
        public float NextSigned()
        {
            return (NextUInt() >> 8) * (2f / 16777216f) - 1f;
        }

        /// <summary>0~1</summary>
        public float Next01()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }
    }

    /// <summary>한 극 저역 통과 필터(높은 소리를 깎아 부드럽게). 귀가 피로하지 않게 거의 모든 소리에 쓴다.</summary>
    public struct OnePoleLowpass
    {
        private float a;
        private float z;

        public OnePoleLowpass(double cutoffHz)
        {
            a = (float)(1.0 - Math.Exp(-2.0 * Math.PI * cutoffHz / SoundMath.SampleRate));
            z = 0;
        }

        public void SetCutoff(double cutoffHz)
        {
            a = (float)(1.0 - Math.Exp(-2.0 * Math.PI * cutoffHz / SoundMath.SampleRate));
        }

        public float Process(float x)
        {
            z += a * (x - z);
            return z;
        }
    }

    /// <summary>
    /// 상태 변수 필터(SVF). 저역·대역·고역을 한 번에 낸다. 바람, 물소리, 북 울림처럼 특정 높이의 소음을 만들 때 쓴다.
    /// </summary>
    public struct StateVariableFilter
    {
        private float f;
        private float q;
        private float low;
        private float band;
        public float High;
        public float Band { get { return band; } }
        public float Low { get { return low; } }

        /// <param name="resonance">0.5~10 정도. 클수록 그 높이가 강하게 울린다.</param>
        public StateVariableFilter(double cutoffHz, double resonance)
        {
            f = 0; q = 0; low = 0; band = 0; High = 0;
            Set(cutoffHz, resonance);
        }

        public void Set(double cutoffHz, double resonance)
        {
            // 너무 높은 값은 필터가 불안정해져서 샘플레이트의 1/6 아래로 묶는다.
            double c = Math.Min(cutoffHz, SoundMath.SampleRate / 6.0);
            f = (float)(2.0 * Math.Sin(Math.PI * c / SoundMath.SampleRate));
            q = (float)(1.0 / Math.Max(0.5, resonance));
        }

        public void Process(float x)
        {
            low += f * band;
            High = x - low - q * band;
            band += f * High;
        }
    }
}
