// 역할: 곡(Song)을 실제 소리 샘플로 그린다. 파트마다 음을 그려 섞고, 울림을 더하고, 되풀이 이음매를 맞추고, 소리 크기를 맞춘다.
// 붙이는 곳: 없음 (엔진 없는 코드). 소리 만들기 메뉴(에디터)와 미리듣기 도구가 부르고, 게임 실행 중에는 공연 빠르기·음색 꾸미기(BandStemVariants)만
//       일 스레드에서 RenderStems를 부른다(화면 스레드를 막지 않게).
using System;

namespace BrambleSong.Logic.Sound
{
    public sealed class RenderedSound
    {
        public float[] Samples; // 채널이 번갈아 든 샘플
        public int Channels;
        public int Frames { get { return Samples.Length / Channels; } }
        public double Seconds { get { return (double)Frames / SoundMath.SampleRate; } }
    }

    public static class Mixer
    {
        private const double ReverbTailSeconds = 3.0;

        /// <summary>되풀이 곡 한 바퀴의 샘플 수. 달래기 박자 판정과 같은 식이어야 해서 한 곳에만 둔다.</summary>
        public static int LoopFrames(double lengthBeats, double bpm)
        {
            return (int)Math.Round(lengthBeats * 60.0 / bpm * SoundMath.SampleRate);
        }

        public static RenderedSound Render(Song song, bool mono = false)
        {
            int channels;
            var outBuf = Core(song, mono, null, -1, out channels);
            if (song.TargetPeak > 0) NormalizePeak(outBuf, (float)song.TargetPeak);
            else Normalize(outBuf, song.TargetRmsDb);
            return new RenderedSound { Samples = outBuf, Channels = channels };
        }

        /// <summary>
        /// 곡의 한 갈래(stem)만 뽑는다. keep이 true인 파트만 울리고, 크기·길이는 전체 곡과 똑같이 맞춘다.
        /// 왜: 공연은 파트마다 따로 틀었다가 놓치면 그 파트만 줄인다. 갈래를 모두 더하면 전체 곡과 같아야
        /// 미리듣기에서 들은 느낌 그대로 나온다(갈래마다 따로 크기를 맞추면 섞었을 때 균형이 깨진다).
        /// </summary>
        public static RenderedSound RenderStem(Song song, Predicate<Part> keep)
        {
            int channels;
            var full = Core(song, false, null, -1, out channels);
            int frames = full.Length / channels;
            // 전체 곡에 곱해질 크기 배율을 구한다(가장 큰 표본으로 전과 후를 비교).
            int peakAt = 0;
            for (int i = 1; i < full.Length; i++) if (Math.Abs(full[i]) > Math.Abs(full[peakAt])) peakAt = i;
            float before = full[peakAt];
            if (song.TargetPeak > 0) NormalizePeak(full, (float)song.TargetPeak);
            else Normalize(full, song.TargetRmsDb);
            float scale = Math.Abs(before) > 1e-9f ? full[peakAt] / before : 1f;
            int ch;
            var stem = Core(song, false, keep, frames, out ch);
            for (int i = 0; i < stem.Length; i++) stem[i] *= scale;
            return new RenderedSound { Samples = stem, Channels = ch };
        }

