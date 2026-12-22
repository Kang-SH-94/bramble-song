// 역할: 공연 연습실 규칙. 구간(마디) 고르기, 느리게 듣기 빠르기, 구간 밖 노트 거르기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert.BeginPractice가 이걸로 악보를 자르고, 무대 창 연습 탭이 값을 고른다.
// 왜: 고수는 어려운 마디만 떼어 느리게 반복해서 익힌다. 연습은 기록·보상·주간 의뢰에 들어가지 않는다(느린 빠르기로 기록을 얻지 않게).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandPractice
    {
        /// <summary>고를 수 있는 빠르기(곡 빠르기에 곱한다). 음 높이는 그대로다(음을 하나씩 합성해 내므로).</summary>
        public static readonly double[] Speeds = { 0.5, 0.75, 1.0 };
        public const int DefaultSpeedIndex = 2;

        /// <summary>곡의 마디 수(끝 맺음 화음 마디 포함). 연습 구간은 1 ~ 이 값.</summary>
        public static int BarCount(BandSong song)
        {
            return (BandArranger.TotalSteps(song) + BandSongBook.StepsPerBar - 1) / BandSongBook.StepsPerBar;
        }

        /// <summary>저장된 빠르기 번호를 실제 배율로(범위 밖이면 1.0).</summary>
        public static double Speed(int index)
        {
            return index >= 0 && index < Speeds.Length ? Speeds[index] : 1.0;
        }

        /// <summary>이보다 긴 곡은 마디를 묶어 칸으로 보여 준다(한 줄에 칸이 너무 잘아지지 않게).</summary>
        public const int MaxSingleBarCells = 16;
        /// <summary>긴 곡의 칸 하나 = 네 마디(가락 한 토막). 곡의 부분(도입·가·나…)이 모두 네 마디의 배수라 칸 경계가 딱 맞는다.</summary>
        public const int LongSongBarsPerCell = 4;

        /// <summary>연습 탭 칸 하나가 몇 마디인지. 짧은 곡은 1, 긴 곡은 4.</summary>
        public static int BarsPerCell(BandSong song)
        {
            return BarCount(song) > MaxSingleBarCells ? LongSongBarsPerCell : 1;
        }

        /// <summary>연습 탭 칸 수(끝 맺음이 한 마디뿐이어도 칸 하나).</summary>
        public static int CellCount(BandSong song)
        {
            int size = BarsPerCell(song);
            return (BarCount(song) + size - 1) / size;
        }

        /// <summary>마디가 들어 있는 칸 번호(1부터).</summary>
        public static int CellOf(BandSong song, int bar)
        {
            return (bar - 1) / BarsPerCell(song) + 1;
        }

        /// <summary>
        /// 칸을 누를 때의 구간(마디 번호로 돌려준다). 고르는 규칙은 PickBar와 같고 칸 단위로 한다.
        /// 왜: 예전에는 칸이 16마디까지만 나와 32마디 완성곡의 뒷부분(절정)을 고를 수 없었다.
        /// </summary>
        public static void PickCell(BandSong song, int cell, ref int fromBar, ref int toBar)
        {
            int size = BarsPerCell(song);
            int from = CellOf(song, fromBar), to = CellOf(song, toBar);
            PickBar(cell, ref from, ref to);
            fromBar = (from - 1) * size + 1;
            toBar = Math.Min(BarCount(song), to * size);
        }

        /// <summary>구간을 곡 안으로 맞춘다(마디 번호는 1부터, 끝은 시작보다 앞일 수 없다). 긴 곡은 칸 경계로 넓혀 보이는 칸과 연습 구간이 같게 한다.</summary>
        public static void ClampRange(BandSong song, ref int fromBar, ref int toBar)
        {
            int bars = BarCount(song);
            fromBar = Math.Max(1, Math.Min(bars, fromBar));
            toBar = Math.Max(fromBar, Math.Min(bars, toBar));
            int size = BarsPerCell(song);
            fromBar = (CellOf(song, fromBar) - 1) * size + 1;
            toBar = Math.Min(bars, CellOf(song, toBar) * size);
        }

        /// <summary>
        /// 연습 탭 칸 한 줄에서 칸(마디)을 누를 때의 구간. 한 칸만 골라 둔 상태에서 다른 칸을 누르면 그 사이 전부,
        /// 그 밖(이미 여러 칸을 골랐거나 같은 칸을 다시 누름)에는 누른 칸 하나만 고른다.
        /// 왜: "시작 마디/끝 마디" 두 줄 버튼은 무슨 뜻인지 모르겠다는 소감(12-17). 칸 한 줄을 차례로 누르는 것만으로 고르게 한다.
        /// </summary>
        public static void PickBar(int bar, ref int fromBar, ref int toBar)
        {
            if (fromBar == toBar && bar != fromBar)
            {
                int a = Math.Min(fromBar, bar), b = Math.Max(fromBar, bar);
                fromBar = a;
                toBar = b;
                return;
            }
            fromBar = bar;
            toBar = bar;
        }

        /// <summary>구간 첫 칸(포함).</summary>
        public static int FirstStep(int fromBar)
        {
            return (fromBar - 1) * BandSongBook.StepsPerBar;
        }

        /// <summary>구간 끝 칸(제외).</summary>
        public static int EndStep(int toBar)
        {
            return toBar * BandSongBook.StepsPerBar;
        }

        /// <summary>구간 안에서 시작하는 노트만 남긴다(다시 쓰는 목록을 그 자리에서 거른다).</summary>
        public static void Trim(List<BandChartNote> chart, int firstStep, int endStep)
        {
            int w = 0;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                if (n.Step < firstStep || n.Step >= endStep) continue;
                chart[w++] = n;
            }
            chart.RemoveRange(w, chart.Count - w);
        }
    }
}
