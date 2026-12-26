// 역할: 공연 배경 고르기 옵션(네 가지)의 규칙을 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StageBackdropTests
    {
        [Test]
        public void NewSettingsKeepTheStagePicture()
        {
            Assert.AreEqual(StageBackdrop.Picture, new SettingsData().StageBackdrop);
        }

        [Test]
        public void ArrowsVisitAllFourAndComeBack([Values(1, -1)] int direction)
        {
            var seen = new System.Collections.Generic.HashSet<StageBackdrop>();
            var now = StageBackdrop.Picture;
            for (int i = 0; i < 4; i++)
            {
                seen.Add(now);
                now = SettingsRules.StepStageBackdrop(now, direction);
            }
            Assert.AreEqual(4, seen.Count);
            Assert.AreEqual(StageBackdrop.Picture, now);
        }

        [Test]
        public void BrokenValueFallsBackAndGoodValueStays()
        {
            var data = new SettingsData { StageBackdrop = (StageBackdrop)99 };
            SettingsRules.Sanitize(data);
            Assert.AreEqual(StageBackdrop.Picture, data.StageBackdrop);
            data.StageBackdrop = StageBackdrop.DimPicture;
            SettingsRules.Sanitize(data);
            Assert.AreEqual(StageBackdrop.DimPicture, data.StageBackdrop);
        }
    }
}
