// 역할: 달래기 한 판 동안 누른 때·뗀 때·놓침과 그때 노릴 노트 시각을 모아 두고, 끝나면 표(CSV) 글과 요약을 만든다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmTimingRecorder가 누를 때마다 Add를 부르고, 끝나면 CalmTimingLogFile이 파일로 쓴다.
// 왜: 사용자가 달래기도 공연처럼 "들리는 대로" 눌러 본 기록을 분석해 박·판정을 맞추자고 했다(12-16).
//     형식(머리 줄 #, 열 순서, + = 늦게)은 공연 기록(BandTimingLog)과 같게 해 같은 방법으로 읽는다.
//     판정 종류(Judgement)가 공연과 달라 공용 도구 대신 같은 형식의 달래기 전용으로 둔다.
//     사람마다 한두 번은 크게 빗나가므로 평균 대신 가운데 값(중앙값)과 퍼짐(가운데 절대 편차)으로 본다.
// 성능: 누를 때만 구조체 하나를 미리 잡아 둔 목록에 넣는다(매 프레임 할당 없음). 글은 끝날 때 한 번만 만든다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrambleSong.Logic
{
    public enum CalmTimingKind { Press = 0, Miss = 1, Release = 2 }

    public struct CalmTimingEntry
    {
        public CalmTimingKind Kind;
        /// <summary>판정 시계 시각(초, 소리 지연 보정·출력 지연 반영 뒤).</summary>
        public double Time;
        /// <summary>누른 키(몸짓 번호). 놓침은 -1.</summary>
        public int Lane;
        public Judgement Judge;
        /// <summary>같은 키(몸짓)의 가장 가까운 노트 시각(초). 없으면 NaN.</summary>
        public double LaneNote;
        /// <summary>어느 키든 가장 가까운 노트 시각(초). 키를 잘못 골랐어도 박은 맞았는지 보려고.</summary>
        public double AnyNote;
        /// <summary>가장 가까운 반 박 칸 시각(초). 노트와 상관없이 박에 맞췄는지.</summary>
        public double GridStep;
    }

    public sealed class CalmTimingSummary
    {
        public int Count;           // 같은 키 노트 ±Window 안에 든 누름 수
        public double MedianMs;     // + = 늦게
        public double MeanMs;
        public double SpreadMs;     // 가운데 절대 편차: 작을수록 일정하게 누름
        public int Early, Late;     // ±TightMs 밖으로 일찍/늦게
        public double GridMedianMs; // 반 박 칸 기준 가운데 값
        public int GridCount;
    }

    public sealed class CalmTimingLog
    {
        /// <summary>분석에 넣는 최대 어긋남(초). 이보다 멀면 다른 노트를 노린 것으로 본다.</summary>
        public const double Window = 0.25;
        /// <summary>"일찍/늦게"로 세는 경계(ms).</summary>
        public const double TightMs = 20;

        public readonly List<CalmTimingEntry> Entries = new List<CalmTimingEntry>(1024);
        public string SpeciesId = "";
        public string Mood = "";
        public string Style = "";
        public int Grade;
        public int KeyCount;
        public string Instrument = "";
        public int InstrumentGrade;
        public double Bpm;
        /// <summary>반 박 칸 길이(초). 0이면 칸 열은 비운다.</summary>
        public double StepSeconds;
        /// <summary>칸을 세는 기준 시각(초). 달래기 첫 박(CalmSession.StartTime).</summary>
        public double GridOrigin;
        public int AudioOffsetMs;
        public double OutputLatencyMs;
        public bool Practice;
        public string Started = "";
        /// <summary>끝난 까닭: success, failed, stopped.</summary>
        public string Result = "";

        public void Clear()
        {
            Entries.Clear();
            Result = "";
        }

        public void Add(CalmTimingKind kind, double time, int lane, Judgement judge, double laneNote, double anyNote)
        {
            double grid = StepSeconds > 0 ? GridOrigin + Math.Round((time - GridOrigin) / StepSeconds) * StepSeconds : double.NaN;
            Entries.Add(new CalmTimingEntry { Kind = kind, Time = time, Lane = lane, Judge = judge, LaneNote = laneNote, AnyNote = anyNote, GridStep = grid });
        }

        /// <summary>노트 목록에서 시각 t에 가장 가까운 노트 시각. lane이 음수면 어느 키든. 없으면 NaN.</summary>
        public static double Nearest(IReadOnlyList<NoteEvent> notes, double t, int lane)
        {
            double best = double.NaN, bestD = double.MaxValue;
            if (notes == null) return best;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (lane >= 0 && n.Note != lane) continue;
                double d = Math.Abs(n.Time - t);
                if (d < bestD) { bestD = d; best = n.Time; }
            }
            return best;
        }

        /// <summary>누름만 모아 요약한다. 쓸 누름이 없으면 Count = 0.</summary>
        public CalmTimingSummary Summarize()
        {
            var s = new CalmTimingSummary();
            var d = new List<double>();
            var g = new List<double>();
            foreach (var e in Entries)
            {
                if (e.Kind != CalmTimingKind.Press) continue;
                if (!double.IsNaN(e.GridStep)) g.Add((e.Time - e.GridStep) * 1000);
                if (double.IsNaN(e.LaneNote)) continue;
                double off = e.Time - e.LaneNote;
                if (Math.Abs(off) > Window) continue;
                d.Add(off * 1000);
            }
            s.Count = d.Count;
            s.GridCount = g.Count;
            if (g.Count > 0) s.GridMedianMs = Median(g);
            if (d.Count == 0) return s;
            double sum = 0;
            foreach (var x in d) { sum += x; if (x < -TightMs) s.Early++; else if (x > TightMs) s.Late++; }
            s.MeanMs = sum / d.Count;
            s.MedianMs = Median(d);
            var dev = new List<double>(d.Count);
            foreach (var x in d) dev.Add(Math.Abs(x - s.MedianMs));
            s.SpreadMs = Median(dev);
            return s;
        }

        /// <summary>
        /// 소리 지연 보정을 바꾸자고 할 만한지: 누름이 넉넉하고(12번 이상), 퍼짐에 비해 치우침이 뚜렷할 때만.
        /// 돌려주는 값은 지금 소리 지연 보정에 더할 ms(SettingsRules.AudioOffsetStep 단위). 없으면 null.
        /// </summary>
        public static int? SuggestShiftMs(CalmTimingSummary s)
        {
            if (s == null || s.Count < 12) return null;
            if (Math.Abs(s.MedianMs) < 15) return null;
            if (Math.Abs(s.MedianMs) < s.SpreadMs * 0.5) return null;
            int step = SettingsRules.AudioOffsetStep;
            return (int)Math.Round(s.MedianMs / step, MidpointRounding.AwayFromZero) * step;
        }

        /// <summary>파일에 쓸 글: 머리 줄(라비·설정·요약) + 기록마다 한 줄(CSV). 열은 공연 기록과 같다.</summary>
        public string ToCsv()
        {
            var ci = CultureInfo.InvariantCulture;
            var s = Summarize();
            var shift = SuggestShiftMs(s);
            var sb = new StringBuilder(Entries.Count * 48 + 640);
            sb.Append("# bramble-song calm timing log v1\n");
            sb.Append("# started,").Append(Started).Append(",result,").Append(Result).Append('\n');
            sb.Append("# song,").Append(SpeciesId).Append('-').Append(Mood).Append(",difficulty,").Append(Grade)
              .Append(",bpm,").Append(Bpm.ToString("0.##", ci)).Append(",style,").Append(Style)
              .Append(",instrument,").Append(Instrument).Append(",instrument_grade,").Append(InstrumentGrade).Append(",keys,").Append(KeyCount).Append('\n');
            sb.Append("# practice,").Append(Practice ? 1 : 0).Append(",autoplay,0\n");
            sb.Append("# audio_offset_ms,").Append(AudioOffsetMs).Append(",output_latency_ms,").Append(OutputLatencyMs.ToString("0.#", ci))
              .Append(",music_sync_total_ms,0\n");
            sb.Append("# summary,count,").Append(s.Count).Append(",median_ms,").Append(s.MedianMs.ToString("0.#", ci))
              .Append(",mean_ms,").Append(s.MeanMs.ToString("0.#", ci)).Append(",spread_ms,").Append(s.SpreadMs.ToString("0.#", ci))
              .Append(",early,").Append(s.Early).Append(",late,").Append(s.Late)
              .Append(",grid_median_ms,").Append(s.GridMedianMs.ToString("0.#", ci))
              .Append(",suggest_shift_ms,").Append(shift.HasValue ? shift.Value.ToString(ci) : "").Append('\n');
            sb.Append("kind,time_s,lane,judge,lane_note_s,offset_ms,any_note_s,any_offset_ms,grid_s,grid_offset_ms\n");
            foreach (var e in Entries)
            {
                sb.Append(e.Kind.ToString().ToLowerInvariant()).Append(',')
                  .Append(e.Time.ToString("0.0000", ci)).Append(',')
                  .Append(e.Lane).Append(',')
                  .Append(e.Judge.ToString().ToLowerInvariant()).Append(',');
                AppendPair(sb, e.LaneNote, e.Time, ci); sb.Append(',');
                AppendPair(sb, e.AnyNote, e.Time, ci); sb.Append(',');
                AppendPair(sb, e.GridStep, e.Time, ci); sb.Append('\n');
            }
            return sb.ToString();
        }

        private static void AppendPair(StringBuilder sb, double note, double t, CultureInfo ci)
        {
            if (double.IsNaN(note)) { sb.Append(','); return; }
            sb.Append(note.ToString("0.0000", ci)).Append(',').Append(((t - note) * 1000).ToString("0.#", ci));
        }

        private static double Median(List<double> v)
        {
            v.Sort();
            int n = v.Count;
            return n % 2 == 1 ? v[n / 2] : (v[n / 2 - 1] + v[n / 2]) / 2.0;
        }
    }
}
