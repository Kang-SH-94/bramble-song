// 역할: 공연 중 Esc로 여는 멈춤 메뉴. 이어 하기 / 처음부터 다시 / 노트 속도 / 소리 지연 보정 / 박자 맞춰 보기 / 옵션 / 나가기.
// 치다가 바로 손보고 싶은 두 가지(속도, 박자)는 옵션 안까지 들어가지 않게 첫 화면에 꺼내 둔다.
// 붙이는 곳: 없음 (BandConcert가 멈출 때 띄운다). 마을 공연·연습·공연 테스트·우두머리전 2단계·폭풍 공연이 모두 이 메뉴를 쓴다.
// 닫히기만 하면 공연이 스스로 박을 다시 세고 이어진다(BandConcert.Resume). 바꾼 옵션은 그때 적용된다.
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class BandPauseScreen : MenuScreen
    {
        private const int Continue = 0, Restart = 1, Speed = 2, Offset = 3, Tune = 4, Options = 5, Leave = 6, Count = 7;
        private const int PanelWidth = 300, RowHeight = 26;

        private readonly BandConcert concert;
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private readonly string[] labels = new string[Count];
        private readonly UiRect[] rects = new UiRect[Count];
        private string title, hint, speedText, offsetText, offsetNote, restartNote, leaveNote;
        private string keyNav, keyConfirm, keyBack, actNav, actConfirm;
        private UiRect panel;
        private int hintHeight;

        public BandPauseScreen(BandConcert concert) { this.concert = concert; }

        public override int ItemCount { get { return Count; } }

        public override UiRect ItemRect(int index)
        {
            Layout();
            return rects[index];
        }

        public override void OnClose() { concert.OnPauseMenuClosed(); }

        public override void Refresh()
        {
            title = Loc.Get("pause.title");
            hint = Loc.Format("band.pause.hint", BandCountIn.Beats);
            labels[Continue] = Loc.Get("band.pause.resume");
            labels[Restart] = Loc.Get("band.pause.restart");
            labels[Speed] = Loc.Get("band.guide.speed");
            labels[Offset] = Loc.Get("options.audio_offset");
            labels[Tune] = Loc.Get("options.audio_offset.test");
            labels[Options] = Loc.Get("menu.options");
            labels[Leave] = Loc.Get("band.pause.leave");
            speedText = concert.NoteSpeed + "%"; // 선택지가 많아 ◀▶ 대신 목록을 띄운다(▼ 표시)
            offsetText = "◀ " + AudioOffsetPick.ValueText() + " ▶"; // 박자 맞춰 보기를 다녀오면 Refresh가 다시 불린다
            offsetNote = Loc.Get("options.audio_offset.note");
            restartNote = Loc.Get("band.pause.restart_confirm");
            leaveNote = Loc.Get(concert.Practice || concert.BossMode ? "band.pause.leave_confirm" : "band.pause.leave_confirm_reward");
            keyNav = "↑↓ ←→";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("action.navigate");
            actConfirm = Loc.Get("action.confirm");
        }

        private void Layout()
        {
            const int gap = 8;
            if (Event.current != null) // 글 높이는 OnGUI 안에서만 잴 수 있다. 말마다 줄 수가 달라 칸을 글에 맞춘다
            {
                var st = MenuDraw.Style(1, TextAnchor.UpperLeft);
                st.wordWrap = true; // 스타일은 한 줄 글과 같이 쓴다: 켜고 재고 다시 끈다
                hintHeight = Mathf.CeilToInt(Hud.TextHeight(hint, st, (PanelWidth - 48) * MenuDraw.Scale) / MenuDraw.Scale);
                st.wordWrap = false;
            }
            int head = 54 + Mathf.Max(34, hintHeight);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            int panelH = head + Count * (RowHeight + 4) + gap * 2 + 12;
            panel = new UiRect((w - PanelWidth) / 2, (h - panelH) / 2, PanelWidth, panelH);
            int y = panel.Y + head;
            for (int i = 0; i < Count; i++)
            {
                if (i == Speed || i == Leave) y += gap;
                rects[i] = new UiRect(panel.X + 20, y, panel.W - 40, RowHeight);
                y += RowHeight + 4;
            }
        }

        public override void Tick()
        {
            int before = GameSettings.Data.AudioOffsetMs;
            AudioOffsetPick.TickMouseHold(); // 화살표를 마우스로 꾹 누르면 이어서 바뀐다
            if (before != GameSettings.Data.AudioOffsetMs) Refresh();
            base.Tick();
        }

        protected override void OnCursorMoved() { confirm.Cancel(); }

        protected override void Step(int index, int direction)
        {
            if (direction == 0) return;
            if (index == Offset)
            {
                if (!AudioOffsetPick.Step(direction)) { UiAudio.Play(UiSfx.Denied); return; }
                UiAudio.Play(UiSfx.Move);
                Refresh();
                return;
            }
            if (index == Speed) OpenSpeedList();
        }

        /// <summary>노트 속도 목록(무대 창·연습 탭과 같은 창). 적용을 누르면 바뀌고 이 메뉴로 돌아온다.</summary>
        private void OpenSpeedList()
        {
            UiAudio.Play(UiSfx.Confirm);
            Root.Push(ChoiceListScreen.ForNoteSpeed(concert.NoteSpeed, percent => { concert.SetNoteSpeed(percent); Refresh(); }));
        }

        protected override void OnMouseClick(int index, Vector2 logical)
        {
            if (index == Offset) Step(index, MenuDraw.ArrowClick(ValueRect(Offset), offsetText, TextAnchor.MiddleRight, logical.x));
            else Activate(index);
        }

        protected override void Activate(int index)
        {
            switch (index)
            {
                case Continue:
                    Back();
                    break;
                case Restart:
                    if (!Confirmed(index)) return;
                    Root.Pop(this);
                    concert.RestartFromMenu();
                    break;
                case Speed:
                    OpenSpeedList();
                    break;
                case Offset:
                    Step(index, 1);
                    break;
                case Tune:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new CalibrationScreen());
                    break;
                case Options:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(OptionsScreen.ForConcert());
                    break;
                case Leave:
                    if (!Confirmed(index)) return;
                    Root.Pop(this);
                    concert.LeaveFromMenu();
                    break;
            }
        }

        /// <summary>지금까지 친 것이 사라지는 일은 한 번 더 눌러야 한다.</summary>
        private bool Confirmed(int index)
        {
            bool yes = confirm.Press(index, Time.realtimeSinceStartupAsDouble);
            UiAudio.Play(yes ? UiSfx.Confirm : UiSfx.Arm);
            return yes;
        }

        private UiRect ValueRect(int index)
        {
            var r = rects[index];
            return new UiRect(r.X, r.Y, r.W - 10, r.H);
        }

        private static UiIcon IconOf(int index)
        {
            switch (index)
            {
                case Continue: return UiIcon.Play;
                case Restart: return UiIcon.New;
                case Speed: return UiIcon.Note;
                case Offset: return UiIcon.Sound;
                case Tune: return UiIcon.Ring;
                case Options: return UiIcon.Gear;
                default: return UiIcon.Door;
            }
        }

        public override void Draw()
        {
            Layout();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 26), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Divider(panel.X + 14, panel.Y + 38, panel.W - 28);
            MenuDraw.Wrapped(new UiRect(panel.X + 24, panel.Y + 44, panel.W - 48, hintHeight + 2), hint, MenuDraw.DimTextColor);
            for (int i = 0; i < Count; i++)
            {
                if (i == Speed || i == Leave) MenuDraw.Divider(rects[i].X + 8, rects[i].Y - 6, rects[i].W - 16);
                MenuDraw.IconItem(rects[i], IconOf(i), labels[i], i == Selected, true);
            }
            var speed = ValueRect(Speed);
            MenuDraw.Text(new UiRect(speed.X, speed.Y, speed.W - 16, speed.H), speedText, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.TextColor);
            MenuDraw.DownArrow(speed.Right - 6, speed.Y + speed.H / 2, MenuDraw.TextColor);
            MenuDraw.Text(ValueRect(Offset), offsetText, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.TextColor);
            double now = Time.realtimeSinceStartupAsDouble;
            if (confirm.IsArmed(Restart, now)) MenuDraw.SideNote(panel, rects[Restart], restartNote, MenuDraw.TextColor);
            else if (confirm.IsArmed(Leave, now)) MenuDraw.SideNote(panel, rects[Leave], leaveNote, MenuDraw.TextColor);
            else if (Selected == Offset) MenuDraw.SideNote(panel, rects[Offset], offsetNote, MenuDraw.TextColor); // 어느 쪽으로 옮길지는 값만 봐서는 모른다

            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            MenuDraw.KeyStrip(bar);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, labels[Continue]);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyBack, labels[Continue]);
        }
    }
}
