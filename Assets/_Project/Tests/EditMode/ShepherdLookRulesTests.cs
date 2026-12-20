// 역할: 목동 남녀 그림 키(ShepherdLookRules) 검사 — 옛 저장은 남자, 여자 그림이 없으면 지금 그림으로 대신, 있으면 여자 그림.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ShepherdLookRulesTests
    {
        [Test]
        public void OldSaveWithoutFieldIsMale()
        {
            var save = new SaveData();
            Assert.AreEqual(ShepherdGender.Male, ShepherdLookRules.FromSave(save.ShepherdGender));
        }

        [Test]
        public void UnknownValueIsMale()
        {
            Assert.AreEqual(ShepherdGender.Male, ShepherdLookRules.FromSave(7));
            Assert.AreEqual(ShepherdGender.Male, ShepherdLookRules.FromSave(-1));
        }

        [Test]
        public void FemaleFallsBackToCurrentArtUntilItExists()
        {
            Assert.AreEqual(ShepherdLookRules.MaleBase, ShepherdLookRules.SpriteBase(ShepherdGender.Female, k => false));
            Assert.AreEqual(ShepherdLookRules.MaleBase, ShepherdLookRules.SpriteBase(ShepherdGender.Female, null));
        }

        [Test]
        public void FemaleUsesOwnArtWhenPresent()
        {
            Assert.AreEqual(ShepherdLookRules.FemaleBase,
                ShepherdLookRules.SpriteBase(ShepherdGender.Female, k => k == ShepherdLookRules.FemaleBase));
        }

        [Test]
        public void MaleAlwaysUsesPlayerArt()
        {
            Assert.AreEqual(ShepherdLookRules.MaleBase, ShepherdLookRules.SpriteBase(ShepherdGender.Male, k => true));
        }

        [Test]
        public void EnumNumbersStayFixed()
        {
            // 저장 숫자라 바뀌면 옛 저장의 목동이 바뀐다 (작업 규칙 9번)
            Assert.AreEqual(0, (int)ShepherdGender.Male);
            Assert.AreEqual(1, (int)ShepherdGender.Female);
        }

        [Test]
        public void FemaleIdleKeyMatchesBase()
        {
            Assert.AreEqual(ShepherdLookRules.FemaleBase + ".idle.0", ShepherdLookRules.FemaleIdleKey);
        }
    }
}
