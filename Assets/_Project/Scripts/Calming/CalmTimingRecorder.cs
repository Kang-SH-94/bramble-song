// 역할: 달래기 한 판의 누름·뗌·놓침을 CalmTimingLog에 모으고, 끝나면 파일(CSV)로 쓴다.
// 붙이는 곳: 없음 (일반 클래스). HabitatController(서식지 달래기)와 SongTestScreen(노래 테스트)이 하나씩 갖고 부른다.
// 왜: 두 화면이 같은 순서로 같은 값을 남겨야 같은 방법으로 분석할 수 있다(사용자 "달래기도 로그 분석 가능하게", 12-16).
// 성능: 누를 때·놓칠 때만 기록한다. 매 프레임 할당 없음. 파일 쓰기는 끝날 때 한 번.
using System;
using System.Globalization;
using BrambleSong.Audio;
using BrambleSong.Logic;

namespace BrambleSong
{
    public sealed class CalmTimingRecorder
    {
        private readonly CalmTimingLog log = new CalmTimingLog();
        private bool active;

        /// <summary>마지막으로 끝난 판의 요약(얼마나 일찍·늦게 눌렀나). 화면이 결과 줄에 보여 준다. 없으면 null.</summary>
        public CalmTimingSummary LastSummary { get; private set; }

        /// <summary>새 판을 시작한다. 세션이 막 만들어진 뒤에 부른다.</summary>
        public void Begin(CalmSession session, MonsterSpec spec, Instrument instrument, int instrumentGrade, bool practice)
        {
            log.Clear();
            active = session != null && spec != null;
            if (!active) return;
            log.SpeciesId = spec.Id;
            log.Mood = session.CurrentMood.ToString().ToLowerInvariant();
            log.Style = session.Style.ToString().ToLowerInvariant();
            log.Grade = spec.Grade;
            log.KeyCount = session.KeyCount;
            log.Instrument = instrument.ToString().ToLowerInvariant();
            log.InstrumentGrade = instrumentGrade;
            double spb = session.SecondsPerBeat;
            log.Bpm = spb > 0 ? 60.0 / spb : 0;
            // 몸짓 방식 노트는 반 박 칸에 놓인다(엇박 포함).
            log.StepSeconds = spb > 0 ? spb / 2 : 0;
            log.GridOrigin = session.StartTime;
            log.AudioOffsetMs = BrambleSong.Settings.GameSettings.AudioOffsetMs;
            log.OutputLatencyMs = CalmSound.OutputLatencySeconds * 1000.0;
            log.Practice = practice;
            log.Started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        public void Press(CalmSession session, int key, double now, Judgement judge)
        {
            if (!active || session == null) return;
            log.Add(CalmTimingKind.Press, now, key, judge, CalmTimingLog.Nearest(session.Notes, now, key), CalmTimingLog.Nearest(session.Notes, now, -1));
        }

        public void Release(CalmSession session, int key, double now, Judgement judge)
        {
            if (!active || session == null) return;
            log.Add(CalmTimingKind.Release, now, key, judge, double.NaN, double.NaN);
        }

        /// <summary>노트를 누르지 않고 지나보냈다(Tick의 Misses). 몇 개인지만 남는다.</summary>
        public void Missed(int count, double now)
        {
            if (!active) return;
            for (int i = 0; i < count; i++) log.Add(CalmTimingKind.Miss, now, -1, Judgement.Miss, double.NaN, double.NaN);
        }

        /// <summary>판이 끝났다(success·failed·stopped). 파일로 쓰고 다음 판을 기다린다.</summary>
        public void End(string result)
        {
            if (!active) return;
            active = false;
            log.Result = result;
            LastSummary = log.Summarize();
            if (log.Entries.Count > 0) CalmTimingLogFile.Write(log);
        }
    }
}
