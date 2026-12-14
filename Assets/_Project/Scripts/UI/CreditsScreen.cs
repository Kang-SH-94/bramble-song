// 역할: 만든 사람과 쓴 에셋의 출처·라이선스를 보여 주는 화면 (작업 규칙 5번: 출처 표기 조건을 지킨다. 글꼴 OFL 등).
// 붙이는 곳: 없음 (타이틀의 "만든 사람들"이 띄운다). 줄은 번역표 credits.line.1 ~ 부터 차례로 읽는다 (CREDITS.md와 같은 내용).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class CreditsScreen : MenuScreen
    {
        private const int MaxLines = 30;
        private readonly List<string> lines = new List<string>();
        private string title, maker, keyBack, actBack;

        public override bool DrawsOverPrevious { get { return true; } }
        public override int ItemCount { get { return 0; } }
        public override UiRect ItemRect(int index) { return new UiRect(); }
        protected override void Activate(int index) { }

        public override void Refresh()
        {
            title = Loc.Get("credits.title");
            maker = Loc.Get("credits.maker");
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actBack = Loc.Get("action.cancel");
            lines.Clear();
            // 번역표에 있는 줄만 (없는 번호에서 멈춘다). 새 에셋을 넣으면 CREDITS.md와 함께 여기 줄을 더한다.
            for (int i = 1; i <= MaxLines; i++)
            {
                string key = "credits.line." + i;
                if (!Loc.Table.Has(key)) break;
                lines.Add(Loc.Get(key));
            }
        }

        public override void Tick()
        {
            if (GameInput.Cancel.WasPressedThisFrame() || GameInput.Confirm.WasPressedThisFrame()) Back();
        }

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            int pw = Mathf.Min(w - 24, 640);
            int ph = Mathf.Min(h - 24, 90 + lines.Count * 34 + 30);
            var panel = new UiRect((w - pw) / 2, (h - ph) / 2, pw, ph);
            MenuDraw.Backdrop(new Color(0.03f, 0.05f, 0.04f, 0.85f));
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 22), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            // 게임을 만든 사람을 에셋 목록보다 먼저, 눈에 띄게 둔다.
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 36, panel.W, 22), maker, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.TextColor);
            int y = panel.Y + 68;
            for (int i = 0; i < lines.Count && y + 32 < panel.Bottom - 28; i++, y += 34)
                MenuDraw.Wrapped(new UiRect(panel.X + 16, y, panel.W - 32, 32), lines[i], i == 0 ? MenuDraw.TextColor : MenuDraw.DimTextColor);
            MenuDraw.KeyHint(panel.X + 16, panel.Bottom - 26, keyBack, actBack);
        }
    }
}
