// 역할: 새 노래를 처음부터 좋아하는 곡에 넣는 규칙(StarterHearts)을 검사한다. 끈 하트가 되살아나지 않는지가 가장 중요하다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StarterHeartsTests
    {
        private bool before;

        // 하트는 테스터 버전에서만 넣는다. 에디터 메뉴로 꺼 두었어도 규칙은 켠 채로 검사한다.
        [SetUp] public void TurnOn() { before = TesterMode.On; TesterMode.Set(true); }
        [TearDown] public void PutBack() { TesterMode.Set(before); }

        [Test]
        public void EveryRecordedSongStartsWithAHeart()
        {
            if (!StarterHearts.Enabled) Assert.Ignore("새 노래 하트를 꺼 두었다");
            var hearts = new List<int>();
            Assert.IsTrue(StarterHearts.Give(hearts, new List<int>()));
            foreach (var id in new[] { BandSongId.FirstStage, BandSongId.LouderStars, BandSongId.HarpMedley, BandSongId.StormChase })
                CollectionAssert.Contains(hearts, (int)id, id.ToString());
            CollectionAssert.DoesNotContain(hearts, (int)BandSongId.MoonLullaby); // 아직 옛 곡
            CollectionAssert.AllItemsAreUnique(hearts);
        }

        [Test]
        public void HeartsTurnedOffStayOff()
        {
            if (!StarterHearts.Enabled) Assert.Ignore("새 노래 하트를 꺼 두었다");
            var hearts = new List<int>();
            var given = new List<int>();
            StarterHearts.Give(hearts, given);
            SongFinderRules.ToggleFavorite(hearts, BandSongId.FirstStage);
            Assert.IsFalse(StarterHearts.Give(hearts, given));
            CollectionAssert.DoesNotContain(hearts, (int)BandSongId.FirstStage);
        }

        [Test]
        public void SongsAddedLaterJoinWithoutTouchingOthers()
        {
            if (!StarterHearts.Enabled) Assert.Ignore("새 노래 하트를 꺼 두었다");
            var hearts = new List<int>();
            var given = new List<int>();
            StarterHearts.Give(hearts, given);
            hearts.Clear();
            given.Remove((int)BandSongId.RoundSong); // 이번 업데이트에 새로 들어온 곡인 셈
            Assert.IsTrue(StarterHearts.Give(hearts, given));
            CollectionAssert.AreEqual(new[] { (int)BandSongId.RoundSong }, hearts);
        }

        [Test]
        public void HeartsPlayerAlreadyHadAreKeptOnce()
        {
            if (!StarterHearts.Enabled) Assert.Ignore("새 노래 하트를 꺼 두었다");
            var hearts = new List<int> { (int)BandSongId.MoonLullaby, (int)BandSongId.LouderStars };
            StarterHearts.Give(hearts, new List<int>());
            CollectionAssert.Contains(hearts, (int)BandSongId.MoonLullaby);
            CollectionAssert.AllItemsAreUnique(hearts);
        }
    }
}
