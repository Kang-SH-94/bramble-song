// 역할: 영상·이야기 장면의 "꾹 눌러 건너뛰기" 규칙 테스트. 실수로 한 번 누른 것으로는 넘어가지 않음을 지킨다.
using System.IO;
using System.Runtime.CompilerServices;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SkipHoldTests
    {
        private const float Frame = 1f / 60f;

        private static SkipHoldRules Released()
        {
            var r = new SkipHoldRules();
            r.Step(false, Frame);
            return r;
        }

        private static bool Hold(SkipHoldRules r, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame) if (r.Step(true, Frame)) return true;
            return false;
        }

        [Test]
        public void TapsNeverSkipButHoldingDoes()
        {
            var r = Released();
            for (int i = 0; i < 20; i++)
            {
                Assert.IsFalse(Hold(r, 0.3f), "짧게 여러 번 눌러도 쌓이지 않는다");
                r.Step(false, Frame);
                Assert.AreEqual(0f, r.Progress);
            }
            Assert.IsFalse(Hold(r, SkipHoldRules.HoldSeconds * 0.8f));
            Assert.Greater(r.Progress, 0.7f, "누르는 동안 차오른다");
            Assert.IsTrue(Hold(r, SkipHoldRules.HoldSeconds * 0.4f));
        }

        [Test]
        public void KeyHeldFromPreviousSceneDoesNotSkipNext()
        {
            var next = new SkipHoldRules();
            Assert.IsFalse(Hold(next, 5f), "앞 장면부터 누르던 키는 한 번 떼어야 한다");
            next.Step(false, Frame);
            Assert.IsTrue(Hold(next, SkipHoldRules.HoldSeconds + 0.1f));
        }

        [Test]
        public void OneSlowFrameIsNotAHold()
        {
            Assert.IsFalse(Released().Step(true, 5f), "화면이 멈췄다 풀린 한 프레임으로는 넘어가지 않는다");
        }

        // 새 장면이 한 번 눌러 건너뛰기를 다시 만들지 않게.
        [Test]
        public void StoryScreensOnlySkipByHolding()
        {
            string dir = Here();
            for (int i = 0; i < 3; i++) dir = Path.GetDirectoryName(dir); // SkipHoldTests.cs → EditMode → Tests → _Project
            dir = Path.Combine(dir, "Scripts", "Story");
            Assert.IsNotEmpty(Directory.GetFiles(dir, "*Screen.cs"));
            foreach (var file in Directory.GetFiles(dir, "*Screen.cs"))
                StringAssert.DoesNotContain("Cancel.WasPressedThisFrame", File.ReadAllText(file), Path.GetFileName(file));
        }

        // 노래 영상이 나오는 장면은 처음 볼 때 말없이 건너뛰지 않는다(대화인 줄 알고 넘기다 노래 영상까지 놓친다는 지적).
        [Test]
        public void SongFilmsWarnBeforeTheFirstSkip()
        {
            string dir = Here();
            for (int i = 0; i < 3; i++) dir = Path.GetDirectoryName(dir);
            int films = 0;
            foreach (var file in Directory.GetFiles(Path.Combine(dir, "Scripts", "Story"), "*Screen.cs"))
            {
                string code = File.ReadAllText(file);
                if (!code.Contains("ScheduleBandStems")) continue; // 노래에 맞춘 영상을 트는 장면
                films++;
                StringAssert.Contains("if (firstTime) AskSkip();", code, Path.GetFileName(file));
                StringAssert.Contains("LeaveConfirmScreen.ForSongFilm", code, Path.GetFileName(file));
            }
            Assert.GreaterOrEqual(films, 2);
            StringAssert.Contains("new LetterFilmScreen(true)", File.ReadAllText(Path.Combine(dir, "Scripts", "Village", "VillageLetterQuest.cs")));
            StringAssert.Contains("PushNaraeFilm(root.Save, opened)", File.ReadAllText(Path.Combine(dir, "Scripts", "Story", "StoryDirector.cs")));
        }

        private static string Here([CallerFilePath] string path = "") { return path; }
    }
}
