// 역할: 새로 시작할 때 목동(남자·여자)을 고르는 창. 고르면 그 목동으로 새 판을 시작한다. Esc = 타이틀로 돌아가기.
// 붙이는 곳: 없음 (TitleScreen이 "새로 시작"에서 띄운다).
// 왜: 12-21 사용자 "처음에 남녀를 정할 수 있게 하고 둘 다 만들자". 고른 값은 저장(SaveData.ShepherdGender)에 남고,
//   목동을 그리는 곳은 ShepherdArt.Base로 그림 키를 고른다. 여자 목동 그림이 아직 없어 지금은 두 쪽 모두 같은 그림이다.
// 화면은 UI 재디자인 전이라 최소로 둔다(제목 + 두 버튼).
using System;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class ShepherdPickScreen : MenuScreen
    {
        private const int Male = 0, Female = 1, Count = 2, PanelW = 360, BtnW = 140;
        private readonly Action<ShepherdGender> onPick;
        private string title, maleText, femaleText;
        private UiRect panel;
        private readonly UiRect[] rects = new UiRect[Count];
        private int forW = -1, forH = -1;

        public ShepherdPickScreen(Action<ShepherdGender> onPick)
        {
            this.onPick = onPick;
        }

        public override int ItemCount { get { return Count; } }
        public override bool DrawsOverPrevious { get { return true; } }

        public override void Refresh()
        {
            title = Loc.Get("shepherd.pick.title");
            maleText = Loc.Get("shepherd.pick.male");
            femaleText = Loc.Get("shepherd.pick.female");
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
            rects[Male] = new UiRect(panel.X + PanelW / 2 - BtnW - 6, y, BtnW, MenuLayout.RowHeight);
            rects[Female] = new UiRect(panel.X + PanelW / 2 + 6, y, BtnW, MenuLayout.RowHeight);
        }

        protected override void Step(int index, int direction)
        {
            // ←→로 두 버튼을 오간다
            int next = Mathf.Clamp(index + direction, 0, Count - 1);
            if (next != index) { UiAudio.Play(UiSfx.Move); Cursor.Set(next); }
        }

        protected override void Activate(int index)
        {
            UiAudio.Play(UiSfx.Confirm);
            Root.Pop(this);
            if (onPick != null) onPick(index == Female ? ShepherdGender.Female : ShepherdGender.Male);
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Wrapped(new UiRect(panel.X + 20, panel.Y + 18, panel.W - 40, 44), title, MenuDraw.TextColor);
            MenuDraw.Item(rects[Male], maleText, Selected == Male, true, TextAnchor.MiddleCenter);
            MenuDraw.Item(rects[Female], femaleText, Selected == Female, true, TextAnchor.MiddleCenter);
        }
    }
}
