// 역할: 옷장 입어 보기 테스트(다른 부위를 눌러도 남기, 합계, 한 번에 사기, 되돌리기).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WardrobeTryOnTests
    {
        // 모자를 입어 본 뒤 목도리를 누르면 모자가 벗겨지던 버그.
        [Test]
        public void TryingAnotherPartKeepsTheFirst()
        {
            var s = new SaveData();
            s.OwnedOutfits.Add(WardrobeRules.Code(OutfitPart.Shirt, 3));
            var t = new WardrobeTryOn();
            t.Pick(s, OutfitPart.Hat, 3);
            t.Pick(s, OutfitPart.Scarf, 1);
            Assert.IsTrue(t.Pick(s, OutfitPart.Shirt, 3), "가진 색은 바로 입는다");
            Assert.AreEqual(3, t.Shown(s, OutfitPart.Hat));
            Assert.AreEqual(1, t.Shown(s, OutfitPart.Scarf));
            Assert.AreEqual(3, WardrobeRules.Worn(s, OutfitPart.Shirt));
            Assert.AreEqual(2 * WardrobeRules.Price, t.Cost(s), "가진 색은 값에 넣지 않는다");
            Assert.AreEqual(0, WardrobeRules.Worn(s, OutfitPart.Hat), "사기 전에는 저장된 옷이 그대로다");
        }

        [Test]
        public void SamePartIsReplacedAndPressingAgainTakesItOff()
        {
            var s = new SaveData();
            var t = new WardrobeTryOn();
            t.Pick(s, OutfitPart.Hat, 3);
            t.Pick(s, OutfitPart.Hat, 4);
            Assert.AreEqual(1, t.Count(s));
            t.Pick(s, OutfitPart.Hat, 4);
            Assert.AreEqual(0, t.Count(s));
            Assert.AreEqual(0, t.Shown(s, OutfitPart.Hat));
            t.Pick(s, OutfitPart.Hat, 1);
            t.Pick(s, OutfitPart.Shirt, 1);
            t.Clear();
            Assert.AreEqual(0, t.Cost(s));
        }

        [Test]
        public void BuysEverythingAtOnceOrNothing()
        {
            var s = new SaveData { Threads = 3 * WardrobeRules.Price - 1 };
            var t = new WardrobeTryOn();
            Assert.AreEqual(0, t.BuyAll(s), "입어 본 것이 없으면 사지 않는다");
            for (int p = 0; p < WardrobeRules.PartCount; p++) t.Pick(s, (OutfitPart)p, 2);
            Assert.AreEqual(1, t.Short(s));
            Assert.AreEqual(0, t.BuyAll(s));
            Assert.AreEqual(0, s.OwnedOutfits.Count, "모자라면 하나도 사지 않는다");
            Assert.AreEqual(3, t.Count(s), "입어 본 것은 남는다");
            s.Threads += 2;
            Assert.AreEqual(3 * WardrobeRules.Price, t.BuyAll(s));
            Assert.AreEqual(1, s.Threads);
            for (int p = 0; p < WardrobeRules.PartCount; p++) Assert.AreEqual(2, WardrobeRules.Worn(s, (OutfitPart)p));
            Assert.AreEqual(0, t.Count(s));
        }
    }
}
