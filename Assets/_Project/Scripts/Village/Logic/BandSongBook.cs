// 역할: 하모니 밴드(라비 악단)가 무대에서 합주하는 곡 표. 곡마다 빠르기, 조, 마디별 화음, 주선율만 적는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandArranger가 이 곡을 악단 편성에 맞춰 음으로 풀어 쓴다.
// 왜 주선율과 화음만 적나: 리듬·베이스·화음·반짝이는 무대에 선 라비가 자기 방식으로 만든다.
//     곡에 모든 파트를 적어 두면 편성을 바꿔도 소리가 같아진다. "같은 곡도 편성마다 다르게" 들리게 하려는 것.
// 약속: 마디 = 8칸(8분음표). 조합식 곡(달빛)은 8마디, 완성곡(BandScoreBook)은 28마디 이상. 음 높이는 장음계 도수(0 = 으뜸음 도, 7 = 한 옥타브 위 도).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>악단 곡. 저장(곡별 기록)에 숫자로 들어가므로 끝에만 추가하고 숫자를 직접 적는다.</summary>
    public enum BandSongId { Village = 0, Wind = 1, Plenty = 2, Moon = 3, Echo = 4, Festival = 5, MoonLullaby = 6, ForestRun = 7, RainyTeahouse = 8, MarketGroove = 9, HillMarch = 10, HomeFields = 11, RoundSong = 12, StarSolo = 13, FirstStage = 14, FireflyPath = 15, CaveOath = 16, AcornHideSeek = 17, StormChase = 18, BrambleTheme = 19, DawnRush = 20, NeonFirefly = 21, SkyHigh = 22,
        // 폭풍 추격의 노래 언어 버전(BandSongVersions). 곡 목록(Order)에는 넣지 않는다.
        StormChaseKorean = 23, StormChaseJapanese = 24, StormChaseChinese = 25, StormChaseEnglish = 26, LouderStars = 27, UnsentLetter = 28, FluteMedley = 29, MorningStar = 30, HarpMedley = 31 }

    public sealed class BandSong
    {
        public BandSongId Id;
        public double Bpm;
        /// <summary>주선율 도(0도)의 MIDI 음. 주선율은 이 음부터 위로 쓴다.</summary>
        public int RootMidi;
        /// <summary>마디마다 화음 뿌리(장음계 도수: 0 = I, 3 = IV, 4 = V, 5 = vi).</summary>
        public int[] BarChords;
        /// <summary>칸마다 주선율. Rest = 쉼, Hold = 앞 음을 끈다, 그 밖은 도수.</summary>
        public int[] Melody;
        /// <summary>이 곡이 특히 살리는 파트. 무대에 있으면 "곡과 어울림" 궁합이 된다.</summary>
        public BandPart FeaturedPart;
        /// <summary>서식지에서 들어 악보로 만든 곡이어야 열린다. null이면 처음부터 열려 있다.</summary>
        public SongId? NeedsSong;

        public int Bars { get { return BarChords.Length; } }
        public int StepCount { get { return Melody.Length; } }
        public double StepSeconds { get { return 60.0 / Bpm / BandSongBook.StepsPerBeat; } }

        /// <summary>느린 노래: 악보의 두 박이 귀에는 한 박으로 들린다(노트를 잘게 적으려고 빠르기를 두 배로 셈한 곡).</summary>
        public bool HalfTime;
        /// <summary>귀에 들리는 빠르기. 화면의 빠르기 글과 "느린 곡부터" 차례에는 이 값을 쓴다.</summary>
        public double FeltBpm { get { return HalfTime ? Bpm / 2 : Bpm; } }

        private string nameKey;
        public string NameKey { get { return nameKey ?? (nameKey = "band.song." + BandSongVersions.BaseOf(Id).ToString().ToLowerInvariant()); } }
    }

    public static class BandSongBook
    {
        public const int StepsPerBeat = 2;
        public const int StepsPerBar = 8;
        public const int Rest = -100;
        public const int Hold = -101;

        // 마을 축제(완성곡, BandScoreBook)를 맨 앞에: 처음부터 열려 있고 공연의 기준 곡이다.
        public static readonly BandSongId[] Order = { BandSongId.Festival, BandSongId.MoonLullaby, BandSongId.ForestRun, BandSongId.RainyTeahouse, BandSongId.MarketGroove, BandSongId.HillMarch, BandSongId.HomeFields, BandSongId.RoundSong, BandSongId.StarSolo, BandSongId.FirstStage, BandSongId.FireflyPath, BandSongId.CaveOath, BandSongId.AcornHideSeek, BandSongId.StormChase, BandSongId.DawnRush, BandSongId.NeonFirefly, BandSongId.SkyHigh, BandSongId.LouderStars, BandSongId.UnsentLetter, BandSongId.MorningStar, BandSongId.FluteMedley, BandSongId.HarpMedley, BandSongId.BrambleTheme, BandSongId.Village, BandSongId.Wind, BandSongId.Plenty, BandSongId.Moon, BandSongId.Echo };

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<BandSongId, BandSong> all;

        public static BandSong Get(BandSongId id)
        {
            if (all == null) all = Build();
            BandSong s;
            return all.TryGetValue(id, out s) ? s : all[BandSongId.Village];
        }

        /// <summary>
        /// 지금 연주할 수 있는 곡인지. 마을 곡·마을 축제는 처음부터, 악보 곡은 공방에서 악보로 만든 곡(SongRules)이어야,
        /// 완성곡은 그 곡을 여는 궁합을 찾아야(BandSongUnlocks) 열린다.
        /// </summary>
        public static bool IsUnlocked(SaveData save, BandSongId id)
        {
            // 언어 버전은 바탕 곡이 열려 있고 그 버전도 열려야 한다(BandSongVersions).
            var root = BandSongVersions.BaseOf(id);
            if (root != id) return BandSongVersions.IsOpen(save, id) && IsUnlocked(save, root);
            var song = Get(id);
            if (song.NeedsSong.HasValue && !save.KnownSongs.Contains((int)song.NeedsSong.Value)) return false;
            return BandSongUnlocks.IsOpenByCombos(save, id);
        }

        /// <summary>장음계 도수를 반음 수로 바꾼다. 음수·7 이상도 옥타브를 넘겨 계산한다.</summary>
        public static int DegreeToSemitones(int degree)
        {
            int octave = degree >= 0 ? degree / 7 : -((-degree + 6) / 7);
            int d = degree - octave * 7;
            return octave * 12 + Major[d];
        }

        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };

        private static Dictionary<BandSongId, BandSong> Build()
        {
            var map = new Dictionary<BandSongId, BandSong>();
            // 달빛 자장가: 느리고 단조 느낌(vi로 시작하고 끝난다). 화음이 살린다.
            Add(map, BandSongId.Moon, 84, 72, BandPart.Harmony, SongId.Moon, new[] { 5, 3, 0, 4, 5, 3, 4, 5 },
                "5 _ 7 _ 9 _ _ _ | 7 _ 5 _ 3 _ _ _ | 4 _ 2 _ 4 7 _ _ | 6 _ _ 4 1 _ _ _ |" +
                "5 _ 7 _ 9 _ 8 7 | 5 _ _ _ 3 _ 5 _ | 4 _ 6 _ 8 _ 6 _ | 5 _ _ _ - - - -");
            // 마을 축제: 손으로 쓴 완성곡(BandScoreBook). 32마디, 처음부터 열려 있다. 주선율이 살린다.
            var fair = BandScoreBook.Get(BandSongId.Festival);
            if (fair != null) map[BandSongId.Festival] = BandScoreBook.ToBandSong(fair, BandSongId.Festival, BandPart.Melody);
            // 예전 8마디 곡을 마을 축제만큼 길게 다시 쓴 완성곡 셋(BandScoreLongSongs, 사용자 소감 12-22). 여는 조건은 그대로다.
            map[BandSongId.Village] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.Village), BandSongId.Village, BandPart.Melody);
            map[BandSongId.Wind] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.Wind), BandSongId.Wind, BandPart.Sparkle);
            map[BandSongId.Wind].NeedsSong = SongId.Wind;
            map[BandSongId.Echo] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.Echo), BandSongId.Echo, BandPart.Bass);
            map[BandSongId.Echo].NeedsSong = SongId.Echo;
            // 풍요: 24초짜리 예전 곡을 신나는 스카로 다시 쓴 완성곡(BandScoreRockSongs). 여는 조건은 그대로다.
            map[BandSongId.Plenty] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.Plenty), BandSongId.Plenty, BandPart.Rhythm);
            map[BandSongId.Plenty].NeedsSong = SongId.Plenty;
            // 분위기가 다른 완성곡 셋(12-16 사용자 요청). 처음부터 열려 있다.
            map[BandSongId.MoonLullaby] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.MoonLullaby), BandSongId.MoonLullaby, BandPart.Harmony);
            map[BandSongId.ForestRun] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.ForestRun), BandSongId.ForestRun, BandPart.Rhythm);
            map[BandSongId.RainyTeahouse] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.RainyTeahouse), BandSongId.RainyTeahouse, BandPart.Bass);
            // 기본 궁합으로 열리는 완성곡 다섯(BandSongUnlocks). 살리는 파트는 그 궁합의 주인공.
            map[BandSongId.MarketGroove] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.MarketGroove), BandSongId.MarketGroove, BandPart.Bass);
            map[BandSongId.HillMarch] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.HillMarch), BandSongId.HillMarch, BandPart.Rhythm);
            map[BandSongId.HomeFields] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.HomeFields), BandSongId.HomeFields, BandPart.Harmony);
            map[BandSongId.RoundSong] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.RoundSong), BandSongId.RoundSong, BandPart.Sparkle);
            map[BandSongId.StarSolo] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.StarSolo), BandSongId.StarSolo, BandPart.Melody);
            map[BandSongId.FirstStage] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.FirstStage), BandSongId.FirstStage, BandPart.Melody);
            map[BandSongId.FireflyPath] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.FireflyPath), BandSongId.FireflyPath, BandPart.Sparkle);
            map[BandSongId.CaveOath] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.CaveOath), BandSongId.CaveOath, BandPart.Bass);
            map[BandSongId.AcornHideSeek] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.AcornHideSeek), BandSongId.AcornHideSeek, BandPart.Harmony);
            map[BandSongId.StormChase] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.StormChase), BandSongId.StormChase, BandPart.Rhythm);
            // 신나는 완성곡 셋(록·전자 춤곡·드럼 앤 베이스). 리듬게임인 만큼 신나는 곡이 많아야 한다는 소감. 특별 궁합으로 열린다.
            map[BandSongId.DawnRush] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.DawnRush), BandSongId.DawnRush, BandPart.Melody);
            map[BandSongId.NeonFirefly] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.NeonFirefly), BandSongId.NeonFirefly, BandPart.Sparkle);
            map[BandSongId.SkyHigh] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.SkyHigh), BandSongId.SkyHigh, BandPart.Rhythm);
            // 별보다 크게: 노래가 있는 희망찬 곡. 퀘스트로 열린다.
            map[BandSongId.LouderStars] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.LouderStars), BandSongId.LouderStars, BandPart.Melody);
            map[BandSongId.UnsentLetter] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.UnsentLetter), BandSongId.UnsentLetter, BandPart.Melody);
            map[BandSongId.MorningStar] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.MorningStar), BandSongId.MorningStar, BandPart.Melody);
            map[BandSongId.FluteMedley] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.FluteMedley), BandSongId.FluteMedley, BandPart.Melody);
            map[BandSongId.HarpMedley] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.HarpMedley), BandSongId.HarpMedley, BandPart.Melody);
            map[BandSongId.BrambleTheme] = BandScoreBook.ToBandSong(BandScoreBook.Get(BandSongId.BrambleTheme), BandSongId.BrambleTheme, BandPart.Melody);
            // 언어 버전: 바탕 곡과 살리는 파트가 같다(궁합이 언어에 따라 달라지지 않게).
            foreach (var v in BandSongVersions.Ready)
                map[v.Id] = BandScoreBook.ToBandSong(BandScoreBook.Get(v.Id), v.Id, map[v.Base].FeaturedPart);
            return map;
        }

        private static void Add(Dictionary<BandSongId, BandSong> map, BandSongId id, double bpm, int root, BandPart featured, SongId? needs, int[] chords, string melody)
        {
            map[id] = new BandSong
            {
                Id = id, Bpm = bpm, RootMidi = root, BarChords = chords, Melody = Parse(melody),
                FeaturedPart = featured, NeedsSong = needs,
            };
        }

        /// <summary>"4 _ 2 - |" 꼴의 글을 칸 배열로. 숫자 = 도수, _ = 끌기, - = 쉼, | = 마디 줄(읽기 편하게만).</summary>
        private static int[] Parse(string text)
        {
            var list = new List<int>();
            foreach (var token in text.Replace('|', ' ').Split(' '))
            {
                if (token.Length == 0) continue;
                if (token == "_") list.Add(Hold);
                else if (token == "-") list.Add(Rest);
                else list.Add(int.Parse(token));
            }
            return list.ToArray();
        }
    }
}
