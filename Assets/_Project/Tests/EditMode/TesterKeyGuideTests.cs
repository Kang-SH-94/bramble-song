// 역할: 공유용 빌드에 넣는 "테스터용 추가 조작.txt"가 코드의 시험용 키와 맞는지 검사. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜 소스 글을 읽나: 키는 화면 코드에 흩어져 있고 안내 글은 에디터 코드라, 새 키를 넣고 안내를 잊으면 다른 검사로는 못 잡는다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TesterKeyGuideTests
    {
        private static string Read(string path)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Assets/_Project/Scripts/" + path))) dir = Path.GetDirectoryName(dir);
            if (dir == null) dir = Directory.GetCurrentDirectory(); // Unity에서는 지금 폴더가 프로젝트 폴더다
            return File.ReadAllText(Path.Combine(dir, "Assets/_Project/Scripts/" + path));
        }

        [TestCase("[마을에서]", "Village/VillageDevKeys.cs")]
        [TestCase("[지도에서]", "Habitat/MapScreen.cs")]
        [TestCase("[서식지에서]", "Habitat/HabitatController.cs")]
        public void GuideListsExactlyTheKeysInCode(string section, string file)
        {
            string guide = Read("Core/Editor/ShareBuild.cs");
            int from = guide.IndexOf(section, System.StringComparison.Ordinal);
            Assert.Greater(from, 0, section);
            int to = guide.IndexOf("\"\\n\"", from, System.StringComparison.Ordinal); // 빈 줄에서 묶음이 끝난다
            var told = Keys(Regex.Matches(guide.Substring(from, to - from), "\"F(\\d+) "));
            var code = Keys(Regex.Matches(Read(file), "f(\\d+)Key\\.wasPressedThisFrame"));
            Assert.IsNotEmpty(code);
            CollectionAssert.AreEqual(code, told, section + " 안내와 코드의 키가 다르다");
        }

        private static List<int> Keys(MatchCollection found)
        {
            return found.Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).Distinct().OrderBy(n => n).ToList();
        }
    }
}
