// 역할: 짝짓기 장면의 차례(다가오기 → 노래 → 알)와 두 라비·둥지가 겹치지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 자동 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PairSceneTests
    {
        [Test]
        public void LabiStandBesideTheNestBeforeTheySing()
        {
            Assert.Greater(PairSceneRules.Distance(0f), PairSceneRules.Distance(PairSceneRules.WalkEnd));
            Assert.AreEqual(0f, PairSceneRules.Hop(PairSceneRules.SingStart));
            Assert.GreaterOrEqual(PairSceneRules.Distance(PairSceneRules.SingStart), (PairSceneRules.LabiSize + PairSceneRules.NestW) / 2f - 20f, "그림 여백만큼만 겹친다");
        }

        [Test]
        public void TheyTakeTurnsAndTheEggComesAfterTheLastNote()
        {
            for (int i = 0; i < PairSceneRules.NoteCount; i++)
            {
                Assert.AreEqual(PairSceneRules.NoteSide(i), PairSceneRules.Singer(PairSceneRules.NoteTime(i) + 0.01f));
                Assert.Greater(PairSceneRules.NotePitch(i), 0);
            }
            Assert.AreEqual(-1, PairSceneRules.Singer(PairSceneRules.HeartAt));
            Assert.Less(PairSceneRules.NoteTime(PairSceneRules.NoteCount - 1), PairSceneRules.EggAt);
            Assert.AreEqual(0f, PairSceneRules.EggLift(PairSceneRules.EggLanded), 1e-4f);
            Assert.Greater(PairSceneRules.End - PairSceneRules.TextAt, 1.5f, "알림 글을 읽을 틈");
        }
    }
}
