// 역할: "부치지 못한 편지"의 대화 칸. 화면 아래에 나무 테 크림 판을 두고 이름과 글을 그린다. 대화 화면과 고백 장면이 같은 모양을 쓴다.
// 붙이는 곳: 없음 (LetterScreen·LetterFilmScreen이 하나씩 갖고 Draw에서 부른다).
// 글 높이는 글이나 화면 크기가 바뀔 때만 잰다(OnGUI는 매 프레임 돈다). 칸 높이는 두 줄에 맞추고 글이 길면 위로 늘린다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class LetterDialogBox
    {
        private const int MaxWidth = 700, Pad = 16, NameHeight = 20, MinLines = 2, BottomGap = 34, TextStep = 2;
        private const float FadeSeconds = 0.2f; // 줄이 바뀔 때 글만 부드럽게 나타난다

        private string text, name;
        private float shownAt;
        private int measuredW = -1, height;

        public string Text { get { return text; } }

        /// <summary>보일 글을 바꾼다. text가 null이면 칸을 그리지 않는다.</summary>
        public void Show(string speaker, string line)
        {
            name = speaker;
            text = line;
            shownAt = Time.unscaledTime;
            measuredW = -1;
        }

        public void Draw()
        {
            if (string.IsNullOrEmpty(text)) return;
            int screenW = MenuDraw.LogicalWidth;
            int w = Mathf.Min(MaxWidth, screenW - 40), textW = w - Pad * 2;
            // 메뉴 글 모양은 위 맞춤·가운데 맞춤이 한 벌을 같이 쓴다: 여기서 위 맞춤으로 바꿨다가 끝에 되돌린다(MenuDraw.Wrapped와 같은 이유).
            var st = MenuDraw.Style(TextStep, TextAnchor.UpperLeft);
            var anchor = st.alignment;
            st.alignment = TextAnchor.UpperLeft;
            st.wordWrap = true;
            if (measuredW != Screen.width)
            {
                measuredW = Screen.width;
                float one = Hud.TextHeight("A", st, textW * MenuDraw.Scale);
                float h = Mathf.Max(one * MinLines, Hud.TextHeight(text, st, textW * MenuDraw.Scale));
                height = Mathf.CeilToInt(h / MenuDraw.Scale) + Pad * 2 + (name != null ? NameHeight : 0);
            }
            var box = new UiRect((screenW - w) / 2, MenuDraw.LogicalHeight - BottomGap - height, w, height);
            MenuDraw.Panel(box);
            int y = box.Y + Pad;
            if (name != null)
            {
                MenuDraw.Text(new UiRect(box.X + Pad, y - 4, textW, NameHeight), name, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Accent);
                y += NameHeight;
            }
            var ink = UiSkin.Text;
            ink.a *= Mathf.Clamp01((Time.unscaledTime - shownAt) / FadeSeconds);
            MenuDraw.Text(new UiRect(box.X + Pad, y, textW, box.Bottom - Pad - y), text, st, ink);
            st.wordWrap = false;
            st.alignment = anchor;
        }
    }
}
