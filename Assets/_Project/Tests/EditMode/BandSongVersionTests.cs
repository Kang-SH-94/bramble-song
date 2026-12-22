// 역할: 노래 언어 버전(BandSongVersions)의 여는 순서·고르기·기록 나누기·옛 저장을 지키는 테스트.
// 붙이는 곳: 없음 (Unity Test Runner EditMode / tests/LogicTests).
// 표를 직접 넣어 검사한다: 녹음 파일이 몇 개 들어와 있든 규칙은 같아야 한다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public sealed class BandSongVersionTests
    {
        private const BandSongId Storm = BandSongId.StormChase, Ko = BandSongId.StormChaseKorean, Ja = BandSongId.StormChaseJapanese,
            Zh = BandSongId.StormChaseChinese, En = BandSongId.StormChaseEnglish;

        private static List<BandSongVersion> Have(params BandSongId[] ids)
        {
            var list = new List<BandSongVersion>();
            foreach (var v in BandSongVersions.Table) if (System.Array.IndexOf(ids, v.Id) >= 0) list.Add(v);
            return list;
        }

        private static BandResult Clear(BandSongId song, BandRank rank = BandRank.B, bool failed = false)
        {
            return new BandResult { Song = song, Difficulty = BandDifficulty.Easy, Rank = rank, Failed = failed, Score = 700000 };
        }

        [TestCase(Language.Korean, BandSongId.StormChaseKorean)]
        [TestCase(Language.English, BandSongId.StormChaseEnglish)]
        [TestCase(Language.Japanese, BandSongId.StormChaseJapanese)]
        [TestCase(Language.ChineseSimplified, BandSongId.StormChaseChinese)]
        public void FirstVersionFollowsGameLanguageAndOnlyItOpens(Language language, BandSongId expected)
        {
            var save = new SaveData();
            var have = Have(Ko, Ja, Zh, En);
            Assert.AreEqual(expected, BandSongVersions.Ensure(save, Storm, language, true, have));
            Assert.AreEqual(1, BandSongVersions.Find(save, Storm).Opened.Count);
            var choices = new List<BandSongId>();
            BandSongVersions.Choices(save, Storm, have, choices);
            Assert.AreEqual(0, choices.Count, "하나만 열렸을 때는 고르는 칸이 없다");
        }

        [Test]
        public void MissingLanguageStartsWithTheFirstOneWeHave()
        {
            Assert.AreEqual(Ko, BandSongVersions.Ensure(new SaveData(), Storm, Language.English, true, Have(Ko, Ja, Zh)));
            Assert.AreEqual(Ja, BandSongVersions.Ensure(new SaveData(), Storm, Language.English, true, Have(Ja)));
            Assert.AreEqual(Storm, BandSongVersions.Ensure(new SaveData(), Storm, Language.English, true, Have()), "버전이 하나도 없으면 원래 곡");
        }

        [Test]
        public void ChangingGameLanguageKeepsTheOpenedVersion()
        {
            var save = new SaveData();
            var have = Have(Ko, Ja, Zh, En);
            BandSongVersions.Ensure(save, Storm, Language.Japanese, true, have);
            Assert.AreEqual(Ja, BandSongVersions.Ensure(save, Storm, Language.Korean, true, have));
            Assert.AreEqual(1, BandSongVersions.Find(save, Storm).Opened.Count);
        }

        [Test]
        public void EventOpensAllTheRestAtOnceAndKeepsThePick()
        {
            var save = new SaveData();
            var have = Have(Ko, Ja, Zh, En);
            BandSongVersions.Ensure(save, Storm, Language.Japanese, true, have);
            Assert.IsFalse(BandSongVersions.Pick(save, Ko), "이벤트 전에는 고를 수 없다");
            Assert.IsTrue(BandSongVersions.OpenAll(save, Storm, Language.Japanese, true, have));
            foreach (var v in have) Assert.IsTrue(BandSongVersions.IsOpen(save, v.Id));
            Assert.AreEqual(Ja, BandSongVersions.Ensure(save, Storm, Language.Korean, true, have), "열려도 고른 버전은 그대로");
            Assert.IsFalse(BandSongVersions.OpenAll(save, Storm, Language.Japanese, true, have), "두 번째는 새로 열린 것이 없다");
            Assert.IsTrue(BandSongVersions.Pick(save, En));
            Assert.AreEqual(En, BandSongVersions.Ensure(save, Storm, Language.Korean, true, have));
            var choices = new List<BandSongId>();
            BandSongVersions.Choices(save, Storm, have, choices);
            CollectionAssert.AreEqual(new[] { Ko, Ja, Zh, En }, choices);
        }

        [Test]
        public void EventDoesNothingForLockedOrPlainSongs()
        {
            var save = new SaveData();
            Assert.IsFalse(BandSongVersions.OpenAll(save, Storm, Language.Korean, false, Have(Ko, Ja)), "잠긴 곡");
            Assert.IsFalse(BandSongVersions.OpenAll(save, BandSongId.Festival, Language.Korean, true, Have(Ko, Ja)), "버전이 없는 곡");
            Assert.AreEqual(0, save.BandSongVersions.Count);
        }

        [Test]
        public void LanguageAddedAfterTheEventIsOpenRightAway()
        {
            var save = new SaveData();
            BandSongVersions.OpenAll(save, Storm, Language.Korean, true, Have(Ko, Ja));
            Assert.IsTrue(BandSongVersions.Pick(save, En));
            Assert.AreEqual(En, BandSongVersions.Ensure(save, Storm, Language.Korean, true, Have(Ko, Ja, En)));
            Assert.AreEqual(Ko, BandSongVersions.Ensure(save, Storm, Language.Korean, true, Have(Ko, Ja)), "고른 버전의 파일이 없으면 열린 다른 버전");
        }

        [Test]
        public void LockedSongPreviewWritesNothing()
        {
            var save = new SaveData();
            Assert.AreEqual(Ja, BandSongVersions.Ensure(save, Storm, Language.Japanese, false, Have(Ko, Ja)));
            Assert.IsNull(BandSongVersions.Find(save, Storm));
        }

        [Test]
        public void VersionNeedsBothTheSongAndItself()
        {
            var save = new SaveData();
            BandSongVersions.Ensure(save, Storm, Language.Korean, true, Have(Ko));
            Assert.IsFalse(BandSongBook.IsUnlocked(save, Ko), "폭풍매·표범 궁합을 아직 안 이뤘다");
            save.FoundSpecialCombos.Add(BandSongUnlocks.SpecialFor(Storm, BandSongUnlocks.Special).Id);
            Assert.IsTrue(BandSongBook.IsUnlocked(save, Ko));
            Assert.IsFalse(BandSongBook.IsUnlocked(save, Ja));
        }

        [Test]
        public void RecordsAreSeparateButWeeklyRequestAcceptsAnyVersion()
        {
            var save = new SaveData();
            BandRecords.Submit(save, Clear(Ko));
            Assert.IsNotNull(BandRecords.Find(save, Ko, BandDifficulty.Easy));
            Assert.IsNull(BandRecords.Find(save, Ja, BandDifficulty.Easy));
            var w = new BandWeeklyData { Song = (int)Storm, Difficulty = (int)BandDifficulty.Easy, Condition = (int)BandWeeklyCondition.RankAtLeast, Param = (int)BandRank.B };
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Clear(Ja), new List<MonsterInstance>(), new List<BandCombo>()));
        }

        [Test]
        public void VersionsStayOutOfTheSongList()
        {
            foreach (var v in BandSongVersions.Table)
            {
                Assert.Less(System.Array.IndexOf(BandSongBook.Order, v.Id), 0);
                Assert.GreaterOrEqual(System.Array.IndexOf(BandSongBook.Order, v.Base), 0);
            }
        }
    }
}
