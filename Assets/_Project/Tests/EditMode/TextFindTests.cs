// 역할: 찾기 규칙(TextFind) 자동 테스트. 첫소리·덜 친 글자·띄어쓰기 없이 치는 경우를 지킨다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TextFindTests
    {
        [TestCase("폭풍 추격", "ㅍㅍㅊㄱ", true)]
        [TestCase("폭풍 추격", "ㅊㄱ", true)]
        [TestCase("폭풍 추격", "풍추", true)]
        [TestCase("폭풍 추격", "포", true)]      // 받침을 치기 전
        [TestCase("폭풍 추격", "폭푸", true)]
        [TestCase("하늘 끝까지", "한", true)]     // "하느"를 치는 도중: 받침 ㄴ이 다음 글자 첫소리
        [TestCase("하늘 끝까지", "하느", true)]
        [TestCase("하늘 끝까지", "하늘끝", true)]
        [TestCase("하늘 끝까지", "하 늘", true)]
        [TestCase("하늘 끝까지", "ㅎ늘", true)]
        [TestCase("하늘 끝까지", "포", false)]
        [TestCase("폭풍 추격", "포풍", false)]    // 가운데 글자는 받침까지 맞아야 한다
        [TestCase("폭풍 추격", "ㄱㄱ", false)]
        [TestCase("Storm Chase", "storm c", true)]
        [TestCase("Storm Chase", "CHASE", true)]
        [TestCase("嵐の追跡", "追", true)]
        [TestCase("마을 노래", "", true)]
        [TestCase("마을 노래", "  ", true)]
        [TestCase("마을 노래", "마을 노래요", false)]
        public void Finds(string text, string query, bool expected)
        {
            Assert.AreEqual(expected, TextFind.Matches(text, query));
        }
    }
}
