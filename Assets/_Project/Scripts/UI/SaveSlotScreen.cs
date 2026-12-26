// 역할: 저장 칸 고르기 화면. 두 가지로 쓴다.
//   불러오기(타이틀의 "이어하기"): 맨 위에 "자동 저장" 표시가 붙은 자동 칸, 그 아래 직접 저장 칸 1~5. 빈 칸은 고를 수 없다.
//   저장하기(일시정지 메뉴): 직접 저장 칸 1~5만. 이미 저장이 있는 칸은 한 번 더 눌러야 덮어쓴다.
// 붙이는 곳: 없음 (TitleScreen·PauseMenu가 UiRoot에 띄운다).
// 저장하면 창 위에 큰 알림(SaveNoticeRules)이 내려오고, 방금 저장한 칸에는 "방금 저장했어요" 표시가 창을 닫을 때까지 남는다.
//   왜: 아래 안내 줄 작은 글만 바뀌고 저장된 건지 알 수 없었다(사용자 지적).
// 칸 글은 열 때·저장한 뒤에만 Refresh()에서 만든다 (Draw에서 문자열을 만들지 않으려고, 작업 규칙 1번).
using System;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SaveSlotScreen : MenuScreen
    {
        public enum Mode { Load = 0, Save = 1 }

        // 칸 크기(논리 픽셀). 한 칸에 두 줄(이름·저장 시각 / 진행 요약)이 들어간다.
        private const int RowH = 40, RowGap = 4, AutoGap = 10, PanelMaxW = 520, TitleH = 36, NoteH = 22, FooterH = 26;
        private const int BadgePad = 6, NoticePad = 16, NoticeIcon = 24;

        private readonly Mode mode;
        /// <summary>놀이 중(일시정지 메뉴)에서 연 불러오기. 지금 진행이 사라지므로 한 번 더 눌러야 불러오고, 타이틀이 아니라 메뉴 멈춤으로 연다.</summary>
        private readonly bool inGame;
        private readonly int count;
        private readonly int firstSlot;
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private readonly GUIContent measure = new GUIContent();

        // 칸마다 미리 만든 글
        private readonly string[] names, summaries, times;
        private readonly bool[] filled, broken;
        private string title, overwriteText, doneText, failText, autoNote, justSavedText;
        private string keyNav, keyConfirm, keyBack, actNav, actConfirm, actBack;
        private int doneSlot = -1;
        private bool lastSaveFailed;
        /// <summary>알림을 띄운 때(realtimeSinceStartup). 음수면 띄울 알림 없음.</summary>
        private double noticeAt = -1;

        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;

        public SaveSlotScreen(Mode mode) : this(mode, false) { }

        /// <summary>inGame = 일시정지 메뉴에서 연 불러오기(사용자 테스트 12-20 "게임 중에 저장은 있는데 불러오기가 없어").</summary>
        public SaveSlotScreen(Mode mode, bool inGame)
        {
            this.mode = mode;
            this.inGame = inGame;
            // 불러오기는 자동 칸(0)부터 6칸, 저장하기는 직접 칸(1~5)만. 자동 칸은 손으로 저장하지 않는다.
            firstSlot = mode == Mode.Load ? SaveSlotRules.AutoSlot : 1;
            count = mode == Mode.Load ? SaveSlotRules.TotalCount : SaveSlotRules.ManualCount;
            names = new string[count];
            summaries = new string[count];
            times = new string[count];
            filled = new bool[count];
            broken = new bool[count];
        }

        /// <summary>타이틀 위에도, 일시정지 메뉴 위에도 그 화면을 흐리게 깔고 뜬다.</summary>
        public override bool DrawsOverPrevious { get { return true; } }
        public override PauseReason PausesFor { get { return mode == Mode.Load && !inGame ? PauseReason.Title : PauseReason.Menu; } }
        public override int ItemCount { get { return count; } }

        private int SlotOf(int index) { return firstSlot + index; }

        public override void OnOpen()
        {
            base.OnOpen();
            // 불러오기는 자동 칸이 있으면 그것부터(가장 최근 진행), 저장하기는 첫 빈 칸부터.
            int start = 0;
            if (mode == Mode.Save)
            {
                for (int i = 0; i < count; i++) if (!filled[i]) { start = i; break; }
            }
            Cursor.Set(start);
            Cursor.Clamp(count, Selectable);
        }

        public override void Refresh()
        {
            title = Loc.Get(mode == Mode.Load ? "save.title_load" : "save.title_save");
            overwriteText = Loc.Get(mode == Mode.Load ? "save.load_confirm" : "save.overwrite_confirm");
            failText = Loc.Get("save.failed");
            autoNote = Loc.Get("save.auto_note");
            justSavedText = Loc.Get("save.just_saved");
            doneText = doneSlot >= 0 ? Loc.Format("save.done", doneSlot) : null;
            keyNav = "↑↓";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("action.navigate");
            actConfirm = Loc.Get(mode == Mode.Load ? "save.action_load" : "save.action_save");
            actBack = Loc.Get("action.cancel");

            for (int i = 0; i < count; i++)
            {
                int slot = SlotOf(i);
                names[i] = slot == SaveSlotRules.AutoSlot ? Loc.Get("save.auto") : Loc.Format("save.slot", slot);
                var data = SaveService.Peek(slot);
                filled[i] = data != null;
                broken[i] = data == null && SaveService.Exists(slot);
                DateTime when;
                times[i] = filled[i] && SaveService.TryGetSavedTime(slot, out when) ? when.ToString("yyyy-MM-dd HH:mm") : "";
                if (filled[i]) summaries[i] = Loc.Format("save.summary", data.Day, data.Coins, data.Ranch.Count);
                else summaries[i] = Loc.Get(broken[i] ? "save.broken" : "save.empty");
            }
        }

        public override bool Selectable(int index)
        {
            // 불러오기는 내용이 있는 칸만. 저장하기는 어느 칸이든 (읽을 수 없는 칸도 덮어써서 고칠 수 있게).
            return mode == Mode.Save || filled[index];
        }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return rects[index];
        }

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == count && w == rectsForW && h == rectsForH) return;
            rectsForW = w;
            rectsForH = h;
            int extra = mode == Mode.Load ? AutoGap : 0;
            int pw = Mathf.Min(w - 24, PanelMaxW);
            int ph = TitleH + count * (RowH + RowGap) + extra + NoteH + FooterH;
            panel = new UiRect((w - pw) / 2, (h - ph) / 2, pw, ph);
            rects = new UiRect[count];
            int y = panel.Y + TitleH;
            for (int i = 0; i < count; i++)
            {
                rects[i] = new UiRect(panel.X + 10, y, panel.W - 20, RowH);
                y += RowH + RowGap;
                // 자동 칸은 직접 칸 5개와 섞여 보이지 않게 한 칸 띄운다.
                if (mode == Mode.Load && SlotOf(i) == SaveSlotRules.AutoSlot) y += AutoGap;
            }
        }

        protected override void OnCursorMoved()
        {
            confirm.Cancel();
        }

        protected override void Activate(int index)
        {
            int slot = SlotOf(index);
            if (mode == Mode.Load)
            {
                if (!filled[index]) { UiAudio.Play(UiSfx.Denied); return; }
                // 놀이 중에 불러오면 마지막 저장 뒤 진행이 사라지므로 한 번 더 눌러야 한다(되돌릴 수 없는 일).
                if (inGame && !confirm.Press(index, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); return; }
                UiAudio.Play(UiSfx.Confirm);
                // 타이틀과 이 화면을 모두 닫고 그 저장의 마을부터 이어 한다.
                Root.CloseAll();
                if (GameRoot.Instance != null) GameRoot.Instance.LoadSlot(slot);
                return;
            }

            // 이미 저장이 있으면 한 번 더 눌러야 덮어쓴다 (되돌릴 수 없는 일).
            if ((filled[index] || broken[index]) && !confirm.Press(index, Time.realtimeSinceStartupAsDouble))
            {
                UiAudio.Play(UiSfx.Arm);
                noticeAt = -1; // 앞 알림을 거둔다: 덮어쓰기를 묻는 동안 "저장했어요"가 보이면 벌써 된 줄 안다
                return;
            }
            bool ok = GameRoot.Instance != null && GameRoot.Instance.SaveToSlot(slot);
            UiAudio.Play(ok ? UiSfx.Saved : UiSfx.Denied);
            lastSaveFailed = !ok;
            doneSlot = ok ? slot : -1;
            noticeAt = Time.realtimeSinceStartupAsDouble; // 같은 칸에 또 저장해도 매번 처음부터 다시 뜬다
            Refresh(); // 칸 내용·저장 시각과 알림 글을 새로 만든다
        }

        public override void Draw()
        {
            EnsureRects();
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            MenuDraw.Backdrop(new Color(0.03f, 0.05f, 0.04f, 0.85f));
            MenuDraw.Panel(panel);
            // 제목: 저장 아이콘 + 본문보다 큰 글자, 아래 나눔 선
            var titleStyle = MenuDraw.Style(2, TextAnchor.MiddleLeft);
            int titleW = Mathf.CeilToInt(titleStyle.CalcSize(Hud.Content(title)).x / MenuDraw.Scale);
            int tx0 = panel.X + (panel.W - titleW - 22) / 2;
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(tx0, panel.Y + 10, 16, 16)), UiIcon.Disk, UiSkin.Accent);
            MenuDraw.Text(new UiRect(tx0 + 22, panel.Y + 6, titleW + 4, 24), title, titleStyle, MenuDraw.AccentText);
            MenuDraw.Divider(panel.X + 14, panel.Y + TitleH - 4, panel.W - 28);

            var nameStyle = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            var timeStyle = MenuDraw.Style(1, TextAnchor.MiddleRight);
            for (int i = 0; i < count; i++) DrawRow(i, nameStyle, timeStyle);

            // 아래 안내: 덮어쓰기 확인 > 저장 실패(다시 할 때까지 남긴다) > (불러오기) 자동 저장 설명. 저장 성공은 위 알림과 칸 표시로 알린다.
            var note = new UiRect(panel.X + 10, panel.Bottom - FooterH - NoteH, panel.W - 20, NoteH);
            var noteStyle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            if (confirm.IsArmed(Selected, Time.realtimeSinceStartupAsDouble)) MenuDraw.Text(note, overwriteText, noteStyle, MenuDraw.AccentText);
            else if (lastSaveFailed) MenuDraw.Text(note, failText, noteStyle, UiSkin.Warn);
            else if (mode == Mode.Load) MenuDraw.Text(note, autoNote, noteStyle, MenuDraw.DimTextColor);

            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = panel.X + (panel.W - total) / 2;
            int y = panel.Bottom - FooterH + 2;
            x = MenuDraw.KeyHint(x, y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, y, keyBack, actBack);
            DrawNotice(w);
        }

        /// <summary>저장 결과 알림: 서식지 알림과 같은 크림 판. 성공은 초록 테 + 체크, 실패는 주황 테 + 느낌표.</summary>
        private void DrawNotice(int screenW)
        {
            if (noticeAt < 0) return;
            double age = Time.realtimeSinceStartupAsDouble - noticeAt;
            if (!SaveNoticeRules.Visible(age)) return;
            string text = lastSaveFailed ? failText : doneText;
            if (text == null) return;
            var style = MenuDraw.Style(2, TextAnchor.MiddleLeft);
            int textW = Mathf.CeilToInt(style.CalcSize(Hud.Content(text)).x / MenuDraw.Scale) + 2;
            var r = SaveNoticeRules.Rect(panel, NoticePad * 2 + NoticeIcon + 10 + textW, screenW, age);
            UiSkin.NoticeBubble(MenuDraw.ToScreen(r), MenuDraw.Scale, lastSaveFailed ? UiSkin.NoticeWarnEdge : UiSkin.NoticeTrailEdge);
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(r.X + NoticePad, r.Y + (r.H - NoticeIcon) / 2, NoticeIcon, NoticeIcon)),
                lastSaveFailed ? UiIcon.Info : UiIcon.Check, lastSaveFailed ? UiSkin.Warn : UiSkin.Good);
            MenuDraw.Text(new UiRect(r.X + NoticePad + NoticeIcon + 10, r.Y + 6, textW, r.H - 12), text, style, UiSkin.NoticeText);
        }

        private void DrawRow(int i, GUIStyle nameStyle, GUIStyle timeStyle)
        {
            var r = rects[i];
            bool selected = i == Selected;
            bool enabled = Selectable(i);
            // 칸마다 어두운 칸 + 선, 고른 칸은 밝은 바탕과 금색 막대 (색만으로 구분되지 않게)
            var sr = MenuDraw.ToScreen(r);
            if (selected) UiSkin.SelectBar(sr, MenuDraw.Scale);
            else UiSkin.Section(sr, MenuDraw.Scale, null, null);
            bool auto = SlotOf(i) == SaveSlotRules.AutoSlot;
            UiSkin.Icon(MenuDraw.ToScreen(new UiRect(r.X + 10, r.Y + (r.H - 16) / 2, 16, 16)), auto ? UiIcon.Sun : UiIcon.Disk,
                !filled[i] ? MenuDraw.DimTextColor : selected ? (Color)UiSkin.Accent : (Color)UiSkin.Dim);

            var top = new UiRect(r.X + 34, r.Y + 2, r.W - 42, 18);
            var bottom = new UiRect(r.X + 34, r.Y + 20, r.W - 42, 18);
            if (SlotOf(i) == SaveSlotRules.AutoSlot)
            {
                // "자동 저장" 표시: 밝은 바탕에 짙은 글자 판으로 직접 저장 칸 이름과 한눈에 구분되게.
                measure.text = names[i]; // 매 프레임 새 GUIContent를 만들지 않게 하나를 다시 쓴다
                int bw = Mathf.CeilToInt(nameStyle.CalcSize(measure).x / MenuDraw.Scale) + BadgePad * 2;
                var badge = new UiRect(top.X, top.Y, bw, top.H);
                UiSkin.KeyFaceRect(MenuDraw.ToScreen(badge), MenuDraw.Scale, false);
                MenuDraw.Text(badge, names[i], MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.KeyCapText);
            }
            else
            {
                MenuDraw.Text(top, names[i], nameStyle, MenuDraw.TextColor);
            }
            if (times[i].Length > 0) MenuDraw.Text(top, times[i], timeStyle, MenuDraw.DimTextColor);
            MenuDraw.Text(bottom, summaries[i], nameStyle, filled[i] ? MenuDraw.TextColor : MenuDraw.DimTextColor);
            // 방금 저장한 칸: 알림이 사라진 뒤에도 어느 칸인지 알 수 있게 창을 닫을 때까지 남긴다.
            if (mode == Mode.Save && SlotOf(i) == doneSlot)
            {
                measure.text = justSavedText;
                int tw = Mathf.CeilToInt(nameStyle.CalcSize(measure).x / MenuDraw.Scale) + 1;
                MenuDraw.Text(new UiRect(bottom.Right - tw, bottom.Y, tw, bottom.H), justSavedText, timeStyle, UiSkin.Good);
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(bottom.Right - tw - 16, bottom.Y + 3, 12, 12)), UiIcon.Check, UiSkin.Good);
            }
        }
    }
}
