// 역할: 오늘의 노래 화면이 같이 쓰는 색과 그림 이름(노래마다 하나씩).
// 붙이는 곳: 없음(정적 표). TodaySongPicker와 TodaySongStage가 읽는다.
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public struct TodaySongColors
    {
        public Color Light, Deep, Petal, Voice;
    }

    [NoAutoStaticsCleanup] // 읽기 전용 표뿐이라 Play 사이에 남아도 된다
    public static class TodaySongLook
    {
        [NoAutoStaticsCleanup]
        private static readonly TodaySongColors
            wind = Of(0xa8ead2, 0x3fa98c, 0xffffff, 0x2b8a72),
            plenty = Of(0xffd27a, 0xe07f2c, 0xffb04a, 0xb8541a),
            moon = Of(0xb9c4ff, 0x5566c8, 0xfff2b0, 0x3f4da8),
            echo = Of(0xe2c4f4, 0x9a62c4, 0xffffff, 0x7a44a4);

        public static TodaySongColors ColorsOf(SongId id)
        {
            switch (id)
            {
                case SongId.Plenty: return plenty;
                case SongId.Moon: return moon;
                case SongId.Echo: return echo;
                default: return wind;
            }
        }

        /// <summary>노래 그림(PictureCache 이름). 공연 곡 그림과 같은 것을 쓴다.</summary>
        public static string ArtOf(SongId id)
        {
            switch (id)
            {
                case SongId.Plenty: return "SongArt/plenty";
                case SongId.Moon: return "SongArt/moon";
                case SongId.Echo: return "SongArt/echo";
                default: return "SongArt/wind";
            }
        }

        private static TodaySongColors Of(int light, int deep, int petal, int voice)
        {
            return new TodaySongColors { Light = Hex(light), Deep = Hex(deep), Petal = Hex(petal), Voice = Hex(voice) };
        }

        private static Color Hex(int c) { return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
    }
}
