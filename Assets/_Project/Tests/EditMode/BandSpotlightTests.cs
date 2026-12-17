// 역할: 공연 "차례 큰 그림" 창이 고르는 라비(BandSpotlight) 규칙을 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
// 지키는 것: 처음엔 주선율, 리듬이 박마다 울려도 주선율이 계속 울리면 주선율이 남는다, 너무 자주 바뀌지 않는다,
//            주선율이 쉬고 다른 파트만 울리면 그 파트로 넘어간다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandSpotlightTests
    {
        private static readonly BandPart[] Parts = { BandPart.Rhythm, BandPart.Bass, BandPart.Melody, BandPart.Harmony, BandPart.Sparkle };

        private static double[] Empty()
        {
            var a = new double[BandRules.MaxSeats];
            for (int i = 0; i < a.Length; i++) a[i] = -100;
            return a;
        }

        [Test]
        public void StartsOnMelodySeat()
        {
            var sp = new BandSpotlight();
            sp.Reset(BandSpotlight.FirstSeat(Parts, 5));
            Assert.AreEqual(2, sp.Update(-2.0, Empty(), Parts, 5));
        }

        [Test]
        public void MelodyStaysWhileRhythmPlaysEveryBeat()
        {
            var sp = new BandSpotlight();
            sp.Reset(2);
            var last = Empty();
            // 리듬은 0.25초(8분)마다, 주선율은 0.5초마다 울린다.
            for (int f = 0; f <= 600; f++)
            {
                double now = f / 60.0;
                if (f % 15 == 0) last[0] = now;
                if (f % 30 == 0) last[2] = now;
                sp.Update(now, last, Parts, 5);
            }
            Assert.AreEqual(2, sp.Current);
        }

        [Test]
        public void MovesToHarmonyWhenMelodyRests()
        {
            var sp = new BandSpotlight();
            sp.Reset(2);
            var last = Empty();
            for (int f = 0; f <= 600; f++)
            {
                double now = f / 60.0;
                if (f % 20 == 0) last[3] = now; // 화음만 울린다
                sp.Update(now, last, Parts, 5);
            }
            Assert.AreEqual(3, sp.Current);
        }

        [Test]
        public void DoesNotFlickerFasterThanHoldTime()
        {
            var sp = new BandSpotlight();
            sp.Reset(2);
            var last = Empty();
            int changes = 0, prev = 2;
            double prevChange = double.NegativeInfinity;
            for (int f = 0; f <= 1200; f++)
            {
                double now = f / 60.0;
                // 1초마다 울리는 파트가 바뀐다(화음 ↔ 베이스 ↔ 주선율)
                int seat = new[] { 3, 1, 2 }[(f / 60) % 3];
                if (f % 10 == 0) last[seat] = now;
                int cur = sp.Update(now, last, Parts, 5);
                if (cur != prev)
                {
                    Assert.GreaterOrEqual(now - prevChange, BandSpotlight.MinHoldSeconds - 1e-9);
                    prevChange = now; prev = cur; changes++;
                }
            }
            Assert.Greater(changes, 0);
        }

        [Test]
        public void NoMembersMeansNoSpotlight()
        {
            var sp = new BandSpotlight();
            sp.Reset(-1);
            Assert.AreEqual(-1, sp.Update(0, Empty(), Parts, 0));
        }
    }
}
