// 역할: 마을 시험용 키(F5·F11·F12)가 주는 것과 건드리지 않는 것 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TesterRulesTests
    {
        // F5를 눌러도 실타래가 안 늘어 옷을 살 수 없었다(사용자 지적 12-26).
        [Test]
        public void SuppliesBuyEveryOutfitColor()
        {
            var save = new SaveData();
            TesterRules.GiveSupplies(save);
            for (int part = 0; part < WardrobeRules.Ramps.Length; part++)
                for (int color = 1; color < WardrobeRules.Ramps[part].Length; color++)
                    Assert.IsTrue(WardrobeRules.Buy(save, (OutfitPart)part, color), part + "/" + color);
        }

        [Test]
        public void SuppliesNeverFillThePartStore()
        {
            var save = new SaveData();
            for (int i = 0; i < 5; i++) TesterRules.GiveSupplies(save);
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart)))
            {
                Assert.Greater(RanchWorkRules.PartCount(save, p), 0);
                Assert.Less(RanchWorkRules.PartCount(save, p), RanchWorkRules.PartStockCap, "가득 차면 작업대가 멈춘다");
            }
        }

        [Test]
        public void AllSongsOpenWithoutTouchingQuestsOrShop()
        {
            var save = new SaveData();
            Assert.IsTrue(TesterRules.OpenAllSongs(save));
            foreach (var id in BandSongBook.Order) Assert.IsTrue(BandSongBook.IsUnlocked(save, id), id.ToString());
            Assert.IsFalse(TesterRules.OpenAllSongs(save), "두 번째는 바뀌는 것이 없다");

            Assert.AreEqual(UnsentLetterRules.StepOf(new SaveData()), UnsentLetterRules.StepOf(save));
            Assert.AreEqual(NaraeSongRules.StageOf(new SaveData()), NaraeSongRules.StageOf(save));
            Assert.IsFalse(save.StormHawkTamed);
            Assert.AreEqual(1, RhythmFrameRules.Order.Count(f => RhythmFrameRules.IsOwned(save, f)), "테두리는 사거나 퀘스트로 받아 봐야 한다");
            Assert.AreEqual(0, save.OwnedOutfits.Count);
        }

        [Test]
        public void DailyThingsCanBeDoneAgain()
        {
            var save = new SaveData { Day = 4, ConcertDay = 4, SerenadeDay = 4, RequestSwapDay = 4, PeddlerSoldDay = 4 };
            save.BandWeekly = new BandWeeklyData { Done = true };
            TesterRules.ResetDaily(save);
            Assert.IsFalse(BandRules.PlayedToday(save));
            Assert.IsFalse(SerenadeRules.PlayedToday(save));
            Assert.IsFalse(save.BandWeekly.Done);
            Assert.AreNotEqual(save.Day, save.PeddlerSoldDay);
            Assert.AreNotEqual(save.Day, save.RequestSwapDay);
        }
    }
}
