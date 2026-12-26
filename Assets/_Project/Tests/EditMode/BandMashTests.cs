// 역할: 공연에서 막 누르기가 통하지 않는지, 제대로 치는 사람은 손해 보지 않는지 가상으로 쳐 보며 지킨다.
// 왜: 칠 노트가 없을 때 눌러도 아무 일이 없어, 모든 키를 막 누르면 다 성공했다(12-26 사용자).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandMashTests
    {
        private struct KeyEvent { public double Time; public int Lane; public bool Down; }

        private static readonly BandSongId[] Songs = { BandSongId.Festival, BandSongId.FirstStage, BandSongId.StormChase };

        private static BandPlaySession Session(BandSongId id, BandDifficulty d)
        {
            var band = new List<MonsterInstance>();
            foreach (var s in new[] { "mole", "bear", "deer", "fox", "wisp" }) band.Add(new MonsterInstance { Id = band.Count + 1, SpeciesId = s, Level = 5 });
            var song = BandSongBook.Get(id);
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, band, d, 4, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
            return new BandPlaySession(chart, song.StepSeconds, d);
        }

        private static double End(BandPlaySession s) { return s.EndTimeOf(s.Notes[s.Notes.Count - 1]) + 1; }

        private static void Tap(List<KeyEvent> to, int lane, double at, double length)
        {
            to.Add(new KeyEvent { Time = at, Lane = lane, Down = true });
            to.Add(new KeyEvent { Time = at + length, Lane = lane, Down = false });
        }

        private static void Run(BandPlaySession s, List<KeyEvent> keys)
        {
            keys.Sort((a, b) => a.Time.CompareTo(b.Time));
            int next = 0;
            for (double now = -2; now < End(s); now += 1.0 / 60)
            {
                for (; next < keys.Count && keys[next].Time <= now; next++)
                    if (keys[next].Down) s.Press(keys[next].Lane, now); else s.Release(keys[next].Lane, now);
                s.Tick(now);
            }
        }

        private static double Gauss(Random rng)
        {
            return Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        }

        /// <summary>제대로 치는 사람: 노트마다 한 번, sigma초만큼 흔들려 누른다. extra면 맞힌 직후 튕김(3%)과 시작 전 박 두드리기를 더한다.</summary>
        private static List<KeyEvent> Player(BandPlaySession s, double sigma, bool extra)
        {
            var rng = new Random(7);
            var keys = new List<KeyEvent>();
            foreach (var n in s.Notes)
            {
                double at = s.TimeOf(n) + Gauss(rng) * sigma;
                double length = n.HoldSteps > 0 ? s.EndTimeOf(n) - at - 0.02 : 0.06;
                Tap(keys, n.Lane, at, length);
                if (extra && n.HoldSteps <= 0 && rng.NextDouble() < 0.03) Tap(keys, n.Lane, at + 0.09, 0.02);
            }
            if (extra) for (int i = 0; i < 4; i++) Tap(keys, i, -1.8 + i * 0.45, 0.05);
            return keys;
        }

        [Test]
        public void MashingEveryKeyFailsOnEverySongAndDifficulty([Values(0, 1, 2)] int style)
        {
            foreach (var id in Songs)
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var s = Session(id, (BandDifficulty)d);
                    var keys = new List<KeyEvent>();
                    if (style == 0) // 네 손가락을 번갈아 마구: 키마다 1초에 7번
                        for (int lane = 0; lane < 4; lane++)
                            for (double t = lane * 0.035; t < End(s); t += 1.0 / 7) Tap(keys, lane, t, 0.05);
                    else if (style == 1) // 네 키를 한꺼번에 1초에 5번
                        for (double t = 0; t < End(s); t += 0.2) for (int lane = 0; lane < 4; lane++) Tap(keys, lane, t, 0.1);
                    else // 박은 정확히 맞추면서 노트마다 네 키를 모두
                    {
                        double last = -1;
                        foreach (var n in s.Notes)
                        {
                            double t = s.TimeOf(n);
                            if (t - last < 0.02) continue;
                            last = t;
                            for (int lane = 0; lane < 4; lane++) Tap(keys, lane, t, 0.05);
                        }
                    }
                    Run(s, keys);
                    TestContext.WriteLine(id + " " + (BandDifficulty)d + " 막 누르기" + style + " 점수 " + s.Score + " 헛누름 " + s.EmptyPress);
                    Assert.AreEqual(BandRank.C, s.Rank, id + " " + d);
                    Assert.Less(s.Score, 400000, id + " " + d);
                    Assert.IsFalse(s.FullCombo);
                    Assert.Less(s.NetHits, s.Notes.Count / 2, "맞힌 수로 정하는 공연도 막 누르기로 이기지 못한다");
                }
        }

        [Test]
        public void PlayingEachNoteOnceIsNotPunished()
        {
            foreach (var id in Songs)
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var plain = Session(id, (BandDifficulty)d);
                    Run(plain, Player(plain, 0.025, false));
                    var bouncy = Session(id, (BandDifficulty)d);
                    Run(bouncy, Player(bouncy, 0.025, true));
                    TestContext.WriteLine(id + " " + (BandDifficulty)d + " 고르게 " + plain.Score + " 튕김 " + bouncy.Score);
                    Assert.GreaterOrEqual((int)plain.Rank, (int)BandRank.S, id + " " + d);
                    Assert.AreEqual(0, bouncy.EmptyPress, "튕긴 키와 시작 전 누름은 봐준다: " + id + " " + d);
                }
        }

        // ---------- 봐주는 때 ----------

        private static BandPlaySession Notes(params BandChartNote[] notes) { return new BandPlaySession(new List<BandChartNote>(notes), 0.25); }
        private static BandChartNote At(double seconds, int lane, double hold = 0) { return new BandChartNote { Step = seconds * 4, Lane = lane, HoldSteps = (int)(hold * 4) }; }

        [Test]
        public void SecondTouchRightAfterAHitIsForgivenOnlyOnce()
        {
            var s = Notes(At(1, 0), At(2, 1));
            s.Press(0, 1.0);
            Assert.AreEqual(BandJudge.None, s.Press(0, 1.08));
            Assert.AreEqual(1, s.Combo);
            Assert.AreEqual(BandJudge.Miss, s.Press(0, 1.12), "계속 두드리면 헛누름");
        }

        [Test]
        public void PressesWithNoNoteOnScreenAreFree()
        {
            var s = Notes(At(3, 0), At(10, 0));
            Assert.AreEqual(BandJudge.None, s.Press(0, -1), "시작 전");
            Assert.AreEqual(BandJudge.Miss, s.Press(0, 2), "노트가 내려오는 중");
            s.Press(0, 3);
            s.Tick(5);
            Assert.AreEqual(BandJudge.None, s.Press(2, 5), "간주");
            s.Press(0, 10);
            Assert.AreEqual(BandJudge.None, s.Press(2, 10.5), "마지막 노트 뒤");
        }

        [Test]
        public void OneMistimedPressCountsAsOneMiss()
        {
            var early = Notes(At(1, 0), At(2, 0));
            Assert.AreEqual(BandJudge.Miss, early.Press(0, 0.85));
            Assert.AreEqual(1, early.Fails);
            early.Tick(1.2);
            Assert.AreEqual(1, early.Fails, "너무 일찍 눌러 놓친 노트는 놓침 하나");
            var late = Notes(At(1, 0), At(2, 0));
            late.Tick(1.11);
            Assert.AreEqual(BandJudge.None, late.Press(0, 1.13));
            Assert.AreEqual(1, late.Fails, "늦게 눌러 놓친 노트도 놓침 하나");
        }

        [Test]
        public void WrongLanePressAndTheMissedNoteCountAsOneMiss()
        {
            // 1초 노트(왼쪽 길)를 치려다 옆 길을 눌렀다: 놓침 하나만 남아야 한다.
            var s = Notes(At(1, 0), At(3, 2));
            Assert.AreEqual(BandJudge.Miss, s.Press(1, 1.02));
            s.Tick(1.2);
            Assert.AreEqual(1, s.Miss);
            Assert.AreEqual(0, s.EmptyPress, "옆 길 실수는 놓침과 합친다");
            // 옆 길을 누른 뒤 제때 고쳐 누른 것은 놓침이 없으니 헛누름이 그대로 남는다.
            var fixedPress = Notes(At(1, 0), At(3, 2));
            fixedPress.Press(1, 1.0);
            Assert.AreEqual(BandJudge.Perfect, fixedPress.Press(0, 1.03));
            fixedPress.Tick(1.2);
            Assert.AreEqual(1, fixedPress.EmptyPress);
            // 헛누름 하나가 그 길의 다음 노트에서도 한 번 더 빠지지 않는다.
            var twice = Notes(At(1, 0), At(1.15, 1));
            twice.Press(1, 1.0);
            twice.Tick(1.5);
            Assert.AreEqual(2, twice.Miss);
            Assert.AreEqual(0, twice.EmptyPress);
        }

        [Test]
        public void OnlyEasyHasTheWiderWindow()
        {
            var note = new List<BandChartNote> { At(1, 0) };
            Assert.AreEqual(BandJudge.Good, new BandPlaySession(note, 0.25, BandDifficulty.Easy).Press(0, 1.12));
            Assert.AreEqual(BandJudge.Perfect, new BandPlaySession(note, 0.25, BandDifficulty.Easy).Press(0, 1.07));
            Assert.AreEqual(BandJudge.Miss, new BandPlaySession(note, 0.25, BandDifficulty.Normal).Press(0, 1.12));
            Assert.AreEqual(BandJudge.Good, new BandPlaySession(note, 0.25, BandDifficulty.Hard).Press(0, 1.07));
        }

        [Test]
        public void ReleasingAndRegrabbingAHoldIsNotAnEmptyPress()
        {
            var s = Notes(At(1, 0, 1), At(3, 0));
            s.Press(0, 1);
            Assert.AreEqual(BandJudge.HoldBroken, s.Release(0, 1.4));
            Assert.AreEqual(BandJudge.None, s.Press(0, 1.5), "끊긴 긴 노트를 다시 잡으려는 누름");
            Assert.AreEqual(1, s.Fails);
        }

        [Test]
        public void EmptyPressEndsNoMissChallengeAndBreaksFullCombo()
        {
            var s = Notes(At(1, 0), At(2, 0));
            s.Press(1, 1);
            s.Press(0, 1);
            s.Press(0, 2);
            Assert.IsTrue(s.Finished);
            Assert.IsFalse(s.FullCombo);
            var sudden = Notes(At(1, 0), At(2, 0));
            sudden.SuddenDeath = true;
            sudden.Press(1, 1);
            Assert.IsTrue(sudden.Failed);
        }
    }
}
