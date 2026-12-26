// 역할: 지나가는 무리가 가락마다 눈에 보이게 반응하는지 지킨다(멈추기만 하고 반응이 없던 지적 12-26).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HerdReactionRulesTests
    {
        [Test]
        public void EveryHerdMemberHopsWhenListening()
        {
            for (int count = 3; count <= 4; count++)
                for (int i = 0; i < count; i++)
                {
                    Assert.Greater(HerdReactionRules.Hop(HerdMood.Listens, i, i, count), 0, "제 차례 박에 뛴다");
                    Assert.AreEqual(0, HerdReactionRules.Hop(HerdMood.Listens, i, (i + 1) % count, count), "한 박에 한 마리씩");
                    Assert.IsTrue(HerdReactionRules.ShowsMark(HerdMood.Listens, i, i));
                }
        }

        [Test]
        public void FavoriteIsBiggerAndRepeatDoesNotHop()
        {
            Assert.Greater(HerdReactionRules.Hop(HerdMood.Loves, 0, 0, 3), HerdReactionRules.Hop(HerdMood.Listens, 0, 0, 3));
            Assert.AreEqual(0, HerdReactionRules.Hop(HerdMood.Puzzled, 0, 0, 3));
            Assert.IsTrue(HerdReactionRules.ShowsMark(HerdMood.Puzzled, 0, 2), "물음표는 바로 뜬다");
        }

        [Test]
        public void ReactionStartsWithTheSoundAndEnds()
        {
            foreach (var m in new[] { HerdMood.Listens, HerdMood.Loves, HerdMood.Puzzled, HerdMood.Dances })
            {
                Assert.AreEqual(0, HerdReactionRules.Hop(m, -0.1, 0, 3));
                Assert.IsFalse(HerdReactionRules.ShowsMark(m, -0.1, 0));
                Assert.AreEqual(0, HerdReactionRules.Hop(m, HerdReactionRules.BeatsOf(m), 0, 3));
                Assert.IsFalse(HerdReactionRules.ShowsMark(m, HerdReactionRules.BeatsOf(m), 0));
            }
        }
    }
}
