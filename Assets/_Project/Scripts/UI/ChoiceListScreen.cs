// 역할: 선택지가 여럿인 설정(해상도·화면 모드·언어·노트 속도 등)을 목록으로 펼쳐 바로 고르게 하는 공용 창.
//       줄을 누르면 고른 표시만 옮기고, "적용"(Enter)을 눌러야 값이 바뀐다. "취소"(Esc)는 아무것도 안 바꾼다.
// 붙이는 곳: 없음 (옵션·공연 테스트·마을 무대 창이 UiRoot에 띄운다).
// 왜: 화살표로 하나씩 넘기면 지나가는 값마다 바로 적용돼 창 크기가 계속 바뀌었다(12-26 사용자 지적).
using System;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    /// <summary>목록 창을 여는 쪽이 채우는 내용.</summary>
    public sealed class ChoiceListSetup
    {
        public string Title;
        public string[] Labels;
        /// <summary>지금 쓰는 값의 번호. 없으면 -1.</summary>
        public int Current;
        /// <summary>적용을 눌렀고 지금 값과 다를 때만 부른다. 창을 닫은 뒤에 부른다.</summary>
        public Action<int> Apply;
        /// <summary>목록 아래 설명(두 줄까지). 없으면 자리도 없다.</summary>
        public string Note;
        /// <summary>줄마다 다른 언어 글꼴로 그릴 때(언어 고르기). 없으면 지금 언어.</summary>
        public Language[] LabelLanguages;
    }

    public sealed class ChoiceListScreen : MenuScreen
    {
        private readonly ChoiceListSetup setup;
        private ChoiceListLayout layout;
        private int layoutW, layoutH, top;
        private bool draggingBar;
        private string applyLabel, cancelLabel, nowLabel, actMove, actApply, keyApply, keyCancel;

        public ChoiceListScreen(ChoiceListSetup setup)
        {
            this.setup = setup;
            Cursor.Set(Mathf.Max(0, setup.Current));
            Measure();
            // 처음에는 지금 값이 목록 가운데쯤 보이게
            top = layout.ClampTop(Selected - layout.Rows / 2);
        }

        /// <summary>노트 속도 목록(공연 테스트·무대 창·연습 탭이 같이 쓴다).</summary>
        public static ChoiceListScreen ForNoteSpeed(int current, Action<int> apply)
        {
            var steps = BandNoteSpeed.Steps;
            var labels = new string[steps.Length];
            for (int i = 0; i < steps.Length; i++) labels[i] = steps[i] + "%";
            return new ChoiceListScreen(new ChoiceListSetup
            {
                Title = Loc.Get("band.guide.speed"), Labels = labels, Current = Array.IndexOf(steps, BandNoteSpeed.Clamp(current)), Apply = i => apply(steps[i]),
            });
        }

        public override bool DrawsOverPrevious { get { return true; } }
        // 아래 깔린 화면의 멈춤 상태를 그대로 둔다: 무대 창에서 미리 듣는 노래가 목록을 여는 동안 끊기지 않게
        public override PauseReason PausesFor { get { return PauseReason.None; } }
        public override int ItemCount { get { return setup.Labels.Length; } }
        public override UiRect ItemRect(int index) { return layout.Row(index, top); }
        protected override bool HoverSelects { get { return false; } } // 적용 단추로 가는 마우스가 고른 줄을 바꾸지 않게

        public override void Refresh()
        {
            applyLabel = Loc.Get("options.audio_offset.apply");
            cancelLabel = Loc.Get("options.pick.cancel");
            nowLabel = Loc.Get("options.pick.now");
            actMove = Loc.Get("action.navigate");
            actApply = applyLabel;
            keyApply = GameInput.KeyLabel(GameInput.Confirm);
            keyCancel = GameInput.KeyLabel(GameInput.Cancel);
        }

        private void Measure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout != null && w == layoutW && h == layoutH) return;
            layoutW = w;
            layoutH = h;
            layout = ChoiceListLayout.For(w, h, setup.Labels.Length, !string.IsNullOrEmpty(setup.Note));
            top = layout.ClampTop(top);
        }

        protected override void OnCursorMoved() { top = layout.TopShowing(Selected, top); }

        /// <summary>Enter: 고른 값을 적용하고 닫는다.</summary>
        protected override void Activate(int index)
        {
            Root.Pop(this); // 먼저 닫는다: 적용하면서 언어·창 크기가 바뀌어도 이 창은 이미 없다
            if (index == setup.Current) { UiAudio.Play(UiSfx.Back); return; }
            setup.Apply(index); // 바뀌는 소리는 값을 바꾸는 쪽이 낸다
        }

        // ---------- 마우스 ----------

        public override void HandleMouse(Event e)
        {
            Measure();
            if (e.type == EventType.ScrollWheel)
            {
                top = layout.ClampTop(top + (e.delta.y > 0 ? 1 : -1));
                e.Use();
                return;
            }
            if (e.type == EventType.MouseDown) draggingBar = false; // 끄는 중에 다른 창으로 가면 뗀 것을 못 받는다
            if (draggingBar)
            {
                if (e.rawType == EventType.MouseUp) draggingBar = false;
                else if (e.type == EventType.MouseDrag) { top = layout.TopAt(MenuDraw.ToLogical(e.mousePosition).y); e.Use(); }
                return;
            }
            base.HandleMouse(e);
        }

        protected override void OnMouseClick(int index, Vector2 logical) { UiAudio.Play(UiSfx.Move); } // 고른 표시만 옮긴다(커서는 MenuScreen이 옮김)

        protected override bool OnMouseClickOutside(Vector2 logical)
        {
            if (layout.Apply.Contains(logical.x, logical.y)) Activate(Selected);
            else if (layout.Cancel.Contains(logical.x, logical.y)) Back();
            else if (layout.Bar.Contains(logical.x, logical.y)) { draggingBar = true; top = layout.TopAt(logical.y); }
            return true; // 아래 깔린 창(마을 무대 창)이 같은 누름을 받지 않게
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            Measure();
            float s = MenuDraw.Scale;
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(layout.Panel);
            MenuDraw.Text(layout.Title, setup.Title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            var mouse = MenuDraw.ToLogical(Event.current.mousePosition);
            for (int i = top; i < top + layout.Rows && i < setup.Labels.Length; i++)
            {
                var r = layout.Row(i, top);
                bool on = i == Selected;
                if (on) UiSkin.SelectBar(MenuDraw.ToScreen(r), s);
                else
                {
                    MenuDraw.Fill(r, r.Contains(mouse.x, mouse.y) ? UiSkin.SectionFill : MenuDraw.HoverColor);
                    MenuDraw.Fill(new UiRect(r.X, r.Bottom - 1, r.W, 1), UiSkin.Line);
                }
                var style = setup.LabelLanguages != null ? MenuDraw.StyleIn(setup.LabelLanguages[i], 1, TextAnchor.MiddleLeft) : MenuDraw.Style(1, TextAnchor.MiddleLeft);
                bool now = i == setup.Current;
                MenuDraw.Text(new UiRect(r.X + 14, r.Y, r.W - (now ? 84 : 24), r.H), setup.Labels[i], style, MenuDraw.TextColor);
                if (now) MenuDraw.Text(new UiRect(r.Right - 68, r.Y, 58, r.H), nowLabel, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.AccentText);
            }
            if (layout.Bar.W > 0)
            {
                MenuDraw.Fill(layout.Bar, UiSkin.BarEmpty);
                MenuDraw.Fill(layout.Thumb(top), UiSkin.WoodLight);
            }
            if (layout.Note.H > 0) MenuDraw.Wrapped(layout.Note, setup.Note, MenuDraw.DimTextColor);
            GladeGui.Chip(layout.Cancel, cancelLabel, false);
            GladeGui.Go(layout.Apply, applyLabel, false);

            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            MenuDraw.KeyStrip(bar); // 아래 깔린 화면의 키 안내가 사이로 비쳐 보이지 않게 덮는다
            int x = (MenuDraw.LogicalWidth - GladeGui.KeyWidth("↑↓", actMove) - GladeGui.KeyWidth(keyApply, actApply) - GladeGui.KeyWidth(keyCancel, cancelLabel)) / 2;
            x = GladeGui.Key(x, bar.Y, "↑↓", actMove);
            x = GladeGui.Key(x, bar.Y, keyApply, actApply);
            GladeGui.Key(x, bar.Y, keyCancel, cancelLabel);
        }
    }
}
