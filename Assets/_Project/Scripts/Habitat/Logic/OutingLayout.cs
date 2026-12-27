// 역할: 나들이 채비 창의 배치. 가운데 960x540 칸 안에 두어 어느 화면 비율에서도 잘리지 않는다.
// 붙이는 곳: 없음(엔진 없는 계산). OutingPicker가 읽고, OutingLayoutTests가 겹침과 잘림을 본다.
namespace BrambleSong.Logic
{
    public sealed class OutingLayout
    {
        public const int Rows = 5, RowH = 56, RowGap = 4;

        public UiRect Frame, Title, Count, Close, Sub, Message;
        public readonly UiRect[] Row = new UiRect[Rows];

        public static OutingLayout For(int w, int h)
        {
            var o = new OutingLayout();
            int x = (w - 960) / 2, y = (h - 540) / 2;
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            o.Frame = new UiRect(x + 85, y + 30, 790, 468);
            o.Title = new UiRect(x + 135, y + 61, 400, 28);
            o.Count = new UiRect(x + 545, y + 63, 180, 24);
            o.Close = new UiRect(x + 740, y + 61, 86, 28);
            o.Sub = new UiRect(x + 135, y + 92, 691, 18);
            for (int i = 0; i < Rows; i++) o.Row[i] = new UiRect(x + 135, y + 116 + i * (RowH + RowGap), 691, RowH);
            o.Message = new UiRect(x + 139, y + 420, 683, 46);
            return o;
        }

        // 한 줄 안의 칸(줄 칸 기준)
        public static UiRect Picture(UiRect r) { return new UiRect(r.X + 10, r.Y + 3, 50, 50); }
        public static UiRect Name(UiRect r) { return new UiRect(r.X + 70, r.Y + 6, 390, 22); }
        public static UiRect Effect(UiRect r) { return new UiRect(r.X + 70, r.Y + 30, 390, 18); }
        public static UiRect Cost(UiRect r) { return new UiRect(r.X + 470, r.Y + 11, 112, 34); }
        public static UiRect Make(UiRect r) { return new UiRect(r.X + 592, r.Y + 4, 92, 23); }
        public static UiRect Take(UiRect r) { return new UiRect(r.X + 592, r.Y + 29, 92, 23); }
    }
}
