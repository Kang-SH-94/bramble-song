// 역할: 두 배 촘촘 그림(1920×1080 그림판, NewArtRules.HiResEnabled)의 파일 약속을 지키는 테스트.
// 왜: 구운 바닥 넷 조각이 하나라도 빠지거나 크기가 안 맞으면 바닥 사이에 틈이 생기거나 칸 지도와 그림이 어긋난다.
//   두 배 묶음 그림은 1배 묶음과 같은 칸 배치를 좌표 두 배로 쓰므로, 크기가 정확히 두 배가 아니면 그림이 엉뚱하게 잘린다.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HiResArtTests
    {
        private const string Folder = "Assets/_Project/Art/NewArt/Resources/NewArt/";

        private static string Root()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "Assets/_Project"))) root = Path.GetDirectoryName(root);
            return root ?? Directory.GetCurrentDirectory();
        }

        /// <summary>JPG·PNG 머리에서 너비·높이만 읽는다(엔진 없이). 모르면 0.</summary>
        private static void ImageSize(string path, out int w, out int h)
        {
            var b = File.ReadAllBytes(path); w = h = 0;
            if (b.Length > 24 && b[0] == 0x89) { w = b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]; h = b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]; return; }
            for (int i = 2; i + 8 < b.Length;)
            {
                if (b[i] != 0xFF) { i++; continue; }
                int m = b[i + 1];
                if (m == 0xC0 || m == 0xC2) { h = b[i + 5] << 8 | b[i + 6]; w = b[i + 7] << 8 | b[i + 8]; return; }
                i += 2 + (b[i + 2] << 8 | b[i + 3]);
            }
        }

        [Test]
        public void TileCellsCoverTwoByTwoOnce()
        {
            Assert.AreEqual(4, NewArtRules.HiResTileSuffix.Length);
            var seen = new bool[4];
            for (int i = 0; i < 4; i++)
            {
                int c, r; NewArtRules.HiResTileCell(i, out c, out r);
                Assert.That(c, Is.InRange(0, 1)); Assert.That(r, Is.InRange(0, 1));
                Assert.IsFalse(seen[r * 2 + c], "같은 자리 두 번: " + i); seen[r * 2 + c] = true;
                StringAssert.StartsWith(NewArtRules.HiResSuffix, NewArtRules.HiResTileSuffix[i]);
            }
        }

        [Test]
        public void BakedTilesAreCompleteAndTwiceTheOneTimesGround()
        {
            // 두 배로 구운 바닥(<이름>_2x_t0~t3)이 있으면: 넷 다 있고, 조각마다 2048 이하, 합친 크기 = 1배 바닥 × 2
            string dir = Path.Combine(Root(), Folder);
            if (!Directory.Exists(dir)) return;
            foreach (var t0 in Directory.GetFiles(dir, "*" + NewArtRules.HiResTileSuffix[0] + ".bytes"))
            {
                string name = Path.GetFileName(t0).Replace(NewArtRules.HiResTileSuffix[0] + ".bytes", "");
                int[] ws = new int[4], hs = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    string p = Path.Combine(dir, name + NewArtRules.HiResTileSuffix[i] + ".bytes");
                    Assert.IsTrue(File.Exists(p), "조각 빠짐: " + p);
                    ImageSize(p, out ws[i], out hs[i]);
                    Assert.That(ws[i], Is.InRange(1, 2048), p); Assert.That(hs[i], Is.InRange(1, 2048), p);
                }
                // 같은 줄은 높이가, 같은 칸 줄은 너비가 같아야 틈이 없다
                Assert.AreEqual(hs[0], hs[1], name); Assert.AreEqual(hs[2], hs[3], name);
                Assert.AreEqual(ws[0], ws[2], name); Assert.AreEqual(ws[1], ws[3], name);
                string one = Path.Combine(dir, name + ".bytes");
                Assert.IsTrue(File.Exists(one), "1배 바닥이 있어야 두 배를 끌 수 있다: " + one);
                int w1, h1; ImageSize(one, out w1, out h1);
                Assert.AreEqual(w1 * 2, ws[0] + ws[1], name); Assert.AreEqual(h1 * 2, hs[0] + hs[2], name);
            }
        }

        [Test]
        public void HiResAtlasIsExactlyTwiceTheOneTimesAtlas()
        {
            // 두 배 묶음(<이름>_2x)은 1배 묶음 칸 표를 좌표 두 배로 쓴다(NewArtSprites.AddAtlas)
            string dir = Path.Combine(Root(), Folder);
            if (!Directory.Exists(dir)) return;
            foreach (var p in Directory.GetFiles(dir, "*_atlas" + NewArtRules.HiResSuffix + ".bytes"))
            {
                string one = p.Replace(NewArtRules.HiResSuffix + ".bytes", ".bytes");
                Assert.IsTrue(File.Exists(one), one);
                int w1, h1, w2, h2; ImageSize(one, out w1, out h1); ImageSize(p, out w2, out h2);
                Assert.AreEqual(w1 * 2, w2, p); Assert.AreEqual(h1 * 2, h2, p);
                Assert.That(w2, Is.AtMost(2048), p); Assert.That(h2, Is.AtMost(2048), p);
            }
        }
    }
}
