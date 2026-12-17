// 역할: 의뢰 게시판 알림 이름표 규칙 테스트(의뢰와 수집 기록 보상을 따로 센다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BoardSignRulesTests
    {
        [Test]
        public void RewardOnlyIsNotCountedAsFinishedRequest()
        {
            // 버그 재현: 의뢰를 다 건넨 뒤 받을 수집 기록 보상만 1개 남았는데 "끝낸 의뢰 1개"로 떴다.
            var s = new SaveData { Day = 2 };
            s.DexFor("mouse").Caught = true;
            s.DexFor("fox").Caught = true;
            s.DexFor("bird").Caught = true; // 라비 3종 기록을 받을 수 있다
            Assert.AreEqual(0, s.Requests.Count);
            Assert.Greater(MilestoneRules.ClaimableCount(s), 0);
            Assert.AreEqual(0, BoardSignRules.ReadyRequests(s));
            Assert.AreEqual(BoardSignKind.Rewards,
                BoardSignRules.Pick(BoardSignRules.ReadyRequests(s), MilestoneRules.ClaimableCount(s)));
        }

        [Test]
        public void PickSeparatesKinds()
        {
            Assert.AreEqual(BoardSignKind.None, BoardSignRules.Pick(0, 0));
            Assert.AreEqual(BoardSignKind.Requests, BoardSignRules.Pick(2, 0));
            Assert.AreEqual(BoardSignKind.Rewards, BoardSignRules.Pick(0, 1));
            Assert.AreEqual(BoardSignKind.Both, BoardSignRules.Pick(1, 1));
        }
    }
}
