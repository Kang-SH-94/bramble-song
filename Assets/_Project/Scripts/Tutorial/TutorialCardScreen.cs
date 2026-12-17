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
        private string forBody;
        private bool forMeasured;
        // 창 560: 440 창에 줄바꿈 없이 빽빽하다는 소감(이야기 창과 같은 소감)으로 넓혔다. 본문 높이는 글을 재서 정하고(최소 네 줄),
        // 번역표에서 문장마다 줄을 나눠 둔다. 바꾸면 tools/fonts/check_text_widths.py의 tutorial.once 줄도 고친다.
        private const int PanelMaxW = 560, BodyPad = 24, TitleH = 40, BodyGap = 14, MinBodyH = 16 * 4;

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
            // 글자 모양(GUIStyle)은 OnGUI 안에서만 잴 수 있다. 밖(마우스 칸 찾기)에서는 잰 값이 없을 때만 기본 높이로 놓는다.
            bool canMeasure = Event.current != null;
            if (rects.Length == ItemCount && w == forW && h == forH && ReferenceEquals(body, forBody) && (forMeasured || !canMeasure)) return;
            forW = w;
            forH = h;
            forBody = body;
            forMeasured = canMeasure;
            int pw = Mathf.Min(w - 24, PanelMaxW);
            int bodyH = 16 * 6;
            if (canMeasure)
            {
                var st = MenuDraw.Style(1, TextAnchor.UpperLeft);
                st.wordWrap = true; // 그릴 때(MenuDraw.Wrapped)와 같은 줄 나눔으로 잰다
                bodyH = Mathf.Max(MinBodyH, Mathf.CeilToInt(Hud.TextHeight(body, st, (pw - BodyPad * 2) * MenuDraw.Scale) / MenuDraw.Scale));
                st.wordWrap = false;
            }
            int ph = TitleH + bodyH + BodyGap + 34 + (canSkip ? 26 : 0);
            ph = Mathf.Min(ph, h - 40);
            panel = new UiRect((w - pw) / 2, Mathf.Max(4, (h - 34 - ph) / 2), pw, ph);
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
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Wrapped(new UiRect(panel.X + BodyPad, panel.Y + TitleH, panel.W - BodyPad * 2, rects[0].Y - panel.Y - TitleH - BodyGap), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], okText, Selected == 0, true, TextAnchor.MiddleCenter);
            if (canSkip) MenuDraw.Item(rects[1], skipText, Selected == 1, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int x = bar.X + (bar.W - MenuDraw.KeyHintWidth(keyConfirm, actConfirm)) / 2;
            MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
        }
    }
}
