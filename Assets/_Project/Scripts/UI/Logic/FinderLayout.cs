// 역할: 찾기 창(곡 고르기·라비 고르기·노래 테스트)의 칸 배치. 단위는 논리 픽셀(MenuLayout과 같음).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). FinderScreen이 쓰고, FinderLayoutTests가 16:9·16:10·21:9에서 겹침·넘침을 검사한다.
namespace BrambleSong.Logic
{
    public struct FinderLayout
    {
        private const int Pad = 14, Gap = 6, SideW = 252, MaxPanelW = 960, MinPanelH = 300, RowH = 22, ScrollW = 6;

        public UiRect Panel, Title, Search, Order, Tabs, Top, Grid, Scroll, Foot, Side;
        public int Columns, Rows, CardW, CardH;

        /// <summary>columns = 카드 열 수, cardH = 카드 높이, topH = 목록 위에 더 둘 줄 높이(라비 고르기의 무대 자리, 없으면 0), foot = 목록 아래 한 줄이 있는지.</summary>
        public static FinderLayout For(int w, int h, int columns, int cardH, int topH, bool foot)
        {
            var bar = MenuLayout.BottomBar(w, h);
            int pw = System.Math.Min(w - 20, MaxPanelW), ph = System.Math.Max(MinPanelH, bar.Y - 5 - 6 - 6);
            var o = new FinderLayout { Columns = columns, CardH = cardH };
            o.Panel = new UiRect((w - pw) / 2, 6, pw, ph);
            int x = o.Panel.X + Pad, y = o.Panel.Y + 10, right = o.Panel.Right - Pad;
            o.Side = new UiRect(right - SideW, y, SideW, o.Panel.Bottom - Pad - y);
            int listW = o.Side.X - 10 - x;
            o.Title = new UiRect(x, y, 230, RowH + 4);
            o.Search = new UiRect(o.Title.Right + Gap, y + 2, x + listW - o.Title.Right - Gap, RowH);
            y += RowH + 4 + Gap;
            if (topH > 0) { o.Top = new UiRect(x, y, listW, topH); y += topH + Gap; }
            o.Order = new UiRect(x + listW - 128, y, 128, RowH);
            o.Tabs = new UiRect(x, y, listW - 128 - Gap, RowH);
            y += RowH + Gap;
            int bottom = o.Panel.Bottom - Pad;
            if (foot) { o.Foot = new UiRect(x, bottom - RowH, listW, RowH); bottom -= RowH + Gap; }
            o.Grid = new UiRect(x, y, listW - ScrollW - 4, bottom - y);
            o.Scroll = new UiRect(x + listW - ScrollW, y, ScrollW, bottom - y);
            o.CardW = (o.Grid.W - Gap * (columns - 1)) / columns;
            o.Rows = System.Math.Max(1, (o.Grid.H + Gap) / (cardH + Gap));
            o.CardH = System.Math.Max(cardH, (o.Grid.H + Gap) / o.Rows - Gap); // 남는 높이는 카드(그림)를 키우는 데 쓴다
            return o;
        }

        /// <summary>화면에 보이는 slot번째 카드(왼쪽 위부터) 자리.</summary>
        public UiRect Card(int slot)
        {
            return new UiRect(Grid.X + slot % Columns * (CardW + Gap), Grid.Y + slot / Columns * (CardH + Gap), CardW, CardH);
        }

        /// <summary>고른 칸이 보이도록 맨 윗줄을 맞춘다.</summary>
        public int TopRowFor(int topRow, int selected, int count)
        {
            int row = selected < 0 ? 0 : selected / Columns;
            if (row < topRow) topRow = row;
            if (row >= topRow + Rows) topRow = row - Rows + 1;
            return ClampTop(topRow, count);
        }

        public int ClampTop(int topRow, int count)
        {
            int max = System.Math.Max(0, (count + Columns - 1) / Columns - Rows);
            return topRow < 0 ? 0 : topRow > max ? max : topRow;
        }

        /// <summary>칸 옮기기. 끝을 넘으면 끝 칸에 멈춘다(목록 밖으로 나가지 않는다).</summary>
        public static int Move(int selected, int dx, int dy, int columns, int count)
        {
            if (count <= 0) return -1;
            if (selected < 0) return 0;
            int next = selected + dx + dy * columns;
            if (next < 0) return dy != 0 ? selected : 0;
            if (next >= count) return dy != 0 && selected / columns == (count - 1) / columns ? selected : count - 1;
            return next;
        }
    }
}
