// 역할: 마중 자리 초대 창의 배치. 가운데 960x540 칸 안에 두어 어느 화면 비율에서도 잘리지 않는다.
// 붙이는 곳: 없음(엔진 없는 계산). WelcomePicker가 읽고, WelcomeLayoutTests가 겹침과 잘림을 본다.
namespace BrambleSong.Logic
{
    public sealed class WelcomeLayout
    {
        public const int Columns = 4, Rows = 3, PageSize = Columns * Rows, CostCells = 6;

        public UiRect Frame, Title, Slots, Close, Sub, Prev, Next, PageText;
        public readonly UiRect[] Card = new UiRect[PageSize];
        // 오른쪽: 고른 라비
        public UiRect Side, Picture, Name, Grade, Where, When, CostHead, Lumi, LumiNote, Message, Go;
        public readonly UiRect[] Cost = new UiRect[CostCells];

        public static WelcomeLayout For(int w, int h)
        {
            var o = new WelcomeLayout();
            int x = (w - 960) / 2, y = (h - 540) / 2;
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            o.Frame = new UiRect(x + 45, y + 34, 870, 462);
            o.Title = new UiRect(x + 95, y + 65, 520, 28);
            o.Slots = new UiRect(x + 625, y + 67, 140, 24);
            o.Close = new UiRect(x + 780, y + 65, 86, 28);
            o.Sub = new UiRect(x + 95, y + 96, 770, 18);
            for (int i = 0; i < PageSize; i++) o.Card[i] = new UiRect(x + 95 + i % Columns * 110, y + 120 + i / Columns * 106, 102, 98);
            o.Prev = new UiRect(x + 95, y + 440, 34, 26);
            o.PageText = new UiRect(x + 135, y + 440, 352, 26);
            o.Next = new UiRect(x + 493, y + 440, 34, 26);

            int sx = x + 547, sw = 320;
            o.Side = new UiRect(sx, y + 120, sw, 350);
            o.Picture = new UiRect(sx + 10, y + 128, 92, 92);
            o.Name = new UiRect(sx + 112, y + 128, sw - 122, 24);
            o.Grade = new UiRect(sx + 112, y + 154, sw - 122, 16);
            o.Where = new UiRect(sx + 112, y + 176, sw - 122, 18);
            o.When = new UiRect(sx + 112, y + 198, sw - 122, 18);
            o.CostHead = new UiRect(sx + 10, y + 228, sw - 20, 17);
            for (int i = 0; i < CostCells; i++) o.Cost[i] = new UiRect(sx + 10 + i % 3 * 101, y + 249 + i / 3 * 37, 98, 34);
            o.Lumi = new UiRect(sx + 14, y + 328, sw - 28, 20);
            o.LumiNote = new UiRect(sx + 14, y + 348, sw - 28, 18);
            o.Message = new UiRect(sx + 10, y + 372, sw - 20, 46);
            o.Go = new UiRect(sx + 45, y + 421, 230, 42);
            return o;
        }
    }
}
