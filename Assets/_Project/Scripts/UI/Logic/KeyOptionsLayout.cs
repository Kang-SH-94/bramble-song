// 역할: 옵션 "조작" 탭의 칸 자리. 왼쪽은 노트 길 그림(줄마다 키 하나), 오른쪽은 나머지 키를 묶음 제목(걷기·서식지·창 열기)으로 나눈 두 줄.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). KeyOptionsBoard가 그리고 OptionsScreen이 누름을 물을 때 쓴다. 테스트 KeyOptionsLayoutTests.
// 왜: 노트 키를 "내려오는 가락" 같은 이름으로 늘어놓으면 어느 줄의 키인지 알 수 없다. 공연과 같은 자리에 놓고 그 줄을 눌러 고르게 한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum KeyOptionKind { KeyCount = 0, Lane = 1, Row = 2 }

    public sealed class KeyOptionsLayout
    {
        public const int PictureWidth = 370, CountHeight = 22, CountButtonWidth = 60, CapWidth = 50;
        private const int Gap = 14, ColumnGap = 12, RowHeight = 22, PictureTop = 26;

        /// <summary>고를 수 있는 칸 하나.</summary>
        public struct Item
        {
            public KeyOptionKind Kind;
            /// <summary>줄이면 왼쪽부터의 번호, 목록이면 부르는 쪽이 넘긴 번호.</summary>
            public int Index;
            public UiRect Rect;
        }

        /// <summary>묶음 제목 하나(누를 수 없다).</summary>
        public struct Heading
        {
            public int Group;
            public UiRect Rect;
        }

        public UiRect Picture, CountTitle;
        public readonly List<Item> Items = new List<Item>();
        public readonly List<Heading> Headings = new List<Heading>();
        /// <summary>길 그림의 설계 1픽셀이 논리 픽셀로 얼마인지. 키 수를 바꿔도 같은 크기라 길이 커졌다 작아졌다 하지 않는다.</summary>
        public float RoadScale;

        private UiRect rows;

        /// <summary>groups[i] = 오른쪽 목록 i번째 칸의 묶음 번호(같은 묶음끼리 이어져 있어야 한다). 묶음 breakBefore부터 오른쪽 열에 놓는다.</summary>
        public static KeyOptionsLayout Build(UiRect rows, int keyCount, IList<int> groups, int breakBefore)
        {
            var l = new KeyOptionsLayout { rows = rows };
            l.CountTitle = new UiRect(rows.X + 4, rows.Y, PictureWidth - 3 * (CountButtonWidth + 4) - 8, CountHeight);
            l.Picture = new UiRect(rows.X, rows.Y + PictureTop, PictureWidth, rows.H - PictureTop);
            float bottom = RhythmRoad.ScaleAtY(RhythmRoad.DesignHeight);
            l.RoadScale = Math.Min(l.Picture.H / RhythmRoad.DesignHeight, (PictureWidth - 4) / (2 * RhythmRoad.OuterHalf(8) * bottom));

            l.Items.Add(new Item { Kind = KeyOptionKind.KeyCount, Rect = new UiRect(rows.X + PictureWidth - 3 * (CountButtonWidth + 4), rows.Y, 3 * (CountButtonWidth + 4), CountHeight) });
            for (int i = 0; i < keyCount; i++)
            {
                var cap = l.LaneCap(keyCount, i);
                l.Items.Add(new Item { Kind = KeyOptionKind.Lane, Index = i, Rect = new UiRect(cap.X, l.Picture.Y, cap.W, l.Picture.H) });
            }

            int x = rows.X + PictureWidth + Gap, w = (rows.Right - x - ColumnGap) / 2, y = rows.Y, last = -1;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i] != last)
                {
                    if (groups[i] == breakBefore) { x += w + ColumnGap; y = rows.Y; }
                    last = groups[i];
                    l.Headings.Add(new Heading { Group = last, Rect = new UiRect(x, y, w, RowHeight - 2) });
                    y += RowHeight;
                }
                l.Items.Add(new Item { Kind = KeyOptionKind.Row, Index = i, Rect = new UiRect(x, y, w, RowHeight - 2) });
                y += RowHeight;
            }
            return l;
        }

        /// <summary>줄 아래 키 판 자리. 공연과 같은 자리(RhythmRoad)이고, 글자가 들어가게 높이만 조금 키운다.</summary>
        public UiRect LaneCap(int keyCount, int lane)
        {
            float k = RhythmRoad.ScaleAtY(RhythmRoad.KeyY) * RoadScale, center = Picture.X + Picture.W / 2f + RhythmRoad.LaneOffset(keyCount, lane) * k;
            int w = Math.Min(CapWidth, (int)(RhythmRoad.LaneWidth(keyCount) * k) - 3), h = 24;
            return new UiRect((int)Math.Round(center - w / 2f), Picture.Bottom - h - 7, w, h);
        }

        /// <summary>키 수 단추(0 = 4키, 1 = 6키, 2 = 8키).</summary>
        public UiRect CountButton(int i)
        {
            var r = Items[0].Rect;
            return new UiRect(r.X + 4 + i * (CountButtonWidth + 4), r.Y, CountButtonWidth, r.H - 2);
        }

        /// <summary>방향키로 옮길 때 다음 칸. 그쪽에 칸이 없으면 -1. 그 방향으로 가까우면서 옆으로 덜 벗어난 칸을 고른다.</summary>
        public int Next(int from, int dx, int dy)
        {
            if (from < 0 || from >= Items.Count) return -1;
            var a = Items[from].Rect;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Items.Count; i++)
            {
                if (i == from) continue;
                var b = Items[i].Rect;
                float ahead = dx != 0 ? dx * (Center(b.X, b.W) - Center(a.X, a.W)) : dy * (Center(b.Y, b.H) - Center(a.Y, a.H));
                if (ahead < 1) continue;
                float aside = dx != 0 ? Apart(a.Y, a.Bottom, b.Y, b.Bottom) : Apart(a.X, a.Right, b.X, b.Right);
                if (dy != 0 && aside > 0 && (a.X >= Picture.Right || b.X >= Picture.Right)) continue; // 위아래는 같은 열 안에서만(그림 열은 키 수 단추와 줄이 한 열)
                float score = ahead + aside * 4 + (aside > 0 ? 1000 : 0); // 나란히 놓인 칸이 있으면 그쪽이 먼저
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        private static float Center(int at, int size) { return at + size / 2f; }

        /// <summary>두 구간이 떨어진 거리(겹치면 0).</summary>
        private static float Apart(int a0, int a1, int b0, int b1) { return Math.Max(0, Math.Max(b0 - a1, a0 - b1)); }
    }
}
