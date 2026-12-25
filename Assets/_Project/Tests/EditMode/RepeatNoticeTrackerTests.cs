// 역할: 되풀이 경고 짧게(RepeatNoticeTracker) 검사 — 세 번째부터 짧게, 오래 지나면 다시 세기, 첫 문장 자르기, 말풍선 보이는 시간.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RepeatNoticeTrackerTests
    {
        [Test]
        public void ThirdRepeatBecomesShort()
        {
            var t = new RepeatNoticeTracker();
            Assert.IsFalse(RepeatNoticeTracker.IsShort(t.Count("가진 악기로는 반응이 없어요.", 1f)));
            Assert.IsFalse(RepeatNoticeTracker.IsShort(t.Count("가진 악기로는 반응이 없어요.", 5f)));
            Assert.IsTrue(RepeatNoticeTracker.IsShort(t.Count("가진 악기로는 반응이 없어요.", 9f)));
        }

        [Test]
        public void DifferentWarningsCountedApart()
        {
            var t = new RepeatNoticeTracker();
            t.Count("가", 1f); t.Count("가", 2f);
            Assert.AreEqual(1, t.Count("나", 3f));
            Assert.AreEqual(3, t.Count("가", 4f));
        }

        [Test]
        public void LongGapOrClockResetStartsOver()
        {
            var t = new RepeatNoticeTracker();
            t.Count("가", 1f); t.Count("가", 2f);
            Assert.AreEqual(1, t.Count("가", 2f + RepeatNoticeTracker.ForgetSeconds + 1f));
            t.Count("가", 200f);
            Assert.AreEqual(1, t.Count("가", 3f), "서식지 시계가 0부터 다시 시작한 새 판");
        }

        [Test]
        public void ManyWarningsReuseOldestSlot()
        {
            var t = new RepeatNoticeTracker();
            for (int i = 0; i < RepeatNoticeTracker.Slots + 3; i++) Assert.AreEqual(1, t.Count("경고" + i, i));
            Assert.AreEqual(2, t.Count("경고" + (RepeatNoticeTracker.Slots + 2), 50f));
        }

        [Test]
        public void ShortFormKeepsFirstSentence()
        {
            Assert.AreEqual("가진 악기로는 반응이 없어요.", RepeatNoticeTracker.ShortForm("가진 악기로는 반응이 없어요. 다른 악기가 필요해요."));
            Assert.AreEqual("길이 막혀 있어요.", RepeatNoticeTracker.ShortForm("길이 막혀 있어요.\n하프가 필요해요."));
            Assert.AreEqual("No reaction.", RepeatNoticeTracker.ShortForm("No reaction. Try another instrument."));
            Assert.AreEqual("反応がありません。", RepeatNoticeTracker.ShortForm("反応がありません。別の楽器を。"));
            Assert.AreEqual("v1.5 ok", RepeatNoticeTracker.ShortForm("v1.5 ok"), "숫자 속 점은 문장 끝이 아니다");
            Assert.AreEqual("한 문장", RepeatNoticeTracker.ShortForm("한 문장"));
        }

        [Test]
        public void ShortNoticeFadesSooner()
        {
            var log = new WorldNoticeLog();
            log.Add("짧게", 0, 0, 0f, NoticeTone.Warn, RepeatNoticeTracker.ShortShowSeconds);
            var n = log.Get(0);
            Assert.AreEqual(1f, WorldNoticeLog.Alpha(n.At, 1f, n.ShowFor));
            Assert.AreEqual(0f, WorldNoticeLog.Alpha(n.At, RepeatNoticeTracker.ShortShowSeconds + WorldNoticeLog.FadeSeconds, n.ShowFor));
            Assert.Less(RepeatNoticeTracker.ShortShowSeconds, WorldNoticeLog.ShowSeconds);
        }
    }
}
