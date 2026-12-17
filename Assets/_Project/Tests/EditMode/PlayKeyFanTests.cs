// 역할: 연주할 때 발밑 부채꼴 키 칸 자리 테스트(겹치지 않음, 왼쪽부터 D F J K, 화면 안에 들어옴). 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlayKeyFanTests
    {
        [Test]
        public void KeysGoLeftToRightWithoutOverlap()
        {
            float px = -999;
            for (int i = 0; i < 4; i++)
            {
                PlayKeyFanRules.KeyCenter(i, 4, out var x, out var y);
                Assert.Greater(x, px + PlayKeyFanRules.KeySize, "이웃 키 칸이 겹치면 키 글자가 가려진다");
                px = x;
            }
        }

        [Test]
        public void FanSitsUnderFeetAndMiddleIsLowest()
        {
            PlayKeyFanRules.KeyCenter(0, 4, out _, out var y0);
            PlayKeyFanRules.KeyCenter(1, 4, out _, out var y1);
            PlayKeyFanRules.KeyCenter(3, 4, out _, out var y3);
            Assert.Greater(y1, y0, "가운데 키가 끝 키보다 아래(발밑 호)");
            Assert.AreEqual(y0, y3, 0.01f, "좌우 대칭");
            Assert.Greater(y1 + PlayKeyFanRules.KeySize / 2, 0, "가운데 키는 발보다 아래까지 내려온다");
        }

        [Test]
        public void FanIsPushedAboveBottomStripAndInsideEdges()
        {
            // 목동이 화면 왼쪽 아래 구석에 있을 때: 부채꼴이 키 띠·화면 왼쪽 밖으로 나가지 않는다.
            float s = 2;
            PlayKeyFanRules.FitShift(10, 500, s, 4, 4, 4, 956, 466, out var sx, out var sy);
            for (int i = 0; i < 4; i++)
            {
                PlayKeyFanRules.KeyCenter(i, 4, out var dx, out var dy);
                float cx = 10 + sx + dx * s, cy = 500 + sy + dy * s, h = PlayKeyFanRules.KeySize * s / 2;
                Assert.GreaterOrEqual(cx - h, 4 - 0.01f);
                Assert.LessOrEqual(cy + h, 466 + 0.01f);
            }
            // 가운데에 있으면 옮기지 않는다
            PlayKeyFanRules.FitShift(480, 250, s, 4, 4, 4, 956, 466, out sx, out sy);
            Assert.AreEqual(0, sx); Assert.AreEqual(0, sy);
        }
    }
}
