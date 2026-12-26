// 역할: 메뉴 화면(타이틀, 일시정지, 옵션)의 칸 위치를 정한다. 단위는 "논리 픽셀"(화면 픽셀 ÷ UI 배율).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 위치 계산을 여기 두는 이유: 16:9, 16:10, 21:9 화면에서
//   칸이 화면 밖으로 나가거나 서로 겹치지 않는지 Unity 없이 자동 검사로 확인하기 위해서다 (작업 규칙 10번 UI).
namespace BrambleSong.Logic
{
    public struct UiRect
    {
        public int X, Y, W, H;

        public UiRect(int x, int y, int w, int h)
        {
            X = x; Y = y; W = w; H = h;
        }

        public int Right { get { return X + W; } }
        public int Bottom { get { return Y + H; } }

        public bool Overlaps(UiRect o)
        {
            return X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
        }

        public bool Inside(UiRect o)
        {
            return X >= o.X && Y >= o.Y && Right <= o.Right && Bottom <= o.Bottom;
        }

        public bool Contains(float px, float py)
        {
            return px >= X && px < Right && py >= Y && py < Bottom;
        }

        public override string ToString()
        {
            return "(" + X + "," + Y + " " + W + "x" + H + ")";
        }
    }

    /// <summary>옵션 화면 한 장의 칸 배치.</summary>
    public sealed class OptionsLayout
    {
        public UiRect Panel, Title, Tabs, Rows, Note, Footer;
        public int Columns;
        public int RowsPerColumn;

        /// <summary>제목 줄 오른쪽 끝의 "돌아가기" 버튼. 가운데 제목·아래 탭과 겹치지 않는 크기.</summary>
        public UiRect BackButton
        {
            get { return new UiRect(Title.Right - MenuLayout.TabGap - MenuLayout.BackWidth, Title.Y, MenuLayout.BackWidth, MenuLayout.TabHeight - 1); }
        }

        /// <summary>탭 번호의 칸 (탭 줄을 같은 너비로 나눈다).</summary>
        public UiRect Tab(int index, int tabCount)
        {
            int w = Tabs.W / tabCount;
            return new UiRect(Tabs.X + index * w, Tabs.Y, w - MenuLayout.TabGap, Tabs.H);
        }

        /// <summary>항목 번호의 칸. 위에서 아래로 채운 뒤 다음 열로 간다.</summary>
        public UiRect Row(int index)
        {
            int col = index / RowsPerColumn;
            int row = index % RowsPerColumn;
            int colW = (Rows.W - (Columns - 1) * MenuLayout.ColumnGap) / Columns;
            return new UiRect(Rows.X + col * (colW + MenuLayout.ColumnGap), Rows.Y + row * MenuLayout.RowHeight, colW, MenuLayout.RowHeight - 2);
        }

        /// <summary>항목 칸 안의 이름 자리(왼쪽)와 값 자리(오른쪽).</summary>
        public static void Split(UiRect row, out UiRect label, out UiRect value)
        {
            int labelW = row.W * 11 / 20;
            label = new UiRect(row.X + 6, row.Y, labelW - 6, row.H);
            value = new UiRect(row.X + labelW, row.Y, row.W - labelW - 4, row.H);
        }
    }

    public static class MenuLayout
    {
        /// <summary>UI 배율의 기준 높이. 1080p면 배율 2, 720p면 1, 4K면 4 (정수라 픽셀 글꼴이 번지지 않는다).</summary>
        public const int BaseHeight = 540;

        public const int Margin = 12;
        public const int Padding = 10;
        public const int TitleHeight = 26;
        public const int TabHeight = 22;
        public const int TabGap = 4;
        public const int BackWidth = 96;
        public const int RowHeight = 22;
        public const int ColumnGap = 14;
        public const int NoteHeight = 30;   // 두 줄 안내 (흐린 칸의 이유, 키 바꾸기 안내)
        public const int FooterHeight = 22; // 키 그림 칸 안내 줄
        public const int PanelMaxWidth = 880; // 조작 탭의 노트 길 그림 + 키 목록 두 줄이 들어가는 너비

        public static int UiScale(int screenHeight)
        {
            int s = screenHeight / BaseHeight;
            return s < 1 ? 1 : s;
        }

