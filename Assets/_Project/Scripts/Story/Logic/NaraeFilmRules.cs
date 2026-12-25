// 역할: "별보다 크게" 마지막 장면의 시간표. 제목이 나타나고 사라지는 때, 자막이 커지는 때, 영상을 못 틀 때 대신 보일 그림의 차례를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). NaraeFilmScreen이 노래의 실제 위치(초)를 넣어 부른다(시간을 따로 세면 노래와 그림이 어긋난다).
// 왜(사용자 결정 12-22): 그림의 움직임은 미리 만든 영상에 들어 있다. 글자(제목·가사)만 언어마다 달라 게임이 그린다.
using System;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class NaraeFilmRules
    {
        /// <summary>노래 전체 길이(초).</summary>
        public const double SongSeconds = 211.5;
        /// <summary>앞 그림에서 다음 그림으로 겹쳐 바뀌는 시간(초).</summary>
        public const double CrossFadeSeconds = 1.6;
        /// <summary>마지막 후렴이 시작되는 장면 번호.</summary>
        public const int ClimaxScene = 6;
        /// <summary>장면 영상(Assets/StreamingAssets 아래). 소리 없는 720p. 노래는 게임에 든 녹음을 튼다.</summary>
        public const string VideoPath = "NaraeFilm/louder_stars.mp4";
        /// <summary>영상 준비를 이만큼(초) 기다려도 안 되면 그림으로 시작한다.</summary>
        public const float VideoWaitSeconds = 4f;
        /// <summary>영상을 못 틀 때 구간마다 보일 그림(Resources).</summary>
        public static string StillPath(int scene) { return "NaraeFilm/still" + scene; }

        /// <summary>가사가 크게 빛나는 때(초): 빛이 터지기 바로 앞 숨 멈춤이 끝나는 곳. 노래가 끝나는 줄까지.</summary>
        public static bool BigLyric(double songTime) { return songTime >= starts[ClimaxScene] - 0.7; }

        // 제목: 전주의 밤하늘에 한 글자씩 나타났다가, 노래가 시작되기 전에 사라진다.
        private const double TitleAt = 2.4, TitleSpread = 1.9, TitleRise = 1.4, SubtitleAt = 5.2, TitleGone = 9.6, TitleFade = 1.8;

        /// <summary>제목 글자 하나의 밝기(0~1).</summary>
        public static double TitleAlpha(double songTime, int letter, int count)
        {
            double at = TitleAt + (count > 1 ? TitleSpread * letter / (count - 1) : 0);
            return Smooth((songTime - at) / TitleRise) * TitleOut(songTime);
        }

        /// <summary>제목 아래 작은 글의 밝기(0~1).</summary>
        public static double SubtitleAlpha(double songTime) { return 0.85 * Smooth((songTime - SubtitleAt) / TitleRise) * TitleOut(songTime); }

        private static double TitleOut(double songTime) { return 1 - Smooth((songTime - TitleGone) / TitleFade); }

        // 언덕 / 가시 세운 고슴도치 / 별을 보며 함께 / 비 갠 길 / 마을 무대 / 조명 하나 / 빛기둥. 게임에 든 녹음(louder_stars_song.ogg)에서 잰 구간 시작(초). 녹음을 바꾸면 함께 고친다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly double[] starts = { 0, 28.4, 56.6, 91.7, 120, 153.6, 177.4 };

        public static int SceneCount { get { return starts.Length; } }
        public static double StartOf(int scene) { return starts[scene]; }

        /// <summary>노래의 이 순간에 보일 장면.</summary>
        public static int SceneAt(double songTime)
        {
            int s = 0;
            while (s + 1 < starts.Length && songTime >= starts[s + 1]) s++;
            return s;
        }

        /// <summary>지금 장면의 밝기(0~1). 1이 되기 전에는 앞 장면을 아래에 깐다. 첫 장면은 까만 화면에서 밝아진다.</summary>
        public static double SceneAlpha(double songTime)
        {
            return Smooth((songTime - starts[SceneAt(songTime)]) / CrossFadeSeconds);
        }

        private static double Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }
    }
}
