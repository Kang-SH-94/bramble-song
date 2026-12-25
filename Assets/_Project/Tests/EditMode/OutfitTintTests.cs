// 역할: 새 화풍 목동에 옷장 색을 입히는 규칙(OutfitTint) 검사 — 옷만 골라 칠하고 머리카락·피부·배낭·바지는 그대로인지, 명암이 남는지, 그림 파일이 있는지.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OutfitTintTests
    {
        // 색은 모두 실제 그림에서 잰 값이다
        [TestCase(216, 165, 94, OutfitArea.Head, 0)]   // 모자
        [TestCase(151, 125, 70, OutfitArea.Head, 0)]   // 모자 그늘
        [TestCase(175, 0, 0, OutfitArea.Body, 1)]      // 남자 목도리
        [TestCase(218, 3, 26, OutfitArea.Body, 1)]     // 여자 목도리
        [TestCase(147, 53, 38, OutfitArea.Body, 1)]    // 목도리 햇빛 가장자리(왼쪽 보기)
        [TestCase(196, 84, 70, OutfitArea.Body, 1)]    // 목도리와 피부가 섞인 가장자리
        [TestCase(118, 107, 60, OutfitArea.Body, 2)]   // 남자 웃옷
        [TestCase(129, 115, 67, OutfitArea.Body, 2)]   // 여자 웃옷
        [TestCase(89, 88, 45, OutfitArea.Body, 2)]     // 웃옷 그늘
        [TestCase(118, 77, 62, OutfitArea.Head, -1)]   // 머리카락
        [TestCase(252, 214, 200, OutfitArea.Head, -1)] // 피부
        [TestCase(60, 170, 60, OutfitArea.Head, -1)]   // 남자 초록 눈
        [TestCase(180, 165, 117, OutfitArea.Body, -1)] // 소매
        [TestCase(200, 180, 136, OutfitArea.Body, -1)] // 바지
        [TestCase(90, 29, 3, OutfitArea.Body, -1)]     // 배낭
        [TestCase(216, 165, 94, OutfitArea.None, -1)]  // 옷이 없는 자리
        [TestCase(216, 165, 94, OutfitArea.Body, -1)]  // 몸 자리에서는 밀짚색(배낭 위 담요)을 모자로 보지 않는다
        public void FindsOnlyClothes(int r, int g, int b, OutfitArea area, int part)
        {
            Assert.AreEqual(part, OutfitTint.PartOf((byte)r, (byte)g, (byte)b, area));
        }

        [Test]
        public void PaintKeepsLightAndShade()
        {
            var navy = new byte[] { 60, 95, 140 };
            byte r = 215, g = 163, b = 90, dr = 151, dg = 125, db = 70;
            OutfitTint.Paint(0, navy, ref r, ref g, ref b);
            OutfitTint.Paint(0, navy, ref dr, ref dg, ref db);
            Assert.AreEqual(60, r, 1);
            Assert.AreEqual(140, b, 1);
            Assert.Less(dr, r, "그늘은 그늘로 남는다");
            Assert.Less(db, b);
            byte wr = 255, wg = 200, wb = 120;
            OutfitTint.Paint(0, new byte[] { 250, 250, 240 }, ref wr, ref wg, ref wb);
            Assert.AreEqual(255, wr, "밝은 색이 넘쳐 어두운 색으로 돌아가지 않는다");
        }

        [Test]
        public void HeadAndBodyRowsDoNotMix()
        {
            Assert.AreEqual(OutfitArea.Head, OutfitTint.AreaOfRow(0.1f));
            Assert.AreEqual(OutfitArea.None, OutfitTint.AreaOfRow(0.34f)); // 얼굴
            Assert.AreEqual(OutfitArea.Body, OutfitTint.AreaOfRow(0.6f));
            Assert.AreEqual(OutfitArea.None, OutfitTint.AreaOfRow(0.95f)); // 장화
        }

        [Test]
        public void RigHasHeadAndBodyInEveryView()
        {
            // 부위 이름이 바뀌면 그 방향만 옷 색이 조용히 안 입혀진다
            foreach (var parts in new[] { ShepherdRigTable.Male, ShepherdRigTable.Female })
                for (int view = 0; view < 3; view++)
                {
                    int head = 0, body = 0;
                    foreach (var p in parts)
                    {
                        if (p.View != view) continue;
                        if (OutfitTint.AreaOfPart(p.Name) == OutfitArea.Head) head++;
                        if (OutfitTint.AreaOfPart(p.Name) == OutfitArea.Body) body++;
                    }
                    Assert.AreEqual(1, head, "머리, 방향 " + view);
                    Assert.AreEqual(1, body, "몸, 방향 " + view);
                }
        }

        [TestCase("wardrobe_m")]
        [TestCase("wardrobe_f")]
        public void PortraitFileExists(string name)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets/_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            Assert.IsTrue(File.Exists(Path.Combine(dir.FullName, "Assets/_Project/Art/NewArt/Resources/NewArt/" + name + ".bytes")), name);
        }
    }
}
