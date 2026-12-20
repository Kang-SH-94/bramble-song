// 역할: 일시정지 메뉴 "타이틀로"·"끝내기"를 고르면 뜨는 확인 창. [계속하기](처음 고른 칸) / [나가기] 두 버튼.
// 붙이는 곳: 없음 (PauseMenu가 띄운다).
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
        private readonly string messageKey, leaveKey;
        private readonly Action onLeave;
        private string message, stayText, leaveText;
        private UiRect panel;
        private readonly UiRect[] rects = new UiRect[Count];
        private int forW = -1, forH = -1;

        /// <param name="messageKey">안내 글 키(무엇이 사라지는지)</param>
        /// <param name="leaveKey">나가기 버튼 글 키(타이틀로 / 끝내기)</param>
        public LeaveConfirmScreen(string messageKey, string leaveKey, Action onLeave)
        {
            this.messageKey = messageKey;
            this.leaveKey = leaveKey;
            this.onLeave = onLeave;
        }

        public override int ItemCount { get { return Count; } }
        public override bool DrawsOverPrevious { get { return true; } }

        public override void Refresh()
        {
            message = Loc.Get(messageKey);
            stayText = Loc.Get("pause.resume");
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
            const int ph = 118;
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
            MenuDraw.Wrapped(new UiRect(panel.X + 20, panel.Y + 18, panel.W - 40, 44), message, MenuDraw.TextColor);
            MenuDraw.Item(rects[Stay], stayText, Selected == Stay, true, TextAnchor.MiddleCenter);
            MenuDraw.Item(rects[Leave], leaveText, Selected == Leave, true, TextAnchor.MiddleCenter);
        }
    }
}
