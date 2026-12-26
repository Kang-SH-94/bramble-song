// 역할: 되돌리기 힘든 일을 하기 전에 뜨는 확인 창. [계속하기](처음 고른 칸) / [나가기] 두 버튼.
//       일시정지 메뉴의 "타이틀로"·"끝내기", 노래 영상 건너뛰기(ForSongFilm)가 쓴다.
// 붙이는 곳: 없음 (PauseMenu·LetterFilmScreen·NaraeFilmScreen이 띄운다).
// 왜 창을 따로 띄우나: 같은 줄을 두 번 누르는 확인(ConfirmTwice)은 마우스 두 번 클릭·Enter 연타로 1.4초 만에 지나가
//   저장하지 않은 진행을 잃고 마을로 돌아간 일이 있었다(12-20 친구 테스트 일지 00:04). 창에서는 처음 고른 칸이 [계속하기]라
//   같은 자리를 다시 눌러도 나가지 않는다.
using System;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class LeaveConfirmScreen : MenuScreen
    {
        private const int Stay = 0, Leave = 1, Count = 2, PanelW = 360, BtnW = 140;
        private const int PlainH = 118, TitleH = 24, TextTop = 18; // 제목이 없는 창 높이 / 제목 줄 / 위 여백(논리 픽셀)
        private readonly string messageKey, leaveKey;
        private readonly Action onLeave;
        private string titleKey, stayKey = "pause.resume";
        private string title, message, stayText, leaveText;
        private UiRect panel;
        private readonly UiRect[] rects = new UiRect[Count];
        private int forW = -1, forH = -1, messageH;

        /// <param name="messageKey">안내 글 키(무엇이 사라지는지)</param>
        /// <param name="leaveKey">나가기 버튼 글 키(타이틀로 / 끝내기)</param>
        public LeaveConfirmScreen(string messageKey, string leaveKey, Action onLeave)
        {
            this.messageKey = messageKey;
            this.leaveKey = leaveKey;
            this.onLeave = onLeave;
        }

        /// <summary>
        /// 처음 보는 노래 영상을 건너뛰려 할 때. 대화만 넘기려던 사람이 뒤에 노래 영상이 있는 줄 모르고 놓치지 않게 알린다(사용자 지적 12-26).
        /// </summary>
        /// <param name="ahead">true = 영상이 아직 시작 전(고백 대사 중), false = 영상을 보는 중</param>
        public static LeaveConfirmScreen ForSongFilm(bool ahead, Action onSkip)
        {
            return new LeaveConfirmScreen("film.skip.body", "film.skip.leave", onSkip) { titleKey = ahead ? "film.skip.ahead" : "film.skip.left", stayKey = "film.skip.stay" };
        }

        public override int ItemCount { get { return Count; } }
        public override bool DrawsOverPrevious { get { return true; } }

        public override void Refresh()
        {
            title = titleKey != null ? Loc.Get(titleKey) : null;
            message = Loc.Get(messageKey);
            stayText = Loc.Get(stayKey);
            forW = -1; // 언어가 바뀌면 글 높이가 달라져 창을 다시 잰다
            leaveText = Loc.Get(leaveKey);
        }

        public override UiRect ItemRect(int index)
        {
            Ensure();
            return rects[index];
        }

        private void Ensure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (w == forW && h == forH) return;
            forW = w;
            forH = h;
            int ph = PlainH;
            messageH = 44;
            if (title != null)
            {
                // 글 길이가 언어마다 달라 창 높이를 글에 맞춘다.
                float s = MenuDraw.Scale;
                messageH = Mathf.CeilToInt(Hud.TextHeight(message, MenuDraw.Style(1, TextAnchor.UpperLeft), (PanelW - 40) * s) / s);
                ph = TextTop + TitleH + messageH + 14 + 40;
            }
            panel = new UiRect(w / 2 - PanelW / 2, h / 2 - ph / 2, PanelW, ph);
            int y = panel.Bottom - 40;
            rects[Stay] = new UiRect(panel.X + PanelW / 2 - BtnW - 6, y, BtnW, MenuLayout.RowHeight);
            rects[Leave] = new UiRect(panel.X + PanelW / 2 + 6, y, BtnW, MenuLayout.RowHeight);
        }

        protected override void Step(int index, int direction)
        {
            // ←→로 두 버튼을 오간다
            int next = Mathf.Clamp(index + direction, 0, Count - 1);
            if (next != index) { UiAudio.Play(UiSfx.Move); Cursor.Set(next); }
        }

        protected override void Activate(int index)
        {
            if (index == Stay)
            {
                UiAudio.Play(UiSfx.Back);
                Root.Pop(this);
                return;
            }
            UiAudio.Play(UiSfx.Confirm);
            Root.Pop(this);
            if (onLeave != null) onLeave();
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            int y = panel.Y + TextTop;
            if (title != null)
            {
                UiSkin.Icon(MenuDraw.ToScreen(new UiRect(panel.X + 20, y + 2, 12, 12)), UiIcon.Info, UiSkin.Warn);
                MenuDraw.Text(new UiRect(panel.X + 38, y, panel.W - 58, 16), title, UiSkin.Warn);
                y += TitleH;
            }
            MenuDraw.Wrapped(new UiRect(panel.X + 20, y, panel.W - 40, messageH), message, MenuDraw.TextColor);
            MenuDraw.Item(rects[Stay], stayText, Selected == Stay, true, TextAnchor.MiddleCenter);
            MenuDraw.Item(rects[Leave], leaveText, Selected == Leave, true, TextAnchor.MiddleCenter);
        }
    }
}
