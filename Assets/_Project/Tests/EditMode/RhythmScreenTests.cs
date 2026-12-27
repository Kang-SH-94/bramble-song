// 역할: 새 공연창 규칙 검사. 테두리 옷(기본·퀘스트·멜), 누운 길 원근, 하모니 타임 게이지, 무대·테두리 그림 파일이 모두 있는지.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RhythmScreenTests
    {
        private static string Resource(string path)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            return Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Rhythm", "Resources", path + ".bytes");
        }

        // ---------- 테두리 옷 ----------

        [Test]
        public void EveryoneStartsWithOpera()
        {
            var save = new SaveData();
            Assert.AreEqual(RhythmFrame.Opera, RhythmFrameRules.Worn(save));
            for (int i = 0; i < RhythmFrameRules.Count; i++)
                Assert.AreEqual(i == (int)RhythmFrame.Opera, RhythmFrameRules.IsOwned(save, (RhythmFrame)i), ((RhythmFrame)i).ToString());
        }

        [Test]
        public void FramesAreSplitBetweenQuestsAndShop()
        {
            int quest = 0, shop = 0;
            foreach (var f in RhythmFrameRules.Order)
            {
                if (RhythmFrameRules.SourceOf(f) == FrameSource.Quest) quest++;
                if (RhythmFrameRules.SourceOf(f) == FrameSource.Shop) shop++;
            }
            Assert.AreEqual(3, quest);
            Assert.AreEqual(2, shop);
            Assert.AreEqual(RhythmFrameRules.Count, RhythmFrameRules.Order.Length);
        }

        [Test]
        public void BuyingTakesMelOnceAndWearsIt()
        {
            var save = new SaveData { Coins = RhythmFrameRules.EmeraldJazzPrice - 1 };
            Assert.IsFalse(RhythmFrameRules.Buy(save, RhythmFrame.EmeraldJazz), "멜이 모자라면 못 산다");
            save.Coins = RhythmFrameRules.EmeraldJazzPrice + 5;
            Assert.IsTrue(RhythmFrameRules.Buy(save, RhythmFrame.EmeraldJazz));
            Assert.AreEqual(5, save.Coins);
            Assert.AreEqual(RhythmFrame.EmeraldJazz, RhythmFrameRules.Worn(save));
            save.Coins = 9999;
            Assert.IsFalse(RhythmFrameRules.Buy(save, RhythmFrame.EmeraldJazz), "이미 가진 것은 다시 사지 않는다");
            Assert.AreEqual(9999, save.Coins);
        }

        [Test]
        public void QuestFramesCannotBeBoughtOrWornEarly()
        {
            var save = new SaveData { Coins = 99999 };
            Assert.IsFalse(RhythmFrameRules.Buy(save, RhythmFrame.Moon));
            Assert.IsFalse(RhythmFrameRules.Wear(save, RhythmFrame.Moon));
            save.FrameWorn = (int)RhythmFrame.Moon; // 고친 저장이어도 기본으로 본다
            Assert.AreEqual(RhythmFrame.Opera, RhythmFrameRules.Worn(save));
            save.FrameWorn = 77;
            Assert.AreEqual(RhythmFrame.Opera, RhythmFrameRules.Worn(save));
        }

        [Test]
        public void FinishedQuestsGiveFramesAndTellOnce()
        {
            var save = new SaveData { NaraeSongSeen = true, StarNoteGiven = true };
            Assert.IsTrue(RhythmFrameRules.Wear(save, RhythmFrame.Moon));
            Assert.AreEqual(RhythmFrame.Moon, RhythmFrameRules.TakeNews(save));
            Assert.AreEqual(RhythmFrame.Observatory, RhythmFrameRules.TakeNews(save));
            Assert.IsNull(RhythmFrameRules.TakeNews(save));
        }

        [Test]
        public void OldSaveWithoutFramesStillWorks()
        {
            var save = new SaveData { OwnedFrames = null, FramesTold = null };
            SaveMigrator.Migrate(save);
            Assert.IsNotNull(save.OwnedFrames);
            Assert.IsNotNull(save.FramesTold);
            Assert.AreEqual(RhythmFrame.Opera, RhythmFrameRules.Worn(save));
        }

        // ---------- 누운 길 ----------

        [Test]
        public void NotesAppearExactlyAtApproachTime()
        {
            // 노트는 내려오는 시간이 시작될 때 길 끝(진행 0)에, 칠 때 판정선(진행 1)에 있다: 카운트 중에 노트가 보이지 않는 규칙이 그대로 지켜진다.
            Assert.AreEqual(0f, RhythmRoad.Progress(10, 8, 2), 1e-4);
            Assert.AreEqual(1f, RhythmRoad.Progress(10, 10, 2), 1e-4);
            Assert.AreEqual(RhythmRoad.TopY, RhythmRoad.YAt(0), 0.01);
            Assert.AreEqual(RhythmRoad.JudgeY, RhythmRoad.YAt(1), 0.01);
        }

        [Test]
        public void RoadAlwaysMovesForwardAndInverts()
        {
            float last = 0;
            for (float p = 0; p <= 1.1f; p += 0.05f)
            {
                float y = RhythmRoad.YAt(p);
                Assert.Greater(y, last);
                Assert.AreEqual(p, RhythmRoad.ProgressAtY(y), 0.001);
                last = y;
            }
        }

        [Test]
        public void LanesAreMirroredAndFitTheScreen()
        {
            foreach (int keys in new[] { 4, 6, 8 })
            {
                for (int lane = 0; lane < keys; lane++)
                    Assert.AreEqual(-RhythmRoad.LaneOffset(keys, lane), RhythmRoad.LaneOffset(keys, keys - 1 - lane), 0.01);
                float bottom = RhythmRoad.OuterHalf(keys) * RhythmRoad.ScaleAtY(RhythmRoad.DesignHeight);
                Assert.Less(bottom, RhythmRoad.DesignHeight * 16 / 9 / 2, keys + "키 길이 화면 밖으로 나간다");
            }
        }

        // ---------- 하모니 타임 ----------

        [Test]
        public void HarmonyTurnsOnWithHitsAndOffWithAMiss()
        {
            var h = new HarmonyTime();
            h.Reset(200);
            int need = (int)Math.Ceiling(200 * HarmonyTime.NotesShare);
            Assert.IsFalse(h.Update(need / 2, 0, 1));
            Assert.IsTrue(h.Update(need + 1, 0, 5));
            Assert.IsTrue(h.On);
            Assert.AreEqual(5, h.StartedAt);
            Assert.IsFalse(h.Update(need + 2, 0, 6), "켜져 있을 때는 다시 알리지 않는다");
            h.Update(need + 2, 1, 7);
            Assert.IsFalse(h.On);
            Assert.Greater(h.Gauge, 0f, "한 번 놓쳤다고 처음부터 다시 채우지 않는다");
        }

        [Test]
        public void EasySongsCanReachHarmony()
        {
            // 노트가 가장 적은 쉬운 곡도 다 맞히면 곡이 끝나기 전에 한 번은 켜져야 한다.
            var h = new HarmonyTime();
            h.Reset(40);
            bool on = false;
            for (int i = 1; i <= 40; i++) on |= h.Update(i, 0, i);
            Assert.IsTrue(on);
        }

        // ---------- 그림 파일 ----------

        [Test]
        public void EverySongHasStagePictures()
        {
            foreach (var id in BandSongBook.Order)
                foreach (bool climax in new[] { false, true })
                    Assert.IsTrue(File.Exists(Resource(BandSceneRules.FileOf(BandSceneRules.SceneOf(id), climax))), id + " 무대 그림이 없다");
        }

        [Test]
        public void EverySceneHasPicturesAndLightColors()
        {
            // 무대를 더하고 조명 색 표를 빠뜨리면 공연 화면 전체가 안 그려진다
            foreach (BandScene scene in Enum.GetValues(typeof(BandScene)))
            {
                Assert.AreEqual(3, BandSceneRules.BeamHexOf(scene).Length, scene + " 조명 색");
                foreach (bool climax in new[] { false, true })
                    Assert.IsTrue(File.Exists(Resource(BandSceneRules.FileOf(scene, climax))), scene + " 무대 그림");
            }
        }

        [Test]
        public void MerryAndCalmSongsHaveTheirOwnStages()
        {
            Assert.AreEqual(BandScene.FestivalSquare, BandSceneRules.SceneOf(BandSongId.Festival));
            Assert.AreEqual(BandScene.MoonLake, BandSceneRules.SceneOf(BandSongId.MoonLullaby));
            Assert.AreEqual(BandScene.StarHill, BandSceneRules.SceneOf(BandSongId.LouderStars));
        }

        [Test]
        public void EveryFrameHasItsPictures()
        {
            // 파일 이름은 RhythmSkin 표와 같다(엔진 코드라 여기서 직접 읽지 못한다).
            foreach (var name in new[] { "opera", "moon", "astro", "deco", "pearl", "crystal" })
                foreach (var part in new[] { "rail_", "crown_", "corner_" })
                    Assert.IsTrue(File.Exists(Resource("RhythmFrame/" + part + name)), part + name);
        }

        [Test]
        public void NotesComeOutFromBehindTheCrownSoon()
        {
            // 노트가 왕관 위에 겹쳐 뚫고 나와 보이던 버그: 나타날 때는 왕관 뒤에 있고, 곧(내려오는 시간의 5% 안) 다 보여야 한다.
            float half = RhythmRoad.NoteHeight / 2 * RhythmRoad.Scale(0) + 1.5f;
            Assert.LessOrEqual(RhythmRoad.YAt(0), RhythmRoad.CrownBottom);
            Assert.GreaterOrEqual(RhythmRoad.CrownBottom, RhythmRoad.TopY, "길 위 끝이 드러난다");
            Assert.GreaterOrEqual(RhythmRoad.YAt(0.05f) - half, RhythmRoad.CrownBottom, "왕관이 노트를 너무 오래 가린다");
        }

        // ---------- 라비 자세, 늦은 노트(공연 소감) ----------

        [Test]
        public void PoseHoldsWhileNotesKeepComing()
        {
            var pose = new StagePose();
            double last = 0;
            int changes = 0;
            pose.Update(100, false, 0);
            bool was = pose.Singing;
            for (double t = 0.02; t < 20; t += 0.02)
            {
                if (t - last >= 0.5) last = t; // 0.5초마다 소리
                pose.Update(t - last, false, t);
                if (pose.Singing != was) { changes++; was = pose.Singing; }
            }
            Assert.IsTrue(pose.Singing);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void PoseNeverFlipsFasterThanHold()
        {
            var pose = new StagePose();
            double lastChange = -10;
            pose.Update(100, false, 0);
            bool was = pose.Singing;
            for (double t = 0.02; t < 40; t += 0.02)
            {
                double silence = t % 1.7; // 쉬는 때와 소리 나는 때가 빠르게 오간다
                pose.Update(silence, false, t);
                if (pose.Singing == was) continue;
                Assert.GreaterOrEqual(t - lastChange, StagePose.HoldSeconds - 0.001);
                lastChange = t;
                was = pose.Singing;
            }
            Assert.Greater(lastChange, 0);
        }

        [Test]
        public void HopIsNeverFasterThanTheEyeCanFollow()
        {
            foreach (double beat in new[] { 0.3, 0.34, 0.5, 0.6, 1.0 })
            {
                Assert.GreaterOrEqual(beat * StageMotionRules.BeatsPerHop(beat), StageMotionRules.MinHopSeconds);
                Assert.AreEqual(0, StageMotionRules.Hop(StageMotionRules.BeatsPerHop(beat), beat), 0.001);
            }
        }

        [Test]
        public void OnlyMissedNotesPassTheLine()
        {
            Assert.AreEqual(1f, LateNoteRules.Pending(1.05f));
            Assert.AreEqual(0.4f, LateNoteRules.Pending(0.4f));
            float p, alpha;
            Assert.IsFalse(LateNoteRules.Passing(double.NaN, 2, out p, out alpha));
            Assert.IsTrue(LateNoteRules.Passing(0.1, 2, out p, out alpha));
            Assert.Greater(p, 1f);
            Assert.Less(alpha, 1f);
            Assert.IsFalse(LateNoteRules.Passing(LateNoteRules.PassSeconds, 2, out p, out alpha));
        }

        /// <summary>하모니 타임에 내리는 잎과 별, 옆에서 솟는 꽃이 노트를 가린 지적.</summary>
        [Test]
        public void HarmonyBitsNeverCoverTheNotes([Values(4, 6, 8)] int keys)
        {
            for (float progress = 0; progress <= 1.1f; progress += 0.05f)
            {
                float y = RhythmRoad.YAt(progress), half = RhythmRoad.HalfWidth(keys) * RhythmRoad.Scale(progress);
                for (float x = -half; x <= half; x += 10) Assert.AreEqual(0, RhythmRoad.SideBitAlpha(keys, x, y, 0), "길 위 " + x + ", " + y);
                Assert.AreEqual(0, RhythmRoad.SideBitAlpha(keys, half + 30, y, 30), "큰 조각의 끝도 길에 걸치면 안 된다");
            }
            for (float along = 0; along <= 1; along += 0.1f)
                for (int side = 0; side < 2; side++)
                {
                    float x = RhythmRoad.SideFallX(keys, 960, side, along);
                    Assert.That(x, Is.InRange(0f, 1920f));
                    Assert.AreEqual(1, RhythmRoad.SideBitAlpha(keys, x - 960, RhythmRoad.JudgeY, 0), 0.001f, "양옆에서는 온전히 보인다");
                }
        }
    }
}
