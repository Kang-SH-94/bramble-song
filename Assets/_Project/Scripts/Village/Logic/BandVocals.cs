// 역할: 완성곡에 라비가 "라라~" 부르는 노래를 얹는다(주선율을 목소리로 따라 부르고, 절정에서 합창이 받친다).
// 붙이는 곳: 없음 (엔진 없는 작곡 코드). 지금은 미리듣기 도구만 부른다. 승인 뒤 BandScoreBook이 부르게 한다.
// 왜 곡마다 따로 안 적나: 주선율 음을 그대로 읽어 부르므로, 곡이 길어지거나 가락이 바뀌어도 노래가 저절로 맞는다.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static class BandVocals
    {
        /// <summary>노래를 얹을 곡. 목소리가 어울리는 느린 곡·민요·돌림노래·전설 라비의 곡만 고른다(빠른 곡은 발음이 뭉개진다).</summary>
        public static bool Sings(BandSongId id)
        {
            return id == BandSongId.MoonLullaby || id == BandSongId.HomeFields || id == BandSongId.RoundSong || id == BandSongId.BrambleTheme;
        }

        public static void AddTo(BandScore sc, BandSongId id)
        {
            var lead = sc.Parts[BandPart.Melody][0];
            bool soft = id == BandSongId.MoonLullaby;
            // 고향 들판은 여럿이 부르는 민요, 덤불의 노래는 혼자 부르다 뒤에서 합창이 붙는다.
            int singers = id == BandSongId.HomeFields ? 3 : id == BandSongId.BrambleTheme ? 1 : 2;
            SingLine(sc, BandPart.Melody, lead, singers, soft, soft ? 0.5f : 0.55f, 0f);
            lead.Gain *= 0.45f; // 악기는 목소리를 받쳐 주는 크기로 줄인다(없애면 공연에서 치는 소리가 사라진다)
            if (id == BandSongId.RoundSong)
            {
                var second = sc.Parts[BandPart.Sparkle][0];
                SingLine(sc, BandPart.Sparkle, second, 2, true, 0.5f, 0.35f);
                second.Gain *= 0.45f;
            }
            if (id == BandSongId.BrambleTheme || id == BandSongId.HomeFields || soft)
                Choir(sc, id == BandSongId.BrambleTheme ? 80 : 48, soft ? 80 : sc.Song.LengthBeats, 0.12f);
        }

        /// <summary>source 가락을 한 옥타브 아래(편한 목소리 높이)로 여럿이 부른다.</summary>
        private static void SingLine(BandScore sc, BandPart part, Part source, int singers, bool soft, float gain, float pan)
        {
            var notes = new List<Sound.NoteEvent>(source.Notes);
            for (int k = 0; k < singers; k++)
            {
                float side = singers == 1 ? pan : pan + (k - (singers - 1) * 0.5f) * 0.3f;
                var la = sc.Add(part, Voice.LabiLa, gain / singers * 1.25f, side, 0.4f);
                var lu = sc.Add(part, Voice.LabiLu, gain / singers * 1.25f, side, 0.4f);
                la.Humanize = lu.Humanize = 0.012;
                double detune = (k - (singers - 1) * 0.5) * 0.09; // 조금씩 다른 음 높이라야 한 사람이 아니라 여럿으로 들린다
                bool lastLu = false;
                foreach (var n in notes)
                {
                    // 긴 음은 시원하게 "라", 짧은 음은 "라루"를 번갈아(같은 말만 되풀이하면 기계 같다). 잔잔한 곡은 거꾸로 "루"가 바탕.
                    bool useLu = n.Length < 0.8 ? !lastLu : soft;
                    lastLu = useLu;
                    (useLu ? lu : la).Add(n.Beat, n.Length * 1.04, n.Midi - 12 + detune, n.Velocity);
                }
            }
        }

        private static void Choir(BandScore sc, double from, double to, float gain)
        {
            var hum = sc.Add(BandPart.Harmony, Voice.LabiHum, gain, -0.2f, 0.5f);
            foreach (var c in sc.Chords)
                if (c.Beat >= from && c.Beat < to)
                    foreach (var m in c.Voicing(55)) hum.Add(c.Beat, c.Length - 0.05, m, 0.6f);
        }
    }
}
