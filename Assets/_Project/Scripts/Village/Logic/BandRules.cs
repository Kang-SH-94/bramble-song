// 역할: 하모니 밴드(라비 악단) 규칙. 무대 자리 수, 라비마다 맡는 파트와 연주 버릇, 자리 배치, 궁합(편성 보너스), 하루 한 번 공연 보상.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창(StagePanel)과 공연 화면이 이 함수만 부르고 숫자를 직접 쓰지 않는다.
// 왜: 이 게임의 중심은 음악이다. 길들인 라비를 모으는 이유를 "내 악단을 꾸린다"로 넓힌다.
//     라비마다 파트(리듬·베이스·화음·주선율·반짝이)와 버릇(같은 파트 안에서도 다른 연주 방식)이 달라서,
//     누구를 세우느냐에 따라 같은 곡이 다르게 들리고 궁합이 바뀐다.
// 참고: Incredibox(캐릭터마다 비트·효과·선율·목소리 한 겹, 특정 조합이 보너스를 연다),
//      My Singing Monsters(괴물마다 곡의 한 겹을 맡고 모일수록 곡이 완성된다).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>악단 파트. 저장·번역 키에 숫자로 쓰이므로 끝에만 추가한다.</summary>
    public enum BandPart { Rhythm = 0, Bass = 1, Harmony = 2, Melody = 3, Sparkle = 4 }

    /// <summary>
    /// 궁합(편성 보너스). 화면에서는 "합주 보너스"라고 부른다("궁합"이 무슨 뜻인지 모르겠다는 사용자 지적). 코드 주석의 궁합 = 화면의 합주 보너스.
    /// 저장(찾은 궁합 목록)에 숫자로 들어가므로 끝에만 추가하고 숫자를 직접 적는다.
    /// </summary>
    public enum BandCombo
    {
        Groove = 0,      // 리듬 + 베이스
        FullBand = 1,    // 다섯 파트가 다 있다
        Hometown = 2,    // 같은 서식지 라비가 셋 이상
        OneVoice = 3,    // 셋 이상이 모두 같은 악기를 좋아한다
        Duet = 4,        // 주선율이 둘 이상
        StarSolo = 5,    // 금빛·드문 라비가 주선율
        BigBeat = 6,     // 리듬이 둘 이상
        SongMatch = 7,   // 곡이 살리는 파트가 무대에 있다
        NightChorus = 8, // 셋 이상이 모두 밤에 나오는 라비
    }

    /// <summary>라비 한 종의 악단 소리: 파트, 버릇(0~2), 소리 내는 악기.</summary>
    public struct BandVoice
    {
        public BandPart Part;
        public int Style;
        public Instrument Tone;
    }

    public enum ConcertResult { Played = 0, AlreadyPlayed = 1, NoStage = 2, NoMembers = 3, SongLocked = 4 }

    public enum SeatResult { Done = 0, NoSeat = 1, NotInRanch = 2, StillKid = 3 }

    public static class BandRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 무대 건물과 창이 마을에서 사라진다.</summary>
        public static readonly bool Enabled = true;

        public const int MaxSeats = 5;
        public const int PartCount = 5;
        public const int ComboCount = 9;
        // 궁합이 서는 마리 수. 궁합 설명 글(band.combo.*.desc)의 "둘·셋 이상"과 같아야 한다(RuleTextNumbersTests).
        public const int HometownMin = 3, OneVoiceMin = 3, DuetMin = 2, BigBeatMin = 2, NightChorusMin = 3;

        /// <summary>공연에 선 라비가 받는 경험치.</summary>
        public const int ConcertExp = 6;

        /// <summary>무대 레벨별 자리 수: 1레벨 3자리, 2레벨 4자리, 3레벨 5자리.</summary>
        public static int SeatCount(int stageLevel)
        {
            return stageLevel <= 0 ? 0 : stageLevel == 1 ? 3 : stageLevel == 2 ? 4 : 5;
        }

        public static string PartKey(BandPart p)
        {
            return PartKeys[(int)p];
        }

        public static string ComboKey(BandCombo c)
        {
            return ComboKeys[(int)c];
        }

        public static string ComboDescKey(BandCombo c)
        {
            return ComboDescKeys[(int)c];
        }

        // 키 글자는 화면이 자주 부르므로 처음에 한 번만 만든다(매 프레임 문자열 합치기 금지).
        private static readonly string[] PartKeys = { "band.part.rhythm", "band.part.bass", "band.part.harmony", "band.part.melody", "band.part.sparkle" };
        private static readonly string[] ComboKeys =
        {
            "band.combo.groove", "band.combo.fullband", "band.combo.hometown", "band.combo.onevoice", "band.combo.duet",
            "band.combo.starsolo", "band.combo.bigbeat", "band.combo.songmatch", "band.combo.nightchorus",
        };
        private static readonly string[] ComboDescKeys =
        {
            "band.combo.groove.desc", "band.combo.fullband.desc", "band.combo.hometown.desc", "band.combo.onevoice.desc", "band.combo.duet.desc",
            "band.combo.starsolo.desc", "band.combo.bigbeat.desc", "band.combo.songmatch.desc", "band.combo.nightchorus.desc",
        };

        /// <summary>궁합 하나가 공연 멜에 더하는 몫(0.25 = +25%).</summary>
        public static double ComboBonus(BandCombo c)
        {
            switch (c)
            {
                case BandCombo.FullBand: return 0.5;
                case BandCombo.Groove: return 0.25;
                case BandCombo.StarSolo: return 0.3;
                default: return 0.2;
            }
        }

        // ---------- 라비마다 파트와 버릇 ----------

        /// <summary>
        /// 종마다 파트와 버릇. 몸집·습성에 맞췄다: 땅을 두드리는 두더지·고슴도치는 리듬, 큰 곰·거북은 낮은 베이스,
        /// 사슴·달팽이처럼 느긋한 라비는 화음, 새·여우는 주선율, 나비·나방·도깨비불은 반짝이.
        /// 표에 없는 종(새로 더한 종)은 좋아하는 악기로 정한다(VoiceOf).
        /// </summary>
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly Dictionary<string, int> VoiceTable = new Dictionary<string, int>
        {
            // 리듬 (북): 0 쿵짝, 1 셰이커, 2 엇박
            { "mole", P(BandPart.Rhythm, 0) }, { "boar", P(BandPart.Rhythm, 0) },
            { "squirrel", P(BandPart.Rhythm, 1) }, { "hedgehog", P(BandPart.Rhythm, 1) },
            { "crab", P(BandPart.Rhythm, 2) }, { "lizard", P(BandPart.Rhythm, 2) }, { "panther", P(BandPart.Rhythm, 2) },
            // 베이스: 0 길게, 1 걷는 베이스, 2 옥타브 튕김
            { "bear", P(BandPart.Bass, 0) }, { "turtle", P(BandPart.Bass, 0) },
            { "toad", P(BandPart.Bass, 1) }, { "newt", P(BandPart.Bass, 1) },
            { "wolf", P(BandPart.Bass, 2) }, { "croc", P(BandPart.Bass, 2) },
            // 화음: 0 긴 화음, 1 펼침화음, 2 뒷박 찍기
            { "deer", P(BandPart.Harmony, 0) }, { "snail", P(BandPart.Harmony, 0) },
            { "sheep", P(BandPart.Harmony, 1) }, { "carp", P(BandPart.Harmony, 1) }, { "rabbit", P(BandPart.Harmony, 1) },
            { "otter", P(BandPart.Harmony, 2) }, { "owl", P(BandPart.Harmony, 2) },
            // 주선율: 0 그대로, 1 한 옥타브 위, 2 꾸밈음
            { "mouse", P(BandPart.Melody, 0) }, { "raccoon", P(BandPart.Melody, 0) },
            { "bird", P(BandPart.Melody, 1) }, { "bat", P(BandPart.Melody, 1) },
            { "fox", P(BandPart.Melody, 2) }, { "hawk", P(BandPart.Melody, 2) }, { "bison", P(BandPart.Melody, 0) }, { "songbird", P(BandPart.Melody, 2) },
            // 반짝이: 0 마디 끝 반짝, 1 메아리, 2 쉼표 채우기
            { "butterfly", P(BandPart.Sparkle, 0) }, { "moth", P(BandPart.Sparkle, 1) },
            { "snake", P(BandPart.Sparkle, 1) }, { "wisp", P(BandPart.Sparkle, 2) },
            // 동물이 아닌 라비(12-28): 메아리꼬마는 메아리, 화음버섯은 셋이 함께 긴 화음
            { "dandelion", P(BandPart.Melody, 1) }, { "catkin", P(BandPart.Melody, 0) }, { "mushtrio", P(BandPart.Harmony, 0) },
            { "echoling", P(BandPart.Sparkle, 1) }, { "geode", P(BandPart.Sparkle, 0) }, { "konpeito", P(BandPart.Sparkle, 2) },
            { "crackle", P(BandPart.Rhythm, 1) }, // 지지직거리는 소리가 셰이커 같다
        };

        private static int P(BandPart part, int style)
        {
            return (int)part * 10 + style;
        }

        public static BandVoice VoiceOf(MonsterSpec spec)
        {
            int code;
            BandPart part;
            int style;
            if (spec != null && VoiceTable.TryGetValue(spec.Id, out code))
            {
                part = (BandPart)(code / 10);
                style = code % 10;
            }
            else
            {
                var liked = spec != null ? spec.LikedInstrument : Instrument.Flute;
                part = liked == Instrument.Drum ? BandPart.Rhythm : liked == Instrument.Harp ? BandPart.Harmony : BandPart.Melody;
                style = 0;
            }
            return new BandVoice { Part = part, Style = style, Tone = ToneFor(part, spec) };
        }

        /// <summary>파트마다 소리 내는 악기. 주선율·반짝이는 그 라비가 좋아하는 악기 소리(북이면 피리)로 낸다.</summary>
        private static Instrument ToneFor(BandPart part, MonsterSpec spec)
        {
            switch (part)
            {
                case BandPart.Rhythm: return Instrument.Drum;
                case BandPart.Bass:
                case BandPart.Harmony: return Instrument.Harp;
                default:
                    return spec != null && spec.LikedInstrument == Instrument.Harp ? Instrument.Harp : Instrument.Flute;
            }
        }

        // ---------- 자리 배치 ----------

        /// <summary>저장의 자리 목록을 무대 레벨에 맞춰 정리한다: 길이를 맞추고, 목장에 없는 라비(팔았음)는 비운다.</summary>
        public static void Normalize(SaveData save)
        {
            while (save.BandSeats.Count < MaxSeats) save.BandSeats.Add(0);
            while (save.BandSeats.Count > MaxSeats) save.BandSeats.RemoveAt(save.BandSeats.Count - 1);
            int seats = SeatCount(save.LevelOf(BuildingId.Stage));
            for (int i = 0; i < MaxSeats; i++)
            {
                int id = save.BandSeats[i];
                if (id == 0) continue;
                if (i >= seats || save.FindMonster(id) == null || save.BandSeats.IndexOf(id) != i) save.BandSeats[i] = 0;
            }
        }

        /// <summary>라비를 자리에 세운다. 이미 다른 자리에 있으면 옮긴다. monsterId가 0이면 자리를 비운다.</summary>
        public static SeatResult Seat(SaveData save, int seat, int monsterId)
        {
            Normalize(save);
            if (seat < 0 || seat >= SeatCount(save.LevelOf(BuildingId.Stage))) return SeatResult.NoSeat;
            if (monsterId != 0 && save.FindMonster(monsterId) == null) return SeatResult.NotInRanch;
            if (monsterId != 0 && LabiGrowthRules.IsKid(save.FindMonster(monsterId))) return SeatResult.StillKid;
            if (monsterId != 0)
            {
                int old = save.BandSeats.IndexOf(monsterId);
                if (old >= 0) save.BandSeats[old] = 0;
            }
            save.BandSeats[seat] = monsterId;
            return SeatResult.Done;
        }

        /// <summary>빈 자리 중 첫 자리에 세운다. 이미 서 있으면 내린다(목록에서 눌러 넣고 빼기). 자리가 없으면 NoSeat.</summary>
        public static SeatResult Toggle(SaveData save, int monsterId)
        {
            Normalize(save);
            int at = save.BandSeats.IndexOf(monsterId);
            if (at >= 0) { save.BandSeats[at] = 0; return SeatResult.Done; }
            int seats = SeatCount(save.LevelOf(BuildingId.Stage));
            for (int i = 0; i < seats; i++)
                if (save.BandSeats[i] == 0) return Seat(save, i, monsterId);
            return SeatResult.NoSeat;
        }

        /// <summary>무대에 선 라비(자리 순서, 빈 자리 빼고). result는 다시 쓰는 목록(새로 만들지 않게).</summary>
        public static void Members(SaveData save, List<MonsterInstance> result)
        {
            result.Clear();
            int seats = SeatCount(save.LevelOf(BuildingId.Stage));
            for (int i = 0; i < seats && i < save.BandSeats.Count; i++)
            {
                var m = save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                if (m != null) result.Add(m);
            }
        }

        // ---------- 궁합 ----------

        /// <summary>이 편성과 곡으로 이뤄지는 궁합. result는 다시 쓰는 목록.</summary>
        public static void Combos(IList<MonsterInstance> members, BandSongId song, List<BandCombo> result)
        {
            result.Clear();
            if (members.Count == 0) return;
            var partCount = new int[PartCount];
            var habitatCount = new int[4];
            int flute = 0, drum = 0, harp = 0, night = 0;
            bool starLead = false;
            foreach (var m in members)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                var voice = VoiceOf(spec);
                partCount[(int)voice.Part]++;
                if (spec == null) continue;
                foreach (var h in spec.Habitats) habitatCount[(int)h]++;
                if (spec.LikedInstrument == Instrument.Flute) flute++;
                else if (spec.LikedInstrument == Instrument.Drum) drum++;
                else harp++;
                if (System.Array.IndexOf(spec.Times, TimeSlot.Night) >= 0) night++;
                if (voice.Part == BandPart.Melody && (m.IsVariant || spec.IsRare)) starLead = true;
            }
            if (partCount[(int)BandPart.Rhythm] > 0 && partCount[(int)BandPart.Bass] > 0) result.Add(BandCombo.Groove);
            bool all = true;
            for (int i = 0; i < PartCount; i++) if (partCount[i] == 0) all = false;
            if (all) result.Add(BandCombo.FullBand);
            for (int i = 0; i < habitatCount.Length; i++)
                if (habitatCount[i] >= HometownMin) { result.Add(BandCombo.Hometown); break; }
            int n = members.Count;
            if (n >= OneVoiceMin && (flute == n || drum == n || harp == n)) result.Add(BandCombo.OneVoice);
            if (partCount[(int)BandPart.Melody] >= DuetMin) result.Add(BandCombo.Duet);
            if (starLead) result.Add(BandCombo.StarSolo);
            if (partCount[(int)BandPart.Rhythm] >= BigBeatMin) result.Add(BandCombo.BigBeat);
            if (partCount[(int)BandSongBook.Get(song).FeaturedPart] > 0) result.Add(BandCombo.SongMatch);
            if (n >= NightChorusMin && night == n) result.Add(BandCombo.NightChorus);
        }

        public static double TotalBonus(IList<BandCombo> combos)
        {
            double b = 0;
            for (int i = 0; i < combos.Count; i++) b += ComboBonus(combos[i]);
            return b;
        }

        // ---------- 공연 ----------

        public static bool PlayedToday(SaveData save)
        {
            return save.Day > 0 && save.ConcertDay == save.Day;
        }

        public static ConcertResult Check(SaveData save, BandSongId song)
        {
            var r = CanPlay(save, song);
            if (r != ConcertResult.Played) return r;
            return PlayedToday(save) ? ConcertResult.AlreadyPlayed : ConcertResult.Played;
        }

        /// <summary>
        /// 무대에 올라 연주할 수 있는지(보상과 상관없이). 오늘 보상을 받았어도 기록 도전은 몇 번이고 할 수 있다.
        /// </summary>
        public static ConcertResult CanPlay(SaveData save, BandSongId song)
        {
            if (save.LevelOf(BuildingId.Stage) <= 0) return ConcertResult.NoStage;
            if (!BandSongBook.IsUnlocked(save, song)) return ConcertResult.SongLocked;
            for (int i = 0; i < save.BandSeats.Count; i++)
                if (save.BandSeats[i] != 0 && save.FindMonster(save.BandSeats[i]) != null) return ConcertResult.Played;
            return ConcertResult.NoMembers;
        }

        /// <summary>
        /// 연습할 수 있는지. 무대에 라비가 없어도 된다: 연습은 점수도 보상도 없고 노트를 익히는 일이라 라비가 필요 없다(사용자 지적).
        /// </summary>
        public static ConcertResult CanPractice(SaveData save, BandSongId song)
        {
            var r = CanPlay(save, song);
            return r == ConcertResult.NoMembers ? ConcertResult.Played : r;
        }

        /// <summary>
        /// 공연 멜(궁합 전). 라비마다 2 + 등급 + 레벨/2. 파트가 다양할수록 소리가 꽉 차므로 파트 종류마다 +2.
        /// </summary>
        public static int BaseCoins(IList<MonsterInstance> members)
        {
            int coins = 0;
            var seen = new bool[PartCount];
            foreach (var m in members)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                coins += 2 + (spec != null ? spec.Grade : 1) + m.Level / 2;
                var part = VoiceOf(spec).Part;
                if (!seen[(int)part]) { seen[(int)part] = true; coins += 2; }
            }
            return coins;
        }

        /// <summary>미리 보기용: 이 편성으로 공연하면 받을 멜.</summary>
        public static int PreviewCoins(IList<MonsterInstance> members, IList<BandCombo> combos)
        {
            return (int)System.Math.Round(BaseCoins(members) * (1 + TotalBonus(combos)));
        }

        /// <summary>
        /// 공연한다: 하루 한 번. 멜을 받고, 선 라비는 경험치를 받으며, 처음 이룬 궁합을 기록한다.
        /// newCombos에 이번에 처음 찾은 궁합을 담는다(알림용, 다시 쓰는 목록).
        /// </summary>
        public static ConcertResult Perform(SaveData save, BandSongId song, IRandom random, List<MonsterInstance> members,
            List<BandCombo> combos, List<BandCombo> newCombos, out int coins, out int levelUps)
        {
            return Perform(save, song, random, members, combos, newCombos, 1.0, out coins, out levelUps);
        }

        /// <summary>
        /// 공연 보상을 받는다(하루 한 번). multiplier는 연주 결과 배율(랭크 × 난이도 × 챌린지, BandRecords).
        /// </summary>
        public static ConcertResult Perform(SaveData save, BandSongId song, IRandom random, List<MonsterInstance> members,
            List<BandCombo> combos, List<BandCombo> newCombos, double multiplier, out int coins, out int levelUps)
        {
            coins = 0;
            levelUps = 0;
            newCombos.Clear();
            Normalize(save);
            var check = Check(save, song);
            if (check != ConcertResult.Played) return check;
            Members(save, members);
            Combos(members, song, combos);
            coins = (int)System.Math.Round(PreviewCoins(members, combos) * System.Math.Max(0, multiplier));
            // 목동 레벨 배율(12-17 재화 개편): 뒤 단계 값이 오르는 만큼 공연 벌이도 오른다.
            coins = ShepherdLevelRules.ScaleIncome(coins, ShepherdLevelRules.Level(save));
            save.Coins += coins;
            save.ConcertDay = save.Day;
            save.ConcertsDone++;
            // 목동 경험치는 보상을 받는 그날 첫 공연에만 (기록 도전으로 되풀이하는 공연은 이 함수에 오지 않는다, Check)
            ShepherdLevelRules.Gain(save, ShepherdLevelRules.ConcertExp);
            foreach (var m in members)
                if (m.GainExp(ConcertExp, random) > 0) levelUps++;
            foreach (var c in combos)
            {
                if (save.FoundCombos.Contains((int)c)) continue;
                save.FoundCombos.Add((int)c);
                newCombos.Add(c);
            }
            // 특별 궁합(정해진 라비 종을 함께 세움)도 적는다 → 라비 테마곡이 열린다(BandSongUnlocks). 공연 한 번에 한 번이라 목록을 새로 만든다.
            BandSongUnlocks.Record(save, members, BandSongUnlocks.Special, new List<BandSpecialCombo>());
            return ConcertResult.Played;
        }
    }
}
