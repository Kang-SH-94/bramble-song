// 역할: 공연 카운트다운 테스트. 시작 전에 4·3·2·1이 박마다 하나씩 나오는지, 준비 시간에 4박이 다 들어가는지 본다.
// 왜: 공연이 카운트다운 없이 시작했다(테스트 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandCountInTests
    {
        [Test]
        public void CountsFourBeatsBeforeStart()
        {
            const double beat = 0.6, start = 10.0;
            Assert.AreEqual(4, BandCountIn.Left(start - 4 * beat + 0.01, start, beat));
            Assert.AreEqual(3, BandCountIn.Left(start - 3 * beat + 0.01, start, beat));
            Assert.AreEqual(2, BandCountIn.Left(start - 2 * beat + 0.01, start, beat));
            Assert.AreEqual(1, BandCountIn.Left(start - 0.01, start, beat));
            Assert.AreEqual(0, BandCountIn.Left(start, start, beat), "시작하면 숫자가 사라진다");
            Assert.AreEqual(0, BandCountIn.Left(start - 5 * beat, start, beat), "세기 전에는 숫자 없음");
        }

        [Test]
        public void LeadInHoldsAllFourBeats()
        {
            Assert.GreaterOrEqual(BandCountIn.LeadSeconds(0.6), 4 * 0.6, "느린 곡: 4박이 다 들어간다");
            Assert.GreaterOrEqual(BandCountIn.LeadSeconds(0.25), BandCountIn.MinLeadSeconds, "빠른 곡도 노트가 내려올 시간은 둔다");
        }
    }
}
