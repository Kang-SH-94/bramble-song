// 역할: 영상·이야기 장면의 "꾹 눌러 건너뛰기" 칸. 키 안내를 그리고, 키(Esc)나 그 칸을 마우스로 누르고 있는지 보며, 누르는 동안 칸이 차오른다.
// 붙이는 곳: 없음. StoryScreen·StoryFilmScreen·LetterScreen·LetterFilmScreen·NaraeFilmScreen이 하나씩 들고
//           Refresh·Tick·Press·Draw를 부른다. 새 영상·이야기 장면도 이것을 쓴다(한 번 눌러 건너뛰기를 따로 만들지 않는다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrambleSong.Story
{
    public sealed class SkipHoldKey
    {
        private readonly SkipHoldRules rules = new SkipHoldRules();
        private string key, action;
        private UiRect area;    // 마지막으로 그린 자리(마우스로 누를 곳)
        private bool mouseHeld; // 이 칸에서 누르기 시작한 마우스를 아직 떼지 않았는지

        /// <summary>누르는 중인지(안내를 숨기는 장면이 이때는 보이게 한다).</summary>
        public bool Holding { get { return rules.Progress > 0f; } }
        public int Width { get { return MenuDraw.KeyHintWidth(key, action); } }

        public void Refresh()
        {
            key = GameInput.KeyLabel(GameInput.Cancel);
            action = Loc.Get("story.skip");
        }

        /// <summary>매 프레임 한 번. 다 눌러 건너뛸 때 true.</summary>
        public bool Tick()
        {
            // 창이 포커스를 잃으면 떼는 신호가 안 올 수 있어 놓은 것으로 본다(작업 규칙 2번).
            var mouse = Mouse.current;
            if (mouseHeld && (mouse == null || !mouse.leftButton.isPressed || !Application.isFocused)) mouseHeld = false;
            bool pressed = mouseHeld || (GameInput.Cancel.IsPressed() && Application.isFocused);
            return rules.Step(pressed, Time.unscaledDeltaTime);
        }

        /// <summary>마우스를 누른 자리가 이 칸이면 누르기를 시작하고 true(그 클릭이 "다음"으로 쓰이지 않게 부른 쪽은 바로 끝낸다).</summary>
        public bool Press(Vector2 logical)
        {
            if (!area.Contains(logical.x, logical.y)) return false;
            mouseHeld = true;
            return true;
        }

        public void Draw(int x, int y)
        {
            area = new UiRect(x, y, Width, MenuLayout.FooterHeight);
            MenuDraw.KeyHint(x, y, key, action, rules.Progress);
        }
    }
}
