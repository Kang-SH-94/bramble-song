// 역할: 공연에서 놓쳤을 때 소리가 있는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 소감: 놓쳤을 때 효과음이 아예 없어 이상했다.
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandMissSoundTests
    {
        [Test]
        public void MissSoundExistsAndIsGentle()
        {
            SoundEntry miss = null;
            foreach (var e in SfxBook.Entries()) if (e.Key == SoundKeys.BandMiss) miss = e;
            Assert.IsNotNull(miss, "공연 놓침 소리(band.miss)가 없다");
            var r = miss.Render();
            Assert.Less(r.Seconds, 1.0, "놓침 소리는 짧아야 한다(뒤 여백 포함)");
            float peak = 0;
            foreach (var x in r.Samples) peak = System.Math.Max(peak, System.Math.Abs(x));
            Assert.Greater(peak, 0.01f, "들리지 않는다");
            Assert.LessOrEqual(peak, 0.3f, "귀 피로 규칙: 자주 나는 소리는 작게");
        }
    }
}
