// 역할: 물건 위 특수 알림 말풍선 목록(WorldNoticeLog) 테스트.
// 붙이는 곳: EditMode 테스트(Unity 없이 자동 검사에서 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WorldNoticeLogTests
    {
        private static int Alive(WorldNoticeLog log, float now)
        {
            int n = 0;
            for (int i = 0; i < log.Count; i++) if (WorldNoticeLog.Alpha(log.Get(i).At, now) > 0) n++;
            return n;
        }

        [Test]
        public void SameSpotReplacesInsteadOfStacking()
        {
            var log = new WorldNoticeLog();
            log.Add("돌이 노래해요", 10, 5, 0);
            log.Add("이제 따라 불러요", 10.3f, 5, 1);
            Assert.AreEqual(1, Alive(log, 1));
        }

        [Test]
        public void FarSpotsShowTogetherUpToCapacity()
        {
            var log = new WorldNoticeLog();
            for (int i = 0; i < 5; i++) log.Add("알림" + i, i * 10, 0, i * 0.1f);
            Assert.AreEqual(WorldNoticeLog.Capacity, Alive(log, 0.5f));
        }

        [Test]
        public void FadesAfterShowTimeAndIgnoresFutureTimes()
        {
            Assert.AreEqual(1f, WorldNoticeLog.Alpha(0, 1));
            Assert.Greater(WorldNoticeLog.Alpha(0, WorldNoticeLog.ShowSeconds + 0.1f), 0f);
            Assert.AreEqual(0f, WorldNoticeLog.Alpha(0, WorldNoticeLog.ShowSeconds + WorldNoticeLog.FadeSeconds));
            // 서식지 시계는 들어갈 때마다 0부터라, 지난 시각이 미래가 되면 끝난 것으로 친다(FxTiming 규칙).
            Assert.AreEqual(0f, WorldNoticeLog.Alpha(10, 2));
            Assert.AreEqual(0f, WorldNoticeLog.Alpha(-1, 2));
        }

        [Test]
        public void EmptyTextIsIgnored()
        {
            var log = new WorldNoticeLog();
            log.Add(null, 0, 0, 0);
            log.Add("", 0, 0, 0);
            Assert.AreEqual(0, Alive(log, 0));
        }
    
        [Test]
        public void WarningFlagIsKeptAndReplacedAtSameSpot()
        {
            // 막힌 길 경고가 오른쪽 아래 알림 줄에 떠서 안 보였다(사용자 지적) → 경고는 주황 띠 말풍선으로 구분한다.
            var log = new WorldNoticeLog();
            log.Add("길이 막혀 있어요.", 5, 5, 0, true);
            var n = log.Get(0);
            Assert.IsTrue(n.Warn);
            log.Add("갈대 자리", 5.2f, 5, 1); // 같은 자리 보통 알림이 바꿔 쓰면 경고 표시도 지운다
            Assert.IsFalse(n.Warn);
            Assert.AreEqual("갈대 자리", n.Text);
        }

        [Test]
        public void RewardAndTrailTonesAreKept()
        {
            // 특수 보상·흔적 알림도 오른쪽 아래가 아니라 말풍선으로(사용자 요청) → 띠 색을 고를 갈래가 남아야 한다.
            var log = new WorldNoticeLog();
            log.Add("곡의 힘!", 1, 1, 0, NoticeTone.Reward);
            log.Add("메아리", 9, 9, 0, NoticeTone.Trail);
            Assert.AreEqual(NoticeTone.Reward, log.Get(0).Tone);
            Assert.AreEqual(NoticeTone.Trail, log.Get(1).Tone);
            Assert.IsFalse(log.Get(0).Warn);
        }
}
}
