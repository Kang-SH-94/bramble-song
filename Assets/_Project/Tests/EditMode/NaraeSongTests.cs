// 역할: "별보다 크게" 퀘스트 규칙(NaraeSongRules)과 마지막 장면 시간표(NaraeFilmRules)를 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NaraeSongTests
    {
        private static SaveData Ready()
        {
            var save = new SaveData { Day = 8, ShepherdExp = ShepherdLevelRules.TotalFor(NaraeSongRules.MinLevel) };
            save.SetLevel(BuildingId.Stage, 1);
            return save;
        }

        private static SaveData WithFriend()
        {
            var save = Ready();
            Assert.IsTrue(NaraeSongRules.HearRumor(save));
            Assert.IsTrue(NaraeSongRules.Meet(save));
            Assert.IsTrue(NaraeSongRules.Befriend(save));
            return save;
        }

        private static SaveData WithFullAudience()
        {
            var save = WithFriend();
            save.Day++;
            NaraeSongRules.Invite(save, NaraeSongRules.FirstListener);
            save.Day++;
            foreach (NeighborId id in Enum.GetValues(typeof(NeighborId))) NaraeSongRules.Invite(save, id);
            return save;
        }

        [Test]
        public void StartsOnlyAtLevelWithAStage()
        {
            var save = Ready();
            Assert.AreEqual(NaraeStage.Rumor, NaraeSongRules.StageOf(save));
            save.ShepherdExp--;
            Assert.AreEqual(NaraeStage.Locked, NaraeSongRules.StageOf(save));
            save = Ready();
            save.SetLevel(BuildingId.Stage, 0);
            Assert.AreEqual(NaraeStage.Locked, NaraeSongRules.StageOf(save));
        }

        [Test]
        public void StepsCannotBeSkipped()
        {
            var save = Ready();
            Assert.IsFalse(NaraeSongRules.Meet(save));
            Assert.IsFalse(NaraeSongRules.Befriend(save));
            Assert.IsFalse(NaraeSongRules.Invite(save, NaraeSongRules.FirstListener));
            Assert.IsFalse(NaraeSongRules.SceneShown(save));
            Assert.IsFalse(NaraeSongRules.SongOpen(save));
        }

        [Test]
        public void SingsOnlyOnTheHillAtNight()
        {
            var save = Ready();
            Assert.IsFalse(NaraeSongRules.SingsHere(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone, TimeSlot.Night), "소문을 듣기 전이에요");
            NaraeSongRules.HearRumor(save);
            Assert.IsTrue(NaraeSongRules.SingsHere(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone, TimeSlot.Night));
            Assert.IsFalse(NaraeSongRules.SingsHere(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone, TimeSlot.Day));
            Assert.IsFalse(NaraeSongRules.SingsHere(save, HabitatId.Cave, NaraeSongRules.HillZone, TimeSlot.Night));
        }

        /// <summary>악기 1단계로 못 부르는 토막이 들어가면 퀘스트가 막힌다.</summary>
        [Test]
        public void MelodyFitsTheFirstInstrumentAndIsNotTheStarMelody()
        {
            foreach (var p in NaraeSongRules.HillMelody()) Assert.Less((int)p, (int)PhraseKind.Leap);
            CollectionAssert.AreNotEqual(StarGroveRules.ConstellationPhrase(), NaraeSongRules.HillMelody());
        }

        [Test]
        public void FriendIsARealLabiAndStaysOutOfTheRanch()
        {
            Assert.IsNotNull(MonsterCatalog.Get(NaraeSongRules.FriendLabi));
            Assert.AreEqual(0, WithFriend().Ranch.Count);
        }

        [Test]
        public void AudienceGrowsOverTwoDays()
        {
            var save = WithFriend();
            Assert.IsFalse(NaraeSongRules.CanInvite(save, NaraeSongRules.FirstListener), "친구가 된 날 바로 부를 수 있어요");
            save.Day++;
            Assert.IsFalse(NaraeSongRules.CanInvite(save, NeighborId.Bori), "첫 관객보다 먼저 왔어요");
            Assert.IsTrue(NaraeSongRules.Invite(save, NaraeSongRules.FirstListener));
            Assert.IsFalse(NaraeSongRules.Invite(save, NaraeSongRules.FirstListener), "같은 이웃을 두 번 셌어요");
            Assert.IsFalse(NaraeSongRules.CanInvite(save, NeighborId.Bori), "같은 날 모두 왔어요");
            save.Day++;
            Assert.IsTrue(NaraeSongRules.CanInvite(save, NeighborId.Bori));
        }

        [Test]
        public void SceneOpensTheSongOnce()
        {
            var save = WithFullAudience();
            Assert.AreEqual(NaraeStage.Stage, NaraeSongRules.StageOf(save));
            Assert.IsFalse(NaraeSongRules.SceneReady(save, TimeSlot.Morning));
            Assert.IsTrue(NaraeSongRules.SceneReady(save, TimeSlot.Evening));
            Assert.IsTrue(NaraeSongRules.SceneShown(save));
            Assert.IsTrue(NaraeSongRules.SongOpen(save));
            Assert.IsFalse(NaraeSongRules.SceneShown(save));
            Assert.AreEqual(NaraeStage.Done, NaraeSongRules.StageOf(save));
        }

        [Test]
        public void FilmShowsEverySceneInOrderAndBurstsOnlyAtTheEnd()
        {
            int last = -1;
            double before = 0;
            for (double t = 0; t <= NaraeFilmRules.SongSeconds; t += 0.05)
            {
                int s = NaraeFilmRules.SceneAt(t);
                Assert.IsTrue(s == last || s == last + 1, "장면을 건너뛰었어요");
                last = s;
                double b = NaraeFilmRules.Burst(t);
                if (s < NaraeFilmRules.ClimaxScene) Assert.AreEqual(0, b);
                Assert.Less(Math.Abs(b - before), 0.05, "빛이 한순간에 번쩍여요");
                before = b;
            }
            Assert.AreEqual(NaraeFilmRules.SceneCount - 1, last);
            Assert.AreEqual(1, NaraeFilmRules.Burst(NaraeFilmRules.StartOf(NaraeFilmRules.ClimaxScene) + NaraeFilmRules.BurstRiseSeconds), 1e-6);
            Assert.AreEqual(0, NaraeFilmRules.Burst(NaraeFilmRules.SongSeconds), 1e-6);
        }
    }
}
