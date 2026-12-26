// 역할: 오늘의 노래 화면(고르기 창, 부르기 화면, 결과 창)의 배치. 가운데 960x540 칸 안에 두어 어느 화면 비율에서도 잘리지 않는다.
// 붙이는 곳: 없음(엔진 없는 계산). TodaySongPicker와 TodaySongStage가 읽고, TodaySongLayoutTests가 겹침과 잘림을 본다.

namespace BrambleSong.Logic
{
    public sealed class TodaySongLayout
    {
        public const int Cards = 4;

        // 고르기 창
        public UiRect Frame, Title, Sub, Go, Orgel, OrgelNote, Close;
        public readonly UiRect[] Card = new UiRect[Cards];

        // 부르기 화면
        public UiRect Score, Art, Play, Name, Quit, How, Try, Keys, Shepherd;

        // 시범이 끝났을 때 창과 결과 창
        public UiRect End, EndTitle, EndAgain, EndTry;
        public UiRect Result, ResultTitle, ResultCard, ResultDay, ResultCoins, ResultSame, ResultBack;

        public static TodaySongLayout For(int w, int h)
        {
            var o = new TodaySongLayout();
            int x = (w - 960) / 2, y = (h - 540) / 2;
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            o.Frame = new UiRect(x + 45, y + 40, 870, 446);
            o.Title = new UiRect(x + 95, y + 72, 670, 28);
            o.Sub = new UiRect(x + 95, y + 104, 770, 18);
            for (int i = 0; i < Cards; i++) o.Card[i] = new UiRect(x + 95 + i * 194, y + 132, 180, 226);
            o.Go = new UiRect(x + 265, y + 384, 230, 44);
            o.Orgel = new UiRect(x + 515, y + 388, 240, 34);
            o.OrgelNote = new UiRect(x + 515, y + 426, 240, 18);
            o.Close = new UiRect(x + 780, y + 70, 86, 28);

            o.Score = new UiRect(x + 250, y + 30, 690, 410);
            o.Art = new UiRect(x + 266, y + 58, 658, 364);
            o.Play = new UiRect(x + 296, y + 88, 598, 306);
            o.Name = new UiRect(x + 20, y + 15, 215, 36);
            o.Quit = new UiRect(x + 20, y + 60, 104, 30);
            o.How = new UiRect(x + 131, y + 60, 104, 30);
            o.Try = new UiRect(x + 20, y + 98, 215, 40);
            o.Keys = new UiRect(x + 250, y + 458, 690, 66);
            o.Shepherd = new UiRect(x + 30, y + 190, 200, 340);

            o.End = new UiRect(x + 370, y + 145, 450, 200);
            o.EndTitle = new UiRect(x + 395, y + 188, 400, 30);
            o.EndAgain = new UiRect(x + 405, y + 256, 180, 34);
            o.EndTry = new UiRect(x + 605, y + 252, 180, 42);

            o.Result = new UiRect(x + 280, y + 90, 520, 356);
            o.ResultTitle = new UiRect(x + 310, y + 132, 460, 36);
            o.ResultCard = new UiRect(x + 330, y + 182, 420, 94);
            o.ResultDay = new UiRect(x + 330, y + 288, 420, 18);
            o.ResultCoins = new UiRect(x + 330, y + 310, 420, 24);
            o.ResultSame = new UiRect(x + 330, y + 336, 420, 18);
            o.ResultBack = new UiRect(x + 435, y + 366, 210, 44);
            return o;
        }
    }
}
