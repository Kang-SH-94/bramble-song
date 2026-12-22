// 역할: 많은 것 가운데 하나를 빨리 찾는 창의 공통 틀(찾기 칸, 묶음 탭, 순서 단추, 그림 카드 목록, 오른쪽 자세히 칸).
// 붙이는 곳: 없음 (UiRoot가 띄운다). 곡 고르기(SongPickerScreen)·라비 고르기(LabiPickerScreen)·노래 테스트(SongTestScreen)가 물려받는다.
// 시안: /mnt/project-files/mockups/song-finder/
// 왜 다른 메뉴처럼 GameInput의 옮기기·취소를 쓰지 않나: 여기서는 글자를 그냥 치면 바로 찾는다. W·A·S·D, Q·E, Space, Backspace도 글자라서
//     화살표·Tab·Enter·Esc만 직접 읽는다.
// 누르는 자리는 그릴 때 적어 둔 표(zones)로 찾는다: 그린 칸과 눌리는 칸이 어긋날 수 없다.
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrambleSong.UI
{
    public abstract class FinderScreen : MenuScreen
    {
        private const int FootButtonW = 260; // 네 언어의 "안 열린 곡" 단추 글이 들어가는 너비
        private const int MaxQuery = 20;       // 찾기 칸 너비에 들어가는 글자 수
        private const float RepeatDelay = 0.35f, RepeatEvery = 0.09f; // 다른 메뉴(MenuScreen)와 같은 빠르기

        // 눌리는 자리 종류. 물려받은 화면은 ZoneCustom부터 쓴다.
        private const int ZoneCard = 1, ZoneTab = 2, ZoneOrder = 3, ZoneClear = 4, ZoneFoot = 5, ZoneBack = 6;
        protected const int ZoneCustom = 10;

        private struct Zone { public UiRect Rect; public int Kind, Index; }

        private readonly List<Zone> zones = new List<Zone>();
        protected FinderLayout Layout;
        /// <summary>고른 카드 번호. 보일 것이 없으면 -1.</summary>
        protected int Picked = -1;
        protected int TabIndex, OrderIndex;
        /// <summary>찾는 글(지금 조합 중인 한글 글자까지).</summary>
        protected string Query = "";
        private string typed = "";
        private int topRow;
        private int heldX, heldY;
        private float repeatTimer;
        private bool typing;
        private string keyMove, actMove, actTab, actPick, actBack, clearLabel;
        private readonly GUIContent measure = new GUIContent();

        protected string Title, Hint, PickLabel, EmptyText;
        protected string[] TabLabels = new string[0];
        protected string OrderLabel, FootLabel;

        public override int ItemCount { get { return 0; } } // 칸 옮기기를 여기서 직접 한다
        public override UiRect ItemRect(int index) { return new UiRect(); }
        protected override void Activate(int index) { }

        // ---------- 물려받은 화면이 채우는 것 ----------

        protected abstract int Count { get; }
        protected abstract int Columns { get; }
        protected abstract int CardHeight { get; }
        protected virtual int TopHeight { get { return 0; } }
        protected virtual bool HasFoot { get { return false; } }
        protected abstract int OrderCount { get; }
        /// <summary>찾는 글·묶음·순서가 바뀌었다: 목록을 다시 담는다.</summary>
        protected abstract void Refilter();
        /// <summary>고른 카드가 바뀌었다: 오른쪽 칸 글을 다시 만든다.</summary>
        protected abstract void OnPickedChanged();
        protected abstract void DrawCard(UiRect r, int index, bool picked);
        protected abstract void DrawSide(UiRect r);
        protected virtual void DrawTop(UiRect r) { }
        /// <summary>목록 아래 줄에서 단추 오른쪽 남는 자리.</summary>
        protected virtual void DrawFootSide(UiRect r) { }
        /// <summary>Enter, 카드 두 번 누르기, 정하기 단추.</summary>
        protected abstract void Confirm();
        protected virtual void OnZone(int kind, int index) { }
        protected virtual void OnFoot() { }
        /// <summary>아래 안내 줄에서 Tab이 하는 일(번역 키).</summary>
        protected virtual string TabKeyText { get { return "find.key.tab"; } }
        /// <summary>true면 목록이 쉬는 중(노래 테스트가 연주하는 동안 등).</summary>
        protected virtual bool Resting { get { return false; } }

        // ---------- 열고 닫기 ----------

        public override void OnOpen()
        {
            SetTyping(true);
            base.OnOpen();
        }

        public override void OnClose() { SetTyping(false); }

        /// <summary>한글·일본어·중국어 입력기를 켠다. 글 칸이 아닌 곳에서 켜 두면 놀이 키가 글자로 조합되니 닫을 때 꼭 되돌린다.</summary>
        protected void SetTyping(bool on)
        {
            typing = on;
            Input.imeCompositionMode = on ? IMECompositionMode.On : IMECompositionMode.Auto;
        }

        public override void Refresh()
        {
            keyMove = "↑↓←→";
            actMove = Loc.Get("find.key.move");
            actTab = Loc.Get(TabKeyText);
            actPick = Loc.Get("find.key.pick");
            actBack = Loc.Get("action.cancel");
            clearLabel = Loc.Get("find.clear");
            Reload();
        }

        /// <summary>목록을 다시 담고, 고른 칸이 목록 안에 있게 맞춘다.</summary>
        protected void Reload()
        {
            Refilter();
            if (Picked >= Count) Picked = Count - 1;
            if (Picked < 0 && Count > 0) Picked = 0;
            Measure();
            topRow = Layout.TopRowFor(topRow, Picked, Count);
            OnPickedChanged();
        }

        private void Measure()
        {
            Layout = FinderLayout.For(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight, Columns, CardHeight, TopHeight, HasFoot);
        }

        protected void Pick(int index)
        {
            if (index == Picked || index < 0 || index >= Count) return;
            Picked = index;
            topRow = Layout.TopRowFor(topRow, Picked, Count);
            UiAudio.Play(UiSfx.Move);
            OnPickedChanged();
        }

        protected void SetTab(int index)
        {
            int n = TabLabels.Length;
            if (n == 0) return;
            TabIndex = (index % n + n) % n;
            Picked = 0;
            topRow = 0;
            UiAudio.Play(UiSfx.Move);
            Reload();
        }

        // ---------- 키 ----------

        public override void Tick()
        {
            if (Resting) return;
            var k = Keyboard.current;
            if (k == null) return;
            bool composing = !string.IsNullOrEmpty(Input.compositionString);
            ReadText();
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (composing) return; // 이 Esc는 입력기가 조합을 지우는 데 썼다
                if (typed.Length > 0) { typed = ""; ReadText(); UiAudio.Play(UiSfx.Back); }
                else Back();
                return;
            }
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) { Confirm(); return; }
            if (k.tabKey.wasPressedThisFrame) { OnTabKey(k.leftShiftKey.isPressed || k.rightShiftKey.isPressed ? -1 : 1); return; }
            int dx = k.rightArrowKey.isPressed ? 1 : k.leftArrowKey.isPressed ? -1 : 0;
            int dy = k.downArrowKey.isPressed ? 1 : k.upArrowKey.isPressed ? -1 : 0;
            if (dx != heldX || dy != heldY)
            {
                heldX = dx;
                heldY = dy;
                repeatTimer = RepeatDelay;
            }
            else
            {
                if (dx == 0 && dy == 0) return;
                repeatTimer -= Time.unscaledDeltaTime;
                if (repeatTimer > 0) return;
                repeatTimer = RepeatEvery;
            }
            if (dx != 0 || dy != 0) Pick(FinderLayout.Move(Picked, dx, dy, Layout.Columns, Count));
        }

        protected virtual void OnTabKey(int direction) { SetTab(TabIndex + direction); }

        private void ReadText()
        {
            string input = Input.inputString;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '\b') { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); }
                else if (!char.IsControl(c) && typed.Length < MaxQuery && !(c == ' ' && typed.Length == 0)) typed += c;
            }
            string composing = Input.compositionString;
            // 조합 중인 글자도 바로 찾는다: 한글은 다음 글자를 칠 때까지 마지막 글자가 조합 중으로 남는다.
            string now = string.IsNullOrEmpty(composing) ? typed : typed + composing;
            if (now == Query) return;
            Query = now;
            Picked = 0;
            topRow = 0;
            Reload();
        }

        // ---------- 마우스 ----------

        public override void HandleMouse(Event e)
        {
            if (Resting) { base.HandleMouse(e); return; }
            if (e.type == EventType.ScrollWheel)
            {
                topRow = Layout.ClampTop(topRow + (e.delta.y > 0 ? 1 : -1), Count);
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown) return;
            var p = MenuDraw.ToLogical(e.mousePosition);
            int clicks = e.clickCount;
            bool left = e.button == 0;
            e.Use(); // 아래 깔린 창(무대 창)이 같이 눌리지 않게
            if (!left) return;
            for (int i = zones.Count - 1; i >= 0; i--) // 나중에 그린 것이 위에 있다(카드 위 하트)
            {
                if (!zones[i].Rect.Contains(p.x, p.y)) continue;
                Click(zones[i].Kind, zones[i].Index, clicks);
                return;
            }
        }

        private void Click(int kind, int index, int clicks)
        {
            switch (kind)
            {
                case ZoneCard:
                    if (index == Picked && clicks >= 2) Confirm(); else Pick(index);
                    break;
                case ZoneTab: SetTab(index); break;
                case ZoneOrder:
                    OrderIndex = (OrderIndex + 1) % OrderCount;
                    UiAudio.Play(UiSfx.Move);
                    Picked = 0;
                    topRow = 0;
                    Reload();
                    break;
                case ZoneClear: typed = ""; ReadText(); UiAudio.Play(UiSfx.Back); break;
                case ZoneFoot: OnFoot(); break;
                case ZoneBack: Back(); break;
                default: OnZone(kind, index); break;
            }
        }

        /// <summary>눌리는 자리를 적는다. 그리는 동안에만 부른다.</summary>
        protected void AddZone(UiRect r, int kind, int index = 0) { zones.Add(new Zone { Rect = r, Kind = kind, Index = index }); }

        /// <summary>역할 단추(나무색·금빛·잠김) + 눌리는 자리.</summary>
        protected void ZoneButton(UiRect r, string label, StageGui.Look look, int kind, int index = 0)
        {
            StageGui.Button(MenuDraw.ToScreen(r), label, look);
            if (look != StageGui.Look.Locked) AddZone(r, kind, index);
        }

        /// <summary>창에 하나뿐인 주홍 실행 단추(Enter와 같다).</summary>
        protected void GoButton(UiRect r, string label, bool enabled, int kind, int index = 0)
        {
            StageGui.Go(MenuDraw.ToScreen(r), label, enabled);
            if (enabled) AddZone(r, kind, index);
        }

        // ---------- 그리기 ----------

        public override void Draw() { DrawFinder(); }

        protected void DrawFinder()
        {
            zones.Clear();
            Measure(); // 창 크기가 바뀌어도 바로 맞는다(값 계산뿐이라 가볍다)
            topRow = Layout.ClampTop(topRow, Count);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(Layout.Panel);
            MenuDraw.Text(Layout.Title, Title, MenuDraw.Style(2, TextAnchor.MiddleLeft), UiSkin.Accent);
            DrawSearch();
            if (Layout.Top.H > 0) DrawTop(Layout.Top);
            DrawTabs();
            ZoneButton(Layout.Order, OrderLabel, StageGui.Look.Normal, ZoneOrder);
            DrawGrid();
            if (HasFoot)
            {
                var f = Layout.Foot;
                if (FootLabel != null) ZoneButton(new UiRect(f.X, f.Y, FootButtonW, f.H), FootLabel, StageGui.Look.Normal, ZoneFoot);
                DrawFootSide(new UiRect(f.X + FootButtonW + 8, f.Y + 2, f.W - FootButtonW - 8, 18));
            }
            DrawSide(Layout.Side);
            DrawKeys(w, h);
        }

        private void DrawSearch()
        {
            var r = Layout.Search;
            var sr = MenuDraw.ToScreen(r);
            UiSkin.ThinFrame(sr, MenuDraw.Scale, UiSkin.NoteFill);
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(r.X + 5, r.Y + 5, 12, 12)), UiIcon.Eye, UiSkin.Accent);
            var text = new UiRect(r.X + 22, r.Y, r.W - 46, r.H);
            var style = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            if (Query.Length == 0) MenuDraw.Text(text, Hint, style, UiSkin.Dim);
            else
            {
                MenuDraw.Text(text, Query, style, UiSkin.Text);
                var x = new UiRect(r.Right - 22, r.Y + 1, 20, r.H - 2);
                MenuDraw.Text(x, "×", MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Text);
                AddZone(x, ZoneClear);
            }
            // 글 끝 표시 막대. 깜빡이지 않는다(작업 규칙 10번).
            float caret = Query.Length == 0 ? 0 : TextWidth(Query);
            MenuDraw.Fill(new UiRect(text.X + (int)caret + (Query.Length == 0 ? -2 : 1), r.Y + 4, 1, r.H - 8), UiSkin.Accent);
            // 일본어·중국어 입력기의 후보 창이 찾기 칸 아래에 뜨게 한다.
            if (typing) Input.compositionCursorPos = new Vector2(sr.x + (22 + caret) * MenuDraw.Scale, sr.yMax);
        }

        private void DrawTabs()
        {
            int x = Layout.Tabs.X;
            for (int i = 0; i < TabLabels.Length; i++)
            {
                int tw = TextWidth(TabLabels[i]) + 30; // 나무 단추 양 끝의 못 자리만큼 비운다
                ZoneButton(new UiRect(x, Layout.Tabs.Y, tw, Layout.Tabs.H), TabLabels[i], i == TabIndex ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneTab, i);
                x += tw + 4;
            }
        }

        private void DrawGrid()
        {
            if (Count == 0)
            {
                MenuDraw.Text(new UiRect(Layout.Grid.X, Layout.Grid.Y + Layout.Grid.H / 3, Layout.Grid.W, 20), EmptyText, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Dim);
                return;
            }
            int first = topRow * Layout.Columns, slots = Layout.Rows * Layout.Columns;
            for (int s = 0; s < slots && first + s < Count; s++)
            {
                var r = Layout.Card(s);
                AddZone(r, ZoneCard, first + s); // 카드 위 하트가 먼저 눌리게 카드 자리를 먼저 적는다
                DrawCard(r, first + s, first + s == Picked);
            }
            int rows = (Count + Layout.Columns - 1) / Layout.Columns;
            if (rows <= Layout.Rows) return;
            // 굴림 막대: 지금 어디쯤인지 보여 준다(휠·화살표로 굴린다).
            var t = Layout.Scroll;
            MenuDraw.Fill(t, UiSkin.BarEmpty);
            int len = Mathf.Max(16, t.H * Layout.Rows / rows);
            MenuDraw.Fill(new UiRect(t.X, t.Y + (t.H - len) * topRow / (rows - Layout.Rows), t.W, len), UiSkin.WoodLight);
        }

        private void DrawKeys(int w, int h)
        {
            var bar = MenuLayout.BottomBar(w, h);
            MenuDraw.KeyStrip(bar);
            int total = MenuDraw.KeyHintWidth(keyMove, actMove) + MenuDraw.KeyHintWidth("Tab", actTab) + MenuDraw.KeyHintWidth("Enter", actPick)
                + MenuDraw.KeyHintWidth("Esc", Query.Length > 0 ? clearLabel : actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyMove, actMove);
            x = MenuDraw.KeyHint(x, bar.Y, "Tab", actTab);
            x = MenuDraw.KeyHint(x, bar.Y, "Enter", actPick);
            int end = MenuDraw.KeyHint(x, bar.Y, "Esc", Query.Length > 0 ? clearLabel : actBack);
            AddZone(new UiRect(x, bar.Y, end - x, bar.H), Query.Length > 0 ? ZoneClear : ZoneBack);
        }

        // ---------- 같이 쓰는 그리기 ----------

        protected int TextWidth(string text, int step = 1)
        {
            measure.text = text;
            return Mathf.CeilToInt(MenuDraw.Style(step, TextAnchor.MiddleLeft).CalcSize(measure).x / MenuDraw.Scale);
        }

        /// <summary>카드 바탕. 고른 카드는 금빛 테 두 칸.</summary>
        protected static void CardFrame(UiRect r, bool picked)
        {
            if (picked) MenuDraw.Fill(new UiRect(r.X - 2, r.Y - 2, r.W + 4, r.H + 4), UiSkin.Accent);
            StageGui.Card(MenuDraw.ToScreen(r), picked ? UiSkin.Selected : UiSkin.NoteFill, picked ? UiSkin.Outline : UiSkin.Line);
        }

        /// <summary>큰 제목 한 줄. 칸보다 길면 작은 글씨로 그린다(잘리지 않게).</summary>
        protected void Heading(UiRect r, string text)
        {
            MenuDraw.Text(r, text, MenuDraw.Style(TextWidth(text, 2) <= r.W ? 2 : 1, TextAnchor.MiddleCenter), UiSkin.Accent);
        }

        protected static void Line(UiRect r, string text, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (!string.IsNullOrEmpty(text)) MenuDraw.Text(r, text, MenuDraw.Style(1, anchor), color);
        }

        /// <summary>하트 단추. 켜졌으면 붉은 하트, 아니면 흐린 하트. 모양만으로도 구분되게 켜지면 바탕 칸도 채운다.</summary>
        protected void HeartButton(UiRect r, bool on, int kind, int index)
        {
            MenuDraw.Fill(r, on ? UiSkin.RoleGoLo : UiSkin.NoteFill);
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(r.X + (r.W - 8) / 2, r.Y + (r.H - 8) / 2, 8, 8)), UiIcon.Heart, on ? UiSkin.RoleGoHi : UiSkin.RoleLockText);
            AddZone(r, kind, index);
        }
    }
}
