// 역할: 찾기 창(곡 고르기·라비 고르기·노래 테스트)의 칸 배치. 간판 아래에 나무 액자 둘(목록, 자세히)을 나란히 놓는다. 단위는 논리 픽셀(MenuLayout과 같음).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). FinderScreen이 쓰고, FinderLayoutTests가 16:9·16:10·21:9에서 겹침·넘침을 검사한다.
namespace BrambleSong.Logic
{
    public struct FinderLayout
    {
        /// <summary>액자 그림이 칸 밖으로 나가는 폭. 칸끼리·화면 끝과 이만큼은 떨어져야 액자가 겹치지 않는다.</summary>
        public const int FrameOut = 10;
        private const int Side0 = 22, FrameTop = 61, FrameGap = 14, Pad = 29, Gap = 6, RowH = 22, ScrollW = 6, OrderW = 128;

        /// <summary>Panel = 목록 액자, SidePanel = 자세히 액자. 나머지는 그 안의 칸.</summary>
        public UiRect Panel, SidePanel, Search, Order, Tabs, Top, Grid, Scroll, Foot, Side;
        public int Columns, Rows, CardW, CardH;

        /// <summary>columns = 카드 열 수(16:9 기준, 화면이 넓으면 늘린다), cardH = 카드 높이, topH = 목록 위에 더 둘 줄 높이(라비 고르기의 무대 자리, 없으면 0),
        /// foot = 목록 아래 한 줄이 있는지, sideW = 자세히 액자 너비.</summary>
        public static FinderLayout For(int w, int h, int columns, int cardH, int topH, bool foot, int sideW = 286)
        {
            if (w >= 1100) columns += columns >= 5 ? 2 : 1; // 넓은 화면(21:9)에서 카드가 옆으로만 늘어나지 않게
            int bottom = MenuLayout.BottomBar(w, h).Y - 6 - FrameOut;
            var o = new FinderLayout { Columns = columns };
            o.SidePanel = new UiRect(w - Side0 - sideW, FrameTop, sideW, bottom - FrameTop);
            o.Panel = new UiRect(Side0, FrameTop, o.SidePanel.X - FrameGap - Side0, bottom - FrameTop);
            o.Side = Inner(o.SidePanel);
            var list = Inner(o.Panel);
            int x = list.X, y = list.Y, listW = list.W;
            o.Search = new UiRect(x, y, listW, RowH);
            y += RowH + Gap;
            if (topH > 0) { o.Top = new UiRect(x, y, listW, topH); y += topH + Gap; }
            o.Order = new UiRect(x + listW - OrderW, y, OrderW, RowH);
            o.Tabs = new UiRect(x, y, listW - OrderW - Gap, RowH);
            y += RowH + Gap;
            bottom = list.Bottom;
            if (foot) { o.Foot = new UiRect(x, bottom - RowH, listW, RowH); bottom -= RowH + Gap; }
            o.Grid = new UiRect(x, y, listW - ScrollW - 4, bottom - y);
            o.Scroll = new UiRect(x + listW - ScrollW, y, ScrollW, bottom - y);
            o.CardW = (o.Grid.W - Gap * (columns - 1)) / columns;
            o.Rows = System.Math.Max(1, (o.Grid.H + Gap) / (cardH + Gap));
            o.CardH = System.Math.Max(cardH, (o.Grid.H + Gap) / o.Rows - Gap); // 남는 높이는 카드(그림)를 키우는 데 쓴다
            return o;
        }

        private static UiRect Inner(UiRect r) { return new UiRect(r.X + Pad, r.Y + Pad, r.W - 2 * Pad, r.H - 2 * Pad); }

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
