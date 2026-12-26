// 역할: 마을 왼쪽 위(목동 레벨 칸 아래) "다음 목표" 칸. 지금 하면 좋은 일 하나를 짧게 보여 준다(고르기는 Logic/NextGoalRules).
// 붙이는 곳: 없음 (VillageScreen.DrawHud가 부른다).
// 왜: 마을에 들어오면 어지럽고 무엇을 해야 할지 모르겠다는 소감, 할 일을 몰라 하루를 헛보낸 일(12-20 친구 테스트).
using BrambleSong.Guide;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class NextGoalHud
    {
        private const float Width = 236f, Pad = 6f, HeadH = 14f;
        // 글은 목표나 언어가 바뀔 때만 만든다(매 프레임 문자열 합치기 없음, 작업 규칙 1번).
        private NextGoal shown;
        private bool built;
        private Language lang = (Language)(-1);
        private string head, body;

        /// <summary>칸을 그리고 아래 끝 y를 돌려준다. 보여 줄 목표가 없으면 그리지 않고 y 그대로.</summary>
        public float Draw(float x, float y, float s, SaveData save)
        {
            bool tutorialRunning = Tutorial.Enabled && (!Tutorial.Flow.IsDone || Tutorial.Flow.GuideRunning);
            var g = NextGoalRules.Pick(save, tutorialRunning);
            if (g.Kind == NextGoalKind.None) return y;
            if (!built || !g.SameAs(shown) || lang != BrambleSong.Localization.Loc.Current) Build(g);

            var hs = Hud.Style(11, TextAnchor.UpperLeft, true);
            var bs = Hud.Style(11, TextAnchor.UpperLeft);
            bool wrap = bs.wordWrap;
            bs.wordWrap = true;
            float innerW = (Width - Pad * 2) * s;
            float bodyH = Hud.TextHeight(body, bs, innerW);
            var box = new Rect(x, y, Width * s, (Pad * 2 + HeadH) * s + bodyH);
            Hud.Box(box, 0.8f);
            hs.normal.textColor = UiSkin.Accent;
            Hud.Label(new Rect(box.x + Pad * s, box.y + Pad * s, innerW, HeadH * s), head, hs);
            Hud.Label(new Rect(box.x + Pad * s, box.y + (Pad + HeadH) * s, innerW, bodyH), body, bs);
            bs.wordWrap = wrap; // 스타일은 여러 화면이 같이 쓴다. 끈 채 두면 레벨 업 판 같은 다른 글이 줄바꿈을 못 해 잘린다.
            return box.yMax;
        }

        private void Build(NextGoal g)
        {
            shown = g;
            built = true;
            lang = BrambleSong.Localization.Loc.Current;
            head = Hud.Text("goal.head", "다음 목표");
            switch (g.Kind)
            {
                case NextGoalKind.RanchFull:
                    body = Hud.Text("goal.ranch_full", "목장이 가득 찼어요. 목장 레벨을 올리거나 라비를 팔아 자리를 만들어요");
                    break;
                case NextGoalKind.RanchFullMax:
                    body = Hud.Text("goal.ranch_full_max", "목장이 가득 찼어요. 라비를 팔아 자리를 만들어요");
                    break;
                case NextGoalKind.UnlockHabitat:
                    body = Hud.Format("goal.unlock", "{0} 열기: {1}", HintText.HabitatName(g.Habitat), RegionMapPanel.CondText(g.Cond));
                    break;
                default:
                    body = Hud.Format("goal.meet", "서식지에서 새 라비를 만나요 (친구 {0}종)", g.FriendCount);
                    break;
            }
        }
    }
}
