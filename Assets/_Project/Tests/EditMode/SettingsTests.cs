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
            Assert.AreEqual(165, SettingsRules.NearestFrameLimit(240));
            Assert.AreEqual(30, SettingsRules.NearestFrameLimit(0));
            CollectionAssert.AreEqual(new[] { 30, 60, 120, 144, 165 }, SettingsRules.FrameLimitOptions);
        }

        [Test]
        public void StepOptionWrapsAround()
        {
            var o = SettingsRules.FrameLimitOptions;
            Assert.AreEqual(120, SettingsRules.StepOption(o, 60, +1));
            Assert.AreEqual(30, SettingsRules.StepOption(o, 165, +1));
            Assert.AreEqual(165, SettingsRules.StepOption(o, 30, -1));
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
        public void FrameLimitIsGreyedWhenVSyncOn()
        {
            Assert.IsFalse(SettingsRules.FrameLimitApplies(new SettingsData { VSync = true }));
            Assert.IsTrue(SettingsRules.FrameLimitApplies(new SettingsData { VSync = false }));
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
            var c = ResolutionRules.ChoicesFor(new List<ScreenSize> { monitor }, monitor);
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(c, 1280, 720), 0, "1920보다 작은 창을 고를 수 있어야 한다");
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(c, 1600, 900), 0);
            Assert.AreEqual(1920, c[c.Count - 1].Width, "모니터보다 큰 크기는 넣지 않는다");
        }

        [Test]
        public void WindowedStartsSmallerThanMonitor()
        {
            var monitor = new ScreenSize(1920, 1080);
            var w = ResolutionRules.Effective(WindowMode.Windowed, 0, 0, monitor);
            Assert.Less(w.Width, 1920);
            Assert.Less(w.Height, 1080);
            Assert.GreaterOrEqual(ResolutionRules.IndexOf(ResolutionRules.ChoicesFor(new List<ScreenSize>(), monitor), w.Width, w.Height), 0, "처음 창 크기도 목록에 있어야 한다");
            Assert.AreEqual(1280, ResolutionRules.Effective(WindowMode.Windowed, 1280, 720, monitor).Width, "고른 크기는 그대로");
            Assert.Less(ResolutionRules.Effective(WindowMode.Windowed, 2560, 1440, monitor).Width, 1920, "더 작은 모니터로 바꾸면 줄인다");
            Assert.AreEqual(1920, ResolutionRules.Effective(WindowMode.Fullscreen, 0, 0, monitor).Width);
            Assert.AreEqual(1920, ResolutionRules.Effective(WindowMode.Borderless, 1280, 720, monitor).Width);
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
