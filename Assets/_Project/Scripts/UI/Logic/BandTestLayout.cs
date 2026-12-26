// 역할: 공연 테스트 창의 칸 배치. 왼쪽 액자 = 곡, 가운데 풀밭 = 편성과 라비 다섯, 오른쪽 액자 = 난이도·키 수·속도·도움과 도전·시작. 단위는 논리 픽셀.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandTestScreen이 쓰고, BandTestLayoutTests가 16:9·16:10·21:9에서 겹침·넘침을 검사한다.
namespace BrambleSong.Logic
{
    public sealed class BandTestLayout
    {
        public const int Recents = 3, Seats = 5, Chips = 4, KeyChips = 3;
        private const int Edge = 22, Top = 30, Pad = 30, ChipH = 26, HeadH = 17, ArrowW = 26, RecentH = 84, PickH = 24;

        public UiRect Left, Right;                       // 액자
        public UiRect SongHead, Art, Name, Tags, Change, RecentHead, RecentPick;
        public readonly UiRect[] Recent = new UiRect[Recents];
        public UiRect DifficultyHead, KeysHead, SpeedHead, HelpHead, Speed, Start;
        public readonly UiRect[] Length = new UiRect[2]; // 짧게 · 전체
        public readonly UiRect[] Difficulty = new UiRect[Chips], Keys = new UiRect[KeyChips];
        public UiRect[] Switches;
        public UiRect Lineup, Combo;
        public readonly UiRect[] Seat = new UiRect[Seats], Labi = new UiRect[Seats], Plate = new UiRect[Seats];
        public int CenterX;

        /// <summary>switches = 켜고 끄는 줄 수(자동 연주 + 도전).</summary>
        public static BandTestLayout For(int w, int h, int switches)
        {
            var o = new BandTestLayout { Switches = new UiRect[switches] };
            int bottom = MenuLayout.BottomBar(w, h).Y - 6 - FinderLayout.FrameOut, frameW = w < 950 ? 238 : 258;
            o.Left = new UiRect(Edge, Top, frameW, bottom - Top);
            o.Right = new UiRect(w - Edge - frameW, Top, frameW, bottom - Top);

            int x = o.Left.X + Pad, y = Top + Pad, iw = frameW - 2 * Pad, end = bottom - Pad;
            o.SongHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            const int below = 5 + 26 + 20 + ChipH + 5 + 28 + 8 + HeadH + 4 + RecentH + 4 + PickH; // 그림 아래에 올 것들의 높이
            int artH = System.Math.Min(190, end - y - below);
            o.Art = new UiRect(x, y, iw, artH); y += artH + 5;
            o.Name = new UiRect(x, y, iw, 26); y += 26;
            o.Tags = new UiRect(x, y, iw, 16); y += 20;
            for (int i = 0; i < o.Length.Length; i++) o.Length[i] = new UiRect(x + i * ((iw - 4) / 2 + 4), y, (iw - 4) / 2, ChipH);
            y += ChipH + 5;
            o.Change = new UiRect(x, y, iw, 28); y += 36;
            o.RecentHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            int rw = (iw - 6 * (Recents - 1)) / Recents;
            for (int i = 0; i < Recents; i++) o.Recent[i] = new UiRect(x + i * (rw + 6), y, rw, RecentH);
            o.RecentPick = new UiRect(x, y + RecentH + 4, iw, PickH);

            x = o.Right.X + Pad;
            y = Top + Pad;
            int gap = System.Math.Max(6, System.Math.Min(14, (end - y - 4 * (HeadH + 4) - 3 * ChipH - 21 * switches - 44) / 4)); // 남는 높이를 묶음 사이에 나눈다
            o.DifficultyHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            int cw = (iw - 9) / Chips;
            for (int i = 0; i < Chips; i++) o.Difficulty[i] = new UiRect(x + i * (cw + 3), y, cw, ChipH);
            y += ChipH + gap;
            o.KeysHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            int kw = (iw - 3 * (KeyChips - 1)) / KeyChips;
            for (int i = 0; i < KeyChips; i++) o.Keys[i] = new UiRect(x + i * (kw + 3), y, kw, ChipH);
            y += ChipH + gap;
            o.SpeedHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            o.Speed = new UiRect(x, y, iw, ChipH); y += ChipH + gap;
            o.HelpHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            for (int i = 0; i < switches; i++, y += 21) o.Switches[i] = new UiRect(x, y, iw, 20);
            o.Start = new UiRect(x, end - 44, iw, 44);

            // 가운데: 앞줄 셋(양 끝과 가운데), 뒷줄 둘(그 사이). 발 높이는 배경 풀밭에 맞춰 화면 높이에 비례한다.
            int gx = o.Left.Right + 14, gw = o.Right.X - 14 - gx, unit = System.Math.Min(115, gw / Seats), plateY = bottom - 34;
            o.CenterX = w / 2;
            int lw = System.Math.Min(gw, 380);
            o.Lineup = new UiRect(o.CenterX - lw / 2, 84, lw, ChipH);
            o.Combo = new UiRect(o.CenterX - (lw - 2 * (ArrowW + 6)) / 2, o.Lineup.Bottom + 6, lw - 2 * (ArrowW + 6), 40);
            for (int i = 0; i < Seats; i++)
            {
                bool back = i % 2 == 1;
                int cx = o.CenterX + (i - 2) * unit, lh = (back ? 80 : 98) * h / 540;
                int foot = System.Math.Min(plateY - 8, (i == 2 ? 440 : back ? 392 : 432) * h / 540);
                o.Labi[i] = new UiRect(cx - unit / 2, foot - lh, unit, lh);
                o.Plate[i] = new UiRect(cx - unit / 2 + 2, plateY, unit - 4, 34);
                o.Seat[i] = new UiRect(cx - unit / 2, foot - lh, unit, plateY + 34 - foot + lh);
            }
            return o;
        }

        /// <summary>◀ 값 ▶ 줄의 양 끝 단추.</summary>
        public static UiRect LeftArrow(UiRect row) { return new UiRect(row.X, row.Y, ArrowW, row.H); }
        public static UiRect RightArrow(UiRect row) { return new UiRect(row.Right - ArrowW, row.Y, ArrowW, row.H); }
        public static UiRect Value(UiRect row) { return new UiRect(row.X + ArrowW + 6, row.Y, row.W - 2 * ArrowW - 12, row.H); }

        /// <summary>한 줄 단추들 가운데 누른 것. 사이를 눌렀으면 -1.</summary>
        public static int Hit(UiRect[] chips, float x, float y)
        {
            for (int i = 0; i < chips.Length; i++) if (chips[i].Contains(x, y)) return i;
            return -1;
        }
    }
}
