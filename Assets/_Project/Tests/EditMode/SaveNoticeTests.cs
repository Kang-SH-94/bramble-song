// 역할: 저장 알림(SaveNoticeRules)이 저장할 때마다 뜨고, 저장 창과 겹치거나 화면 밖에 머물지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SaveNoticeTests
    {
        [Test]
        public void NoticeShowsRightAfterSavingAndGoesAway()
        {
            Assert.IsFalse(SaveNoticeRules.Visible(-1));
            Assert.IsTrue(SaveNoticeRules.Visible(0));
            Assert.AreEqual(1f, SaveNoticeRules.Shown(1.5), 0.001f, "읽는 동안에는 제자리에 머문다");
            Assert.IsFalse(SaveNoticeRules.Visible(SaveNoticeRules.TotalSeconds));
            Assert.GreaterOrEqual(SaveNoticeRules.HoldSeconds, 2f, "글을 읽을 만큼 떠 있어야 한다");
        }

        [Test]
        public void NoticeSitsAboveTheSavePanelWithoutTouchingIt()
        {
            // 저장 창(520x304)이 가운데 뜬 16:9, 16:10, 21:9 논리 화면
            int[][] screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 } };
            foreach (var s in screens)
            {
                var panel = new UiRect((s[0] - 520) / 2, (s[1] - 304) / 2, 520, 304);
                for (double age = 0; age < SaveNoticeRules.TotalSeconds; age += 0.02)
                    Assert.IsFalse(SaveNoticeRules.Rect(panel, 700, s[0], age).Overlaps(panel), "age " + age);
                Assert.IsTrue(SaveNoticeRules.Rect(panel, 700, s[0], 1.0).Inside(new UiRect(0, 0, s[0], s[1])));
            }
        }
    }
}
