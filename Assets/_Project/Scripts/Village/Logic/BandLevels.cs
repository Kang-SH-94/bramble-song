// 역할: 곡·난이도·키 수·길이마다 난이도 단계(1~10)를 찾아 준다. 공연과 똑같이 악보를 만들어 재고(BandLevelRules), 한 번 잰 것은 기억한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면은 Ask(한 화면 프레임에 하나씩만 잼), 테스트와 도구는 Of를 부른다.
// 왜 표로 적어 두지 않나: 곡을 더하거나 노트를 고칠 때마다 표를 손으로 맞춰야 하고, 잊으면 틀린 단계가 뜬다. 악보에서 바로 재면 새 곡도 저절로 매겨진다.
// 왜 늘 같은 편성으로 재나: 무대에 누구를 세우느냐로 노트가 조금 달라지지만, 곡의 단계가 편성마다 바뀌면 "객관적인" 잣대가 못 된다.
//     다섯 파트가 모두 선 무대(노래가 꽉 찬 모습)를 기준으로 삼는다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class BandLevels
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 화면에 단계가 나오지 않는다.</summary>
        [NoAutoStaticsCleanup] // 상수 스위치
        public static readonly bool Enabled = true;

        [NoAutoStaticsCleanup] // 한 번 재면 바뀌지 않는 값이라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static readonly Dictionary<int, int> known = new Dictionary<int, int>();
        [NoAutoStaticsCleanup] // known과 같은 까닭으로 남아도 된다(곡마다 하나)
        private static readonly Dictionary<int, int> grades = new Dictionary<int, int>();
        [NoAutoStaticsCleanup] // 기준 편성(다섯 파트 한 마리씩). 바뀌지 않는다
        private static List<MonsterInstance> lineup;
        [NoAutoStaticsCleanup] // 마지막으로 잰 화면 프레임. 지난 Play의 값이 남아도 다음 프레임에 다시 잰다
        private static int measuredFrame = -1;

        /// <summary>
        /// 화면에서 쓰는 길: 이미 잰 단계를 돌려주고, 안 쟀으면 이 프레임에 하나만 잰다. 아직 차례가 안 왔으면 0(그리지 않는다).
        /// 왜: 곡 고르기 창은 카드가 서른 장 가까이라 한꺼번에 재면 창이 열릴 때 화면이 멈칫한다.
        /// </summary>
        public static int Ask(BandSongId song, BandDifficulty difficulty, int keys, bool shortSong, int frame)
        {
            if (!Enabled) return 0;
            int level;
            if (known.TryGetValue(Key(song, difficulty, keys, shortSong), out level)) return level;
            if (frame == measuredFrame) return 0;
            measuredFrame = frame;
            return Of(song, difficulty, keys, shortSong);
        }

        /// <summary>바로 재서 돌려준다. shortSong이어도 짧은 버전이 없는 곡이면 전체로 잰다.</summary>
        public static int Of(BandSongId song, BandDifficulty difficulty, int keys, bool shortSong)
        {
            int key = Key(song, difficulty, keys, shortSong), level;
            if (known.TryGetValue(key, out level)) return level;
            level = BandLevelRules.LevelOf(LoadOf(song, difficulty, keys, shortSong));
            known[key] = level;
            return level;
        }

        /// <summary>화면에서 쓰는 곡 난이도(1~5, SongGradeRules). Ask처럼 한 프레임에 하나만 재고, 아직이면 0.</summary>
        public static int AskGrade(BandSongId song, int frame)
        {
            if (!Enabled) return 0;
            int grade;
            if (grades.TryGetValue((int)song, out grade)) return grade;
            if (frame == measuredFrame) return 0;
            measuredFrame = frame;
            return GradeOf(song);
        }

        /// <summary>곡 난이도를 바로 재서 돌려준다. 네 난이도를 모두 4키·전체 길이로 잰다.</summary>
        public static int GradeOf(BandSongId song)
        {
            int grade;
            if (grades.TryGetValue((int)song, out grade)) return grade;
            var loads = new double[BandChart.DifficultyCount];
            for (int d = 0; d < loads.Length; d++) loads[d] = LoadOf(song, (BandDifficulty)d, SongGradeRules.Keys, false);
            grade = SongGradeRules.GradeOf(loads);
            grades[(int)song] = grade;
            return grade;
        }

        /// <summary>1초에 치는 양(단계로 바꾸기 전 값).</summary>
        public static double LoadOf(BandSongId id, BandDifficulty difficulty, int keys, bool shortSong)
        {
            var song = BandSongBook.Get(id);
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            BandShortCut cut;
            if (shortSong && BandShortSongs.TryGet(id, out cut))
                BandConcertChart.BuildShort(song, Lineup(), difficulty, keys, 0, 0, BandCountIn.ApproachSeconds, cut.EndSeconds, notes, chart);
            else
                BandConcertChart.Build(song, Lineup(), difficulty, keys, 0, song.StepSeconds, 0, -1, -1, notes, chart);
            return BandLevelRules.LoadOf(chart, keys, song.StepSeconds);
        }

        private static int Key(BandSongId song, BandDifficulty difficulty, int keys, bool shortSong)
        {
            return (((int)song * 8 + (int)difficulty) * 16 + keys) * 2 + (shortSong ? 1 : 0);
        }

        private static List<MonsterInstance> Lineup()
        {
            if (lineup != null) return lineup;
            var list = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                {
                    if (BandRules.VoiceOf(spec).Part != part) continue;
                    list.Add(new MonsterInstance { SpeciesId = spec.Id });
                    break;
                }
            return lineup = list;
        }
    }
}
