// 역할: 큰 라비 자세 그림(RabiPoses)의 하얀 배·가슴이 비쳐 보이지 않는지 검사한다.
// 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 배경 지우기 도구가 밝은 배를 배경으로 잘못 알고 함께 지워, 도감 그림자 가운데에 밝은 조각이 보였다(사용자 화면, 솔방울다람쥐).
//     자세 그림을 다시 만들어 넣으면 같은 일이 또 생길 수 있어 배 한가운데 한 점의 투명도를 본다.
using System;
using System.IO;
using System.IO.Compression;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitBellyTests
    {
        // 그림(종/자세)과 배 한가운데 자리(왼쪽 위가 0,0).
        [TestCase("squirrel/relax", 162, 205)]
        [TestCase("snake/front", 160, 170)]
        [TestCase("snake/happy", 272, 150)]
        [TestCase("tapir/relax", 120, 215)]
        [TestCase("tapir/happy", 100, 190)]
        [TestCase("chameleon/front", 172, 160)]
        [TestCase("chameleon/relax", 155, 208)]
        [TestCase("skymanta/relax", 230, 195)]
        [TestCase("hedgehog/happy", 190, 195)]
        // 사용자가 고른 네 발 정면(12-23). 두 발로 서거나 옆을 보던 예전 그림을 바꾸며 밝은 배를 함께 지우지 않았는지 본다.
        [TestCase("newt/front", 160, 200)]
        [TestCase("otter/front", 160, 170)]
        [TestCase("croc/front", 160, 190)]
        [TestCase("lizard/front", 160, 200)]
        [TestCase("deer/front", 160, 150)]
        public void BellyIsNotSeeThrough(string pose, int x, int y)
        {
            Assert.Greater(AlphaAt(Path.Combine(FindPoses(), pose + ".bytes"), x, y), 240, pose + ": 배가 비쳐 보인다");
        }

        private static string FindPoses()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Portraits", "Resources", "RabiPoses");
                    if (Directory.Exists(path)) return path;
                }
            Assert.Fail("RabiPoses 폴더를 찾지 못함");
            return null;
        }

        /// <summary>8비트 RGBA PNG에서 한 점의 투명도를 읽는다(엔진 없이). 줄마다 앞줄·앞 점과의 차이로 적혀 있어 그 줄까지 차례로 푼다.</summary>
        private static int AlphaAt(string path, int x, int y)
        {
            var b = File.ReadAllBytes(path);
            int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            Assert.AreEqual(8, b[24], path + ": 8비트가 아님");
            Assert.AreEqual(6, b[25], path + ": RGBA가 아님");
            using (var packed = new MemoryStream())
            {
                for (int p = 8; p + 8 <= b.Length;)
                {
                    int len = (b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3];
                    if (b[p + 4] == 'I' && b[p + 5] == 'D' && b[p + 6] == 'A' && b[p + 7] == 'T') packed.Write(b, p + 8, len);
                    p += len + 12;
                }
                packed.Position = 2; // zlib 머리 2바이트는 건너뛴다
                using (var raw = new DeflateStream(packed, CompressionMode.Decompress))
                {
                    int stride = w * 4;
                    var last = new byte[stride];
                    var line = new byte[stride];
                    for (int row = 0; row <= y; row++)
                    {
                        int filter = raw.ReadByte();
                        for (int got = 0; got < stride;)
                        {
                            int n = raw.Read(line, got, stride - got);
                            Assert.Greater(n, 0, path + ": 그림이 중간에 끊김");
                            got += n;
                        }
                        for (int i = 0; i < stride; i++)
                        {
                            int left = i >= 4 ? line[i - 4] : 0, up = last[i], corner = i >= 4 ? last[i - 4] : 0;
                            int add = filter == 1 ? left : filter == 2 ? up : filter == 3 ? (left + up) / 2 : filter == 4 ? Paeth(left, up, corner) : 0;
                            line[i] = (byte)(line[i] + add);
                        }
                        var swap = last; last = line; line = swap;
                    }
                    return last[x * 4 + 3];
                }
            }
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }
}
