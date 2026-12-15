// 역할: 무료 녹음(CC0) 악기 음을 담아 두고, 원하는 높이·길이의 음 하나로 늘이고 줄여 돌려준다. 엔진 없는 코드.
// 붙이는 곳: 없음. 소리 만들기(에디터 AudioGenerator, 미리듣기 도구)가 저장소의 SoundSamples 폴더를 먼저 읽어 둔다(LoadFolder).
// 왜: 코드로 만든 피리·하프가 "피리 같지 않다(트럼펫 같다)"는 시험 소감 → 미리듣기에서 사용자가 녹음 오카리나·민속 하프·전자 피아노를 골랐다.
//     녹음 원본은 Assets 밖(SoundSamples)에 두어 Unity가 따로 불러오지 않게 하고, 게임에는 지금처럼 만들어진 음 파일만 들어간다.
//     읽어 둔 녹음이 없으면(자동 검사·옛 저장소) Has가 false라서 부른 쪽이 코드 음색으로 대신 낸다.
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic.Sound
{
    [NoAutoStaticsCleanup] // 읽기 전용 표뿐이라 Play 사이에 남아도 된다
    public static class SampleLibrary
    {
        /// <summary>SoundSamples 파일의 표본 빠르기(Hz). 16비트 작은 끝수 모노, 파일 이름 = 녹음의 MIDI 높이(예: 74.pcm).</summary>
        public const int FileSampleRate = 32000;

        private struct Take { public int Midi; public float[] Data; }

        // 한 번 읽으면 소리 만들기가 끝날 때까지 쓴다. Play 사이에 남아도 문제없는 읽기 전용 표라 되돌리지 않는다.
        [NoAutoStaticsCleanup]
        private static readonly Dictionary<Voice, List<Take>> takes = new Dictionary<Voice, List<Take>>();

        /// <summary>녹음 폴더 이름 → 음색.</summary>
        [NoAutoStaticsCleanup]
        public static readonly KeyValuePair<string, Voice>[] Folders =
        {
            new KeyValuePair<string, Voice>("ocarina", Voice.Ocarina),
            new KeyValuePair<string, Voice>("folkharp", Voice.FolkHarp),
            new KeyValuePair<string, Voice>("fmpiano", Voice.FmPiano),
        };

        public static bool Has(Voice voice)
        {
            List<Take> list;
            return takes.TryGetValue(voice, out list) && list.Count > 0;
        }

        public static void Clear() { takes.Clear(); }

        /// <summary>root(저장소의 SoundSamples) 아래 악기 폴더를 모두 읽는다. 없는 폴더는 건너뛴다. 읽은 음 수를 돌려준다.</summary>
        public static int LoadFolder(string root)
        {
            int count = 0;
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return 0;
            foreach (var pair in Folders)
            {
                string dir = Path.Combine(root, pair.Key);
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "*.pcm"))
                {
                    int midi;
                    if (!int.TryParse(Path.GetFileNameWithoutExtension(file), out midi)) continue;
                    Register(pair.Value, midi, Decode(File.ReadAllBytes(file)));
                    count++;
                }
            }
            return count;
        }

        /// <summary>16비트 작은 끝수 표본을 게임 표본 빠르기(SoundMath.SampleRate)의 float로 바꾼다.</summary>
        public static float[] Decode(byte[] bytes)
        {
            int n = bytes.Length / 2;
            var src = new float[n];
            for (int i = 0; i < n; i++) src[i] = (short)(bytes[2 * i] | (bytes[2 * i + 1] << 8)) / 32768f;
            return Resample(src, (double)FileSampleRate / SoundMath.SampleRate);
        }

        public static void Register(Voice voice, int midi, float[] data)
        {
            List<Take> list;
            if (!takes.TryGetValue(voice, out list)) takes[voice] = list = new List<Take>();
            list.Add(new Take { Midi = midi, Data = data });
        }

        /// <summary>
        /// 가장 가까운 녹음을 골라 midi 높이로 옮기고, held 표본 뒤에는 releaseSeconds 동안 줄여 b에 그린다.
        /// sustain이 false면(뜯는 소리) 손을 떼도 녹음의 울림대로 두고 b 끝에서만 줄인다.
        /// </summary>
        public static void Render(Voice voice, float[] b, double midi, int held, double releaseSeconds, bool sustain)
        {
            List<Take> list;
            if (!takes.TryGetValue(voice, out list) || list.Count == 0) return;
            var take = list[0];
            for (int i = 1; i < list.Count; i++)
                if (Math.Abs(list[i].Midi - midi) < Math.Abs(take.Midi - midi)) take = list[i];
            // 녹음보다 높게 내면 빨리 읽고(step > 1), 낮게 내면 천천히 읽는다.
            double step = Math.Pow(2.0, (midi - take.Midi) / 12.0);
            int release = Math.Max(1, (int)(releaseSeconds * SoundMath.SampleRate));
            int fadeIn = SoundMath.SampleRate / 400; // 시작 딸깍 막기(2.5ms)
            var data = take.Data;
            for (int i = 0; i < b.Length; i++)
            {
                double pos = i * step;
                int k = (int)pos;
                if (k + 1 >= data.Length) break;
                float s = (float)(data[k] + (data[k + 1] - data[k]) * (pos - k));
                float env = i < fadeIn ? (float)i / fadeIn : 1f;
                if (sustain && i > held) env *= Math.Max(0f, 1f - (float)(i - held) / release);
                int fromEnd = b.Length - 1 - i;
                if (fromEnd < release) env *= (float)fromEnd / release;
                b[i] = s * env;
            }
        }

        private static float[] Resample(float[] src, double step)
        {
            if (Math.Abs(step - 1.0) < 1e-9) return src;
            int n = (int)((src.Length - 1) / step);
            var dst = new float[Math.Max(1, n)];
            for (int i = 0; i < dst.Length; i++)
            {
                double pos = i * step;
                int k = (int)pos;
                dst[i] = k + 1 < src.Length ? (float)(src[k] + (src[k + 1] - src[k]) * (pos - k)) : src[src.Length - 1];
            }
            return dst;
        }
    }
}
