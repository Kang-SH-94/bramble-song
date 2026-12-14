// 역할: 달래기에서 알아낸 취향·좋아하는 가락을 도감에 남기고 다시 꺼내는 규칙 테스트.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmMemoryTests
    {
        private static CalmSession New(string id)
        {
            return new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2), CalmStyle.GestureAnswer, default(CalmBoosts));
        }

        [Test]
        public void RecordsLearnedTastesOnceAndRecallsThem()
        {
            var s = New("mouse");
            s.RememberTaste(TasteCue.LikesFall);
            s.RememberTaste(TasteCue.DislikesTrill);
            var dex = new DexEntry { SpeciesId = "mouse" };
            Assert.AreEqual(2, CalmMemory.Record(dex, s, Mood.Anxious));
            Assert.AreEqual(0, CalmMemory.Record(dex, s, Mood.Anxious), "이미 아는 것은 다시 세지 않는다");
            CollectionAssert.AreEquivalent(new[] { (int)TasteCue.LikesFall, (int)TasteCue.DislikesTrill }, dex.CalmTastes);

            var next = New("mouse");
            CalmMemory.Recall(dex, next);
            Assert.AreEqual(2, next.LearnedTastes.Count);
            Assert.IsTrue(next.LearnedTastes.Contains(TasteCue.LikesFall));
        }

        [Test]
        public void OldSaveWithoutListsStillWorks()
        {
            // 옛 저장(칸이 없던 때)을 읽으면 목록이 null일 수 있다.
            var dex = new DexEntry { SpeciesId = "mouse", CalmTastes = null, FoundMotifs = null };
            var s = New("mouse");
            s.RememberTaste(TasteCue.LikesSwell);
            Assert.DoesNotThrow(() => CalmMemory.Recall(dex, s));
            Assert.IsFalse(CalmMemory.KnowsMotif(dex, Mood.Anxious));
            Assert.AreEqual(1, CalmMemory.Record(dex, s, Mood.Anxious));
        }

        [Test]
        public void LaneSessionsRecordNothing()
        {
            var s = new CalmSession(MonsterCatalog.Get("mouse"), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.5));
            var dex = new DexEntry { SpeciesId = "mouse" };
            Assert.AreEqual(0, CalmMemory.Record(dex, s, Mood.Anxious));
        }
    }
}
