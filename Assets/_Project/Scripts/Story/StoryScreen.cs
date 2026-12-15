// 역할: 이야기 장면 창. 짧은 글을 한 장씩 넘겨 보여 준다(새로 시작할 때의 도입, 전설의 라비와 친구가 된 뒤의 엔딩).
// 붙이는 곳: 없음 (메뉴 화면). TitleScreen이 도입을, StoryDirector가 엔딩을 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인 키·클릭 = 다음 장, 마지막 장에서 닫기. Esc = 남은 장을 건너뛰고 닫기.
// 글 높이는 CalcHeight로 재서 창 높이를 정한다(작업 규칙 2번: 길이가 바뀌는 글은 칸 높이를 고정하지 않는다).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class StoryScreen : MenuScreen
    {
        private const int PanelMaxW = 440, BodyPad = 20, TitleH = 34, ButtonGap = 12, FooterH = 34;

        private readonly List<string> pageKeys;
        private readonly string lastButtonKey;
        private int page;
        private string title, body, pageLabel, buttonText, keyConfirm, actConfirm, keyCancel, actSkip;
        private UiRect panel;
        private readonly UiRect[] rects = new UiRect[1];
        private int forW = -1, forH = -1, forPage = -1;
        private string forBody;
        private readonly GUIContent measure = new GUIContent();

        /// <param name="pageKeys">장마다 보일 글(번역표 키) 순서.</param>
        /// <param name="lastButtonKey">마지막 장 버튼 글 키(도입은 "시작하기", 엔딩은 "이어서 하기").</param>
        public StoryScreen(IList<string> pageKeys, string lastButtonKey)
        {
            this.pageKeys = new List<string>(pageKeys);
            this.lastButtonKey = lastButtonKey;
        }

        // 튜토리얼 설명 카드와 같은 이유로 멈춘다(읽는 동안 세계가 움직이지 않게).
        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return 1; } }

        public override void Refresh()
        {
            title = Loc.Get("story.title");
            body = Loc.Get(pageKeys[page]);
            pageLabel = (page + 1) + " / " + pageKeys.Count; // 장이 바뀔 때만 만든다(매 프레임 할당 피하기)
            buttonText = Loc.Get(page < pageKeys.Count - 1 ? "story.next" : lastButtonKey);
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actConfirm = Loc.Get("action.confirm");
            keyCancel = GameInput.KeyLabel(GameInput.Cancel);
            actSkip = Loc.Get("story.skip");
        }

        public override UiRect ItemRect(int index)
        {
            return rects[index];
        }

        /// <summary>창 크기. GUIStyle은 OnGUI 안에서만 쓸 수 있어 Draw에서 재고, 화면 크기·장·글이 바뀔 때만 다시 잰다.</summary>
        private void Ensure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (w == forW && h == forH && page == forPage && ReferenceEquals(body, forBody)) return;
            forW = w;
            forH = h;
            forPage = page;
            forBody = body;
            int pw = Mathf.Min(w - 24, PanelMaxW);
            int bodyW = pw - BodyPad * 2;
            var st = MenuDraw.Style(1, TextAnchor.UpperLeft);
            st.wordWrap = true;
            measure.text = body;
            int s = MenuDraw.Scale;
            int bodyH = Mathf.CeilToInt(st.CalcHeight(measure, bodyW * s) / s);
            st.wordWrap = false;
            int ph = TitleH + bodyH + ButtonGap + MenuLayout.RowHeight + 14;
            ph = Mathf.Min(ph, h - FooterH - 8);
            panel = new UiRect((w - pw) / 2, Mathf.Max(4, (h - FooterH - ph) / 2), pw, ph);
            rects[0] = new UiRect(panel.X + pw / 2 - 100, panel.Bottom - MenuLayout.RowHeight - 10, 200, MenuLayout.RowHeight);
        }

        protected override void Activate(int index)
        {
            UiAudio.Play(UiSfx.Confirm);
            if (page < pageKeys.Count - 1)
            {
                page++;
                Refresh();
                return;
            }
            Root.Pop(this);
        }

        // Esc: 남은 장을 건너뛰고 닫는다(다시 뜨지 않는다).
        protected override void Back()
        {
            UiAudio.Play(UiSfx.Back);
            Root.Pop(this);
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W - 12, 20), pageLabel, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.DimTextColor);
            MenuDraw.Wrapped(new UiRect(panel.X + BodyPad, panel.Y + TitleH, panel.W - BodyPad * 2, rects[0].Y - panel.Y - TitleH - ButtonGap), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], buttonText, Selected == 0, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            // KeyHint·KeyHintWidth는 뒤 칸 사이 여백까지 셈한다.
            int total = MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyCancel, actSkip);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyCancel, actSkip);
        }
    }
}
