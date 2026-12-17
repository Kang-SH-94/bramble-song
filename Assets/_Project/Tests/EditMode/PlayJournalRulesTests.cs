// 역할: 플레이 일지(전체 행동 기록)의 줄 모양과 오래된 기록 지우기 규칙 테스트.
// 붙이는 곳: 없음 (EditMode 테스트). 지우기를 잘못 짜면 기록이 끝없이 쌓이거나 지금 쓰는 판·다른 파일까지 지운다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlayJournalRulesTests
    {
        private static JournalFileInfo F(string name, long bytes, double age) { return new JournalFileInfo(name, bytes, age); }

        [Test]
        public void FileNamesSortByTime()
        {
            string a = PlayJournalRules.FileName(new DateTime(2026, 12, 9, 23, 59, 59));
            string b = PlayJournalRules.FileName(new DateTime(2026, 12, 10, 0, 0, 1));
            Assert.AreEqual("play-20261209-235959.log", a);
            Assert.Less(string.CompareOrdinal(a, b), 0);
        }

        [Test]
        public void LineHasTimesCategoryAndIsOneLine()
        {
            string line = PlayJournalRules.FormatLine(new DateTime(2026, 12, 17, 12, 3, 4, 56), 12.3456, 789, "키", "Interact [E] 누름\n둘째 줄\r\n");
            Assert.AreEqual("[12:03:04.056 | 12.346s | f789] 키 | Interact [E] 누름 / 둘째 줄", line);
            Assert.IsFalse(line.Contains("\n"));
        }

        [Test]
        public void DirectionNamesAndDeadZone()
        {
            Assert.AreEqual("멈춤", PlayJournalRules.Direction(0.1f, -0.2f));
            Assert.AreEqual("오른쪽", PlayJournalRules.Direction(1, 0));
            Assert.AreEqual("왼쪽 위", PlayJournalRules.Direction(-0.7f, 0.7f));
            Assert.AreEqual("아래", PlayJournalRules.Direction(0, -1));
            // 매 프레임 불리므로 같은 방향이면 같은 글(새로 만들지 않은 고정 글)을 돌려준다.
            Assert.AreSame(PlayJournalRules.Direction(1, 1), PlayJournalRules.Direction(0.9f, 0.8f));
        }

        [Test]
        public void DeletesTooOldButKeepsCurrent()
        {
            var files = new List<JournalFileInfo> { F("play-20261101-100000.log", 10, 45), F("play-20261216-100000.log", 10, 1), F("play-20261217-100000.log", 10, 40) };
            var del = PlayJournalRules.FilesToDelete(files, "play-20261217-100000.log", 60, 1000, 30);
            CollectionAssert.AreEqual(new[] { "play-20261101-100000.log" }, del);
        }

        [Test]
        public void DeletesOldestWhenTooMany()
        {
            var files = new List<JournalFileInfo>();
            for (int i = 0; i < 5; i++) files.Add(F("play-2026121" + i + "-100000.log", 1, 0));
            var del = PlayJournalRules.FilesToDelete(files, "play-20261214-100000.log", 3, 1000, 30);
            CollectionAssert.AreEqual(new[] { "play-20261210-100000.log", "play-20261211-100000.log" }, del);
        }

        [Test]
        public void DeletesOldestUntilUnderTotalSize()
        {
            var files = new List<JournalFileInfo> { F("play-20261203-100000.log", 50, 0), F("play-20261201-100000.log", 50, 0), F("play-20261202-100000.log", 50, 0) };
            var del = PlayJournalRules.FilesToDelete(files, "play-20261203-100000.log", 60, 100, 30);
            CollectionAssert.AreEqual(new[] { "play-20261201-100000.log" }, del);
        }

        [Test]
        public void NeverDeletesCurrentEvenIfHuge()
        {
            var files = new List<JournalFileInfo> { F("play-20261201-100000.log", 10, 0), F("play-20261217-100000.log", 999, 0) };
            var del = PlayJournalRules.FilesToDelete(files, "play-20261217-100000.log", 60, 100, 30);
            CollectionAssert.AreEqual(new[] { "play-20261201-100000.log" }, del);
        }

        [Test]
        public void IgnoresOtherFiles()
        {
            var files = new List<JournalFileInfo> { F("notes.txt", 999, 99), F("play-20261201-100000.txt", 999, 99), F("band-20261201.csv", 999, 99) };
            Assert.IsEmpty(PlayJournalRules.FilesToDelete(files, null, 0, 0, 0));
        }
    }
}
