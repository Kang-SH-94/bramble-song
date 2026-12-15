// 역할: 달래기가 다 찼을 때 부르는 쪽이 반드시 알 수 있는지(Play 결과 또는 Tick 보고) 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 편안함 100%인데 곡만 계속 돌고 몸짓이 더 안 나왔다
// (대답 마디를 다 맞힌 덤으로 Tick 안에서 다 찼는데 화면은 Play 결과만 봤다).
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmCompletionTests
    {
        [TestCase("mouse")]
        [TestCase("fox")]
        [TestCase("hawk")]
        public void CompletionIsAlwaysReportedToTheCaller(string id)
        {
            var s = new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, default(CalmBoosts));
            bool reported = false;
            bool viaTick = false;
            for (int guard = 0; guard < 500 && !s.IsCompleted && !s.IsFailed; guard++)
            {
                var next = s.Notes.FirstOrDefault(x => !x.Judged);
                var tick = s.Tick(next != null ? next.Time - 0.05 : s.CycleStart(guard));
                if (tick.Completed) { reported = true; viaTick = true; break; }
                var n = s.Notes.FirstOrDefault(x => !x.Judged);
                if (n == null) continue;
                var o = s.Play(n.Note, n.Time);
                if (o.Completed) { reported = true; break; }
                // 홀드면 끝까지 누른 것으로 친다(Tick이 끝 시각을 지나며 마무리한다).
                // 대답 마디가 끝나는 순간(마디 맞힘 덤)도 Tick으로 지나 본다.
                if (s.Notes.Any(x => !x.Judged && x.Cycle == n.Cycle)) continue;
                var closing = s.Tick(s.CycleStart(n.Cycle + 1) + 0.001);
                if (closing.Completed) { reported = true; viaTick = true; break; }
            }
            Assert.IsTrue(s.IsCompleted, "끝까지 맞히면 다 차야 한다");
            Assert.IsTrue(reported, "다 찼는데 Play 결과에도 Tick 보고에도 알림이 없다");
            // 이미 끝난 뒤의 Tick도 Completed를 알려 부르는 쪽이 놓쳐도 다음 프레임에 끝낸다.
            Assert.IsTrue(s.Tick(s.CycleStart(99)).Completed);
            TestContext.WriteLine(viaTick ? "Tick에서 다 참" : "Play에서 다 참");
        }
    }
}
