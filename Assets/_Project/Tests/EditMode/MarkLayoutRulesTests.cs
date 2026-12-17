// 역할: 몸짓 방울이 모두 같은 크기이고 박 줄 밖으로 나가지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 큰 방울(마지막 엇박)과 나타날 때 커지는 방울이 게임 화면 밖으로 나갔다(시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MarkLayoutRulesTests
    {
        [Test]
        public void EveryBeatStaysInsideRow()
        {
            const float rowX = 100, rowW = 400, slotW = rowW / 4f;
            float d = MarkLayoutRules.Diameter(slotW, 40);
            for (double beat = 0; beat <= 3.5; beat += 0.5)
            {
                float cx = MarkLayoutRules.CenterX(rowX, rowW, slotW, beat, d);
                float half = d * MarkLayoutRules.MaxPop / 2f;
                Assert.GreaterOrEqual(cx - half, rowX - 1e-3, "박 " + beat + " 방울이 왼쪽 밖");
                Assert.LessOrEqual(cx + half, rowX + rowW + 1e-3, "박 " + beat + " 방울이 오른쪽 밖");
            }
        }

        [Test]
        public void HalfBeatNeighborsDoNotOverlap()
        {
            const float slotW = 100;
            float d = MarkLayoutRules.Diameter(slotW, 999);
            Assert.Less(d, slotW * 0.5f, "반 박 이웃 방울끼리 겹친다");
        }

        [Test]
        public void DiameterFitsRowHeight()
        {
            Assert.AreEqual(30f, MarkLayoutRules.Diameter(200, 30), 1e-4);
        }

        [Test]
        public void HardBarHalfBeatsDoNotCoverEachOther()
        {
            // 4키 배율 3: 박 칸 32×3. 박 3과 3.5(줄 끝) 방울이 테까지 겹치지 않아야 키 글자가 보인다(어려운 난이도 버그).
            const float s = 3f, slotW = 32 * s, rowX = 12 * s, rowW = slotW * 4, overhang = 10 * s;
            float d = MarkLayoutRules.FitDiameter(slotW, 32 * s, s);
            float outer = d + 2 * s; // 어두운 테 2
            float prev = float.NegativeInfinity;
            for (double beat = 0; beat <= 3.5; beat += 0.5)
            {
                float cx = MarkLayoutRules.CenterInside(rowX, rowW, slotW, beat, d, 2 * s);
                Assert.GreaterOrEqual(cx - prev, outer, "박 " + beat + " 방울이 앞 방울과 겹친다");
                float half = d * MarkLayoutRules.MaxPop / 2f;
                Assert.LessOrEqual(cx + half, rowX + rowW + overhang + 1e-3, "박 " + beat + " 방울이 유리 밖");
                prev = cx;
            }
        }
    
        [Test]
        public void MarksWithOutlineStayInsideCells()
        {
            // 테이밍 시험 소감(반복): 박 3.5 방울이 칸 밖 유리·나무 테로 삐져나왔다.
            // 커진 방울(MaxPop) + 어두운 테까지 칸(줄 양옆 CellPad 들임) 안에 들어오고, 반 박 이웃끼리 테가 겹치지 않아야 한다.
            for (float s = 1; s <= 4; s++)
                for (float slot = 32; slot <= 72; slot += 2)
                {
                    float slotW = slot * s, rowX = 4 * s, rowW = slotW * 4;
                    float d = MarkLayoutRules.FitDiameter(slotW, 32 * s, s);
                    float pad = (MarkLayoutRules.CellPad + MarkLayoutRules.Outline) * s;
                    float half = d * MarkLayoutRules.MaxPop / 2f + MarkLayoutRules.Outline * s;
                    float lo = rowX + MarkLayoutRules.CellPad * s, hi = rowX + rowW - MarkLayoutRules.CellPad * s;
                    float prev = float.NegativeInfinity;
                    for (double beat = 0; beat <= 3.5; beat += 0.5)
                    {
                        float cx = MarkLayoutRules.CenterInside(rowX, rowW, slotW, beat, d, pad);
                        string at = "배율 " + s + " 칸 " + slot + " 박 " + beat;
                        Assert.GreaterOrEqual(cx - half, lo - 1e-3, at + " 왼쪽 밖");
                        Assert.LessOrEqual(cx + half, hi + 1e-3, at + " 오른쪽 밖");
                        Assert.GreaterOrEqual(cx - prev, d + 2 * MarkLayoutRules.Outline * s, at + " 앞 방울과 겹친다");
                        prev = cx;
                    }
                }
        }

        [Test]
        public void GestureLaneKeepsKeyLetterSize()
        {
            // 몸짓 장 272(CalmHud.GestureLaneMinWidth) - 줄 들임 4×2 = 264, 박 칸 66. 방울이 칸 안에 들어가면서도 키 글자(12px)가 읽히는 크기.
            float d = MarkLayoutRules.FitDiameter(66, 32, 1);
            Assert.GreaterOrEqual(d, 22f, "방울이 너무 작아 키 글자가 안 들어간다");
        }

        [Test]
        public void HalfBeatsSpreadEvenlyInsideRow()
        {
            // 8개 반 박 자리는 줄 안에 같은 간격으로 놓이고, 양 끝 여백이 같다(박 3.5가 줄 끝에 걸리지 않는다).
            const float rowX = 0, slotW = 100;
            float first = MarkLayoutRules.BeatX(rowX, slotW, 0), last = MarkLayoutRules.BeatX(rowX, slotW, 3.5);
            Assert.AreEqual(first - rowX, rowX + 4 * slotW - last, 1e-3, "양 끝 여백이 다르다");
            Assert.Greater(first, rowX);
            Assert.Less(last, rowX + 4 * slotW);
        }
    }
}
