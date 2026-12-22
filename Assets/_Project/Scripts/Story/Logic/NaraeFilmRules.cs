// 역할: "별보다 크게" 마지막 장면의 시간표. 노래 구간마다 그림 한 장, 겹쳐 바뀌는 밝기, 클라이맥스에서 빛이 터지는 세기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 장면 화면이 노래의 실제 위치(초)를 넣어 부른다(시간을 따로 세면 노래와 그림이 어긋난다).
// 왜(사용자 결정 12-22): 구간마다 한 장이면 충분하고, 초반은 단순하게, 클라이맥스에서 화려하게 터뜨린다. 가사 자막은 노래 자막 기능이 맡는다.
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
        /// <summary>빛이 다 솟는 데 걸리는 시간(초). 눈이 아프지 않게 한순간에 번쩍이지 않고 차오른다(작업 규칙 10번).</summary>
        public const double BurstRiseSeconds = 2.5;
        /// <summary>노래가 끝나고 여운만 남는 때(초)부터 빛이 잦아든다.</summary>
        public const double AfterglowAt = 199;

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

        /// <summary>클라이맥스 빛의 세기(0~1): 마지막 후렴에서 차오르고, 노래가 끝나면 잦아든다. 그 전에는 0.</summary>
        public static double Burst(double songTime)
        {
            double up = Smooth((songTime - starts[ClimaxScene]) / BurstRiseSeconds);
            double down = Smooth((songTime - AfterglowAt) / (SongSeconds - AfterglowAt));
            return up * (1 - down);
        }

        private static double Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }
    }
}
