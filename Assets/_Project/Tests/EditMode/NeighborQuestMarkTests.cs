// 역할: 퀘스트가 생긴 이웃 표시(NeighborQuestMarks) 검사: 새 이야기에만 뜨고, 말을 걸면 바로 그 이야기를 하고 꺼진다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NeighborQuestMarkTests
    {
        private const int StartLevel = 1; // 나래 이야기는 레벨 조건이 없다

        private static SaveData AtLevel(int level)
        {
            var save = new SaveData { Day = 10, ShepherdExp = ShepherdLevelRules.TotalFor(level) };
            save.SetLevel(BuildingId.Workshop, 1);
            save.SetLevel(BuildingId.Stage, 1);
            save.LetterStep = (int)LetterStep.Blossom; // 나래 소문은 편지 이야기 다음이다
            return save;
        }

        // 화면(VillageScreen.Talk)과 같은 차례로 들은 것을 적는다.
        private static void Hear(SaveData save, NeighborId id, NeighborLine line)
        {
            NeighborRules.MarkStoryHeard(save, id, line);
            StarGroveRules.MarkMiruLine(save, line.Key);
            StormQuestRules.MarkSosoLine(save, line.Key);
            NaraeSongRules.MarkNeighborLine(save, id, line.Key);
        }

        [Test]
        public void NoMarkAtTheStart()
        {
            var save = new SaveData { Day = 1 };
            for (int i = 0; i < NeighborRules.Count; i++) Assert.IsFalse(NeighborQuestMarks.ShowOver(save, (NeighborId)i), ((NeighborId)i).ToString());
            Assert.IsFalse(NeighborQuestMarks.ShowOverNarae(save, TimeSlot.Evening));
            Assert.IsFalse(NeighborQuestMarks.ShowOver(null, NeighborId.Soso));
        }

        [Test]
        public void EachNewQuestMarksItsNeighbor()
        {
            var save = AtLevel(StartLevel);
            Assert.IsTrue(NeighborQuestMarks.ShowOver(save, NeighborId.Daon), "나래 소문");
            Assert.IsFalse(NeighborQuestMarks.ShowOver(save, NeighborId.Soso), "폭풍매 소문은 아직");
            Assert.IsTrue(NeighborQuestMarks.ShowOver(AtLevel(StormQuestRules.MinLevel), NeighborId.Soso), "폭풍매 소문");
            Assert.IsTrue(NeighborQuestMarks.ShowOver(AtLevel(StarGroveRules.MinLevel), NeighborId.Miru), "별빛 숲 귀띔");
        }

        // 느낌표를 보고 말을 걸었는데 딴말을 하거나, 듣고도 느낌표가 남으면 안 된다. 오늘 이미 몇 번 말을 건 뒤에도 마찬가지다.
        [Test]
        public void TalkingTellsTheNewsAtOnceAndTurnsTheMarkOff([Values(0, 1, 2, 3, 5)] int talk)
        {
            foreach (int level in new[] { StartLevel, StormQuestRules.MinLevel, StarGroveRules.MinLevel })
                for (int i = 0; i < NeighborRules.Count; i++)
                {
                    var save = AtLevel(level);
                    var id = (NeighborId)i;
                    if (!NeighborQuestMarks.ShowOver(save, id)) continue;
                    var line = NeighborRules.Line(save, id, talk);
                    Hear(save, id, line);
                    Assert.IsFalse(NeighborQuestMarks.ShowOver(save, id), id + " 레벨 " + level + ": " + line.Key + "를 듣고도 표시가 남았어요");
                }
        }

        [Test]
        public void StarNewsAfterTheHintAlsoMarksMiru()
        {
            var save = AtLevel(StarGroveRules.MinLevel);
            Hear(save, NeighborId.Miru, NeighborRules.Line(save, NeighborId.Miru, 0));
            save.StarFragment = true;
            Assert.IsTrue(NeighborQuestMarks.ShowOver(save, NeighborId.Miru), "별 조각을 가져왔다");
            Hear(save, NeighborId.Miru, NeighborRules.Line(save, NeighborId.Miru, 4));
            Assert.IsFalse(NeighborQuestMarks.ShowOver(save, NeighborId.Miru));
        }

        [Test]
        public void NaraeIsMarkedOnlyWhenHerSceneCanStart()
        {
            var save = AtLevel(StartLevel);
            save.NaraeRumorHeard = save.NaraeMet = true;
            save.NaraeFriendDay = 5;
            save.NaraeFirstSongDay = 6;
            Assert.IsTrue(NeighborQuestMarks.ShowOver(save, NeighborId.Daon), "첫 관객 부르기");
            save.NaraeAudience = new List<int>();
            for (int i = 0; i < NeighborRules.Count; i++) save.NaraeAudience.Add(i);
            Assert.IsFalse(NeighborQuestMarks.ShowOver(save, NeighborId.Daon));
            Assert.IsFalse(NeighborQuestMarks.ShowOverNarae(save, TimeSlot.Morning));
            Assert.IsTrue(NeighborQuestMarks.ShowOverNarae(save, TimeSlot.Evening));
            NaraeSongRules.SceneShown(save);
            Assert.IsFalse(NeighborQuestMarks.ShowOverNarae(save, TimeSlot.Evening), "이미 본 장면");
        }
    }
}
