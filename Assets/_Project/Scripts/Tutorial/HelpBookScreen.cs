// 역할: "도움말 다시 보기" 창. 지금까지 본 설명 카드를 목록으로 보여 주고, 고르면 그 카드를 처음부터(여러 장이면 첫 장부터) 다시 띄운다.
//       목록이 창보다 길면 고른 줄을 따라 굴러가고, 마우스 휠로도 굴린다.
// 붙이는 곳: 없음 (일시정지 메뉴 PauseMenu가 연다. 일시정지 메뉴는 마을·지도·서식지 어디서나 Esc로 열린다).
// 왜: 카드를 Enter로 실수로 넘기면 다시 볼 길이 없었다(사용자 테스트 12-20 "어디서든 튜토리얼을 다시 볼 수 있어야").
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Guide
{
    public sealed class HelpBookScreen : MenuScreen
    {
        private const int PanelW = 300, RowH = 24, RowGap = 2, TitleH = 44, BottomPad = 14, MaxRows = 14;

        private List<TutorialHelpBook.Entry> entries = new List<TutorialHelpBook.Entry>();
        private string[] names = new string[0];
        private string title, emptyText, keyConfirm, actConfirm, keyBack, actBack;
        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int top, visible, rectsForW, rectsForH, rectsForTop = -1;

        public override int ItemCount { get { return entries.Count; } }

        public override void OnOpen()
        {
            // 목록은 열 때 한 번만 만든다(매 프레임 할당 없음). 창이 떠 있는 동안 새 카드를 볼 일은 없다.
            entries = TutorialHelpBook.Seen(Tutorial.Flow.Data);
            base.OnOpen();
        }

        public override void Refresh()
        {
            title = Loc.Get("help.title");
            emptyText = Loc.Get("help.empty");
            if (names.Length != entries.Count) names = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++) names[i] = Loc.Get(entries[i].NameKey);
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actConfirm = Loc.Get("action.confirm");
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actBack = Loc.Get("action.cancel");
        }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return index >= 0 && index < rects.Length ? rects[index] : default(UiRect);
        }

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == entries.Count && w == rectsForW && h == rectsForH && top == rectsForTop) return;
            rectsForW = w;
            rectsForH = h;
            // 창에 들어갈 줄 수: 화면 높이에서 아래 키 띠(34)와 위아래 여백을 뺀 만큼, 많아도 MaxRows
            int fit = (h - 34 - 40 - TitleH - BottomPad) / (RowH + RowGap);
            visible = Mathf.Clamp(Mathf.Min(fit, MaxRows), 1, Mathf.Max(1, entries.Count));
            top = Mathf.Clamp(top, 0, Mathf.Max(0, entries.Count - visible));
            rectsForTop = top;
            int ph = TitleH + visible * (RowH + RowGap) + BottomPad;
            panel = new UiRect(w / 2 - PanelW / 2, Mathf.Max(4, (h - 34 - ph) / 2), PanelW, ph);
            rects = new UiRect[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                int row = i - top;
                // 보이지 않는 줄은 빈 칸(마우스가 닿지 않는다). 키로 고르면 OnCursorMoved가 굴려 보이게 한다.
                rects[i] = row >= 0 && row < visible ? new UiRect(panel.X + 16, panel.Y + TitleH + row * (RowH + RowGap), PanelW - 32, RowH) : default(UiRect);
            }
        }

        protected override void OnCursorMoved()
        {
            ScrollTo(Selected);
        }

        private void ScrollTo(int index)
        {
            EnsureRects();
            if (index < top) top = index;
            else if (index >= top + visible) top = index - visible + 1;
        }

        protected override void Activate(int index)
        {
            if (index < 0 || index >= entries.Count) return;
            UiAudio.Play(UiSfx.Confirm);
            var e = entries[index];
            Root.Push(new TutorialCardScreen(new TutorialPrompt { Kind = PromptKind.Card, TextKey = e.TextKey, KeyAction = e.KeyAction, Progress = -1f }, true));
        }

        public override void Draw()
        {
            var ev = Event.current;
            if (ev != null && ev.type == EventType.ScrollWheel && entries.Count > visible)
            {
                top = Mathf.Clamp(top + (ev.delta.y > 0 ? 1 : -1), 0, entries.Count - visible);
                ev.Use();
            }
            EnsureRects();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 24), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Divider(panel.X + 14, panel.Y + 38, panel.W - 28);
            if (entries.Count == 0)
                MenuDraw.Text(new UiRect(panel.X + 16, panel.Y + TitleH, panel.W - 32, RowH), emptyText, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            for (int i = top; i < entries.Count && i < top + visible; i++)
                MenuDraw.IconItem(rects[i], UiIcon.Book, names[i], i == Selected, true);
            // 위·아래에 더 있으면 작은 화살표로 알린다
            if (top > 0) MenuDraw.Text(new UiRect(panel.X + panel.W - 30, panel.Y + TitleH - 14, 16, 12), "▲", MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            if (top + visible < entries.Count) MenuDraw.Text(new UiRect(panel.X + panel.W - 30, panel.Bottom - 14, 16, 12), "▼", MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int total = MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }
    }
}