        public static OptionsLayout Options(int screenW, int screenH, int itemCount, int columns)
        {
            if (columns < 1) columns = 1;
            int rowsPerColumn = (itemCount + columns - 1) / columns;
            if (rowsPerColumn < 1) rowsPerColumn = 1;
            int w = screenW - Margin * 2;
            if (w > PanelMaxWidth) w = PanelMaxWidth;
            int h = Padding + TitleHeight + TabHeight + 6 + rowsPerColumn * RowHeight + 4 + NoteHeight + FooterHeight + Padding;
            if (h > screenH - Margin * 2) h = screenH - Margin * 2;
            var panel = new UiRect((screenW - w) / 2, (screenH - h) / 2, w, h);
            int x = panel.X + Padding, iw = panel.W - Padding * 2;
            int y = panel.Y + Padding;
            var layout = new OptionsLayout { Panel = panel, Columns = columns, RowsPerColumn = rowsPerColumn };
            layout.Title = new UiRect(x, y, iw, TitleHeight); y += TitleHeight;
            layout.Tabs = new UiRect(x, y, iw, TabHeight); y += TabHeight + 6;
            layout.Rows = new UiRect(x, y, iw, rowsPerColumn * RowHeight); y += rowsPerColumn * RowHeight + 4;
            layout.Note = new UiRect(x, y, iw, NoteHeight); y += NoteHeight;
            layout.Footer = new UiRect(x, y, iw, FooterHeight);
            return layout;
        }

        /// <summary>세로 메뉴(타이틀, 일시정지)의 버튼 칸들. 화면 가운데 아래쪽에 모은다.</summary>
        public static UiRect[] VerticalList(int screenW, int screenH, int count, int itemW, int topY)
        {
            var result = new UiRect[count];
            int x = (screenW - itemW) / 2;
            for (int i = 0; i < count; i++) result[i] = new UiRect(x, topY + i * (RowHeight + 4), itemW, RowHeight);
            return result;
        }

        /// <summary>
        /// 줄이 많아 한 열에 다 안 들어가면 여러 열로 나눠 놓는 목록(위→아래, 다음 열). 칸 순서는 위아래 이동 순서와 같다.
        /// 아래 안내 줄과 결과 글(40) 자리를 남긴다.
        /// </summary>
        public static UiRect[] GridList(int screenW, int screenH, int count, int topY)
        {
            int step = RowHeight + 4;
            int bottomLimit = screenH - Margin - FooterHeight - 50;
            int perColumn = System.Math.Max(1, (bottomLimit - topY) / step);
            int columns = System.Math.Max(1, (count + perColumn - 1) / perColumn);
            int gap = 10;
            int itemW = System.Math.Min(380, (screenW - Margin * 2 - gap * (columns - 1)) / columns);
            int rows = System.Math.Min(count, perColumn);
            int total = itemW * columns + gap * (columns - 1);
            int x0 = (screenW - total) / 2;
            var result = new UiRect[count];
            for (int i = 0; i < count; i++)
            {
                int col = i / perColumn, row = i % perColumn;
                result[i] = new UiRect(x0 + col * (itemW + gap), topY + row * step, itemW, RowHeight);
            }
            return result;
        }

        /// <summary>화면 아래 가운데의 안내 줄.</summary>
        /// <summary>
        /// 메뉴 줄 옆 확인 안내 칸("한 번 더 누르면…")의 자리. 판 오른쪽에 그 줄과 같은 높이로, 안 되면 왼쪽, 그래도 안 되면 판 위.
        /// 화면 안, 아래 키 안내 띠(barTop) 위에만 놓는다.
        /// 왜: 판 아래에 두면 해상도에 따라 아래 키 안내 띠에 가려 "새로 시작" 경고가 안 보였다(사용자 지적, 12-17).
        /// </summary>
        public static UiRect SideNote(UiRect panel, UiRect row, int noteW, int noteH, int screenW, int barTop)
        {
            const int gap = 10;
            int y = row.Y + row.H / 2 - noteH / 2;
            if (y + noteH > barTop - 4) y = barTop - 4 - noteH;
            if (y < Margin) y = Margin;
            if (panel.Right + gap + noteW <= screenW - Margin) return new UiRect(panel.Right + gap, y, noteW, noteH);
            if (panel.X - gap - noteW >= Margin) return new UiRect(panel.X - gap - noteW, y, noteW, noteH);
            int x = System.Math.Max(Margin, System.Math.Min(screenW - Margin - noteW, panel.X + panel.W / 2 - noteW / 2));
            return new UiRect(x, System.Math.Max(Margin, panel.Y - gap - noteH), noteW, noteH);
        }

        public static UiRect BottomBar(int screenW, int screenH)
        {
            return new UiRect(Margin, screenH - Margin - FooterHeight, screenW - Margin * 2, FooterHeight);
        }
    }
}
