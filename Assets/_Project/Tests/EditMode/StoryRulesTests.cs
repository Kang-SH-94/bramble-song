// 역할: 이야기 규칙 테스트(엔딩은 전설의 라비와 친구가 된 뒤 한 번만, 노래 조각을 다 모으면 장이 하나 늘어남, 글 키가 번역표에 있음).
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StoryRulesTests
    {
        private static string LegendId()
        {
            foreach (var s in MonsterCatalog.All.Values) if (s.IsLegend) return s.Id;
            Assert.Fail("전설의 라비가 없다");
            return null;
        }

        [Test]
        public void EndingWaitsForLegendFriend()
        {
            var save = new SaveData();
            Assert.IsFalse(StoryRules.EndingDue(save), "처음에는 엔딩이 없다");
            save.DexFor("fox").Caught = true;
            Assert.IsFalse(StoryRules.EndingDue(save), "순한 라비로는 엔딩이 없다");
            save.DexFor(LegendId()).HintKeys.Add("clue.feather");
            Assert.IsFalse(StoryRules.EndingDue(save), "단서만 본 것은 친구가 아니다");
            save.DexFor(LegendId()).Caught = true;
            Assert.IsTrue(StoryRules.EndingDue(save));
        }

        [Test]
        public void EndingShowsOnlyOnce()
        {
            var save = new SaveData();
            save.DexFor(LegendId()).Caught = true;
            save.StoryEndingSeen = true;
            Assert.IsFalse(StoryRules.EndingDue(save));
        }

        [Test]
        public void AllFragmentsAddOnePageBeforeLast()
        {
            var save = new SaveData();
            var basic = StoryRules.EndingPages(save);
            CollectionAssert.AreEqual(StoryRules.EndingBase, basic);
            foreach (var id in SongRules.All) save.KnownSongs.Add((int)id);
            Assert.AreEqual(StoryRules.FragmentTotal, StoryRules.FragmentCount(save));
            var full = StoryRules.EndingPages(save);
            Assert.AreEqual(basic.Count + 1, full.Count);
            Assert.AreEqual(StoryRules.EndingAllFragmentsPage, full[full.Count - 2]);
            Assert.AreEqual(StoryRules.EndingBase[StoryRules.EndingBase.Length - 1], full[full.Count - 1], "마지막 장은 늘 '하루는 계속된다'");
        }

        [Test]
        public void FragmentCountIgnoresHeardButUnwritten()
        {
            var save = new SaveData();
            save.HeardSongs.Add((int)SongId.Wind);
            Assert.AreEqual(0, StoryRules.FragmentCount(save), "악보로 만들어야 조각이다");
            save.KnownSongs.Add((int)SongId.Wind);
            Assert.AreEqual(1, StoryRules.FragmentCount(save));
        }

        [Test]
        public void StoryKeysExistInStringTable()
        {
            string path = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(path, "번역표를 못 찾았다");
            var keys = new HashSet<string>();
            foreach (var line in File.ReadAllLines(path)) keys.Add(line.Split('\t')[0]);
            var need = new List<string>(StoryRules.IntroPages);
            need.AddRange(StoryRules.EndingBase);
            need.Add(StoryRules.EndingAllFragmentsPage);
            need.AddRange(new[] { "story.title", "story.next", "story.begin", "story.continue", "story.skip", "village.song.fragments" });
            foreach (var k in need) Assert.IsTrue(keys.Contains(k), k);
        }
    }
}
