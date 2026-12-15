// 역할: 달래기 누른 기록(CalmTimingLog)의 가까운 노트 찾기·요약·CSV 형식 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmTimingLogTests
    {
        private static List<NoteEvent> Notes(params (double t, int lane)[] xs)
        {
            var list = new List<NoteEvent>();
            foreach (var x in xs) list.Add(new NoteEvent { Time = x.t, Note = x.lane });
            return list;
        }

        [Test]
        public void Nearest_note_by_lane_and_any()
        {
            var notes = Notes((1.0, 0), (1.5, 1), (2.0, 0));
            Assert.AreEqual(1.5, CalmTimingLog.Nearest(notes, 1.45, 1));
            Assert.AreEqual(1.0, CalmTimingLog.Nearest(notes, 1.2, 0));
            Assert.AreEqual(1.5, CalmTimingLog.Nearest(notes, 1.45, -1));
            Assert.IsTrue(double.IsNaN(CalmTimingLog.Nearest(notes, 1.0, 3)));
        }

        [Test]
        public void Summary_uses_median_and_ignores_far_presses()
        {
            var log = new CalmTimingLog { StepSeconds = 0.25, GridOrigin = 0.1 };
            // 30ms 늦게 12번 + 엉뚱한 누름(0.4초 떨어짐) 하나: 가운데 값은 30, 먼 누름은 빠진다.
            for (int i = 0; i < 12; i++) log.Add(CalmTimingKind.Press, 1.03 + i, 0, Judgement.Good, 1.0 + i, 1.0 + i);
            log.Add(CalmTimingKind.Press, 20.4, 0, Judgement.Stray, 20.0, 20.0);
            log.Add(CalmTimingKind.Miss, 21, -1, Judgement.Miss, double.NaN, double.NaN);
            var s = log.Summarize();
            Assert.AreEqual(12, s.Count);
            Assert.AreEqual(30, s.MedianMs, 0.5);
            Assert.AreEqual(12, s.Late);
            Assert.AreEqual(30, CalmTimingLog.SuggestShiftMs(s));
            // 칸 기준: 1.03은 기준 0.1에서 반 박(0.25) 칸 1.1에 가장 가깝다 → -70ms.
            Assert.AreEqual(1.1, log.Entries[0].GridStep, 1e-9);
        }

        [Test]
        public void Csv_has_same_columns_as_band_log()
        {
            var log = new CalmTimingLog { SpeciesId = "thornfox", Mood = "curious", Grade = 1, Bpm = 96, Result = "success" };
            log.Add(CalmTimingKind.Press, 1.02, 2, Judgement.Perfect, 1.0, 1.0);
            log.Add(CalmTimingKind.Miss, 2.0, -1, Judgement.Miss, double.NaN, double.NaN);
            var lines = log.ToCsv().Split('\n');
            Assert.AreEqual("# bramble-song calm timing log v1", lines[0]);
            int header = System.Array.IndexOf(lines, "kind,time_s,lane,judge,lane_note_s,offset_ms,any_note_s,any_offset_ms,grid_s,grid_offset_ms");
            Assert.Greater(header, 0);
            Assert.AreEqual("press,1.0200,2,perfect,1.0000,20,1.0000,20,,", lines[header + 1]);
            Assert.AreEqual(10, lines[header + 2].Split(',').Length);
        }

        [Test]
        public void Too_few_presses_do_not_suggest_shift()
        {
            var log = new CalmTimingLog();
            for (int i = 0; i < 5; i++) log.Add(CalmTimingKind.Press, 1.05 + i, 0, Judgement.Good, 1.0 + i, 1.0 + i);
            Assert.IsNull(CalmTimingLog.SuggestShiftMs(log.Summarize()));
        }
    }
}
