// 역할: 부화장 화면(나무 선반의 둥지와 새끼 + 짝짓기 액자)의 칸 배치.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). NurseryShelfView가 쓰고, NurseryLayoutTests가 여러 화면 비율에서 겹침·넘침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public sealed class NurseryLayout
    {
        public const int Nests = LabiGrowthRules.MaxEggs;
        public const int CardColumns = 4, CardsPerPage = 8, RowsPerPage = 4;
        /// <summary>새끼는 세 마리까지 크게, 여섯 마리까지 작게 한 줄에 선다. 더 많으면 넘겨 본다.</summary>
        public const int BigKids = 3, KidsPerPage = 6;
        public const int BoardH = 20;

        public int SignX, SignY;
        public UiRect Cabinet, EggHead, EggMore, EggBoard, KidHead, KidNote, KidPager, KidEmpty, KidBoard;
        public readonly UiRect[] NestAt = new UiRect[Nests], EggTags = new UiRect[Nests];
        public UiRect Grow, Coins, Frame, Title, Heart, Gain, PickHead, PickPager, ListHead, ListPager, ListBack, Go;
        /// <summary>부모 두 칸: 0 = 수컷, 1 = 암컷.</summary>
        public readonly UiRect[] Parents = new UiRect[2], ParentPictures = new UiRect[2], ParentNames = new UiRect[2], ParentStats = new UiRect[2], Swaps = new UiRect[2];
        public readonly UiRect[] Cards = new UiRect[CardsPerPage], Rows = new UiRect[RowsPerPage];

        public static NurseryLayout For(int w, int h)
        {
            var o = new NurseryLayout();
            // 넓은 화면에서는 선반과 액자가 멀어지지 않게 가운데 960칸 안에 모은다(오두막 상점과 같다)
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.Cabinet = new UiRect(x + 30, y + 74, 522, 422);
            o.SignX = x + 291;
            o.SignY = y + 2;
            o.EggHead = new UiRect(x + 44, y + 80, 200, 20);
            o.EggMore = new UiRect(x + 300, y + 80, 240, 20);
            o.EggBoard = new UiRect(x + 20, y + 222, 542, BoardH);
            for (int i = 0; i < Nests; i++)
            {
                int cx = o.SignX + (i - 1) * 172;
                o.NestAt[i] = new UiRect(cx - 78, o.EggBoard.Y - 62, 156, 63);
                o.EggTags[i] = new UiRect(cx - 82, o.EggBoard.Y + 3, 164, 36); // 선반 턱에 걸린 이름표: 알마다 하나
            }
            o.KidHead = new UiRect(x + 44, y + 268, 190, 20);
            o.KidNote = new UiRect(x + 240, y + 268, 300, 20);
            o.KidPager = new UiRect(x + 428, y + 266, 112, 24);
            o.KidBoard = new UiRect(x + 20, y + 446, 542, BoardH);
            o.KidEmpty = new UiRect(x + 60, y + 356, 462, 22);

            o.Grow = new UiRect(x + 8, y + 14, 138, 32);
            o.Frame = new UiRect(x + 576, y + 58, 370, 432);
            o.Coins = new UiRect(o.Frame.Right - 98, y + 14, 108, 28);
            int fx = o.Frame.X + 27, fw = 316;
            o.Title = new UiRect(fx + 60, y + 84, fw - 120, 26);
            for (int i = 0; i < 2; i++)
            {
                int px = fx + i * 166;
                o.Parents[i] = new UiRect(px, y + 114, 150, 134);
                o.ParentPictures[i] = new UiRect(px + 15, y + 120, 120, 62);
                o.ParentNames[i] = new UiRect(px + 8, y + 184, 134, 18);
                o.ParentStats[i] = new UiRect(px + 8, y + 202, 134, 16);
                o.Swaps[i] = new UiRect(px + 25, y + 219, 100, 24);
            }
            o.Heart = new UiRect(fx + fw / 2 - 12, y + 150, 24, 24);
            o.Gain = new UiRect(fx, y + 251, fw, 20);
            o.PickHead = new UiRect(fx, y + 275, 190, 20);
            o.PickPager = new UiRect(fx + fw - 112, y + 273, 112, 24);
            o.ListHead = new UiRect(fx, y + 275, 96, 20);
            o.ListPager = new UiRect(fx + 98, y + 273, 104, 24);
            o.ListBack = new UiRect(fx + fw - 112, y + 273, 112, 24);
            for (int i = 0; i < CardsPerPage; i++) o.Cards[i] = new UiRect(fx + i % CardColumns * 80, y + 300 + i / CardColumns * 60, 76, 57);
            for (int i = 0; i < RowsPerPage; i++) o.Rows[i] = new UiRect(fx, y + 300 + i * 30, fw, 28);
            o.Go = new UiRect(fx + 8, y + 423, fw - 16, 42);
            return o;
        }

        /// <summary>선반에 선 새끼 한 마리의 그림 칸(발이 선반에 닿는다). count = 이번 장에 보이는 수.</summary>
        public UiRect Kid(int i, int count)
        {
            bool big = count <= BigKids;
            int step = big ? 172 : 86, size = big ? 108 : 78, tall = big ? 98 : 72;
            int cx = SignX + (int)Math.Round((i - (count - 1) / 2f) * step);
            return new UiRect(cx - size / 2, KidBoard.Y + 1 - tall, size, tall);
        }

        /// <summary>그 새끼의 이름표(암수, 자란 만큼 찬 점, 남은 밤).</summary>
        public UiRect KidTag(int i, int count)
        {
            var k = Kid(i, count);
            int w = count <= BigKids ? 164 : 82;
            return new UiRect(k.X + k.W / 2 - w / 2, KidBoard.Y + 1, w, 18);
        }
    }
}
