// 역할: 건물 짓기·넓히기 화면 테스트 — 여러 화면 비율에서 칸이 겹치지 않는지, "넓히면" 목록이 실제 규칙과 같고 빈 단계가 없는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BuildingExpandTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };
        private static readonly BuildingId[] Shown = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage };

        [Test]
        public void FitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                var l = BuildingExpandLayout.For(sc[0], sc[1]);
                var all = new UiRect(0, 0, sc[0], sc[1]);
                var sign = new UiRect(l.SignX - 190, l.SignY, 380, 64);
                var back = new UiRect(sc[0] - 20 - 170, sc[1] - 30, 170, 28); // "Esc 돌아가기" 자리
                string where = sc[0] + "x" + sc[1];
                Apart(new[] { sign, l.Coins, l.Now, l.NowTag, l.Arrow, l.Next, l.NextTag, l.Gains, l.Costs, l.Go, l.Hint, l.Jobs, back }, all, where);
                Apart(new[] { sign, l.Coins, l.Alone, l.AloneTag, l.Gains, back }, all, where + " 다 넓힘");
                var page = new List<UiRect> { l.GainHead, l.GainNote };
                page.AddRange(l.GainIcons);
                page.AddRange(l.GainTexts);
                Apart(page, l.Gains, where + " 넓히면");
            }
        }

        [Test]
        public void EveryCostFitsOnThePaper()
        {
            var l = BuildingExpandLayout.For(960, 540);
            for (int n = 1; n <= BuildingExpandLayout.MaxCosts; n++)
            {
                var cells = new List<UiRect>();
                for (int i = 0; i < n; i++) cells.Add(l.Cost(i, n));
                Apart(cells, l.Costs, n + "가지");
            }
            foreach (var b in Shown)
                for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                {
                    var c = BuildingRules.CostToReach(b, lv);
                    Assert.LessOrEqual(1 + c.Materials.Length + c.Parts.Length, BuildingExpandLayout.MaxCosts, b + " " + lv);
                }
        }

        [Test]
        public void EveryStepShowsWhatGetsBetter()
        {
            foreach (var b in Shown)
                for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                {
                    int n = BuildingExpandRules.Gains(b, lv, new SaveData()).Count;
                    Assert.That(n, Is.InRange(1, BuildingExpandLayout.MaxGains), b + " " + lv);
                }
        }

        [Test]
        public void GainsMatchTheRules()
        {
            var g = BuildingExpandRules.Gains(BuildingId.Ranch, 3, new SaveData());
            Assert.AreEqual(BuildingRules.RanchCapacity(2), g[0].From);
            Assert.AreEqual(BuildingRules.RanchCapacity(3), g[0].To);
            Assert.IsTrue(g.Exists(x => x.Kind == BuildingGainKind.Area && x.Id == (int)RanchArea.Rocks));
            Assert.IsFalse(g.Exists(x => x.Kind == BuildingGainKind.Area && x.Id == (int)RanchArea.Water), "앞 단계에 이미 있던 쉼터");
        }

        [Test]
        public void OwnedInstrumentIsNotOfferedAgain()
        {
            var save = new SaveData();
            Assert.IsTrue(BuildingExpandRules.Gains(BuildingId.Workshop, 2, save).Exists(x => x.Kind == BuildingGainKind.Craft && x.Id == (int)Instrument.Drum));
            save.OwnedInstruments.Add(Instrument.Drum);
            Assert.IsFalse(BuildingExpandRules.Gains(BuildingId.Workshop, 2, save).Exists(x => x.Kind == BuildingGainKind.Craft));
        }

        private static void Apart(IList<UiRect> list, UiRect box, string where)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Assert.IsTrue(list[i].Inside(box), where + " " + i + "번 칸이 밖으로 " + list[i]);
                for (int k = i + 1; k < list.Count; k++) Assert.IsFalse(list[i].Overlaps(list[k]), where + " " + i + "·" + k + " 겹침 " + list[i] + " " + list[k]);
            }
        }
    }
}
