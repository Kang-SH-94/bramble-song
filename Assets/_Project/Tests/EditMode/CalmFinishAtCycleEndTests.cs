// 역할: 몸짓 달래기는 편안함이 다 차도 그 주고받기(대답 마디)가 끝날 때 끝나는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 연주 중간에 갑자기 끝나 버렸다.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmFinishAtCycleEndTests
    {
        [TestCase("mouse")]
        [TestCase("fox")]
        [TestCase("hawk")]
        public void FullCalmWaitsForTheCycleToEnd(string id)
        {
            var s = new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, default(CalmBoosts));
            NoteEvent filled = null;
            for (int guard = 0; guard < 500 && filled == null && !s.IsFailed; guard++)
            {
                var next = s.Notes.FirstOrDefault(x => !x.Judged);
                s.Tick(next != null ? next.Time - 0.05 : s.CycleStart(guard));
                var n = s.Notes.FirstOrDefault(x => !x.Judged);
                if (n == null) continue;
                s.Play(n.Note, n.Time);
                if (s.Calm >= 100) filled = n;
                else if (!s.Notes.Any(x => !x.Judged && x.Cycle == n.Cycle)) s.Tick(s.CycleStart(n.Cycle + 1) + 0.001);
            }
            Assert.IsNotNull(filled, "편안함이 차야 한다");
            if (s.IsCompleted) Assert.Pass("마디 끝 덤으로 차서 이미 끝남");
            Assert.IsTrue(s.CompletePending);
            // 마디가 끝나기 전에는 끝나지 않는다.
            var mid = s.Tick(s.CycleStart(filled.Cycle + 1) - 0.05);
            Assert.IsFalse(mid.Completed, "다 찬 순간 끝나면 연주 중간에 끊긴다");
            // 마디 끝에 끝난다.
            var end = s.Tick(s.CycleStart(filled.Cycle + 1) + 0.01);
            Assert.IsTrue(end.Completed);
        }
    }
}
