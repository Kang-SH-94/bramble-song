// 역할: 여러 장으로 나눈 도움말 카드 표. 카드 글 키 → 차례대로 보여 줄 장(글 키)들. 장마다 TutorialArt에 그림 장면이 있다.
// 붙이는 곳: 없음 (엔진 없는 표). TutorialCardScreen이 읽어 [다음]/[이전]으로 넘긴다. 검사: TutorialPagesTests.
// 왜 나누나: 한 창에 긴 글을 몰아넣으면 읽지 않는다(사용자 "여러 창으로 설명해도 괜찮으니 글자수는 줄이고 그림으로").
//            장마다 짧은 두 줄 + 그 내용을 보여 주는 그림 한 장.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class TutorialPages
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
        {
            // 숨은 덤불: 숨어 있다 → 좋아하는 악기 찾기 → 경계 막대 → 이어 불기
            { "tutorial.once.hidden", new[] { "tutorial.once.hidden", "tutorial.once.hidden.p2", "tutorial.once.hidden.p3", "tutorial.once.hidden.p4" } },
            // 한 키로 부르기(CallRules.Enabled): 누르고 있기 → 멈추면 떼기 → 악기 바꾸기 → 가락 바꾸기(성격) → 경계 막대·덤불 재료
            { "tutorial.once.call", new[] { "tutorial.once.call", "tutorial.once.call.p2", "tutorial.once.call.p3", "tutorial.once.call.p4", "tutorial.once.call.p5" } },
            // 우두머리가 평소 테이밍과 다른 점: 두 단계와 기세 → 두르는 방어 → 동료 합주로 방어 깨기
            { "tutorial.once.boss", new[] { "tutorial.once.boss", "tutorial.once.boss.p2", "tutorial.once.boss.p3" } },
            // 보스전 2단계: 노트로 기세 꺾기 → 동료 솔로
            { "tutorial.once.boss_concert", new[] { "tutorial.once.boss_concert", "tutorial.once.boss_concert.p2" } },
            // 아래는 "키 + 할 일 + 왜" 방식으로 바꾸며 한 장에 두세 가지만 두려고 나눈 카드(사용자 12-20 "짧으면 알 수 있는 게 없다" → 줄마다 이유 한 줄)
            // 첫 카드: 무엇을 하는 게임인지 → 지금 무엇부터 할지(마을이 어지럽고 할 일을 몰랐다는 소감, 12-20)
            { "tutorial.welcome", new[] { "tutorial.welcome", "tutorial.welcome.p2" } },
            { "tutorial.once.herd", new[] { "tutorial.once.herd", "tutorial.once.herd.p2" } },
            { "tutorial.once.companion", new[] { "tutorial.once.companion", "tutorial.once.companion.p2" } },
            { "tutorial.once.b_workshop", new[] { "tutorial.once.b_workshop", "tutorial.once.b_workshop.p2" } },
            { "tutorial.once.b_ranch", new[] { "tutorial.once.b_ranch", "tutorial.once.b_ranch.p2" } },
            // 목장 "일 맡기기": 맡기는 법과 먹이 → 노래 기운 올리는 법
            { "tutorial.once.work", new[] { "tutorial.once.work", "tutorial.once.work.p2" } },
            // 마중 자리: 지도에서 초대하기 → 제시간에 만나러 가기
            { "tutorial.once.invite", new[] { "tutorial.once.invite", "tutorial.once.invite.p2" } },
            // 나들이 채비: 지도에서 챙기기 → 숲에서 쓰이는 때
            { "tutorial.once.outing", new[] { "tutorial.once.outing", "tutorial.once.outing.p2" } },
            { "tutorial.once.b_stage", new[] { "tutorial.once.b_stage", "tutorial.once.b_stage.p2" } },
        };

        /// <summary>카드의 장 목록. 나누지 않은 카드는 자기 키 하나. 카드를 띄울 때 한 번만 부른다(매 프레임 아님).</summary>
        public static string[] For(string textKey)
        {
            string[] pages;
            if (textKey != null && table.TryGetValue(textKey, out pages)) return pages;
            return new[] { textKey };
        }

        public static IEnumerable<string> SplitCards { get { return table.Keys; } }
    }
}
