// 역할: 공연 테스트 창과 마을 무대 창(공연 탭)이 같이 쓰는 칸 배치. 왼쪽 액자 = 곡, 가운데 풀밭 = 편성과 라비 다섯, 오른쪽 액자 = 난이도·키 수·속도·도움과 도전·시작. 단위는 논리 픽셀.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandPickBoard가 쓰고, BandTestLayoutTests가 16:9·16:10·21:9에서 겹침·넘침을 검사한다.
namespace BrambleSong.Logic
{
    public sealed class BandTestLayout
    {
        /// <summary>시안 고르기: 0 단추의 숫자만, 1 나뭇잎 줄, 2 음표 줄.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly int MarkStyle = 0;
        public const int Recents = 3, Seats = 5, Chips = 4, KeyChips = 3;
        private const int Edge = 22, Top = 30, Pad = 30, ChipH = 26, HeadH = 17, ArrowW = 26, RecentH = 84, PickH = 24, LevelH = 16, OffsetButtonH = 22, LevelHeadW = 64;

        public UiRect Left, Right;                       // 액자
        public UiRect SongHead, Art, Name, Tags, Change, RecentHead, RecentPick;
        public readonly UiRect[] Recent = new UiRect[Recents];
        public UiRect DifficultyHead, LevelBar, KeysHead, SpeedHead, HelpHead, Speed, Start;
        public UiRect OffsetHead, Offset, OffsetZero, OffsetTune; // 공연 테스트 창만: 소리 지연 보정(◀ 값 ▶, 0으로 되돌리기, 박자 맞춰 보기)
        public readonly UiRect[] Length = new UiRect[2]; // 짧게 · 전체
        public readonly UiRect[] Difficulty = new UiRect[Chips], Keys = new UiRect[KeyChips];
        public UiRect[] Switches;
        public UiRect Lineup, Combo;
        // 마을 무대 창에만 있는 칸: 탭 줄, 안내 쪽지들이 쌓이는 자리(간판·탭과 라비 머리 사이), 미리 듣기, 마치면 받는 것
        public UiRect Tabs, Guide, Preview, RewardHead;
        public readonly UiRect[] Reward = new UiRect[RewardLines];
        public const int RewardLines = 3, TabsY = 79, TabsH = 23;
        public readonly UiRect[] Seat = new UiRect[Seats], Labi = new UiRect[Seats], Plate = new UiRect[Seats];
        public int CenterX;

        /// <summary>switches = 켜고 끄는 줄 수. stage면 마을 무대 창: 편성 줄 대신 탭과 안내가 들어가고, 시작 단추 위에 받을 것을 적는다. seats = 열린 자리 수(가운데로 모아 세운다).</summary>
        public static BandTestLayout For(int w, int h, int switches, bool stage = false, int seats = Seats)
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
            o.Change = new UiRect(x, y, stage ? (iw - 4) / 2 : iw, 28);
            if (stage) o.Preview = new UiRect(o.Change.Right + 4, y, iw - o.Change.W - 4, 28);
            y += 36;
            o.RecentHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            int rw = (iw - 6 * (Recents - 1)) / Recents;
            for (int i = 0; i < Recents; i++) o.Recent[i] = new UiRect(x + i * (rw + 6), y, rw, RecentH);
            o.RecentPick = new UiRect(x, y + RecentH + 4, iw, PickH);

