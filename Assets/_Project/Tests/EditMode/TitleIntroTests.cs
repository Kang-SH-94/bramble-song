// 역할: 타이틀 "라비 하모니" 여는 연출 시간표(TitleIntroRules)와 로고 자리 표(TitleArtLayout·실제 그림 파일) 테스트.
// 왜: 마지막 합주 음표가 늦게 닿아 '하모니' 글자가 덜 핀 채 메뉴가 뜨거나, 연출 중에 메뉴가 보이거나,
//     언어별 로고 그림 칸이 아틀라스 밖을 가리켜 글자가 깨져 보이는 일을 막는다.
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TitleIntroTests
    {
        [Test]
        public void EndSceneShowsEveryPieceAndMenu()
        {
            var s = TitleIntroRules.At(TitleIntroRules.Total);
            Assert.AreEqual(1f, s.Ribbon); Assert.AreEqual(1f, s.Subtitle); Assert.AreEqual(1f, s.Glow);
            Assert.AreEqual(1f, s.Front); Assert.AreEqual(1f, s.Ensemble); Assert.AreEqual(1f, s.Menu);
            Assert.Less(s.Curl, 0f, "끝 장면에는 날아가는 음표가 없다");
            for (int i = 0; i < TitleIntroRules.MaxVoices; i++)
                Assert.AreEqual(1f, TitleIntroRules.BackBloom(i, 1f), "하모니 조각 " + i + "은 끝 장면에 다 피어 있다");
            Assert.IsTrue(TitleIntroRules.Done(TitleIntroRules.Total));
        }

        [Test]
        public void LastHarmonyPieceBloomsBeforeEnsembleEnds()
        {
            // 끝 장면 지름길(ensemble>=1) 없이도 마지막 조각이 합주 끝에 맞춰 다 피어야 한다(덜 핀 채 메뉴가 뜨지 않게).
            int last = TitleIntroRules.MaxVoices - 1;
            Assert.Greater(TitleIntroRules.BackBloom(last, 0.999f), 0.98f);
            Assert.AreEqual(0f, TitleIntroRules.BackBloom(0, 0f), "합주 전에는 하모니가 없다");
            // 조각은 차례로 핀다
            Assert.Greater(TitleIntroRules.BackBloom(0, 0.7f), TitleIntroRules.BackBloom(last, 0.7f));
        }

        [Test]
        public void MenuWaitsForIntroAndPhasesGoInOrder()
        {
            for (float t = 0f; t < TitleIntroRules.EnsembleEnd; t += 0.05f)
            {
                var s = TitleIntroRules.At(t);
                Assert.AreEqual(0f, s.Menu, "연출 중(" + t + "초)에는 메뉴가 없다");
                Assert.IsFalse(TitleIntroRules.Done(t));
                if (s.Subtitle > 0f) Assert.AreEqual(1f, s.Ribbon, "리본이 다 펼쳐진 뒤 부제");
                if (s.Glow > 0f) Assert.AreEqual(1f, s.Subtitle, "부제가 다 얹힌 뒤 라비가 물듦");
                if (s.Ensemble > 0f) Assert.AreEqual(1f, s.Front, "로고 '라비'가 앉은 뒤 합주");
            }
            Assert.AreEqual(0f, TitleIntroRules.At(0f).Ribbon);
            Assert.AreEqual(1f, TitleIntroRules.At(TitleIntroRules.CurlEnd).Front, "음표가 닿을 때 '라비'가 다 앉아 있다");
        }

        [Test]
        public void NotePathsStartAtSourceAndLandOnTarget()
        {
            float x, y;
            TitleIntroRules.CurlPoint(600f, 220f, 370f, 156f, 0f, out x, out y);
            Assert.AreEqual(600f, x, 0.01f); Assert.AreEqual(220f, y, 0.01f);
            TitleIntroRules.CurlPoint(600f, 220f, 370f, 156f, 1f, out x, out y);
            Assert.AreEqual(370f, x, 0.01f); Assert.AreEqual(156f, y, 0.01f);
            TitleIntroRules.EnsemblePoint(168f, 330f, 486f, 116f, 1f, out x, out y);
            Assert.AreEqual(486f, x, 0.01f); Assert.AreEqual(116f, y, 0.01f);
            // 직선이 아니라 위로 휘어 솟는다: 가운데쯤이 두 끝을 이은 곧은 선(y 223)보다 한참 위(y가 작다)
            TitleIntroRules.EnsemblePoint(168f, 330f, 486f, 116f, 0.5f, out x, out y);
            Assert.Less(y, (330f + 116f) / 2f - 40f);
        }

        [Test]
        public void ParsesLayoutAndSkipsBrokenLines()
        {
            const string text = "# 주석\ncanvas\t960\t540\t2\nribbon\t2\t2\t100\t50\t308\t186\nimg\tnote\t110\t2\t56\t68\n" +
                                "img\tdot\t170\t2\t12\t12\nimg\tring\t190\t2\t208\t148\nfront\t0\t1\t2\t3\t4\t338.8\t125.4\n" +
                                "back\t0\t5\t6\t7\t8\t486.5\t116.4\nsub\t0\tsub\t9\t9\t9\t9\t360.2\t232.6\n" +
                                "sub\t1\tgold\t1\t1\t1\t1\t400\t230\t2\t2\t2\t2\nsub\t2\tbroken\ncurl\t1\t2\t3\t4\nvoice\t0\t168\t330\t244\t168\t170\n";
            var l = TitleArtLayout.Parse(text);
            Assert.IsTrue(l.IsValid);
            Assert.AreEqual(2, l.ArtScale);
            Assert.AreEqual(1, l.Front.Count); Assert.AreEqual(1, l.Back.Count);
            Assert.AreEqual(2, l.Subtitle.Count, "깨진 줄은 건너뛴다");
            Assert.AreEqual(TitleSubKind.Gold, l.Subtitle[1].Kind);
            Assert.AreEqual(2, l.Subtitle[1].Lit.X);
            Assert.AreEqual(338.8f, l.Front[0].X, 0.001f);
            Assert.AreEqual(1, l.Voices.Count);
            Assert.IsFalse(TitleArtLayout.Parse("").IsValid);
        }

        [Test]
        public void RealTitleArtFitsAtlasForEveryLanguage()
        {
            string dir = FindTitleArtDir();
            Assert.IsNotNull(dir, "TitleArt 폴더를 찾지 못함 (tools/title/build_title_art.py로 만든다)");
            foreach (var code in new[] { "ko", "en", "ja", "zh" })
            {
                var l = TitleArtLayout.Parse(File.ReadAllText(Path.Combine(dir, "layout_" + code + ".txt")));
                Assert.IsTrue(l.IsValid, code + " 자리 표가 비었다");
                Assert.LessOrEqual(l.Back.Count, TitleIntroRules.MaxVoices, code + ": 하모니 조각이 합주 라비 수보다 많다");
                Assert.GreaterOrEqual(l.Voices.Count, l.Back.Count, code + ": 하모니 조각마다 소리 낼 라비가 있다");
                int w, h;
                ReadPngSize(Path.Combine(dir, "atlas_" + code + ".bytes"), out w, out h);
                Assert.LessOrEqual(Math.Max(w, h), 2048, code + ": 텍스처 상한 2048(작업 규칙 1번)");
                AssertInside(l.Ribbon, w, h, code + " 리본");
                AssertInside(l.Note, w, h, code + " 음표");
                foreach (var p in l.Front) AssertInside(p.Rect, w, h, code + " 로고 앞");
                foreach (var p in l.Back) AssertInside(p.Rect, w, h, code + " 로고 뒤");
                foreach (var p in l.Subtitle)
                {
                    AssertInside(p.Rect, w, h, code + " 부제");
                    if (p.Kind == TitleSubKind.Gold) AssertInside(p.Lit, w, h, code + " 부제 금빛");
                    Assert.That(p.X, Is.InRange(0f, l.CanvasW), code + " 부제가 화면 밖");
                    Assert.That(p.Y, Is.InRange(0f, l.CanvasH), code + " 부제가 화면 밖");
                }
            }
        }

        private static void AssertInside(AtlasRect r, int w, int h, string what)
        {
            Assert.Greater(r.W, 0, what + " 칸이 비었다");
            Assert.IsTrue(r.X >= 0 && r.Y >= 0 && r.X + r.W <= w && r.Y + r.H <= h, what + " 칸이 아틀라스 밖");
        }

        // PNG 머리(IHDR)에서 너비·높이를 읽는다(엔진 없이).
        private static void ReadPngSize(string path, out int w, out int h)
        {
            var b = new byte[24];
            using (var f = File.OpenRead(path)) f.Read(b, 0, 24);
            w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
        }

        private static string FindTitleArtDir()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Title", "Resources", "TitleArt");
                    if (Directory.Exists(path)) return path;
                    dir = dir.Parent;
                }
            }
            return null;
        }
    }
}
