// 역할: 서식지에 떠다니는 것(반딧불·잎·꽃잎·포자) 규칙 테스트. 비 오는 밤 반딧불 같은 어색한 조합과 성능 상한을 지킨다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AmbientMoteTests
    {
        [Test]
        public void NothingFloatsInRainOutsideCave()
        {
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                    if (h != HabitatId.Cave)
                        Assert.AreEqual(0, AmbientMoteRules.For(h, t, Weather.Rain).Count, h + " " + t);
        }

        [Test]
        public void FirefliesOnlyWhenDark()
        {
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                    foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                        if (AmbientMoteRules.For(h, t, w).Kind == MoteKind.Firefly)
                            Assert.IsTrue(t == TimeSlot.Night || t == TimeSlot.Evening, h + " " + t + " " + w);
            Assert.AreEqual(MoteKind.Firefly, AmbientMoteRules.For(HabitatId.Glade, TimeSlot.Night, Weather.Sun).Kind);
        }

        [Test]
        public void CountStaysWithinBudgetAndHasArt()
        {
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                    foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                    {
                        var p = AmbientMoteRules.For(h, t, w);
                        Assert.LessOrEqual(p.Count, AmbientMoteRules.MaxCount);
                        if (p.Count > 0) Assert.IsNotNull(p.SpriteKey);
                    }
        }
    }
}
