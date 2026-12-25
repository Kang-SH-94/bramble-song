// 역할: "별보다 크게" 퀘스트 규칙(NaraeSongRules)과 마지막 장면 시간표(NaraeFilmRules)를 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NaraeSongTests
    {
        private static SaveData Ready()
        {
            var save = new SaveData { Day = 4, LetterStep = (int)LetterStep.Done, LetterDay = 4 };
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

        /// <summary>편지 이야기를 끝낸 그 저녁에 레벨과 상관없이 바로 소문이 시작된다. 끝나기 전에는 레벨이 높아도 시작하지 않는다.</summary>
        [Test]
        public void StartsRightAfterTheLetterStoryAtAnyLevel()
        {
            var save = new SaveData { Day = 4, LetterStep = (int)LetterStep.Evening, LetterDay = 3 };
            Assert.AreEqual(NaraeStage.Locked, NaraeSongRules.StageOf(save));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(NaraeSongRules.LevelWithoutLetter);
            save.SetLevel(BuildingId.Stage, 1);
            Assert.AreEqual(NaraeStage.Locked, NaraeSongRules.StageOf(save), "편지보다 먼저 시작했어요");

            save = new SaveData { Day = 4, LetterStep = (int)LetterStep.Evening, LetterDay = 3 };
            LetterReward reward;
            Assert.IsTrue(UnsentLetterRules.Finish(save, LetterScene.Handover, TimeSlot.Evening, out reward));
            Assert.AreEqual(1, ShepherdLevelRules.Level(save));
            Assert.AreEqual(NaraeStage.Rumor, NaraeSongRules.StageOf(save));
            Assert.IsTrue(NeighborQuestMarks.ShowOver(save, NaraeSongRules.FirstListener), "다온 머리 위 느낌표");
        }

        /// <summary>편지를 벚꽃까지 끝내 둔 저장은 바로 시작하고, 레벨 6 조건으로 이미 소문을 들은 저장은 편지를 안 끝냈어도 이어진다.</summary>
        [Test]
        public void OldSavesGoOn()
        {
            var save = Ready();
            save.LetterStep = (int)LetterStep.Blossom;
            Assert.AreEqual(NaraeStage.Rumor, NaraeSongRules.StageOf(save));

            save = WithFriend();
            save.LetterStep = (int)LetterStep.Call;
            Assert.AreEqual(NaraeStage.Audience, NaraeSongRules.StageOf(save));
            save.NaraeFriendDay = 0;
            Assert.AreEqual(NaraeStage.Friend, NaraeSongRules.StageOf(save));
            save.NaraeMet = false;
            Assert.AreEqual(NaraeStage.Hill, NaraeSongRules.StageOf(save));
        }

        [Test]
        public void WithoutTheLetterStoryALevelOpensIt()
        {
            var save = new SaveData { Day = 8, ShepherdExp = ShepherdLevelRules.TotalFor(NaraeSongRules.LevelWithoutLetter) };
            Assert.IsTrue(NaraeSongRules.CanStart(save, false));
            Assert.IsFalse(NaraeSongRules.CanStart(save, true));
            save.ShepherdExp--;
            Assert.IsFalse(NaraeSongRules.CanStart(save, false));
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
        public void SeeingTheSceneOpensTheSongOnTheStage()
        {
            var save = WithFullAudience();
            Assert.IsFalse(BandSongUnlocks.IsOpenByCombos(save, BandSongId.LouderStars));
            NaraeSongRules.SceneShown(save);
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(save, BandSongId.LouderStars));
        }

        /// <summary>처음부터 끝까지 이웃에게 말을 걸기만 해도 이야기가 이어지고, 새 소식이 되새김보다 먼저 나온다.</summary>
        [Test]
        public void NeighborsCarryTheStory()
        {
            var save = Ready();
            bool first;
            string rumor = NaraeSongRules.NeighborLineKey(save, NeighborId.Daon, out first);
            Assert.AreEqual(NaraeSongRules.RumorLine, rumor);
            Assert.IsTrue(first);
            Assert.IsNull(NaraeSongRules.NeighborLineKey(save, NeighborId.Bori, out first));
            Assert.IsTrue(NaraeSongRules.MarkNeighborLine(save, NeighborId.Daon, rumor));
            Assert.IsNotNull(NaraeSongRules.NeighborLineKey(save, NeighborId.Daon, out first));
            Assert.IsFalse(first, "되새김이 새 소식을 가려요");
            NaraeSongRules.Meet(save);
            NaraeSongRules.Befriend(save);
            Assert.IsNull(NaraeSongRules.NeighborLineKey(save, NeighborId.Daon, out first), "친구가 된 날은 쉬어요");
            for (int day = 0; day < 2; day++)
            {
                save.Day++;
                foreach (NeighborId id in Enum.GetValues(typeof(NeighborId)))
                {
                    string key = NaraeSongRules.NeighborLineKey(save, id, out first);
                    if (key != null) Assert.IsTrue(NaraeSongRules.MarkNeighborLine(save, id, key), id.ToString());
                }
            }
            Assert.AreEqual(NaraeStage.Stage, NaraeSongRules.StageOf(save));
        }

        /// <summary>이야기가 걸린 밤에 언덕 자리가 안 나오면 퀘스트가 그날 멈춘다. 날마다, 흔적·막힌 자리가 있어도 찾는다.</summary>
        [Test]
        public void HillIsFoundEveryNight()
        {
            var habitat = HabitatCatalog.Get(NaraeSongRules.HillHabitat);
            var layout = HabitatLayout.Generate(habitat);
            for (int day = 1; day <= 60; day++)
            {
                var ctx = new VisitContext { Day = day, Time = TimeSlot.Night, NaraeSings = true };
                var plan = HabitatEventRules.Plan(habitat, layout, ctx, null);
                Assert.IsNotNull(plan, day + "일째");
                Assert.AreEqual(HabitatEventKind.NaraeHill, plan.Kind, day + "일째");
                Assert.IsFalse(layout.IsBlocked(plan.At.X, plan.At.Y));
                Assert.IsFalse(layout.IsBlocked(plan.At.X + 1, plan.At.Y), "고슴도치 자리가 막혔어요");
            }
        }

        [Test]
        public void StandsBesideTheStageWithoutBlockingDoors()
        {
            var decor = VillageDecor.Generate(VillageDecor.VillageSeed);
            Assert.IsFalse(VillageLayout.IsBlocked(NaraeSongRules.StandX, NaraeSongRules.StandY, NeighborRules.BodyRadius, decor), "나래 자리에 물건이 있어요");
            Assert.IsFalse(VillageLayout.IsBlocked(NaraeSongRules.FriendX, NaraeSongRules.FriendY, 0.15f, decor), "고슴도치 자리에 물건이 있어요");
            var all = new List<DecorItem>(decor) { PeddlerRules.Body, NaraeSongRules.Body };
            var reach = VillageRoominess.Reach(all, VillageRoominess.RoomyRadius, Step);
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                float dx, dy;
                VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                Assert.IsTrue(Near(reach, dx, dy, VillageLayout.InteractRadius * 0.8f), (VillageSpot)i + " 문");
            }
            Assert.IsTrue(Near(reach, NaraeSongRules.StandX, NaraeSongRules.StandY - 0.9f, 0.3f), "나래 앞");
        }

        private const float Step = 0.1f;

        private static bool Near(bool[,] reach, float x, float y, float radius)
        {
            for (int i = 0; i < reach.GetLength(0); i++)
                for (int j = 0; j < reach.GetLength(1); j++)
                {
                    float dx = i * Step - VillageLayout.HalfWidth - x, dy = j * Step - VillageLayout.HalfHeight - y;
                    if (reach[i, j] && dx * dx + dy * dy <= radius * radius) return true;
                }
            return false;
        }

        [Test]
        public void EveryPictureOfNaraeExists()
        {
            var keys = new HashSet<string>();
            foreach (var e in NaraeAtlasTable.Entries)
            {
                Assert.IsTrue(keys.Add(e.Key), e.Key);
                Assert.IsTrue(e.X >= 0 && e.Y >= 0 && e.X + e.W <= NaraeAtlasTable.AtlasWidth && e.Y + e.H <= NaraeAtlasTable.AtlasHeight, e.Key);
            }
            for (int f = 0; f < 4; f++)
            {
                Assert.IsTrue(keys.Contains("neighbor.narae.idle." + f));
                Assert.IsTrue(keys.Contains("neighbor.narae_smile.idle." + f));
            }
        }

        /// <summary>영상이나 대신 보일 그림이 빠지면 마지막 장면이 까만 화면이 된다.</summary>
        [Test]
        public void FilmFilesExist()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            string assets = Path.Combine(dir != null ? dir.FullName : Directory.GetCurrentDirectory(), "Assets");
            Assert.IsTrue(File.Exists(Path.Combine(assets, "StreamingAssets", NaraeFilmRules.VideoPath)), NaraeFilmRules.VideoPath);
            for (int s = 0; s < NaraeFilmRules.SceneCount; s++)
                Assert.IsTrue(File.Exists(Path.Combine(assets, "_Project", "Art", "Story", "Resources", NaraeFilmRules.StillPath(s) + ".bytes")), NaraeFilmRules.StillPath(s));
        }

        [Test]
        public void FilmShowsEverySceneInOrder()
        {
            int last = -1;
            for (double t = 0; t <= NaraeFilmRules.SongSeconds; t += 0.05)
            {
                int s = NaraeFilmRules.SceneAt(t);
                Assert.IsTrue(s == last || s == last + 1, "장면을 건너뛰었어요");
                last = s;
            }
            Assert.AreEqual(NaraeFilmRules.SceneCount - 1, last);
        }

        /// <summary>제목은 전주에만 뜨고, 첫 가사가 나올 때는 완전히 사라져 자막과 겹치지 않는다. 밝기가 한순간에 튀지 않는다.</summary>
        [Test]
        public void TitleFadesBeforeTheFirstLine()
        {
            double before = 0, peak = 0;
            for (double t = 0; t < 30; t += 0.05)
            {
                double a = NaraeFilmRules.TitleAlpha(t, 0, 6);
                Assert.Less(Math.Abs(a - before), 0.1);
                before = a;
                peak = Math.Max(peak, a);
            }
            Assert.AreEqual(1, peak, 1e-6);
            foreach (int i in new[] { 0, 5 }) Assert.AreEqual(0, NaraeFilmRules.TitleAlpha(11.5, i, 6), 1e-6);
            Assert.AreEqual(0, NaraeFilmRules.SubtitleAlpha(11.5), 1e-6);
        }
    }
}
