// 역할: 나래의 밤 언덕 안내(NaraeNightRules) 검사: 할 일이 있을 때만, 시간대마다 맞는 말이 나오는지.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NaraeNightTests
    {
        private static SaveData AtHill() { return new SaveData { Day = 5, NaraeRumorHeard = true }; }

        [TestCase(0, NightHint.Later, 3)]
        [TestCase(2, NightHint.Later, 1)]
        [TestCase(3, NightHint.Next, 0)]
        [TestCase(4, NightHint.Tomorrow, -1)]
        public void HintFollowsTheNextTrip(int nextSlot, NightHint hint, int trips)
        {
            Assert.AreEqual(hint, NaraeNightRules.Hint(AtHill(), nextSlot));
            Assert.AreEqual(trips, NaraeNightRules.TripsBeforeNight(nextSlot));
        }

        [Test]
        public void NextHintMeansNaraeReallySingsOnThatTrip()
        {
            var save = AtHill();
            for (int slot = 0; slot <= (int)TimeSlot.Night; slot++)
                Assert.AreEqual(NaraeNightRules.Hint(save, slot) == NightHint.Next,
                    NaraeSongRules.SingsHere(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone, (TimeSlot)slot), ((TimeSlot)slot).ToString());
        }

        [Test]
        public void NothingToSayBeforeTheRumorOrAfterTheFriend()
        {
            Assert.AreEqual(NightHint.None, NaraeNightRules.Hint(new SaveData(), 3));
            var save = AtHill();
            Assert.IsTrue(NaraeSongRules.Meet(save));
            Assert.AreEqual(NightHint.Next, NaraeNightRules.Hint(save, 3), "고슴도치에게 노래하는 것도 밤 언덕이다");
            Assert.IsTrue(NaraeNightRules.MarksZone(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone));
            Assert.IsTrue(NaraeSongRules.Befriend(save));
            Assert.AreEqual(NightHint.None, NaraeNightRules.Hint(save, 3));
            Assert.IsFalse(NaraeNightRules.MarksZone(save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone));
        }
    }
}
