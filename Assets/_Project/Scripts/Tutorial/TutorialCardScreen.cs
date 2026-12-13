// 역할: 튜토리얼 설명 카드. 짧은 글(왜 하는지 → 무엇을 하는지 → 어떻게)과 키 그림 칸, [알았어요] 버튼.
//       첫 카드(환영)에는 [튜토리얼 건너뛰기]도 있다. 떠 있는 동안 게임이 멈춘다.
// 붙이는 곳: 없음 (TutorialDirector가 띄운다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Guide
{
    public sealed class TutorialCardScreen : MenuScreen
    {
        private readonly TutorialPrompt prompt;
        private readonly bool canSkip;
        private string title, body, okText, skipText, keyConfirm, actConfirm;
        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int forW, forH;

        public TutorialCardScreen(TutorialPrompt prompt)
        {
            this.prompt = prompt;
            canSkip = prompt.TextKey == "tutorial.welcome";
        }

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return canSkip ? 2 : 1; } }

        public override void Refresh()
        {
            title = Loc.Get("tutorial.card_title");
            string key = TutorialDirector.KeyFor(prompt.KeyAction);
            body = key != null ? Loc.Format(prompt.TextKey, key) : Loc.Get(prompt.TextKey);
            okText = Loc.Get(canSkip ? "tutorial.start" : "tutorial.ok");
            skipText = Loc.Get("tutorial.skip");
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actConfirm = Loc.Get("action.confirm");
        }

        public override UiRect ItemRect(int index)
        {
            Ensure();
            return rects[index];
        }

        private void Ensure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == ItemCount && w == forW && h == forH) return;
            forW = w;
            forH = h;
            int pw = Mathf.Min(w - 24, 440), ph = 176 + (canSkip ? 26 : 0);
            panel = new UiRect((w - pw) / 2, (h - ph) / 2, pw, ph);
            rects = new UiRect[ItemCount];
            int y = panel.Bottom - 34 - (canSkip ? 26 : 0);
            for (int i = 0; i < ItemCount; i++) rects[i] = new UiRect(panel.X + pw / 2 - 100, y + i * 26, 200, MenuLayout.RowHeight);
        }

        protected override void Activate(int index)
        {
            if (index == 1)
            {
                UiAudio.Play(UiSfx.Back);
                Tutorial.SkipAll();
            }
            else
            {
                UiAudio.Play(UiSfx.Confirm);
                if (Tutorial.Flow.DismissCard()) Tutorial.Store();
            }
            Root.Pop(this);
        }

        // Esc로 닫아도 읽은 것으로 친다 (카드가 다시 뜨지 않게).
        protected override void Back()
        {
            Activate(0);
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Wrapped(new UiRect(panel.X + 16, panel.Y + 34, panel.W - 32, rects[0].Y - panel.Y - 40), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], okText, Selected == 0, true, TextAnchor.MiddleCenter);
            if (canSkip) MenuDraw.Item(rects[1], skipText, Selected == 1, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int x = bar.X + (bar.W - MenuDraw.KeyHintWidth(keyConfirm, actConfirm)) / 2;
            MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
        }
    }
}
