// 역할: 게임 아이콘 원본이 Windows 아이콘에 필요한 크기마다 있고, 빌드가 그것을 쓰는지 검사. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 하나라도 빠지거나 빌드가 부르지 않으면 실행 파일·작업 표시줄이 유니티 모양으로 나온다(12-26 지적).
using System.IO;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AppIconTests
    {
        private static string Root()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets/_Project/Scripts"))) dir = Path.GetDirectoryName(dir);
            return dir ?? Directory.GetCurrentDirectory(); // Unity에서는 지금 폴더가 프로젝트 폴더다
        }

        [Test]
        public void EveryIconSizeHasItsOwnPicture([Values(16, 32, 48, 64, 128, 256, 512)] int size)
        {
            byte[] png = File.ReadAllBytes(Path.Combine(Root(), "Assets/_Project/Scripts/Core/Editor/AppIcon/icon_" + size + ".bytes"));
            Assert.AreEqual(0x89, png[0], "PNG가 아니다");
            Assert.AreEqual(size, png[18] * 256 + png[19], "너비");
            Assert.AreEqual(size, png[22] * 256 + png[23], "높이");
        }

        [Test]
        public void BuildUsesOurIconAndSkipsUnityLogoScreen()
        {
            string build = File.ReadAllText(Path.Combine(Root(), "Assets/_Project/Scripts/Core/Editor/ShareBuild.cs"));
            StringAssert.Contains("AppIcon.Apply()", build);
            StringAssert.Contains("AppIcon.Restore(", build);
            string settings = File.ReadAllText(Path.Combine(Root(), "ProjectSettings/ProjectSettings.asset"));
            StringAssert.Contains("m_ShowUnitySplashScreen: 0", settings);
        }
    }
}
