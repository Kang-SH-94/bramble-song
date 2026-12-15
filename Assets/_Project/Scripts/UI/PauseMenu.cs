// 역할: 놀이 중 Esc로 여는 일시정지 메뉴. 계속하기 / 저장하기(칸 고르기) / 옵션 / 타이틀로 / 끝내기.
// 붙이는 곳: 없음 (UiRoot가 Esc를 보고 띄운다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class PauseMenu : MenuScreen
    {
        private const int Resume = 0, SaveGame = 1, Options = 2, ToTitle = 3, Quit = 4, Count = 5;

        private readonly string[] labels = new string[Count];
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private string title, leaveText;
        private string keyNav, keyConfirm, keyBack, actNav, actConfirm, actBack;
        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;

        public override int ItemCount { get { return Count; } }

        public override void Refresh()
        {
            title = Loc.Get("pause.title");
            labels[Resume] = Loc.Get("pause.resume");
            labels[SaveGame] = Loc.Get("save.menu");
            labels[Options] = Loc.Get("menu.options");
            labels[ToTitle] = Loc.Get("pause.to_title");
            labels[Quit] = Loc.Get("menu.quit");
            leaveText = Loc.Get("pause.to_title_confirm");
            keyNav = "↑↓";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("action.navigate");
            actConfirm = Loc.Get("action.confirm");
            actBack = Loc.Get("pause.resume");
        }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return rects[index];
        }

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == Count && w == rectsForW && h == rectsForH) return;
            rectsForW = w;
            rectsForH = h;
            int panelH = 40 + Count * (MenuLayout.RowHeight + 4) + 26;
            panel = new UiRect(w / 2 - 130, h / 2 - panelH / 2, 260, panelH);
            rects = MenuLayout.VerticalList(w, h, Count, 220, panel.Y + 36);
        }

        protected override void OnCursorMoved()
        {
            confirm.Cancel();
        }

        protected override void Activate(int index)
        {
            switch (index)
            {
                case Resume:
                    UiAudio.Play(UiSfx.Back);
                    Root.Pop(this);
                    break;
                case SaveGame:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new SaveSlotScreen(SaveSlotScreen.Mode.Save));
                    break;
                case Options:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new OptionsScreen());
                    break;
                case ToTitle:
                case Quit:
                    // 마지막 저장 뒤의 진행은 사라지므로 한 번 더 눌러야 나간다.
                    if (!confirm.Press(index, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); return; }
                    UiAudio.Play(UiSfx.Confirm);
                    if (index == Quit)
                    {
                        Application.Quit();
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#endif
                        return;
                    }
                    Root.CloseAll();
                    // 저장에서 다시 불러와 그날 아침 상태로 돌린다 (타이틀에서 "이어하기"를 누르면 그대로 이어진다).
                    if (GameRoot.Instance != null) GameRoot.Instance.ReloadFromSave();
                    Root.Push(new TitleScreen());
                    break;
            }
        }

        public override void Draw()
        {
            EnsureRects();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 22), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            for (int i = 0; i < Count; i++) MenuDraw.Item(rects[i], labels[i], i == Selected, true, TextAnchor.MiddleCenter);
            double now = Time.realtimeSinceStartupAsDouble;
            if (confirm.IsArmed(ToTitle, now) || confirm.IsArmed(Quit, now))
            {
                var note = new UiRect(0, panel.Bottom + 6, MenuDraw.LogicalWidth, 20);
                MenuDraw.Text(note, leaveText, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            }
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var bar = MenuLayout.BottomBar(w, h);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }
    }
}
