// 역할: 루미 결과 창 털빛 규칙(LumiPortraitRules) 검사.
//       몸 바탕만 바뀌고 눈·선·코·볼은 그대로인지, 루미 색이 원래 털과 다르고 회색이 아닌지, 연출 시각이 맞는지 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LumiPortraitRulesTests
    {
        private static byte[] Image(params byte[][] pixelsAndCounts)
        {
            // 인자: {r,g,b,a,개수} 묶음들
            var list = new List<byte>();
            foreach (var p in pixelsAndCounts)
                for (int i = 0; i < p[4]; i++) list.AddRange(new[] { p[0], p[1], p[2], p[3] });
            return list.ToArray();
        }

        private static readonly byte[] Cream = { 240, 232, 214, 255, 100 };
        private static readonly byte[] Orange = { 214, 120, 60, 255, 120 };
        private static readonly byte[] Grey = { 110, 104, 120, 255, 140 };
        private static readonly byte[] Pink = { 230, 150, 160, 255, 6 };
        private static readonly byte[] Eye = { 30, 22, 18, 255, 6 };

        [Test]
        public void WhiteLabiChangesFurButKeepsEyesAndCheeks()
        {
            var img = Image(Cream, Pink, Eye);
            int changed = LumiPortraitRules.RecolorAll(img, "mouse");
            Assert.AreEqual(100, changed, "흰 털만 바뀐다");
            Assert.AreNotEqual(240, img[0], "털 색이 바뀐다");
            int pink = 100 * 4, eye = 106 * 4;
            Assert.AreEqual(230, img[pink]); Assert.AreEqual(150, img[pink + 1]); Assert.AreEqual(160, img[pink + 2]);
            Assert.AreEqual(30, img[eye]); Assert.AreEqual(22, img[eye + 1]);
        }

        [Test]
        public void ColoredFurIsTheBodyWhenItIsWidest()
        {
            // 주황 여우: 주황이 가장 넓으면 주황을 바꾸고 흰 배는 그대로.
            var img = Image(Orange, Cream, Pink, Eye);
            int body = LumiPortraitRules.FindBody(img);
            Assert.That(body, Is.GreaterThanOrEqualTo(0), "색 있는 털이 몸 바탕");
            LumiPortraitRules.RecolorAll(img, "fox");
            Assert.AreNotEqual(214, img[0], "주황 털이 바뀐다");
            int cream = 120 * 4;
            Assert.AreEqual(240, img[cream], "흰 배는 그대로");
        }

        [Test]
        public void GreyFurIsTheBodyForGreyLabi()
        {
            var img = Image(Grey, Cream, Eye);
            Assert.AreEqual(LumiPortraitRules.DarkNeutral, LumiPortraitRules.FindBody(img));
            LumiPortraitRules.RecolorAll(img, "mouse");
            Assert.AreNotEqual(110, img[0], "회색 털도 바뀐다");
            int eye = 240 * 4;
            Assert.AreEqual(30, img[eye], "눈은 그대로");
        }

        [Test]
        public void TransparentPixelsStayUntouched()
        {
            var img = Image(Cream, new byte[] { 240, 232, 214, 0, 4 });
            LumiPortraitRules.RecolorAll(img, "mouse");
            Assert.AreEqual(240, img[100 * 4]);
        }

        [Test]
        public void ColoredFurGetsTheFarthestColorAndNeutralFurIsFixedPerSpecies()
        {
            // 주황 털(색상 약 0.06) → 가장 먼 하늘빛.
            int orangeBody = LumiPortraitRules.FindBody(Image(Orange, Eye));
            Assert.That(LumiPortraitRules.PaletteHue(LumiPortraitRules.ColorIndexFor("fox", orangeBody)), Is.EqualTo(0.57).Within(1e-9));
            // 흰·회색 털은 종 이름으로 정해져 늘 같다.
            Assert.AreEqual(LumiPortraitRules.ColorIndexFor("wolf", LumiPortraitRules.DarkNeutral), LumiPortraitRules.ColorIndexFor("wolf", LumiPortraitRules.DarkNeutral));
            for (int i = 0; i < 40; i++)
                Assert.That(LumiPortraitRules.ColorIndexFor("labi" + i, LumiPortraitRules.LightNeutral), Is.InRange(0, LumiPortraitRules.PaletteCount - 1));
        }

        [Test]
        public void NoLumiColorIsGrey()
        {
            // 사용자 12-19: 은빛(회색)으로 보이면 안 된다. 어느 색이든 채도가 눈에 보이게 남는다.
            for (int c = 0; c < LumiPortraitRules.PaletteCount; c++)
            {
                byte r, g, b;
                LumiPortraitRules.LumiColor(120, 115, 110, c, out r, out g, out b);
                int max = System.Math.Max(r, System.Math.Max(g, b)), min = System.Math.Min(r, System.Math.Min(g, b));
                Assert.That(max - min, Is.GreaterThan(40), "색 " + c);
            }
        }

        [Test]
        public void WipeRunsAfterThePortraitPopsAndBeforeTheWindowIsDone()
        {
            Assert.AreEqual(0, LumiPortraitRules.Wipe(TameResultRules.LabiAt + VisitResultRules.PopSeconds));
            Assert.AreEqual(1, LumiPortraitRules.Wipe(LumiPortraitRules.WipeAt + LumiPortraitRules.WipeSeconds));
            Assert.That(LumiPortraitRules.WipeAt + LumiPortraitRules.WipeSeconds, Is.LessThan(TameResultRules.DoneAt(0)), "창이 다 나오기 전에 끝난다");
            Assert.AreEqual(1, LumiPortraitRules.Wipe(999), "건너뛰면 바로 다 바뀐 모습");
            Assert.AreEqual(1, LumiPortraitRules.Band(999));
        }
    }
}