            x = o.Right.X + Pad;
            y = Top + Pad;
            // 난이도 단추는 두 줄(이름, 난이도 단계와 최고 기록). 소리 지연 보정이 있는 공연 테스트 창은 자리가 모자라 단계 막대를 제목 줄 오른쪽에 둔다.
            int diffH = stage && MarkStyle == 0 ? 52 : 32, levelH = stage && MarkStyle > 0 ? 4 + LevelH : 0, rewardH = stage ? HeadH + 3 + 16 * RewardLines : 0, offsetH = stage ? 0 : HeadH + 4 + ChipH + 4 + OffsetButtonH;
            int room = end - y - 4 * (HeadH + 4) - diffH - levelH - 2 * ChipH - rewardH - offsetH;
            bool low = !stage && room - 40 - 21 * switches < 5 * 8; // 낮은 화면(540)에서는 켜고 끄는 줄과 시작 단추를 조금 줄여 서로 겹치지 않게
            int step = low ? 19 : 21, startH = low ? 36 : 40;
            int gap = System.Math.Max(5, System.Math.Min(14, (room - startH - step * switches) / 5)); // 남는 높이를 묶음 사이에 나눈다
            o.DifficultyHead = new UiRect(x, y, stage || MarkStyle == 0 ? iw : LevelHeadW, HeadH);
            if (!stage && MarkStyle > 0) o.LevelBar = new UiRect(x + LevelHeadW + 6, y, iw - LevelHeadW - 6, LevelH);
            y += HeadH + 4;
            int cw = (iw - 9) / Chips;
            for (int i = 0; i < Chips; i++) o.Difficulty[i] = new UiRect(x + i * (cw + 3), y, cw, diffH);
            if (stage && MarkStyle > 0) o.LevelBar = new UiRect(x, y + diffH + 4, iw, LevelH);
            y += diffH + levelH + gap;
            o.KeysHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            int kw = (iw - 3 * (KeyChips - 1)) / KeyChips;
            for (int i = 0; i < KeyChips; i++) o.Keys[i] = new UiRect(x + i * (kw + 3), y, kw, ChipH);
            y += ChipH + gap;
            o.SpeedHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            o.Speed = new UiRect(x, y, iw, ChipH); y += ChipH + gap;
            if (!stage)
            {
                o.OffsetHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
                o.Offset = new UiRect(x, y, iw, ChipH); y += ChipH + 4;
                o.OffsetZero = new UiRect(x, y, (iw - 4) / 2, OffsetButtonH);
                o.OffsetTune = new UiRect(o.OffsetZero.Right + 4, y, iw - o.OffsetZero.W - 4, OffsetButtonH);
                y += OffsetButtonH + gap;
            }
            o.HelpHead = new UiRect(x, y, iw, HeadH); y += HeadH + 4;
            for (int i = 0; i < switches; i++, y += step) o.Switches[i] = new UiRect(x, y, iw, step - 1);
            o.Start = new UiRect(x, end - startH, iw, startH);
            if (stage)
            {
                y = end - startH - gap - rewardH;
                o.RewardHead = new UiRect(x, y, iw, HeadH); y += HeadH + 3;
                for (int i = 0; i < RewardLines; i++) o.Reward[i] = new UiRect(x, y + 16 * i, iw, 16);
            }

            // 가운데: 앞줄 셋(양 끝과 가운데), 뒷줄 둘(그 사이). 발 높이는 배경 풀밭에 맞춰 화면 높이에 비례한다.
            int gx = o.Left.Right + 14, gw = o.Right.X - 14 - gx, unit = System.Math.Min(stage ? 124 : 115, gw / seats) / 2 * 2, plateY = bottom - 34;
            // 자리 간격은 짝수로: 자리가 넷이면 반 칸씩 밀려서, 홀수면 이웃 자리와 1칸 겹친다
            o.CenterX = w / 2;
            int lw = System.Math.Min(gw, 380);
            o.Lineup = new UiRect(o.CenterX - lw / 2, 84, lw, ChipH);
            o.Combo = new UiRect(o.CenterX - (lw - 2 * (ArrowW + 6)) / 2, o.Lineup.Bottom + 6, lw - 2 * (ArrowW + 6), 40);
            for (int i = 0; i < seats; i++)
            {
                bool back = i % 2 == 1;
                int cx = o.CenterX + (2 * i - (seats - 1)) * unit / 2, lh = (back ? 80 : 98) * h / 540;
                int foot = System.Math.Min(plateY - 8, (i == 2 ? 440 : back ? 392 : 432) * h / 540);
                o.Labi[i] = new UiRect(cx - unit / 2, foot - lh, unit, lh);
                o.Plate[i] = new UiRect(cx - unit / 2 + 2, plateY, unit - 4, 34);
                o.Seat[i] = new UiRect(cx - unit / 2, foot - lh, unit, plateY + 34 - foot + lh);
            }
            if (!stage) return o;
            o.Tabs = new UiRect(gx, TabsY, gw, TabsH);
            int top = o.Tabs.Bottom + 10, head = o.Labi[0].Y;
            for (int i = 1; i < seats; i++) head = System.Math.Min(head, o.Labi[i].Y);
            int guideW = System.Math.Min(gw, 400);
            o.Guide = new UiRect(o.CenterX - guideW / 2, top, guideW, head - 4 - top);
            return o;
        }

        /// <summary>무대 창의 다른 탭(연습·합주 보너스·기록 등)을 담는 큰 액자. 탭 줄은 공연 탭과 같은 자리에 있다.</summary>
        public static UiRect PageFrame(int w, int h)
        {
            int top = TabsY + TabsH + FinderLayout.FrameOut + 2, bottom = MenuLayout.BottomBar(w, h).Y - 6 - FinderLayout.FrameOut, fw = System.Math.Min(w - 2 * Edge, PageW);
            return new UiRect((w - fw) / 2, top, fw, bottom - top);
        }

        /// <summary>큰 액자 안쪽(내용이 들어가는 칸).</summary>
        public static UiRect PageInner(UiRect frame) { return new UiRect(frame.X + PagePadX, frame.Y + PagePadY, frame.W - 2 * PagePadX, frame.H - 2 * PagePadY); }

        private const int PageW = 696, PagePadX = 30, PagePadY = 21;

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
