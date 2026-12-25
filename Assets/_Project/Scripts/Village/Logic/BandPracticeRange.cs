// 역할: 연습할 부분(곡의 어디부터 어디까지). 0.1초를 한 칸으로 센다. 끝이 앞서거나 너무 짧아지지 않게 지킨다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 연습 탭(PracticeSection)이 막대 끌기·단추·키로 바꾸고, 저장(SaveData)에 남긴다.
//       EditMode 테스트 BandPracticeRangeTests.
// 왜 마디가 아니라 초인가: 마디 묶음 칸으로 고르게 했더니 노래의 어디인지 알 수 없었다. 들으면서 정하고 0.1초까지 다듬게 해 달라는 사용자 요청.
// 왜 정수(0.1초 칸)인가: 소수로 더하고 빼면 0.30000001 같은 끝자리가 쌓여 화면 숫자와 저장 값이 어긋난다.
using System;

namespace BrambleSong.Logic
{
    public sealed class BandPracticeRange
    {
        /// <summary>1초가 몇 칸인지.</summary>
        public const int PerSecond = 10;
        /// <summary>가장 짧은 구간(칸) = 3초. 더 짧으면 준비 박만 되풀이하게 된다.</summary>
        public const int Shortest = 3 * PerSecond;

        /// <summary>처음·끝·곡 길이(0.1초 칸).</summary>
        public int From { get; private set; }
        public int To { get; private set; }
        public int Length { get; private set; }

        public double FromSeconds { get { return From / (double)PerSecond; } }
        /// <summary>끝(초). 곡 끝을 골랐으면 0.1초 아래로 버린 마지막 음까지 들어가게 곡의 진짜 끝을 준다.</summary>
        public double ToSeconds { get { return To >= Length ? songSeconds : To / (double)PerSecond; } }
        public double SongSeconds { get { return songSeconds; } }
        public bool IsWhole { get { return From == 0 && To == Length; } }

        private double songSeconds;

        /// <summary>곡 길이(초, 끝맺음 화음 마디까지).</summary>
        public static double SecondsOf(BandSong song)
        {
            return BandSwing.Map(BandArranger.TotalSteps(song), BandScoreBook.Get(song.Id)) * song.StepSeconds;
        }

        /// <summary>곡을 정하고 전체를 고른다.</summary>
        public void Reset(double seconds)
        {
            songSeconds = Math.Max(0, seconds);
            Length = (int)Math.Floor(songSeconds * PerSecond + 1e-6);
            Whole();
        }

        public void Whole()
        {
            From = 0;
            To = Length;
        }

        /// <summary>저장된 구간을 읽는다. 다른 곡에서 고른 구간이면 곡 전체로 시작한다(다른 노래의 같은 시각은 아무 뜻이 없다).</summary>
        public void Load(SaveData save, BandSong song)
        {
            Reset(SecondsOf(song));
            if (save.BandPracticeSong != (int)song.Id) return;
            To = Clamp(save.BandPracticeToTenths, Math.Min(Shortest, Length), Length);
            From = Clamp(save.BandPracticeFromTenths, 0, Math.Max(0, To - Shortest));
        }

        public void Store(SaveData save, BandSongId song)
        {
            save.BandPracticeSong = (int)song;
            save.BandPracticeFromTenths = From;
            save.BandPracticeToTenths = To;
        }

        /// <summary>처음을 옮긴다. 끝보다 3초 앞에서 멈춘다(끝을 밀지 않는다: 맞춰 둔 끝이 말없이 움직이지 않게). 바뀌었으면 true.</summary>
        public bool SetFrom(int tenths)
        {
            int v = Clamp(tenths, 0, Math.Max(0, To - Shortest));
            if (v == From) return false;
            From = v;
            return true;
        }

        /// <summary>끝을 옮긴다. 처음보다 3초 뒤에서 멈춘다. 바뀌었으면 true.</summary>
        public bool SetTo(int tenths)
        {
            int v = Clamp(tenths, Math.Min(Length, From + Shortest), Length);
            if (v == To) return false;
            To = v;
            return true;
        }

        /// <summary>처음(end = false)이나 끝(end = true)을 delta칸 옮긴다.</summary>
        public bool Nudge(bool end, int delta)
        {
            return end ? SetTo(To + delta) : SetFrom(From + delta);
        }

        /// <summary>그만큼 움직일 자리가 있는지(단추를 흐리게 할지).</summary>
        public bool CanNudge(bool end, int delta)
        {
            if (end) return delta > 0 ? To < Length : To > Math.Min(Length, From + Shortest);
            return delta > 0 ? From < To - Shortest : From > 0;
        }

        public static int ToTenths(double seconds)
        {
            return (int)Math.Round(seconds * PerSecond);
        }

        /// <summary>"1:05.3" (분:초.0.1초). 글자를 새로 만드니 값이 바뀔 때만 부른다.</summary>
        public static string Clock(int tenths)
        {
            int t = Math.Max(0, tenths);
            return (t / 600) + ":" + (t / PerSecond % 60).ToString("00") + "." + (t % PerSecond);
        }

        private static int Clamp(int v, int min, int max)
        {
            return Math.Max(min, Math.Min(max, v));
        }
    }
}
