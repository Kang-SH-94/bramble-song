// 역할: 도감·달래기 큰 라비 그림(고퀄 초상, Art/Portraits/Resources/RabiPortraits/<id>/)의 파일 규칙을 검사한다.
// 그림은 PNG 바이트를 .bytes로 둔다(PortraitPngLoader). 왜: 그림 층은 코드가 이름으로만 찾는다(Resources.Load). 이름이 틀리거나 층 크기가 다르면 오류 없이 어긋나 그려진다(작업 규칙 9번).
using System;
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitHqArtTests
    {
        /// <summary>RabiPortrait.Load가 찾는 이름(+ 다른 모양). 이 밖의 이름은 아무도 안 쓰는 파일이다.</summary>
        private static readonly HashSet<string> KnownLayers = new HashSet<string>
        {
            "body", "head", "tail", "ear", "leg_front", "leg_back", "head_blink", "tail_alt", "ear_alt",
        };

        private static string FindRoot()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Portraits", "Resources", "RabiPortraits");
                    if (Directory.Exists(path)) return path;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        /// <summary>PNG 머리(IHDR)에서 너비·높이만 읽는다(엔진 없이).</summary>
        private static void PngSize(string path, out int w, out int h)
        {
            using (var f = File.OpenRead(path))
            {
                var b = new byte[24];
                Assert.AreEqual(24, f.Read(b, 0, 24), path);
                Assert.AreEqual(0x89, b[0], "PNG가 아님: " + path);
                w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
            }
        }

        [Test]
        public void EverySpeciesHasPortraitLayers()
        {
            string root = FindRoot();
            Assert.IsNotNull(root, "RabiPortraits 폴더를 찾지 못함");
            foreach (var id in MonsterCatalog.All.Keys)
            {
                string dir = Path.Combine(root, id);
                Assert.IsTrue(File.Exists(Path.Combine(dir, "body.bytes")), id + ": body.bytes 없음(초상이 게임 그림 확대로 돌아간다)");
                Assert.IsTrue(File.Exists(Path.Combine(dir, "head.bytes")), id + ": head.bytes 없음");
                // 달빛토끼는 그림에서 늘 눈을 감고 있다(고요히 명상하는 모습): 감은 눈에 깜빡임을 덧그리면 눈이 두 겹이 된다.
                // 꿈나무늘보(12-20)도 늘 졸린 반쯤 감은 눈이라 깜빡임을 덧그리지 않는다.
                Assert.IsTrue(File.Exists(Path.Combine(dir, "head_blink.bytes")) || id == "butterfly" || id == "rabbit" || id == "sloth", id + ": head_blink.bytes 없음(깜빡임이 안 보인다)");
            }
        }

        [Test]
        public void PoseImagesUseKnownNamesAndSameCanvas()
        {
            // 자세 그림(RabiPoses/<id>/<자세>.bytes)은 RabiPortrait가 이름으로만 찾는다. 이름이 틀리면 오류 없이 옆모습만 보인다.
            string root = FindRoot();
            Assert.IsNotNull(root);
            string poses = Path.Combine(Path.GetDirectoryName(root), "RabiPoses");
            if (!Directory.Exists(poses)) return; // 자세 그림이 아직 하나도 없으면 검사할 것이 없다
            var known = new HashSet<string>();
            for (int i = 1; i <= 5; i++) known.Add(PortraitPoseRules.FileName((PortraitPoseKind)i));
            int count = 0;
            foreach (string dir in Directory.GetDirectories(poses))
            {
                string id = Path.GetFileName(dir);
                Assert.IsNotNull(MonsterCatalog.Get(id), "없는 종 id 폴더: " + id);
                PngSize(Path.Combine(root, id, "body.bytes"), out int bw, out int bh);
                foreach (string png in Directory.GetFiles(dir, "*.bytes"))
                {
                    string name = Path.GetFileNameWithoutExtension(png);
                    Assert.IsTrue(known.Contains(name), id + ": 모르는 자세 이름 " + name);
                    StringAssert.Contains("TextScriptImporter:", File.ReadAllText(png + ".meta"), id + "/" + name + " .meta가 글 자산이 아님");
                    // 옆모습과 같은 캔버스라야 자세가 바뀔 때 크기·발밑 자리가 튀지 않는다.
                    PngSize(png, out int w, out int h);
                    Assert.AreEqual(bw, w, id + "/" + name + " 캔버스 너비가 옆모습과 다름");
                    Assert.AreEqual(bh, h, id + "/" + name + " 캔버스 높이가 옆모습과 다름");
                    count++;
                }
            }
            Assert.Greater(count, 0);
        }

        [Test]
        public void LayersShareOneCanvasAndKnownNames()
        {
            string root = FindRoot();
            Assert.IsNotNull(root);
            foreach (string dir in Directory.GetDirectories(root))
            {
                string id = Path.GetFileName(dir);
                Assert.IsNotNull(MonsterCatalog.Get(id), "없는 종 id 폴더: " + id);
                PngSize(Path.Combine(dir, "body.bytes"), out int bw, out int bh);
                // 최대 512(작업 규칙 1번: 낱장 그림은 작게). 블록 압축이 되게 4의 배수.
                Assert.That(bw, Is.LessThanOrEqualTo(512)); Assert.That(bh, Is.LessThanOrEqualTo(512));
                Assert.AreEqual(0, bw % 4, id); Assert.AreEqual(0, bh % 4, id);
                foreach (string png in Directory.GetFiles(dir, "*.bytes"))
                {
                    string name = Path.GetFileNameWithoutExtension(png);
                    Assert.IsTrue(KnownLayers.Contains(name), id + ": 모르는 층 이름 " + name);
                    Assert.IsTrue(File.Exists(png + ".meta"), id + ": .meta 없음 " + name);
                    // 그림(TextureImporter) .meta는 Unity가 처음 열 때 자기 형식으로 다시 써서 변경 목록에 뜬다(236개 버그).
                    // 글 자산(TextScriptImporter)으로 두어야 받아오기 → Play 뒤 변경 목록이 빈다(작업 규칙 4번).
                    string meta = File.ReadAllText(png + ".meta");
                    StringAssert.Contains("TextScriptImporter:", meta, id + "/" + name + " .meta가 글 자산이 아님");
                    PngSize(png, out int w, out int h);
                    Assert.AreEqual(bw, w, id + "/" + name + " 캔버스 너비가 body와 다름");
                    Assert.AreEqual(bh, h, id + "/" + name + " 캔버스 높이가 body와 다름");
                }
            }
        }

        [Test]
        public void SmoothArtMovesInCanvasScaledSteps()
        {
            // 픽셀 그림은 1칸 = 1픽셀 그대로, 큰 그림은 캔버스 높이에 비례(높이 256 → 약 4.3픽셀).
            Assert.AreEqual(1f, PortraitMotion.MotionUnit(40, false));
            Assert.AreEqual(1f, PortraitMotion.MotionUnit(256, false));
            Assert.AreEqual(256f / PortraitMotion.SmoothUnitDivisor, PortraitMotion.MotionUnit(256, true), 1e-4);
            Assert.AreEqual(1f, PortraitMotion.MotionUnit(20, true)); // 아주 작은 매끈한 그림도 1보다 작게 줄지 않는다
            Assert.AreEqual(1f, PortraitMotion.MotionUnit(0, true));
        }

        [Test]
        public void SmoothArtPartsMoveLessSoNeckDoesNotSink()
        {
            // 12-17 소감: 수채 초상의 고개 끄덕임(2칸)에 목이 몸으로 파고들었다. 높이 256 그림에서 부위 최대 이동이 4픽셀 아래여야 한다.
            float unit = PortraitMotion.MotionUnit(256, true);
            float nod = 2f * PortraitMotion.PartScale(true) * unit;
            Assert.Less(nod, 4f);
            Assert.Greater(nod, 1f); // 그래도 움직임은 보여야 한다
            Assert.AreEqual(1f, PortraitMotion.PartScale(false)); // 픽셀 초상은 칸 단위 그대로
        }
    }
}
