// 역할: 놀이 중 Esc로 여는 일시정지 메뉴. 계속하기 / 저장하기·불러오기(칸 고르기) / 옵션 / 도움말 다시 보기 / 타이틀로 / 끝내기.
// 붙이는 곳: 없음 (UiRoot가 Esc를 보고 띄운다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class PauseMenu : MenuScreen
    {
        private const int Resume = 0, SaveGame = 1, LoadGame = 2, Options = 3, Help = 4, ToTitle = 5, Quit = 6, Count = 7;

        private readonly string[] labels = new string[Count];
        private string title;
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
            labels[LoadGame] = Loc.Get("save.menu_load");
            labels[Options] = Loc.Get("menu.options");
            labels[Help] = Loc.Get("help.menu");
            labels[ToTitle] = Loc.Get("pause.to_title");
            labels[Quit] = Loc.Get("menu.quit");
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
            // 제목 칸 + 아이콘 줄 + 묶음 사이 틈(이어 하기 / 저장·옵션 / 나가기)
            const int rowH = 26, gap = 8;
            int panelH = 48 + Count * (rowH + 4) + gap * 2 + 14;
            panel = new UiRect(w / 2 - 130, h / 2 - panelH / 2, 260, panelH);
            rects = new UiRect[Count];
            int y = panel.Y + 46;
            for (int i = 0; i < Count; i++)
            {
                if (i == SaveGame || i == ToTitle) y += gap;
                rects[i] = new UiRect(panel.X + 20, y, panel.W - 40, rowH);
                y += rowH + 4;
            }
        }

        private static UiIcon IconOf(int index)
        {
            switch (index)
            {
                case Resume: return UiIcon.Play;
                case SaveGame: return UiIcon.Disk;
                case LoadGame: return UiIcon.Disk;
                case Options: return UiIcon.Gear;
                case Help: return UiIcon.Book;
                case ToTitle: return UiIcon.Home;
                default: return UiIcon.Door;
            }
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
                case LoadGame:
                    // 놀이 중 불러오기(사용자 테스트 12-20). 칸을 고르면 한 번 더 눌러야 불러온다(지금 진행이 사라지므로).
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new SaveSlotScreen(SaveSlotScreen.Mode.Load, true));
                    break;
                case Options:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new OptionsScreen());
                    break;
                case Help:
                    // 본 도움말 카드를 다시 보기(사용자 테스트 12-20: 실수로 넘긴 카드를 어디서든 다시 볼 수 있어야).
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new BrambleSong.Guide.HelpBookScreen());
                    break;
                case ToTitle:
                case Quit:
                    // 마지막 저장 뒤의 진행은 사라지므로 확인 창을 띄운다. 처음 고른 칸이 [계속하기]라 두 번 눌러도 나가지 않는다
                    // (같은 줄 두 번 누르기 확인은 1.4초 만에 지나가 진행을 잃었다, 12-20 친구 테스트).
                    UiAudio.Play(UiSfx.Arm);
                    Root.Push(new LeaveConfirmScreen("pause.leave_confirm", index == Quit ? "menu.quit" : "pause.to_title", index == Quit ? (System.Action)QuitGame : ToTitleScreen));
                    break;
            }
        }

        private static void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void ToTitleScreen()
        {
            Root.CloseAll();
            // 저장에서 다시 불러와 그날 아침 상태로 돌린다 (타이틀에서 "이어하기"를 누르면 그대로 이어진다).
            if (GameRoot.Instance != null) GameRoot.Instance.ReloadFromSave();
            Root.Push(new TitleScreen());
        }

        public override void Draw()
        {
            EnsureRects();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            // 제목은 본문보다 한 단계 큰 글자로, 아래 나눔 선으로 칸을 나눈다.
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 26), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Divider(panel.X + 14, panel.Y + 38, panel.W - 28);
            for (int i = 0; i < Count; i++)
            {
                if (i == SaveGame || i == ToTitle) MenuDraw.Divider(rects[i].X + 8, rects[i].Y - 6, rects[i].W - 16);
                MenuDraw.IconItem(rects[i], IconOf(i), labels[i], i == Selected, true);
            }
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var bar = MenuLayout.BottomBar(w, h);
            MenuDraw.KeyStrip(bar);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }
    }
}
