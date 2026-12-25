// 역할: 숲속 빈터 메인 화면(TitleGladeRules)의 배치·연출·그림 자리 표 테스트.
// 왜: 화면 비율에 따라 메뉴 판이 라비를 덮거나 화면 밖으로 나가는 일, 그림 칸 이름이 어긋나 인물이 안 보이는 일을 막는다.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TitleGladeTests
    {
        // 자동 검사는 다른 폴더에서 돌기도 해서 위로 올라가며 저장소를 찾는다
        private static readonly string ArtFolder = FindArt();

        private static string FindArt()
        {
            for (var d = new DirectoryInfo(System.AppContext.BaseDirectory); d != null; d = d.Parent)
            {
                string path = Path.Combine(d.FullName, "Assets", "_Project", "Art", "Title", "Resources", "TitleArt");
                if (Directory.Exists(path)) return path + Path.DirectorySeparatorChar;
            }
            return "Assets/_Project/Art/Title/Resources/TitleArt/"; // Unity 안에서는 프로젝트 폴더가 기준이다
        }

        // 논리 화면 크기: 16:9, 16:10, 21:9, 4:3
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 864, 540 }, new[] { 1260, 540 }, new[] { 720, 540 } };

        [Test]
        public void MenuFitsOnScreenAndRowsDoNotOverlap()
        {
            foreach (var s in Screens)
                foreach (int tickets in new[] { 0, 2 }) // 출시 빌드, 개발 빌드
                {
                    UiRect plate;
                    var rows = TitleGladeRules.MenuRows(s[0], s[1], 5, tickets, out plate);
                    Assert.IsTrue(plate.Inside(new UiRect(0, 0, s[0], s[1])), "판 " + plate);
                    Assert.Greater(plate.Y, s[1] * 0.32f, "판이 로고 자리를 덮지 않는다");
                    for (int i = 0; i < rows.Length; i++)
                    {
                        Assert.IsTrue(rows[i].Inside(plate), "줄 " + i);
                        if (i > 0) Assert.IsFalse(rows[i].Overlaps(rows[i - 1]), "줄 " + i);
                    }
                }
        }

        [Test]
        public void MenuNeverCoversTheCast()
        {
            foreach (float w in new[] { 1440f, 1728f, 1920f, 2520f })
            {
                float right = w / 2f + TitleGladeRules.CastShift(w) + TitleGladeRules.CastRight;
                Assert.LessOrEqual(right, w - TitleGladeRules.MenuSpace + 0.01f, "너비 " + w);
            }
            Assert.AreEqual(0f, TitleGladeRules.CastShift(1920f), "16:9에서는 가운데 그대로");
        }

        [Test]
        public void ActorsAreDrawnBackToFront()
        {
            for (int i = 1; i < TitleGladeRules.Cast.Length; i++)
                Assert.GreaterOrEqual(TitleGladeRules.Cast[i].FootY, TitleGladeRules.Cast[i - 1].FootY, TitleGladeRules.Cast[i].Name);
        }

        [Test]
        public void EndSceneShowsEverythingAndMenuWaits()
        {
            float end = TitleGladeRules.Total;
            for (int i = 0; i < TitleGladeRules.Cast.Length; i++) Assert.AreEqual(1f, TitleGladeRules.Actor(i, end), 0.001f, "인물 " + i);
            for (int i = 0; i < 6; i++) Assert.AreEqual(1f, TitleGladeRules.Letter(i, end), 0.001f, "글자 " + i);
            Assert.AreEqual(1f, TitleGladeRules.Subtitle(end), 0.001f);
            Assert.AreEqual(1f, TitleGladeRules.Menu(end), 0.001f);
            Assert.AreEqual(0f, TitleGladeRules.Menu(TitleGladeRules.MenuStart));
            Assert.IsFalse(TitleGladeRules.Done(end - 0.01f));
        }

        [Test]
        public void BitsStayNearTheScreen()
        {
            for (int i = 0; i < TitleGladeRules.Motes + TitleGladeRules.Petals; i++)
                for (float t = 0f; t < 600f; t += 37f)
                {
                    var b = TitleGladeRules.Bit(i, t, 1920f);
                    Assert.That(b.X, Is.InRange(0f, 1920f));
                    Assert.That(b.Y, Is.InRange(-41f, 1121f));
                    Assert.That(b.Alpha, Is.InRange(0f, 1f));
                }
        }

        [Test]
        public void ArtTablesHaveEveryPieceInsideTheAtlas()
        {
            float scale;
            var cast = TitleGladeRules.Parse(File.ReadAllText(ArtFolder + "glade_cast_map.txt"), out scale);
            foreach (var a in TitleGladeRules.Cast) Assert.IsTrue(cast.Exists(p => p.Name == a.Name), a.Name);
            foreach (var n in new[] { "petal", "mote", "shade", "ticket", "ticket_on", "band" }) Assert.IsTrue(cast.Exists(p => p.Name == n), n);
            CheckInside(cast, "glade_cast.bytes");
            foreach (var lang in new[] { "ko", "en", "ja", "zh" })
            {
                var logo = TitleGladeRules.Parse(File.ReadAllText(ArtFolder + "glade_logo_" + lang + "_map.txt"), out scale);
                Assert.Greater(scale, 1f, lang);
                Assert.GreaterOrEqual(logo.FindAll(p => p.Name == "letter").Count, 2, lang);
                Assert.AreEqual(1, logo.FindAll(p => p.Name == "sub").Count, lang);
                CheckInside(logo, "glade_logo_" + lang + ".bytes");
                // 좁은 화면(4:3)에서도 로고가 잘리지 않는다
                foreach (var p in logo) Assert.LessOrEqual(System.Math.Abs(p.X) + p.Rect.W / scale / 2f, 720f, lang + " " + p.Name);
            }
        }

        private static void CheckInside(System.Collections.Generic.List<GladePiece> pieces, string png)
        {
            // PNG 머리말 16~23바이트 = 너비·높이
            var b = File.ReadAllBytes(ArtFolder + png);
            int w = b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], h = b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23];
            Assert.LessOrEqual(w, 2048);
            Assert.LessOrEqual(h, 2048);
            foreach (var p in pieces)
                Assert.IsTrue(p.Rect.W > 0 && p.Rect.H > 0 && p.Rect.X + p.Rect.W <= w && p.Rect.Y + p.Rect.H <= h, png + " " + p.Name);
        }
    }
}
