// 역할: 음악 플레이어 규칙(MusicPlayerRules·PlayerQueue) 자동 테스트: 들을 수 있는 곡, 목록 고치기, 다음·이전 곡, 쉬는 때, 저장 왕복.
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MusicPlayerTests
    {
        private static SaveData AllOpen()
        {
            var save = new SaveData();
            BandSongUnlocks.OpenAllForTest(save);
            foreach (var id in BandSongBook.Order)
            {
                var needs = BandSongBook.Get(id).NeedsSong;
                if (needs.HasValue) save.KnownSongs.Add((int)needs.Value);
            }
            return save;
        }

        private static List<BandSongId> Library(SaveData save)
        {
            var result = new List<BandSongId>();
            MusicPlayerRules.Library(save, Language.Korean, result);
            return result;
        }

        private static readonly BandSongId[] Three = { BandSongBook.Order[0], BandSongBook.Order[1], BandSongBook.Order[2] };

        [Test]
        public void LibraryHoldsOnlyPlayableSongs()
        {
            foreach (var save in new[] { new SaveData(), AllOpen() })
            {
                var library = Library(save);
                CollectionAssert.AllItemsAreUnique(library);
                foreach (var id in library)
                {
                    Assert.IsTrue(MusicPlayerRules.IsPlayable(save, id), id + " 을(를) 틀 수 없다");
                    Assert.Greater(MusicPlayerRules.Seconds(id), 10, id + " 길이");
                }
            }
        }

        [Test]
        public void LockedAndOwnedNeverMix()
        {
            var save = new SaveData();
            var locked = BandSongBook.Order.Where(id => !BandSongBook.IsUnlocked(save, id)).ToList();
            Assert.IsNotEmpty(locked);
            Assert.IsNotEmpty(Library(save), "처음부터 들을 노래가 하나는 있어야 창이 비지 않는다");
            CollectionAssert.IsEmpty(locked.Intersect(Library(save)));
            Assert.IsFalse(MusicPlayerRules.Toggle(save, locked[0]), "잠긴 곡이 목록에 담겼다");
            Assert.IsEmpty(save.PlayerSongs);
        }

        [Test]
        public void OnlyOpenLanguageVersionsAreListed()
        {
            var save = AllOpen();
            var library = Library(save);
            CollectionAssert.DoesNotContain(library, BandSongId.StormChase, "어느 언어인지 모르는 바탕 번호");
            foreach (var v in BandSongVersions.Ready)
                Assert.AreEqual(BandSongVersions.IsOpen(save, v.Id), library.Contains(v.Id), v.Id.ToString());
        }

        [Test]
        public void EmptyListPlaysWholeLibrary()
        {
            var save = AllOpen();
            var queue = new List<BandSongId>();
            MusicPlayerRules.Queue(save, Language.Korean, queue);
            CollectionAssert.AreEqual(Library(save), queue);
            Assert.IsTrue(MusicPlayerRules.Toggle(save, queue[2]));
            var only = queue[2];
            MusicPlayerRules.Queue(save, Language.Korean, queue);
            CollectionAssert.AreEqual(new[] { only }, queue);
        }

        [Test]
        public void ListCanBeReorderedAndCleaned()
        {
            var save = AllOpen();
            var library = Library(save);
            MusicPlayerRules.Toggle(save, library[1]);
            MusicPlayerRules.AddAll(save, library);
            Assert.AreEqual(library.Count, save.PlayerSongs.Count);
            Assert.AreEqual((int)library[1], save.PlayerSongs[0], "먼저 짠 차례는 그대로");
            // 끌어다 놓기: 다른 곡 앞, 맨 뒤, 제자리.
            Assert.IsTrue(MusicPlayerRules.MoveBefore(save, library[1], library[3]));
            CollectionAssert.AreEqual(new[] { library[0], library[2], library[1], library[3] }, save.PlayerSongs.Take(4).Select(n => (BandSongId)n));
            Assert.IsFalse(MusicPlayerRules.MoveBefore(save, library[1], library[3]), "이미 그 앞이다");
            Assert.IsFalse(MusicPlayerRules.MoveBefore(save, library[1], library[1]));
            Assert.IsTrue(MusicPlayerRules.MoveBefore(save, library[1], null));
            Assert.AreEqual((int)library[1], save.PlayerSongs.Last());
            Assert.AreEqual(library.Count, save.PlayerSongs.Distinct().Count(), "옮기다 곡이 사라지거나 겹치면 안 된다");
            Assert.IsFalse(MusicPlayerRules.Toggle(save, library[1]));
            Assert.IsFalse(MusicPlayerRules.InList(save, library[1]));
        }

        [Test]
        public void InOrderWrapsAround()
        {
            var q = new PlayerQueue(n => 0);
            Assert.AreEqual(Three[0], q.Next(Three, null, PlayerMode.InOrder, false));
            Assert.AreEqual(Three[1], q.Next(Three, Three[0], PlayerMode.InOrder, true));
            Assert.AreEqual(Three[0], q.Next(Three, Three[2], PlayerMode.InOrder, true));
            Assert.AreEqual(Three[2], q.Previous(Three, Three[0], PlayerMode.InOrder));
            Assert.IsNull(q.Next(new BandSongId[0], Three[0], PlayerMode.InOrder, true));
        }

        [Test]
        public void RepeatOneRepeatsOnlyWhenTheSongEnds()
        {
            var q = new PlayerQueue(n => 0);
            Assert.AreEqual(Three[1], q.Next(Three, Three[1], PlayerMode.RepeatOne, true));
            Assert.AreEqual(Three[2], q.Next(Three, Three[1], PlayerMode.RepeatOne, false), "다음 단추는 한 곡 반복에서도 넘어간다");
        }

        /// <summary>섞기: 한 바퀴 동안 같은 곡이 두 번 나오지 않고, 바퀴가 바뀔 때도 방금 곡이 이어 나오지 않는다.</summary>
        [Test]
        public void ShufflePlaysEverySongOncePerRound()
        {
            var songs = Library(AllOpen());
            for (int seed = 0; seed < 20; seed++)
            {
                var random = new System.Random(seed);
                var q = new PlayerQueue(random.Next);
                BandSongId? now = null;
                for (int round = 0; round < 3; round++)
                {
                    var heard = new HashSet<BandSongId>();
                    for (int i = 0; i < songs.Count; i++)
                    {
                        var next = q.Next(songs, now, PlayerMode.Shuffle, true);
                        Assert.AreNotEqual(now, next);
                        Assert.IsTrue(heard.Add(next.Value), "한 바퀴에 두 번: " + next);
                        now = next;
                    }
                }
            }
        }

        [Test]
        public void RestsWheneverAnotherSoundMatters()
        {
            Assert.IsFalse(MusicPlayerRules.ShouldRest(new PlayerScene()));
            Assert.IsTrue(MusicPlayerRules.ShouldRest(new PlayerScene { SoundFocus = true }));
            Assert.IsTrue(MusicPlayerRules.ShouldRest(new PlayerScene { Story = true }));
            Assert.IsTrue(MusicPlayerRules.ShouldRest(new PlayerScene { InstrumentOut = true }));
            Assert.IsTrue(MusicPlayerRules.ShouldRest(new PlayerScene { Danger = true }));
            Assert.IsTrue(MusicPlayerRules.ShouldRest(new PlayerScene { Title = true }));
        }

        [Test]
        public void BrokenSavedNumbersAreIgnored()
        {
            var save = AllOpen();
            save.PlayerSongs.Add(9999);
            save.PlayerMode = 77;
            var list = new List<BandSongId>();
            MusicPlayerRules.Playlist(save, list);
            Assert.IsEmpty(list);
            Assert.AreEqual(PlayerMode.InOrder, MusicPlayerRules.ModeOf(save));
        }
    }
}
