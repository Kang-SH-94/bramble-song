// 역할: 시간대 주변광 규칙 테스트 (어둠이 너무 깊지 않은지, 밤이 낮보다 어두운지).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AmbientLightTests
    {
        [Test]
        public void NeverPitchBlack()
        {
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                    foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                        Assert.GreaterOrEqual(AmbientLightRules.For(t, w, h).Intensity, AmbientLightRules.MinimumIntensity);
        }

        [Test]
        public void NightIsDarkerAndBluerThanDay()
        {
            var day = AmbientLightRules.For(TimeSlot.Day, Weather.Sun, HabitatId.Glade);
            var night = AmbientLightRules.For(TimeSlot.Night, Weather.Sun, HabitatId.Glade);
            Assert.Less(night.Intensity, day.Intensity);
            Assert.Greater(night.B, night.R);
        }

        [Test]
        public void CaveIsDarkerThanGlade()
        {
            Assert.Less(AmbientLightRules.For(TimeSlot.Day, Weather.Sun, HabitatId.Cave).Intensity,
                AmbientLightRules.For(TimeSlot.Day, Weather.Sun, HabitatId.Glade).Intensity);
        }

        [Test]
        public void LerpClampsAndBlends()
        {
            var a = new AmbientLight(0, 0, 0, 0);
            var b = new AmbientLight(1, 1, 1, 1);
            Assert.AreEqual(0.5f, AmbientLight.Lerp(a, b, 0.5f).Intensity, 1e-5);
            Assert.AreEqual(1f, AmbientLight.Lerp(a, b, 3f).R, 1e-5);
        }
    }
}
