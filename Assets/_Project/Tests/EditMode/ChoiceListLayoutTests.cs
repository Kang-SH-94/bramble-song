// 역할: 선택지 목록 창의 배치·굴림과 음량 막대 규칙을 확인한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ChoiceListLayoutTests
    {
        [Test]
        public void EverythingFitsInsideThePanelOnEveryScreen([Values(960, 1280)] int w, [Values(540, 600, 720)] int h, [Values(2, 10, 30)] int count, [Values] bool note)
        {
            var o = ChoiceListLayout.For(w, h, count, note);
            Assert.IsTrue(o.Panel.Inside(new UiRect(0, 0, w, h - MenuLayout.FooterHeight - MenuLayout.Margin - 3)), "아래 키 안내 줄과 안 겹친다 " + o.Panel);
            foreach (var r in new[] { o.Title, o.List, o.Bar, o.Note, o.Apply, o.Cancel }) Assert.IsTrue(r.Inside(o.Panel), r.ToString());
            Assert.IsFalse(o.List.Overlaps(o.Bar));
            Assert.IsFalse(o.Note.Overlaps(o.Apply));
            Assert.IsFalse(o.Apply.Overlaps(o.Cancel));
            Assert.LessOrEqual(o.Row(o.Rows - 1, 0).Bottom, o.List.Bottom);
        }

        [Test]
        public void EveryChoiceCanBeReachedByScrolling()
        {
            var o = ChoiceListLayout.For(960, 540, 23, true);
            int top = 0;
            for (int i = 0; i < 23; i++)
            {
                top = o.TopShowing(i, top);
                Assert.Greater(o.Row(i, top).W, 0, i + "번 줄이 보여야 한다");
            }
            Assert.AreEqual(0, o.TopShowing(0, top), "끝에서 처음으로 돌면 맨 위로");
            Assert.AreEqual(0, o.Row(20, 0).W, "안 보이는 줄은 눌리지 않는다");
            Assert.AreEqual(0, o.TopAt(o.Bar.Y));
            Assert.AreEqual(13, o.TopAt(o.Bar.Bottom));
            Assert.AreEqual(o.Bar.Bottom, o.Thumb(13).Bottom);
        }

        [Test]
        public void ValueBarGoesStraightToTheClickedValue()
        {
            var bar = ValueBarRules.Bar(new UiRect(500, 0, 300, 20));
            Assert.AreEqual(0, ValueBarRules.At(bar, bar.X - 5, 0, 100, 10));
            Assert.AreEqual(50, ValueBarRules.At(bar, bar.X + bar.W / 2, 0, 100, 10));
            Assert.AreEqual(30, ValueBarRules.At(bar, bar.X + bar.W * 0.31f, 0, 100, 10));
            Assert.AreEqual(100, ValueBarRules.At(bar, bar.Right + 9, 0, 100, 10));
        }
    }
}
