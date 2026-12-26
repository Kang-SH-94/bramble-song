// 역할: 낱말 단위 줄바꿈(WordWrapRules) 테스트. 붙이는 곳: 없음(EditMode 테스트).
using BrambleSong.Core.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WordWrapRulesTests
    {
        // 글자마다 너비 1로 잰다(띄어쓰기 포함).
        private static float Len(string s) { return s.Length; }

        [Test]
        public void Breaks_only_at_spaces_not_inside_words()
        {
            // "알아낸 취향" 칸 버그: "불어 보/세요"처럼 낱말 가운데가 끊겼다.
            string r = WordWrapRules.Wrap("대답 마디의 빈 박에 더 불어 보세요", 16, Len);
            foreach (var line in r.Split('\n'))
            {
                Assert.LessOrEqual(line.Length, 16, line);
                StringAssert.DoesNotStartWith(" ", line);
            }
            StringAssert.Contains("보세요", r);
            Assert.AreEqual("대답 마디의 빈 박에 더 불어 보세요", r.Replace('\n', ' '));
        }

        [Test]
        public void Middle_dot_is_not_left_at_line_end_or_start()
        {
            // 구역 이동 안내 버그: "물안개 샘으로 가요 ·"처럼 점이 줄 끝에 혼자 남았다.
            Assert.AreEqual("샘으로 가요\n밤이 돼요", WordWrapRules.WrapText("샘으로 가요 · 밤이 돼요", 9, Len), "줄 끝");
            Assert.AreEqual("샘으로 가요\n밤이 돼요", WordWrapRules.WrapText("샘으로 가요 · 밤이 돼요", 7, Len), "다음 줄 앞");
            Assert.AreEqual("샘으로 가요\n밤이 돼요", WordWrapRules.Wrap("샘으로 가요 · 밤이 돼요", 9, Len), "띄어쓰기 줄바꿈");
            Assert.AreEqual("前往泉水\n到了晚上", WordWrapRules.WrapText("前往泉水·到了晚上", 5, Len), "중국어");
            Assert.AreEqual("泉へ行く\n夜になる", WordWrapRules.WrapText("泉へ行く・夜になる", 5, Len), "일본어");
            Assert.AreEqual("나무 · 갈대", WordWrapRules.WrapText("나무 · 갈대", 20, Len), "한 줄 안의 점은 그대로");
        }

        [Test]
        public void Short_text_and_text_without_spaces_are_unchanged()
        {
            Assert.AreEqual("짧은 글", WordWrapRules.Wrap("짧은 글", 20, Len));
            Assert.AreEqual("空いた拍で吹いてみよう", WordWrapRules.Wrap("空いた拍で吹いてみよう", 4, Len));
        }

        [Test]
        public void Long_single_word_stays_on_its_own_line()
        {
            Assert.AreEqual("가\n나다라마바사\n아", WordWrapRules.Wrap("가 나다라마바사 아", 3, Len));
        }

        [Test]
        public void WrapLines_keeps_given_breaks_and_wraps_each_line()
        {
            // 이야기 창: 문장마다 넣은 줄바꿈은 그대로, 긴 문장만 낱말 자리에서 더 나눈다.
            string r = WordWrapRules.WrapLines("짧은 첫 줄\n둘째 줄은 조금 더 길어요", 8, Len);
            Assert.AreEqual("짧은 첫 줄\n둘째 줄은 조금\n더 길어요", r);
            Assert.AreEqual("빈 줄도\n\n그대로", WordWrapRules.WrapLines("빈 줄도\n\n그대로", 20, Len));
        }

        [Test]
        public void WrapText_korean_breaks_only_at_spaces()
        {
            string r = WordWrapRules.WrapText("대답 마디의 빈 박에 더 불어 보세요", 16, Len);
            Assert.AreEqual(WordWrapRules.Wrap("대답 마디의 빈 박에 더 불어 보세요", 16, Len), r);
        }

        [Test]
        public void WrapText_japanese_breaks_between_letters_but_keeps_punctuation_off_line_start()
        {
            // 도움말 소감: Unity 줄바꿈은 「。」를 다음 줄 맨 앞으로 보냈다.
            string r = WordWrapRules.WrapText("あいうえお。かきくけこ", 5, Len);
            Assert.AreEqual("あいうえ\nお。かきく\nけこ", r);
            foreach (var line in r.Split('\n'))
            {
                Assert.LessOrEqual(line.Length, 5, line);
                StringAssert.DoesNotStartWith("。", line);
            }
        }

        [Test]
        public void WrapText_chinese_keeps_quotes_with_their_words()
        {
            string r = WordWrapRules.WrapText("人们称它为“最初的歌”。", 6, Len);
            foreach (var line in r.Split('\n'))
            {
                Assert.LessOrEqual(line.Length, 6, line);
                StringAssert.DoesNotStartWith("”", line);
                StringAssert.DoesNotStartWith("。", line);
                StringAssert.DoesNotEndWith("“", line);
            }
            Assert.AreEqual("人们称它为“最初的歌”。", r.Replace("\n", ""));
        }

        [Test]
        public void WrapText_keeps_given_breaks_and_short_text()
        {
            Assert.AreEqual("짧은 글", WordWrapRules.WrapText("짧은 글", 20, Len));
            Assert.AreEqual("짧은 첫 줄\n둘째 줄은 조금\n더 길어요", WordWrapRules.WrapText("짧은 첫 줄\n둘째 줄은 조금 더 길어요", 8, Len));
            Assert.AreEqual("Press E\nto open", WordWrapRules.WrapText("Press E to open", 8, Len));
        }
    }
}
