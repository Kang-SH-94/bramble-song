// 역할: 곡 고르기 창 규칙(SongFinderRules) 자동 테스트: 분위기 빠짐, 묶음, 순서, 하트·최근, 저장 왕복.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SongFinderTests
    {
        private static readonly string[] Names = BandSongBook.Order.Select(s => s.ToString()).ToArray();
        private static readonly string[][] Words = Names.Select(n => new[] { n, "word" }).ToArray();

        private static List<BandSongId> Run(SaveData save, SongGroup group, SongOrder order = SongOrder.Basic, string query = "")
        {
            var result = new List<BandSongId>();
            SongFinderRules.Filter(save, save.BandFavorites, save.BandRecents, group, order, query, Words, Names, result);
            return result;
        }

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

        [Test]
        public void EverySongHasMood()
        {
            foreach (var id in BandSongBook.Order) Assert.IsTrue(SongFinderRules.MoodOf(id).HasValue, id + " 분위기가 없다");
            Assert.AreEqual(SongFinderRules.MoodOf(BandSongId.StormChase), SongFinderRules.MoodOf(BandSongId.StormChaseKorean));
        }

        /// <summary>새 곡을 넣고 그림을 빠뜨리면 카드가 회색 칸으로 남는다.</summary>
        [Test]
        public void EverySongHasPicture()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            foreach (var id in BandSongBook.Order)
            {
                string file = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Songs", "Resources", "SongArt", id.ToString().ToLowerInvariant() + ".bytes");
                Assert.IsTrue(File.Exists(file), "곡 그림이 없다: " + file);
            }
        }

        [Test]
        public void LockedSongsNeverShow()
        {
            // 하트를 켜 두거나 최근에 친 곡이거나 이름을 정확히 쳐도, 안 열린 곡은 목록에 나오지 않는다.
            var save = new SaveData();
            foreach (var id in BandSongBook.Order) { save.BandFavorites.Add((int)id); save.BandRecents.Add((int)id); }
            CollectionAssert.AreEqual(BandSongBook.Order.Where(id => BandSongBook.IsUnlocked(save, id)).ToList(), Run(save, SongGroup.All));
            for (int g = 0; g < SongFinderRules.GroupCount; g++)
                Assert.IsTrue(Run(save, (SongGroup)g).All(id => BandSongBook.IsUnlocked(save, id)), ((SongGroup)g).ToString());
            Assert.IsFalse(BandSongBook.IsUnlocked(save, BandSongId.StormChase));
            Assert.IsEmpty(Run(save, SongGroup.All, SongOrder.Basic, "stormch"));
            Assert.AreEqual(BandSongBook.Order.Length, Run(AllOpen(), SongGroup.All).Count);
        }

        [Test]
        public void FavoriteTogglesAndUsesBaseSong()
        {
            var save = AllOpen();
            Assert.IsTrue(SongFinderRules.ToggleFavorite(save.BandFavorites, BandSongId.StormChaseJapanese));
            CollectionAssert.AreEqual(new[] { BandSongId.StormChase }, Run(save, SongGroup.Favorite));
            Assert.IsFalse(SongFinderRules.ToggleFavorite(save.BandFavorites, BandSongId.StormChase));
            Assert.IsEmpty(Run(save, SongGroup.Favorite));
        }

        [Test]
        public void RecentIsNewestFirstWithoutRepeats()
        {
            var save = AllOpen();
            foreach (var id in BandSongBook.Order) SongFinderRules.AddRecent(save.BandRecents, id);
            SongFinderRules.AddRecent(save.BandRecents, BandSongId.Village);
            SongFinderRules.AddRecent(save.BandRecents, BandSongId.Echo);
            SongFinderRules.AddRecent(save.BandRecents, BandSongId.Village);
            var list = Run(save, SongGroup.Recent);
            Assert.AreEqual(SongFinderRules.RecentKeep, list.Count);
            Assert.AreEqual(BandSongId.Village, list[0]);
            Assert.AreEqual(BandSongId.Echo, list[1]);
            Assert.AreEqual(list.Count, list.Distinct().Count());
        }

        [Test]
        public void ClearedCountsAnyVersionButNotFailures()
        {
            var save = AllOpen();
            BandRecords.Submit(save, new BandResult { Song = BandSongId.Village, Failed = true, Score = 100 });
            Assert.Contains(BandSongId.Village, Run(save, SongGroup.NotCleared));
            BandRecords.Submit(save, new BandResult { Song = BandSongId.StormChaseEnglish, Score = 100 });
            Assert.IsFalse(Run(save, SongGroup.NotCleared).Contains(BandSongId.StormChase));
        }

        [Test]
        public void OrdersAndSearch()
        {
            var save = AllOpen();
            var slow = Run(save, SongGroup.All, SongOrder.SlowFirst).Select(id => BandSongBook.Get(id).FeltBpm).ToList();
            CollectionAssert.IsOrdered(slow);
            var names = Run(save, SongGroup.All, SongOrder.Name).Select(id => id.ToString()).ToList();
            CollectionAssert.AreEqual(names.OrderBy(n => n, System.StringComparer.Ordinal), names);
            CollectionAssert.AreEqual(new[] { BandSongId.StormChase }, Run(save, SongGroup.All, SongOrder.Basic, "stormch"));
        }

        [Test]
        public void OldSaveWithoutListsLoads()
        {
            var save = new SaveData { BandFavorites = null, BandRecents = null };
            SaveMigrator.Migrate(save);
            Assert.IsNotNull(save.BandFavorites);
            Assert.IsNotNull(save.BandRecents);
        }
    }
}
