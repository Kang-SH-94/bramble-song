// 역할: 이야기 수첩 규칙(StoryJournalRules)과 별빛 숲 퀘스트 진행(StarGroveRules.Status)을 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StoryJournalTests
    {
        private static readonly List<QuestStatus> buffer = new List<QuestStatus>();

        private static SaveData TwoStories()
        {
            return new SaveData { StormRumorHeard = true, StarFragment = true };
        }

        private static QuestStatus Star(SaveData save)
        {
            QuestStatus q;
            Assert.IsTrue(StarGroveRules.Status(save, out q));
            return q;
        }

        private static HashSet<string> Keys()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            string root = dir != null ? dir.FullName : Directory.GetCurrentDirectory();
            var keys = new HashSet<string>();
            foreach (var line in File.ReadAllLines(Path.Combine(root, "Assets", "_Project", "Localization", "Resources", "Strings.txt")))
                keys.Add(line.Split('\t')[0]);
            return keys;
        }

        [Test]
        public void StarStoryFollowsTheStages()
        {
            QuestStatus q;
            var save = new SaveData();
            Assert.IsFalse(StarGroveRules.Status(save, out q), "듣기 전에 별 이야기가 보여요");
            save.StarHintHeard = true;
            Assert.AreEqual(1, Star(save).Step);
            save.StarFragment = true;
            Assert.AreEqual(2, Star(save).Step);
            save.StarLegendHeard = true;
            Assert.AreEqual(3, Star(save).Step);
            save.StarMelodyKnown = true;
            Assert.AreEqual("quest.star.todo.open", Star(save).TodoKey);
            save.StarGroveVisits = 1;
            Assert.AreEqual("quest.star.todo.explore", Star(save).TodoKey);
            save.StarNoteFound = true;
            Assert.AreEqual(5, Star(save).Step);
            save.StarNoteGiven = true;
            Assert.IsTrue(Star(save).Done);
        }

        [Test]
        public void EveryStageOfNaraesStoryHasItsPageAndTexts()
        {
            var keys = Keys();
            var past = new List<string>();
            var save = new SaveData { Day = 8 };
            NaraeStage stage;
            var seen = new HashSet<NaraeStage>();
            while (seen.Add(stage = NaraeSongRules.StepForTest(save)) || stage == NaraeStage.Rumor)
            {
                if (stage == NaraeStage.Stage && !save.NaraeSongSeen) NaraeSongRules.SceneShown(save);
                QuestStatus q;
                Assert.IsTrue(NaraeSongRules.Status(save, out q), stage.ToString());
                Assert.IsTrue(keys.Contains(q.TitleKey), q.TitleKey);
                Assert.IsTrue(keys.Contains(q.TodoKey), q.TodoKey);
                Assert.IsTrue(keys.Contains(StoryJournalRules.Info(q.Id).GiverKey));
                string rumor = StoryJournalRules.RumorKey(save, q);
                if (rumor != null) Assert.IsTrue(keys.Contains(rumor), rumor);
                StoryJournalRules.Past(save, q, past);
                Assert.IsNotEmpty(past);
                foreach (var k in past) Assert.IsTrue(keys.Contains(k), k);
                Assert.AreEqual(q.Done, StoryJournalRules.CanReplay(save, q));
                if (q.Done) break;
            }
        }

        /// <summary>새 퀘스트를 더하고 수첩 표나 글을 빠뜨리면 수첩이 오류로 멈추거나 키 이름이 그대로 보인다.</summary>
        [Test]
        public void EveryStageOfEveryStoryHasItsPageAndTexts()
        {
            var keys = Keys();
            var saves = new List<SaveData>();
            for (int i = 0; i < 7; i++)
                saves.Add(new SaveData
                {
                    StarHintHeard = true, StarFragment = i > 0, StarLegendHeard = i > 1, StarMelodyKnown = i > 2, StarGroveVisits = i > 3 ? 1 : 0, StarNoteFound = i > 4, StarNoteGiven = i > 5,
                    StormRumorHeard = true, StormFeathers = i > 0 ? new List<int> { 0, 1, 2 } : new List<int>(), StormBellMade = i > 1, StormFirstDay = i > 2 ? 0 : 1, StormHawkTamed = i > 3,
                });
            var past = new List<string>();
            foreach (var save in saves)
            {
                QuestLogRules.List(save, buffer);
                Assert.AreEqual(2, buffer.Count);
                foreach (var q in buffer)
                {
                    var info = StoryJournalRules.Info(q.Id);
                    Assert.IsNotNull(info, q.Id + "이(가) 수첩 표에 없다");
                    Assert.Contains(info.GiverKey, new List<string>(keys));
                    Assert.IsTrue(keys.Contains(q.TitleKey), q.TitleKey);
                    Assert.IsTrue(keys.Contains(q.TodoKey), q.TodoKey);
                    string rumor = StoryJournalRules.RumorKey(save, q);
                    if (rumor != null) Assert.IsTrue(keys.Contains(rumor), rumor);
                    StoryJournalRules.Past(save, q, past);
                    Assert.IsNotEmpty(past);
                    foreach (var k in past) Assert.IsTrue(keys.Contains(k), k);
                }
            }
        }

        [Test]
        public void PastOnlyTellsWhatReallyHappened()
        {
            var past = new List<string>();
            var save = new SaveData { StarFragment = true }; // 귀띔 없이 별 조각부터 주움
            StoryJournalRules.Past(save, Star(save), past);
            CollectionAssert.AreEqual(new[] { "quest.star.past.1" }, past);
            Assert.IsNull(StoryJournalRules.RumorKey(save, Star(save)));
        }

        [Test]
        public void CornerShowsTheFirstStoryUntilThePlayerChooses()
        {
            QuestStatus q;
            var save = TwoStories();
            Assert.IsTrue(StoryJournalRules.Pinned(save, buffer, out q));
            Assert.AreEqual("storm", q.Id);
            StoryJournalRules.TogglePin(save, "star", buffer);
            Assert.IsTrue(StoryJournalRules.Pinned(save, buffer, out q));
            Assert.AreEqual("star", q.Id);
            StoryJournalRules.TogglePin(save, "star", buffer);
            Assert.IsFalse(StoryJournalRules.Pinned(save, buffer, out q), "내렸는데 화면에 남아 있어요");
            StoryJournalRules.TogglePin(save, "storm", buffer);
            save.StormHawkTamed = true;
            Assert.IsTrue(StoryJournalRules.Pinned(save, buffer, out q));
            Assert.AreEqual("star", q.Id, "끝난 이야기가 화면 구석에 남았어요");
        }

        [Test]
        public void OldSavesWithoutJournalFieldsWork()
        {
            QuestStatus q;
            var save = TwoStories();
            save.JournalPin = null;
            save.JournalSeen = null;
            Assert.IsTrue(StoryJournalRules.Pinned(save, buffer, out q));
            Assert.IsTrue(StoryJournalRules.IsNew(save, q));
            StoryJournalRules.MarkSeen(save, q);
            Assert.IsFalse(StoryJournalRules.IsNew(save, q));
        }

        [Test]
        public void NewClueComesBackWithEachStageAndKeepsOneLinePerStory()
        {
            var save = new SaveData { StarHintHeard = true };
            for (int i = 0; i < 3; i++)
            {
                if (i == 1) save.StarFragment = true;
                if (i == 2) save.StarLegendHeard = true;
                Assert.IsTrue(StoryJournalRules.IsNew(save, Star(save)));
                StoryJournalRules.MarkSeen(save, Star(save));
                Assert.IsFalse(StoryJournalRules.IsNew(save, Star(save)));
                Assert.AreEqual(1, save.JournalSeen.Count);
            }
            save.StarNoteFound = true;
            StoryJournalRules.MarkSeen(save, Star(save));
            save.StarNoteGiven = true;
            Assert.IsTrue(StoryJournalRules.IsNew(save, Star(save)), "끝난 소식이 새 단서로 안 보여요");
        }
    }
}
