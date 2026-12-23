// 역할: "부치지 못한 편지" 마지막 장면의 시간표. 고백 여덟 줄이 넘어가는 때, 노래가 커지는 때, 노래에 맞춰 바뀌는 그림의 차례를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). LetterFilmScreen이 노래의 실제 위치(초)를 넣어 부른다(따로 센 시간으로 넘기면 노래와 그림이 어긋난다).
// 왜(사용자 결정 12-23): 고백을 듣는 동안 노래를 아주 작게 미리 흘리고, 마지막 말이 끝나면 키운다. 말을 빨리 넘겨도 노래는 그대로 흐르고
//     마지막 그림(편지를 든 소소)에 머물며 기다린다. 멈춘 그림만 쓰고 움직임은 넣지 않는다.
using System;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class LetterFilmRules
    {
        /// <summary>노래를 트는 자리(초): 하이라이트 앞 마디 첫 박.</summary>
        public const double SongStart = 125.30;
        /// <summary>노래에 맞춘 그림이 시작되는 때(초).</summary>
        public const double FilmStart = 155.42;
        /// <summary>노래가 끝나는 때(초).</summary>
        public const double SongEnd = 236.7;
        /// <summary>고백하는 동안의 노래 크기(-14dB).</summary>
        public const float QuietVolume = 0.2f;
        /// <summary>고백이 끝난 뒤 제 크기로 커지는 시간(초).</summary>
        public const double SwellSeconds = 3;
        /// <summary>그림이 겹쳐 바뀌는 시간(초).</summary>
        public const double CrossFadeSeconds = 1.2;

        // 고백 한 줄이 떠 있는 시간(초)과 그림. 가장 오래 걸리는 언어로도 읽히게 정했다. 글은 letter.confess.<번호>.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly double[] lineSeconds = { 2.5, 3.0, 3.1, 3.2, 3.0, 3.2, 3.2, 4.6 };
        [NoAutoStaticsCleanup]
        private static readonly LetterPicture[] linePictures =
        {
            LetterPicture.Box, LetterPicture.Box, LetterPicture.Worry, LetterPicture.Worry, LetterPicture.Worry, LetterPicture.Worry, LetterPicture.Resolve, LetterPicture.Resolve,
        };

        // 노래에 맞춘 그림: 편지를 마주 봄 / 다시 쓰기 / 언덕에서 새에게 / 계절을 건너는 편지 / 정류장 의자. 녹음을 바꾸면 함께 고친다.
        [NoAutoStaticsCleanup]
        private static readonly double[] filmStarts = { FilmStart, 167.8, 183.4, 198.9, 216.0 };
        [NoAutoStaticsCleanup]
        private static readonly LetterPicture[] filmPictures = { LetterPicture.Face, LetterPicture.Write, LetterPicture.Hill, LetterPicture.Season, LetterPicture.Bench };

        public static int LineCount { get { return lineSeconds.Length; } }
        public static double LineSeconds(int line) { return lineSeconds[line]; }
        public static string LineKey(int line) { return "letter.confess." + line; }

        /// <summary>지금 보일 그림. 고백이 끝나면 노래 그림이 시작될 때까지 마지막 고백 그림에 머문다.</summary>
        public static LetterPicture PictureAt(double song, int line)
        {
            if (song < FilmStart) return linePictures[Math.Min(line, linePictures.Length - 1)];
            int i = 0;
            while (i + 1 < filmStarts.Length && song >= filmStarts[i + 1]) i++;
            return filmPictures[i];
        }

        /// <summary>노래 크기(0~1). swellAt = 고백이 끝난 순간의 노래 위치(아직이면 음수).</summary>
        public static float VolumeAt(double song, double swellAt)
        {
            if (swellAt < 0) return QuietVolume;
            double t = Math.Max(0, Math.Min(1, (song - swellAt) / SwellSeconds));
            return QuietVolume + (1f - QuietVolume) * (float)t;
        }
    }

    /// <summary>고백 줄 넘기기. 저절로 넘어가고, 누르면 바로 다음 줄로 간다.</summary>
    public struct LetterConfession
    {
        /// <summary>지금 줄. LineCount면 다 끝났다.</summary>
        public int Line;
        /// <summary>고백이 끝난 순간의 노래 위치(초). 아직이면 음수.</summary>
        public double EndedAt;
        private double since;

        public static LetterConfession Begin() { return new LetterConfession { EndedAt = -1, since = LetterFilmRules.SongStart }; }

        public bool Done { get { return Line >= LetterFilmRules.LineCount; } }

        public void Update(double song)
        {
            while (!Done && song >= since + LetterFilmRules.LineSeconds(Line)) Next(since + LetterFilmRules.LineSeconds(Line));
        }

        public void Press(double song)
        {
            if (!Done) Next(Math.Max(song, LetterFilmRules.SongStart));
        }

        private void Next(double at)
        {
            Line++;
            since = at;
            if (Done) EndedAt = at;
        }
    }
}