        /// <summary>
        /// 갈래 여럿을 한꺼번에 그린다(keeps[i] = i번 갈래에 드는 파트). 갈래를 모두 더한 소리를 곡 목표 크기에 맞추고
        /// 같은 배율을 모든 갈래에 곱한다 — RenderStem과 같은 균형인데, 곡 전체를 갈래마다 다시 그리지 않아 훨씬 빠르다.
        /// 왜: 게임 안에서 공연 빠르기·음색을 바꾼 곡을 그때 그린다(BandScoreVariant). 갈래끼리는 서로 상관없어 여러 CPU로 나눈다.
        /// 길이는 곡 길이 + 울림 꼬리로 모두 같게 둔다(같이 틀어 박이 맞도록).
        /// </summary>
        /// <param name="maxThreads">동시에 그릴 갈래 수. 갈래 하나를 그리는 동안 곡 길이만큼 임시 소리 칸 넷을 쓰므로
        /// 게임에서는 2로 줄여 메모리를 아낀다(5개를 한꺼번에 그리면 잠깐 수백 MB를 쓴다).</param>
        public static RenderedSound[] RenderStems(Song song, Predicate<Part>[] keeps, int maxThreads)
        {
            int frames = LoopFrames(song.LengthBeats, song.Bpm) + (int)(ReverbTailSeconds * SoundMath.SampleRate);
            var raw = new float[keeps.Length][];
            var chs = new int[keeps.Length];
            if (maxThreads > 1)
                System.Threading.Tasks.Parallel.For(0, keeps.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = maxThreads },
                    i => { raw[i] = Core(song, false, keeps[i], frames, out chs[i]); });
            else
                for (int i = 0; i < keeps.Length; i++) raw[i] = Core(song, false, keeps[i], frames, out chs[i]);
            var sum = new float[raw[0].Length];
            foreach (var r in raw) for (int k = 0; k < sum.Length && k < r.Length; k++) sum[k] += r[k];
            int peakAt = 0;
            for (int i = 1; i < sum.Length; i++) if (Math.Abs(sum[i]) > Math.Abs(sum[peakAt])) peakAt = i;
            float before = sum[peakAt];
            if (song.TargetPeak > 0) NormalizePeak(sum, (float)song.TargetPeak);
            else Normalize(sum, song.TargetRmsDb);
            float scale = Math.Abs(before) > 1e-9f ? sum[peakAt] / before : 1f;
            var result = new RenderedSound[keeps.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                for (int k = 0; k < raw[i].Length; k++) raw[i][k] *= scale;
                result[i] = new RenderedSound { Samples = raw[i], Channels = chs[i] };
            }
            return result;
        }

        /// <summary>크기 맞추기 전 소리. keep이 null이면 모든 파트, forceFrames가 0보다 크면 그 길이로 자른다(갈래용).</summary>
        private static float[] Core(Song song, bool mono, Predicate<Part> keep, int forceFrames, out int channelsOut)
        {
            int sr = SoundMath.SampleRate;
            double spb = song.SecondsPerBeat;
            int loopFrames = LoopFrames(song.LengthBeats, song.Bpm);
            int total = loopFrames + (int)(ReverbTailSeconds * sr);
            var dryL = new float[total];
            var dryR = new float[total];
            var sendL = new float[total];
            var sendR = new float[total];
            uint noteIndex = 1;
            foreach (var part in song.Parts)
            {
                // 빠진 파트도 음 번호는 넘긴다: 번호가 음마다 흔들림·잡음의 씨앗이라, 안 넘기면 갈래 소리가 전체 곡과 달라진다.
                if (keep != null && !keep(part)) { noteIndex += (uint)part.Notes.Count; continue; }
                // 고르게 퍼지는 팬(가운데에서 소리가 작아지지 않게).
                double angle = (part.Pan + 1) * Math.PI / 4;
                float gl = (float)Math.Cos(angle) * part.Gain;
                float gr = (float)Math.Sin(angle) * part.Gain;
                var rng = new NoiseRng(0xA5A5u + (uint)part.Voice * 977u + noteIndex);
                foreach (var note in part.Notes)
                {
                    noteIndex++;
                    double offset = part.Humanize > 0 ? rng.NextSigned() * part.Humanize : 0;
                    int start = (int)Math.Round((note.Beat * spb + offset) * sr);
                    if (start < 0) start = 0;
                    var buf = Voices.Render(part.Voice, note.Midi, note.Length * spb, note.Velocity, noteIndex);
                    for (int i = 0; i < buf.Length; i++)
                    {
                        int j = start + i;
                        if (j >= total) break;
                        float s = buf[i];
                        dryL[j] += s * gl;
                        dryR[j] += s * gr;
                        sendL[j] += s * gl * part.Reverb;
                        sendR[j] += s * gr * part.Reverb;
                    }
                }
            }

            new Reverb(song.RoomSize).Process(sendL, sendR, dryL, dryR, 1f);

            int frames;
            if (song.Loop)
            {
                // 되풀이 이음매: 한 바퀴 뒤로 넘친 울림을 처음에 더한다. 그래서 끝에서 처음으로 넘어갈 때 끊기는 소리가 없다.
                for (int i = loopFrames; i < total; i++)
                {
                    int k = (i - loopFrames) % loopFrames;
                    dryL[k] += dryL[i];
                    dryR[k] += dryR[i];
                }
                frames = loopFrames;
            }
            else if (forceFrames > 0)
            {
                frames = Math.Min(forceFrames, total);
            }
            else
            {
                frames = TrimSilence(dryL, dryR, total);
            }

            // 마지막으로 아주 높은 소리를 조금 깎는다(귀 피로 방지).
            var lpL = new OnePoleLowpass(12000);
            var lpR = new OnePoleLowpass(12000);
            if (song.Loop)
            {
                // 필터 상태를 끝부분으로 미리 맞춰 둬야 이음매에서 튀지 않는다.
                for (int i = Math.Max(0, frames - 2000); i < frames; i++) { lpL.Process(dryL[i]); lpR.Process(dryR[i]); }
            }
            for (int i = 0; i < frames; i++)
            {
                dryL[i] = lpL.Process(dryL[i]);
                dryR[i] = lpR.Process(dryR[i]);
            }

            int channels = mono ? 1 : 2;
            var outBuf = new float[frames * channels];
            for (int i = 0; i < frames; i++)
            {
                if (mono) outBuf[i] = (dryL[i] + dryR[i]) * 0.5f;
                else
                {
                    outBuf[i * 2] = dryL[i];
                    outBuf[i * 2 + 1] = dryR[i];
                }
            }
            if (!song.Loop)
            {
                int fade = Math.Min(frames, sr / 50);
                for (int i = 0; i < fade; i++)
                {
                    float g = (float)i / fade;
                    for (int c = 0; c < channels; c++) outBuf[(frames - 1 - i) * channels + c] *= g;
                }
            }
            channelsOut = channels;
            return outBuf;
        }

