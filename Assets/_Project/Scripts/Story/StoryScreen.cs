// 역할: 이야기 장면 창. 짧은 글을 한 장씩 넘겨 보여 준다(새로 시작할 때의 도입, 전설의 라비와 친구가 된 뒤의 엔딩).
// 붙이는 곳: 없음 (메뉴 화면). TitleScreen이 도입을, StoryDirector가 엔딩을 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인 키·클릭 = 다음 장, 마지막 장에서 닫기. Esc나 안내 칸을 꾹 누르기 = 남은 장을 건너뛰고 닫기.
// 글 높이는 CalcHeight로 재서 창 높이를 정한다(작업 규칙 2번: 길이가 바뀌는 글은 칸 높이를 고정하지 않는다).
// 본문은 번역표에서 문장마다 줄을 나눠 두고(\n), 그리는 공용 함수(TextWrap)가 낱말·금칙 규칙으로 더 나눈다.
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
        // 창 600: 줄바꿈이 너무 적고 빽빽하다는 소감으로 440에서 넓혔다. 본문 최소 높이는 다섯 줄(12px 글꼴 한 줄 16)이라
        // 글이 짧은 장도 창 크기가 들쭉날쭉하지 않다. 바꾸면 tools/fonts/check_text_widths.py의 story 줄도 고친다.
        private const int PanelMaxW = 600, BodyPad = 28, TitleH = 42, ButtonGap = 18, FooterH = 34, MinBodyH = 16 * 5;

        private readonly List<string> pageKeys;
        private readonly string lastButtonKey;
        private int page;
        private string title, body, pageLabel, buttonText, keyConfirm, actConfirm;
        private readonly SkipHoldKey skip = new SkipHoldKey();
        private UiRect panel;
        private readonly UiRect[] rects = new UiRect[1];
        private int forW = -1, forH = -1, forPage = -1;
        private string forBody;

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
            skip.Refresh();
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
            float s = MenuDraw.Scale;
            // 그릴 때(MenuDraw.Wrapped)와 같은 줄 나눔(TextWrap)으로 높이를 잰다.
            int bodyH = Mathf.Max(MinBodyH, Mathf.CeilToInt(Hud.TextHeight(body, st, bodyW * s) / s));
            st.wordWrap = false;
            int ph = TitleH + bodyH + ButtonGap + MenuLayout.RowHeight + 16;
            ph = Mathf.Min(ph, h - FooterH - 8);
            panel = new UiRect((w - pw) / 2, Mathf.Max(4, (h - FooterH - ph) / 2), pw, ph);
            rects[0] = new UiRect(panel.X + pw / 2 - 100, panel.Bottom - MenuLayout.RowHeight - 12, 200, MenuLayout.RowHeight);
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

        public override void Tick()
        {
            // 꾹 누르기가 다 차면 남은 장을 건너뛰고 닫는다(다시 뜨지 않는다).
            if (skip.Tick())
            {
                UiAudio.Play(UiSfx.Back);
                Root.Pop(this);
                return;
            }
            base.Tick();
        }

        // 한 번 누른 Esc로는 닫지 않는다(실수로 넘기지 않게, 꾹 눌러야 한다).
        protected override void Back() { }

        protected override bool OnMouseClickOutside(Vector2 logical) { return skip.Press(logical); }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 12, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 12, panel.W - 16, 20), pageLabel, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.DimTextColor);
            MenuDraw.Wrapped(new UiRect(panel.X + BodyPad, panel.Y + TitleH, panel.W - BodyPad * 2, rects[0].Y - panel.Y - TitleH - ButtonGap), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], buttonText, Selected == 0, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            // KeyHint·KeyHintWidth는 뒤 칸 사이 여백까지 셈한다.
            int total = MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + skip.Width;
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            skip.Draw(x, bar.Y);
        }
    }
}
