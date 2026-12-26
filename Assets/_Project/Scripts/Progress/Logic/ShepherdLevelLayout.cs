// 역할: 목동 레벨 창(화면 전체) 배치. 왼쪽 위 = 고른 자리에 열리는 것, 오른쪽 위 = 목동 액자, 가운데 = 레벨 길, 아래 = 경험치 얻는 곳.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). ShepherdLevelScreen이 그릴 때 읽는다. 화면 비율마다 안 겹치는지는 ShepherdLevelLayoutTests가 본다.
using System;

namespace BrambleSong.Logic
{
    public sealed class ShepherdLevelLayout
    {
        public const int SourceCount = 6;
        public const int NodeSize = 66, NextSize = 92, ExtraSize = 40, ChipW = 46, ChipH = 20;
        private const int Column = 960;      // 넓은 화면(21:9)에서는 이 너비를 가운데에 둔다
        private const int First = 70, Pitch = 101, NextGap = 34, TailW = 136;

        public int SignX, SignY, PathY;
        public UiRect When, Name, Medal, Detail, DetailWide;
        public UiRect Frame, Portrait, Level, Bar, ToNext, Coin, Income, IncomeValue;
        /// <summary>길 위 자리 가운데 x. 창보다 길면 고른 자리가 보이게 이미 옮긴 값이다.</summary>
        public int[] NodeX;
        public UiRect Tail, ArrowLeft, ArrowRight;
        /// <summary>길이 화면보다 길어 옆으로 넘겨 봐야 하는지.</summary>
        public bool Pages;
        public readonly UiRect[] Sources = new UiRect[SourceCount];

        /// <summary>next = 크게 그릴 다음 자리(없으면 -1), selected = 지금 고른 자리.</summary>
        public static ShepherdLevelLayout For(int w, int h, int count, int next, int selected)
        {
            var o = new ShepherdLevelLayout();
            int x = (w - Column) / 2, down = h - 540; // 세로가 긴 화면에서는 아래 것들을 내려 사이를 벌린다
            int top = down / 4;
            o.SignX = x + 300; o.SignY = 2 + top / 2;
            o.When = new UiRect(x + 44, 80 + top, 480, 26);
            o.Name = new UiRect(x + 44, 106 + top, 480, 64);
            o.Medal = new UiRect(x + 46, 184 + top, 64, 64);
            o.Detail = new UiRect(x + 122, 200 + top, 402, 32);
            o.DetailWide = new UiRect(x + 44, 180 + top, 480, 32);

            o.Frame = new UiRect(x + 566, 38 + top, 372, 254);
            o.Portrait = new UiRect(o.Frame.X + 28, o.Frame.Y + 32, 112, 207); // 아래 끝 = 액자 안쪽 끝(공중에서 잘려 보이지 않게)
            int fx = o.Frame.X + 150, fw = 192;
            o.Level = new UiRect(fx, o.Frame.Y + 36, fw, 42);
            o.Bar = new UiRect(fx, o.Frame.Y + 88, fw, 16);
            o.ToNext = new UiRect(fx, o.Frame.Y + 110, fw, 26);
            o.Coin = new UiRect(fx, o.Frame.Y + 155, 24, 24);
            o.Income = new UiRect(fx + 32, o.Frame.Y + 148, fw - 32, 18);
            o.IncomeValue = new UiRect(fx + 32, o.Frame.Y + 166, fw - 32, 22);

            o.PathY = 350 + down * 3 / 5;
            o.NodeX = new int[count];
            int at = First;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) at += Pitch + (i == next || i - 1 == next ? NextGap : 0);
                o.NodeX[i] = at;
            }
            int tail = at + (next == count - 1 ? NextSize : NodeSize) / 2 + 12;
            int length = tail + TailW + 14;
            o.Pages = length > w;
            int shift = x;
            if (o.Pages && count > 0)
            {
                int want = o.NodeX[Math.Max(0, Math.Min(selected, count - 1))] - w / 2;
                shift = -Math.Max(0, Math.Min(want, length - w));
            }
            else if (length > Column) shift = (w - length) / 2;
            for (int i = 0; i < count; i++) o.NodeX[i] += shift;
            o.Tail = new UiRect(tail + shift, o.PathY - 12, TailW, 24);
            o.ArrowLeft = new UiRect(6, o.PathY - 14, 22, 28);
            o.ArrowRight = new UiRect(w - 28, o.PathY - 14, 22, 28);

            const int sw = 134;
            for (int i = 0; i < SourceCount; i++) o.Sources[i] = new UiRect(x + 16 + i * sw, h - 102, sw, 84);
            return o;
        }

        public static int SizeOf(int index, int next) { return index == next ? NextSize : NodeSize; }

        /// <summary>길 위 자리 하나를 누르는 칸(둥근 그림 + 아래 레벨 표).</summary>
        public UiRect Node(int i, int next)
        {
            int d = SizeOf(i, next);
            return new UiRect(NodeX[i] - d / 2, PathY - d / 2, d, d + 6 + ChipH);
        }

        public UiRect Chip(int i, int next)
        {
            return new UiRect(NodeX[i] - ChipW / 2, PathY + SizeOf(i, next) / 2 + 6, ChipW, ChipH);
        }
    }
}
