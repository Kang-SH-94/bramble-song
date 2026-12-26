// 역할: 결과 창이 화면 아래로 넘치지 않는지 지키는 테스트(새 곡·새 합주 보너스가 많으면 글이 버튼에 가리고 창 밖으로 나간 버그).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ResultLayoutTests
    {
        // 창 배율은 짧은 쪽에 맞추므로 설계 높이는 540 이상이다(16:10은 600, 21:9는 540).
        [TestCase(540f)]
        [TestCase(600f)]
        public void LongResultNeverLeavesTheScreen(float screenH)
        {
            const float top = 40f, title = 64f, buttons = 44f;
            for (float need = 100f; need < 2000f; need += 50f)
            {
                float body = ResultLayoutRules.BodyHeight(need, screenH, top, title, buttons);
                Assert.LessOrEqual(top + title + body + buttons, screenH - ResultLayoutRules.BottomMargin + 0.01f);
                Assert.LessOrEqual(body, need, "필요한 것보다 크게 비워 두지 않는다");
            }
            Assert.AreEqual(200f, ResultLayoutRules.BodyHeight(200f, screenH, top, title, buttons), "들어갈 때는 줄이지 않는다");
        }

        [Test]
        public void FirstStageIsOpenFromTheStartSoItIsNeverAnnounced()
        {
            Assert.IsTrue(BandSongBook.IsUnlocked(new SaveData(), BandSongId.FirstStage));
        }
    }
}
