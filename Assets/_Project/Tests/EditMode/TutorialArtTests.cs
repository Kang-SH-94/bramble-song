// 역할: 튜토리얼 설명 카드(도움말) 장면 그림 표(TutorialArt) 검사 — 모든 카드에 그림이 있고, 쓰는 그림 키가 원본에 있고, 칸 안에 들어가고, 앞뒤 순서가 맞는지.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialArtTests
    {
        private static Dictionary<string, PixelSprite> spriteOfKey;

        private static void Load()
        {
            if (spriteOfKey != null) return;
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory())
                       ?? PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory);
            Assert.IsNotNull(root, "그림 원본 폴더를 찾지 못했다");
            spriteOfKey = new Dictionary<string, PixelSprite>();
            foreach (var s in PixelArtSources.LoadAll(root))
                foreach (var f in s.Frames) spriteOfKey[f.Key] = s;
        }

        [Test]
        public void EveryCardHasScene()
        {
            var keys = TutorialFlow.CardTextKeys();
            Assert.Greater(keys.Count, 5);
            foreach (var k in keys) Assert.IsNotNull(TutorialArt.For(k), k + " 카드에 그림 장면이 없다");
            Assert.IsNull(TutorialArt.For("tutorial.move")); // 짧은 안내 줄은 그림 없이
        }

        [Test]
        public void EveryKeyExistsInArtSources()
        {
            // 없는 키는 게임에서 임시 색 덩어리로 보인다(오류 없음) → 여기서 잡는다
            Load();
            foreach (var textKey in TutorialArt.Keys)
            {
                var scene = TutorialArt.For(textKey);
                Assert.IsTrue(spriteOfKey.ContainsKey(scene.Ground), textKey + ": 땅 " + scene.Ground);
                foreach (var l in scene.Layers)
                {
                    for (int i = 0; i < l.FrameCount; i++)
                        Assert.IsTrue(spriteOfKey.ContainsKey(l.FrameKey(i)) || IsAtlasKey(l.FrameKey(i)), textKey + ": " + l.FrameKey(i));
                    if (l.Shadow != null) Assert.IsTrue(spriteOfKey.ContainsKey("shadow." + l.Shadow), textKey + ": 그림자 " + l.Shadow);
                    if (l.FrameCount > 1) Assert.Greater(l.Fps, 0f, textKey + ": " + l.Key + " 움직임 빠르기");
                }
            }
        }

        [Test]
        public void VillageCardGroundIsGrass()
        {
            // 마을 땅을 다시 구운 뒤 도움말 바닥 자리에 개울이 들어가, 라비와 목장이 물 위에 선 버그.
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory())
                       ?? PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory);
            var dir = new DirectoryInfo(root);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            NewArtAtlasTable.Entry ground = default(NewArtAtlasTable.Entry);
            foreach (var e in VillageAtlasTable.Entries) if (e.Key == "village.ground") ground = e;
            Assert.AreEqual("village.ground", ground.Key);
            for (int k = 1; k <= 2; k++) // 1배 묶음과 두 배 묶음
            {
                string file = Path.Combine(dir.FullName, "Assets/_Project/Art/NewArt/Resources/NewArt/village_atlas" + (k == 2 ? "_2x" : "") + ".bytes");
                var c = AverageColor(File.ReadAllBytes(file), ground.X * k, ground.Y * k, ground.W * k, ground.H * k);
                Assert.Greater(c[3], 250, file + ": 바닥이 비쳐 보인다");
                Assert.That(c[1] > c[0] * 1.1 && c[1] > c[2] * 1.4, file + ": 풀빛이 아니다 " + string.Join(",", c));
            }
        }

        /// <summary>PNG(8비트 RGBA, 한 장 통째) 한 구석의 평균 색. y는 아래부터(칸 표와 같은 기준).</summary>
        private static double[] AverageColor(byte[] png, int x, int y, int w, int h)
        {
            int width = 0, height = 0;
            var packed = new MemoryStream();
            for (int p = 8; p < png.Length;)
            {
                int len = png[p] << 24 | png[p + 1] << 16 | png[p + 2] << 8 | png[p + 3];
                string type = System.Text.Encoding.ASCII.GetString(png, p + 4, 4);
                if (type == "IHDR")
                {
                    width = png[p + 8] << 24 | png[p + 9] << 16 | png[p + 10] << 8 | png[p + 11];
                    height = png[p + 12] << 24 | png[p + 13] << 16 | png[p + 14] << 8 | png[p + 15];
                    Assert.AreEqual(8, png[p + 16]);
                    Assert.AreEqual(6, png[p + 17]);
                }
                else if (type == "IDAT") packed.Write(png, p + 8, len);
                p += len + 12;
            }
            packed.Position = 2; // zlib 머리 2바이트를 건너뛰면 Deflate 그대로다
            var raw = new MemoryStream();
            using (var z = new System.IO.Compression.DeflateStream(packed, System.IO.Compression.CompressionMode.Decompress)) z.CopyTo(raw);
            var data = raw.ToArray();
            int stride = width * 4;
            var prev = new byte[stride];
            var sum = new double[4];
            int top = height - y - h;
            for (int row = 0; row < top + h; row++)
            {
                // 줄마다 앞에 붙은 거름 방식(0~4)을 되돌린다
                int at = row * (stride + 1), filter = data[at];
                var line = new byte[stride];
                for (int i = 0; i < stride; i++)
                {
                    int a = i >= 4 ? line[i - 4] : 0, b = prev[i], c = i >= 4 ? prev[i - 4] : 0, add = 0;
                    if (filter == 1) add = a;
                    else if (filter == 2) add = b;
                    else if (filter == 3) add = (a + b) / 2;
                    else if (filter == 4)
                    {
                        int pa = System.Math.Abs(b - c), pb = System.Math.Abs(a - c), pc = System.Math.Abs(a + b - 2 * c);
                        add = pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
                    }
                    line[i] = (byte)(data[at + 1 + i] + add);
                }
                if (row >= top)
                    for (int i = x * 4; i < (x + w) * 4; i++) sum[i % 4] += line[i];
                prev = line;
            }
            for (int i = 0; i < 4; i++) sum[i] /= w * h;
            return sum;
        }

        // 픽셀 원본 없이 그림 묶음으로만 있는 그림(마중 자리, 나들이 도구). 묶음은 한 칸 32픽셀, 카드 표는 한 칸 16이라 절반이다.
        private static bool IsAtlasKey(string key)
        {
            foreach (var e in WelcomeAtlasTable.Entries) if (e.Key == key) return true;
            foreach (var e in OutingAtlasTable.Entries) if (e.Key == key) return true;
            foreach (var e in IsletAtlasTable.Entries) if (e.Key == key) return true;
            return false;
        }

        private static void AtlasLayerFits(string textKey, TutorialArtLayer l)
        {
            var entries = new System.Collections.Generic.List<NewArtAtlasTable.Entry>(WelcomeAtlasTable.Entries);
            entries.AddRange(OutingAtlasTable.Entries);
            entries.AddRange(IsletAtlasTable.Entries);
            foreach (var e in entries)
            {
                if (e.Key != l.Key) continue;
                float w = e.W / 2f, cx = l.X * TutorialArt.ReferenceWidth;
                Assert.That(cx - w / 2 >= 0 && cx + w / 2 <= TutorialArt.ReferenceWidth, textKey + ": " + l.Key + " 가로가 칸 밖");
                Assert.That(l.Y >= 0 && l.Y + e.H / 2f <= TutorialArt.DesignHeight, textKey + ": " + l.Key + " 세로가 칸 밖");
            }
        }

        [Test]
        public void LayersFitInsideBox()
        {
            // 가장자리 나무(틀 역할) 말고는 칸 밖으로 잘리면 안 된다 (작업 규칙 10번 UI: 잘리지 않게)
            Load();
            foreach (var textKey in TutorialArt.Keys)
            {
                foreach (var l in TutorialArt.For(textKey).Layers)
                {
                    if (l.MayCrop) continue;
                    if (IsAtlasKey(l.Key)) { AtlasLayerFits(textKey, l); continue; }
                    var s = spriteOfKey[l.FrameKey(0)];
                    float w = s.Width / (float)s.Res, h = s.Height / (float)s.Res;
                    float px = s.PivotX / (float)s.Res, py = s.PivotY / (float)s.Res;
                    float cx = l.X * TutorialArt.ReferenceWidth;
                    float left = cx - (l.Flip ? w - px : px);
                    float bottom = l.Y - py, top = bottom + h;
                    Assert.That(left >= 0 && left + w <= TutorialArt.ReferenceWidth, textKey + ": " + l.Key + " 가로가 칸 밖");
                    Assert.That(bottom >= 0 && top <= TutorialArt.DesignHeight, textKey + ": " + l.Key + " 세로가 칸 밖");
                }
            }
        }

        [Test]
        public void FartherLayersDrawFirst()
        {
            // 탑뷰: 먼(Y 큰) 것을 먼저 그려야 가까운 라비가 덤불 뒤로 숨지 않는다. 덮는 표시(음표·하트)는 맨 뒤.
            foreach (var textKey in TutorialArt.Keys)
            {
                int lastY = int.MaxValue;
                bool overlaySeen = false;
                foreach (var l in TutorialArt.For(textKey).Layers)
                {
                    if (l.Overlay) { overlaySeen = true; continue; }
                    Assert.IsFalse(overlaySeen, textKey + ": 덮는 표시 뒤에 땅 위 그림 " + l.Key);
                    Assert.LessOrEqual(l.Y, lastY, textKey + ": " + l.Key + " 앞뒤 순서");
                    lastY = l.Y;
                }
            }
        }
    }
}
