// 역할: 메뉴 화면 하나(타이틀, 일시정지, 옵션 등)의 공통 틀. 칸 옮기기(키보드·마우스), 고르기, 뒤로를 한곳에서 처리한다.
// 붙이는 곳: 없음 (UiRoot가 화면들을 쌓아 두고 맨 위 화면에만 입력을 준다).
// 화면 글자는 Refresh()에서 한 번 만들어 두고 Draw()는 그리기만 한다 (매 프레임 문자열 할당을 피하려고).
using BrambleSong.Controls;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public abstract class MenuScreen
    {
        protected readonly MenuCursor Cursor = new MenuCursor();
        protected UiRoot Root { get; private set; }

        private Vector2 lastMouse = new Vector2(-1, -1);
        // 키를 누르고 있으면 칸이 계속 옮겨지게 (처음 0.35초 뒤 0.09초마다)
        private float repeatTimer;
        private int repeatDirY, repeatDirX;

        public void Attach(UiRoot root)
        {
            Root = root;
        }

        /// <summary>이 화면이 떠 있는 동안 게임을 멈추는 이유. 없으면 None.</summary>
        public virtual PauseReason PausesFor { get { return PauseReason.Menu; } }

        /// <summary>뒤에 깔린 화면도 그릴지 (일시정지 위에 뜬 옵션처럼). false면 이 화면만 그린다.</summary>
        public virtual bool DrawsOverPrevious { get { return false; } }

        public abstract int ItemCount { get; }
        public abstract UiRect ItemRect(int index);
        public virtual bool Selectable(int index) { return true; }
        protected abstract void Activate(int index);
        protected virtual void Step(int index, int direction) { }
        /// <summary>Esc·뒤로. 기본은 이 화면 닫기.</summary>
        protected virtual void Back() { UiAudio.Play(UiSfx.Back); Root.Pop(this); }

        public virtual void OnOpen() { Refresh(); Cursor.Clamp(ItemCount, Selectable); }
        public virtual void OnClose() { }
        /// <summary>글자·값을 다시 만든다 (열 때, 언어·옵션이 바뀔 때).</summary>
        public virtual void Refresh() { }

        /// <summary>true면 이번 프레임 입력을 이 화면이 다 썼다 (키 바꾸기 기다리는 중 등).</summary>
        protected virtual bool CapturesInput { get { return false; } }

        /// <summary>마우스를 올리기만 해도 그 칸을 고를지. 고른 칸의 내용을 옆에 펼쳐 보이는 화면은 false(지나가는 마우스에 내용이 바뀌지 않게).</summary>
        protected virtual bool HoverSelects { get { return true; } }

        public int Selected { get { return Cursor.Index; } }

        public virtual void Tick()
        {
            if (CapturesInput) return;
            var nav = GameInput.Navigate.ReadValue<Vector2>();
            int dirY = nav.y > 0.5f ? -1 : nav.y < -0.5f ? 1 : 0; // 위를 누르면 앞 칸
            int dirX = nav.x > 0.5f ? 1 : nav.x < -0.5f ? -1 : 0;
            if (dirY != repeatDirY || dirX != repeatDirX)
            {
                repeatDirY = dirY;
                repeatDirX = dirX;
                repeatTimer = 0.35f;
                if (dirY != 0) MoveCursor(dirY);
                if (dirX != 0) StepSelected(dirX);
            }
            else if (dirY != 0 || dirX != 0)
            {
                repeatTimer -= Time.unscaledDeltaTime;
                if (repeatTimer <= 0f)
                {
                    repeatTimer = 0.09f;
                    if (dirY != 0) MoveCursor(dirY);
                    if (dirX != 0) StepSelected(dirX);
                }
            }

            if (GameInput.Confirm.WasPressedThisFrame()) ActivateSelected();
            else if (GameInput.Cancel.WasPressedThisFrame()) Back();
        }

        private void MoveCursor(int dir)
        {
            int before = Cursor.Index;
            int next = NextItem(0, dir);
            if (next >= 0) Cursor.Set(next);
            else if (next == ListOrder) Cursor.Move(dir, ItemCount, Selectable);
            if (Cursor.Index != before) { UiAudio.Play(UiSfx.Move); OnCursorMoved(); }
        }

        /// <summary>NextItem이 돌려주면 칸 번호 차례대로 옮긴다.</summary>
        protected const int ListOrder = -2;

        /// <summary>칸이 그림처럼 놓인 화면은 그 방향의 칸 번호를 돌려준다(-1 = 그쪽에 칸이 없어 그대로 둔다). 기본은 번호 차례.</summary>
        protected virtual int NextItem(int dirX, int dirY) { return ListOrder; }

        protected virtual void OnCursorMoved() { }

        private void StepSelected(int dir)
        {
            if (ItemCount == 0) return;
            Step(Cursor.Index, dir);
        }

        private void ActivateSelected()
        {
            if (ItemCount == 0) return;
            if (!Selectable(Cursor.Index)) { UiAudio.Play(UiSfx.Denied); return; }
            Activate(Cursor.Index);
        }

        public abstract void Draw();

        /// <summary>OnGUI 이벤트 중 마우스 처리: 올리면 그 칸을 고르고, 누르면 고르기.</summary>
        public virtual void HandleMouse(Event e)
        {
            if (CapturesInput) return;
            if (e.type != EventType.MouseMove && e.type != EventType.MouseDown && e.type != EventType.Repaint) return;
            var p = MenuDraw.ToLogical(e.mousePosition);
            bool moved = (e.mousePosition - lastMouse).sqrMagnitude > 0.5f;
            lastMouse = e.mousePosition;
            int hit = -1;
            for (int i = 0; i < ItemCount; i++)
            {
                if (ItemRect(i).Contains(p.x, p.y)) { hit = i; break; }
            }
            // 마우스가 실제로 움직였을 때만 칸을 옮긴다 (키보드로 고른 칸을 가만히 있는 마우스가 빼앗지 않게).
            if (HoverSelects && hit >= 0 && moved && hit != Cursor.Index && Selectable(hit))
            {
                Cursor.Set(hit);
                OnCursorMoved();
            }
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (hit >= 0)
                {
                    Cursor.Set(hit);
                    OnMouseClick(hit, p);
                    e.Use();
                }
                else if (OnMouseClickOutside(p)) e.Use();
            }
        }

        /// <summary>칸을 눌렀을 때. 기본은 고르기. 옵션 칸은 값 화살표를 눌렀는지 보고 바꾼다.</summary>
        protected virtual void OnMouseClick(int index, Vector2 logical)
        {
            if (!Selectable(index)) { UiAudio.Play(UiSfx.Denied); return; }
            Activate(index);
        }

        /// <summary>칸 밖을 눌렀을 때 (탭 등). 처리했으면 true.</summary>
        protected virtual bool OnMouseClickOutside(Vector2 logical) { return false; }
    }
}
