// 역할: 목동 레벨 창 테스트 — 레벨 길이 표와 맞는지, 여러 화면 비율에서 칸이 안 겹치는지, 레벨이 늘어도 넘겨 볼 수 있는지, 오늘 할 일 표가 맞는지.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ShepherdLevelWindowTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        private static List<LevelStep> Steps()
        {
            var steps = new List<LevelStep>();
            ShepherdLevelPath.Build(ShepherdLevelRules.Table, steps);
            return steps;
        }

        [Test]
        public void PathShowsEveryUnlockOnce()
        {
            var seen = new List<LevelUnlock>();
            int before = 0;
            foreach (var s in Steps())
            {
                Assert.Greater(s.Level, before, "길은 레벨 순서");
                before = s.Level;
                seen.Add(s.Main);
                if (s.HasExtra) seen.Add(s.Extra);
            }
            foreach (var row in ShepherdLevelRules.Table)
                if (ShepherdLevelRules.IsShown(row.Unlock)) Assert.AreEqual(1, seen.FindAll(u => u == row.Unlock).Count, row.Unlock.ToString());
        }

        [Test]
        public void PlaceIsTheBigPictureWhateverTheTableOrder()
        {
            var steps = new List<LevelStep>();
            ShepherdLevelPath.Build(new[] { new LevelRow(1, LevelUnlock.Glade), new LevelRow(5, LevelUnlock.CompanionSlot2), new LevelRow(5, LevelUnlock.Swamp), new LevelRow(8, LevelUnlock.CompanionSlot3) }, steps);
            Assert.AreEqual(LevelUnlock.Swamp, steps[1].Main);
            Assert.AreEqual(LevelUnlock.CompanionSlot2, steps[1].Extra);
            Assert.AreEqual(HabitatId.Swamp, steps[2].Place, "장소가 아닌 자리는 바로 앞에 열린 곳을 배경으로");
        }

        [Test]
        public void NextIsNeverSomethingAlreadyOpen()
        {
            var steps = Steps();
            for (int level = 1; level <= ShepherdLevelRules.MaxLevel; level++)
            {
                int next = ShepherdLevelPath.NextIndex(steps, level);
                if (next < 0) { Assert.LessOrEqual(steps[steps.Count - 1].Level, level); continue; }
                Assert.Greater(steps[next].Level, level);
                if (next > 0) Assert.LessOrEqual(steps[next - 1].Level, level);
            }
        }

        [Test]
        public void GoldLineGrowsWithExpAndStopsBeforeTheNextUnlock()
        {
            var steps = Steps();
            float last = -1f;
            int end = ShepherdLevelRules.TotalFor(ShepherdLevelRules.MaxLevel);
            for (int exp = 0; exp <= end; exp += 7)
            {
                int inLevel, need, level = ShepherdLevelRules.LevelOfExp(exp);
                ShepherdLevelRules.Progress(exp, out inLevel, out need);
                float at = ShepherdLevelPath.Walked(steps, level, inLevel, need);
                Assert.GreaterOrEqual(at, last, "경험치 " + exp);
                int next = ShepherdLevelPath.NextIndex(steps, level);
                if (next >= 0) Assert.Less(at, next, "경험치 " + exp);
                else Assert.AreEqual(steps.Count - 1, at);
                last = at;
            }
        }

        [Test]
        public void FitsEveryScreen()
        {
            int count = Steps().Count;
            foreach (var sc in Screens)
                for (int next = -1; next < count; next++)
                {
                    string where = sc[0] + "x" + sc[1] + " 다음 " + next;
                    var l = ShepherdLevelLayout.For(sc[0], sc[1], count, next, next < 0 ? count - 1 : next);
                    var screen = new UiRect(0, 0, sc[0], sc[1]);
                    Assert.IsFalse(l.Pages, where + ": 지금 표는 한 화면에 다 보인다");
                    // 액자 그림은 칸 밖으로 10칸, 오른쪽 아래 "Esc 나가기"는 가장 긴 언어도 120칸 안
                    var all = new List<UiRect>
                    {
                        new UiRect(l.Frame.X - 10, l.Frame.Y - 10, l.Frame.W + 20, l.Frame.H + 20), l.When, l.Name, l.Medal, l.Detail, l.Tail,
                        new UiRect(sc[0] - 13 - 120, sc[1] - 30, 120, 28),
                    };
                    for (int i = 0; i < count; i++) all.Add(l.Node(i, next));
                    for (int i = 0; i < ShepherdLevelLayout.SourceCount; i++) all.Add(l.Sources[i]);
                    Apart(all, screen, where);
                    Apart(new List<UiRect> { l.Portrait, l.Level, l.Bar, l.ToNext, l.Coin, l.Income, l.IncomeValue }, l.Frame, where);
                }
        }

        [Test]
        public void LongPathTurnsPagesAndKeepsThePickedStepInView()
        {
            const int count = 16;
            foreach (var sc in Screens)
                for (int picked = 0; picked < count; picked++)
                {
                    var l = ShepherdLevelLayout.For(sc[0], sc[1], count, 5, picked);
                    var node = l.Node(picked, 5);
                    Assert.IsTrue(node.X >= 0 && node.Right <= sc[0], sc[0] + "x" + sc[1] + " 자리 " + picked);
                }
            Assert.IsTrue(ShepherdLevelLayout.For(960, 540, count, 5, 5).Pages);
        }

        [Test]
        public void ConcertTagGoesAwayAfterTodaysConcert()
        {
            var save = new SaveData { Day = 3 };
            Assert.IsFalse(ShepherdLevelPath.ConcertLeftToday(save), "무대를 짓기 전에는 할 수 없다");
            save.SetLevel(BuildingId.Stage, 1);
            Assert.IsTrue(ShepherdLevelPath.ConcertLeftToday(save));
            save.ConcertDay = 3;
            Assert.IsFalse(ShepherdLevelPath.ConcertLeftToday(save));
            save.Day = 4;
            Assert.IsTrue(ShepherdLevelPath.ConcertLeftToday(save));
        }

        [Test]
        public void FierceLabiStaysAShadowUntilCaught()
        {
            var save = new SaveData();
            Assert.IsNull(ShepherdLevelPath.FierceFriend(save));
            save.Dex.Add(new DexEntry { SpeciesId = "mouse", Caught = true });
            save.Dex.Add(new DexEntry { SpeciesId = "hawk" });
            Assert.IsNull(ShepherdLevelPath.FierceFriend(save), "만나기만 했다");
            save.Dex[1].Caught = true;
            Assert.AreEqual("hawk", ShepherdLevelPath.FierceFriend(save));
        }

        [Test]
        public void VillageIncomeTextMatchesTheRule()
        {
            Assert.AreEqual(100 + ShepherdLevelRules.IncomePercentPerLevel, ShepherdLevelRules.ScaleIncome(100, 2));
        }

        [Test]
        public void EveryPictureFileExists()
        {
            string art = Path.Combine(Path.GetDirectoryName(StringsFileTests.FindStringsFile()), "..", "..", "Art");
            foreach (var f in new[] { "place_glade", "place_spring", "place_swamp", "place_cave", "unmet_first", "unmet_fierce", "check" })
                Assert.IsTrue(File.Exists(Path.Combine(art, "Level", "Resources", "Level", f + ".bytes")), f);
            foreach (var f in new[] { "glade_bg_z0_2x_t2", "spring_bg_z0_2x_t0", "spring_bg_z0_2x_t2", "swamp_bg_z0_2x_t0", "cave_bg_z0_2x_t1" })
                Assert.IsTrue(File.Exists(Path.Combine(art, "NewArt", "Resources", "NewArt", f + ".bytes")), f);
        }

        private static void Apart(List<UiRect> rects, UiRect inside, string where)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(rects[i].Inside(inside), where + ": " + i + "번 칸이 밖으로 나감");
                for (int k = i + 1; k < rects.Count; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), where + ": " + i + "번과 " + k + "번이 겹침");
            }
        }
    }
}
