// 역할: 공연창 자막 자리 규칙 테스트(누르는 자리·키 판과 안 겹침, 화면 안, 옛 옵션 파일은 기본 자리).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LyricPlaceTests
    {
        [Test]
        public void StripNeverCoversPadsOrKeys([Values(LyricPlace.Bottom, LyricPlace.UnderPads)] LyricPlace place, [Values(false, true)] bool two)
        {
            float top, height, width, key = LyricPlaceRules.KeyY(place, true, two);
            LyricPlaceRules.Strip(place, two, out top, out height, out width);
            Assert.GreaterOrEqual(top, RhythmRoad.JudgeY + LyricPlaceRules.PadHalf, "누르는 자리를 덮는다");
            Assert.LessOrEqual(top + height, RhythmRoad.DesignHeight, "화면 밖");
            bool above = top + height <= key - LyricPlaceRules.KeyHalf, below = top >= key + LyricPlaceRules.KeyHalf;
            Assert.IsTrue(above || below, "키 판을 덮는다");
            Assert.GreaterOrEqual(key - LyricPlaceRules.KeyHalf, RhythmRoad.JudgeY + LyricPlaceRules.PadHalf, "키 판이 누르는 자리를 덮는다");
            Assert.LessOrEqual(key + LyricPlaceRules.KeyHalf, RhythmRoad.DesignHeight, "키 판이 화면 밖");
        }

        [Test]
        public void SideStaysBesideTheRoad([Values(4, 6, 8)] int keys)
        {
            float left, width;
            LyricPlaceRules.Side(keys, out left, out width);
            Assert.GreaterOrEqual(left, LyricPlaceRules.DesignWidth / 2 + RhythmRoad.ClearHalf(keys, LyricPlaceRules.SideBottom));
            Assert.LessOrEqual(left + width, LyricPlaceRules.DesignWidth);
            Assert.GreaterOrEqual(width, 300, "글이 들어갈 너비가 없다");
        }

        [Test]
        public void KeysStayPutWithoutLyrics([Values] LyricPlace place)
        {
            Assert.AreEqual(RhythmRoad.KeyY, LyricPlaceRules.KeyY(place, false, false));
        }

        [Test]
        public void DefaultIsBottomAndBrokenValueIsFixed()
        {
            var data = new SettingsData();
            Assert.AreEqual(LyricPlace.Bottom, data.LyricPlace);
            data.LyricPlace = (LyricPlace)9;
            SettingsRules.Sanitize(data);
            Assert.AreEqual(LyricPlace.Bottom, data.LyricPlace);
        }

        [Test]
        public void StepGoesThroughAllPlacesAndBack()
        {
            var p = LyricPlace.Bottom;
            for (int i = 0; i < 4; i++) p = SettingsRules.StepLyricPlace(p, 1);
            Assert.AreEqual(LyricPlace.Bottom, p);
            Assert.AreEqual(LyricPlace.Top, SettingsRules.StepLyricPlace(LyricPlace.Bottom, -1));
        }
    }
}