        private static int TrimSilence(float[] l, float[] r, int total)
        {
            const float threshold = 0.0003f;
            int end = total;
            while (end > 1 && Math.Abs(l[end - 1]) < threshold && Math.Abs(r[end - 1]) < threshold) end--;
            return Math.Max(1, end);
        }

        /// <summary>최고 크기를 peak로 맞춘다.</summary>
        public static void NormalizePeak(float[] s, float peak)
        {
            float p = Peak(s);
            if (p <= 1e-6f) return;
            float g = peak / p;
            for (int i = 0; i < s.Length; i++) s[i] *= g;
        }

        public static double RmsDb(float[] s)
        {
            double sum = 0;
            for (int i = 0; i < s.Length; i++) sum += s[i] * s[i];
            double rms = Math.Sqrt(sum / Math.Max(1, s.Length));
            return 20 * Math.Log10(Math.Max(1e-9, rms));
        }

        public static float Peak(float[] s)
        {
            float p = 0;
            for (int i = 0; i < s.Length; i++) p = Math.Max(p, Math.Abs(s[i]));
            return p;
        }

        /// <summary>
        /// 평균 크기(RMS)를 목표에 맞추고, 그래도 넘치는 순간만 부드럽게 눌러 최고 크기를 0.8 안으로 둔다.
        /// 모든 소리를 같은 기준으로 맞춰야 갑자기 큰 소리가 없다(소리 규칙).
        /// </summary>
        public static void Normalize(float[] s, double targetRmsDb)
        {
            double current = RmsDb(s);
            if (current < -120) return;
            float gain = (float)SoundMath.DbToGain(targetRmsDb - current);
            const float knee = 0.6f;
            const float ceiling = 0.8f;
            for (int i = 0; i < s.Length; i++)
            {
                float x = s[i] * gain;
                float a = Math.Abs(x);
                if (a > knee)
                {
                    // knee 위는 tanh 모양으로 눌러 ceiling을 넘지 않게 한다.
                    float over = (a - knee) / (ceiling - knee);
                    a = knee + (ceiling - knee) * (float)Math.Tanh(over);
                    x = x < 0 ? -a : a;
                }
                s[i] = x;
            }
        }
    }
}
