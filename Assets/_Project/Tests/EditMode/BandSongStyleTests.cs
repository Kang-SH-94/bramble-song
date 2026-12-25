// 역할: 곡 꾸미기(무대 반주 파트 켜고 끄기) 테스트.
// 왜: 사용자 결정 — 열린 곡은 꾸밀 수 있게. 라비가 선 파트는 끌 수 없고(칠 노트가 사라지므로), 곡마다 따로 저장된다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandSongStyleTests
    {
        [Test]
        public void MutingAnEmptyPartSilencesOnlyThatSong()
        {
            var s = new SaveData();
            Assert.AreEqual(1f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Bass, false, 1f));
            Assert.IsTrue(BandSongStyleRules.ToggleMute(s, BandSongId.Village, BandPart.Bass));
            Assert.AreEqual(0f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Bass, false, 1f));
            Assert.AreEqual(0.3f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Melody, false, 0.3f), "다른 파트는 그대로");
            Assert.AreEqual(1f, BandSongStyleRules.StemLevel(s, BandSongId.MoonLullaby, BandPart.Bass, false, 1f), "다른 곡은 그대로");
            Assert.IsFalse(BandSongStyleRules.ToggleMute(s, BandSongId.Village, BandPart.Bass), "다시 누르면 켜짐");
            Assert.AreEqual(1f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Bass, false, 1f));
        }

        [Test]
        public void SeatedPartAlwaysPlays()
        {
            var s = new SaveData();
            BandSongStyleRules.ToggleMute(s, BandSongId.Village, BandPart.Rhythm);
            Assert.AreEqual(1f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Rhythm, true, 1f));
        }

        [Test]
        public void OnlyOpenScoreSongsCanBeCustomized()
        {
            var s = new SaveData();
            Assert.IsFalse(BandSongStyleRules.CanCustomize(s, BandSongId.Festival), "녹음 곡은 열려 있어도 꾸미지 않는다(12-22 사용자 결정)");
            Assert.IsTrue(BandSongStyleRules.CanCustomize(s, BandSongId.Village), "마을 노래도 완성곡이 되어(12-22) 갈래가 있다");
            Assert.IsFalse(BandSongStyleRules.CanCustomize(s, BandSongId.MoonLullaby), "아직 안 열린 곡");
        }

        [Test]
        public void OldSaveGetsEmptyStyleList()
        {
            var old = new SaveData { BandSongStyles = null };
            old.BuildingLevels = new System.Collections.Generic.List<int> { 1, 0, 0, 1, 0, 0 };
            SaveMigrator.Migrate(old);
            Assert.IsNotNull(old.BandSongStyles);
            Assert.AreEqual(0, BandSongStyleRules.MutedMask(old, BandSongId.Village));
        }
    }
}
