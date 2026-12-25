// 역할: 도움말 카드 새 화풍 표(HelpArtTable) 검사 — 카드마다 배경 그림이 있고, 표의 그림 파일이 실제로 있고, 큰 건물 지붕이 잘리지 않고, 움직임이 작은지.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HelpArtTableTests
    {
        private static string ResourceFile(string folder, string path)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets/_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "저장소 폴더를 찾지 못했다");
            return Path.Combine(dir.FullName, "Assets/_Project/Art/" + folder + "/Resources/" + path + ".bytes");
        }

        [Test]
        public void EveryCardHasNewBackdropFile()
        {
            // 배경이 없는 카드는 옛 땅 무늬로 그려져 새 그림과 섞여 보인다(오류 없음) → 여기서 잡는다
            foreach (var key in TutorialArt.Keys)
            {
                var path = HelpArtTable.BackdropOf(TutorialArt.For(key));
                Assert.IsNotNull(path, key + ": 배경");
                Assert.IsTrue(File.Exists(ResourceFile("Tutorial", path)), key + ": " + path);
            }
            Assert.IsTrue(File.Exists(ResourceFile("Tutorial", HelpArtTable.IconFile)));
        }

        [Test]
        public void EveryOverlaySignHasNewIcon()
        {
            foreach (var key in TutorialArt.Keys)
                foreach (var l in TutorialArt.For(key).Layers)
                    if (l.Overlay) Assert.GreaterOrEqual(HelpArtTable.IconOf(l.Key), 0, key + ": 옛 표시 그림 " + l.Key);
        }

        [Test]
        public void IconsStayInsideSheetAndApart()
        {
            for (int i = 0; i < HelpArtTable.IconCount; i++)
            {
                var a = HelpArtTable.IconAt(i);
                Assert.IsTrue(a.X >= 0 && a.Y >= 0 && a.X + a.W <= HelpArtTable.IconW && a.Y + a.H <= HelpArtTable.IconH, a.Key);
                for (int j = i + 1; j < HelpArtTable.IconCount; j++)
                {
                    var b = HelpArtTable.IconAt(j);
                    Assert.IsFalse(a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H, a.Key + " 과 " + b.Key + " 칸이 겹친다");
                }
            }
        }

        [Test]
        public void TallBuildingIsLoweredNotCut()
        {
            // 새 화풍 목장·오두막은 옛 그림보다 커서 지붕이 카드 위로 잘렸다
            Assert.LessOrEqual(HelpArtTable.FootY(16f, 58f) + 58f, TutorialArt.DesignHeight);
            Assert.AreEqual(16f, HelpArtTable.FootY(16f, 30f));
            Assert.AreEqual(0f, HelpArtTable.FootY(16f, 80f));
        }

        [Test]
        public void SignsMoveGently()
        {
            foreach (HelpMotion m in System.Enum.GetValues(typeof(HelpMotion)))
                for (int i = 0; i < 100; i++)
                {
                    float dx, dy, scale, alpha;
                    HelpArtTable.Move(m, i * 0.05, i % 5, out dx, out dy, out scale, out alpha);
                    Assert.LessOrEqual(System.Math.Abs(dx), 2f, m.ToString());
                    Assert.LessOrEqual(System.Math.Abs(dy), 5f, m.ToString());
                    Assert.IsTrue(scale > 0.6f && scale < 1.2f, m + " 크기 " + scale);
                    Assert.IsTrue(alpha >= 0f && alpha <= 1.001f, m + " 투명도 " + alpha);
                }
        }
    }
}
