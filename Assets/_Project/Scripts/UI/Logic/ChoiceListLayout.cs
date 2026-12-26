// 역할: 선택지 목록 창(해상도·언어·노트 속도 등)의 칸 배치와 굴림 계산. 단위는 논리 픽셀.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). ChoiceListScreen이 쓴다. EditMode 테스트 ChoiceListLayoutTests.
using System;

namespace BrambleSong.Logic
{
    public sealed class ChoiceListLayout
    {
        /// <summary>한 번에 보이는 줄 수. 더 많으면 굴린다.</summary>
        public const int MaxRows = 10;
        private const int Width = 400, Pad = 14, TitleH = 26, RowH = 24, NoteH = 34, ButtonH = 30, BarW = 8, Gap = 8;

        public UiRect Panel, Title, List, Bar, Note, Apply, Cancel;
        public int Count, Rows;

        public static ChoiceListLayout For(int screenW, int screenH, int count, bool hasNote)
        {
            int rows = Math.Max(1, Math.Min(count, MaxRows));
            int noteH = hasNote ? NoteH + Gap : 0;
            int h = Pad + TitleH + Gap + rows * RowH + Gap + noteH + ButtonH + Pad;
            var p = new UiRect((screenW - Width) / 2, Math.Max(MenuLayout.Margin, (screenH - MenuLayout.FooterHeight - MenuLayout.Margin - h) / 2), Width, h);
            var o = new ChoiceListLayout { Panel = p, Count = count, Rows = rows };
            int x = p.X + Pad, w = p.W - Pad * 2, y = p.Y + Pad;
            o.Title = new UiRect(x, y, w, TitleH); y += TitleH + Gap;
            bool scrolls = count > rows;
            o.List = new UiRect(x, y, scrolls ? w - BarW - 6 : w, rows * RowH);
            int barW = scrolls ? BarW : 0; // 안 굴리면 너비 0으로 목록 오른쪽 끝에 붙인다
            o.Bar = new UiRect(x + w - barW, y, barW, rows * RowH); y += rows * RowH + Gap;
            o.Note = new UiRect(x, y, w, hasNote ? NoteH : 0); y += noteH;
            int half = (w - Gap) / 2;
            o.Cancel = new UiRect(x, y, half, ButtonH);
            o.Apply = new UiRect(x + half + Gap, y, half, ButtonH);
            return o;
        }

        /// <summary>목록 번호의 줄. 굴려서 안 보이는 줄은 너비 0(누를 수 없다).</summary>
        public UiRect Row(int index, int top)
        {
            int slot = index - top;
            if (slot < 0 || slot >= Rows) return new UiRect(0, 0, 0, 0);
            return new UiRect(List.X, List.Y + slot * RowH, List.W, RowH - 2);
        }

        public int ClampTop(int top) { return Math.Max(0, Math.Min(Count - Rows, top)); }

        /// <summary>고른 줄이 보이게 옮긴 맨 위 줄 번호. 이미 보이면 그대로 둔다.</summary>
        public int TopShowing(int index, int top)
        {
            if (index < top) top = index;
            else if (index >= top + Rows) top = index - Rows + 1;
            return ClampTop(top);
        }

        /// <summary>굴림 막대 안의 손잡이.</summary>
        public UiRect Thumb(int top)
        {
            if (Count <= Rows) return new UiRect(Bar.X, Bar.Y, Bar.W, Bar.H);
            int len = Math.Max(20, Bar.H * Rows / Count);
            return new UiRect(Bar.X, Bar.Y + (Bar.H - len) * ClampTop(top) / (Count - Rows), Bar.W, len);
        }

        /// <summary>막대의 y를 누르거나 끌 때의 맨 위 줄 번호(손잡이 가운데가 그 자리에 온다).</summary>
        public int TopAt(float y)
        {
            if (Count <= Rows) return 0;
            int len = Thumb(0).H;
            return ClampTop((int)Math.Round((y - Bar.Y - len / 2f) * (Count - Rows) / (Bar.H - len)));
        }
    }

    /// <summary>음량처럼 0~100으로 이어지는 값의 막대. 누른 자리의 값으로 바로 간다.</summary>
    public static class ValueBarRules
    {
        /// <summary>옵션 값 칸에서 양 끝 화살표를 뺀 막대 자리.</summary>
        public static UiRect Bar(UiRect value) { return new UiRect(value.X + 18, value.Y + 4, value.W - 40, value.H - 8); }

        /// <summary>막대의 x를 값으로. 가장 가까운 단계에 맞추고, 막대 밖이면 끝값.</summary>
        public static int At(UiRect bar, float x, int min, int max, int step)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - bar.X) / bar.W));
            return Math.Min(max, min + (int)Math.Round(t * (max - min) / step) * step);
        }
    }
}
