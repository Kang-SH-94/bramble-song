// 역할: 새로 열린 곡 표시(NewSongRules) 자동 테스트: 옛 저장, 새로 열림, 들으면 사라짐, 언어 버전, 목록 차례.
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NewSongTests
    {
        private static SaveData Prepared()
        {
            var save = new SaveData();
            NewSongRules.Prepare(save);
            return save;
        }

        private static List<BandSongId> List(SaveData save, SongGroup group, SongOrder order = SongOrder.Basic)
        {
            var names = BandSongBook.Order.Select(s => s.ToString()).ToArray();
            var result = new List<BandSongId>();
            SongFinderRules.Filter(save, save.BandFavorites, save.BandRecents, group, order, "", names.Select(n => new[] { n }).ToArray(), names, result);
            return result;
        }

        [Test]
        public void SongsAlreadyOpenInOldSaveAreNotNew()
        {
            var save = new SaveData { SongsHeard = null };
            BandSongUnlocks.OpenAllForTest(save);
            Assert.IsTrue(SaveMigrator.Migrate(save));
            Assert.AreEqual(0, NewSongRules.Count(save), "준비하기 전에는 아무 곡도 NEW가 아니다");
            Assert.IsTrue(NewSongRules.Prepare(save));
            Assert.AreEqual(0, NewSongRules.Count(save));
            foreach (var v in BandSongVersions.Ready) Assert.IsFalse(NewSongRules.IsNew(save, v.Id), v.Id.ToString());
            Assert.IsFalse(NewSongRules.Prepare(save), "두 번째부터는 아무것도 하지 않는다");
        }

        [Test]
        public void OpenedSongIsNewUntilHeardAndComesFirst()
        {
            var save = Prepared();
            Assert.AreEqual(0, NewSongRules.Count(save));
            BandSongUnlocks.OpenAllForTest(save);
            var opened = BandSongId.LouderStars;
            Assert.IsTrue(NewSongRules.IsNew(save, opened));
            foreach (var id in BandSongBook.Order) if (id != opened) NewSongRules.Hear(save, id);
            Assert.AreEqual(opened, List(save, SongGroup.All)[0]);
            CollectionAssert.AreEqual(new[] { opened }, List(save, SongGroup.New));
            var byName = List(save, SongGroup.All, SongOrder.Name); // 고른 순서는 건드리지 않는다
            CollectionAssert.AreEqual(byName.OrderBy(s => s.ToString(), System.StringComparer.Ordinal), byName);
            Assert.IsTrue(NewSongRules.Hear(save, opened));
            Assert.IsFalse(NewSongRules.Hear(save, opened));
            Assert.AreEqual(0, NewSongRules.Count(save));
            Assert.AreEqual(0, List(save, SongGroup.New).Count);
        }

        [Test]
        public void LockedSongIsNeverNew()
        {
            var save = Prepared();
            foreach (var id in BandSongBook.Order)
                if (!BandSongBook.IsUnlocked(save, id)) Assert.IsFalse(NewSongRules.IsNew(save, id), id.ToString());
        }

        [Test]
        public void HearingOneLanguageLeavesOthersNew()
        {
            var save = Prepared();
            save.StormHawkTamed = true;
            Assert.IsTrue(StormQuestRules.OpenSongs(save, Language.Korean));
            Assert.IsTrue(NewSongRules.IsNew(save, BandSongId.StormChase));
            NewSongRules.Hear(save, BandSongId.StormChaseKorean);
            Assert.IsFalse(NewSongRules.IsNew(save, BandSongId.StormChase), "곡 카드의 NEW는 떨어진다");
            Assert.IsFalse(NewSongRules.IsNew(save, BandSongId.StormChaseKorean));
            Assert.IsTrue(NewSongRules.IsNew(save, BandSongId.StormChaseJapanese));
            Assert.IsTrue(NewSongRules.IsNew(save, BandSongId.StormChaseEnglish));
        }
    }
}
