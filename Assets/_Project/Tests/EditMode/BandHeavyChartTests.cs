// 역할: 공연이 아주 빽빽하고 긴 악보(나중에 플레이어가 만든 괴랄한 곡)에도 렉·박 어긋남 없이 버티는지 보는 부하 테스트.
// 붙이는 곳: 없음 (EditMode 테스트). 사용자 요청(12-17): "곡 만들기가 들어가면 괴랄한 곡이 나올 수 있다. 지금 미리 대비해 둬".
// 보는 것: ① 악보 한계(BandChartLimits)가 어떤 악보든 한계 안으로 다듬는지 ② 지금 곡은 하나도 안 바뀌는지
//          ③ 수만 음 편곡에서도 악보 만들기가 빠른지 ④ 노트 5000개 판을 끝까지 쳐도 판정이 빠르고 메모리를 새로 쓰지 않는지
//          ⑤ 소리 자리 고르기(VoiceStealRules)가 아직 안 울린 예약 음을 빼앗지 않는지 ⑥ 가까운 노트 찾기(반 나누기)가 예전 훑기와 같은지.
// 측정한 시간은 테스트 출력(Console)에 "부하:"로 찍는다. 시간 상한은 느린 자동 검사 PC도 통과하게 넉넉히 잡았다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandHeavyChartTests
    {
        private static List<MonsterInstance> OnePerPart()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == part) { members.Add(new MonsterInstance { SpeciesId = spec.Id }); break; }
            return members;
        }

        /// <summary>지금 게임에 든 곡은 한계 다듬기로 노트가 하나도 빠지거나 바뀌지 않는다(어려운 곡도 한계에 한참 못 미친다).</summary>
        [Test]
        public void CurrentSongsAreUntouchedByLimits()
        {
            var members = OnePerPart();
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                    foreach (int mods in new[] { 0, (int)BandModifier.Fast | (int)BandModifier.Mirror })
                    {
                        var diff = (BandDifficulty)d;
                        notes.Clear();
                        if (BandScoreBook.Get(id) != null) BandScoreBook.ToNotes(BandScoreBook.Get(id), members, notes);
                        else
                        {
                            BandArranger.Arrange(song, members, notes);
                            BandEmbellisher.Embellish(song, members, diff, notes);
                        }
                        BandChart.Build(song, notes, members, diff, chart);
                        BandModifiers.Apply(mods, BandChart.KeyCount(diff), chart);
                        double stepSec = song.StepSeconds / BandModifiers.Tempo(mods);
                        var copy = new List<BandChartNote>(chart);
                        int dropped = BandChartLimits.Sanitize(chart, BandChart.KeyCount(diff), BandChart.MaxChord(diff), stepSec);
                        Assert.AreEqual(0, dropped, id + " " + diff + " 도전 " + mods + ": 지금 곡에서 노트가 빠졌다");
                        for (int i = 0; i < chart.Count; i++)
                        {
                            Assert.AreEqual(copy[i].Step, chart[i].Step, id + " " + diff);
                            Assert.AreEqual(copy[i].Lane, chart[i].Lane, id + " " + diff);
                            Assert.AreEqual(copy[i].HoldSteps, chart[i].HoldSteps, id + " " + diff);
                        }
                    }
            }
        }

        /// <summary>마구잡이 악보 5만 개(길 밖·같은 자리 겹침·8개 동시·초당 수백 개·긴 홀드)를 한계 안으로 다듬는다.</summary>
        [Test]
        public void SanitizeKeepsAnyChartInsideLimits()
        {
            var rng = new Random(1234);
            const int keys = 8;
            double stepSec = 0.1; // 칸 0.1초 = 150 BPM
            var chart = new List<BandChartNote>();
            for (int i = 0; i < 50000; i++)
            {
                chart.Add(new BandChartNote
                {
                    Step = Math.Round(rng.NextDouble() * 6000 * 4) / 4, // 10분, 32분음표 자리
                    Lane = rng.Next(-1, keys + 1),
                    HoldSteps = rng.Next(10) == 0 ? rng.NextDouble() * 40 : 0,
                    Source = i,
                });
            }
            chart.Add(new BandChartNote { Step = double.NaN, Lane = 0 });
            var sw = Stopwatch.StartNew();
            BandChartLimits.Sanitize(chart, keys, 8, stepSec);
            sw.Stop();
            Console.WriteLine("부하: 마구잡이 5만 노트 다듬기 " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + "ms → " + chart.Count + "개 남음");
            Assert.Less(sw.Elapsed.TotalMilliseconds, 2000);
            AssertInsideLimits(chart, keys, BandChartLimits.MaxSimultaneous, stepSec);
            Assert.Greater(chart.Count, 1000, "다듬은 뒤에도 칠 노트는 충분히 남아야 한다");
        }

        private static void AssertInsideLimits(List<BandChartNote> chart, int keys, int maxChord, double stepSec)
        {
            Assert.LessOrEqual(chart.Count, BandChartLimits.MaxNotes);
            var lastInLane = new int[keys];
            for (int i = 0; i < keys; i++) lastInLane[i] = -1;
            int windowStart = 0, chordRun = 0;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                Assert.That(n.Lane >= 0 && n.Lane < keys, "길 밖 노트");
                Assert.That(!double.IsNaN(n.Step) && n.Step >= 0, "잘못된 칸");
                Assert.That(n.HoldSteps >= 0 && n.HoldSteps <= BandChartLimits.MaxHoldSteps, "홀드 길이");
                if (i > 0) Assert.LessOrEqual(chart[i - 1].Step, n.Step, "칸 순서가 아니다");
                chordRun = i > 0 && chart[i - 1].Step == n.Step ? chordRun + 1 : 1;
                Assert.LessOrEqual(chordRun, maxChord, "동시 노트가 너무 많다");
                int prev = lastInLane[n.Lane];
                if (prev >= 0)
                {
                    var p = chart[prev];
                    Assert.GreaterOrEqual((n.Step - p.Step) * stepSec, BandChartLimits.MinSameLaneGap - 1e-6, "같은 길 노트가 너무 붙었다");
                    Assert.LessOrEqual(p.Step + p.HoldSteps, n.Step + 1e-6, "홀드가 같은 길 다음 노트를 덮는다");
                }
                lastInLane[n.Lane] = i;
                while (n.Step * stepSec - chart[windowStart].Step * stepSec >= 1.0) windowStart++;
                Assert.LessOrEqual(i - windowStart + 1, BandChartLimits.MaxNotesPerSecond, "1초에 노트가 너무 많다");
            }
        }

        /// <summary>
        /// 300마디·편곡 음 14만 개짜리 곡(파트 다섯이 32분음표 화음으로 꽉 참)도 공연 시작 때 악보 만들기가 빠르다.
        /// 예전 코드는 마디마다 편곡 전체를 훑고 홀드마다 악보 전체를 훑어 이런 곡에서 수십 초 멈췄다.
        /// </summary>
        [Test]
        public void HugeArrangementBuildsQuickly()
        {
            var members = OnePerPart();
            const int bars = 300;
            var song = new BandSong { Id = BandSongId.Village, Bpm = 200, RootMidi = 60, BarChords = new int[bars], Melody = new int[bars * BandSongBook.StepsPerBar], FeaturedPart = BandPart.Melody };
            var arranged = new List<BandNote>();
            var parts = new[] { BandPart.Rhythm, BandPart.Bass, BandPart.Harmony, BandPart.Melody, BandPart.Sparkle };
            for (int step4 = 0; step4 < (bars + 1) * BandSongBook.StepsPerBar * 4; step4++)
                for (int p = 0; p < parts.Length; p++)
                    for (int v = 0; v < 3; v++)
                        arranged.Add(new BandNote { Step = step4 / 4.0, Length = 4, Tone = Instrument.Flute, Midi = 60 + v * 4 + p, Velocity = 0.8f, Seat = p, Part = parts[p] });
            var chart = new List<BandChartNote>();
            var sw = Stopwatch.StartNew();
            BandChart.Build(song, arranged, members, BandDifficulty.Master, chart);
            BandChartLimits.Sanitize(chart, 8, BandChart.MaxChord(BandDifficulty.Master), song.StepSeconds);
            sw.Stop();
            Console.WriteLine("부하: 편곡 " + arranged.Count + "음 → 마스터 악보 " + chart.Count + "노트 만들기 " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + "ms");
            Assert.Less(sw.Elapsed.TotalMilliseconds, 3000);
            Assert.Greater(chart.Count, 1000);
            AssertInsideLimits(chart, 8, BandChart.MaxChord(BandDifficulty.Master), song.StepSeconds);
        }

        /// <summary>노트 수 상한(5000개)·빽빽함 상한(초당 32개)까지 꽉 찬 악보를 만든다. 8키, 4개 동시, 홀드 섞음.</summary>
        private static List<BandChartNote> MaxedChart(double stepSec)
        {
            var rng = new Random(77);
            var chart = new List<BandChartNote>();
            for (int i = 0; i < 20000; i++)
                chart.Add(new BandChartNote { Step = i * 0.25, Lane = rng.Next(8), HoldSteps = rng.Next(12) == 0 ? 2 : 0, Source = i });
            BandChartLimits.Sanitize(chart, 8, 4, stepSec);
            return chart;
        }

        /// <summary>
        /// 꽉 찬 악보를 60fps로 끝까지 자동 연주(판정 시계 기준)하고, 사람처럼 흔들린 누름으로도 한 번 더 친다.
        /// 한 프레임 판정이 아주 짧고, 판을 도는 동안 메모리를 새로 쓰지 않아야 한다(쓰레기 수거로 인한 끊김 없음).
        /// </summary>
        [Test]
        public void MaxedChartPlaysFastWithoutAllocations()
        {
            double stepSec = 0.1;
            var chart = MaxedChart(stepSec);
            Assert.That(chart.Count >= BandChartLimits.MaxNotes * 0.9, "상한 근처 악보여야 한다: " + chart.Count);
            double songEnd = chart[chart.Count - 1].Step * stepSec + 2;

            // 한 번 돌려 JIT(처음 실행 번역)를 끝낸다.
            RunAuto(new BandPlaySession(chart, stepSec), songEnd, new List<int>(16));

            var session = new BandPlaySession(chart, stepSec);
            var lanes = new List<int>(16);
            var sw = new Stopwatch();
            long before = GC.GetAllocatedBytesForCurrentThread();
            sw.Start();
            int frames = RunAuto(session, songEnd, lanes);
            sw.Stop();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            double perFrameUs = sw.Elapsed.TotalMilliseconds * 1000 / frames;
            Console.WriteLine("부하: 자동 연주 " + chart.Count + "노트 · " + frames + "프레임, 프레임당 판정 " + perFrameUs.ToString("0.0") + "µs, 새 메모리 " + allocated + "바이트");
            Assert.IsTrue(session.FullCombo, "자동 연주는 모두 맞혀야 한다(판정이 밀리지 않음)");
            Assert.AreEqual(0, allocated, "공연 중 판정이 메모리를 새로 썼다");
            Assert.Less(perFrameUs, 500, "프레임당 판정이 0.5ms를 넘는다");

            // 사람처럼: 노트마다 ±40ms 흔들려 누르고(같은 프레임에 여러 키), 누를 때마다 기록용 가까운 노트도 찾는다.
            var human = new BandPlaySession(chart, stepSec);
            var rng = new Random(5);
            var pressAt = new double[chart.Count];
            for (int i = 0; i < chart.Count; i++) pressAt[i] = human.TimeOf(chart[i]) + (rng.NextDouble() - 0.5) * 0.08;
            int next = 0;
            double sink = 0;
            before = GC.GetAllocatedBytesForCurrentThread();
            sw.Restart();
            for (double now = -0.5; now < songEnd; now += 1.0 / 60)
            {
                // 이번 프레임까지 눌린 키를 모두 판정(BandConcert가 한 프레임에 여러 키를 읽는 것과 같다).
                while (next < chart.Count && pressAt[next] <= now)
                {
                    human.Press(chart[next].Lane, now);
                    sink += human.NearestNoteTime(chart[next].Lane, now);
                    next++;
                }
                for (int lane = 0; lane < 8; lane++) if (human.IsHoldingLane(lane)) human.Release(lane, now + 1); // 홀드는 끝까지 누른 것으로
                human.Tick(now);
                human.HitSources.Clear();
                human.MissedSources.Clear();
                human.BrokenHolds.Clear();
            }
            sw.Stop();
            allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Console.WriteLine("부하: 사람처럼 치기 " + chart.Count + "노트 " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + "ms, 맞힘 " + (human.Perfect + human.Good) + ", 새 메모리 " + allocated + "바이트 (" + sink.GetHashCode() + ")");
            Assert.AreEqual(0, allocated, "누를 때 메모리를 새로 썼다");
            Assert.Greater(human.Perfect + human.Good, chart.Count * 9 / 10, "±40ms로 누른 노트는 거의 다 맞아야 한다(판정이 엉뚱한 노트를 먹지 않음)");
        }

        private static int RunAuto(BandPlaySession session, double songEnd, List<int> lanes)
        {
            int frames = 0;
            for (double now = -0.5; now < songEnd; now += 1.0 / 60)
            {
                BandAutoPlay.Step(session, now, lanes);
                session.Tick(now);
                session.HitSources.Clear();
                session.MissedSources.Clear();
                session.BrokenHolds.Clear();
                frames++;
            }
            return frames;
        }

        /// <summary>반 나누기로 바꾼 가까운 노트 찾기가 예전 방식(처음부터 훑기)과 같은 답을 낸다.</summary>
        [Test]
        public void NearestNoteTimeMatchesFullScan()
        {
            double stepSec = 0.1;
            var chart = MaxedChart(stepSec);
            var session = new BandPlaySession(chart, stepSec);
            var rng = new Random(9);
            for (int k = 0; k < 3000; k++)
            {
                double now = rng.NextDouble() * (chart[chart.Count - 1].Step * stepSec + 2) - 1;
                int lane = rng.Next(-1, 8);
                double best = double.NaN, bestDiff = double.MaxValue;
                for (int i = 0; i < chart.Count; i++)
                {
                    if (lane >= 0 && chart[i].Lane != lane) continue;
                    double t = chart[i].Step * stepSec;
                    double diff = Math.Abs(t - now);
                    if (diff < bestDiff) { bestDiff = diff; best = t; }
                }
                Assert.AreEqual(best, session.NearestNoteTime(lane, now), 1e-9, "lane " + lane + " now " + now);
            }
        }

        /// <summary>소리 자리 고르기: 빈 자리 먼저, 다음은 울린 지 오래된 음. 아직 안 울린 예약 음은 다른 길이 없을 때만 빼앗는다.</summary>
        [Test]
        public void VoiceStealNeverTakesPendingNoteWhileOthersExist()
        {
            double now = 10;
            var start = new[] { 10.1, 9.0, 10.2, 9.5 };
            var until = new[] { 10.5, 9.8, 10.6, 10.4 };
            Assert.AreEqual(1, VoiceStealRules.Pick(start, until, now, 0), "다 울린 자리(1)를 먼저 쓴다");
            until[1] = 10.3;
            Assert.AreEqual(1, VoiceStealRules.Pick(start, until, now, 0), "울리는 중인 가장 오래된 음(9.0초 시작)");
            start = new[] { 10.1, 10.15, 10.2, 10.05 };
            until = new[] { 10.5, 10.5, 10.6, 10.4 };
            Assert.AreEqual(3, VoiceStealRules.Pick(start, until, now, 0), "모두 예약 음이면 가장 먼저 울릴 것");

            // 빽빽한 반주를 흉내: 24자리에 0.25초 앞서 음을 예약할 때, 아직 안 울린 음을 빼앗는 일이 없어야 한다.
            const int voices = 24;
            start = new double[voices];
            until = new double[voices];
            int from = 0, stolenPending = 0;
            double t0 = 10; // 자리는 처음에 모두 비어 있다(끝 시각 0)
            for (int i = 0; i < 20000; i++)
            {
                double at = t0 + i * (1.0 / 40); // 초당 40음(악보 한계 32 + 반주 여유)
                double clock = at - 0.25;        // 0.25초 앞서 예약
                int v = VoiceStealRules.Pick(start, until, clock, from);
                if (start[v] > clock && until[v] > clock) stolenPending++;
                start[v] = at;
                until[v] = at + 1.2; // 긴 음 1.2초
                from = (v + 1) % voices;
            }
            Assert.AreEqual(0, stolenPending, "아직 안 울린 예약 음을 빼앗았다");
        }
    }
}
