// 역할: 루미 결과 창 털빛 규칙(LumiPortraitRules) 검사.
//       몸 바탕만 바뀌고 눈·선·코·볼은 그대로인지, 금빛·은빛 계열이 게임 픽셀 그림의 변종 색과 같은지, 연출 시각이 맞는지 본다.
using System;
using System.Collections.Generic;
using System.IO;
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
            int changed = LumiPortraitRules.RecolorAll(img, true);
            Assert.AreEqual(100, changed, "흰 털만 바뀐다");
            Assert.AreNotEqual(240, img[0], "털은 금빛으로");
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
            LumiPortraitRules.RecolorAll(img, false);
            Assert.AreNotEqual(214, img[0], "주황 털은 은빛으로");
            int cream = 120 * 4;
            Assert.AreEqual(240, img[cream], "흰 배는 그대로");
        }

        [Test]
        public void GreyFurIsTheBodyForGreyLabi()
        {
            var img = Image(Grey, Cream, Eye);
            Assert.AreEqual(LumiPortraitRules.DarkNeutral, LumiPortraitRules.FindBody(img));
            LumiPortraitRules.RecolorAll(img, true);
            Assert.AreNotEqual(110, img[0], "회색 털도 바뀐다");
            int eye = 240 * 4;
            Assert.AreEqual(30, img[eye], "눈은 그대로");
        }

        [Test]
        public void TransparentPixelsStayUntouched()
        {
            var img = Image(Cream, new byte[] { 240, 232, 214, 0, 4 });
            LumiPortraitRules.RecolorAll(img, true);
            Assert.AreEqual(240, img[100 * 4]);
        }

        [Test]
        public void GoldAndSilverLookDifferent()
        {
            byte gr, gg, gb, sr, sg, sb;
            LumiPortraitRules.LumiColor(200, 190, 180, true, out gr, out gg, out gb);
            LumiPortraitRules.LumiColor(200, 190, 180, false, out sr, out sg, out sb);
            Assert.That(gr, Is.GreaterThan(gb), "금빛은 붉은 쪽이 파란 쪽보다 크다");
            Assert.That(sb, Is.GreaterThanOrEqualTo(sr), "은빛은 푸른 기");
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

        private static string FindMonstersDir()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Source", "Monsters");
                    if (Directory.Exists(path)) return path;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        [Test]
        public void GoldListMatchesThePixelArtVariantLines()
        {
            string dir = FindMonstersDir();
            Assert.IsNotNull(dir, "Art/Source/Monsters 폴더를 못 찾음");
            var expected = new HashSet<string>();
            foreach (string f in Directory.GetFiles(dir, "*.txt"))
            {
                foreach (string line in File.ReadLines(f))
                {
                    if (!line.StartsWith("variant ")) continue;
                    // 금빛 변종은 y 계열(y0~y3)로 칠한다.
                    if (line.Contains("=y")) expected.Add(Path.GetFileNameWithoutExtension(f));
                    break;
                }
            }
            var actual = new HashSet<string>(LumiPortraitRules.GoldSpecies);
            CollectionAssert.AreEquivalent(expected, actual, "LumiPortraitRules 금빛 종 표를 txt variant 줄에 맞춰 주세요");
        }
    }
}
