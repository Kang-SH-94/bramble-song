// 역할: 곡 빠르기(꾸미기 5단계, 100% 넘는 단계 포함)를 바꿔도 소리·박 시계·판정·노트 낙하가 어긋나지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 사용자 요청(12-17): "곡 빠르기를 100%보다 더 올릴 수 있게, 싱크 버그 안 뜨게".
// 보는 것: ① 빠르기를 바꾼 곡(BandScoreVariant.Make)의 박 길이 = 공연 박 시계(BandConcert의 baseStepSec)
//          ② 곡 끝까지 모든 음의 소리 시각 = 노트 판정 시각(누적 어긋남 0) ③ 갈래 소리 길이 = 공연 길이
//          ④ 빠르기 × "빠르게 도전"에서도 음악 위치 맞추기(BandMusicSync)가 엉뚱하게 옮기지 않음
//          ⑤ 가장 빠른 조합에서도 카운트 중 노트가 안 보이고, 악보 한계에 거의 안 깎임.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandTempoSyncTests
    {
        private static List<MonsterInstance> OnePerPart()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == part) { members.Add(new MonsterInstance { SpeciesId = spec.Id }); break; }
            return members;
        }

        [Test]
        public void TempoStepsAreAboveAndBelowNormal()
        {
            Assert.AreEqual(8, BandTempo.Count);
            double prev = 0;
            foreach (int t in BandTempo.DisplayOrder)
            {
                Assert.Greater(BandTempo.Scale(t), prev, "화면 순서는 느린 것부터");
                prev = BandTempo.Scale(t);
            }
            Assert.AreEqual(1.0, BandTempo.Scale(BandTempo.Normal));
            Assert.AreEqual(1.5, BandTempo.Scale(BandTempo.Fastest));
            Assert.AreEqual(BandTempo.MaxScale, BandTempo.Scale(BandTempo.Triple), "사용자 요청: 300%까지");
            Assert.AreEqual(BandTempo.MaxCombined, BandTempo.CombinedScale(BandTempo.Triple, 1.5), "300% 곡 + 빠르게 도전도 3배를 넘지 않는다");
            Assert.Greater(BandTempo.Scale(BandTempo.Faster), 1.15);
            Assert.AreEqual(BandTempo.Normal, BandTempo.Clamp(99), "모르는 값(옛 저장·잘못된 값)은 보통");
        }

        /// <summary>모든 완성곡 × 모든 빠르기: 소리(그린 갈래)의 음 시각과 노트 판정 시각이 곡 끝까지 똑같다.</summary>
        [Test]
        public void VariantAudioAndJudgeClockStayLockedToTheEnd()
        {
            var members = OnePerPart();
            var notes = new List<BandNote>();
            int songs = 0;
            foreach (var id in BandSongBook.Order)
            {
                var sc = BandScoreBook.Get(id);
                if (sc == null) continue;
                songs++;
                var song = BandSongBook.Get(id);
                for (int t = 0; t < BandTempo.Count; t++)
                {
                    var v = BandScoreVariant.Make(sc, t, null);
                    // BandConcert.StartRun과 같은 식: 박 시계 칸 길이.
                    double baseStepSec = song.StepSeconds / BandTempo.Scale(t);
                    double audioStepSec = v.Song.SecondsPerBeat / BandSongBook.StepsPerBeat;
                    Assert.AreEqual(audioStepSec, baseStepSec, 1e-12, id + " 빠르기 " + t + ": 소리 칸 길이와 박 시계 칸 길이가 다르다");

                    // 모든 음: 소리 시각(박 × 60/BPM, Mixer와 같은 식)과 노트 시각(칸 × 칸 길이)의 차이. 곡 끝까지 쌓여도 0이어야 한다.
                    double worst = 0;
                    foreach (var kv in v.Parts)
                        foreach (var part in kv.Value)
                            foreach (var n in part.Notes)
                            {
                                double audio = n.Beat * v.Song.SecondsPerBeat;
                                double judge = n.Beat * BandSongBook.StepsPerBeat * baseStepSec;
                                worst = Math.Max(worst, Math.Abs(audio - judge));
                            }
                    Assert.Less(worst, 1e-6, id + " 빠르기 " + t + ": 곡 뒤로 갈수록 소리와 판정이 벌어진다");

                    // 박 위치는 그대로라 악보(치는 노트)는 빠르기와 상관없이 같다.
                    BandScoreBook.ToNotes(sc, members, notes);
                    var plain = new List<double>();
                    foreach (var n in notes) plain.Add(n.Step);
                    BandScoreBook.ToNotes(v, members, notes);
                    Assert.AreEqual(plain.Count, notes.Count, id + " 빠르기 " + t);
                    for (int i = 0; i < notes.Count; i++) Assert.AreEqual(plain[i], notes[i].Step, id + " 빠르기 " + t);

                    // 갈래 소리 한 바퀴 길이(샘플 단위로 반올림)와 공연 곡 길이가 한 샘플 안에서 같다.
                    double audioLen = (double)Mixer.LoopFrames(v.Song.LengthBeats, v.Song.Bpm) / SoundMath.SampleRate;
                    double judgeLen = v.Song.LengthBeats * BandSongBook.StepsPerBeat * baseStepSec;
                    Assert.Less(Math.Abs(audioLen - judgeLen), 1.0 / SoundMath.SampleRate + 1e-9, id + " 빠르기 " + t + ": 갈래 길이");
                }
            }
            Assert.Greater(songs, 0);
        }

        /// <summary>가장 빠른 빠르기 × "빠르게 도전": 갈래를 빨리 틀어도(재생 배율) 음악 위치 맞추기가 맞는 곳에서 움직이지 않는다.</summary>
        [Test]
        public void MusicSyncHoldsAtFastestRate()
        {
            double rate = BandModifiers.Tempo((int)BandModifier.Fast); // 갈래 재생 배율(BandConcert.stemRate)
            var sync = new BandMusicSync();
            double startClock = 0; // BandConcert.startClock처럼 옮긴 양이 쌓인다
            double worst = 0;
            // 60fps로 3분. 갈래 위치는 소리 버퍼(1024샘플) 단위 계단으로 오른다(실제 timeSamples처럼). 음악은 제때 시작했다.
            const int buffer = 1024;
            for (double t = 0; t < 180; t += 1.0 / 60)
            {
                double clipSamples = Math.Floor(t * rate * SoundMath.SampleRate / buffer) * buffer;
                double clipSec = clipSamples / SoundMath.SampleRate;
                startClock -= sync.Measure(t - startClock, clipSec / rate);
                worst = Math.Max(worst, Math.Abs(startClock));
            }
            // 버퍼 한 칸(빠른 재생이면 그만큼 짧다)보다 크게 끌려가면 안 된다. 곡이 길어도 쌓이지 않는다.
            Assert.Less(worst, (double)buffer / SoundMath.SampleRate, "버퍼 계단 흔들림 때문에 박 시계가 끌려갔다: " + worst);

            // 실제로 음악이 40ms 늦게 시작한 경우에는 박 시계가 음악 쪽으로 따라간다.
            sync.Reset();
            double clock = 0; // 박 시계 시작점 보정(BandConcert.startClock -= move)
            for (double t = 0; t < 10; t += 1.0 / 60)
            {
                double song = t - clock;
                double clipSec = Math.Max(0, (t - 0.04) * rate);
                clock -= sync.Measure(song, clipSec / rate); // BandConcert와 같이 startClock -= move (song = t - startClock)
            }
            Assert.AreEqual(0.04, clock, 0.012, "늦게 시작한 음악을 박 시계가 따라가야 한다");
        }

        /// <summary>가장 빠른 조합(아주 빠르게 × 빠르게 도전, 마스터)에서도 카운트 중 노트가 안 보이고, 악보 한계에 거의 깎이지 않는다.</summary>
        [Test]
        public void FastestComboKeepsCountInAndChart()
        {
            var members = OnePerPart();
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            var raw = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
            {
                if (BandScoreBook.Get(id) == null) continue;
                var song = BandSongBook.Get(id);
                int mods = (int)BandModifier.Fast;
                // 10% 깎임 검사는 예전 가장 빠른 조합(아주 빠르게 150% × 빠르게 도전)에 둔다. 200% 넘는 단계는 고수용이라 깎임을 받아들인다
                // (규칙 바뀜: 사용자 12-20 요청으로 300%까지 늘림). 카운트 중 노트 검사는 아래 FastestTempoKeepsCountIn이 3배에서 본다.
                double stepSec = song.StepSeconds / BandTempo.CombinedScale(BandTempo.Fastest, BandModifiers.Tempo(mods));
                BandConcertChart.Build(song, members, BandDifficulty.Master, mods, stepSec, 0, -1, -1, notes, chart);
                // 한계 다듬기 전 악보(같은 길): 얼마나 깎였는지 본다.
                BandScoreBook.ToNotes(BandScoreBook.Get(id), members, notes);
                BandChart.Build(song, notes, members, BandDifficulty.Master, raw);
                BandModifiers.Apply(mods, 8, raw);
                BandConcertChart.DropDuringCountIn(raw, stepSec, 0);
                Assert.GreaterOrEqual(chart.Count, raw.Count * 0.9, id + ": 가장 빠른 조합에서 노트가 10% 넘게 깎였다 " + chart.Count + "/" + raw.Count);
                double beat = stepSec * BandSongBook.StepsPerBeat;
                for (double now = -BandCountIn.Beats * beat; now < 0; now += 0.01)
                    foreach (var n in chart)
                        Assert.IsFalse(BandCountIn.IsOnScreen(n.Step * stepSec, now), id + ": 카운트 중 노트가 보인다");
            }
        }
    
        /// <summary>300%(실제 3배)에서도 카운트(4·3·2·1) 중에는 노트가 화면에 보이지 않는다(작업 규칙: 카운트 중 노트 금지).</summary>
        [Test]
        public void FastestTempoKeepsCountIn()
        {
            var members = OnePerPart();
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
            {
                if (BandScoreBook.Get(id) == null) continue;
                var song = BandSongBook.Get(id);
                int mods = (int)BandModifier.Fast;
                double stepSec = song.StepSeconds / BandTempo.CombinedScale(BandTempo.Triple, BandModifiers.Tempo(mods));
                BandConcertChart.Build(song, members, BandDifficulty.Master, mods, stepSec, 0, -1, -1, notes, chart);
                Assert.Greater(chart.Count, 0, id + ": 3배에서 노트가 하나도 없다");
                double beat = stepSec * BandSongBook.StepsPerBeat;
                for (double now = -BandCountIn.Beats * beat; now < 0; now += 0.01)
                    foreach (var n in chart)
                        Assert.IsFalse(BandCountIn.IsOnScreen(n.Step * stepSec, now), id + ": 카운트 중 노트가 보인다");
            }
        }
    }
}
