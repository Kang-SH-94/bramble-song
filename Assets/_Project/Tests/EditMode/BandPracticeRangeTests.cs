// 역할: 연습할 부분 고르기(BandPracticeRange) 테스트: 0.1초 단위 옮기기, 가장 짧은 길이, 저장·다른 곡.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandPracticeRangeTests
    {
        private static BandPracticeRange Of(double seconds)
        {
            var r = new BandPracticeRange();
            r.Reset(seconds);
            return r;
        }

        [Test]
        public void StartsWithTheWholeSong()
        {
            var r = Of(76.84);
            Assert.IsTrue(r.IsWhole);
            Assert.AreEqual(768, r.To);
            Assert.AreEqual(76.84, r.ToSeconds, 1e-9, "곡 끝을 고르면 마지막 음까지 들어간다");
        }

        [Test]
        public void StepsMoveOnlyTheChosenEnd()
        {
            var r = Of(60);
            Assert.IsTrue(r.SetTo(300));
            Assert.IsTrue(r.SetFrom(100));
            foreach (int step in new[] { 1, 5, 10 })
            {
                Assert.IsTrue(r.Nudge(false, step)); Assert.AreEqual(300, r.To);
                Assert.IsTrue(r.Nudge(false, -step)); Assert.AreEqual(100, r.From);
                Assert.IsTrue(r.Nudge(true, step)); Assert.AreEqual(100, r.From);
                Assert.IsTrue(r.Nudge(true, -step)); Assert.AreEqual(300, r.To);
            }
            for (int i = 0; i < 1000; i++) r.Nudge(false, 1); // 0.1초를 여러 번 더해도 끝자리가 쌓이지 않는다
            Assert.AreEqual(300 - BandPracticeRange.Shortest, r.From, "끝보다 3초 앞에서 멈춘다");
            Assert.AreEqual(27.0, r.FromSeconds);
        }

        [Test]
        public void NeverShorterThanThreeSecondsOrOutsideTheSong()
        {
            var r = Of(60);
            r.SetFrom(200);
            Assert.IsTrue(r.SetTo(0));
            Assert.AreEqual(230, r.To);
            Assert.IsFalse(r.CanNudge(true, -1));
            Assert.IsFalse(r.CanNudge(false, 1));
            Assert.IsFalse(r.Nudge(false, 5), "움직일 자리가 없으면 그대로");
            r.SetTo(99999);
            Assert.AreEqual(600, r.To);
            Assert.IsFalse(r.CanNudge(true, 1));
            r.SetFrom(-50);
            Assert.AreEqual(0, r.From);
            Assert.IsFalse(r.CanNudge(false, -1));
        }

        [Test]
        public void SavedRangeBelongsToItsSong()
        {
            var save = new SaveData();
            var a = BandSongBook.Get(BandSongId.Festival);
            var b = BandSongBook.Get(BandSongId.Village);
            var r = new BandPracticeRange();
            r.Load(save, a);
            Assert.IsTrue(r.IsWhole, "처음은 곡 전체");
            r.SetTo(300); r.SetFrom(203);
            r.Store(save, a.Id);
            r.Load(save, b);
            Assert.IsTrue(r.IsWhole, "다른 곡이면 곡 전체");
            r.Load(save, a);
            Assert.AreEqual(203, r.From);
            Assert.AreEqual(300, r.To);
        }

        [Test]
        public void BrokenSaveIsPulledInsideTheSong()
        {
            var a = BandSongBook.Get(BandSongId.Festival);
            var save = new SaveData { BandPracticeSong = (int)a.Id, BandPracticeFromTenths = 999999, BandPracticeToTenths = -5 };
            var r = new BandPracticeRange();
            r.Load(save, a);
            Assert.AreEqual(0, r.From);
            Assert.AreEqual(BandPracticeRange.Shortest, r.To);
        }

        [Test]
        public void ClockReadsMinutesSecondsAndTenths()
        {
            Assert.AreEqual("0:00.0", BandPracticeRange.Clock(0));
            Assert.AreEqual("0:20.3", BandPracticeRange.Clock(203));
            Assert.AreEqual("2:07.9", BandPracticeRange.Clock(1279));
            Assert.AreEqual(203, BandPracticeRange.ToTenths(20.34));
        }
    }
}
