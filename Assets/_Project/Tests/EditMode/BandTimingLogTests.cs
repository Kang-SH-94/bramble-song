// 역할: 공연 누른 기록(BandTimingLog)의 요약·맞춤 추천·CSV 글을 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandTimingLogTests
    {
        private static BandTimingLog Make(double offsetSec, int count, double jitter)
        {
            var log = new BandTimingLog { StepSeconds = 0.3, SongName = "Festival", Difficulty = "Easy" };
            for (int i = 0; i < count; i++)
            {
                double note = 2 + i * 0.6;
                double t = note + offsetSec + ((i % 3) - 1) * jitter;
                log.Add(BandTimingKind.Press, t, i % 4, BandJudge.Good, note, note);
            }
            return log;
        }

        [Test]
        public void LatePlayerGetsPositiveMedianAndHint()
        {
            var s = Make(0.06, 20, 0.01).Summarize();
            Assert.AreEqual(20, s.Count);
            Assert.AreEqual(60, s.MedianMs, 0.5);
            Assert.AreEqual(20, s.Late);
            Assert.AreEqual(60, BandTimingLog.SuggestShiftMs(s));
        }

        [Test]
        public void NoHintWhenFewPressesOrSmallOrNoisy()
        {
            Assert.IsNull(BandTimingLog.SuggestShiftMs(Make(0.06, 10, 0.01).Summarize()), "누름이 적으면 추천하지 않는다");
            Assert.IsNull(BandTimingLog.SuggestShiftMs(Make(0.01, 30, 0.005).Summarize()), "작은 치우침은 그대로");
            Assert.IsNull(BandTimingLog.SuggestShiftMs(Make(0.03, 30, 0.12).Summarize()), "흔들림이 크면(음감 차이) 믿지 않는다");
        }

        [Test]
        public void FarPressesAreIgnored()
        {
            var log = Make(0.0, 20, 0);
            log.Add(BandTimingKind.Press, 100, 0, BandJudge.None, 99.5, 99.5); // 0.5초 빗나감: 다른 노트를 노림
            var s = log.Summarize();
            Assert.AreEqual(20, s.Count);
            Assert.AreEqual(0, s.MedianMs, 0.01);
        }

        [Test]
        public void CsvHasHeaderAndOneLinePerEntry()
        {
            var log = Make(0.02, 5, 0);
            log.Add(BandTimingKind.Miss, 9, -1, BandJudge.Miss, 8.8, 8.8);
            string csv = log.ToCsv();
            StringAssert.Contains("kind,time_s,lane", csv);
            StringAssert.Contains("# summary,count,5", csv);
            int lines = csv.Split('\n').Length;
            Assert.AreEqual(7 + 6 + 1, lines); // 머리 7줄 + 항목 6줄 + 끝 빈 줄
            StringAssert.Contains("miss,9.0000,-1,miss,8.8000,200", csv);
        }
    }
}
