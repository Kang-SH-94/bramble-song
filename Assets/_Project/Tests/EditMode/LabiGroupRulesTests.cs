// 역할: 창 안에 라비를 세우는 자리표(LabiGroupRules) 테스트. 아침 창·공연 결과 창·나들이 결과 창이 같은 표를 쓴다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LabiGroupRulesTests
    {
        [Test]
        public void EveryoneFitsInsideTheBox([Range(1, LabiGroupRules.Max)] int count)
        {
            var spots = LabiGroupRules.SpotsFor(count);
            Assert.AreEqual(count, spots.Length);
            foreach (var p in spots)
            {
                Assert.GreaterOrEqual(p.X - p.Width / 2, 0, "왼쪽");
                Assert.LessOrEqual(p.X + p.Width / 2, LabiGroupRules.BoxW, "오른쪽");
                Assert.GreaterOrEqual(p.FeetY - p.Height, 8, "칸 제목 아래");
                Assert.LessOrEqual(p.FeetY, LabiGroupRules.BoxH - 8, "아래");
            }
        }

        [Test]
        public void EvenWideLabiDoNotOverlap([Range(2, LabiGroupRules.Max)] int count)
        {
            // 공연 결과 창에서 라비들이 작게 겹쳐 서 있던 소감. 옆으로 가장 긴 라비끼리 서도 떨어져 있어야 한다.
            var spots = LabiGroupRules.SpotsFor(count);
            for (int a = 0; a < count; a++)
                for (int b = a + 1; b < count; b++)
                {
                    bool sideBySide = Math.Abs(spots[a].X - spots[b].X) >= (spots[a].Width + spots[b].Width) / 2 * LabiGroupRules.WidestBody;
                    bool apartRows = spots[b].FeetY - spots[b].Height >= spots[a].FeetY || spots[a].FeetY - spots[a].Height >= spots[b].FeetY;
                    Assert.IsTrue(sideBySide || apartRows, (a + 1) + "번과 " + (b + 1) + "번이 겹친다");
                }
        }

        [Test]
        public void ShepherdAndLabiFitWithoutOverlap([Range(1, LabiGroupRules.Max)] int labis)
        {
            var spots = LabiGroupRules.SpotsWithShepherd(labis);
            Assert.AreEqual(labis + 1, spots.Length);
            for (int a = 0; a < spots.Length; a++)
            {
                float halfA = spots[a].Width / 2 * (a == 0 ? 1 : LabiGroupRules.WidestBody), topA = TopOf(spots, a);
                Assert.GreaterOrEqual(spots[a].X - spots[a].Width / 2, 0, a + "번 왼쪽");
                Assert.LessOrEqual(spots[a].X + spots[a].Width / 2, LabiGroupRules.BoxW, a + "번 오른쪽");
                Assert.GreaterOrEqual(topA, 8, a + "번 위");
                Assert.LessOrEqual(spots[a].FeetY, LabiGroupRules.BoxH - 8, a + "번 아래");
                for (int b = a + 1; b < spots.Length; b++)
                {
                    bool sideBySide = Math.Abs(spots[a].X - spots[b].X) >= halfA + spots[b].Width / 2 * LabiGroupRules.WidestBody;
                    bool apartRows = TopOf(spots, b) >= spots[a].FeetY || topA >= spots[b].FeetY;
                    Assert.IsTrue(sideBySide || apartRows, a + "번과 " + b + "번이 겹친다(0 = 목동)");
                }
            }
        }

        private static float TopOf(LabiSpot[] spots, int i)
        {
            return spots[i].FeetY - (i == 0 ? spots[i].Width / LabiGroupRules.ShepherdAspect : spots[i].Height);
        }

        [Test]
        public void WholeBandHasASpot()
        {
            Assert.GreaterOrEqual(LabiGroupRules.Max, BandRules.MaxSeats, "무대에 서는 라비가 결과 창에서 빠진다");
        }
    }
}
