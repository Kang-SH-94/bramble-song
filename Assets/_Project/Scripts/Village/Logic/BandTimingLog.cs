// 역할: 공연 한 판 동안 누른 때와 노트 때를 모아 두고, 끝나면 표(CSV) 글과 요약(얼마나 일찍·늦게 눌렀나)을 만든다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 누를 때마다 Add를 부르고, 끝나면 BandTimingLogFile이 파일로 쓴다.
// 왜: 사용자가 "들리는 대로" 눌러 본 기록을 분석해 박·판정을 맞추기로 했다(12-16 테스트 방식).
//     사람마다 음감이 달라 한두 번은 크게 빗나가므로 평균 대신 가운데 값(중앙값)과 퍼짐(가운데 절대 편차)으로 본다.
// 성능: 누를 때만 구조체 하나를 미리 잡아 둔 목록에 넣는다(매 프레임 할당 없음). 글은 끝날 때 한 번만 만든다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrambleSong.Logic
{
    public enum BandTimingKind { Press = 0, Miss = 1, Release = 2 }

    public struct BandTimingEntry
    {
        public BandTimingKind Kind;
        /// <summary>곡 시각(초, 판정 시계 = 소리 지연 보정 반영 뒤).</summary>
        public double Time;
        public int Lane;
        public BandJudge Judge;
        /// <summary>같은 길에서 가장 가까운 노트 시각(초). 없으면 NaN.</summary>
        public double LaneNote;
        /// <summary>어느 길이든 가장 가까운 노트 시각(초). 키를 잘못 골랐어도 박은 맞았는지 보려고.</summary>
        public double AnyNote;
        /// <summary>가장 가까운 8분음표 칸 시각(초). 악보와 상관없이 박에 맞췄는지.</summary>
        public double GridStep;
    }

    public sealed class BandTimingSummary
    {
        public int Count;          // 같은 길 노트 ±Window 안에 든 누름 수
        public double MedianMs;    // + = 늦게
        public double MeanMs;
        public double SpreadMs;    // 가운데 절대 편차(MAD): 작을수록 일정하게 누름
        public int Early, Late;    // ±20ms 밖으로 일찍/늦게
        public double GridMedianMs; // 칸 기준 가운데 값(노트 없는 곳을 눌러도 포함)
        public int GridCount;
    }

    /// <summary>소리 지연 보정 추천 한 건. 지금 값에서 Next로 바꾸자는 뜻(Shift = 바꿀 만큼, + = 늦게 누른 편).</summary>
    public struct BandOffsetAdvice
    {
        public int Shift;
        public int Current;
        public int Next;
        public bool Late;
        /// <summary>이미 끝값이라 더 옮길 수 없다(Next == Current). 적용 버튼 없이 안내만 한다.</summary>
        public bool AtLimit { get { return Next == Current; } }
    }

    public sealed class BandTimingLog
    {
        /// <summary>분석에 넣는 최대 어긋남(초). 이보다 멀면 다른 노트를 노린 것으로 본다.</summary>
        public const double Window = 0.25;
        /// <summary>
        /// 기능 스위치: 공연 결과창에서 누른 때 치우침으로 소리 지연 보정을 추천할지. 꺼 둔다.
        /// 왜: 소리 지연 보정은 "소리와 화면(노트·판정)" 사이만 옮긴다. 떨어지는 노트를 보고 치는 사람은 화면과 판정이 같이 움직여
        ///     소리 지연 보정을 옮겨도 치우침이 그대로라, 추천을 따를수록 값이 한쪽 끝(-150)까지 밀리고 소리만 화면과 어긋났다
        ///     (12-17 기록: -126에서도 -150에서도 평균 약 -23ms로 같음). 소리 지연 보정은 "박자 맞춰 보기"(소리만 듣고 누름)로만 정한다.
        /// </summary>
        public static readonly bool OffsetAdviceEnabled = false;

        /// <summary>"일찍/늦게"로 세는 경계(ms).</summary>
        public const double TightMs = 20;

        public readonly List<BandTimingEntry> Entries = new List<BandTimingEntry>(2048);
        public string SongName = "";
        public string Difficulty = "";
        public double StepSeconds;
        public double Bpm;
        public int AudioOffsetMs;
        public double OutputLatencyMs;
        public double MusicSyncMs;
        public bool AutoPlay;
        public bool Practice;
        public string Started = "";

        public void Clear()
        {
            Entries.Clear();
            MusicSyncMs = 0;
        }

        public void Add(BandTimingKind kind, double time, int lane, BandJudge judge, double laneNote, double anyNote)
        {
            double grid = StepSeconds > 0 ? Math.Round(time / StepSeconds) * StepSeconds : double.NaN;
            Entries.Add(new BandTimingEntry { Kind = kind, Time = time, Lane = lane, Judge = judge, LaneNote = laneNote, AnyNote = anyNote, GridStep = grid });
        }

        /// <summary>누름만 모아 요약한다. 쓸 누름이 없으면 Count = 0.</summary>
        public BandTimingSummary Summarize()
        {
            var s = new BandTimingSummary();
            var d = new List<double>();
            var g = new List<double>();
            foreach (var e in Entries)
            {
                if (e.Kind != BandTimingKind.Press) continue;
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
        /// 소리 지연 보정을 바꾸자고 할 만한지: 누름이 넉넉하고(16번 이상), 퍼짐에 비해 치우침이 뚜렷할 때만(음감이 흔들려도 우연히 치우친 값을 믿지 않게).
        /// 돌려주는 값은 지금 소리 지연 보정에 더할 ms(SettingsRules.AudioOffsetStep 단위). 없으면 null.
        /// </summary>
        public static int? SuggestShiftMs(BandTimingSummary s)
        {
            if (s == null || s.Count < 16) return null;
            if (Math.Abs(s.MedianMs) < 15) return null;
            if (Math.Abs(s.MedianMs) < s.SpreadMs * 0.5) return null;
            int step = SettingsRules.AudioOffsetStep;
            return (int)Math.Round(s.MedianMs / step, MidpointRounding.AwayFromZero) * step;
        }

        /// <summary>
        /// 결과창에 띄울 소리 지연 보정 추천. 치우침이 뚜렷할 때만 값이 있다(SuggestShiftMs).
        /// Next = 지금 값 + 치우침(끝값 안으로). 왜 따로 두나: 지금 값이 이미 끝값(-150)이면 Next가 지금 값과 같아
        /// "-150ms 추천"처럼 이미 쓰는 값을 추천해 보였다(12-17 공연 결과 소감: 누른 때 -24ms인데 -150 추천).
        /// 그때는 AtLimit으로 알려 "이미 끝값"이라고 말하고, 적용 버튼은 띄우지 않는다.
        /// </summary>
        public static BandOffsetAdvice? Advise(BandTimingSummary s, int currentOffsetMs)
        {
            var shift = SuggestShiftMs(s);
            if (!shift.HasValue) return null;
            int next = currentOffsetMs + shift.Value;
            if (next < SettingsRules.AudioOffsetMin) next = SettingsRules.AudioOffsetMin;
            if (next > SettingsRules.AudioOffsetMax) next = SettingsRules.AudioOffsetMax;
            return new BandOffsetAdvice { Shift = shift.Value, Current = currentOffsetMs, Next = next, Late = shift.Value > 0 };
        }

        /// <summary>파일에 쓸 글: 머리 줄(곡·설정·요약) + 누름마다 한 줄(CSV).</summary>
        public string ToCsv()
        {
            var ci = CultureInfo.InvariantCulture;
            var s = Summarize();
            var sb = new StringBuilder(Entries.Count * 48 + 512);
            sb.Append("# bramble-song band timing log v1\n");
            sb.Append("# started,").Append(Started).Append('\n');
            sb.Append("# song,").Append(SongName).Append(",difficulty,").Append(Difficulty).Append(",bpm,").Append(Bpm.ToString("0.##", ci)).Append('\n');
            sb.Append("# practice,").Append(Practice ? 1 : 0).Append(",autoplay,").Append(AutoPlay ? 1 : 0).Append('\n');
            sb.Append("# audio_offset_ms,").Append(AudioOffsetMs).Append(",output_latency_ms,").Append(OutputLatencyMs.ToString("0.#", ci))
              .Append(",music_sync_total_ms,").Append(MusicSyncMs.ToString("0.#", ci)).Append('\n');
            sb.Append("# summary,count,").Append(s.Count).Append(",median_ms,").Append(s.MedianMs.ToString("0.#", ci))
              .Append(",mean_ms,").Append(s.MeanMs.ToString("0.#", ci)).Append(",spread_ms,").Append(s.SpreadMs.ToString("0.#", ci))
              .Append(",early,").Append(s.Early).Append(",late,").Append(s.Late)
              .Append(",grid_median_ms,").Append(s.GridMedianMs.ToString("0.#", ci)).Append('\n');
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
