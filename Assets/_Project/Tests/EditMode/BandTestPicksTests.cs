// 역할: 공연 테스트가 마지막에 고른 값을 그대로 되살리는지 자동 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandTestPicksTests
    {
        [Test]
        public void PicksComeBackAsTheyWere()
        {
            foreach (int speed in BandNoteSpeed.Steps)
                for (int key = 0; key < BandChart.KeyPicks.Length; key++)
                {
                    var saved = new List<int>();
                    new BandTestPicks { NoteSpeed = speed, Difficulty = (int)BandDifficulty.Hard, KeyPick = key, Song = BandSongId.StormChaseJapanese, FullSongs = key == 1 }.Write(saved);
                    var p = BandTestPicks.Read(saved);
                    Assert.AreEqual(speed, p.NoteSpeed);
                    Assert.AreEqual((int)BandDifficulty.Hard, p.Difficulty);
                    Assert.AreEqual(key, p.KeyPick);
                    Assert.AreEqual(key == 1, p.FullSongs);
                    Assert.AreEqual(BandSongId.StormChaseJapanese, p.Song, "언어 버전까지 기억해야 한다");
                }
        }

        [Test]
        public void MissingOrUnknownValuesFallBackToDefaults()
        {
            Assert.AreEqual(BandTestPicks.Default, BandTestPicks.Read(new List<int>()));
            Assert.AreEqual(BandTestPicks.Default, BandTestPicks.Read(new List<int> { 123, 99, 5, 99999 }));
            Assert.IsTrue(BandTestPicks.Default.FullSongs, "곡 길이는 전체가 처음");
            Assert.IsTrue(BandTestPicks.Read(new List<int> { 100, 1, 4, (int)BandSongId.Village, 0 }).FullSongs, "처음 값이 짧게이던 때 적힌 0은 고른 것이 아니다");
            Assert.AreEqual(150, BandTestPicks.Read(new List<int> { 150 }).NoteSpeed);
        }
    }
}
