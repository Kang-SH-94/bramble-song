// 역할: 테이밍 시작 숫자(4·3·2·1)와 박 소리가 빠지지 않고 같은 때에 나는지 검사한다.
// 붙이는 곳: 없음(EditMode 테스트).
// 왜: 시작 세기 소리를 한꺼번에 예약해 소리 자리가 모자라, 숫자만 지나가고 아무 소리도 안 났다(사용자 12-26).
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TamingCountSoundTests
    {
        private static CalmSession Open(MonsterSpec spec)
        {
            return new CalmSession(spec, 10.1, 5, 0, new AlertModifiers(), new SeededRandom(7), CalmStyle.GestureAnswer, new CalmBoosts { KeyCount = 4 });
        }

        // AudioService의 예약 효과음 자리를 흉내 낸다. 아직 안 울린 소리의 자리를 빼앗으면 실패다.
        private sealed class Voices
        {
            private readonly double[] start = new double[VoiceStealRules.ScheduledVoices], until = new double[VoiceStealRules.ScheduledVoices];
            private int from;
            public void Schedule(double at, double now, string what)
            {
                int i = VoiceStealRules.Pick(start, until, now, from);
                Assert.IsFalse(until[i] > now && start[i] > now, what + ": 아직 안 울린 소리가 사라진다");
                from = (i + 1) % start.Length;
                start[i] = at;
                until[i] = at + 0.6; // 박 소리·울음 파일 길이보다 넉넉하게
            }
        }

        [Test]
        public void EveryCountNumberHasItsSoundAndNothingIsDropped()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var s = Open(spec);
                var plan = new GuideBeatPlan();
                var voices = new Voices();
                var beats = new List<GuideBeat>();
                double spb = s.SecondsPerBeat, cuesUntil = 0;
                double end = s.CycleStart(2);
                for (double now = 10; now < end && !s.IsFailed; now += 1 / 60.0)
                {
                    s.Tick(now);
                    foreach (var q in s.Cues) // CalmVoice.VoiceCues와 같은 규칙: 울음과 길게 하는 몸짓의 되울음
                    {
                        if (q.Time <= cuesUntil || q.Time > now + 0.25) continue;
                        cuesUntil = q.Time;
                        for (int b = 0; b <= q.HoldBeats; b++) voices.Schedule(q.Time + b * spb, now, spec.Id + " 울음");
                    }
                    GuideBeat g;
                    while (plan.Next(s, now, out g))
                    {
                        beats.Add(g);
                        voices.Schedule(g.Time, now, spec.Id + " 박");
                        voices.Schedule(g.Time + spb * 0.5, now, spec.Id + " 반 박");
                        if (g.CountIndex >= 0) voices.Schedule(g.Time, now, spec.Id + " 세기");
                    }
                }
                Assert.Greater(beats.Count, 12, spec.Id);
                for (int i = 0; i < beats.Count; i++)
                {
                    var g = beats[i];
                    Assert.AreEqual(s.CountInStart + i * spb, g.Time, 1e-6, spec.Id + ": 세기에서 부름으로 넘어갈 때도 박이 끊기거나 어긋나지 않는다");
                    Assert.AreEqual(i % 4 == 0, g.BarStart, spec.Id + ": 네 박마다 낮은 북");
                    int shown = i < 4 ? s.CountInLeft(g.Time + 0.01) : s.AnswerCountLeft(g.Time + 0.01);
                    Assert.AreEqual(shown, g.CountIndex < 0 ? 0 : g.CountBeats - g.CountIndex, spec.Id + " " + i + "박: 화면 숫자와 세기 소리가 같다");
                }
            }
        }

        [Test]
        public void LabiCallsRightAfterOne()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var s = Open(spec);
                Assert.AreEqual(1, s.CountInLeft(s.StartTime - 0.01), spec.Id + ": 숫자 1 바로 다음 박에 부름이 시작한다");
            }
        }

        [Test]
        public void StalledFrameSkipsPastBeatsInsteadOfPlayingThemLate()
        {
            var s = Open(MonsterCatalog.Get("mouse"));
            var plan = new GuideBeatPlan();
            GuideBeat g;
            double now = s.CountInStart + 2.2 * s.SecondsPerBeat;
            while (plan.Next(s, now, out g)) Assert.GreaterOrEqual(g.Time, now - GuideBeatPlan.LateSeconds);
            Assert.IsTrue(plan.Next(s, s.CountInStart + 3 * s.SecondsPerBeat, out g));
            Assert.AreEqual(3, g.CountIndex, "멈췄다 돌아와도 남은 숫자는 센다");
        }
    }
}
