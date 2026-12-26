// 역할: 공연을 멈췄다가 이을 때의 규칙 테스트. 카운트 중 노트가 안 보이고, 이미 친 것은 그대로이고, 누르던 긴 노트는 다시 칠 수 있어야 한다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandResumeTests
    {
        [Test]
        public void NoNoteIsOnScreenWhileCountingAgain()
        {
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                var score = BandScoreBook.Get(id);
                double length = BandPracticeRange.SecondsOf(song);
                foreach (int speed in BandNoteSpeed.Steps)
                {
                    double approach = BandNoteSpeed.ApproachSeconds(speed);
                    for (double paused = -2; paused < length; paused += length / 7)
                        foreach (double gap in new[] { 0.0, 0.4, 5.0 })
                        {
                            double next = Math.Max(paused, 0) + gap;
                            var start = BandResume.StartFor(song, score, paused, next, approach);
                            string where = id + " " + speed + "% 멈춤 " + paused + " 다음 노트 " + next;
                            Assert.GreaterOrEqual(next - start.Seconds, approach - 1e-6, where + ": 카운트가 끝나기 전에 노트가 보인다");
                            Assert.Greater(start.BeatSeconds, 0.1, where);
                            Assert.GreaterOrEqual(start.SoundFrom, 0, where);
                            if (start.SoundFrom > 0) Assert.AreEqual(start.Seconds, start.SoundFrom, 1e-9, where + ": 노래와 노트가 어긋난다");
                        }
                }
            }
        }

        [Test]
        public void ResumeDoesNotGoFurtherBackThanNeeded()
        {
            var song = BandSongBook.Get(BandSongId.Village);
            var start = BandResume.StartFor(song, BandScoreBook.Get(BandSongId.Village), 20, 20.1, BandCountIn.ApproachSeconds);
            Assert.LessOrEqual(20.1 - start.Seconds, BandCountIn.ApproachSeconds + start.BeatSeconds + 1e-6);
            // 노트가 남지 않은 끝부분은 멈춘 자리의 박에서 잇는다
            var end = BandResume.StartFor(song, BandScoreBook.Get(BandSongId.Village), 20, double.PositiveInfinity, BandCountIn.ApproachSeconds);
            Assert.LessOrEqual(20 - end.Seconds, end.BeatSeconds + 1e-6);
        }

        private static BandPlaySession Session()
        {
            // 0.5초 한 칸: 1초 짧은 노트, 2초 긴 노트(4초까지), 5초 짧은 노트
            return new BandPlaySession(new List<BandChartNote>
            {
                new BandChartNote { Step = 2, Lane = 0, Source = 0 },
                new BandChartNote { Step = 4, Lane = 1, HoldSteps = 4, Source = 1 },
                new BandChartNote { Step = 10, Lane = 0, Source = 2 },
            }, 0.5);
        }

        [Test]
        public void HeldNoteCanBePlayedAgainAfterPause()
        {
            var s = Session();
            s.Press(0, 1); s.Release(0, 1.05); s.Tick(1.1);
            s.Press(1, 2); s.Tick(3);
            Assert.AreEqual(2, s.Combo);
            s.RewindHolds();
            Assert.AreEqual(1, s.Combo, "앞서 친 노트의 콤보는 그대로다");
            Assert.AreEqual(1, s.Perfect);
            Assert.AreEqual(0, s.Miss + s.HoldBroken, "멈춘 것을 놓침이나 끊김으로 세지 않는다");
            Assert.AreEqual(2, s.NextOpenTime, 1e-9, "누르던 긴 노트의 머리부터 다시 나온다");
            Assert.IsTrue(s.IsDone(0));

            s.Tick(0.5); // 뒤로 돌아간 곡 시각
            Assert.AreEqual(0, s.Miss);
            s.Press(1, 2); s.Tick(4);
            s.Press(0, 5); s.Tick(6);
            Assert.IsTrue(s.FullCombo && s.AllPerfect);
            Assert.AreEqual(BandPlaySession.MaxScore, s.Score, "멈췄다 이어도 점수는 끝까지 친 것과 같다");
        }

        [Test]
        public void ResumeKeepsEmptyPressesAndForgetsTheForgivenOne()
        {
            var s = Session();
            s.Press(0, 1); s.Release(0, 1.05); s.Tick(1.1);
            s.Press(2, 1.5); // 헛누름 하나
            Assert.AreEqual(1, s.EmptyPress);
            s.Press(1, 2); s.Tick(2.05);
            s.RewindHolds();
            Assert.AreEqual(1, s.EmptyPress, "멈췄다 이어도 앞의 헛누름은 지워지지 않는다");
            Assert.AreEqual(BandJudge.Miss, s.Press(1, 1.7), "되돌린 긴 노트를 맞혀 얻은 '한 번 봐주기'가 남으면 안 된다");
            Assert.AreEqual(BandJudge.Perfect, s.Press(1, 2));
        }

        [Test]
        public void LosingFocusOpensMenuButACardDoesNot()
        {
            Assert.IsTrue(BandPause.OpensMenu(PauseReason.FocusLost, PauseReason.None));
            Assert.IsTrue(BandPause.OpensMenu(PauseReason.FocusLost | PauseReason.Title | PauseReason.Menu, PauseReason.Title | PauseReason.Menu));
            Assert.IsFalse(BandPause.OpensMenu(PauseReason.Tutorial, PauseReason.None));
            Assert.IsFalse(BandPause.OpensMenu(PauseReason.FocusLost | PauseReason.Menu, PauseReason.None));
        }
    }
}
