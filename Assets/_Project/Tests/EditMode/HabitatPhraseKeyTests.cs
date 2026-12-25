// 역할: 서식지에서 가락을 부는 키가 이동 키와 겹치지 않는지 지킨다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatPhraseKeyTests
    {
        private static string Source(string path)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            return File.ReadAllText(Path.Combine(dir.FullName, "Assets", "_Project", "Scripts", path));
        }

        [Test]
        public void WalkingAnyWayEndsPlaying()
        {
            // 가락 키가 D F J K일 때 D(오른쪽)로 걸어도 연주가 안 끝났다(사용자 지적 12-26). 서식지 연주는 숫자 키만 읽는다.
            string habitat = Source("Habitat/HabitatController.cs");
            var stance = Regex.Match(habitat, @"void UpdateStance\(\).*?OnPhrase\(\(PhraseKind\)k\);", RegexOptions.Singleline).Value;
            Assert.IsNotEmpty(stance);
            StringAssert.Contains("if (PlayInput.MoveStarted)", stance);
            StringAssert.Contains("PlayInput.NotePressed", stance);
            StringAssert.DoesNotContain("PlayInput.Rhythm", stance);
        }

        [Test]
        public void KeyTilesShowTheKeysThatPlay()
        {
            StringAssert.Contains("GameInput.Play[(int)k]", Source("Habitat/HabitatEvents.cs"));
        }
    }
}
