// 역할: 옵션 값 바로잡기, 옛 옵션 옮기기, 프레임 제한·음량 칸, 해상도 목록 규칙 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SettingsTests
    {
        [Test]
        public void DefaultsAreInsideRules()
        {
            var d = new SettingsData();
            var before = d.Clone();
            SettingsRules.Sanitize(d);
            Assert.AreEqual(before.FrameLimit, d.FrameLimit);
            Assert.AreEqual(before.MasterVolume, d.MasterVolume);
            Assert.AreEqual(-1, d.Language);
            Assert.IsTrue(d.ScreenShake);
        }

        [Test]
        public void SanitizeFixesBrokenValues()
        {
            var d = new SettingsData
            {
                Language = 42, WindowMode = (WindowMode)9, ResolutionWidth = 100, ResolutionHeight = 50,
                FrameLimit = 75, MasterVolume = 300, MusicVolume = -5, AudioOffsetMs = 999, KeyBindings = null,
            };
            SettingsRules.Sanitize(d);
            Assert.AreEqual(-1, d.Language);
            Assert.AreEqual(WindowMode.Borderless, d.WindowMode);
            Assert.AreEqual(0, d.ResolutionWidth);
            Assert.AreEqual(60, d.FrameLimit);
            Assert.AreEqual(100, d.MasterVolume);
            Assert.AreEqual(0, d.MusicVolume);
            Assert.AreEqual(150, d.AudioOffsetMs);
            Assert.AreEqual(string.Empty, d.KeyBindings);
        }

        [Test]
        public void FrameLimitSnapsToOptions()
        {
            Assert.AreEqual(144, SettingsRules.NearestFrameLimit(140));
            Assert.AreEqual(240, SettingsRules.NearestFrameLimit(999), "망가진 큰 값이 제한 없음이 되면 안 된다");
            Assert.AreEqual(30, SettingsRules.NearestFrameLimit(-5));
            Assert.AreEqual(0, SettingsRules.NearestFrameLimit(SettingsRules.UnlimitedFrames));
            CollectionAssert.AreEqual(new[] { 30, 60, 120, 144, 165, 240, 0 }, SettingsRules.FrameLimitOptions);
        }

        [Test]
        public void StepOptionWrapsAround()
        {
            var o = SettingsRules.FrameLimitOptions;
            Assert.AreEqual(120, SettingsRules.StepOption(o, 60, +1));
            Assert.AreEqual(30, SettingsRules.StepOption(o, 0, +1));
            Assert.AreEqual(0, SettingsRules.StepOption(o, 30, -1));
            Assert.AreEqual(60, SettingsRules.StepOption(o, 77, +1)); // 목록에 없는 값이면 처음부터
        }

        [Test]
        public void VolumeCurveIsMonotonicAndBounded()
        {
            Assert.AreEqual(0f, SettingsRules.VolumeToGain(0));
            Assert.AreEqual(1f, SettingsRules.VolumeToGain(100));
            float last = -1f;
            for (int v = 0; v <= 100; v += 10)
            {
                float g = SettingsRules.VolumeToGain(v);
                Assert.Greater(g, last);
                last = g;
            }
            Assert.AreEqual(1f, SettingsRules.VolumeToGain(500));
        }

        [Test]
        public void PickedFrameRateIsReallyUsed()
        {
            var d = new SettingsData();
            Assert.AreEqual(0, SettingsRules.FrameChoice(d), "처음 값은 모니터에 맞춤");
            for (int i = 1; i < SettingsRules.FrameChoiceCount; i++)
            {
                SettingsRules.PickFrameChoice(d, i);
                SettingsRules.Sanitize(d); // 저장했다 다시 켜도 같아야 한다
                Assert.IsFalse(d.VSync, "수직동기화가 켜져 있으면 Unity가 고른 수를 무시한다");
                Assert.AreEqual(i, SettingsRules.FrameChoice(d));
                int fps = SettingsRules.FrameLimitOptions[i - 1];
                Assert.AreEqual(fps == 0 ? -1 : fps, SettingsRules.TargetFrameRate(d));
            }
            SettingsRules.PickFrameChoice(d, 0);
            Assert.IsTrue(d.VSync);
            Assert.AreEqual(-1, SettingsRules.TargetFrameRate(d));
        }

        // 버그: 옛 추천을 따라 -150까지 밀린 소리 지연 보정이 저장에 남아, 노래가 노트보다 0.13초 늦게 들렸다(12-26 소감).
        [Test]
        public void OldMistakenAudioOffsetGoesBackToZeroOnce()
        {
            var old = new SettingsData { Version = 1, AudioOffsetMs = -150 };
            Assert.IsTrue(SettingsRules.Migrate(old));
            Assert.AreEqual(0, old.AudioOffsetMs);
            Assert.AreEqual(SettingsData.CurrentVersion, old.Version);

            // 조금 일찍 누르는 버릇이나 소리가 늦는 장치(블루투스)에 맞춘 값은 그대로 둔다.
            foreach (int kept in new[] { -40, 0, 120 })
            {
                var fine = new SettingsData { Version = 1, AudioOffsetMs = kept };
                SettingsRules.Migrate(fine);
                Assert.AreEqual(kept, fine.AudioOffsetMs);
            }

            // 새 형식에서 직접 고른 값은 다시 되돌리지 않는다.
            var chosen = new SettingsData { AudioOffsetMs = -150 };
            SettingsRules.Migrate(chosen);
            Assert.AreEqual(-150, chosen.AudioOffsetMs);
        }

        // 버그: 박자 맞춰 보기에서 모르게 적용된 -125가 저장에 남아 있었다(12-26 테스터).
        [Test]
        public void AccidentallyAppliedOffsetGoesBackToZeroOnce()
        {
            var old = new SettingsData { Version = 3, AudioOffsetMs = -125 };
            Assert.IsTrue(SettingsRules.Migrate(old));
            Assert.AreEqual(0, old.AudioOffsetMs);
            foreach (int kept in new[] { -66, -21, 0, 120 })
            {
                var fine = new SettingsData { Version = 3, AudioOffsetMs = kept };
                SettingsRules.Migrate(fine);
                Assert.AreEqual(kept, fine.AudioOffsetMs);
            }
        }

        [Test]
        public void MigrateKeepsCurrentAndRejectsNewer()
        {
            var d = new SettingsData { Version = 1, MasterVolume = 40 };
            Assert.IsTrue(SettingsRules.Migrate(d));
            Assert.AreEqual(40, d.MasterVolume);
            Assert.IsFalse(SettingsRules.Migrate(new SettingsData { Version = SettingsData.CurrentVersion + 1 }));
        }

        [Test]
        public void ResolutionChoicesDropDuplicatesAndTinySizes()
        {
            var reported = new List<ScreenSize>
            {
                new ScreenSize(1920, 1080), new ScreenSize(800, 600), new ScreenSize(1280, 720),
                new ScreenSize(1920, 1080), new ScreenSize(2560, 1080),
            };
            var c = ResolutionRules.Choices(reported, new ScreenSize(1920, 1080));
            Assert.AreEqual(3, c.Count);
            Assert.AreEqual(1280, c[0].Width);
            Assert.AreEqual(2560, c[2].Width);
        }

        [Test]
        public void EmptyResolutionListKeepsCurrent()
        {
            var c = ResolutionRules.Choices(new List<ScreenSize>(), new ScreenSize(1600, 900));
            Assert.AreEqual(1, c.Count);
            Assert.AreEqual(1600, c[0].Width);
        }

        [Test]
        public void SmallWindowsCanBeChosenEvenIfMonitorReportsOnlyFullHd()
        {
            var monitor = new ScreenSize(1920, 1080);
            var c = ResolutionRules.ChoicesFor(WindowMode.Windowed, new List<ScreenSize> { monitor }, monitor);
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(c, 1280, 720), 0, "1920보다 작은 창을 고를 수 있어야 한다");
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(c, 1600, 900), 0);
            c = ResolutionRules.ChoicesFor(WindowMode.Fullscreen, new List<ScreenSize> { monitor }, monitor);
            Assert.AreEqual(1920, c[c.Count - 1].Width, "모니터보다 큰 크기는 넣지 않는다");
        }

        [Test]
        public void SmallWindowSizeDoesNotFollowIntoFullscreen()
        {
            var monitor = new ScreenSize(2560, 1440);
            var d = new SettingsData { WindowMode = WindowMode.Windowed, ResolutionWidth = 960, ResolutionHeight = 540 };
            ResolutionRules.SwitchMode(d, WindowMode.Fullscreen);
            Assert.AreEqual(2560, ResolutionRules.Effective(d.WindowMode, d.ResolutionWidth, d.ResolutionHeight, monitor).Width, "작은 창 크기가 남으면 늘어나 흐려진다");
            d.ResolutionWidth = 1280; d.ResolutionHeight = 720;
            ResolutionRules.SwitchMode(d, WindowMode.Fullscreen);
            Assert.AreEqual(1280, d.ResolutionWidth, "전체 화면에서 직접 고른 크기는 그대로");
        }

        /// <summary>12-26 테스터: 최대 해상도에서 다시 내릴 수 없었다. 어느 화면 모드에서든 가장 큰 크기에서 한 칸씩 내려가고, 고른 크기가 실제로 쓰여야 한다.</summary>
        [Test]
        public void CanGoDownFromTheLargestResolutionInEveryMode([Values] WindowMode mode, [Values(1366, 1920, 2560)] int monitorWidth)
        {
            var monitor = new ScreenSize(monitorWidth, monitorWidth * 9 / 16);
            var choices = ResolutionRules.ChoicesFor(mode, new List<ScreenSize> { monitor }, monitor);
            Assert.Greater(choices.Count, 1);
            var now = mode;
            for (int i = choices.Count - 1; i >= 0; i--)
            {
                now = ResolutionRules.ModeFor(now, choices[i], monitor);
                var used = ResolutionRules.Effective(now, choices[i].Width, choices[i].Height, monitor);
                Assert.AreEqual(choices[i].ToString(), used.ToString(), mode + "에서 고른 크기가 그대로 쓰여야 한다");
            }
        }

        [Test]
        public void WindowedStartsSmallerThanMonitor()
        {
            var monitor = new ScreenSize(1920, 1080);
            var w = ResolutionRules.Effective(WindowMode.Windowed, 0, 0, monitor);
            Assert.Less(w.Width, 1920);
            Assert.Less(w.Height, 1080);
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(ResolutionRules.ChoicesFor(WindowMode.Windowed, new List<ScreenSize>(), monitor), w.Width, w.Height), 0, "처음 창 크기도 목록에 있어야 한다");
            Assert.AreEqual(1280, ResolutionRules.Effective(WindowMode.Windowed, 1280, 720, monitor).Width, "고른 크기는 그대로");
            Assert.Less(ResolutionRules.Effective(WindowMode.Windowed, 2560, 1440, monitor).Width, 1920, "더 작은 모니터로 바꾸면 줄인다");
            Assert.AreEqual(1920, ResolutionRules.Effective(WindowMode.Fullscreen, 0, 0, monitor).Width);
            Assert.AreEqual(1920, ResolutionRules.Effective(WindowMode.Borderless, 1280, 720, monitor).Width);
        }

        /// <summary>해상도가 낮은 모니터(테스터 친구): 창이 제목 줄·작업 표시줄까지 쳐도 화면 안에 들어가고, 고른 크기가 실제로 쓰인다.</summary>
        [TestCase(1366, 768, 1120)]
        [TestCase(1280, 720, 1120)]
        [TestCase(1280, 800, 1120)]
        [TestCase(1600, 900, 1366)]
        [TestCase(1920, 1080, 1600)]
        [TestCase(3840, 2160, 2560)]
        public void WindowsFitSmallMonitors(int monitorWidth, int monitorHeight, int firstWidth)
        {
            var monitor = new ScreenSize(monitorWidth, monitorHeight);
            // 드라이버가 모니터보다 큰 크기를 알려 주는 경우까지 넣는다
            var reported = new List<ScreenSize> { new ScreenSize(1920, 1080), new ScreenSize(5120, 2880), monitor };
            Assert.AreEqual(firstWidth, ResolutionRules.Effective(WindowMode.Windowed, 0, 0, monitor).Width, "창 모드로 처음 바꿨을 때");
            foreach (var mode in new[] { WindowMode.Windowed, WindowMode.Fullscreen })
            {
                var c = ResolutionRules.ChoicesFor(mode, reported, monitor);
                Assert.Greater(c.Count, 1, "고를 크기가 둘 이상");
                Assert.AreEqual(960, c[0].Width);
                foreach (var s in c)
                {
                    Assert.LessOrEqual(s.Width, monitorWidth, s.ToString());
                    Assert.LessOrEqual(s.Height, monitorHeight - (mode == WindowMode.Windowed ? 80 : 0), s.ToString());
                    var used = ResolutionRules.Effective(mode, s.Width, s.Height, monitor);
                    Assert.AreEqual(s.ToString(), used.ToString(), "고른 크기가 그대로 쓰여야 ◀▶가 안 멈춘다");
                }
            }
            Assert.AreEqual(monitorWidth, ResolutionRules.Effective(WindowMode.Fullscreen, 5120, 2880, monitor).Width);
        }

        [Test]
        public void AspectNames()
        {
            Assert.AreEqual("16:9", ResolutionRules.AspectName(1920, 1080));
            Assert.AreEqual("16:10", ResolutionRules.AspectName(1920, 1200));
            Assert.AreEqual("21:9", ResolutionRules.AspectName(2560, 1080));
            Assert.AreEqual("21:9", ResolutionRules.AspectName(3440, 1440));
            Assert.AreEqual("5:4", ResolutionRules.AspectName(1280, 1024));
        }
    }
}
