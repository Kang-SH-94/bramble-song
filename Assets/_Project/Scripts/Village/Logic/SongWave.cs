// 역할: 곡 막대에 그릴 소리 크기 모양(처음부터 끝까지 같은 길이로 나눈 칸마다 0~1). 글 파일에서 읽고, 표에 없는 곡은 음 목록으로 어림한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 연습 탭(PracticeSection)이 그리고, 도구 tools/AudioPreview(waves)가 파일을 만든다.
//       EditMode 테스트 SongWaveTests가 모든 완성곡이 표에 있는지 본다.
// 왜 미리 재 두나: 게임에서 재려면 곡 전체(수십 MB)를 풀어 훑어야 해서 창을 열 때 멈춘다. 곡마다 240칸이면 모양을 알아보기에 넉넉하고 파일도 10KB가 안 된다.
using System;
using System.Collections.Generic;
using System.Text;

namespace BrambleSong.Logic
{
    public static class SongWave
    {
        /// <summary>곡 하나를 나눈 칸 수. 연습 탭 막대(약 580 논리 픽셀)에서 한 칸이 두 픽셀 남짓이다.</summary>
        public const int Bins = 240;

        private const string Digits = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        /// <summary>
        /// 소리에서 칸마다 크기(제곱 평균)를 잰다. seconds = 곡 길이(BandPracticeRange.SecondsOf). 파일 길이가 아니라 이 길이로 나눠야
        /// 막대의 자리와 곡 시각이 맞는다(녹음 파일은 끝에 남는 소리가 있다).
        /// </summary>
        public static float[] Measure(float[] samples, int channels, int sampleRate, double seconds)
        {
            var bins = new float[Bins];
            float max = 0;
            for (int b = 0; b < Bins; b++)
            {
                long from = (long)(seconds * b / Bins * sampleRate) * channels, to = Math.Min(samples.Length, (long)(seconds * (b + 1) / Bins * sampleRate) * channels);
                double sum = 0;
                for (long i = from; i < to; i++) sum += samples[i] * (double)samples[i];
                bins[b] = to > from ? (float)Math.Sqrt(sum / (to - from)) : 0;
                max = Math.Max(max, bins[b]);
            }
            for (int b = 0; b < Bins && max > 0; b++) bins[b] /= max;
            return bins;
        }

        /// <summary>한 칸 = 글자 하나(64단계).</summary>
        public static string Encode(float[] bins)
        {
            var sb = new StringBuilder(bins.Length);
            foreach (float v in bins) sb.Append(Digits[Math.Max(0, Math.Min(63, (int)Math.Round(v * 63)))]);
            return sb.ToString();
        }

        /// <summary>파일 글에서 곡 id의 줄("id 탭 글자들")을 찾는다. 없거나 깨졌으면 null.</summary>
        public static float[] Find(string text, string id)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(id)) return null;
            foreach (var raw in text.Split('\n'))
            {
                if (raw.Length < id.Length + 1 + Bins || raw[id.Length] != '\t' || !raw.StartsWith(id, StringComparison.Ordinal)) continue;
                var bins = new float[Bins];
                for (int b = 0; b < Bins; b++)
                {
                    int v = Digits.IndexOf(raw[id.Length + 1 + b]);
                    if (v < 0) return null;
                    bins[b] = v / 63f;
                }
                return bins;
            }
            return null;
        }

        /// <summary>녹음도 악보도 없는 곡(편성에 맞춰 그때그때 편곡하는 곡): 칸마다 울리는 음의 세기를 더해 모양을 만든다.</summary>
        public static float[] FromNotes(List<BandNote> notes, double totalSteps)
        {
            var bins = new float[Bins];
            float max = 0;
            foreach (var n in notes)
            {
                int first = (int)(n.Step / totalSteps * Bins), last = (int)((n.Step + Math.Max(0.25, n.Length)) / totalSteps * Bins);
                for (int b = Math.Max(0, first); b <= last && b < Bins; b++)
                {
                    bins[b] += n.Velocity * n.Velocity;
                    max = Math.Max(max, bins[b]);
                }
            }
            for (int b = 0; b < Bins && max > 0; b++) bins[b] = (float)Math.Sqrt(bins[b] / max);
            return bins;
        }
    }
}
