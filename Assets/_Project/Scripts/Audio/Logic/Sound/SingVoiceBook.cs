// 역할: 오늘의 노래에서 들리는 소리(노래 목소리, 하프 반주, 둘째 목소리로 길게 도는 음)를 만든다. 엔진 없는 코드.
// 붙이는 곳: 없음. SoundBank.All이 목록에 넣고, 게임에서는 SingVoicePlayer가 세 소리를 같은 시각에 튼다.
// 왜 음마다 따로 울리지 않나: 녹음을 음마다 갈아 끼우면 음색이 바뀌고 틈이 생겨 노래가 끊겨 들린다(시안 소감).
//     오카리나 녹음 하나를 이음매 없이 돌려 두고 높이만 미끄러지게 해서, 한숨에 부르는 소리로 만든다.
// 세 소리 모두 맨 앞 네 박은 시작 카운트다(소리 0초 = 노래 시작 네 박 전).
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic.Sound
{
    public static class SingVoiceBook
    {
        /// <summary>노래가 끝난 뒤 하프 울림이 남는 시간(초). 목소리 파일은 이보다 짧다.</summary>
        private const double VoiceTailSeconds = 0.4;
        // 도는 자리(녹음의 표본 번호, 1초 = SampleRate). 앞 0.5초는 숨을 불어 넣는 소리라 뺀다.
        private const double LoopFrom = 0.5, LoopEndMin = 1.8125, LoopEndMax = 1.9375, CrossSeconds = 0.0375;
        [NoAutoStaticsCleanup] // 읽기 전용 표
        private static readonly int[] holdTakes = { 73, 76, 80, 84 }; // 오래 불어도 고른 녹음의 높이
        private const float LoopRms = 0.216f; // 목소리 크기(고르게 맞춘 뒤)
        private const double VibratoHz = 5, VibratoCents = 9;

        public static string VoiceKey(SongId id) { return "sing." + Name(id) + ".voice"; }
        public static string BackKey(SongId id) { return "sing." + Name(id) + ".back"; }
        public static string HoldKey(SongId id) { return "sing." + Name(id) + ".hold"; }
        private static string Name(SongId id) { return id.ToString().ToLowerInvariant(); }

        public static IEnumerable<SoundEntry> Entries()
        {
            foreach (var each in SongRules.All)
            {
                var id = each;
                yield return new SoundEntry { Key = VoiceKey(id), Category = SoundCategory.BandStem, Render = () => RenderVoice(SingBook.Of(id)) };
                yield return new SoundEntry { Key = BackKey(id), Category = SoundCategory.BandStem, Render = () => Mixer.Render(BuildBack(SingBook.Of(id)), true) };
                yield return new SoundEntry { Key = HoldKey(id), Category = SoundCategory.CalmBacking, Render = () => RenderHold(SingBook.Of(id)) };
            }
        }

        /// <summary>길게 도는 음의 높이. 둘째 목소리는 이 높이에서 재생 빠르기만 바꿔 다른 음을 낸다.</summary>
        public static int HoldMidi(SingSong song)
        {
            double sum = 0;
            foreach (var n in song.Notes) sum += n.Midi;
            double want = sum / song.Notes.Length + 1;
            int best = holdTakes[0];
            foreach (int m in holdTakes) if (Math.Abs(m - want) < Math.Abs(best - want)) best = m;
            return best;
        }

        // ---------- 하프: 카운트 네 번, 박마다 한 음, 마지막 화음 ----------

        public static Song BuildBack(SingSong s)
        {
            int count = SingBook.CountBeats;
            var song = new Song { Key = BackKey(s.Id), Bpm = s.Bpm, LengthBeats = count + s.Beats, Loop = false, TargetPeak = 0.34 };
            var harp = song.NewPart(Voice.FolkHarp, 1f, 0f, 0.12f);
            for (int i = 0; i < count; i++) harp.Add(i, 2, 72, 0.75f);
            int[] order = { 0, 1, 2, 1 };
            double last = s.Beats - 2; // 마지막 두 박은 화음이 남는 자리
            for (int b = 0; b < last; b++) harp.Add(count + b, 3, s.Chords[b / 4 % s.Chords.Length][order[b % 4]], 0.8f);
            foreach (int m in s.Final) harp.Add(count + last, 4, m, 0.9f);
            return song;
        }

        // ---------- 목소리 ----------

        private static RenderedSound RenderHold(SingSong song)
        {
            return new RenderedSound { Samples = LoopOf(HoldMidi(song)), Channels = 1 };
        }

        /// <summary>가락 전체를 한숨에 부른 소리. 음이 바뀔 때 높이는 짧게 미끄러지고 크기는 살짝만 줄어 음절이 나뉘어 들린다.</summary>
        public static RenderedSound RenderVoice(SingSong song)
        {
            int sr = SoundMath.SampleRate, anchor = HoldMidi(song);
            var loop = LoopOf(anchor);
            double spb = song.SecondsPerBeat, start = SingBook.CountBeats * spb, end = start + song.Beats * spb;
            var o = new float[(int)((end + VoiceTailSeconds) * sr)];
            double pos = 0, pitch = song.Notes[0].Midi, gain = 0;
            int note = 0;
            for (int i = 0; i < o.Length; i++)
            {
                double t = i / (double)sr;
                while (note + 1 < song.Notes.Length && t >= start + song.Notes[note + 1].At * spb - 0.01) note++;
                // 다음 음 바로 앞에서 작아졌다가 음 머리에서 돌아온다. 같은 음이 이어지면 더 줄여야 두 음으로 들린다.
                double want = 0.5, tau = 0.03;
                if (t < start - 0.05 || t > end) want = 0;
                else
                {
                    double at = start + song.Notes[note].At * spb;
                    bool next = note + 1 < song.Notes.Length;
                    double ahead = next ? start + song.Notes[note + 1].At * spb - t : double.MaxValue;
                    if (ahead < 0.035) { want = song.Notes[note + 1].Midi == song.Notes[note].Midi ? 0.26 : 0.4; tau = 0.012; }
                    else if (note > 0 && t < at + 0.005) { want = song.Notes[note].Midi == song.Notes[note - 1].Midi ? 0.26 : 0.4; tau = 0.012; }
                }
                gain += (want - gain) * (1 - Math.Exp(-1 / (tau * sr)));
                pitch += (song.Notes[note].Midi - pitch) * (1 - Math.Exp(-1 / (0.014 * sr)));
                double cents = Math.Sin(2 * Math.PI * VibratoHz * t) * VibratoCents;
                pos += Math.Pow(2, (pitch - anchor + cents / 100) / 12);
                while (pos >= loop.Length) pos -= loop.Length;
                int k = (int)pos;
                float a = loop[k], b = loop[k + 1 < loop.Length ? k + 1 : 0];
                o[i] = (float)((a + (b - a) * (pos - k)) * gain);
            }
            return new RenderedSound { Samples = o, Channels = 1 };
        }

        /// <summary>
        /// 녹음의 고른 가운데를 잘라 끝과 처음이 이어지게 만든다. 물결 모양이 가장 닮은 끝을 찾아 겹쳐 잇는다.
        /// 아무 데서나 이으면 이음매마다 물결이 서로 지워 소리가 푹 꺼진다(시안에서 노래가 안 이어진 까닭).
        /// </summary>
        public static float[] LoopOf(int midi)
        {
            int sr = SoundMath.SampleRate;
            var src = SampleLibrary.TakeOf(Voice.Ocarina, midi);
            int s = (int)(LoopFrom * sr), x = (int)(CrossSeconds * sr), min = (int)(LoopEndMin * sr), max = (int)(LoopEndMax * sr);
            if (src == null || src.Length < max) return CodeTone(midi);
            int best = min;
            double bestScore = double.MinValue, energy = 0;
            for (int i = min - x; i < min; i++) energy += src[i] * src[i];
            for (int e = min; e < max; e++)
            {
                double dot = 0;
                for (int i = 0; i < x; i++) dot += src[e - x + i] * src[s - x + i];
                double score = dot / Math.Sqrt(energy + 1e-9);
                if (score > bestScore) { bestScore = score; best = e; }
                energy += src[e] * src[e] - src[e - x] * src[e - x];
            }
            var loop = new float[best - s];
            Array.Copy(src, s, loop, 0, loop.Length);
            for (int i = 0; i < x; i++)
            {
                float k = i / (float)(x - 1);
                loop[loop.Length - x + i] = src[best - x + i] * (1 - k) + src[s - x + i] * k;
            }
            Even(loop, sr / 20);
            return loop;
        }

        /// <summary>녹음 속 숨의 출렁임을 고르게 한다. 한 바퀴로 이어 재서 이음매에서도 크기가 튀지 않는다.</summary>
        private static void Even(float[] loop, int window)
        {
            int n = loop.Length, half = window / 2;
            var gain = new float[n];
            double sum = 0;
            for (int i = -half; i < half; i++) sum += loop[(i + n) % n] * loop[(i + n) % n];
            for (int i = 0; i < n; i++)
            {
                double rms = Math.Sqrt(Math.Max(0, sum) / (half * 2)) + 1e-3;
                gain[i] = (float)(LoopRms / rms);
                float add = loop[(i + half) % n], drop = loop[(i - half + n) % n];
                sum += add * add - drop * drop;
            }
            for (int i = 0; i < n; i++) loop[i] *= gain[i];
        }

        /// <summary>녹음이 없을 때(자동 검사) 대신 내는 부드러운 소리. 물결 수가 딱 떨어지는 길이라 이음매가 없다.</summary>
        private static float[] CodeTone(int midi)
        {
            double hz = 440 * Math.Pow(2, (midi - 69) / 12.0);
            int waves = (int)Math.Round(hz), n = (int)Math.Round(waves / hz * SoundMath.SampleRate);
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                double p = 2 * Math.PI * waves * i / n;
                o[i] = (float)(LoopRms * 1.38 * (Math.Sin(p) + 0.18 * Math.Sin(2 * p) + 0.06 * Math.Sin(3 * p)));
            }
            return o;
        }
    }
}
