// 역할: 옷장 화면(화면 전체)의 칸 배치. 왼쪽 = 의상 목록(두 줄, 여섯 벌이 넘으면 굴림), 가운데 = 고른 의상의 큰 일러스트, 오른쪽 = 이름·게임 속 모습·색·사기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). WardrobeSection이 쓰고, WardrobeLayoutTests가 여러 화면 비율과 의상 수에서 겹침·넘침을 검사한다.
// 왜 목록이 굴러가나: 의상은 계속 늘어난다. 다 늘어놓지 않고 여섯 벌씩 보이게 하면 몇 벌이 되어도 같은 모습이다(사용자가 고른 배치).
namespace BrambleSong.Logic
{
    public sealed class WardrobeLayout
    {
        public const int Columns = 2, VisibleRows = 3, VisibleCards = Columns * VisibleRows;
        private const int CardW = 112, CardH = 126, GapX = 8, GapY = 6, HeadH = 17;
        private const int LeftW = 286, RightW = 306, RightH = 436, Pad = 26, LabelW = 52, SwatchH = 24, SwatchStep = 31;

        public UiRect Left, ListHead, Track, Thumb;           // 왼쪽 액자와 굴림 막대
        public readonly UiRect[] Cards = new UiRect[VisibleCards];
        public int First, Shown;                              // 맨 위 왼쪽 카드의 의상 번호, 지금 보이는 카드 수
        public int StandX, StandFoot, StandH;                 // 큰 일러스트의 가운데, 발 끝, 키
        public UiRect Threads, Right, Name, About, LookHead, Look, InfoHead, Message, Action, Reset, Buy;
        public readonly UiRect[] PartLabel = new UiRect[WardrobeRules.PartCount];
        public readonly UiRect[,] Swatch = new UiRect[WardrobeRules.PartCount, WardrobeRules.ColorsPerPart];
        public readonly UiRect[] Items = new UiRect[3];       // 의상에 든 것 두 줄과 "색이 정해진 의상" 한 줄

        public static int Rows(int count) { return (count + Columns - 1) / Columns; }

        /// <summary>굴릴 수 있는 맨 위 줄 번호. 넘치지 않으면 0.</summary>
        public static int ClampTop(int row, int count)
        {
            return System.Math.Max(0, System.Math.Min(row, Rows(count) - VisibleRows));
        }

        /// <summary>그 의상이 보이게 하는 맨 위 줄(이미 보이면 그대로).</summary>
        public static int TopFor(int set, int top, int count)
        {
            int row = set / Columns;
            if (row < top) top = row;
            else if (row >= top + VisibleRows) top = row - VisibleRows + 1;
            return ClampTop(top, count);
        }

        /// <summary>굴림 막대의 그 높이를 눌렀을 때 맨 위 줄(손잡이 가운데가 누른 곳에 오게).</summary>
        public int TopAt(float y, int count)
        {
            int rows = Rows(count);
            return ClampTop((int)System.Math.Round((y - Track.Y) / Track.H * rows - VisibleRows / 2f), count);
        }

        public static WardrobeLayout For(int w, int h, int count, int topRow)
        {
            var o = new WardrobeLayout();
            // 넓은 화면에서는 세 칸이 서로 멀어지지 않게 가운데 960칸 안에 모은다
            int side = System.Math.Max(0, (w - 960) / 2) + (w < 950 ? 14 : 26), dy = (h - 540) / 2;
            int rows = System.Math.Min(VisibleRows, Rows(count));
            bool scroll = Rows(count) > VisibleRows;

            o.Left = new UiRect(side, 34 + dy, LeftW, 56 + rows * (CardH + GapY) + 18);
            o.ListHead = new UiRect(o.Left.X + 24, o.Left.Y + 28, LeftW - 48, HeadH);
            int x0 = o.Left.X + (scroll ? 21 : 27), y0 = o.Left.Y + 52;
            topRow = ClampTop(topRow, count);
            o.First = topRow * Columns;
            o.Shown = System.Math.Min(VisibleCards, count - o.First);
            for (int i = 0; i < o.Shown; i++) o.Cards[i] = new UiRect(x0 + i % Columns * (CardW + GapX), y0 + i / Columns * (CardH + GapY), CardW, CardH);
            if (scroll)
            {
                o.Track = new UiRect(o.Left.Right - 29, y0, 8, VisibleRows * (CardH + GapY) - GapY);
                int th = o.Track.H * VisibleRows / Rows(count);
                o.Thumb = new UiRect(o.Track.X, o.Track.Y + (o.Track.H - th) * topRow / (Rows(count) - VisibleRows), o.Track.W, th);
            }

            o.Right = new UiRect(w - side - RightW, 56 + dy, RightW, RightH);
            o.Threads = new UiRect(o.Right.X, 14 + dy, RightW, 26);
            int x = o.Right.X + Pad, iw = RightW - 2 * Pad, y = o.Right.Y;
            o.Name = new UiRect(x, y + 28, iw, 28);
            o.About = new UiRect(x, y + 57, iw, 17);
            o.LookHead = new UiRect(x, y + 84, iw, HeadH);
            o.Look = new UiRect(x, y + 105, iw, 118);
            o.InfoHead = new UiRect(x, y + 234, iw, HeadH);
            int cw = (iw - LabelW) / WardrobeRules.ColorsPerPart;
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                int py = y + 256 + p * SwatchStep;
                o.PartLabel[p] = new UiRect(x, py, LabelW - 4, SwatchH);
                for (int c = 0; c < WardrobeRules.ColorsPerPart; c++) o.Swatch[p, c] = new UiRect(x + LabelW + c * cw + 3, py, cw - 5, SwatchH);
            }
            for (int i = 0; i < o.Items.Length; i++) o.Items[i] = new UiRect(x, y + 256 + i * 21, iw, 18);
            o.Message = new UiRect(x, y + 347, iw, 17);
            o.Action = new UiRect(x, y + 368, iw, 42);
            o.Reset = new UiRect(x, y + 374, 84, 30);
            o.Buy = new UiRect(x + 90, y + 368, iw - 90, 42);

            o.StandX = (o.Left.Right + o.Right.X) / 2;
            o.StandFoot = 520 + dy;
            o.StandH = 446;
            return o;
        }
    }
}
