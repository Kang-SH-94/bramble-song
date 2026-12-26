// 역할: 공연 완성곡이 언제 열리는지 정하는 표와 규칙. 기본 궁합을 처음 찾으면 그 분위기 곡이,
//       특별 궁합(정해진 라비 2~3종을 함께 세움)을 이루면 그 라비들의 테마곡이 열린다.
//       악기 메들리는 그 악기를 얻으면 열린다(BandInstrumentSongs).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandSongBook.IsUnlocked·BandRules.Perform이 부른다. EditMode 테스트 BandSongUnlockTests.
// 왜: 사용자 결정 — 궁합 발견 = 새 곡 열림. 모든 조합에 곡이 있을 필요는 없고, 특정 라비를 모아야 열리는 곡이
//     라비 수집의 목적이 된다. 처음부터 열린 완성곡은 마을 축제·첫 무대·나무 피리 메들리(처음에 칠 곡이 너무 적다는 소감)와 예전부터 열려 있던 마을 노래.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>특별 궁합 하나: 이 라비들이 모두 무대에 서면 Song이 열린다. Id는 저장(FoundSpecialCombos)에 들어가므로 바꾸지 않는다.</summary>
    public sealed class BandSpecialCombo
    {
        public int Id;
        public string[] Species;
        public BandSongId Song;
        /// <summary>이름(번역표 키).</summary>
        public string NameKey;
    }

    public static class BandSongUnlocks
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 완성곡이 모두 처음부터 열린다(예전처럼).</summary>
        [NoAutoStaticsCleanup] // 상수 스위치
        public static readonly bool Enabled = true;

        /// <summary>
        /// 특별 궁합 표. 새 테마곡을 미리듣기로 승인받은 뒤 한 줄씩 더한다(Id는 끝에만, 숫자를 직접).
        /// 짝은 서로 사연이 있는 라비끼리(길들이기 조건으로 묶인 짝, 같은 빛·같은 사냥터)라 이름만 봐도 왜 함께인지 읽힌다.
        /// </summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly BandSpecialCombo[] Special =
        {
            new BandSpecialCombo { Id = 1, Species = new[] { "deer", "moth" }, Song = BandSongId.FireflyPath, NameKey = "band.special.firefly" },
            new BandSpecialCombo { Id = 2, Species = new[] { "wolf", "bear" }, Song = BandSongId.CaveOath, NameKey = "band.special.cave" },
            new BandSpecialCombo { Id = 3, Species = new[] { "rabbit", "squirrel" }, Song = BandSongId.AcornHideSeek, NameKey = "band.special.acorn" },
            // Id 4(폭풍매 + 그림자표범 → 폭풍 추격)는 뺐다: 폭풍 추격은 폭풍매 퀘스트로 열린다(StormQuestRules.SongComboId가 이 번호를 이어 쓰므로 다시 쓰지 않는다).
            new BandSpecialCombo { Id = 5, Species = new[] { "songbird", "wisp" }, Song = BandSongId.BrambleTheme, NameKey = "band.special.bramble" },
            // 신나는 곡 셋: 하나는 첫 서식지 라비만으로 일찍, 하나는 중간, 하나는 별빛 숲에서 열리게 나눴다.
            new BandSpecialCombo { Id = 6, Species = new[] { "fox", "bird" }, Song = BandSongId.DawnRush, NameKey = "band.special.dawn" },
            new BandSpecialCombo { Id = 7, Species = new[] { "butterfly", "bat" }, Song = BandSongId.SkyHigh, NameKey = "band.special.sky" },
            new BandSpecialCombo { Id = 8, Species = new[] { "ladybug", "chameleon" }, Song = BandSongId.NeonFirefly, NameKey = "band.special.neon" },
            // 9·10은 퀘스트 번호라 건너뛴다. Id 11(나무 피리 메들리)·13(나무 하프 메들리)은 악기를 얻으면 열리는 곡이 되어 뺐다. 번호는 BandInstrumentSongs가 이어 쓰므로 다시 쓰지 않는다.
            // 밤에만 나오는 별라비와 맑은 아침의 라비가 만나는 때가 새벽이라 새벽별. 나중에 퀘스트로 바꾸면 이 줄을 빼고
            // NeedsQuest·QuestIdFor·OpenAllForTest에 같은 번호 12를 넣는다(그러면 이미 연 저장도 그대로 열려 있다).
            new BandSpecialCombo { Id = 12, Species = new[] { "starcat", "sheep" }, Song = BandSongId.MorningStar, NameKey = "band.special.morningstar" },
        };

        /// <summary>이 곡을 여는 기본 궁합. 없으면 null(궁합으로 열리는 곡이 아님). 곡과 어울림(SongMatch)은 멜만 늘리고 여는 곡이 없다.</summary>
        public static BandCombo? ComboFor(BandSongId song)
        {
            switch (song)
            {
                case BandSongId.MoonLullaby: return BandCombo.NightChorus;   // 밤의 합창 → 달빛 자장가
                case BandSongId.ForestRun: return BandCombo.BigBeat;         // 큰 박자 → 숲길 달리기
                case BandSongId.RainyTeahouse: return BandCombo.Duet;        // 이중주 → 비 오는 찻집
                case BandSongId.MarketGroove: return BandCombo.Groove;       // 그루브 → 벨벳 셔플(예전 장터 그루브 자리)
                case BandSongId.HillMarch: return BandCombo.FullBand;        // 풀 편성 → 언덕 위 행진
                case BandSongId.HomeFields: return BandCombo.Hometown;       // 고향 → 고향 들판
                case BandSongId.RoundSong: return BandCombo.OneVoice;        // 한목소리 → 돌림노래
                case BandSongId.StarSolo: return BandCombo.StarSolo;         // 금빛 독주 → 별빛 독주
                default: return null;
            }
        }

        /// <summary>이 곡을 여는 특별 궁합. 없으면 null.</summary>
        public static BandSpecialCombo SpecialFor(BandSongId song, IList<BandSpecialCombo> table)
        {
            for (int i = 0; i < table.Count; i++) if (table[i].Song == song) return table[i];
            return null;
        }

        /// <summary>
        /// "별보다 크게" 퀘스트가 끝나면 FoundSpecialCombos에 적을 번호(특별 궁합 번호와 겹치지 않게 다시 쓰지 않는다).
        /// 퀘스트가 게임에 이어지기 전까지는 공연 테스트 메뉴에서만 칠 수 있다.
        /// </summary>
        public const int LouderStarsQuestId = 9;

        /// <summary>"부치지 못한 편지" 퀘스트가 끝나면 FoundSpecialCombos에 적을 번호(UnsentLetterRules).</summary>
        public const int UnsentLetterQuestId = 10;

        /// <summary>퀘스트로 여는 곡이 끝났을 때 FoundSpecialCombos에 적히는 번호.</summary>
        public static int QuestIdFor(BandSongId song)
        {
            if (song == BandSongId.LouderStars) return LouderStarsQuestId;
            if (song == BandSongId.UnsentLetter) return UnsentLetterQuestId;
            return StormQuestRules.SongComboId;
        }

        /// <summary>궁합이 아니라 퀘스트로 여는 곡인지(잠긴 곡 버튼 글도 이것으로 나눈다). 퀘스트 스위치를 끄면 처음부터 열린다.</summary>
        public static bool NeedsQuest(BandSongId song)
        {
            return Enabled && (song == BandSongId.LouderStars || song == BandSongId.UnsentLetter || (StormQuestRules.Enabled && song == StormQuestRules.Song));
        }

        /// <summary>궁합 조건으로 보면 열렸는지. 궁합으로 열리는 곡이 아니면 true(다른 조건은 BandSongBook이 본다).</summary>
        public static bool IsOpenByCombos(SaveData save, BandSongId song)
        {
            // 폭풍 추격은 퀘스트 성공 때 적는 번호로 연다. 예전에 특별 궁합 4번으로 열어 둔 저장도 같은 번호라 그대로 열려 있다.
            if (NeedsQuest(song)) return save.FoundSpecialCombos != null && save.FoundSpecialCombos.Contains(QuestIdFor(song));
            var medley = BandInstrumentSongs.ForSong(song);
            if (Enabled && medley != null) return BandInstrumentSongs.IsOpen(save, medley);
            return IsOpenByCombos(save, song, Special);
        }

        public static bool IsOpenByCombos(SaveData save, BandSongId song, IList<BandSpecialCombo> table)
        {
            if (!Enabled) return true;
            var combo = ComboFor(song);
            if (combo.HasValue && (save.FoundCombos == null || !save.FoundCombos.Contains((int)combo.Value))) return false;
            var special = SpecialFor(song, table);
            if (special != null && (save.FoundSpecialCombos == null || !save.FoundSpecialCombos.Contains(special.Id))) return false;
            return true;
        }

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>
        /// 시험용 저장(공연 테스트 메뉴)에서 궁합으로 잠긴 곡을 모두 연다: 기본 궁합·특별 궁합을 다 찾은 것으로 적는다.
        /// 왜: 곡 열기 규칙이 생긴 뒤 테스트 메뉴에서 잠긴 곡을 고르면 공연이 시작되지 않았다(시작 눌러도 무반응 버그).
        /// </summary>
        public static void OpenAllForTest(SaveData save)
        {
            for (int c = 0; c < BandRules.ComboCount; c++)
                if (!save.FoundCombos.Contains(c)) save.FoundCombos.Add(c);
            if (save.FoundSpecialCombos == null) save.FoundSpecialCombos = new List<int>();
            foreach (var sp in Special)
                if (!save.FoundSpecialCombos.Contains(sp.Id)) save.FoundSpecialCombos.Add(sp.Id);
            foreach (var medley in BandInstrumentSongs.All) // 악기는 주지 않고 곡만 연다
                if (!save.FoundSpecialCombos.Contains(medley.OpenId)) save.FoundSpecialCombos.Add(medley.OpenId);
            if (!save.FoundSpecialCombos.Contains(StormQuestRules.SongComboId)) save.FoundSpecialCombos.Add(StormQuestRules.SongComboId);
            if (!save.FoundSpecialCombos.Contains(LouderStarsQuestId)) save.FoundSpecialCombos.Add(LouderStarsQuestId);
            if (!save.FoundSpecialCombos.Contains(UnsentLetterQuestId)) save.FoundSpecialCombos.Add(UnsentLetterQuestId);
            BandSongVersions.OpenAllForTest(save);
        }
