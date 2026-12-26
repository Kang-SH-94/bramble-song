// 역할: 공연 관객 그림(crowd)에 오려 낼 때 남은 밝은 얼룩이 없는지 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 관객 어깨 사이에 원래 배경의 밝은 수채 얼룩이 남아 회색 조각처럼 비쳐 보였다(테스터 화면). 관객은 모두 짙은 남색 그림자라 밝은 색이 있으면 안 된다.
using System;
using System.IO;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CrowdPictureTests
    {
        private const int Brightest = 110; // 귀 털·몸 사이 옅은 줄까지는 괜찮다(얼룩은 150 넘게 밝았다)

        [Test]
        public void CrowdHasNoBrightLeftovers()
        {
            var b = File.ReadAllBytes(Find());
            Assert.AreEqual(3, b[25], "색 표를 쓰는 PNG가 아님(clean_crowd.py로 다시 만든다)");
            for (int p = 8; p + 8 <= b.Length;)
            {
                int len = (b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3];
                if (b[p + 4] == 'P' && b[p + 5] == 'L' && b[p + 6] == 'T' && b[p + 7] == 'E')
                {
                    for (int c = p + 8; c < p + 8 + len; c += 3)
                        Assert.Less((b[c] + b[c + 1] + b[c + 2]) / 3, Brightest, "관객 그림에 밝은 얼룩 색이 있다");
                    return;
                }
                p += len + 12;
            }
            Assert.Fail("색 표를 찾지 못함");
        }

        private static string Find()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Rhythm", "Resources", "RhythmFx", "crowd.bytes");
                    if (File.Exists(path)) return path;
                }
            Assert.Fail("crowd 그림을 찾지 못함");
            return null;
        }
    }
}
