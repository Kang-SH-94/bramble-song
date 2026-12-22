// 역할: 무대 창(하모니 밴드). 목장 라비를 무대 자리에 세우고, 곡을 고르고, 하루 한 번 공연을 연다. 궁합 목록과 무대 짓기도 여기서.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 무대 문 앞(또는 빈 터)에서 E를 누르면 연다.
// 공연 소리는 VillageScreen에 붙은 BandConcertPlayer가 박에 맞춰 낸다. 판단(자리, 궁합, 보상)은 모두 BandRules.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class StagePanel : VillagePanel
    {
        private readonly BuildingSection building;
        private readonly BandConcertPlayer player;
        private readonly BandConcert concert;

        /// <summary>공연(리듬 놀이)을 시작했으면 true. 마을 화면이 창을 닫고 공연 화면에 자리를 넘긴 뒤 false로 돌린다.</summary>
        public bool ConcertStarted;

        // 칸 크기(논리 픽셀)
        // 곡 버튼은 왼쪽 칸에 한 줄 셋(가장 긴 곡 이름 "どんぐりかくれんぼ" 108px이 들어가는 너비). 남는 곡은 아랫줄.
        private const int SongCols = 3;
        private static int SongRows { get { return (BandSongBook.Order.Length + SongCols - 1) / SongCols; } }

        // 다시 쓰는 목록(매 프레임 새로 만들지 않게)
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private readonly List<BandCombo> combos = new List<BandCombo>();
        private readonly List<BandNote> arranged = new List<BandNote>();

        // 글은 저장 값이 바뀔 때만 다시 만든다(그리기에서는 쓰기만 해서 매 프레임 할당이 없다).
        private int stamp = int.MinValue;
        private string helpText, concertReason, ranchTitle, comboCount;
        private readonly string[] seatNames = new string[BandRules.MaxSeats];
        private readonly string[] seatParts = new string[BandRules.MaxSeats];
        private readonly string[] seatPortraits = new string[BandRules.MaxSeats];
        private readonly int[] seatPartIndex = new int[BandRules.MaxSeats];
        private readonly string[] songLabels = new string[BandSongBook.Order.Length];
        private readonly bool[] songOpen = new bool[BandSongBook.Order.Length];
        private readonly List<string> pickNames = new List<string>();
        private readonly List<string> pickParts = new List<string>();
        private readonly List<int> pickPartIndex = new List<int>();
        private readonly List<string> pickPortraits = new List<string>();
        private readonly string[] comboNames = new string[BandRules.ComboCount];
        private readonly string[] comboDescs = new string[BandRules.ComboCount];
        // 목장 합주에서 들은(아직 공연으로 못 찾은) 궁합의 힌트 줄. null이면 힌트 없음(줄을 그리지 않는다).
        // hintSpecies: 그 합주의 라비 이름들. 칸 너비가 바뀔 때만 다시 맞춰 hintShown에 넣는다(매 프레임 문자열 만들기 금지).
        private readonly string[][] hintSpecies = new string[BandRules.ComboCount][];
        private readonly string[] hintShown = new string[BandRules.ComboCount];
        private float hintFitWidth = -1;
        // 특별 궁합 줄(이름 + 단서 한 줄).
        private readonly string[] specialNames = new string[BandSongUnlocks.Special.Length];
        private readonly string[] specialClues = new string[BandSongUnlocks.Special.Length];
        private readonly bool[] specialFound = new bool[BandSongUnlocks.Special.Length];
        private string specialCount;
        private readonly string[] comboBonus = new string[BandRules.ComboCount];
        private ConcertResult check, canPlay;
        // 악단 탭 칸 제목·버튼 글(시안 mockups/stage-panel)
        private string secSeats, secSongs, secMods, secConcert, onStageLabel, modLine, diffTitle;
        private readonly string[] diffNames = new string[BandChart.DifficultyCount];
        private readonly string[] diffSubs = new string[BandChart.DifficultyCount];
        // 키 수 고르기(난이도와 따로): BandChart.KeyPicks 순서 = 난이도대로 · 4키 · 6키 · 8키
        private readonly string[] keyPickLabels = new string[BandChart.KeyPicks.Length];
        private string keyTitle;
        private readonly string[] modNames = new string[5];
        private readonly string[] modBonus = new string[5];
        // 오른쪽 공연 칸
        private string concertSongLine, concertModLine, concertComboTitle, concertNoCombo, bestTitle, bestLine1, bestLine2, rewardLine1, rewardLine2;
        private readonly string[] comboPills = new string[BandRules.ComboCount];
        private int comboPillCount;
        private string previewLabel, stopPreviewLabel, startLabel;
        private int seatCount;
        // 궁합 탭
        private string comboListTitle, comboActiveLabel;
        // 기록 탭: 주간 의뢰 칸 + 곡별 최고 랭크 표 + 순위표
        private string weeklyTitle, weeklyTarget, weeklyCond, weeklyReward, weeklyState, weeklyPickLabel, recordsTitle;
        private bool weeklyDone;
        private readonly string[] recordSongNames = new string[BandSongBook.Order.Length];
        private readonly bool[] recordOpen = new bool[BandSongBook.Order.Length];
        private readonly string[,] recordCells = new string[BandSongBook.Order.Length, BandChart.DifficultyCount];
        private readonly int[,] recordRank = new int[BandSongBook.Order.Length, BandChart.DifficultyCount]; // -1 = 기록 없음
        private string boardTitle, boardEmpty;
        private readonly string[] boardScores = new string[LocalBandLeaderboard.Keep];
        private readonly string[] boardRanks = new string[LocalBandLeaderboard.Keep];
        private readonly int[] boardRankIndex = new int[LocalBandLeaderboard.Keep];
        private readonly string[] boardWho = new string[LocalBandLeaderboard.Keep];
        private readonly string[] boardMods = new string[LocalBandLeaderboard.Keep];
        private int boardCount;
        private readonly List<BandBoardEntry> boardList = new List<BandBoardEntry>();
        // 연습 탭
        private const int MaxCells = 20; // 칸 이름 자리 수. 칸 수는 BandPractice.CellCount(긴 곡은 네 마디가 한 칸, 지금 가장 긴 곡은 13칸)
        private readonly string[] barLabels = new string[MaxCells];
        // 노트가 내려오는 속도(악단 탭 단추 글, 연습 탭 지금 값)
        private readonly string[] noteSpeedLabels = new string[BandNoteSpeed.Steps.Length];
        private string noteSpeedTitle, noteSpeedNow;
        private string practiceHelp, practiceStepSong, practiceSongName, practiceDiffPill, practiceModPill, practiceChange,
            practiceStepPart, practicePartHelp, practiceFromMark, practiceToMark, practiceOnlyMark, practicePicked, practiceWhole,
            practiceStepSpeed, practiceSpeedNote, practiceStepAfter, practiceLoopNote, practiceCalibHint,
            loopOnLabel, loopOffLabel, practiceStartLabel, calibrateLabel;
        private int practiceCells;
        // 꾸미기 탭: 파트마다 이 파트를 맡은 라비(없으면 null = 무대 반주).
        private readonly string[] stylePartNames = new string[BandRules.PartCount];
        private readonly string[] styleWho = new string[BandRules.PartCount];
        private string styleHelp, styleTitle, styleLocked, styleOnShort, styleOff, styleSeated, styleHouse;
        private string stylePartsTitle, styleRendering, preparingLabel;
        private readonly string[] toneLabels = new string[BandRules.PartCount];
        private readonly List<int> styleTones = new List<int>();

        public StagePanel(VillageContext ctx, BandConcertPlayer player, BandConcert concert) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Stage);
            this.player = player;
            this.concert = concert;
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal { get { return Ctx.Save.LevelOf(BuildingId.Stage) > 0 ? TutorialSignal.StageOpened : TutorialSignal.None; } }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Stage); } }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Stage; } }

        protected override string[] Tabs
        {
            get
            {
                if (Ctx.Save.LevelOf(BuildingId.Stage) <= 0) return null;
                return new[]
                {
                    VillageText.Get("band.tab.band", "악단"), VillageText.Get("band.tab.combos", "궁합"), VillageText.Get("band.tab.records", "기록"), VillageText.Get("band.tab.practice", "연습"),
                    VillageText.Get("band.tab.style", "꾸미기"), VillageText.Get("village.tab.building", "건물"),
                };
            }
        }

        private bool ShowsBuilding { get { return Tabs == null || Tab == 5; } }

        public override void Open()
        {
            base.Open();
            stamp = int.MinValue;
            openedAt = Time.unscaledTime;
            BandRules.Normalize(Ctx.Save);
        }

        /// <summary>창을 닫으면 미리 듣기도 멈춘다(창 밖에서 소리만 남지 않게). 공연(리듬 놀이)은 공연 화면이 따로 맡는다.</summary>
        public override void OnClosed()
        {
            if (player != null && player.Playing) player.Stop();
        }

        private BandDifficulty SelectedDifficulty
        {
            get
            {
                int d = Ctx.Save.BandDifficultyPick;
                return d >= 0 && d < BandChart.DifficultyCount ? (BandDifficulty)d : BandDifficulty.Normal;
            }
        }

        // 노래 언어 칸(BandSongVersions). 비어 있으면 칸을 그리지 않는다.
        private readonly List<BandSongId> versionIds = new List<BandSongId>();
        private readonly List<string> versionLabels = new List<string>();
        private string versionTitle;
        private float VersionH { get { return versionIds.Count > 0 ? KeySecH + InnerGap : 0; } }

        private BandSongId SelectedSong
        {
            get
            {
                var id = (BandSongId)Ctx.Save.BandSong;
                if (System.Array.IndexOf(BandSongBook.Order, id) < 0 || !BandSongBook.IsUnlocked(Ctx.Save, id)) return BandSongId.Village;
                return BandSongVersions.Ensure(Ctx.Save, id, BrambleSong.Localization.Loc.Current); // 언어 버전이 있으면 고른 버전
            }
        }

        private void Rebuild()
        {
            var save = Ctx.Save;
            int now = ((VillageGui.Stamp(save) * 31 + save.BandSong) * 31 + save.BandDifficultyPick + save.BandRecords.Count * 7) * 31 + save.BandModifierPick;
            now = (now * 31 + save.BandKeyPick) * 31 + save.BandNoteSpeed;
            foreach (var rec in save.BandRecords) now = now * 31 + rec.BestScore;
            foreach (var e in save.BandBoard) now = now * 31 + e.Score;
            if (save.BandWeekly != null) now = now * 31 + save.BandWeekly.Week * 2 + (save.BandWeekly.Done ? 1 : 0);
            for (int i = 0; i < save.BandSeats.Count; i++) now = now * 31 + save.BandSeats[i];
            now = (now * 31 + save.JamHints.Count) * 31 + save.RanchJamDay; // 목장 합주 힌트가 늘거나 바뀌면 다시 만든다
            now = ((now * 31 + save.BandPracticeFrom) * 31 + save.BandPracticeTo) * 31 + (save.BandPracticeLoop ? 1 : 0);
            now = now * 31 + BandSongStyleRules.MutedMask(save, (BandSongId)save.BandSong); // 꾸미기를 바꾸면 다시 만든다
            for (int p = 0; p < BandRules.PartCount; p++) now = now * 7 + BandSongStyleRules.Tone(save, (BandSongId)save.BandSong, (BandPart)p);
            foreach (var v in save.BandSongVersions) now = (now * 31 + v.Picked) * 31 + v.Opened.Count * 2 + (v.AllOpen ? 1 : 0); // 노래 언어를 바꾸거나 새로 열면 다시 만든다
            if (now == stamp) return;
            stamp = now;
            BandRules.Normalize(save);
            seatCount = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
            var song = SelectedSong;
            BandRules.Members(save, members);
            BandRules.Combos(members, song, combos);
            check = BandRules.Check(save, song);
            canPlay = BandRules.CanPlay(save, song);
            var diff = SelectedDifficulty;
            string keys = VillageText.Get("band.keys", "키");
            for (int i = 0; i < BandChart.DifficultyCount; i++)
            {
                var rec = BandRecords.Find(save, song, (BandDifficulty)i);
                diffNames[i] = DifficultyName((BandDifficulty)i);
                string k = BandChart.KeyCount((BandDifficulty)i, save.BandKeyPick) + keys;
                diffSubs[i] = rec != null && rec.Plays > 0 && rec.BestScore > 0
                    ? VillageText.Format("band.diff.sub_best", "{0} · {1}", k, BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : ""))
                    : k;
            }
            // 오른쪽 공연 칸: 고른 곡·난이도, 켠 도전, 내 최고 기록(두 줄)
            concertSongLine = SongName(song) + " · " + DifficultyName(diff) + " " + BandChart.KeyCount(diff, save.BandKeyPick) + keys;
            string modTag = ModifierTag(save.BandModifierPick);
            concertModLine = modTag.Length == 0 ? VillageText.Get("band.concert.no_mod", "도전 없음")
                : VillageText.Get("band.mod.title", "도전") + ":" + modTag.Substring(2); // 앞의 " ·" 떼고 "도전: 빠르게 · 거울"
            bestTitle = VillageText.Get("band.concert.best", "내 최고 기록");
            var best = BandRecords.Find(save, song, diff);
            if (best != null && best.BestScore > 0)
            {
                bestLine1 = VillageText.Format("band.best.score", "{0}점 · {1}", best.BestScore.ToString("N0"),
                    BandPlaySession.RankText((BandRank)best.BestRank) + (best.AllPerfect ? " " + VillageText.Get("band.result.all_perfect", "올 퍼펙트!") : best.FullCombo ? " " + VillageText.Get("band.result.full_combo", "풀 콤보!") : ""));
                bestLine2 = VillageText.Format("band.best.more", "최대 콤보 {0} · {1}번 공연", best.BestCombo, best.Plays);
            }
            else
            {
                bestLine1 = VillageText.Get("band.record.none", "아직 기록이 없어요");
                bestLine2 = null;
            }
            previewLabel = VillageText.Get("band.preview", "미리 듣기");
            stopPreviewLabel = VillageText.Get("band.preview.stop", "듣기 멈추기");
            startLabel = VillageText.Get("band.start", "공연 시작");
            diffTitle = VillageText.Get("band.diff.title", "난이도");
            keyTitle = VillageText.Get("band.keymode.title", "키 수 · 노트 양은 난이도가 정해요");
            for (int i = 0; i < BandChart.KeyPicks.Length; i++)
                keyPickLabels[i] = BandChart.KeyPicks[i] == 0 ? VillageText.Get("band.keymode.auto", "난이도대로") : BandChart.KeyPicks[i] + keys;
            noteSpeedTitle = VillageText.Get("band.notespeed.title", "노트 속도 · 노래 빠르기는 그대로예요");
            for (int i = 0; i < BandNoteSpeed.Steps.Length; i++) noteSpeedLabels[i] = BandNoteSpeed.Steps[i] + "%";
            noteSpeedNow = BandNoteSpeed.Clamp(save.BandNoteSpeed) + "%";
            secSeats = VillageText.Get("band.sec.seats", "무대 자리");
            secMods = VillageText.Get("band.sec.mods", "도전 · 켤수록 보상이 늘어요");
            secConcert = VillageText.Get("band.sec.concert", "공연");
            onStageLabel = VillageText.Get("band.ranch.on_stage", "무대");
            concertComboTitle = VillageText.Get("band.concert.combo", "지금 궁합");
            concertNoCombo = VillageText.Get("band.concert.no_combo", "없어요 · 파트를 섞어 세워 봐요");
            comboListTitle = VillageText.Get("band.combo.list", "궁합 목록");
            comboActiveLabel = VillageText.Get("band.combo.active", "지금 켜짐");
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                modNames[i] = ModifierName(BandModifiers.All[i]);
                modBonus[i] = "+" + Mathf.RoundToInt((float)(BandModifiers.Bonus(BandModifiers.All[i]) * 100)) + "%";
            }
            int mods = save.BandModifierPick;
            modLine = mods == 0
                ? VillageText.Get("band.mod.none", "켜면 보상이 늘고, S 이상이면 금빛 기운 알을 얻을 수 있어요")
                : VillageText.Format("band.mod.line", "보상 ×{0} · S 이상이면 금빛 기운 알 {1}%", BandModifiers.Multiplier(mods).ToString("0.00"),
                    Mathf.RoundToInt((float)(BandModifiers.GoldenEggChance(mods, BandRank.S) * 100)));

            // 노래 언어: 둘 이상 열린 곡에서만 칸이 생긴다. 안 열린 언어는 자물쇠로 보여 준다.
            BandSongVersions.Choices(save, song, BandSongVersions.Ready, versionIds);
            versionTitle = VillageText.Get("band.version.title", "노래 언어");
            versionLabels.Clear();
            foreach (var v in versionIds) versionLabels.Add(LanguageName(BandSongVersions.LanguageOf(v).Value));

            RebuildStyle(save, song);
            helpText = VillageText.Get("band.help", "라비마다 맡는 파트가 달라요. 누구를 세우느냐에 따라 같은 곡도 다르게 들려요");
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var m = i < seatCount && save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                if (i >= seatCount)
                {
                    seatNames[i] = VillageText.Format("band.seat.locked", "무대 {0}레벨", LevelForSeat(i));
                    seatParts[i] = null;
                    seatPortraits[i] = null;
                }
                else if (m == null)
                {
                    seatNames[i] = VillageText.Get("band.seat.empty", "빈 자리");
                    seatParts[i] = null;
                    seatPortraits[i] = null;
                }
                else
                {
                    seatNames[i] = VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : "");
                    seatParts[i] = PartName(BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part);
                    seatPortraits[i] = Portrait(m);
                    seatPartIndex[i] = (int)BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part;
                }
            }

            int openSongs = 0;
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                var id = BandSongBook.Order[i];
                songOpen[i] = BandSongBook.IsUnlocked(save, id);
                if (songOpen[i]) openSongs++;
                songLabels[i] = songOpen[i] ? SongName(id) : LockedLabel(save, id);
            }
            secSongs = VillageText.Format("band.sec.songs", "곡 · {0}곡 열림 / {1}곡", openSongs, BandSongBook.Order.Length);

            // 지금 편성의 궁합 이름표("별빛 솔로 +30%")
            comboPillCount = 0;
            for (int i = 0; i < combos.Count && i < comboPills.Length; i++)
                comboPills[comboPillCount++] = ComboName(combos[i]) + " +" + Mathf.RoundToInt((float)(BandRules.ComboBonus(combos[i]) * 100)) + "%";

            int coins = ShepherdLevelRules.ScaleIncome(BandRules.PreviewCoins(members, combos), ShepherdLevelRules.Level(Ctx.Save)); // 공연 때 받는 값과 같게 레벨 배율을 곱한다
            concertReason = canPlay == ConcertResult.Played ? null : ConcertReason(canPlay);
            if (check == ConcertResult.AlreadyPlayed)
            {
                rewardLine1 = VillageText.Get("band.reward.done1", "오늘 보상은 받았어요");
                rewardLine2 = VillageText.Get("band.reward.done2", "기록 도전은 계속 할 수 있어요");
            }
            else
            {
                rewardLine1 = VillageText.Format("band.reward.short", "오늘 보상 약 +{0}멜", coins);
                rewardLine2 = VillageText.Get("band.reward.short2", "랭크·난이도가 높으면 더 받아요");
            }
            ranchTitle = VillageText.Get("band.ranch.title", "목장 라비 · 누르면 무대에 세우고, 한 번 더 누르면 내려요");

            pickNames.Clear(); pickParts.Clear(); pickPortraits.Clear(); pickPartIndex.Clear();
            foreach (var m in save.Ranch)
            {
                var part = BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part;
                pickNames.Add(VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : ""));
                pickParts.Add(PartName(part));
                pickPartIndex.Add((int)part);
                pickPortraits.Add(Portrait(m));
            }

            RebuildRecords(save);
            RebuildPractice(save, song, diff);

            hintFitWidth = -1; // 힌트가 바뀌었을 수 있으니 다음 그리기에서 다시 맞춘다
            comboCount = VillageText.Format("band.combo.found", "찾은 궁합 {0}/{1}", save.FoundCombos.Count, BandRules.ComboCount);
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                var c = (BandCombo)i;
                comboNames[i] = save.FoundCombos.Contains(i) ? ComboName(c) : "???";
                var hint = save.FoundCombos.Contains(i) ? null : RanchJamRules.HintFor(save, c);
                if (hint == null) hintSpecies[i] = null;
                else
                {
                    var names = new string[hint.Species.Count];
                    for (int k = 0; k < names.Length; k++) names[k] = VillageText.MonsterName(hint.Species[k]);
                    hintSpecies[i] = names;
                }
                comboDescs[i] = VillageText.Get(BandRules.ComboDescKey(c), ComboDescKo(c));
                comboBonus[i] = "+" + Mathf.RoundToInt((float)(BandRules.ComboBonus(c) * 100)) + "%";
            }
            RebuildSpecial(save);
        }

        private static int LevelForSeat(int seat)
        {
            for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++) if (BandRules.SeatCount(lv) > seat) return lv;
            return BuildingRules.MaxLevel;
        }

        private static string Portrait(MonsterInstance m)
        {
            return "monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0";
        }

        // ---------- 악단 탭 배치(논리 픽셀). 시안 mockups/stage-panel/stage-band.png ----------
        // 구역마다 제목 붙은 칸: 무대 자리 / 목장 라비 / 곡 / 난이도 / 키 수 / 노트 속도 / 도전 / (오른쪽) 공연. 칸 사이는 SecGap.
        private const float HelpH = 24, SeatSecH = 82, SecGap = 14, InnerGap = 12, DiffSecH = 50, KeySecH = 38, ModSecH = 64, RanchCardH = 36;
        private const int RanchCols = 3;
        private const float ConcertColW = 196;
        private const float SongRowH = 23;
        private static float SongSecH { get { return 10 + SongRows * SongRowH + 4; } }
        private float LeftColumnH { get { return SongSecH + InnerGap + VersionH + DiffSecH + InnerGap + KeySecH + InnerGap + KeySecH + InnerGap + ModSecH; } }
        private float RanchSecH { get { return Ctx.Save.Ranch.Count == 0 ? 36 : 12 + ((Ctx.Save.Ranch.Count + RanchCols - 1) / RanchCols) * (RanchCardH + 4); } }
        private float BandTabHeight() { return 2 + HelpH + SeatSecH + SecGap + LeftColumnH + SecGap + RanchSecH + 6; }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            Rebuild();
            float s = VillageGui.S;
            if (Tab == 1) return CombosHeight() * s;
            if (Tab == 2) return RecordsHeight() * s;
            if (Tab == 3) return PracticeHeight() * s;
            if (Tab == 4) return StyleHeight() * s;
            return BandTabHeight() * s;
        }

        // 창을 연 때(실제 시간). 무대를 지은 뒤 박자 맞춰 보기를 띄울 때를 잰다(StageCalibrationRules).
        private float openedAt;

        /// <summary>무대를 지은 뒤 처음 한 번: 도움말 카드가 닫히면 박자 맞춰 보기를 띄운다(사용자 12-17). 그리기 이벤트에서 한 번만 본다.</summary>
        private void MaybeAskCalibration()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            var data = BrambleSong.Settings.GameSettings.Data;
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui == null) return;
            bool cardPending = BrambleSong.Guide.Tutorial.Flow.Current(TutorialScreen.Village, BrambleSong.Guide.Tutorial.Enabled).Kind == PromptKind.Card;
            bool concertActive = concert != null && concert.State != BandConcert.Phase.Idle;
            // 튜토리얼을 건너뛰었거나(2회차 열림 방식) 꺼 둔 사람은 묻지 않는다.
            bool skipped = !BrambleSong.Guide.Tutorial.Enabled || Ctx.Save.HabitatUnlock == (int)HabitatUnlockMode.Skipped;
            if (!StageCalibrationRules.ShouldAsk(Ctx.Save.LevelOf(BuildingId.Stage) > 0, data.StageCalibrationAsked, skipped, cardPending,
                    ui.Top != null, concertActive, Time.unscaledTime - openedAt)) return;
            // 띄운 순간 적어 둔다: 닫기만 해도 다시 묻지 않는다(박자 맞춰 보기 첫 공연 안내와 같은 방식).
            data.StageCalibrationAsked = true;
            BrambleSong.Settings.GameSettings.Commit();
            if (player != null && player.Playing) player.Stop();
            Ctx.Toast(VillageText.Get("band.calibrate.first_stage", "공연 전에 소리만 듣고 박자를 한 번 맞춰 봐요"));
            ui.Push(new BrambleSong.UI.CalibrationScreen());
        }

        protected override void DrawContent(Rect r)
        {
            MaybeAskCalibration();
            if (ShowsBuilding) { building.Draw(r); return; }
            Rebuild();
            if (player != null && player.JustFinished) player.JustFinished = false;
            if (Tab == 1) { DrawCombos(r); return; }
            if (Tab == 2) { DrawRecords(r); return; }
            if (Tab == 3) { DrawPractice(r); return; }
            if (Tab == 4) { DrawStyle(r); return; }
            DrawBand(r);
        }

        private void DrawBand(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            bool playing = player != null && player.Playing;
            float x = r.x, w = r.width;
            float y = r.y + 2 * s;
            VillageGui.Label(new Rect(x + 2 * s, y, w - 4 * s, 16 * s), helpText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += HelpH * s;

            // 무대 자리: 다섯 칸. 선 라비는 파트 색 테 + 파트 이름표, 빈 자리는 점선 + "+", 잠긴 자리는 자물쇠.
            StageGui.Section(new Rect(x, y, w, SeatSecH * s), secSeats, UiSkin.Accent, "icon.hud.ranch");
            float gap = 6 * s;
            float sw = (w - 16 * s - gap * (BandRules.MaxSeats - 1)) / BandRules.MaxSeats;
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var card = new Rect(x + 8 * s + i * (sw + gap), y + 10 * s, sw, 64 * s);
                var nameR = new Rect(card.x + 2 * s, card.y + 34 * s, card.width - 4 * s, 14 * s);
                if (i >= seatCount)
                {
                    StageGui.Card(card, UiSkin.RoleLock, UiSkin.RoleLockEdge);
                    StageGui.Lock(Mathf.Round(card.center.x - 6 * s), card.y + 12 * s, 2, UiSkin.RoleLockText);
                    VillageGui.Label(new Rect(nameR.x, card.y + 40 * s, nameR.width, 14 * s), seatNames[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, UiSkin.RoleLockText);
                    continue;
                }
                if (seatPortraits[i] == null)
                {
                    StageGui.EmptySlot(card);
                    VillageGui.Label(new Rect(nameR.x, card.y + 40 * s, nameR.width, 14 * s), seatNames[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
                    continue;
                }
                var col = UiSkin.PartColors[seatPartIndex[i]];
                bool lit = playing && player.SeatLit(i); // 연주 중에는 음을 낸 자리가 금빛으로 반짝인다
                StageGui.Card(card, lit ? UiSkin.Darken(UiSkin.RoleGold, 0.35f) : UiSkin.Selected, UiSkin.Darken(col, 0.2f));
                Hud.Fill(new Rect(card.x + s, card.y + s, card.width - 2 * s, 2 * s), col);
                var well = new Rect(Mathf.Round(card.center.x - 17 * s), card.y + 5 * s, 34 * s, 28 * s);
                Hud.Fill(well, VillageGui.CardLo);
                VillageGui.Icon(well, seatPortraits[i], 1);
                VillageGui.Label(nameR, seatNames[i], VillageGui.BodySize, TextAnchor.MiddleCenter, true);
                float pw = StageGui.PillWidth(seatParts[i]);
                StageGui.Pill(Mathf.Round(card.center.x - pw / 2), card.y + 49 * s, seatParts[i], col);
                // 선 라비를 누르면 내린다(공연 중에는 바꾸지 않는다).
                if (!playing && save.BandSeats[i] != 0 && GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    BandRules.Seat(save, i, 0);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SeatSecH + SecGap) * s;

            // 목장 라비: 누르면 무대에 세우고 한 번 더 누르면 내린다. 무대에 선 라비는 금빛 테 + "무대" 표.
            // 무대 자리 바로 아래에 둔다: 자리(위)와 목장 목록(맨 아래)을 오르내리며 고르던 불편(사용자 지적). 곡·난이도는 그 아래.
            StageGui.Section(new Rect(x, y, w, RanchSecH * s), ranchTitle, VillageGui.Good, "icon.hud.ranch");
            if (save.Ranch.Count == 0)
                VillageGui.Label(new Rect(x + 12 * s, y + 10 * s, w - 24 * s, 18 * s), VillageText.Get("band.ranch.empty", "목장에 라비가 없어요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            float cw = (w - 16 * s - (RanchCols - 1) * gap) / RanchCols;
            for (int i = 0; i < save.Ranch.Count && i < pickNames.Count; i++)
            {
                var m = save.Ranch[i];
                bool on = save.BandSeats.Contains(m.Id);
                var card = new Rect(x + 8 * s + (i % RanchCols) * (cw + gap), y + 10 * s + (i / RanchCols) * (RanchCardH + 4) * s, cw, RanchCardH * s);
                StageGui.Card(card, on ? UiSkin.Selected : UiSkin.NoteFill, on ? UiSkin.Accent : UiSkin.Line);
                var well = new Rect(card.x + 3 * s, card.y + 3 * s, 30 * s, 30 * s);
                Hud.Fill(well, VillageGui.CardLo);
                VillageGui.Icon(well, pickPortraits[i], 1);
                float tx = well.xMax + 5 * s;
                VillageGui.Label(new Rect(tx, card.y + 2 * s, card.xMax - tx - 4 * s, 16 * s), pickNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                StageGui.Pill(tx, card.y + 19 * s, pickParts[i], UiSkin.PartColors[pickPartIndex[i]]);
                if (on)
                {
                    float bwid = StageGui.BadgeWidth(onStageLabel);
                    StageGui.Badge(new Rect(card.xMax - bwid - 3 * s, card.y + 19 * s, bwid, 13 * s), onStageLabel, UiSkin.Accent, UiSkin.RoleGoldInk);
                }
                if (!playing && GUI.Button(card, GUIContent.none, GUIStyle.none)) Toggle(m.Id);
            }
            y += (RanchSecH + SecGap) * s;

            // 오른쪽 공연 칸은 폭을 고정(실행 버튼·두 줄 정보가 들어가는 너비), 나머지가 왼쪽 고르기 칸.
            float rw = ConcertColW * s, lw = w - rw - 8 * s;
            float rx = x + lw + 8 * s;
            float top = y;

            // 곡 고르기: 열린 곡 = 나무색, 고른 곡 = 금빛, 잠긴 곡 = 회색 + 자물쇠
            StageGui.Section(new Rect(x, y, lw, SongSecH * s), secSongs, UiSkin.Accent, "icon.flute");
            float bw = (lw - 16 * s - 4 * s * (SongCols - 1)) / SongCols;
            var selected = BandSongVersions.BaseOf(SelectedSong);
            for (int i = 0; i < songLabels.Length; i++)
            {
                var id = BandSongBook.Order[i];
                var look = !songOpen[i] ? StageGui.Look.Locked : id == selected ? StageGui.Look.Selected : StageGui.Look.Normal;
                var br = new Rect(x + 8 * s + (i % SongCols) * (bw + 4 * s), y + 10 * s + (i / SongCols) * SongRowH * s, bw, 21 * s);
                if (StageGui.Button(br, songLabels[i], look, !playing))
                {
                    save.BandSong = (int)id;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongSecH + InnerGap) * s;

            // 노래 언어(폭풍 추격처럼 버전이 있는 곡만): 고른 것 = 금빛, 아직 안 열린 언어 = 회색 + 자물쇠
            if (versionIds.Count > 0)
            {
                StageGui.Section(new Rect(x, y, lw, KeySecH * s), versionTitle, UiSkin.Accent, "icon.flute");
                float vw = (lw - 16 * s - 4 * s * (versionIds.Count - 1)) / versionIds.Count;
                var version = SelectedSong;
                for (int i = 0; i < versionIds.Count; i++)
                {
                    bool open = BandSongVersions.IsOpen(save, versionIds[i]);
                    var br = new Rect(x + 8 * s + i * (vw + 4 * s), y + 10 * s, vw, 21 * s);
                    var look = !open ? StageGui.Look.Locked : versionIds[i] == version ? StageGui.Look.Selected : StageGui.Look.Normal;
                    if (StageGui.Button(br, versionLabels[i], look, !playing) && BandSongVersions.Pick(save, versionIds[i]))
                    {
                        AudioService.PlaySfx(SoundKeys.UiToggle);
                        Ctx.Commit();
                        break; // 고르면 목록을 다시 만드니 이번 그리기는 여기서 멈춘다
                    }
                }
                y += VersionH * s;
            }

            // 난이도: 쉬움 초록 · 보통 파랑 · 어려움 주황 · 마스터 보라. 아랫줄에 키 수와 최고 랭크.
            StageGui.Section(new Rect(x, y, lw, DiffSecH * s), diffTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.keyboard");
            float dw = (lw - 16 * s - 3 * 4 * s) / BandChart.DifficultyCount;
            var pickedDiff = SelectedDifficulty;
            for (int i = 0; i < BandChart.DifficultyCount; i++)
            {
                var br = new Rect(x + 8 * s + i * (dw + 4 * s), y + 10 * s, dw, 32 * s);
                if (StageGui.Colored(br, diffNames[i], diffSubs[i], UiSkin.DifficultyColors[i], (int)pickedDiff == i, !playing))
                {
                    save.BandDifficultyPick = i;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (DiffSecH + InnerGap) * s;

            // 키 수: 난이도와 따로 고른다(4키만 하고 싶은 사람도 노트 양은 올릴 수 있게, 사용자 요청). 고른 것 = 금빛.
            StageGui.Section(new Rect(x, y, lw, KeySecH * s), keyTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.keyboard");
            float kw = (lw - 16 * s - 4 * s * (BandChart.KeyPicks.Length - 1)) / BandChart.KeyPicks.Length;
            for (int i = 0; i < BandChart.KeyPicks.Length; i++)
            {
                var br = new Rect(x + 8 * s + i * (kw + 4 * s), y + 10 * s, kw, 21 * s);
                var look = save.BandKeyPick == BandChart.KeyPicks[i] ? StageGui.Look.Selected : StageGui.Look.Normal;
                if (StageGui.Button(br, keyPickLabels[i], look, !playing))
                {
                    save.BandKeyPick = BandChart.KeyPicks[i];
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (KeySecH + InnerGap) * s;

            // 노트 속도: 노트가 내려오는 빠르기만 바꾼다(노래·박·기록은 그대로). 모든 곡에 같은 값.
            StageGui.Section(new Rect(x, y, lw, KeySecH * s), noteSpeedTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.hud.speed");
            float nw = (lw - 16 * s - 4 * s * (BandNoteSpeed.Steps.Length - 1)) / BandNoteSpeed.Steps.Length;
            int speedNow = BandNoteSpeed.Clamp(save.BandNoteSpeed);
            for (int i = 0; i < BandNoteSpeed.Steps.Length; i++)
            {
                var br = new Rect(x + 8 * s + i * (nw + 4 * s), y + 10 * s, nw, 21 * s);
                if (StageGui.Button(br, noteSpeedLabels[i], BandNoteSpeed.Steps[i] == speedNow ? StageGui.Look.Selected : StageGui.Look.Normal, !playing))
                    SetNoteSpeed(BandNoteSpeed.Steps[i]);
            }
            y += (KeySecH + InnerGap) * s;

            // 도전(켜고 끄기): 켜면 자줏빛 + 체크. 켤수록 보상 배율과 금빛 기운 알 확률이 오른다.
            StageGui.Section(new Rect(x, y, lw, ModSecH * s), secMods, UiSkin.RolePlumText, "icon.hud.power");
            float mw = (lw - 16 * s - 4 * s * (BandModifiers.All.Length - 1)) / BandModifiers.All.Length;
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                var m = BandModifiers.All[i];
                var br = new Rect(x + 8 * s + i * (mw + 4 * s), y + 10 * s, mw, 30 * s);
                if (StageGui.Toggle(br, modNames[i], modBonus[i], BandModifiers.Has(save.BandModifierPick, m), !playing))
                {
                    save.BandModifierPick = BandModifiers.Toggle(save.BandModifierPick, m);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            VillageGui.Label(new Rect(x + 10 * s, y + 44 * s, lw - 20 * s, 14 * s), modLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                save.BandModifierPick == 0 ? VillageGui.Dim : UiSkin.RolePlumText);

            DrawConcertColumn(new Rect(rx, top, rw, LeftColumnH * s), playing);
        }

        /// <summary>
        /// 오른쪽 공연 칸: 고른 곡·도전, 지금 궁합, 내 최고 기록, 오늘 보상(또는 못 하는 이유), 맨 아래 주홍 "공연 시작" + 테두리 "미리 듣기".
        /// 공연에 들어가기 전에 확인할 것을 한곳에 모아, 실행 버튼 바로 위에서 읽히게 한다.
        /// </summary>
        private void DrawConcertColumn(Rect c, bool playing)
        {
            float s = VillageGui.S;
            StageGui.Section(c, secConcert, UiSkin.RoleGoHi, "icon.hud.combo");
            float ix = c.x + 8 * s, iw = c.width - 16 * s;
            float y = c.y + 10 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), concertSongLine, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            y += 14 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), concertModLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                Ctx.Save.BandModifierPick == 0 ? VillageGui.Dim : UiSkin.RolePlumText);
            y += 18 * s;
            StageGui.Divider(c.x + 6 * s, y, c.width - 12 * s);
            y += 5 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), concertComboTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 14 * s;
            if (comboPillCount == 0)
                VillageGui.Label(new Rect(ix, y, iw, 14 * s), concertNoCombo, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            else
            {
                // 궁합 이름표를 두 줄까지 흘려 놓는다(넘치면 다음 줄, 세 줄째는 그리지 않는다).
                float px = ix, py = y;
                for (int i = 0; i < comboPillCount; i++)
                {
                    float pw = StageGui.PillWidth(comboPills[i]);
                    if (px + pw > ix + iw && px > ix) { px = ix; py += 15 * s; }
                    if (py > y + 15 * s) break;
                    px += StageGui.Pill(px, py, comboPills[i], VillageGui.Good) + 4 * s;
                }
            }
            y += 30 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), bestTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 14 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), bestLine1, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
            y += 14 * s;
            VillageGui.Label(new Rect(ix, y, iw, 14 * s), bestLine2, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 16 * s;
            StageGui.Divider(c.x + 6 * s, y, c.width - 12 * s);
            y += 5 * s;
            if (playing)
            {
                // 미리 듣는 중: 진행 막대
                var barR = new Rect(ix, y + 8 * s, iw, 6 * s);
                Hud.Fill(barR, VillageGui.CardLo);
                Hud.Fill(new Rect(barR.x, barR.y, barR.width * player.Progress, barR.height), UiSkin.RoleTeal);
            }
            else if (concertReason != null)
            {
                VillageGui.Label(new Rect(ix, y, iw, 14 * s), concertReason, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                VillageGui.Label(new Rect(ix, y + 14 * s, iw, 14 * s), rewardLine1, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            }
            else
            {
                VillageGui.Label(new Rect(ix, y, iw, 14 * s), rewardLine1, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                VillageGui.Label(new Rect(ix, y + 14 * s, iw, 14 * s), rewardLine2, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            }

            BandStemVariants.PollPending();
            bool preparing = BandStemVariants.Rendering;
            float gy = c.yMax - 74 * s;
            var start = new Rect(c.x + 10 * s, gy, c.width - 20 * s, 38 * s);
            if (StageGui.Go(start, preparing ? preparingLabel : startLabel, canPlay == ConcertResult.Played && !playing && !preparing)) StartConcert();
            var listen = new Rect(c.x + 10 * s, gy + 46 * s, c.width - 20 * s, 20 * s);
            if (StageGui.Outline(listen, playing ? stopPreviewLabel : previewLabel, UiSkin.RoleTeal, (canPlay == ConcertResult.Played && !preparing) || playing))
            {
                if (playing) player.Stop(); else StartPreview();
            }
        }

        private int HintRows()
        {
            int n = 0;
            for (int i = 0; i < hintSpecies.Length; i++) if (hintSpecies[i] != null) n++;
            return n;
        }

        /// <summary>힌트 줄을 칸 너비에 맞춘다: 라비 이름이 다 들어가지 않으면 뒤를 "외 N"으로 줄인다(글이 잘리지 않게).</summary>
        private void FitHints(float width)
        {
            hintFitWidth = width;
            for (int i = 0; i < hintSpecies.Length; i++)
            {
                var names = hintSpecies[i];
                if (names == null) { hintShown[i] = null; continue; }
                string text = null;
                for (int keep = names.Length; keep >= 1; keep--)
                {
                    string list = string.Join(", ", names, 0, keep);
                    if (keep < names.Length) list = VillageText.Format("band.combo.jam_more", "{0} 외 {1}", list, names.Length - keep);
                    text = VillageText.Format("band.combo.jam_hint", "목장 합주에서 들었어요: {0}", list);
                    if (VillageGui.TextWidth(text) <= width) break;
                }
                hintShown[i] = text;
            }
        }

        /// <summary>
        /// 특별 궁합 줄 글: 이룬 것은 이름 + 라비 + 여는 곡, 목장 합주에서 들은 것은 라비 이름, 아직이면 수수께끼 단서.
        /// 왜 단서를 처음부터 보이나: 특별 궁합은 라비를 모아야 하는 목표라, 무엇을 모을지 짐작할 거리가 있어야 막히지 않는다.
        /// </summary>
        private void RebuildSpecial(SaveData save)
        {
            int found = 0;
            for (int i = 0; i < BandSongUnlocks.Special.Length; i++)
            {
                var sp = BandSongUnlocks.Special[i];
                bool done = save.FoundSpecialCombos.Contains(sp.Id);
                if (done) found++;
                specialFound[i] = done;
                specialNames[i] = done ? VillageText.Get(sp.NameKey, sp.NameKey) : "???";
                string pair = SpeciesList(sp.Species);
                if (done) specialClues[i] = VillageText.Format("band.special.done", "{0} → {1}", pair, SongName(sp.Song));
                else if (RanchJamRules.SpecialHintFor(save, sp) != null)
                    specialClues[i] = VillageText.Format("band.combo.jam_hint", "목장 합주에서 들었어요: {0}", pair);
                else specialClues[i] = VillageText.Get(sp.NameKey + ".riddle", "");
            }
            specialCount = VillageText.Format("band.special.found", "특별 궁합 {0}/{1}", found, BandSongUnlocks.Special.Length);
        }

        private static string SpeciesList(string[] species)
        {
            var names = new string[species.Length];
            for (int k = 0; k < names.Length; k++) names[k] = VillageText.MonsterName(species[k]);
            return string.Join(" + ", names);
        }

        // ---------- 궁합 탭(시안 stage-combos.png): 찾은 수 막대 / 두 줄 카드 목록 / 특별 궁합 ----------
        private const float ComboCardH = 48;
        private static int ComboGridRows { get { return (BandRules.ComboCount + 1) / 2; } }
        private static float ComboListH { get { return 10 + ComboGridRows * (ComboCardH + 4); } }
        private static float SpecialSecH { get { return 10 + BandSongUnlocks.Special.Length * 32; } }
        private static float CombosHeight()
        {
            return 8 + 52 + ComboListH + (BandSongUnlocks.Special.Length == 0 ? 0 : SecGap + SpecialSecH) + 6;
        }

        private void DrawCombos(Rect r)
        {
            float s = VillageGui.S;
            float x = r.x, w = r.width;
            float cw = (w - 16 * s - 6 * s) / 2;
            float hintW = cw - 16 * s;
            if (hintW != hintFitWidth) FitHints(hintW);
            float y = r.y + 8 * s;

            StageGui.Section(new Rect(x, y, w, 40 * s), comboCount, UiSkin.Accent, "icon.hud.combo");
            var bar = new Rect(x + 10 * s, y + 16 * s, w - 20 * s, 10 * s);
            Hud.Fill(bar, UiSkin.Outline);
            Hud.Fill(new Rect(bar.x + s, bar.y + s, bar.width - 2 * s, bar.height - 2 * s), UiSkin.BarEmpty);
            Hud.Fill(new Rect(bar.x + s, bar.y + s, (bar.width - 2 * s) * Ctx.Save.FoundCombos.Count / Mathf.Max(1, BandRules.ComboCount), bar.height - 2 * s), UiSkin.Accent);
            y += 52 * s;

            // 찾은 궁합 = 금빛 이름, 지금 무대에서 켜진 궁합 = 초록 테 + "지금 켜짐", 못 찾은 궁합 = 회색 "???"(설명은 보인다).
            StageGui.Section(new Rect(x, y, w, ComboListH * s), comboListTitle, UiSkin.Accent);
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                var card = new Rect(x + 8 * s + (i % 2) * (cw + 6 * s), y + 10 * s + (i / 2) * (ComboCardH + 4) * s, cw, ComboCardH * s);
                bool found = Ctx.Save.FoundCombos.Contains(i);
                bool active = combos.Contains((BandCombo)i);
                StageGui.Card(card, active ? UiSkin.Selected : found ? UiSkin.NoteFill : UiSkin.RoleLock,
                    active ? VillageGui.Good : found ? UiSkin.Line : UiSkin.RoleLockEdge);
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 3 * s, cw * 0.5f, 16 * s), comboNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true,
                    found ? VillageGui.Gold : UiSkin.RoleLockText);
                var bonusR = new Rect(card.xMax - 50 * s, card.y + 3 * s, 44 * s, 16 * s);
                VillageGui.Label(bonusR, comboBonus[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, found ? VillageGui.Good : UiSkin.RoleLockText);
                if (active)
                {
                    float bwid = StageGui.BadgeWidth(comboActiveLabel);
                    StageGui.Badge(new Rect(bonusR.x - bwid - 4 * s, card.y + 5 * s, bwid, 13 * s), comboActiveLabel, VillageGui.Good, UiSkin.RoleGoldInk);
                }
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 18 * s, cw - 16 * s, 14 * s), comboDescs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    found ? VillageGui.Dim : UiSkin.RoleLockText);
                // 목장 합주 힌트: 이 궁합을 낸 라비들. 이름은 아직 "???"로 두고 누구를 세우면 되는지만 알려 준다.
                if (hintShown[i] != null)
                    VillageGui.Label(new Rect(card.x + 8 * s, card.y + 32 * s, cw - 16 * s, 14 * s), hintShown[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.RoleTeal);
            }
            y += (ComboListH + SecGap) * s;
            if (BandSongUnlocks.Special.Length > 0) DrawSpecial(new Rect(x, y, w, SpecialSecH * s));
        }

        /// <summary>특별 궁합 칸: 이룬 것은 자줏빛 줄 + 금빛 이름, 아직이면 회색 "???" + 청록 단서.</summary>
        private void DrawSpecial(Rect sec)
        {
            float s = VillageGui.S;
            StageGui.Section(sec, specialCount, UiSkin.RolePlumText, "icon.hud.perfect");
            float nameW = 140 * s;
            for (int i = 0; i < specialNames.Length; i++)
            {
                var row = new Rect(sec.x + 8 * s, sec.y + 10 * s + i * 32 * s, sec.width - 16 * s, 28 * s);
                bool ok = specialFound[i];
                StageGui.Card(row, ok ? UiSkin.Darken(UiSkin.RolePlum, 0.5f) : UiSkin.RoleLock, ok ? UiSkin.RolePlumHi : UiSkin.RoleLockEdge);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y, nameW - 8 * s, row.height), specialNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true,
                    ok ? VillageGui.Gold : UiSkin.RoleLockText);
                VillageGui.Label(new Rect(row.x + nameW, row.y, row.width - nameW - 8 * s, row.height), specialClues[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    ok ? VillageGui.Dim : UiSkin.RoleTeal);
            }
        }

        // ---------- 기록 탭 ----------

        private void RebuildRecords(SaveData save)
        {
            bool changed;
            var w = BandWeeklyRules.Current(save, out changed);
            if (changed) Ctx.Commit(); // 처음 본 의뢰를 저장에 적어 두어 주 중간에 바뀌지 않게
            weeklyDone = w.Done;
            weeklyTitle = VillageText.Format("band.weekly.title", "이번 주 공연 의뢰 · {0}일 남음", BandWeeklyRules.DaysLeft(save.Day));
            weeklyTarget = SongName((BandSongId)w.Song) + " · " + DifficultyName((BandDifficulty)w.Difficulty) + " "
                + BandChart.KeyCount((BandDifficulty)w.Difficulty, save.BandKeyPick) + VillageText.Get("band.keys", "키");
            weeklyCond = WeeklyConditionText(w);
            weeklyReward = VillageText.Format("band.weekly.reward", "보상: +{0}멜 · 송곳니 +{1} · 무대 라비의 금빛 기운 알", BandWeeklyRules.RewardCoins(w, Ctx.Save), BandWeeklyRules.FangReward);
            weeklyState = w.Done ? VillageText.Get("band.weekly.state_done", "이번 주 의뢰를 깼어요! 다음 주에 새 의뢰가 와요")
                : VillageText.Get("band.weekly.state_open", "오늘 공연 보상을 받은 뒤에도 의뢰는 도전할 수 있어요");
            weeklyPickLabel = VillageText.Get("band.weekly.pick", "이 곡으로 맞추기");
            recordsTitle = VillageText.Get("band.records.title", "곡별 최고 랭크 (★ 풀 콤보)");

            // 순위표: 악단 탭에서 고른 곡 × 난이도. 지금은 내 기록 상위 5개(스팀 순위표는 출시 때 같은 자리에).
            var song = SelectedSong;
            var diff = SelectedDifficulty;
            boardTitle = VillageText.Format(concert != null && concert.Board.Online ? "band.board.title_online" : "band.board.title",
                concert != null && concert.Board.Online ? "순위표 · {0} {1}" : "내 순위표 · {0} {1} (상위 5)", SongName(song), DifficultyName(diff));
            boardEmpty = VillageText.Get("band.board.empty", "아직 기록이 없어요. 공연을 끝내면 여기에 남아요");
            boardCount = 0;
            if (concert != null)
            {
                concert.Board.Top(save, song, diff, LocalBandLeaderboard.Keep, boardList);
                boardCount = boardList.Count;
                for (int i = 0; i < boardCount; i++)
                {
                    var e = boardList[i];
                    boardWho[i] = string.IsNullOrEmpty(e.Name) ? VillageText.Format("band.board.day", "{0}일째", e.Day) : e.Name;
                    boardScores[i] = VillageText.Format("band.board.score", "{0}점", e.Score.ToString("N0"));
                    boardRanks[i] = BandPlaySession.RankText((BandRank)e.Rank) + (e.FullCombo ? "★" : "");
                    boardRankIndex[i] = e.Rank;
                    string tag = ModifierTag(e.Modifiers);
                    boardMods[i] = tag.Length > 3 ? tag.Substring(3) : tag; // 앞의 " · " 떼기
                }
            }
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                var id = BandSongBook.Order[i];
                recordOpen[i] = BandSongBook.IsUnlocked(save, id);
                if (recordOpen[i]) id = BandSongVersions.Ensure(save, id, BrambleSong.Localization.Loc.Current); // 기록은 버전마다 따로: 고른 버전을 보여 준다
                recordSongNames[i] = recordOpen[i] ? SongName(id) : LockedLabel(save, id);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var rec = BandRecords.Find(save, id, (BandDifficulty)d);
                    bool has = rec != null && rec.BestScore > 0;
                    recordRank[i, d] = has ? rec.BestRank : -1;
                    recordCells[i, d] = has ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : null;
                }
            }
        }

        public static string WeeklyConditionText(BandWeeklyData w)
        {
            switch ((BandWeeklyCondition)w.Condition)
            {
                case BandWeeklyCondition.RankAtLeast:
                    return VillageText.Format("band.weekly.cond.rank", "조건: {0} 이상", BandPlaySession.RankText((BandRank)w.Param));
                case BandWeeklyCondition.WithoutPart:
                    return VillageText.Format("band.weekly.cond.without", "조건: {0} 파트 없이 A 이상", PartName((BandPart)w.Param));
                case BandWeeklyCondition.WithCombo:
                    return VillageText.Format("band.weekly.cond.combo", "조건: 궁합 '{0}'을 이루고 A 이상", ComboName((BandCombo)w.Param));
                case BandWeeklyCondition.WithModifier:
                    return VillageText.Format("band.weekly.cond.mod", "조건: 도전 '{0}'을 켜고 A 이상", ModifierName((BandModifier)w.Param));
                default:
                    return VillageText.Get("band.weekly.cond.full", "조건: 풀 콤보");
            }
        }

        // ---------- 기록 탭(시안 stage-records.png): 주간 의뢰 / 곡별 최고 랭크 표 / 내 순위표 ----------
        private const float WeeklySecH = 84, RecordRowH = 22;
        private static float RecordSecH { get { return 10 + 18 + BandSongBook.Order.Length * RecordRowH + 4; } }
        private float BoardSecH { get { return 10 + Mathf.Max(1, boardCount) * 24 + 2; } }

        /// <summary>기록 탭 높이(논리 픽셀). 칸을 더할 때 여기만 늘린다.</summary>
        private float RecordsHeight()
        {
            return 8 + WeeklySecH + SecGap + RecordSecH + SecGap + BoardSecH + 6;
        }

        private void DrawRecords(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            float x = r.x, w = r.width;
            float y = r.y + 8 * s;

            var sec = new Rect(x, y, w, WeeklySecH * s);
            StageGui.Section(sec, weeklyTitle, UiSkin.RoleGoHi, "icon.collector");
            float lx = x + 12 * s, lw = w - 24 * s;
            VillageGui.Label(new Rect(lx, y + 9 * s, lw, 16 * s), weeklyTarget, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Label(new Rect(lx, y + 25 * s, lw, 16 * s), weeklyCond, VillageGui.BodySize, TextAnchor.MiddleLeft, false);
            VillageGui.Label(new Rect(lx, y + 41 * s, lw, 16 * s), weeklyReward, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
            float pickW = Mathf.Max(138 * s, VillageGui.TextWidth(weeklyPickLabel) + 20 * s);
            VillageGui.Label(new Rect(lx, y + 60 * s, w - pickW - 36 * s, 16 * s), weeklyState, VillageGui.BodySize, TextAnchor.MiddleLeft, false, weeklyDone ? VillageGui.Gold : VillageGui.Dim);
            var wk = save.BandWeekly;
            bool open = wk != null && !weeklyDone && BandSongBook.IsUnlocked(save, (BandSongId)wk.Song);
            if (StageGui.Button(new Rect(x + w - pickW - 12 * s, y + 52 * s, pickW, 24 * s), weeklyPickLabel, StageGui.Look.Normal, open)) PickWeekly(wk);
            y += (WeeklySecH + SecGap) * s;

            // 곡별 최고 랭크: 난이도 머리 칸은 난이도 색, 랭크는 색 칸(높을수록 금빛), 기록 없음은 점.
            StageGui.Section(new Rect(x, y, w, RecordSecH * s), recordsTitle, UiSkin.Accent, "icon.hud.perfect");
            float nameW = 150 * s;
            float hx = x + nameW;
            float cw = (w - nameW - 10 * s) / BandChart.DifficultyCount;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var col = UiSkin.DifficultyColors[d];
                var hr = new Rect(hx + d * cw + 2 * s, y + 9 * s, cw - 4 * s, 14 * s);
                Hud.Fill(hr, UiSkin.Darken(col, 0.5f));
                VillageGui.Label(hr, diffNames[d], VillageGui.BodySize, TextAnchor.MiddleCenter, false, UiSkin.Lighten(col, 0.5f));
            }
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                float ry = y + 28 * s + i * RecordRowH * s;
                if (i % 2 == 0) Hud.Fill(new Rect(x + 6 * s, ry, w - 12 * s, (RecordRowH - 2) * s), UiSkin.NoteFill);
                float nx = x + 14 * s;
                if (!recordOpen[i])
                {
                    StageGui.Lock(nx, ry + 6 * s, 1, UiSkin.RoleLockText);
                    nx += 10 * s;
                }
                VillageGui.Label(new Rect(nx, ry, hx - nx - 4 * s, (RecordRowH - 2) * s), recordSongNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    recordOpen[i] ? VillageGui.Ink : UiSkin.RoleLockText);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    float cx = hx + d * cw + cw / 2;
                    var cell = new Rect(hx + d * cw, ry, cw, (RecordRowH - 2) * s);
                    if (recordRank[i, d] < 0)
                    {
                        VillageGui.Label(cell, "·", VillageGui.BodySize, TextAnchor.MiddleCenter, false, UiSkin.Line);
                        continue;
                    }
                    var col = UiSkin.RankColor(recordRank[i, d]);
                    float bwid = VillageGui.TextWidth(recordCells[i, d]) + 10 * s;
                    var b = new Rect(Mathf.Round(cx - bwid / 2), ry + 2 * s, bwid, 16 * s);
                    Hud.Fill(b, UiSkin.Darken(col, 0.55f));
                    Hud.Fill(new Rect(b.x, b.y, b.width, s), col);
                    VillageGui.Label(b, recordCells[i, d], VillageGui.BodySize, TextAnchor.MiddleCenter, false, col);
                }
            }
            y += (RecordSecH + SecGap) * s;

            // 내 순위표: 1~3위는 금·은·동 번호 칸, 1위 줄은 금빛 바탕.
            StageGui.Section(new Rect(x, y, w, BoardSecH * s), boardTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.hud.combo");
            if (boardCount == 0)
                VillageGui.Label(new Rect(x + 12 * s, y + 10 * s, w - 24 * s, 20 * s), boardEmpty, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            for (int i = 0; i < boardCount; i++)
            {
                var row = new Rect(x + 8 * s, y + 10 * s + i * 24 * s, w - 16 * s, 22 * s);
                Hud.Fill(row, i == 0 ? UiSkin.Darken(UiSkin.RoleGold, 0.7f) : UiSkin.NoteFill);
                var medal = i < UiSkin.MedalColors.Length ? UiSkin.MedalColors[i] : VillageGui.Dim;
                var m = new Rect(row.x + 4 * s, row.y + 3 * s, 16 * s, 16 * s);
                Hud.Fill(m, UiSkin.Darken(medal, 0.5f));
                VillageGui.Label(m, StepNums[i], VillageGui.BodySize, TextAnchor.MiddleCenter, true, medal);
                VillageGui.Label(new Rect(row.x + 30 * s, row.y, 110 * s, row.height), boardScores[i], VillageGui.BodySize, TextAnchor.MiddleLeft, i == 0);
                VillageGui.Label(new Rect(row.x + 142 * s, row.y, 44 * s, row.height), boardRanks[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.RankColor(boardRankIndex[i]));
                VillageGui.Label(new Rect(row.x + 188 * s, row.y, 120 * s, row.height), boardWho[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                if (!string.IsNullOrEmpty(boardMods[i]))
                {
                    float pw = StageGui.PillWidth(boardMods[i]);
                    StageGui.Pill(row.xMax - pw - 6 * s, row.y + 4 * s, boardMods[i], UiSkin.RolePlumHi);
                }
            }
        }

        /// <summary>번호 칸 글(1~5). 매 프레임 숫자 글을 새로 만들지 않게.</summary>
        private static readonly string[] StepNums = { "1", "2", "3", "4", "5" };

        // ---------- 연습 탭 ----------

        private void RebuildPractice(SaveData save, BandSongId songId, BandDifficulty diff)
        {
            var song = BandSongBook.Get(songId);
            int cells = Mathf.Min(MaxCells, BandPractice.CellCount(song));
            practiceCells = cells;
            int from = save.BandPracticeFrom, to = save.BandPracticeTo;
            BandPractice.ClampRange(song, ref from, ref to);
            practiceHelp = VillageText.Get("band.practice.help2", "곡에서 어려운 부분만 골라 되풀이해 연습해요. 점수와 보상은 없어요");
            practiceStepSong = VillageText.Get("band.practice.step_song", "연습할 곡");
            practiceSongName = SongName(songId);
            practiceDiffPill = DifficultyName(diff) + " " + BandChart.KeyCount(diff, save.BandKeyPick) + VillageText.Get("band.keys", "키");
            string modTag = ModifierTag(save.BandModifierPick);
            practiceModPill = modTag.Length == 0 ? null : modTag.Substring(3);
            practiceChange = VillageText.Get("band.practice.change", "악단 탭에서 바꾸기");
            practiceStepPart = VillageText.Get("band.practice.step_part", "연습할 부분");
            practicePartHelp = VillageText.Format("band.practice.part_help", "곡을 {0}칸으로 나눴어요. 한 칸을 누르면 그 칸만, 다른 칸을 또 누르면 그 사이를 모두 연습해요", cells);
            practiceFromMark = VillageText.Get("band.practice.from_mark", "여기부터");
            practiceToMark = VillageText.Get("band.practice.to_mark", "여기까지");
            practiceOnlyMark = VillageText.Get("band.practice.only_mark", "이 칸만");
            from = BandPractice.CellOf(song, from); // 여기부터는 칸 번호(화면 글은 모두 칸으로 센다)
            to = BandPractice.CellOf(song, to);
            practicePicked = from == to
                ? VillageText.Format("band.practice.picked_one", "{0}번 칸만 연습해요 (곡 {1}칸 중)", from, cells)
                : VillageText.Format("band.practice.picked", "{0}~{1}번 칸을 연습해요 (곡 {2}칸 중 {3}칸)", from, to, cells, to - from + 1);
            practiceWhole = VillageText.Get("band.practice.whole", "곡 전체");
            practiceStepSpeed = VillageText.Get("band.practice.step_speed", "노트 속도");
            practiceSpeedNote = VillageText.Get("band.practice.speed_note", "악단 탭의 노트 속도와 같은 값이에요");
            practiceStepAfter = VillageText.Get("band.practice.step_after", "다 치고 나면");
            loopOnLabel = VillageText.Get("band.practice.again", "처음부터 다시");
            loopOffLabel = VillageText.Get("band.practice.once", "한 번만");
            practiceLoopNote = VillageText.Get("band.practice.again_note", "다시 하는 중에는 Esc로 멈춰요");
            practiceStartLabel = VillageText.Get("band.practice.start", "연습 시작");
            practiceCalibHint = VillageText.Get("band.practice.calib_hint", "소리와 박자가 어긋나 들리면");
            calibrateLabel = VillageText.Get("band.practice.calib_button", "박자 맞추기");
            for (int i = 0; i < practiceCells; i++) barLabels[i] = (i + 1).ToString();
        }

        // ---------- 연습 탭(시안 stage-practice-easy.png): ① 곡 → ② 부분(칸 한 줄) → ③ 노트 속도 → ④ 다 치고 나면 → 연습 시작 ----------
        // "시작 마디/끝 마디" 두 줄 버튼과 50%/75% 같은 숫자는 무슨 뜻인지 모르겠다는 소감(12-17). 차례 번호와 쉬운 말로 바꿨다.
        private const float PracticeSongSecH = 36, PracticePartSecH = 108, PracticeOptSecH = 54;
        private static float PracticeHeight()
        {
            return 2 + HelpH + PracticeSongSecH + InnerGap + PracticePartSecH + InnerGap + PracticeOptSecH + 14 + 52 + 24 + 18 + 4;
        }

        private void DrawPractice(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            var song = BandSongBook.Get(SelectedSong);
            int from = save.BandPracticeFrom, to = save.BandPracticeTo;
            BandPractice.ClampRange(song, ref from, ref to);
            float x = r.x, w = r.width;
            float y = r.y + 2 * s;
            VillageGui.Label(new Rect(x + 2 * s, y, w - 4 * s, 16 * s), practiceHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += HelpH * s;

            // ① 연습할 곡(고르기는 악단 탭)
            StageGui.Section(new Rect(x, y, w, PracticeSongSecH * s), practiceStepSong, UiSkin.Accent, null, 1, StepNums[0]);
            float tx = x + 12 * s;
            VillageGui.Label(new Rect(tx, y + 10 * s, VillageGui.TextWidth(practiceSongName, VillageGui.BodySize, true) + 4 * s, 18 * s), practiceSongName, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            tx += VillageGui.TextWidth(practiceSongName, VillageGui.BodySize, true) + 10 * s;
            tx += StageGui.Pill(tx, y + 13 * s, practiceDiffPill, UiSkin.DifficultyColors[(int)SelectedDifficulty]) + 4 * s;
            if (practiceModPill != null) StageGui.Pill(tx, y + 13 * s, practiceModPill, UiSkin.RolePlumHi);
            float chW = Mathf.Max(118 * s, VillageGui.TextWidth(practiceChange) + 20 * s);
            if (StageGui.Button(new Rect(x + w - chW - 10 * s, y + 8 * s, chW, 22 * s), practiceChange, StageGui.Look.Normal))
            {
                AudioService.PlaySfx(SoundKeys.UiToggle);
                Tab = 0;
            }
            y += (PracticeSongSecH + InnerGap) * s;

            // ② 연습할 부분: 곡을 칸(마디, 긴 곡은 네 마디 묶음)으로 나눈 한 줄. 한 칸 = 그 칸만, 다른 칸을 또 누르면 그 사이 전부(BandPractice.PickCell).
            int cellFrom = BandPractice.CellOf(song, from), cellTo = BandPractice.CellOf(song, to);
            var rangeCol = UiSkin.Lighten(UiSkin.RoleRange, 0.4f);
            StageGui.Section(new Rect(x, y, w, PracticePartSecH * s), practiceStepPart, rangeCol, null, 2, StepNums[1]);
            VillageGui.Label(new Rect(x + 12 * s, y + 9 * s, w - 24 * s, 16 * s), practicePartHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            int n = Mathf.Max(1, practiceCells);
            float cgap = 3 * s;
            float bw = (w - 24 * s - cgap * (n - 1)) / n;
            float by = y + 44 * s;
            for (int i = 0; i < practiceCells; i++)
            {
                var cell = new Rect(x + 12 * s + i * (bw + cgap), by, bw, 30 * s);
                if (StageGui.BarCell(cell, barLabels[i], i + 1 >= cellFrom && i + 1 <= cellTo))
                {
                    BandPractice.PickCell(song, i + 1, ref from, ref to);
                    SetRange(from, to);
                }
            }
            // 고른 구간 위에 "여기부터 / 여기까지"(한 칸이면 "이 칸만") 표시
            float fx = x + 12 * s + (cellFrom - 1) * (bw + cgap);
            float ex = x + 12 * s + (cellTo - 1) * (bw + cgap) + bw;
            HudZones.BeginAllowEdge();
            if (cellFrom == cellTo)
            {
                Hud.Fill(new Rect(fx, by - 12 * s, s, 12 * s), UiSkin.Accent);
                VillageGui.Label(new Rect(fx + 4 * s, by - 14 * s, bw * 2, 12 * s), practiceOnlyMark, VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.Accent);
            }
            else
            {
                Hud.Fill(new Rect(fx, by - 12 * s, s, 12 * s), UiSkin.Accent);
                VillageGui.Label(new Rect(fx + 4 * s, by - 14 * s, bw * 2, 12 * s), practiceFromMark, VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.Accent);
                Hud.Fill(new Rect(ex - s, by - 12 * s, s, 12 * s), UiSkin.Accent);
                VillageGui.Label(new Rect(ex - 4 * s - bw * 2, by - 14 * s, bw * 2, 12 * s), practiceToMark, VillageGui.BodySize, TextAnchor.MiddleRight, false, UiSkin.Accent);
            }
            HudZones.EndAllowEdge();
            float wholeW = Mathf.Max(98 * s, VillageGui.TextWidth(practiceWhole) + 20 * s);
            VillageGui.Label(new Rect(x + 12 * s, by + 36 * s, w - wholeW - 36 * s, 20 * s), practicePicked, VillageGui.BodySize, TextAnchor.MiddleLeft, false);
            bool whole = from == 1 && to == BandPractice.BarCount(song);
            if (StageGui.Button(new Rect(x + w - wholeW - 12 * s, by + 36 * s, wholeW, 20 * s), practiceWhole, whole ? StageGui.Look.Selected : StageGui.Look.Normal))
                SetRange(1, BandPractice.BarCount(song));
            y += (PracticePartSecH + InnerGap) * s;

            // ③ 노트 속도 · ④ 다 치고 나면
            float hw = (w - 8 * s) / 2;
            StageGui.Section(new Rect(x, y, hw, PracticeOptSecH * s), practiceStepSpeed, UiSkin.Accent, null, 3, StepNums[2]);
            // 노트 속도: 악단 탭과 같은 값. 반쪽 칸이라 여덟 단추 대신 ◀ 값 ▶로 한 단계씩 바꾼다.
            int speedNow = BandNoteSpeed.Clamp(save.BandNoteSpeed);
            float aw = 44 * s;
            var valueR = new Rect(x + 12 * s + aw, y + 10 * s, hw - 24 * s - aw * 2, 22 * s);
            if (StageGui.Button(new Rect(x + 8 * s, valueR.y, aw, valueR.height), "◀", StageGui.Look.Normal, speedNow != BandNoteSpeed.Steps[0])) SetNoteSpeed(BandNoteSpeed.Next(speedNow, -1));
            VillageGui.Label(valueR, noteSpeedNow, VillageGui.BodySize, TextAnchor.MiddleCenter, true, UiSkin.Accent);
            if (StageGui.Button(new Rect(valueR.xMax + 4 * s, valueR.y, aw, valueR.height), "▶", StageGui.Look.Normal, speedNow != BandNoteSpeed.Steps[BandNoteSpeed.Steps.Length - 1])) SetNoteSpeed(BandNoteSpeed.Next(speedNow, 1));
            VillageGui.Label(new Rect(x + 10 * s, y + 36 * s, hw - 20 * s, 14 * s), practiceSpeedNote, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            float ax = x + hw + 8 * s;
            StageGui.Section(new Rect(ax, y, hw, PracticeOptSecH * s), practiceStepAfter, UiSkin.Accent, null, 4, StepNums[3]);
            float lw = (hw - 16 * s - 4 * s) / 2;
            if (StageGui.Button(new Rect(ax + 8 * s, y + 10 * s, lw, 22 * s), loopOnLabel, save.BandPracticeLoop ? StageGui.Look.Selected : StageGui.Look.Normal)) SetLoop(true);
            if (StageGui.Button(new Rect(ax + 12 * s + lw, y + 10 * s, lw, 22 * s), loopOffLabel, !save.BandPracticeLoop ? StageGui.Look.Selected : StageGui.Look.Normal)) SetLoop(false);
            VillageGui.Label(new Rect(ax + 10 * s, y + 36 * s, hw - 20 * s, 14 * s), practiceLoopNote, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += (PracticeOptSecH + 14) * s;

            BandStemVariants.PollPending();
            bool preparing = BandStemVariants.Rendering;
            if (StageGui.Go(new Rect(Mathf.Round(x + w / 2 - 110 * s), y, 220 * s, 38 * s), preparing ? preparingLabel : practiceStartLabel, canPlay == ConcertResult.Played && !preparing))
                StartPractice(from, to);
            y += 52 * s;
            float calW = Mathf.Max(120 * s, VillageGui.TextWidth(calibrateLabel) + 26 * s);
            float hintW = VillageGui.TextWidth(practiceCalibHint) + 4 * s;
            float rowW = hintW + 8 * s + calW;
            float cx0 = Mathf.Round(x + (w - rowW) / 2);
            VillageGui.Label(new Rect(cx0, y, hintW, 20 * s), practiceCalibHint, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            if (StageGui.Outline(new Rect(cx0 + hintW + 8 * s, y, calW, 20 * s), calibrateLabel, UiSkin.RoleTeal, true))
            {
                AudioService.PlaySfx(SoundKeys.UiConfirm);
                if (BrambleSong.UI.UiRoot.Instance != null) BrambleSong.UI.UiRoot.Instance.Push(new BrambleSong.UI.CalibrationScreen());
            }
            y += 24 * s;
            if (concertReason != null)
                VillageGui.Label(new Rect(x + 10 * s, y, w - 20 * s, 18 * s), concertReason, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Short);
        }

        /// <summary>꾸미기 탭 글: 파트 이름과 그 파트를 맡은 라비(여럿이면 첫 라비 + 수).</summary>
        private void RebuildStyle(SaveData save, BandSongId song)
        {
            styleHelp = VillageText.Get("band.style.help", "라비가 없는 파트는 무대 반주가 채워요. 끄면 그 파트는 조용해요");
            styleTitle = VillageText.Format("band.style.title", "꾸밀 곡: {0}", SongName(song));
            styleLocked = BandSongStyleRules.IsFixed(song)
                ? VillageText.Get("band.style.fixed", "노래가 담긴 곡은 꾸미지 않고 그대로 들려줘요")
                : VillageText.Get("band.style.locked", "열린 완성곡만 꾸밀 수 있어요");
            styleOnShort = VillageText.Get("band.style.on_short", "반주 켬");
            styleOff = VillageText.Get("band.style.off", "꺼짐");
            styleSeated = VillageText.Get("band.style.seated", "라비가 연주");
            styleHouse = VillageText.Get("band.style.house", "무대 반주");
            stylePartsTitle = styleTitle + " · " + VillageText.Get("band.style.parts", "파트");
            styleRendering = VillageText.Get("band.style.rendering", "꾸민 소리를 만드는 중이에요…");
            preparingLabel = VillageText.Get("band.style.preparing", "소리 준비 중…");
            for (int p = 0; p < BandRules.PartCount; p++)
                toneLabels[p] = ToneName((BandPart)p, BandSongStyleRules.Tone(save, song, (BandPart)p));
            // 꾸민 곡이면 지금 바로 그리기 시작한다(공연 버튼을 누를 때 기다리지 않게). 같은 꾸밈이면 새로 그리지 않는다.
            var scoreNow = BandScoreBook.Get(song);
            if (scoreNow != null && BandSongStyleRules.CanCustomize(save, song))
            {
                BandSongStyleRules.Tones(save, song, styleTones);
                string[] ignored;
                BandStemVariants.TryGet(scoreNow, styleTones, out ignored);
            }
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                stylePartNames[p] = PartName((BandPart)p);
                string first = null;
                int count = 0;
                foreach (var m in members)
                {
                    if (BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part != (BandPart)p) continue;
                    if (first == null) first = VillageText.MonsterName(m.SpeciesId);
                    count++;
                }
                styleWho[p] = first == null ? null : count > 1 ? first + " +" + (count - 1) : first;
            }
        }

        // ---------- 꾸미기 탭(시안 stage-style.png): 파트 줄(파트 색 막대·음색·반주 스위치) ----------
        private const float StyleRowH = 30;
        private static float StylePartsSecH { get { return 10 + BandRules.PartCount * (StyleRowH + 4) + 2; } }
        private static float StyleHeight()
        {
            return 2 + HelpH + StylePartsSecH + 8 + 18 + 4;
        }

        private void DrawStyle(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            var song = SelectedSong;
            float x = r.x, w = r.width;
            float y = r.y + 2 * s;
            VillageGui.Label(new Rect(x + 2 * s, y, w - 4 * s, 16 * s), styleHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += HelpH * s;
            if (!BandSongStyleRules.CanCustomize(save, song))
            {
                StageGui.Section(new Rect(x, y, w, 40 * s), styleTitle, UiSkin.Accent, "icon.harp");
                VillageGui.Label(new Rect(x + 12 * s, y + 12 * s, w - 24 * s, 18 * s), styleLocked, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                return;
            }
            bool playing = player != null && player.Playing;
            StageGui.Section(new Rect(x, y, w, StylePartsSecH * s), stylePartsTitle, UiSkin.Accent, "icon.harp");
            float nameW = 70 * s, rightW = 120 * s, toneW = 120 * s;
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                var row = new Rect(x + 8 * s, y + 10 * s + p * (StyleRowH + 4) * s, w - 16 * s, StyleRowH * s);
                var col = UiSkin.PartColors[p];
                StageGui.Card(row, UiSkin.NoteFill, UiSkin.Line);
                Hud.Fill(new Rect(row.x + s, row.y + s, 4 * s, row.height - 2 * s), col);
                bool seated = styleWho[p] != null;
                bool muted = BandSongStyleRules.IsMuted(save, song, (BandPart)p);
                VillageGui.Label(new Rect(row.x + 12 * s, row.y, nameW, row.height), stylePartNames[p], VillageGui.BodySize, TextAnchor.MiddleLeft, true, UiSkin.Lighten(col, 0.3f));
                VillageGui.Label(new Rect(row.x + 12 * s + nameW, row.y, row.width - nameW - rightW - toneW - 32 * s, row.height),
                    seated ? styleWho[p] : styleHouse, VillageGui.BodySize, TextAnchor.MiddleLeft, false, seated ? (Color?)null : VillageGui.Dim);
                // 음색: 누를 때마다 다음 악기로(끝이면 곡 그대로). 리듬·베이스는 곡 뼈대라 바꾸지 않는다(흐린 버튼).
                var right = new Rect(row.xMax - rightW - 6 * s, row.y + 5 * s, rightW, row.height - 10 * s);
                var toneR = new Rect(right.x - toneW - 6 * s, right.y, toneW, right.height);
                if (StageGui.Button(toneR, toneLabels[p], StageGui.Look.Normal, !playing && BandTones.CountFor((BandPart)p) > 1))
                {
                    BandSongStyleRules.CycleTone(save, song, (BandPart)p);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
                // 라비가 선 파트는 그 라비 노트라 끌 수 없다("라비가 연주" 표). 나머지는 반주 켜고 끄기 스위치.
                if (seated) StageGui.Badge(right, styleSeated, UiSkin.Darken(UiSkin.RoleGold, 0.6f), UiSkin.Accent);
                else if (StageGui.Switch(right, !muted, muted ? styleOff : styleOnShort, !playing))
                {
                    BandSongStyleRules.ToggleMute(save, song, (BandPart)p);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (StylePartsSecH + 8) * s;
            BandStemVariants.PollPending();
            if (BandStemVariants.Rendering)
                VillageGui.Label(new Rect(x + 2 * s, y, w - 4 * s, 18 * s), styleRendering, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
        }

        /// <summary>음색 버튼 글. 바꿀 수 없는 파트는 "곡 그대로".</summary>
        private static string ToneName(BandPart part, int tone)
        {
            var v = BandTones.VoiceOf(part, tone);
            if (!v.HasValue) return VillageText.Get("band.tone.default", "곡 그대로");
            switch (v.Value)
            {
                case Voice.FolkHarp: return VillageText.Get("band.tone.harp", "하프");
                case Voice.EPiano: return VillageText.Get("band.tone.piano", "피아노");
                case Voice.Pad: return VillageText.Get("band.tone.pad", "전자 패드");
                case Voice.Strings: return VillageText.Get("band.tone.strings", "현악");
                case Voice.Flute: return VillageText.Get("band.tone.flute", "피리");
                case Voice.Ocarina: return VillageText.Get("band.tone.ocarina", "오카리나");
                case Voice.SynthLead: return VillageText.Get("band.tone.synth", "전자");
                case Voice.Reed: return VillageText.Get("band.tone.reed", "리드");
                case Voice.Bell: return VillageText.Get("band.tone.bell", "종");
                case Voice.MusicBox: return VillageText.Get("band.tone.musicbox", "오르골");
                case Voice.Kalimba: return VillageText.Get("band.tone.kalimba", "칼림바");
                case Voice.Marimba: return VillageText.Get("band.tone.marimba", "마림바");
                default: return VillageText.Get("band.tone.default", "곡 그대로");
            }
        }

        private void SetRange(int from, int to)
        {
            Ctx.Save.BandPracticeFrom = from;
            Ctx.Save.BandPracticeTo = to;
            AudioService.PlaySfx(SoundKeys.UiToggle);
            Ctx.Commit();
        }

        private void SetNoteSpeed(int percent)
        {
            Ctx.Save.BandNoteSpeed = percent;
            AudioService.PlaySfx(SoundKeys.UiToggle);
            Ctx.Commit();
        }

        private void SetLoop(bool on)
        {
            Ctx.Save.BandPracticeLoop = on;
            AudioService.PlaySfx(SoundKeys.UiToggle);
            Ctx.Commit();
        }

        private void StartPractice(int from, int to)
        {
            if (player != null && player.Playing) player.Stop();
            var save = Ctx.Save;
            if (concert == null || !concert.BeginPractice(SelectedSong, SelectedDifficulty, save.BandModifierPick, from, to, save.BandPracticeLoop))
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            ConcertStarted = true;
        }

        /// <summary>의뢰의 곡·난이도(도전 조건이면 그 도전도)를 골라 두고 악단 탭으로 돌아간다.</summary>
        private void PickWeekly(BandWeeklyData w)
        {
            var save = Ctx.Save;
            save.BandSong = w.Song;
            save.BandDifficultyPick = w.Difficulty;
            if ((BandWeeklyCondition)w.Condition == BandWeeklyCondition.WithModifier) save.BandModifierPick |= w.Param;
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            Ctx.Commit();
            Tab = 0;
        }

        private void Toggle(int monsterId)
        {
            var result = BandRules.Toggle(Ctx.Save, monsterId);
            if (result == SeatResult.NoSeat)
            {
                AudioService.PlaySfx(SoundKeys.UiError);
                Ctx.Toast(VillageText.Get("band.toast.full", "무대 자리가 다 찼어요. 무대를 올리면 자리가 늘어요"));
                return;
            }
            AudioService.PlaySfx(SoundKeys.UiToggle);
            Ctx.Commit();
        }

        /// <summary>공연(리듬 놀이)을 시작한다. 보상·기록은 공연이 끝날 때 BandConcert가 정리한다.</summary>
        private void StartConcert()
        {
            if (player != null && player.Playing) player.Stop();
            // 처음 공연 전에는 박자 맞춰 보기를 한 번 띄운다(닫으면 다시 안 띄운다). 그다음 공연 버튼을 다시 누른다.
            if (!BrambleSong.Settings.GameSettings.Data.CalibrationDone && BrambleSong.UI.UiRoot.Instance != null)
            {
                BrambleSong.UI.UiRoot.Instance.Push(new BrambleSong.UI.CalibrationScreen());
                return;
            }
            if (concert == null || !concert.Begin(SelectedSong, SelectedDifficulty, Ctx.Save.BandModifierPick)) { AudioService.PlaySfx(SoundKeys.UiError); return; }
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            ConcertStarted = true;
        }

        /// <summary>미리 듣기: 지금 편성으로 편곡한 소리만 튼다(보상·기록 없음). 공연 전에 편성 소리를 비교해 볼 수 있다.</summary>
        private void StartPreview()
        {
            var song = BandSongBook.Get(SelectedSong);
            BandRules.Members(Ctx.Save, members);
            var score = BandScoreBook.Get(SelectedSong);
            if (score != null)
            {
                // 완성곡: 공연과 같은 갈래 소리로 듣는다. 음 목록은 자리 불빛용(무대 라비 파트만).
                BandScoreBook.ToNotes(score, members, arranged);
                BandSwing.Apply(score, arranged);
                // 꾸민 곡(음색)이면 그려 둔 갈래로 듣는다. 아직 그리는 중이면 버튼이 막혀 있다.
                BandSongStyleRules.Tones(Ctx.Save, SelectedSong, styleTones);
                BandScore play;
                if (!BandStemVariants.TryGetScore(score, styleTones, out play)) { AudioService.PlaySfx(SoundKeys.UiError); return; }
                if (player != null) player.BeginPreview(song, arranged, play, BandSongStyleRules.MutedMask(Ctx.Save, SelectedSong));
                return;
            }
            BandArranger.Arrange(song, members, arranged);
            if (player != null) player.Begin(song, arranged);
        }

        // ---------- 글 ----------

        public static string PartName(BandPart p)
        {
            string ko = p == BandPart.Rhythm ? "리듬" : p == BandPart.Bass ? "베이스" : p == BandPart.Harmony ? "화음" : p == BandPart.Melody ? "주선율" : "반짝이";
            return VillageText.Get(BandRules.PartKey(p), ko);
        }

        /// <summary>잠긴 곡 버튼 글: 악보 곡은 "악보 필요", 궁합으로 열리는 완성곡은 "궁합 필요"(BandSongUnlocks).</summary>
        private static string LockedLabel(SaveData save, BandSongId id)
        {
            return BandSongUnlocks.IsOpenByCombos(save, id)
                ? VillageText.Get("band.song.locked", "악보 필요")
                : BandSongUnlocks.NeedsQuest(id) ? VillageText.Get("band.song.locked_quest", "퀘스트 필요")
                : VillageText.Get("band.song.locked_combo", "궁합 필요");
        }

        public static string SongName(BandSongId id)
        {
            var song = BandSongBook.Get(id);
            // 완성곡은 악보에 적힌 한국어 제목을 기본값으로 쓴다(곡이 늘 때마다 여기 고치지 않게).
            var score = BandScoreBook.Get(id);
            string ko = score != null ? score.TitleKo : id == BandSongId.Festival ? "마을 축제" : id == BandSongId.MoonLullaby ? "달빛 자장가" : id == BandSongId.ForestRun ? "숲길 달리기" : id == BandSongId.RainyTeahouse ? "비 오는 찻집" : id == BandSongId.Village ? "마을 노래" : id == BandSongId.Wind ? "바람" : id == BandSongId.Plenty ? "풍요" : id == BandSongId.Moon ? "달빛" : "메아리";
            string name = VillageText.Get(song.NameKey, ko);
            var language = BandSongVersions.LanguageOf(id);
            return language.HasValue ? VillageText.Format("band.version.name", "{0} · {1}", name, LanguageName(language.Value)) : name;
        }

        /// <summary>노래 언어 이름(지금 게임 언어로 적는다).</summary>
        private static string LanguageName(Language language)
        {
            switch (language)
            {
                case Language.English: return VillageText.Get("band.version.en", "영어");
                case Language.Japanese: return VillageText.Get("band.version.ja", "일본어");
                case Language.ChineseSimplified: return VillageText.Get("band.version.zh", "중국어");
                default: return VillageText.Get("band.version.ko", "한국어");
            }
        }

        public static string ModifierName(BandModifier m)
        {
            switch (m)
            {
                case BandModifier.Fast: return VillageText.Get("band.mod.fast", "빠르게");
                case BandModifier.Hidden: return VillageText.Get("band.mod.hidden", "노트 숨김");
                case BandModifier.Mirror: return VillageText.Get("band.mod.mirror", "거울");
                case BandModifier.SuddenDeath: return VillageText.Get("band.mod.sudden", "놓치면 끝");
                default: return VillageText.Get("band.mod.blind", "블라인드");
            }
        }

        /// <summary>공연 화면 제목 뒤에 붙일 켠 수식어 이름(" · 빠르게 · 거울"). 공연을 시작할 때 한 번만 부른다.</summary>
        public static string ModifierTag(int mods)
        {
            if (mods == 0) return "";
            var sb = new System.Text.StringBuilder();
            // 없앤 도전(노래를 빠르게)도 옛 순위표 줄에는 이름을 보인다. 지금 판에는 켜질 수 없다(BandModifiers.KeepAvailable).
            if (BandModifiers.Has(mods, BandModifier.Fast)) sb.Append(" · ").Append(ModifierName(BandModifier.Fast));
            foreach (var m in BandModifiers.All) if (BandModifiers.Has(mods, m)) sb.Append(" · ").Append(ModifierName(m));
            return sb.ToString();
        }

        public static string DifficultyName(BandDifficulty d)
        {
            string ko = d == BandDifficulty.Easy ? "쉬움" : d == BandDifficulty.Normal ? "보통" : d == BandDifficulty.Hard ? "어려움" : "마스터";
            return VillageText.Get(DifficultyKeys[(int)d], ko);
        }

        private static readonly string[] DifficultyKeys = { "band.diff.easy", "band.diff.normal", "band.diff.hard", "band.diff.master" };

        public static string ComboName(BandCombo c)
        {
            return VillageText.Get(BandRules.ComboKey(c), ComboNameKo(c));
        }

        private static string ComboNameKo(BandCombo c)
        {
            switch (c)
            {
                case BandCombo.Groove: return "그루브";
                case BandCombo.FullBand: return "풀 편성";
                case BandCombo.Hometown: return "고향 친구";
                case BandCombo.OneVoice: return "한목소리";
                case BandCombo.Duet: return "이중창";
                case BandCombo.StarSolo: return "별빛 솔로";
                case BandCombo.BigBeat: return "큰 북소리";
                case BandCombo.SongMatch: return "곡과 어울림";
                default: return "밤의 합창";
            }
        }

        private static string ComboDescKo(BandCombo c)
        {
            switch (c)
            {
                case BandCombo.Groove: return "리듬과 베이스가 함께 서요";
                case BandCombo.FullBand: return "다섯 파트가 모두 서요";
                case BandCombo.Hometown: return "같은 서식지 라비가 셋 이상";
                case BandCombo.OneVoice: return "셋 이상이 모두 같은 악기를 좋아해요";
                case BandCombo.Duet: return "주선율이 둘 이상";
                case BandCombo.StarSolo: return "금빛이나 드문 라비가 주선율을 맡아요";
                case BandCombo.BigBeat: return "리듬이 둘 이상";
                case BandCombo.SongMatch: return "곡이 살리는 파트가 무대에 있어요";
                default: return "셋 이상이 모두 밤에 만나는 라비";
            }
        }

        private static string ConcertReason(ConcertResult r)
        {
            switch (r)
            {
                case ConcertResult.AlreadyPlayed: return VillageText.Get("band.reason.done", "오늘은 이미 공연했어요");
                case ConcertResult.NoMembers: return VillageText.Get("band.reason.no_members", "무대에 라비를 세워요");
                case ConcertResult.SongLocked: return VillageText.Get("band.reason.locked", "공방에서 악보를 만들어야 해요");
                default: return VillageText.Get("band.reason.no_stage", "무대를 먼저 지어요");
            }
        }
    }
}
