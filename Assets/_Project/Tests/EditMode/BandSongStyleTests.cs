// 역할: 곡 꾸미기(무대 반주 파트 켜고 끄기) 테스트.
// 왜: 사용자 결정 — 열린 곡은 꾸밀 수 있게. 라비가 선 파트는 끌 수 없고(칠 노트가 사라지므로), 곡마다 따로 저장된다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandSongStyleTests
    {
        // 꾸미기는 게임에서 꺼 두었다(BandSongStyleRules.EnabledByDefault). 다시 켤 수 있게 규칙은 켠 채로 계속 지킨다.
        [SetUp]
        public void TurnOn() { BandSongStyleRules.Enabled = true; }

        [TearDown]
        public void PutBack() { BandSongStyleRules.Enabled = BandSongStyleRules.EnabledByDefault; }

        /// <summary>꾸미기를 숨기면 전에 꺼 둔 반주가 조용한 채 남으면 안 된다(되돌릴 창이 없으므로).</summary>
        [Test]
        public void HiddenCustomizeNeverLeavesASongQuiet()
        {
            var s = new SaveData();
            BandSongStyleRules.ToggleMute(s, BandSongId.Village, BandPart.Bass);
            BandSongStyleRules.CycleTone(s, BandSongId.Village, BandPart.Melody);
            BandSongStyleRules.Enabled = false;
            Assert.AreEqual(1f, BandSongStyleRules.StemLevel(s, BandSongId.Village, BandPart.Bass, false, 1f));
            Assert.AreEqual(0, BandSongStyleRules.MutedMask(s, BandSongId.Village));
            Assert.AreEqual(0, BandSongStyleRules.Tone(s, BandSongId.Village, BandPart.Melody));
            BandSongStyleRules.Enabled = true;
            Assert.IsTrue(BandSongStyleRules.IsMuted(s, BandSongId.Village, BandPart.Bass), "저장은 남아 있어 다시 켜면 돌아온다");
        }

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