#endif

        /// <summary>이 라비 종이 들어 있는 특별 궁합. 없으면 null(한 종은 특별 궁합 하나에만 든다, 테스트 SpecialTableIsSound).</summary>
        public static BandSpecialCombo SpecialWith(string speciesId)
        {
            for (int i = 0; i < Special.Length; i++)
                if (System.Array.IndexOf(Special[i].Species, speciesId) >= 0) return Special[i];
            return null;
        }

        /// <summary>특별 궁합에서 이 라비의 짝(나머지 첫 종).</summary>
        public static string PartnerOf(BandSpecialCombo special, string speciesId)
        {
            foreach (var sp in special.Species) if (sp != speciesId) return sp;
            return null;
        }

        /// <summary>
        /// 꼬마 다온이 귀띔할 특별 궁합 하나: 아직 못 이뤘고, 목장에 그 라비가 한 종 이상 있는 것.
        /// 둘 다 있는 것을 먼저(바로 해 볼 수 있는 목표). 날마다 같은 조건이면 표 순서대로 돌아가며 고른다. 없으면 null.
        /// </summary>
        public static BandSpecialCombo ClueForRanch(SaveData save, out string owned, out string missing)
        {
            owned = missing = null;
            BandSpecialCombo best = null;
            int bestHave = 0;
            for (int k = 0; k < Special.Length; k++)
            {
                var sp = Special[(k + save.Day) % Special.Length];
                if (save.FoundSpecialCombos.Contains(sp.Id)) continue;
                string have = null, lack = null;
                int count = 0;
                foreach (var species in sp.Species)
                {
                    bool inRanch = false;
                    foreach (var m in save.Ranch) if (m.SpeciesId == species) { inRanch = true; break; }
                    if (inRanch) { count++; if (have == null) have = species; }
                    else if (lack == null) lack = species;
                }
                if (count == 0 || count <= bestHave) continue;
                best = sp; bestHave = count; owned = have; missing = lack;
            }
            return best;
        }

        /// <summary>무대에 선 라비로 이룬 특별 궁합을 result에 담는다(다시 쓰는 목록).</summary>
        public static void FindSpecial(IList<MonsterInstance> members, IList<BandSpecialCombo> table, List<BandSpecialCombo> result)
        {
            result.Clear();
            for (int i = 0; i < table.Count; i++)
            {
                var sp = table[i].Species;
                bool all = sp != null && sp.Length > 0;
                for (int k = 0; all && k < sp.Length; k++)
                {
                    bool has = false;
                    for (int m = 0; m < members.Count && !has; m++) has = members[m] != null && members[m].SpeciesId == sp[k];
                    all = has;
                }
                if (all) result.Add(table[i]);
            }
        }

        /// <summary>새로 이룬 특별 궁합을 저장에 적는다. 처음 이룬 것만 newOnes에 담는다.</summary>
        public static void Record(SaveData save, IList<MonsterInstance> members, IList<BandSpecialCombo> table, List<BandSpecialCombo> newOnes)
        {
            if (save.FoundSpecialCombos == null) save.FoundSpecialCombos = new List<int>();
            FindSpecial(members, table, newOnes);
            for (int i = newOnes.Count - 1; i >= 0; i--)
            {
                if (save.FoundSpecialCombos.Contains(newOnes[i].Id)) { newOnes.RemoveAt(i); continue; }
                save.FoundSpecialCombos.Add(newOnes[i].Id);
            }
        }
    }
}
