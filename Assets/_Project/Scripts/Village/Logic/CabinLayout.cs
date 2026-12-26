// 역할: 오두막 화면(달밤 + 목동 + 자고 내일로)과 상점 화면(나무 진열대 + 고른 물건 액자)의 칸 배치.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CabinRoomView·CabinShopView가 쓰고, CabinLayoutTests가 여러 화면 비율에서 겹침·넘침을 검사한다.
// 왜 달을 기준으로 놓나: 날짜와 "자고 내일로"가 달 안에 들어가야 자는 곳으로 읽힌다. 화면 비율이 바뀌면 배경이 커지며 달도 움직이므로, 글과 단추를 달 자리에서 잰다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>오두막 첫 화면.</summary>
    public sealed class CabinRoomLayout
    {
        // 배경 그림(moon.bytes)을 960×540에 맞췄을 때 달의 가운데와 반지름. 그림을 바꾸면 여기도 고친다.
        public const float MoonAtX = 384, MoonAtY = 177, MoonAtR = 200;

        public UiRect Back;                         // 배경 그림(화면보다 클 수 있다)
        public int MoonX, MoonY, MoonR;
        public int StandX, StandFoot, StandH;       // 목동 일러스트의 가운데, 발 끝, 키
        public UiRect Day, Left, Sleep, Note, Paper, Wardrobe, Shop, Dex;
        // 시간 보내기: 달 아래 종이 한 장(제목 줄 + 시간대 네 칸). 확인 쪽지는 누른 칸 바로 위에 둔다.
        public UiRect Rest, RestHead, RestNow, RestNote;
        public readonly UiRect[] RestSlots = new UiRect[CabinRestRules.SlotCount];

        public static CabinRoomLayout For(int w, int h)
        {
            var o = new CabinRoomLayout();
            float k = Math.Max(w / 960f, h / 540f);
            int bw = (int)Math.Ceiling(960 * k), bh = (int)Math.Ceiling(540 * k), side = Math.Max(0, (w - 960) / 2);
            // 달을 늘 같은 자리에 두고 싶지만 그림 가장자리가 화면 안으로 들어오면 안 된다.
            int offX = Clamp((int)Math.Round(MoonAtX * k) - (side + (int)MoonAtX), bw - w);
            int offY = Clamp((int)Math.Round(MoonAtY * k) - (int)MoonAtY, bh - h);
            o.Back = new UiRect(-offX, -offY, bw, bh);
            o.MoonX = (int)Math.Round(MoonAtX * k) - offX;
            o.MoonY = (int)Math.Round(MoonAtY * k) - offY;
            o.MoonR = (int)Math.Round(MoonAtR * k);

            o.Day = new UiRect(o.MoonX - 150, o.MoonY - 82, 300, 52);
            o.Left = new UiRect(o.MoonX - 140, o.MoonY - 26, 280, 20);
            o.Sleep = new UiRect(o.MoonX - 150, o.MoonY + 42, 300, 62);
            o.Note = new UiRect(o.MoonX - 150, o.Sleep.Bottom + 8, 300, 60);

            const int bh0 = 40;
            int by = h - 54;
            o.StandX = o.MoonX - 262;
            o.StandFoot = by - 6;
            o.StandH = 436;
            o.Wardrobe = new UiRect(o.StandX - 83, by, 166, bh0);
            o.Shop = new UiRect(o.MoonX - 84, by, 166, bh0);
            o.Dex = new UiRect(o.Shop.Right + 18, by, 166, bh0);
            o.Rest = new UiRect(o.MoonX - 163, by - 12 - 88, 326, 88);
            o.RestHead = new UiRect(o.Rest.X + 14, o.Rest.Y + 8, 120, 18);
            o.RestNow = new UiRect(o.RestHead.Right + 6, o.Rest.Y + 8, o.Rest.Right - 14 - o.RestHead.Right - 6, 18);
            for (int i = 0; i < o.RestSlots.Length; i++) o.RestSlots[i] = new UiRect(o.Rest.X + 12 + i * 76, o.Rest.Y + 31, 74, 46);
            o.RestNote = new UiRect(o.MoonX - 150, o.Rest.Y - 8 - 46, 300, 46);
            o.Paper = new UiRect(w - side - 34 - 250, 50 + (h - 540) / 2, 250, 100);
            return o;
        }

        private static int Clamp(int v, int max) { return Math.Max(0, Math.Min(v, max)); }
    }

    /// <summary>상점 화면. 물건 번호는 GearShopRules.Order 순서(0~8 = 세 줄 세 칸, 9 = 동료 칸).</summary>
    public sealed class CabinShopLayout
    {
        public const int Rows = 3, ItemCount = 11, ItemSize = 88, BoardH = 22;
        private const int RowStep = 142, ColStep = 150;

        public UiRect Cabinet, Coins, Frame, Name, Picture, Pips, Desc, Reason, Buy;
        public int SignX, SignY;
        public readonly UiRect[] Boards = new UiRect[Rows], Heads = new UiRect[Rows];
        public readonly UiRect[] Items = new UiRect[ItemCount], Tags = new UiRect[ItemCount], Hits = new UiRect[ItemCount];
        public UiRect SlotHead, InstrumentNote;

        public static CabinShopLayout For(int w, int h)
        {
            var o = new CabinShopLayout();
            // 넓은 화면에서는 진열대와 액자가 멀어지지 않게 가운데 960칸 안에 모은다
            int x = Math.Max(0, (w - 960) / 2), y = (h - 540) / 2;
            o.Cabinet = new UiRect(x + 34, y + 70, 620, 434);
            o.SignX = o.Cabinet.X + o.Cabinet.W / 2;
            o.SignY = y + 4;
            for (int r = 0; r < Rows; r++)
            {
                o.Boards[r] = new UiRect(x + 24, y + 188 + r * RowStep, 640, BoardH);
                o.Heads[r] = new UiRect(x + 48, o.Boards[r].Y - 112, 300, 18);
            }
            for (int i = 0; i < ItemCount; i++)
            {
                // 동료 칸은 한 갈래에 하나뿐이라 맨 윗줄 끝에, 노래 오르골은 연주 도구 줄 끝에 둔다
                int row = i < 9 ? i / 3 : i - 9, col = i < 9 ? i % 3 : 3;
                int cx = x + 118 + col * ColStep, by = o.Boards[row].Y;
                o.Items[i] = new UiRect(cx - ItemSize / 2, by - ItemSize, ItemSize, ItemSize);
                o.Tags[i] = new UiRect(cx - 72, by + 3, 144, 16);
                o.Hits[i] = new UiRect(cx - 72, by - 92, 144, 92 + BoardH);
            }
            o.SlotHead = new UiRect(o.Items[9].X - 28, o.Heads[0].Y, 144, 18);
            o.InstrumentNote = new UiRect(o.Items[9].X - 26, o.Boards[2].Y - 88, 140, 82);

            o.Frame = new UiRect(x + 680, y + 62, 254, 430);
            o.Coins = new UiRect(o.Frame.Right - 108, y + 14, 108, 28);
            int fx = o.Frame.X + 20, fw = o.Frame.W - 40, fy = o.Frame.Y;
            o.Name = new UiRect(fx + 10, fy + 26, fw - 20, 30);
            o.Picture = new UiRect(o.Frame.X + (o.Frame.W - 136) / 2, fy + 66, 136, 136);
            o.Pips = new UiRect(fx, fy + 212, fw, 18);
            o.Desc = new UiRect(fx + 12, fy + 238, fw - 24, 68);
            o.Reason = new UiRect(fx, fy + 322, fw, 18);
            o.Buy = new UiRect(fx, fy + 346, fw, 50);
            return o;
        }
    }
}
