// 역할: 도입 장면(전체 화면 수채 그림) 규칙 테스트. 그림 밖을 보여 주지 않음(16:9·16:10·21:9·4:3), 자막이 제때 뜸,
//       음표가 장면 흐름대로 움직임, 자막 키·그림 파일이 실제로 있음을 지킨다.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StoryFilmRulesTests
    {
        private static readonly float[] Aspects = { 16f / 9f, 16f / 10f, 21f / 9f, 4f / 3f };
        private const float ImageAspect = 1024f / 576f;

        [Test]
        public void CropStaysInsideImageForEveryAspectAndTime()
        {
            for (int s = 0; s < StoryFilmRules.SceneCount; s++)
                foreach (var aspect in Aspects)
                    for (float t = 0f; t <= StoryFilmRules.SceneSeconds + 0.01f; t += 0.25f)
                    {
                        float x, y, w, h;
                        StoryFilmRules.Crop(s, t, aspect, ImageAspect, out x, out y, out w, out h);
                        string at = "장면 " + s + " 비율 " + aspect + " 시각 " + t;
                        Assert.GreaterOrEqual(x, 0f, at);
                        Assert.GreaterOrEqual(y, 0f, at);
                        Assert.LessOrEqual(x + w, 1.0001f, at);
                        Assert.LessOrEqual(y + h, 1.0001f, at);
                        Assert.Greater(w, 0.3f, at + ": 너무 크게 확대하면 그림이 뭉개진다");
                        // 보이는 영역의 가로세로 비율이 화면과 같아야 그림이 찌그러지지 않는다.
                        Assert.AreEqual(aspect, w * ImageAspect / h, 0.01f, at);
                    }
        }

        [Test]
        public void ImageMovesDuringScene()
        {
            for (int s = 0; s < StoryFilmRules.SceneCount; s++)
            {
                float x0, y0, w0, h0, x1, y1, w1, h1;
                StoryFilmRules.Crop(s, 0f, 16f / 9f, ImageAspect, out x0, out y0, out w0, out h0);
                StoryFilmRules.Crop(s, StoryFilmRules.SceneSeconds, 16f / 9f, ImageAspect, out x1, out y1, out w1, out h1);
                float moved = System.Math.Abs(x1 - x0) + System.Math.Abs(y1 - y0) + System.Math.Abs(w1 - w0);
                Assert.Greater(moved, 0.01f, "장면 " + s + "의 그림이 멈춰 있다");
            }
        }

        [Test]
        public void CaptionsAppearInOrderAndStayUntilSceneEnds()
        {
            Assert.AreEqual(0f, StoryFilmRules.CaptionAlpha(0, 0f), "장면 시작 순간에는 자막이 없다(그림 먼저)");
            Assert.AreEqual(0f, StoryFilmRules.CaptionAlpha(1, StoryFilmRules.Line1At + 0.5f), "둘째 줄은 첫 줄 뒤에");
            Assert.AreEqual(1f, StoryFilmRules.CaptionAlpha(0, StoryFilmRules.Line2At));
            Assert.AreEqual(1f, StoryFilmRules.CaptionAlpha(1, StoryFilmRules.SceneSeconds - 0.01f), "다음 장면 전까지 두 줄 다 읽을 수 있다");
            Assert.Greater(StoryFilmRules.SceneSeconds - (StoryFilmRules.Line2At + StoryFilmRules.LineFadeSeconds), 4f, "둘째 줄을 읽을 시간이 4초 넘게 남는다");
            Assert.IsFalse(StoryFilmRules.SceneDone(StoryFilmRules.SceneSeconds - 0.01f));
            Assert.IsTrue(StoryFilmRules.SceneDone(StoryFilmRules.SceneSeconds));
        }

        [Test]
        public void SceneFadesInOverCrossFade()
        {
            Assert.AreEqual(0f, StoryFilmRules.SceneAlpha(0f));
            Assert.AreEqual(1f, StoryFilmRules.SceneAlpha(StoryFilmRules.CrossFadeSeconds));
            Assert.Less(StoryFilmRules.CrossFadeSeconds, StoryFilmRules.Line1At + StoryFilmRules.LineFadeSeconds, "그림이 다 바뀐 뒤 자막이 또렷해진다");
        }

        [Test]
        public void MotesFollowSceneFlow()
        {
            uint rng = 12345;
            var fall = StoryFilmRules.Spawn(StoryFilmFlow.Fall, ref rng);
            float y0 = fall.Y;
            StoryFilmRules.Step(StoryFilmFlow.Fall, ref fall, 1f);
            Assert.Greater(fall.Y, y0, "내려앉는 음표는 아래로");

            var rise = StoryFilmRules.Spawn(StoryFilmFlow.Rise, ref rng);
            y0 = rise.Y;
            StoryFilmRules.Step(StoryFilmFlow.Rise, ref rise, 1f);
            Assert.Less(rise.Y, y0, "피어오르는 음표는 위로");

            var ribbon = StoryFilmRules.Spawn(StoryFilmFlow.Ribbon, ref rng);
            float x0 = ribbon.X;
            StoryFilmRules.Step(StoryFilmFlow.Ribbon, ref ribbon, 1f);
            Assert.Greater(ribbon.X, x0, "밤하늘 띠는 오른쪽으로 흐른다");
            Assert.Less(ribbon.Y, 0.5f, "띠는 하늘(화면 위쪽)에 있다");
        }

        [Test]
        public void MotesFadeAndDie()
        {
            uint rng = 7;
            var m = StoryFilmRules.Spawn(StoryFilmFlow.Scatter, ref rng);
            Assert.AreEqual(0f, StoryFilmRules.MoteAlpha(StoryFilmFlow.Scatter, m), 0.001f, "갑자기 나타나지 않는다");
            for (int i = 0; i < 200 && StoryFilmRules.Alive(m); i++) StoryFilmRules.Step(StoryFilmFlow.Scatter, ref m, 0.1f);
            Assert.IsFalse(StoryFilmRules.Alive(m), "음표는 언젠가 사라진다(배열이 넘치지 않게)");
        }

        [Test]
        public void SpawnRateFitsMotePool()
        {
            // 가장 잦은 흐름에서도 가장 긴 수명 동안 생기는 수가 배열 크기 안에 든다(넘치면 음표가 끊겨 보인다).
            foreach (StoryFilmFlow f in StoryFilmRules.Flows)
                Assert.LessOrEqual(8f / StoryFilmRules.SpawnInterval(f), StoryFilmRules.MaxMotes, f.ToString());
        }

        [Test]
        public void TablesMatchSceneCount()
        {
            Assert.AreEqual(StoryFilmRules.SceneCount, StoryFilmRules.ImagePaths.Length);
            Assert.AreEqual(StoryFilmRules.SceneCount, StoryFilmRules.Flows.Length);
            Assert.AreEqual(StoryFilmRules.SceneCount * 2, StoryFilmRules.CaptionKeys.Length);
        }

        [Test]
        public void CaptionKeysExistInStringTable()
        {
            string path = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(path, "번역표를 못 찾았다");
            var rows = new Dictionary<string, string[]>();
            foreach (var line in File.ReadAllLines(path))
            {
                var cols = line.Split('\t');
                rows[cols[0]] = cols;
            }
            foreach (var k in StoryFilmRules.CaptionKeys)
            {
                Assert.IsTrue(rows.ContainsKey(k), k);
                Assert.GreaterOrEqual(rows[k].Length, 5, k + ": 네 언어 칸");
                for (int c = 1; c < 5; c++) Assert.IsNotEmpty(rows[k][c].Trim(), k + " 칸 " + c);
            }
        }

        [Test]
        public void SceneImagesExistAsBytes()
        {
            string strings = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(strings);
            // 번역표: Assets/_Project/Localization/Resources/Strings.txt → Assets/_Project
            string project = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(strings)));
            string res = Path.Combine(project, "Art", "Story", "Resources");
            foreach (var p in StoryFilmRules.ImagePaths)
            {
                string file = Path.Combine(res, p.Replace('/', Path.DirectorySeparatorChar) + ".bytes");
                Assert.IsTrue(File.Exists(file), file);
                var head = new byte[3];
                using (var fs = File.OpenRead(file)) fs.Read(head, 0, 3);
                Assert.AreEqual(0xFF, head[0], p + ": JPG가 아니다");
                Assert.AreEqual(0xD8, head[1], p + ": JPG가 아니다");
                Assert.LessOrEqual(new FileInfo(file).Length, 300 * 1024, p + ": 그림 한 장은 300KB 아래(설치 용량, 작업 규칙 1번)");
            }
        }

        [Test]
        public void CoverFillsScreenWithoutStretching()
        {
            foreach (var aspect in Aspects)
            {
                float x, y, w, h;
                StoryFilmRules.Cover(aspect, 16f / 9f, out x, out y, out w, out h);
                Assert.GreaterOrEqual(x, 0f);
                Assert.GreaterOrEqual(y, 0f);
                Assert.LessOrEqual(x + w, 1.0001f);
                Assert.LessOrEqual(y + h, 1.0001f);
                Assert.AreEqual(aspect, w * (16f / 9f) / h, 0.01f, "비율 " + aspect);
            }
        }

        [Test]
        public void DevVideosLastThroughCrossFade()
        {
            // 영상이 장면(8.5초) + 다음 장면과 겹치는 시간(1.4초)보다 짧으면 끝에서 멈춰 보인다.
            string folder = Path.Combine(RepoRoot(), StoryFilmRules.DevVideoFolder);
            if (!Directory.Exists(folder)) Assert.Ignore("시험판 영상이 없다(그림으로 보인다)");
            for (int i = 0; i < StoryFilmRules.SceneCount; i++)
            {
                string file = Path.Combine(folder, StoryFilmRules.DevVideoName(i));
                if (!File.Exists(file)) continue;
                Assert.GreaterOrEqual(Mp4Seconds(file), StoryFilmRules.SceneSeconds + StoryFilmRules.CrossFadeSeconds, file);
            }
        }

        [Test]
        public void OnlyOurOwnFilmIsInsideAssets()
        {
            // 시험판 영상은 상업 이용이 안 된다. Assets 안에 두면 출시 빌드에 들어갈 수 있어 막는다.
            // "별보다 크게" 장면은 상업 이용이 되는 그림(NovelAI)을 우리 코드로 움직인 영상이라 이 파일만 허락한다(CREDITS.md).
            string assets = Path.Combine(RepoRoot(), "Assets");
            string ours = Path.GetFullPath(Path.Combine(assets, "StreamingAssets", NaraeFilmRules.VideoPath));
            foreach (var f in Directory.GetFiles(assets, "*.mp4", SearchOption.AllDirectories)) Assert.AreEqual(ours, Path.GetFullPath(f));
        }

        // 번역표: <저장소>/Assets/_Project/Localization/Resources/Strings.txt
        private static string RepoRoot()
        {
            string dir = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(dir);
            for (int i = 0; i < 5; i++) dir = Path.GetDirectoryName(dir);
            return dir;
        }

        // mp4의 mvhd 칸(버전 0)에서 길이를 읽는다: 이름 뒤 12바이트에 1초의 눈금 수, 그다음 4바이트에 전체 눈금.
        private static double Mp4Seconds(string file)
        {
            var b = File.ReadAllBytes(file);
            for (int i = 0; i + 24 < b.Length; i++)
            {
                if (b[i] != 'm' || b[i + 1] != 'v' || b[i + 2] != 'h' || b[i + 3] != 'd') continue;
                return BigEndian(b, i + 20) / (double)BigEndian(b, i + 16);
            }
            Assert.Fail(file + ": mp4 길이를 못 찾았다");
            return 0;
        }

        private static long BigEndian(byte[] b, int at)
        {
            return ((long)b[at] << 24) | ((long)b[at + 1] << 16) | ((long)b[at + 2] << 8) | b[at + 3];
        }
    }
}
