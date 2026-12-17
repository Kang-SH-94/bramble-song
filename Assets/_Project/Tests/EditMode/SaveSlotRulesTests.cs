// 역할: 저장 칸 규칙(SaveSlotRules) 테스트. 자동 칸은 옛 파일 이름을 그대로 쓰고, 직접 칸 5개는 서로 다른 파일을 쓰는지 확인한다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SaveSlotRulesTests
    {
        [Test]
        public void AutoSlotKeepsOldFileNameSoOldSavesStillLoad()
        {
            Assert.AreEqual("save.json", SaveSlotRules.FileName(SaveSlotRules.AutoSlot));
            Assert.AreEqual("save.tmp", SaveSlotRules.TempName(SaveSlotRules.AutoSlot));
            Assert.AreEqual("save.broken.json", SaveSlotRules.BrokenName(SaveSlotRules.AutoSlot));
            Assert.AreEqual("tutorial.json", SaveSlotRules.TutorialName(SaveSlotRules.AutoSlot), "옛 튜토리얼 진행도 자동 칸 것으로 읽는다");
            Assert.IsNull(SaveSlotRules.TutorialName(SaveSlotRules.TotalCount));
        }

        [Test]
        public void FiveManualSlotsNotCountingAuto()
        {
            Assert.AreEqual(5, SaveSlotRules.ManualCount);
            Assert.AreEqual(6, SaveSlotRules.TotalCount);
            Assert.IsFalse(SaveSlotRules.IsManual(SaveSlotRules.AutoSlot));
            for (int i = 1; i <= 5; i++) Assert.IsTrue(SaveSlotRules.IsManual(i), "칸 " + i);
            Assert.IsFalse(SaveSlotRules.IsManual(6));
        }

        [Test]
        public void EverySlotUsesItsOwnFiles()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < SaveSlotRules.TotalCount; i++)
            {
                Assert.IsTrue(seen.Add(SaveSlotRules.FileName(i)), "저장 " + i);
                Assert.IsTrue(seen.Add(SaveSlotRules.TempName(i)), "임시 " + i);
                Assert.IsTrue(seen.Add(SaveSlotRules.BrokenName(i)), "깨짐 " + i);
                Assert.IsTrue(seen.Add(SaveSlotRules.TutorialName(i)), "튜토리얼 " + i);
            }
        }

        [Test]
        public void OutOfRangeSlotsHaveNoFile()
        {
            Assert.IsNull(SaveSlotRules.FileName(-1));
            Assert.IsNull(SaveSlotRules.FileName(6));
            Assert.IsFalse(SaveSlotRules.IsValid(6));
        }
    }
}
