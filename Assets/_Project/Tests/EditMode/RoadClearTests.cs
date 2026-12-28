// 역할: 공연창 노트 길 투명도 옵션을 확인한다. 뒤가 비쳐 노트가 내려오는 자리를 방해한다는 지적(12-28)이 다시 생기지 않게 지킨다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RoadClearTests
    {
        [Test]
        public void ZeroHidesTheStageAndFullShowsIt()
        {
            for (float y = RhythmRoad.TopY; y <= RhythmRoad.DesignHeight; y += 20)
            {
                Assert.AreEqual(1f, RhythmRoad.FloorCover(y, 0), 0.0001f, "0%인데 뒤가 비친다: " + y);
                Assert.AreEqual(0f, RhythmRoad.FloorCover(y, 100), 0.0001f);
            }
        }

        [Test]
        public void EachStepUpIsClearerEverywhere()
        {
            for (float y = RhythmRoad.TopY; y <= RhythmRoad.DesignHeight; y += 50)
                for (int clear = 10; clear <= 100; clear += 10)
                    Assert.Less(RhythmRoad.FloorCover(y, clear), RhythmRoad.FloorCover(y, clear - 10), "투명도를 올려도 그대로다: " + clear);
        }

        [Test]
        public void NotesAppearOverAMostlyDarkRoadByDefault()
        {
            Assert.GreaterOrEqual(RhythmRoad.FloorCover(RhythmRoad.TopY, new SettingsData().RoadClear), 0.5f, "처음 값에서 노트가 나타나는 자리가 너무 비친다");
        }

        [Test]
        public void BrokenValueIsClampedAndGoodValueStays()
        {
            var data = new SettingsData { RoadClear = 900 };
            SettingsRules.Sanitize(data);
            Assert.AreEqual(100, data.RoadClear);
            data.RoadClear = -5;
            SettingsRules.Sanitize(data);
            Assert.AreEqual(0, data.RoadClear);
            data.RoadClear = 70;
            SettingsRules.Sanitize(data);
            Assert.AreEqual(70, data.RoadClear);
        }
    }
}
