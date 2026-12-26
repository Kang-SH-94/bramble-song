// 역할: 일시정지 이유, 메뉴 칸 옮기기, 두 번 눌러 확정, 박자 보정 추천, 메뉴 배치(16:9·16:10·21:9) 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PauseStateTests
    {
        [Test]
        public void StaysPausedWhileAnyReasonRemains()
        {
            var p = new PauseState();
            Assert.IsTrue(p.Set(PauseReason.Menu, true));
            Assert.IsTrue(p.Set(PauseReason.FocusLost, true));
            Assert.IsTrue(p.Set(PauseReason.FocusLost, false)); // 포커스가 돌아와도
            Assert.IsTrue(p.IsPaused);                           // 메뉴는 그대로 열려 있다
            Assert.IsTrue(p.Has(PauseReason.Menu));
            p.Set(PauseReason.Menu, false);
            Assert.IsFalse(p.IsPaused);
        }

        [Test]
        public void SettingSameReasonTwiceIsNoChange()
        {
            var p = new PauseState();
            p.Set(PauseReason.Title, true);
            Assert.IsFalse(p.Set(PauseReason.Title, true));
            Assert.IsFalse(p.Set(PauseReason.Menu, false));
        }

        [Test]
        public void RhythmTestScreenKeepsAudioClockRunningWhilePaused()
        {
            // 노래 테스트(타이틀 위, 늘 일시정지)에서 AudioListener.pause가 켜져 소리 시계가 멈췄고,
            // 예약한 박 소리가 0.2초 일찍 울려 화면·판정과 어긋났다(달래기 로그 12-17).
            var p = new PauseState();
            p.Set(PauseReason.Title, true);
            Assert.IsTrue(p.ListenerPaused, "평소 일시정지는 놀이 소리를 멈춘다");
            p.HoldAudioClock(true);
            Assert.IsFalse(p.ListenerPaused, "테스트 화면이 열려 있으면 소리 시계는 흘러야 한다");
            p.Set(PauseReason.FocusLost, true);
            p.Set(PauseReason.FocusLost, false);
            Assert.IsFalse(p.ListenerPaused, "포커스를 잃었다 돌아와도 그대로");
            p.HoldAudioClock(false);
            Assert.IsTrue(p.ListenerPaused, "닫으면 다시 멈춘다");
            p.HoldAudioClock(false);
            Assert.AreEqual(0, p.AudioClockHolds, "0 밑으로 안 내려간다");
        }
    }

    public class MenuCursorTests
    {
        [Test]
        public void SkipsDisabledAndWraps()
        {
            var c = new MenuCursor();
            var enabled = new[] { true, false, true, true };
            c.Move(+1, 4, i => enabled[i]);
            Assert.AreEqual(2, c.Index);
            c.Move(+1, 4, i => enabled[i]);
            c.Move(+1, 4, i => enabled[i]);
            Assert.AreEqual(0, c.Index);
            c.Move(-1, 4, i => enabled[i]);
            Assert.AreEqual(3, c.Index);
        }

        [Test]
        public void ClampMovesOffDisabledItem()
        {
            var c = new MenuCursor();
            c.Set(0);
            c.Clamp(3, i => i != 0); // "이어하기"가 흐리면 "새로 시작"으로
            Assert.AreEqual(1, c.Index);
            c.Set(9);
            c.Clamp(3, null);
            Assert.AreEqual(2, c.Index);
        }

        [Test]
        public void ConfirmTwiceNeedsSameItemInTime()
        {
            var t = new ConfirmTwice();
            Assert.IsFalse(t.Press(1, 10.0));
            Assert.IsTrue(t.IsArmed(1, 11.0));
            Assert.IsTrue(t.Press(1, 11.0));
            Assert.IsFalse(t.Press(1, 20.0));
            Assert.IsFalse(t.Press(1, 20.0 + ConfirmTwice.WindowSeconds + 0.1)); // 늦으면 다시 첫 누름
            Assert.IsFalse(t.Press(2, 30.0));
            t.Cancel();
            Assert.IsFalse(t.Press(2, 30.5));
        }
    }

    public class CalibrationTests
    {
        [Test]
        public void DeltaUsesNearestBeat()
        {
            Assert.AreEqual(40, CalibrationRules.DeltaToNearestBeat(1.64, 1.0, 0.6), 0.001);   // 둘째 박자보다 40ms 늦음
            Assert.AreEqual(-30, CalibrationRules.DeltaToNearestBeat(2.17, 1.0, 0.6), 0.001);  // 셋째 박자보다 30ms 이름
        }

        [Test]
        public void SuggestsRoundedMedianIgnoringOutliers()
        {
            var d = new List<double> { 42, 38, 51, 40, 47, 400, 44, -300 };
            Assert.AreEqual(45, CalibrationRules.Suggest(d));
        }

        [Test]
        public void NeedsEnoughGoodPresses()
        {
            Assert.IsNull(CalibrationRules.Suggest(new List<double> { 10, 500, 600, 700 }));
        }

        [Test]
        public void WarmUpTapsAreDroppedAndSpreadIsMeasured()
        {
            var d = new List<double> { 200, -180, 40, 42, 38, 44, 41, 39, 40, 43, 37, 45, 40, 42, 41, 39 };
            var used = CalibrationRules.AfterWarmUp(d);
            Assert.AreEqual(14, used.Count, "앞 두 번(손 익히기)은 뺀다");
            Assert.AreEqual(40, CalibrationRules.Suggest(used));
            Assert.Less(CalibrationRules.SpreadMs(used), 5);
            var shaky = new List<double> { 0, 120, -100, 90, -80, 110, -120, 60, -60, 100, -90, 0 };
            Assert.Greater(CalibrationRules.SpreadMs(shaky), CalibrationRules.MaxSpreadMs, "흔들리면 다시 하자고 한다");
        }

        [Test]
        public void ClampsToAllowedRange()
        {
            Assert.AreEqual(150, CalibrationRules.Suggest(new List<double> { 240, 240, 240, 240 }));
        }
    }

    public class MenuLayoutTests
    {
        // 논리 해상도 = 화면 ÷ UI 배율. 1920x1080(16:9), 1920x1200(16:10), 2560x1080(21:9), 1280x720, 1366x768, 1280x800, 3440x1440.
        private static readonly int[][] Screens =
        {
            new[] { 1920, 1080 }, new[] { 1920, 1200 }, new[] { 2560, 1080 }, new[] { 1280, 720 },
            new[] { 1366, 768 }, new[] { 1280, 800 }, new[] { 3440, 1440 }, new[] { 3840, 2160 },
            new[] { 2560, 1440 }, new[] { 2560, 1600 }, new[] { 1600, 1200 }, new[] { 1680, 1050 },
        };

        private static void Logical(int[] s, out int w, out int h)
        {
            // 게임과 같은 계산(MenuDraw.LogicalWidth/Height): 소수 배율로 나눈 논리 화면.
            float scale = ViewFit.UiScale(s[0], s[1]);
            w = (int)(s[0] / scale);
            h = (int)(s[1] / scale);
        }

        [Test]
        public void ConfirmNoteNeverUnderKeyBar()
        {
            // 타이틀 "새로 시작" 경고가 판 아래에 놓여 아래 키 안내 띠에 가렸다(사용자 지적, 12-17).
            foreach (var sc in Screens)
            {
                int w, h;
                Logical(sc, out w, out h);
                var bar = MenuLayout.BottomBar(w, h);
                var panel = new UiRect((w - 244) / 2, h - 260, 244, 240);
                var row = new UiRect(panel.X + 12, panel.Y + 42, 220, 26);
                var note = MenuLayout.SideNote(panel, row, 240, 56, w, bar.Y - 5);
                Assert.LessOrEqual(note.Bottom, bar.Y - 5, "키 띠 위에 있어야 한다 " + sc[0] + "x" + sc[1]);
                Assert.IsFalse(note.Overlaps(panel), "메뉴 판을 덮으면 안 된다 " + sc[0] + "x" + sc[1]);
                Assert.GreaterOrEqual(note.X, 0);
                Assert.LessOrEqual(note.Right, w);
            }
        }

        [Test]
        public void UiScaleIsInteger()
        {
            Assert.AreEqual(2, MenuLayout.UiScale(1080));
            Assert.AreEqual(1, MenuLayout.UiScale(720));
            Assert.AreEqual(1, MenuLayout.UiScale(400));
            Assert.AreEqual(4, MenuLayout.UiScale(2160));
        }

        // 옵션 화면에서 가장 칸이 많은 탭: 조작 탭(키 13칸 + 되돌리기 = 14칸, 2열).
        [TestCase(14, 2)]
        [TestCase(8, 1)] // 공연 탭
        [TestCase(5, 1)]
        [TestCase(4, 1)]
        public void OptionsFitAndDoNotOverlap(int items, int columns)
        {
            foreach (var s in Screens)
            {
                int w, h;
                Logical(s, out w, out h);
                var screen = new UiRect(0, 0, w, h);
                var l = MenuLayout.Options(w, h, items, columns);
                string at = s[0] + "x" + s[1];
                Assert.IsTrue(l.Panel.Inside(screen), "판이 화면 밖: " + at);
                var parts = new[] { l.Title, l.Tabs, l.Rows, l.Note, l.Footer };
                foreach (var p in parts) Assert.IsTrue(p.Inside(l.Panel), "칸이 판 밖: " + at + " " + p);
                for (int i = 0; i < parts.Length; i++)
                    for (int j = i + 1; j < parts.Length; j++)
                        Assert.IsFalse(parts[i].Overlaps(parts[j]), "겹침: " + at + " " + parts[i] + " " + parts[j]);
                for (int i = 0; i < items; i++)
                {
                    Assert.IsTrue(l.Row(i).Inside(l.Rows), "항목이 칸 밖: " + at + " #" + i);
                    for (int j = i + 1; j < items; j++) Assert.IsFalse(l.Row(i).Overlaps(l.Row(j)), "항목 겹침: " + at);
                }
                for (int t = 0; t < 5; t++) Assert.IsTrue(l.Tab(t, 5).Inside(l.Tabs));
                // 값 칸에 "< 1920 × 1080 >"이 들어갈 너비(12px 글꼴, 약 15글자 = 100 논리 픽셀)가 있어야 한다.
                UiRect label, value;
                OptionsLayout.Split(l.Row(0), out label, out value);
                Assert.GreaterOrEqual(value.W, 100, "값 칸이 좁음: " + at);
            }
        }

        [Test]
        public void VerticalMenuFitsAboveBottomBar()
        {
            foreach (var s in Screens)
            {
                int w, h;
                Logical(s, out w, out h);
                var items = MenuLayout.VerticalList(w, h, 5, 200, h / 2 - 4); // 타이틀: 5칸
                var bar = MenuLayout.BottomBar(w, h);
                foreach (var r in items)
                {
                    Assert.IsTrue(r.Inside(new UiRect(0, 0, w, h)));
                    Assert.IsFalse(r.Overlaps(bar));
                }
            }
        }
    }
}
