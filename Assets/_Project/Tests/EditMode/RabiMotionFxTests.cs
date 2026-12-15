// 역할: 라비 동작 이펙트 규칙 테스트. 가만히 있을 땐 아무것도 안 내고, 표의 종은 모두 실제 라비이며, 그림 키가 있다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RabiMotionFxTests
    {
        private static readonly string[] WithFx = { "hawk", "bird", "panther", "wolf", "deer", "moth", "wisp", "owl", "boar", "lizard", "raccoon", "fox", "snake", "songbird" };

        [Test]
        public void IdleNeverShowsFx()
        {
            // 사용자 요청: 이펙트는 상시로 두지 않고 특정 동작에서만.
            foreach (var id in MonsterCatalog.All.Keys)
                Assert.AreEqual(MotionFxKind.None, RabiMotionFxRules.For(id, RabiMotion.Idle).Kind, id);
        }

        [Test]
        public void TableSpeciesExistAndHaveFx()
        {
            foreach (var id in WithFx)
            {
                Assert.IsNotNull(MonsterCatalog.Get(id), id + " 는 라비 목록에 없다");
                bool any = RabiMotionFxRules.For(id, RabiMotion.Walk).Kind != MotionFxKind.None
                        || RabiMotionFxRules.For(id, RabiMotion.Attack).Kind != MotionFxKind.None;
                Assert.IsTrue(any, id);
            }
        }

        [Test]
        public void StormHawkRidesWindWhenMovingAndSparksWhenAttacking()
        {
            var walk = RabiMotionFxRules.For("hawk", RabiMotion.Walk);
            Assert.AreEqual(MotionFxKind.Wind, walk.Kind);
            Assert.Less(walk.VelForward, 0f, "바람 줄은 뒤로 흐른다");
            Assert.AreEqual(MotionFxKind.Spark, RabiMotionFxRules.For("hawk", RabiMotion.Attack).Kind);
        }

        [Test]
        public void StylesStayWithinBudget()
        {
            foreach (var id in MonsterCatalog.All.Keys)
                foreach (RabiMotion m in System.Enum.GetValues(typeof(RabiMotion)))
                {
                    var s = RabiMotionFxRules.For(id, m);
                    if (s.Kind == MotionFxKind.None) continue;
                    Assert.IsNotNull(RabiMotionFxRules.SpriteKey(s.Kind), id + " " + m);
                    Assert.Greater(s.Life, 0f);
                    Assert.LessOrEqual(s.Burst, RabiMotionFxRules.PoolSize);
                    // 걷기는 조각이 사는 동안 쌓여도 풀을 넘지 않게 사이를 둔다.
                    if (m == RabiMotion.Walk) Assert.LessOrEqual(s.Life / s.Interval, RabiMotionFxRules.PoolSize, id);
                }
        }

        [Test]
        public void SpeciesOfReadsSpriteKey()
        {
            Assert.AreEqual("hawk", RabiMotionFxRules.SpeciesOf("monster.hawk"));
            Assert.AreEqual("fox", RabiMotionFxRules.SpeciesOf("monster.fox.variant"));
            Assert.IsNull(RabiMotionFxRules.SpeciesOf("player"));
        }
    }
}
