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
        public void AdviceShowsCurrentAndNextValue()
        {
            // 누른 때 -24ms면 지금 값에서 -25만 옮기자고 한다(새 값만 보이면 -150처럼 커 보였다).
            var a = BandTimingLog.Advise(Make(-0.024, 30, 0.005).Summarize(), -100);
            Assert.IsTrue(a.HasValue);
            Assert.AreEqual(-25, a.Value.Shift);
            Assert.AreEqual(-100, a.Value.Current);
            Assert.AreEqual(-125, a.Value.Next);
            Assert.IsFalse(a.Value.Late);
            Assert.IsFalse(a.Value.AtLimit);
        }

        [Test]
        public void AdviceAtLimitDoesNotRecommendCurrentValue()
        {
            // 12-17 버그: 소리 지연 보정이 이미 -150(끝값)인데 "-150ms 추천"이 떴다. 끝값이면 AtLimit으로 알리고 같은 값을 추천하지 않는다.
            var a = BandTimingLog.Advise(Make(-0.024, 30, 0.005).Summarize(), SettingsRules.AudioOffsetMin);
            Assert.IsTrue(a.HasValue);
            Assert.IsTrue(a.Value.AtLimit);
            Assert.AreEqual(SettingsRules.AudioOffsetMin, a.Value.Next);
            var late = BandTimingLog.Advise(Make(0.06, 30, 0.005).Summarize(), SettingsRules.AudioOffsetMax - 10);
            Assert.AreEqual(SettingsRules.AudioOffsetMax, late.Value.Next, "끝값 안으로 자른다");
            Assert.IsFalse(late.Value.AtLimit);
            Assert.IsNull(BandTimingLog.Advise(Make(0.01, 30, 0.005).Summarize(), 0), "치우침이 작으면 추천 없음");
        }

        [Test]
        public void ResultOffsetAdviceIsOff()
        {
            // 12-17 기록: 소리 지연 보정을 -126 → -150으로 옮겨도 공연 치우침이 그대로(약 -23ms)였다. 화면을 보고 치면 소리 지연 보정으로 안 고쳐지므로
            // 결과창 추천을 따르면 값이 끝까지 밀린다. 결과창 추천은 꺼 두고, 소리 지연 보정은 박자 맞춰 보기로만 정한다.
            Assert.IsFalse(BandTimingLog.OffsetAdviceEnabled);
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
