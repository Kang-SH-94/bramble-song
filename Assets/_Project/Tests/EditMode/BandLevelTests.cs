// 역할: 공연곡 난이도 단계(BandLevelRules, BandLevels) 자동 테스트. 모든 곡에 단계가 매겨지고, 실제로 쳐 본 결과와 차례가 맞는지 본다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandLevelTests
    {
        private static int Level(BandSongId id, BandDifficulty d, int keys = 4) { return BandLevels.Of(id, d, keys, false); }

        // 고른 간격으로 이어지는 악보(칸 하나 = 1초)
        private static List<BandChartNote> Even(double perSecond, double seconds, int lanes = 4)
        {
            var list = new List<BandChartNote>();
            for (int i = 0; i < perSecond * seconds; i++) list.Add(new BandChartNote { Step = i / perSecond, Lane = i % lanes });
            return list;
        }

        private static double Load(List<BandChartNote> chart, int keys = 4) { return BandLevelRules.LoadOf(chart, keys, 1); }

        /// <summary>새 곡을 넣어도 저절로 단계가 매겨지고, 한 곡 안에서는 이름 차례(쉬움 &lt; 보통 &lt; 어려움 &lt; 마스터)대로 오른다.</summary>
        [Test]
        public void EverySongRisesWithItsDifficultyName([Values(4, 6, 8)] int keys)
        {
            foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
                for (int d = 1; d < BandChart.DifficultyCount; d++)
                {
                    int low = Level(id, (BandDifficulty)(d - 1), keys), high = Level(id, (BandDifficulty)d, keys);
                    string name = id + " " + (BandDifficulty)d + " " + keys + "키";
                    Assert.LessOrEqual(low, high, name); // 노트 차이가 작은 곡(편지 6키 어려움·마스터)은 같은 단계일 수 있다
                    Assert.Less(BandLevels.LoadOf(id, (BandDifficulty)(d - 1), keys, false), BandLevels.LoadOf(id, (BandDifficulty)d, keys, false), name);
                    Assert.IsTrue(low >= BandLevelRules.Min && high <= BandLevelRules.Max);
                }
        }

        /// <summary>키 개수도 난이도다: 같은 곡·같은 난이도라도 키가 늘면 단계가 내려가지 않고, 어려움부터는 8키가 4키보다 꼭 높다(꼭대기 단계 제외).</summary>
        [Test]
        public void MoreKeysAreHarder()
        {
            foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    int four = Level(id, (BandDifficulty)d), six = Level(id, (BandDifficulty)d, 6), eight = Level(id, (BandDifficulty)d, 8);
                    Assert.IsTrue(four <= six && six <= eight, id + " " + (BandDifficulty)d);
                    if (d >= (int)BandDifficulty.Hard && four < BandLevelRules.Max) Assert.Less(four, eight, id + " " + (BandDifficulty)d);
                }
        }

        /// <summary>실제로 친 기록(12-26, 11판)에서 누름이 더 흔들린 쪽이 더 높게 나와야 한다.</summary>
        [Test]
        public void LevelsFollowRealPlays()
        {
            int stage = Level(BandSongId.FirstStage, BandDifficulty.Hard);
            Assert.Less(Level(BandSongId.AcornHideSeek, BandDifficulty.Normal), Level(BandSongId.FluteMedley, BandDifficulty.Hard));
            Assert.Less(Level(BandSongId.FluteMedley, BandDifficulty.Hard), stage);
            Assert.Less(stage, Level(BandSongId.StormChaseJapanese, BandDifficulty.Hard));
            Assert.Less(stage, Level(BandSongId.FirstStage, BandDifficulty.Master));
        }

        [Test]
        public void MoreNotesPerSecondAreHarder()
        {
            Assert.Less(Load(Even(2, 90)), Load(Even(3, 90)));
            Assert.AreEqual(3, Load(Even(3, 90)), 0.15, "고른 악보는 1초 노트 수가 거의 그대로 나온다");
        }

        [Test]
        public void CrowdedPartCountsEvenWhenAverageIsSame()
        {
            var crowded = new List<BandChartNote>();
            for (int i = 0; i < 90; i++) crowded.Add(new BandChartNote { Step = i / 1.5, Lane = i % 4 });
            for (int i = 0; i < 90; i++) crowded.Add(new BandChartNote { Step = 60 + i / 3.0, Lane = i % 4 });
            Assert.Greater(Load(crowded), Load(Even(2, 90)));
        }

        [Test]
        public void ExtraFingerWorkAddsALittle()
        {
            double plain = Load(Even(4, 90));
            Assert.Greater(Load(Even(4, 90, 1)), plain, "한 손가락 연타");
            var held = Even(4, 90);
            for (int i = 0; i < held.Count; i += 8) { var n = held[i]; n.HoldSteps = 1; held[i] = n; }
            Assert.Greater(Load(held), plain, "누른 채 다른 노트");
            var uneven = Even(4, 90);
            for (int i = 1; i < uneven.Count; i += 2) { var n = uneven[i]; n.Step += 0.08; uneven[i] = n; }
            Assert.Greater(Load(uneven), plain, "들쭉날쭉한 박자");
            Assert.Greater(Load(Even(4, 90), 8), plain, "키가 많음");
            Assert.Less(Load(uneven), plain * 1.15, "덤은 노트 수보다 작게");
        }

        [Test]
        public void EmptyChartIsLowestLevel()
        {
            Assert.AreEqual(BandLevelRules.Min, BandLevelRules.LevelOf(Load(new List<BandChartNote>())));
        }

        /// <summary>한 프레임에 한 곡만 잰다: 곡 고르기 창이 열릴 때 멈칫하지 않게.</summary>
        [Test]
        public void AskMeasuresOnlyOnePerFrame()
        {
            int a = BandLevels.Ask(BandSongId.Wind, BandDifficulty.Hard, 8, true, 900001);
            Assert.Greater(a, 0); // 짧은 버전이 없는 곡의 '짧게' 칸은 다른 테스트가 재지 않는다
            Assert.AreEqual(0, BandLevels.Ask(BandSongId.Echo, BandDifficulty.Hard, 8, true, 900001));
            Assert.AreEqual(a, BandLevels.Ask(BandSongId.Wind, BandDifficulty.Hard, 8, true, 900001));
            Assert.Greater(BandLevels.Ask(BandSongId.Echo, BandDifficulty.Hard, 8, true, 900002), 0);
        }

        /// <summary>곡 난이도(1~5)는 곡마다 하나이고, 직접 쳐 본 느낌의 차례와 맞는다: 편지 &lt; 마을 축제 &lt; 첫 무대 &lt; 폭풍 추격 노래.</summary>
        [Test]
        public void SongGradeOrdersSongsByHowBusyTheyAre()
        {
            int letter = BandLevels.GradeOf(BandSongId.UnsentLetter), festival = BandLevels.GradeOf(BandSongId.Festival), stage = BandLevels.GradeOf(BandSongId.FirstStage), storm = BandLevels.GradeOf(BandSongId.StormChaseKorean);
            Assert.IsTrue(letter < festival && festival < stage && stage < storm);
            Assert.AreEqual(SongGradeRules.Min, letter);
            Assert.AreEqual(SongGradeRules.Max, storm);
        }

        /// <summary>한 난이도에서만 튀는 곡이 없어야 곡 난이도 하나로 말할 수 있다: 난이도마다 잰 배수가 곡 평균에서 크게 벗어나지 않는다.</summary>
        [Test]
        public void NoSongIsHardOnlyInOneDifficulty()
        {
            foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
            {
                var loads = new double[BandChart.DifficultyCount];
                for (int d = 0; d < loads.Length; d++) loads[d] = BandLevels.LoadOf(id, (BandDifficulty)d, SongGradeRules.Keys, false);
                double all = SongGradeRules.RatioOf(loads);
                for (int d = 0; d < loads.Length; d++) Assert.AreEqual(1, loads[d] / SongGradeRules.UsualOf(d) / all, 0.3, id + " " + (BandDifficulty)d);
            }
        }
    }
}
