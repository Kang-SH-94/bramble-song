// 역할: 목동 레벨 창. 왼쪽에 지금 레벨·경험치·다음 레벨까지와 경험치 얻는 곳, 오른쪽에 레벨별로 열리는 것 표를 보여 준다.
// 붙이는 곳: 없음 (위 레벨 칸 ShepherdLevelHud를 누르면 UiRoot에 띄운다). 떠 있는 동안 게임이 멈춘다.
// 왜: 레벨이 서식지·악기를 여는 기준이라 무엇이 언제 열리는지 한눈에 볼 곳이 필요하다(사용자 요청, 승인된 시안 3-level-window).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong
{
    public sealed class ShepherdLevelScreen : MenuScreen
    {
        private const int PanelW = 660, PanelH = 420;
        private string title, closeText, expText, toNextText, levelText, sourcesTitle, tableTitle, nextText, keyBack, actBack;
        private readonly List<string> sourceNames = new List<string>(), sourceValues = new List<string>();
        private readonly List<string> rowLevels = new List<string>(), rowNames = new List<string>();
        private readonly List<int> rowLevelNums = new List<int>();
        private int level, inLevel, need;

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return 1; } }

        private UiRect Panel
        {
            get { return new UiRect((MenuDraw.LogicalWidth - PanelW) / 2, Mathf.Max(4, (MenuDraw.LogicalHeight - PanelH) / 2), PanelW, PanelH); }
        }

        public override UiRect ItemRect(int index)
        {
            var p = Panel;
            return new UiRect(p.X + p.W / 2 - 60, p.Bottom - 34, 120, MenuLayout.RowHeight);
        }

        public override void Refresh()
        {
            var save = GameRoot.Instance != null ? GameRoot.Instance.Save : null;
            int exp = save != null ? save.ShepherdExp : 0;
            level = ShepherdLevelRules.LevelOfExp(exp);
            ShepherdLevelRules.Progress(exp, out inLevel, out need);
            title = Loc.Get("level.window.title");
            closeText = Loc.Get("level.window.close");
            levelText = Loc.Format("level.window.level", level);
            expText = need > 0 ? Loc.Format("level.window.exp", inLevel, need) : Loc.Get("level.window.max");
            toNextText = need > 0 ? Loc.Format("level.window.to_next", need - inLevel) : "";
            sourcesTitle = Loc.Get("level.window.sources");
            tableTitle = Loc.Get("level.window.table");
            nextText = Loc.Get("level.window.next");
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actBack = Loc.Get("level.window.close");
            sourceNames.Clear(); sourceValues.Clear();
            Add("level.src.tame", Loc.Format("level.src.tame_value", ShepherdLevelRules.TameExpOfGrade(1), ShepherdLevelRules.TameExpOfGrade(ShepherdLevelRules.MaxGrade))); // 등급 표의 처음~끝(★1~★6)
            Add("level.src.first", Loc.Format("level.src.first_value", ShepherdLevelRules.FirstFriendMultiplier));
            Add("level.src.fierce", "+" + ShepherdLevelRules.FierceCalmExp);
            Add("level.src.concert", Loc.Format("level.src.concert_value", ShepherdLevelRules.ConcertExp));
            Add("level.src.request", "+" + ShepherdLevelRules.RequestExp);
            Add("level.src.stone", "+" + ShepherdLevelRules.StoneExp);
            // 표는 같은 레벨에 열리는 것을 한 줄로 묶는다 (Lv3 하프 만들기 · 샘가)
            rowLevels.Clear(); rowNames.Clear(); rowLevelNums.Clear();
            var t = ShepherdLevelRules.Table;
            for (int i = 0; i < t.Length; i++)
            {
                if (!ShepherdLevelRules.IsShown(t[i].Unlock)) continue;
                string name = ShepherdLevelHud.UnlockName(t[i].Unlock);
                int last = rowLevelNums.Count - 1;
                if (last >= 0 && rowLevelNums[last] == t[i].Level) { rowNames[last] += " · " + name; continue; }
                rowLevelNums.Add(t[i].Level);
                rowLevels.Add("Lv" + t[i].Level);
                rowNames.Add(name);
            }
        }

        private void Add(string key, string value)
        {
            sourceNames.Add(Loc.Get(key));
            sourceValues.Add(value);
        }

        protected override void Activate(int index)
        {
            UiAudio.Play(UiSfx.Back);
            Root.Pop(this);
        }

        public override void Draw()
        {
            float px = MenuDraw.Scale;
            var p = Panel;
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(p);
            MenuDraw.Text(new UiRect(p.X, p.Y + 10, p.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);

            // 왼쪽 위: 지금 레벨
            var left = new UiRect(p.X + 20, p.Y + 40, 290, 120);
            UiSkin.Section(MenuDraw.ToScreen(left), px, null, null);
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(left.X + 16, left.Y + 18, 24, 24)), UiIcon.Star, UiSkin.Accent);
            MenuDraw.Text(new UiRect(left.X + 50, left.Y + 12, 230, 34), levelText, MenuDraw.Style(2, TextAnchor.MiddleLeft), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(left.X + 16, left.Y + 50, 260, 18), expText, MenuDraw.TextColor);
            var bar = MenuDraw.ToScreen(new UiRect(left.X + 16, left.Y + 74, 258, 10));
            UiSkin.Fill(new Rect(bar.x - px, bar.y - px, bar.width + 2 * px, bar.height + 2 * px), UiSkin.Outline);
            UiSkin.Fill(bar, UiSkin.BarEmpty);
            float frac = need > 0 ? Mathf.Clamp01((float)inLevel / need) : 1f;
            UiSkin.Fill(new Rect(bar.x, bar.y, Mathf.Round(bar.width * frac), bar.height), UiSkin.AccentFill);
            MenuDraw.Text(new UiRect(left.X + 16, left.Y + 92, 260, 18), toNextText, MenuDraw.DimTextColor);

            // 왼쪽 아래: 경험치 얻는 곳
            var src = new UiRect(p.X + 20, p.Y + 172, 290, 196);
            UiSkin.Section(MenuDraw.ToScreen(src), px, null, null);
            MenuDraw.Text(new UiRect(src.X + 12, src.Y + 6, 266, 18), sourcesTitle, MenuDraw.AccentText);
            var right = MenuDraw.Style(1, TextAnchor.MiddleRight);
            for (int i = 0; i < sourceNames.Count; i++)
            {
                int yy = src.Y + 30 + i * 26;
                MenuDraw.Text(new UiRect(src.X + 14, yy, 180, 20), sourceNames[i], MenuDraw.TextColor);
                MenuDraw.Text(new UiRect(src.X + 190, yy, 88, 20), sourceValues[i], right, UiSkin.Good);
                if (i < sourceNames.Count - 1) MenuDraw.Fill(new UiRect(src.X + 10, yy + 22, 270, 1), UiSkin.Line);
            }

            // 오른쪽: 레벨별로 열리는 것
            var tab = new UiRect(p.X + 326, p.Y + 40, 314, 328);
            UiSkin.Section(MenuDraw.ToScreen(tab), px, null, null);
            MenuDraw.Text(new UiRect(tab.X + 12, tab.Y + 6, 290, 18), tableTitle, MenuDraw.AccentText);
            int nextRow = -1;
            for (int i = 0; i < rowLevelNums.Count; i++) if (rowLevelNums[i] > level) { nextRow = i; break; }
            int rowH = Mathf.Min(40, (tab.H - 34) / Mathf.Max(1, rowLevelNums.Count));
            for (int i = 0; i < rowLevelNums.Count; i++)
            {
                int yy = tab.Y + 30 + i * rowH;
                bool done = rowLevelNums[i] <= level, nxt = i == nextRow;
                if (nxt) UiSkin.SelectBar(MenuDraw.ToScreen(new UiRect(tab.X + 4, yy, tab.W - 8, rowH - 4)), px);
                Color col = done ? (Color)UiSkin.Good : nxt ? (Color)UiSkin.Accent : (Color)UiSkin.Dim;
                MenuDraw.Text(new UiRect(tab.X + 14, yy, 44, rowH - 4), rowLevels[i], MenuDraw.Style(1, TextAnchor.MiddleLeft), col);
                int nameW = tab.W - 62 - (nxt ? 70 : 30);
                MenuDraw.Text(new UiRect(tab.X + 60, yy, nameW, rowH - 4), rowNames[i], MenuDraw.Style(1, TextAnchor.MiddleLeft), done || nxt ? MenuDraw.TextColor : MenuDraw.DimTextColor);
                var icon = done ? UiIcon.Check : nxt ? UiIcon.Star : UiIcon.Lock;
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(tab.Right - 24, yy + (rowH - 4) / 2 - 4, 8, 8)), icon, col);
                if (nxt) MenuDraw.Text(new UiRect(tab.Right - 74, yy, 44, rowH - 4), nextText, right, MenuDraw.AccentText);
            }

            MenuDraw.Item(ItemRect(0), closeText, Selected == 0, true, TextAnchor.MiddleCenter);
            var barRect = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int x = barRect.X + (barRect.W - MenuDraw.KeyHintWidth(keyBack, actBack)) / 2;
            MenuDraw.KeyHint(x, barRect.Y, keyBack, actBack);
        }
    }
}
