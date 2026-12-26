// 역할: 떠돌이 상인 좌판 화면의 칸 배치(기둥, 상인, 판매대, 물건 셋, 차양, 오른쪽 액자).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). PeddlerStallView가 쓰고, PeddlerStallLayoutTests가 화면 비율마다 겹침·넘침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public sealed class PeddlerStallLayout
    {
        public const int Goods = PeddlerRules.OfferCount;
        private static readonly int[] GoodX = { 112, 300, 522 };

        public UiRect LeftPost, RightPost, Peddler, Counter, Awning, Coins, Note;
        /// <summary>물건 발치(판매대 윗면)의 가운데 x와 y.</summary>
        public readonly int[] FootX = new int[Goods];
        public int FootY, SignX, SignY;
        public readonly UiRect[] Hits = new UiRect[Goods], Prices = new UiRect[Goods];
        // 오른쪽 액자
        public UiRect Frame, Name, Picture, PictureSide, Line1, Line2, Price, Go, Hint;
        // 상인이 없는 날: 좌판에 매단 쪽지와 액자 안
        public UiRect Hanging, HangHead, HangBig, HangDay, AwayPicture, AwayHead, AwayBundle, AwayBundleText, AwayEgg, AwayEggText;
        public int StringTop;

        public static PeddlerStallLayout For(int w, int h)
        {
            var o = new PeddlerStallLayout();
            // 넓은 화면에서는 가운데 960칸 안에 모은다(공방·목장 화면과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.SignX = x + 317;
            o.SignY = y + 4;
            o.LeftPost = new UiRect(x + 40, y + 110, 18, 260);
            o.RightPost = new UiRect(x + 578, y + 110, 18, 260);
            o.Peddler = new UiRect(x + 190, y + 122, 260, 300);
            o.Counter = new UiRect(x, y + 346, 640, 150);
            o.Awning = new UiRect(x, y + 58, 640, 96);
            o.FootY = y + 354;
            for (int i = 0; i < Goods; i++)
            {
                o.FootX[i] = x + GoodX[i];
                o.Hits[i] = new UiRect(x + GoodX[i] - 70, y + 230, 140, 180);
                o.Prices[i] = new UiRect(x + GoodX[i] - 62, y + 380, 124, 28);
            }
            o.Note = new UiRect(x + 22, y + 488, 400, 34);

            o.Frame = new UiRect(x + 644, y + 62, 298, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            int fx = o.Frame.X + 29, fw = o.Frame.W - 58, fy = o.Frame.Y;
            o.Name = new UiRect(fx + 2, fy + 28, fw - 4, 28);
            o.Picture = new UiRect(fx + 14, fy + 76, 130, 134);
            o.PictureSide = new UiRect(o.Picture.Right + 6, fy + 122, 84, 88);
            o.Line1 = new UiRect(fx, fy + 226, fw, 22);
            o.Line2 = new UiRect(fx, fy + 248, fw, 20);
            o.Price = new UiRect(fx, fy + 282, fw, 36);
            o.Go = new UiRect(fx, fy + 342, fw, 48);
            o.Hint = new UiRect(fx, fy + 392, fw, 18);

            o.Hanging = new UiRect(x + 208, y + 184, 220, 124);
            o.StringTop = y + 126;
            o.HangHead = new UiRect(o.Hanging.X + 14, o.Hanging.Y + 14, 192, 20);
            o.HangBig = new UiRect(o.Hanging.X + 14, o.Hanging.Y + 38, 192, 44);
            o.HangDay = new UiRect(o.Hanging.X + 14, o.Hanging.Y + 88, 192, 20);
            o.AwayPicture = new UiRect(fx + 20, fy + 66, fw - 40, 190);
            o.AwayHead = new UiRect(fx, fy + 272, fw, 17);
            o.AwayBundle = new UiRect(fx + 34, fy + 304, 60, 56);
            o.AwayBundleText = new UiRect(fx + 2, fy + 366, 116, 20);
            o.AwayEgg = new UiRect(fx + fw - 94, fy + 304, 60, 56);
            o.AwayEggText = new UiRect(fx + fw - 118, fy + 366, 116, 20);
            return o;
        }
    }
}
