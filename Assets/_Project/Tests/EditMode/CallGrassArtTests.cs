// 역할: 부르는 동안 갈라지는 풀포기 그림 테스트(잔디 위에서 보이는 짙기·크기, 칸 안에 들어옴, 눕는 방향). 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CallGrassArtTests
    {
        // 숲속 빈터 잔디의 평균 밝기(glade_bg_z0의 밝은 풀밭 140,165,75).
        private const double LawnLight = 0.299 * 140 + 0.587 * 165 + 0.114 * 75;

        [Test]
        public void TuftStandsOutOnTheLawn()
        {
            // 바닥에 깔린 풀과 색이 같아 라비가 지나가도 풀이 안 보였던 버그.
            for (int v = 0; v < CallGrassArt.Variants; v++)
            {
                var px = CallGrassArt.Pixels(v, CallGrassArt.Upright);
                int drawn = 0, dark = 0;
                for (int i = 0; i < px.Length; i += 4)
                {
                    if (px[i + 3] == 0) continue;
                    drawn++;
                    if (LawnLight - (0.299 * px[i] + 0.587 * px[i + 1] + 0.114 * px[i + 2]) > 40) dark++;
                }
                Assert.Greater(dark, drawn / 2, "절반 넘게 잔디보다 뚜렷이 짙어야 눈에 띈다");
                Assert.Greater(drawn, CallGrassArt.Width * CallGrassArt.Height / 5, "너무 성기면 작은 점처럼 묻힌다");
            }
        }

        [Test]
        public void LeaningTuftsBendToTheirSideAndStayInside()
        {
            for (int v = 0; v < CallGrassArt.Variants; v++)
            {
                double before = -1;
                for (int lean = 0; lean < CallGrassArt.Leans; lean++)
                {
                    var px = CallGrassArt.Pixels(v, lean);
                    double sum = 0;
                    int n = 0;
                    for (int y = 0; y < CallGrassArt.Height; y++)
                        for (int x = 0; x < CallGrassArt.Width; x++)
                        {
                            if (px[(y * CallGrassArt.Width + x) * 4 + 3] == 0) continue;
                            Assert.IsTrue(x > 0 && x < CallGrassArt.Width - 1 && y < CallGrassArt.Height - 1, "잎이 그림 끝에서 잘린다");
                            if (y < CallGrassArt.Height / 2) continue;
                            sum += x;
                            n++;
                        }
                    Assert.Greater(sum / n, before, "눕는 단계가 오를수록 잎 끝이 오른쪽으로 간다");
                    before = sum / n;
                }
            }
            Assert.AreEqual(0, CallGrassArt.LeanStep(-1));
            Assert.AreEqual(CallGrassArt.Upright, CallGrassArt.LeanStep(0));
            Assert.AreEqual(CallGrassArt.Leans - 1, CallGrassArt.LeanStep(1));
        }
    }
}
