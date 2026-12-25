// 역할: "부치지 못한 편지" 퀘스트 규칙(UnsentLetterRules), 대사 표(LetterScript), 마지막 장면 시간표(LetterFilmRules)를 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class UnsentLetterTests
    {
        private static LetterReward See(SaveData save, LetterScene scene, TimeSlot time = TimeSlot.Morning)
        {
            LetterReward reward;
            Assert.IsTrue(UnsentLetterRules.Finish(save, scene, time, out reward), scene + " 장면이 열리지 않음 (단계 " + UnsentLetterRules.StepOf(save) + ")");
            return reward;
        }

        /// <summary>봉투를 건네기 직전(셋째 날)까지.</summary>
        private static SaveData ReadyToHand(int startDay = UnsentLetterRules.FirstDay)
        {
            var save = new SaveData { Day = startDay };
            See(save, LetterScene.Plaza);
            See(save, LetterScene.Stop);
            See(save, LetterScene.Timetable);
            save.Day++;
            See(save, LetterScene.Sunny);
            See(save, LetterScene.Window);
            See(save, LetterScene.Chair);
            save.Day++;
            See(save, LetterScene.Night);
            return save;
        }

        [Test]
        public void StartsOnDayTwoWithNothingAndEndsOnDayFour()
        {
            var save = new SaveData { Day = 1 };
            Assert.AreEqual(LetterScene.None, UnsentLetterRules.TalkScene(save, TimeSlot.Morning));
            save = ReadyToHand();
            Assert.AreEqual(4, save.Day);
            Assert.AreEqual(LetterScene.None, UnsentLetterRules.TalkScene(save, TimeSlot.Morning), "마지막은 저녁에만");
            Assert.AreEqual(LetterScene.Handover, UnsentLetterRules.TalkScene(save, TimeSlot.Evening));
            Assert.AreEqual(LetterScene.Handover, UnsentLetterRules.TalkScene(save, TimeSlot.Night));
        }

        [Test]
        public void OldSavesStartTheSameWay()
        {
            var save = ReadyToHand(40);
            See(save, LetterScene.Handover, TimeSlot.Night);
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(save, BandSongId.UnsentLetter));
        }

        [Test]
        public void DaysOnlyMoveWhenThePlayerSleeps()
        {
            var save = new SaveData { Day = 5 };
            See(save, LetterScene.Plaza);
            See(save, LetterScene.Stop);
            See(save, LetterScene.Timetable);
            Assert.AreEqual(5, save.Day);
            Assert.AreEqual(LetterScene.None, UnsentLetterRules.TalkScene(save, TimeSlot.Night), "헤어진 날에는 더 이어지지 않는다");
            save.Day++;
            See(save, LetterScene.Sunny);
            See(save, LetterScene.Window);
            See(save, LetterScene.Chair);
            Assert.AreEqual(LetterScene.None, UnsentLetterRules.AutoScene(save), "밤 장면은 자고 난 뒤에");
            save.Day++;
            Assert.AreEqual(LetterScene.Night, UnsentLetterRules.AutoScene(save));
        }

        [Test]
        public void EveryScenePushesOneStepAndCannotRepeat()
        {
            var save = ReadyToHand();
            See(save, LetterScene.Handover, TimeSlot.Evening);
            save.Day += UnsentLetterRules.BlossomDays - 1;
            Assert.AreEqual(LetterScene.None, UnsentLetterRules.AutoScene(save), "벚꽃은 며칠 뒤에");
            save.Day++;
            See(save, LetterScene.Blossom);
            Assert.AreEqual(LetterStep.Blossom, UnsentLetterRules.StepOf(save));
            LetterReward reward;
            int coins = save.Coins;
            foreach (LetterScene scene in Enum.GetValues(typeof(LetterScene)))
                foreach (TimeSlot time in Enum.GetValues(typeof(TimeSlot)))
                    Assert.IsFalse(UnsentLetterRules.Finish(save, scene, time, out reward), scene + "을 두 번 봄");
            Assert.AreEqual(coins, save.Coins);
        }

        [Test]
        public void PlayerWithoutStageGetsOneBuiltForFree()
        {
            var save = ReadyToHand();
            int coins = save.Coins;
            var reward = See(save, LetterScene.Handover, TimeSlot.Evening);
            Assert.IsTrue(reward.StageBuilt);
            Assert.AreEqual(1, save.LevelOf(BuildingId.Stage));
            Assert.AreEqual(coins, save.Coins);
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(save, BandSongId.UnsentLetter));
        }

        [Test]
        public void PlayerWithStageGetsItsCostBack()
        {
            var save = ReadyToHand();
            save.SetLevel(BuildingId.Stage, 2);
            var cost = BuildingRules.CostToReach(BuildingId.Stage, 1);
            int coins = save.Coins;
            var before = new List<int>();
            foreach (var m in cost.Materials) before.Add(save.MaterialCount(m.Kind));
            var reward = See(save, LetterScene.Handover, TimeSlot.Evening);
            Assert.IsFalse(reward.StageBuilt);
            Assert.AreEqual(2, save.LevelOf(BuildingId.Stage), "이미 지은 무대는 그대로");
            Assert.AreEqual(coins + cost.Coins, save.Coins);
            for (int i = 0; i < cost.Materials.Length; i++) Assert.AreEqual(before[i] + cost.Materials[i].Amount, save.MaterialCount(cost.Materials[i].Kind));
        }

        [Test]
        public void MarkIsOverSosoExactlyWhenTheStoryContinues()
        {
            var save = new SaveData { Day = 1 };
            Assert.IsFalse(NeighborQuestMarks.ShowOverSoso(save, TimeSlot.Morning));
            save.Day = 2;
            Assert.IsTrue(NeighborQuestMarks.ShowOverSoso(save, TimeSlot.Morning));
            See(save, LetterScene.Plaza);
            See(save, LetterScene.Stop);
            Assert.IsFalse(NeighborQuestMarks.ShowOverSoso(save, TimeSlot.Morning), "지금은 시간표를 볼 차례");
            Assert.AreEqual(LetterScene.Timetable, UnsentLetterRules.LookScene(save));
        }

        [Test]
        public void SosoStandsWhereThePlayerCanReachAndTalk()
        {
            var decor = VillageDecor.Solid(VillageDecor.Generate(VillageDecor.VillageSeed));
            var spots = new[]
            {
                new[] { UnsentLetterRules.StopX, UnsentLetterRules.StopY },
                new[] { UnsentLetterRules.TimetableX, UnsentLetterRules.TimetableY },
                new[] { UnsentLetterRules.WindowX, UnsentLetterRules.WindowY },
                new[] { UnsentLetterRules.ChairX, UnsentLetterRules.ChairY },
                new[] { UnsentLetterRules.PostX, UnsentLetterRules.PostY },
            };
            foreach (var s in spots)
            {
                string at = s[0] + ", " + s[1];
                Assert.IsFalse(VillageLayout.IsBlocked(s[0], s[1], NeighborRules.BodyRadius, decor, (int)NeighborId.Soso), at + " 자리가 막힘");
                // 앞에 서서 E를 누를 자리: 건물 문(문이 먼저 열린다)과 다른 이웃보다 가까워야 한다.
                float px = s[0], py = s[1] - 0.8f;
                Assert.IsFalse(VillageLayout.IsBlocked(px, py, VillageLayout.BodyRadius, decor, (int)NeighborId.Soso), at + " 앞이 막힘");
                for (int i = 0; i < VillageLayout.SpotCount; i++)
                {
                    float dx, dy;
                    VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                    Assert.Greater((px - dx) * (px - dx) + (py - dy) * (py - dy), VillageLayout.InteractRadius * VillageLayout.InteractRadius, at + ": " + (VillageSpot)i + " 문이 먼저 열림");
                }
                foreach (NeighborId id in Enum.GetValues(typeof(NeighborId)))
                {
                    if (id == NeighborId.Soso) continue;
                    float nx, ny;
                    NeighborRules.PositionOf(id, out nx, out ny);
                    Assert.Greater((px - nx) * (px - nx) + (py - ny) * (py - ny), 1.4f * 1.4f, at + ": " + id + "와 겹침");
                }
            }
        }

        private static void SosoIn(LetterScene scene, out float x, out float y)
        {
            NeighborRules.PositionOf(NeighborId.Soso, out x, out y);
            if (scene == LetterScene.Stop || scene == LetterScene.Timetable) { x = UnsentLetterRules.StopX; y = UnsentLetterRules.StopY; }
            if (scene == LetterScene.Window) { x = UnsentLetterRules.WindowX; y = UnsentLetterRules.WindowY; }
            if (scene == LetterScene.Handover) { x = UnsentLetterRules.PostX; y = UnsentLetterRules.PostY; }
        }

        // 사용자 지적 12-26: 말을 건 자리에 그대로 서 있으면 목동이 소소를 가린다.
        [Test]
        public void ShepherdStandsBesideSosoOnFreeGroundWithCompanionsBehind()
        {
            var decor = VillageDecor.Solid(VillageDecor.Generate(VillageDecor.VillageSeed));
            foreach (LetterScene scene in Enum.GetValues(typeof(LetterScene)))
            {
                // 마을을 배경으로 소소가 말하는 장면은 빠짐없이 자리가 정해져 있어야 한다.
                bool inVillage = Array.Exists(LetterScript.Of(scene), b => b.Soso && b.Picture == LetterPicture.None);
                int side;
                bool staged = LetterStaging.ShepherdSide(scene, out side);
                if (inVillage) Assert.IsTrue(staged, scene + ": 목동 자리가 없음");
                if (!staged) continue;
                float sx, sy;
                SosoIn(scene, out sx, out sy);
                Assert.IsFalse(VillageLayout.IsBlocked(sx + side * LetterStaging.Beside, sy, VillageLayout.BodyRadius, decor, (int)NeighborId.Soso), scene + ": 목동 자리가 막힘");
                Assert.GreaterOrEqual(LetterStaging.Beside, 1.5f, "모자와 목도리가 겹친다");
                // 동료 셋이 줄 서는 자리: 건물 밑동 안에 들어가면 안 된다.
                for (int i = 1; i <= 3; i++)
                {
                    float cx = sx + side * (LetterStaging.Beside + 1.1f * i);
                    for (int k = 0; k < VillageLayout.SpotCount; k++) Assert.IsFalse(VillageLayout.Footprint((VillageSpot)k).Contains(cx, sy), scene + ": 동료가 " + (VillageSpot)k + " 안에 섬");
                    foreach (var h in VillageLayout.Houses) Assert.IsFalse(h.Contains(cx, sy), scene + ": 동료가 집 안에 섬");
                    Assert.IsFalse(VillageLayout.StopFoot.Contains(cx, sy), scene + ": 동료가 정류장 안에 섬");
                }
            }
        }

        // 사용자 지적 12-26: 떨어진 봉투가 사람보다 크고 게시판에 겹쳤다.
        [Test]
        public void DroppedEnvelopeIsSmallAndTouchesNothing()
        {
            float sx, sy, x, y;
            int side;
            SosoIn(LetterScene.Plaza, out sx, out sy);
            Assert.IsTrue(LetterStaging.ShepherdSide(LetterScene.Plaza, out side));
            LetterStaging.Envelope(side, sx, sy, out x, out y);
            const float legs = 0.3f; // 발 앞에서 사람이 차지하는 반너비
            float half = LetterStaging.EnvelopeWidth / 2;
            Assert.LessOrEqual(LetterStaging.EnvelopeWidth, 0.4f, "얼굴(약 0.8타일)의 반을 넘지 않게");
            Assert.Greater(Math.Abs(x - sx), half + legs, "소소 발과 겹침");
            Assert.Greater(Math.Abs(sx + side * LetterStaging.Beside - x), half + legs, "목동 발과 겹침");
            Assert.Less(y, sy, "발 앞에 놓인다");
            var board = VillageLayout.Footprint(VillageSpot.Board);
            Assert.IsTrue(x - half > board.XMax + 0.2f || x + half < board.X - 0.2f, "게시판과 겹침");
            foreach (var d in VillageDecor.Solid(VillageDecor.Generate(VillageDecor.VillageSeed)))
                if (d.Kind == DecorKind.PostBox) Assert.Greater(Math.Abs(x - d.X), 1f, "우체통과 겹침");
        }

        // 사용자 지적 12-26: 시간표를 살필 때 느낌표가 정류장에 겹쳤다. 소소 머리 위 느낌표(반너비 약 0.5)도 표지판·정류장을 비킨다.
        [Test]
        public void MarksStayClearOfTheBusStop()
        {
            float mx, my, cx, cy;
            UnsentLetterRules.LookMarkAt(LetterScene.Timetable, out mx, out my);
            float mark = UnsentLetterRules.StopX + NeighborHeadRules.OffsetX((int)NeighborId.Soso);
            Assert.Less(mark + 0.5f, mx - 0.3f, "소소 느낌표가 표지판과 겹침");
            UnsentLetterRules.LookMarkAt(LetterScene.Chair, out cx, out cy);
            var house = VillageLayout.Houses[(int)NeighborId.Bori];
            Assert.Greater(cy, house.Y + 2.4f, "의자 느낌표가 지붕과 겹침");
            foreach (var d in VillageDecor.Generate(VillageDecor.VillageSeed))
                if (d.Kind == DecorKind.Cherry) Assert.Greater(cx - 0.5f, d.X + 1.3f, "의자 느낌표가 벚나무에 묻힘");
        }

        [Test]
        public void EmptyPlaceOfSosoDoesNotBlock()
        {
            float x, y;
            NeighborRules.PositionOf(NeighborId.Soso, out x, out y);
            Assert.IsTrue(VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, null));
            Assert.IsFalse(VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, null, (int)NeighborId.Soso));
        }

        [Test]
        public void JournalFollowsTheStory()
        {
            var save = new SaveData { Day = 2 };
            QuestStatus q;
            Assert.IsFalse(UnsentLetterRules.Status(save, out q), "듣기 전에는 수첩에 없다");
            See(save, LetterScene.Plaza);
            var list = new List<QuestStatus>();
            QuestLogRules.List(save, list);
            Assert.IsTrue(list.Exists(s => s.Id == "letter" && !s.Done));
            save = ReadyToHand();
            See(save, LetterScene.Handover, TimeSlot.Evening);
            Assert.IsTrue(UnsentLetterRules.Status(save, out q) && q.Done);
            Assert.IsTrue(StoryJournalRules.CanReplay(save, q));
        }

        [Test]
        public void TestKeyWalksTheWholeStoryAndStartsOver()
        {
            var save = new SaveData { Day = 1 };
            for (int i = 0; i < 40 && UnsentLetterRules.StepOf(save) != LetterStep.Blossom; i++)
                UnsentLetterRules.StepForTest(save);
            Assert.AreEqual(LetterStep.Blossom, UnsentLetterRules.StepOf(save));
            Assert.AreEqual(LetterStep.Call, UnsentLetterRules.StepForTest(save));
            Assert.IsFalse(BandSongUnlocks.IsOpenByCombos(save, BandSongId.UnsentLetter));
        }

        private static string ProjectFolder()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            return Path.Combine(dir != null ? dir.FullName : Directory.GetCurrentDirectory(), "Assets", "_Project");
        }

        [Test]
        public void EveryLineHasTextAndEveryPictureExists()
        {
            string table = File.ReadAllText(Path.Combine(ProjectFolder(), "Localization/Resources/Strings.txt"));
            var pictures = new HashSet<LetterPicture>();
            foreach (LetterScene scene in Enum.GetValues(typeof(LetterScene)))
                foreach (var b in LetterScript.Of(scene))
                {
                    StringAssert.Contains("\n" + b.Key + "\t", table);
                    if (b.Picture != LetterPicture.None) pictures.Add(b.Picture);
                }
            for (int i = 0; i < LetterFilmRules.LineCount; i++) StringAssert.Contains("\n" + LetterFilmRules.LineKey(i) + "\t", table);
            foreach (LetterPicture p in Enum.GetValues(typeof(LetterPicture)))
            {
                if (p == LetterPicture.None) continue;
                Assert.IsTrue(File.Exists(Path.Combine(ProjectFolder(), "Art/Story/Resources/" + LetterScript.PicturePath(p) + ".bytes")), p + " 그림 없음");
            }
            Assert.IsTrue(pictures.Contains(LetterPicture.Blossom));
        }

        // ---------- 마지막 장면 ----------

        [Test]
        public void ConfessionRunsByItselfAndEndsBeforeTheFilm()
        {
            var c = LetterConfession.Begin();
            for (double t = LetterFilmRules.SongStart; t < LetterFilmRules.FilmStart && !c.Done; t += 0.05) c.Update(t);
            Assert.IsTrue(c.Done);
            // 다 듣고 나서 소리가 다 커진 뒤에 노래 그림이 시작된다.
            Assert.LessOrEqual(c.EndedAt + LetterFilmRules.SwellSeconds, LetterFilmRules.FilmStart);
        }

        [Test]
        public void SkippingLinesSwellsEarlierAndWaitsOnTheLastPicture()
        {
            var c = LetterConfession.Begin();
            for (int i = 0; i < LetterFilmRules.LineCount; i++) c.Press(LetterFilmRules.SongStart + 1);
            Assert.IsTrue(c.Done);
            c.Press(130);
            Assert.AreEqual(LetterFilmRules.LineCount, c.Line);
            Assert.AreEqual(LetterPicture.Resolve, LetterFilmRules.PictureAt(150, c.Line));
            Assert.AreEqual(LetterFilmRules.QuietVolume, LetterFilmRules.VolumeAt(c.EndedAt, c.EndedAt), 1e-4f);
            Assert.AreEqual(1f, LetterFilmRules.VolumeAt(c.EndedAt + LetterFilmRules.SwellSeconds, c.EndedAt), 1e-4f);
            Assert.AreEqual(LetterFilmRules.QuietVolume, LetterFilmRules.VolumeAt(140, -1), 1e-4f, "말하는 동안에는 작게");
        }

        [Test]
        public void FilmPicturesFollowTheSong()
        {
            Assert.AreEqual(LetterPicture.Box, LetterFilmRules.PictureAt(LetterFilmRules.SongStart, 0));
            Assert.AreEqual(LetterPicture.Face, LetterFilmRules.PictureAt(LetterFilmRules.FilmStart, 8));
            Assert.AreEqual(LetterPicture.Write, LetterFilmRules.PictureAt(170, 8));
            Assert.AreEqual(LetterPicture.Hill, LetterFilmRules.PictureAt(190, 8));
            Assert.AreEqual(LetterPicture.Season, LetterFilmRules.PictureAt(200, 8));
            Assert.AreEqual(LetterPicture.Bench, LetterFilmRules.PictureAt(LetterFilmRules.SongEnd, 8));
        }
    }
}
