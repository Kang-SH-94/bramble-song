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
        private const float SeatH = 62, SongH = 22, ConcertH = 26, PickH = 40, ComboRowH = 20;
        // 곡 버튼은 한 줄에 다섯까지(곡이 아홉으로 늘어 한 줄이면 이름이 잘렸다). 남는 곡은 아랫줄.
        private const int SongCols = 5;
        private static int SongRows { get { return (BandSongBook.Order.Length + SongCols - 1) / SongCols; } }
        private const int Columns = 3;

        // 다시 쓰는 목록(매 프레임 새로 만들지 않게)
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private readonly List<BandCombo> combos = new List<BandCombo>();
        private readonly List<BandNote> arranged = new List<BandNote>();

        // 글은 저장 값이 바뀔 때만 다시 만든다.
        private int stamp = int.MinValue;
        private string helpText, songTitle, concertReason, ranchTitle, comboLine, comboCount;
        private readonly string[] seatNames = new string[BandRules.MaxSeats];
        private readonly string[] seatParts = new string[BandRules.MaxSeats];
        private readonly string[] seatPortraits = new string[BandRules.MaxSeats];
        private readonly string[] songLabels = new string[BandSongBook.Order.Length];
        private readonly bool[] songOpen = new bool[BandSongBook.Order.Length];
        private readonly List<string> pickNames = new List<string>();
        private readonly List<string> pickParts = new List<string>();
        private readonly List<string> pickPortraits = new List<string>();
        private readonly string[] comboNames = new string[BandRules.ComboCount];
        private readonly string[] comboDescs = new string[BandRules.ComboCount];
        // 목장 합주에서 들은(아직 공연으로 못 찾은) 궁합의 힌트 줄. null이면 힌트 없음(줄을 그리지 않는다).
        // hintSpecies: 그 합주의 라비 이름들. 칸 너비가 바뀔 때만 다시 맞춰 hintShown에 넣는다(매 프레임 문자열 만들기 금지).
        private readonly string[][] hintSpecies = new string[BandRules.ComboCount][];
        private readonly string[] hintShown = new string[BandRules.ComboCount];
        private float hintFitWidth = -1;
        private const float HintLineH = 14;
        // 특별 궁합 줄(이름 + 단서 한 줄). 글은 Rebuild에서 한 번 만들어 두고 그리기에서는 쓰기만 한다(매 프레임 할당 없음).
        private readonly string[] specialNames = new string[BandSongUnlocks.Special.Length];
        private readonly string[] specialClues = new string[BandSongUnlocks.Special.Length];
        private readonly bool[] specialFound = new bool[BandSongUnlocks.Special.Length];
        private string specialCount;
        private readonly string[] comboBonus = new string[BandRules.ComboCount];
        private ConcertResult check, canPlay;
        private readonly string[] diffLabels = new string[BandChart.DifficultyCount];
        private readonly string[] modLabels = new string[5];
        private string modTitle, modLine;
        private string diffTitle, rewardLine, previewLabel, stopPreviewLabel, startLabel, recordLine;
        private int seatCount;
        // 기록 탭: 주간 의뢰 카드 + 곡별 최고 랭크 표
        private string weeklyTitle, weeklyTarget, weeklyCond, weeklyReward, weeklyState, weeklyPickLabel, recordsTitle;
        private bool weeklyDone;
        private readonly string[] recordSongNames = new string[BandSongBook.Order.Length];
        private readonly string[,] recordCells = new string[BandSongBook.Order.Length, BandChart.DifficultyCount];
        private const float WeeklyH = 104, RecordRowH = 20;
        private string boardTitle, boardEmpty;
        private readonly string[] boardRows = new string[LocalBandLeaderboard.Keep];
        private readonly string[] boardMods = new string[LocalBandLeaderboard.Keep];
        private int boardCount;
        private readonly List<BandBoardEntry> boardList = new List<BandBoardEntry>();
        // 연습 탭
        private const int MaxBars = 16; // 곡 마디 수 상한(지금 곡은 9마디). 넘으면 버튼이 이 수까지만
        private readonly string[] barLabels = new string[MaxBars];
        private readonly string[] speedLabels = new string[BandPractice.Speeds.Length];
        private string practiceHelp, practiceTarget, practiceFromTitle, practiceToTitle, practiceSpeedTitle, practiceLoopTitle,
            loopOnLabel, loopOffLabel, practiceStartLabel, calibrateLabel, practiceFromLine;
        private int practiceBars;
        private int calibStamp = int.MinValue;
        // 꾸미기 탭: 파트마다 이 파트를 맡은 라비(없으면 null = 무대 반주).
        private const float StyleRowH = 26;
        private readonly string[] stylePartNames = new string[BandRules.PartCount];
        private readonly string[] styleWho = new string[BandRules.PartCount];
        private string styleHelp, styleTitle, styleLocked, styleOn, styleOff, styleSeated, styleHouse;
        private string styleTempoTitle, styleRendering, preparingLabel;
        private readonly string[] tempoLabels = new string[BandTempo.Count];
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

        private BandSongId SelectedSong
        {
            get
            {
                var id = (BandSongId)Ctx.Save.BandSong;
                return System.Array.IndexOf(BandSongBook.Order, id) >= 0 && BandSongBook.IsUnlocked(Ctx.Save, id) ? id : BandSongId.Village;
            }
        }

        private void Rebuild()
        {
            var save = Ctx.Save;
            int now = ((VillageGui.Stamp(save) * 31 + save.BandSong) * 31 + save.BandDifficultyPick + save.BandRecords.Count * 7) * 31 + save.BandModifierPick;
            foreach (var rec in save.BandRecords) now = now * 31 + rec.BestScore;
            foreach (var e in save.BandBoard) now = now * 31 + e.Score;
            if (save.BandWeekly != null) now = now * 31 + save.BandWeekly.Week * 2 + (save.BandWeekly.Done ? 1 : 0);
            for (int i = 0; i < save.BandSeats.Count; i++) now = now * 31 + save.BandSeats[i];
            now = (now * 31 + save.JamHints.Count) * 31 + save.RanchJamDay; // 목장 합주 힌트가 늘거나 바뀌면 다시 만든다
            now = ((now * 31 + save.BandPracticeFrom) * 31 + save.BandPracticeTo) * 31 + save.BandPracticeSpeed * 2 + (save.BandPracticeLoop ? 1 : 0);
            now = now * 31 + BandSongStyleRules.MutedMask(save, (BandSongId)save.BandSong); // 꾸미기를 바꾸면 다시 만든다
            now = now * 31 + BandSongStyleRules.Tempo(save, (BandSongId)save.BandSong);
            for (int p = 0; p < BandRules.PartCount; p++) now = now * 7 + BandSongStyleRules.Tone(save, (BandSongId)save.BandSong, (BandPart)p);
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
            for (int i = 0; i < BandChart.DifficultyCount; i++)
            {
                var rec = BandRecords.Find(save, song, (BandDifficulty)i, BandSongStyleRules.Tempo(save, song));
                diffLabels[i] = DifficultyName((BandDifficulty)i) + " " + BandChart.KeyCount((BandDifficulty)i) + VillageText.Get("band.keys", "키")
                    + (rec != null && rec.Plays > 0 && rec.BestScore > 0 ? " · " + BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : "");
            }
            var best = BandRecords.Find(save, song, diff, BandSongStyleRules.Tempo(save, song));
            recordLine = best != null && best.BestScore > 0
                ? VillageText.Format("band.record.line", "최고 {0}점 · {1} · 최대 콤보 {2} · {3}번 공연", best.BestScore.ToString("N0"),
                    BandPlaySession.RankText((BandRank)best.BestRank) + (best.AllPerfect ? " " + VillageText.Get("band.result.all_perfect", "올 퍼펙트!") : best.FullCombo ? " " + VillageText.Get("band.result.full_combo", "풀 콤보!") : ""),
                    best.BestCombo, best.Plays)
                : VillageText.Get("band.record.none", "아직 기록이 없어요");
            previewLabel = VillageText.Get("band.preview", "미리 듣기");
            stopPreviewLabel = VillageText.Get("band.preview.stop", "듣기 멈추기");
            startLabel = VillageText.Get("band.start", "공연 시작");
            diffTitle = VillageText.Get("band.diff.title", "난이도");
            modTitle = VillageText.Get("band.mod.title", "도전");
            for (int i = 0; i < BandModifiers.All.Length; i++)
                modLabels[i] = ModifierName(BandModifiers.All[i]) + " +" + Mathf.RoundToInt((float)(BandModifiers.Bonus(BandModifiers.All[i]) * 100)) + "%";
            int mods = save.BandModifierPick;
            modLine = mods == 0
                ? VillageText.Get("band.mod.none", "도전을 켜면 보상이 늘고, S 이상이면 금빛 기운 알을 얻을 수 있어요")
                : VillageText.Format("band.mod.line", "보상 ×{0} · S 이상이면 금빛 기운 알 {1}%", BandModifiers.Multiplier(mods).ToString("0.00"),
                    Mathf.RoundToInt((float)(BandModifiers.GoldenEggChance(mods, BandRank.S) * 100)));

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
                }
            }

            songTitle = VillageText.Get("band.song.title", "곡");
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                var id = BandSongBook.Order[i];
                songOpen[i] = BandSongBook.IsUnlocked(save, id);
                songLabels[i] = songOpen[i] ? SongName(id) : LockedLabel(save, id);
            }

            // 지금 편성의 궁합을 한 줄로: "궁합: 그루브 +25% · 풀 편성 +50%"
            if (combos.Count == 0) comboLine = VillageText.Get("band.combo.none", "궁합 없음 · 파트를 섞어 세워 봐요");
            else
            {
                var sb = new System.Text.StringBuilder(VillageText.Get("band.combo.label", "궁합"));
                sb.Append(": ");
                for (int i = 0; i < combos.Count; i++)
                {
                    if (i > 0) sb.Append(" · ");
                    sb.Append(ComboName(combos[i])).Append(" +").Append(Mathf.RoundToInt((float)(BandRules.ComboBonus(combos[i]) * 100))).Append('%');
                }
                comboLine = sb.ToString();
            }

            int coins = BandRules.PreviewCoins(members, combos);
            concertReason = canPlay == ConcertResult.Played ? null : ConcertReason(canPlay);
            rewardLine = check == ConcertResult.AlreadyPlayed
                ? VillageText.Get("band.reward.done", "오늘 보상은 받았어요 · 기록 도전은 몇 번이고 할 수 있어요")
                : VillageText.Format("band.reward.line", "오늘 보상 약 +{0}멜 × 랭크(C 0.6 ~ SSS 1.5) × 난이도(쉬움 0.8 ~ 마스터 1.4)", coins);
            ranchTitle = VillageText.Get("band.ranch.title", "목장 라비 · 누르면 무대에 세우고, 한 번 더 누르면 내려요");

            pickNames.Clear(); pickParts.Clear(); pickPortraits.Clear();
            foreach (var m in save.Ranch)
            {
                pickNames.Add(VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : ""));
                pickParts.Add(PartName(BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part));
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

        private int PickRows { get { return (Ctx.Save.Ranch.Count + Columns - 1) / Columns; } }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            Rebuild();
            float s = VillageGui.S;
            if (Tab == 1) return (4 + 20 + BandRules.ComboCount * (ComboRowH + 18) + HintRows() * HintLineH + 6 + SpecialHeight()) * s;
            if (Tab == 2) return RecordsHeight() * s;
            if (Tab == 3) return (4 + 20 + 24 + 4 * (18 + SongH + 6) + 4 + ConcertH + 4 + 18 + 6) * s;
            if (Tab == 4) return (4 + 20 + 22 + 18 + SongH + 8 + BandRules.PartCount * (StyleRowH + 4) + 18 + 6) * s;
            return (4 + 20 + SeatH + 6 + SongRows * (SongH + 4) + 2 + SongH + 6 + SongH + 2 + 16 + 6 + 18 + 4 + 18 + ConcertH + 4 + 18 + 8 + 20 + Mathf.Max(1, PickRows) * (PickH + 4) + 6) * s;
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
            float s = VillageGui.S;
            var save = Ctx.Save;
            bool playing = player != null && player.Playing;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), helpText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 20 * s;

            // 무대 자리: 다섯 칸. 연주 중에는 음을 낸 자리가 금빛으로 반짝인다.
            float gap = 4 * s;
            float sw = (r.width - 12 * s - gap * (BandRules.MaxSeats - 1)) / BandRules.MaxSeats;
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var card = new Rect(r.x + 6 * s + i * (sw + gap), y, sw, SeatH * s);
                bool lit = playing && player.SeatLit(i);
                VillageGui.Card(card, lit);
                var well = new Rect(card.x + (card.width - 30 * s) / 2, card.y + 3 * s, 30 * s, 26 * s);
                VillageGui.Well(well);
                if (seatPortraits[i] != null) VillageGui.Icon(well, seatPortraits[i], 1);
                bool open = i < seatCount;
                VillageGui.Label(new Rect(card.x + 2 * s, card.y + 30 * s, card.width - 4 * s, 15 * s), seatNames[i], VillageGui.BodySize, TextAnchor.MiddleCenter, true,
                    open ? (Color?)null : VillageGui.Dim);
                if (seatParts[i] != null)
                    VillageGui.Label(new Rect(card.x + 2 * s, card.y + 45 * s, card.width - 4 * s, 15 * s), seatParts[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Gold);
                // 선 라비를 누르면 내린다(공연 중에는 바꾸지 않는다).
                if (!playing && open && save.BandSeats[i] != 0 && GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    BandRules.Seat(save, i, 0);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SeatH + 6) * s;

            // 곡 고르기
            VillageGui.Label(new Rect(r.x + 8 * s, y, 30 * s, SongH * s), songTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            float bx = r.x + 40 * s;
            float bw = (r.xMax - 6 * s - bx - gap * (SongCols - 1)) / SongCols;
            var selected = SelectedSong;
            for (int i = 0; i < songLabels.Length; i++)
            {
                var id = BandSongBook.Order[i];
                int col = i % SongCols, row = i / SongCols;
                if (VillageGui.Button(new Rect(bx + col * (bw + gap), y + row * (SongH + 4) * s, bw, SongH * s), songLabels[i], songOpen[i] && !playing, id == selected))
                {
                    save.BandSong = (int)id;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongRows * (SongH + 4) + 2) * s;

            // 난이도 고르기(4키 쉬움·보통, 6키 어려움, 8키 마스터). 버튼에 그 난이도 최고 랭크.
            VillageGui.Label(new Rect(r.x + 8 * s, y, 30 * s, SongH * s), diffTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            float dw = (r.xMax - 6 * s - bx - gap * (BandChart.DifficultyCount - 1)) / BandChart.DifficultyCount;
            var pickedDiff = SelectedDifficulty;
            for (int i = 0; i < BandChart.DifficultyCount; i++)
            {
                if (VillageGui.Button(new Rect(bx + i * (dw + gap), y, dw, SongH * s), diffLabels[i], !playing, (int)pickedDiff == i))
                {
                    save.BandDifficultyPick = i;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongH + 6) * s;

            // 챌린지 수식어(켜고 끄기). 켤수록 보상 배율과 금빛 기운 알 확률이 오른다.
            VillageGui.Label(new Rect(r.x + 8 * s, y, 30 * s, SongH * s), modTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            float mw = (r.xMax - 6 * s - bx - gap * (BandModifiers.All.Length - 1)) / BandModifiers.All.Length;
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                var m = BandModifiers.All[i];
                if (VillageGui.Button(new Rect(bx + i * (mw + gap), y, mw, SongH * s), modLabels[i], !playing, BandModifiers.Has(save.BandModifierPick, m)))
                {
                    save.BandModifierPick = BandModifiers.Toggle(save.BandModifierPick, m);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongH + 2) * s;
            VillageGui.Label(new Rect(bx, y, r.xMax - bx - 6 * s, 16 * s), modLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += (16 + 6) * s;

            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), comboLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                combos.Count > 0 ? VillageGui.Good : VillageGui.Dim);
            y += 22 * s;

            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), recordLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
            y += 18 * s;

            // 공연 시작(리듬 놀이) + 미리 듣기(편성 소리만 듣기, 보상 없음). 듣는 중에는 진행 막대.
            var start = new Rect(r.x + 6 * s, y, 150 * s, ConcertH * s);
            var listen = new Rect(start.xMax + gap, y, 120 * s, ConcertH * s);
            BandStemVariants.PollPending();
            bool preparing = BandStemVariants.Rendering;
            if (VillageGui.Button(start, preparing ? preparingLabel : startLabel, canPlay == ConcertResult.Played && !playing && !preparing)) StartConcert();
            if (VillageGui.Button(listen, playing ? stopPreviewLabel : previewLabel, (canPlay == ConcertResult.Played && !preparing) || playing))
            {
                if (playing) player.Stop(); else StartPreview();
            }
            var side = new Rect(listen.xMax + 8 * s, y, r.xMax - listen.xMax - 14 * s, ConcertH * s);
            if (playing)
            {
                var barR = new Rect(side.x, side.y + side.height / 2 - 3 * s, side.width, 6 * s);
                Hud.Fill(barR, VillageGui.CardLo);
                Hud.Fill(new Rect(barR.x, barR.y, barR.width * player.Progress, barR.height), VillageGui.Gold);
            }
            else if (concertReason != null)
                VillageGui.Label(side, concertReason, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
            y += (ConcertH + 4) * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), rewardLine, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += (18 + 8) * s;

            // 목장 라비 고르기
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), ranchTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            y += 20 * s;
            if (save.Ranch.Count == 0)
            {
                VillageGui.Label(new Rect(r.x + 16 * s, y, r.width - 24 * s, 18 * s), VillageText.Get("band.ranch.empty", "목장에 라비가 없어요"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                return;
            }
            float cw = (r.width - 12 * s - (Columns - 1) * gap) / Columns;
            for (int i = 0; i < save.Ranch.Count && i < pickNames.Count; i++)
            {
                var m = save.Ranch[i];
                var card = new Rect(r.x + 6 * s + (i % Columns) * (cw + gap), y + (i / Columns) * (PickH + 4) * s, cw, PickH * s);
                VillageGui.Card(card, save.BandSeats.Contains(m.Id));
                var well = new Rect(card.x + 4 * s, card.y + 4 * s, 32 * s, 32 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, pickPortraits[i], 1);
                VillageGui.Label(new Rect(well.xMax + 6 * s, card.y + 3 * s, card.xMax - well.xMax - 10 * s, 18 * s), pickNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(well.xMax + 6 * s, card.y + 20 * s, card.xMax - well.xMax - 10 * s, 16 * s), pickParts[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                if (!playing && GUI.Button(card, GUIContent.none, GUIStyle.none)) Toggle(m.Id);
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

        private static float SpecialHeight()
        {
            return BandSongUnlocks.Special.Length == 0 ? 0 : 8 + 20 + BandSongUnlocks.Special.Length * (ComboRowH + 18);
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

        private void DrawSpecial(Rect r, float y)
        {
            float s = VillageGui.S;
            y += 8 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), specialCount, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            for (int i = 0; i < specialNames.Length; i++)
            {
                var row = new Rect(r.x + 6 * s, y, r.width - 12 * s, (ComboRowH + 14) * s);
                VillageGui.Card(row, false);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 2 * s, row.width - 16 * s, 16 * s), specialNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, specialFound[i] ? VillageGui.Gold : VillageGui.Dim);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 17 * s, row.width - 16 * s, 16 * s), specialClues[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, specialFound[i] ? VillageGui.Dim : VillageGui.Good);
                y += (ComboRowH + 18) * s;
            }
        }

        private void DrawCombos(Rect r)
        {
            float s = VillageGui.S;
            float hintW = r.width - 28 * s;
            if (hintW != hintFitWidth) FitHints(hintW);
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), comboCount, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                float extra = hintShown[i] != null ? HintLineH : 0;
                var row = new Rect(r.x + 6 * s, y, r.width - 12 * s, (ComboRowH + 14 + extra) * s);
                VillageGui.Card(row, combos.Contains((BandCombo)i));
                bool found = Ctx.Save.FoundCombos.Contains(i);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 2 * s, 200 * s, 16 * s), comboNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, found ? VillageGui.Gold : VillageGui.Dim);
                VillageGui.Label(new Rect(row.xMax - 60 * s, row.y + 2 * s, 54 * s, 16 * s), comboBonus[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 17 * s, row.width - 16 * s, 16 * s), comboDescs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                // 목장 합주 힌트: 이 궁합을 낸 라비들. 이름은 아직 "???"로 두고 누구를 세우면 되는지만 알려 준다.
                if (hintShown[i] != null)
                    VillageGui.Label(new Rect(row.x + 8 * s, row.y + 31 * s, row.width - 16 * s, 14 * s), hintShown[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
                y += (ComboRowH + 18 + extra) * s;
            }
            DrawSpecial(r, y);
        }

        // ---------- 기록 탭 ----------

        /// <summary>기록 탭 높이(논리 픽셀). 순위표 칸을 더할 때 여기만 늘린다.</summary>
        private float RecordsHeight()
        {
            return 4 + 20 + WeeklyH + 10 + 20 + BandSongBook.Order.Length * (RecordRowH + 2) + 10 + 20 + LocalBandLeaderboard.Keep * (RecordRowH + 2) + 6;
        }

        private void RebuildRecords(SaveData save)
        {
            bool changed;
            var w = BandWeeklyRules.Current(save, out changed);
            if (changed) Ctx.Commit(); // 처음 본 의뢰를 저장에 적어 두어 주 중간에 바뀌지 않게
            weeklyDone = w.Done;
            weeklyTitle = VillageText.Format("band.weekly.title", "이번 주 공연 의뢰 · {0}일 남음", BandWeeklyRules.DaysLeft(save.Day));
            weeklyTarget = SongName((BandSongId)w.Song) + " · " + DifficultyName((BandDifficulty)w.Difficulty) + " "
                + BandChart.KeyCount((BandDifficulty)w.Difficulty) + VillageText.Get("band.keys", "키");
            weeklyCond = WeeklyConditionText(w);
            weeklyReward = VillageText.Format("band.weekly.reward", "보상: +{0}멜 · 송곳니 +{1} · 무대 라비의 금빛 기운 알", BandWeeklyRules.RewardCoins(w), BandWeeklyRules.FangReward);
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
                    string who = string.IsNullOrEmpty(e.Name) ? VillageText.Format("band.board.day", "{0}일째", e.Day) : e.Name;
                    boardRows[i] = VillageText.Format("band.board.row", "{0}위  {1}점  {2}  {3}", i + 1, e.Score.ToString("N0"),
                        BandPlaySession.RankText((BandRank)e.Rank) + (e.FullCombo ? "★" : ""), who);
                    string tag = ModifierTag(e.Modifiers);
                    boardMods[i] = tag.Length > 3 ? tag.Substring(3) : tag; // 앞의 " · " 떼기
                }
            }
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                var id = BandSongBook.Order[i];
                recordSongNames[i] = BandSongBook.IsUnlocked(save, id) ? SongName(id) : LockedLabel(save, id);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var rec = BandRecords.Find(save, id, (BandDifficulty)d);
                    string rank = rec != null && rec.BestScore > 0 ? BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : "-";
                    recordCells[i, d] = DifficultyName((BandDifficulty)d) + " " + rank;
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

        private void DrawRecords(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), weeklyTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, WeeklyH * s);
            VillageGui.Card(card, weeklyDone);
            float lx = card.x + 8 * s, lw = card.width - 16 * s;
            VillageGui.Label(new Rect(lx, card.y + 4 * s, lw, 18 * s), weeklyTarget, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Label(new Rect(lx, card.y + 22 * s, lw, 18 * s), weeklyCond, VillageGui.BodySize, TextAnchor.MiddleLeft, false);
            VillageGui.Label(new Rect(lx, card.y + 40 * s, lw, 18 * s), weeklyReward, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
            VillageGui.Label(new Rect(lx, card.y + 58 * s, lw, 18 * s), weeklyState, VillageGui.BodySize, TextAnchor.MiddleLeft, false, weeklyDone ? VillageGui.Gold : VillageGui.Dim);
            var w = save.BandWeekly;
            bool open = w != null && !weeklyDone && BandSongBook.IsUnlocked(save, (BandSongId)w.Song);
            if (VillageGui.Button(new Rect(card.xMax - 128 * s, card.y + 78 * s, 120 * s, 22 * s), weeklyPickLabel, open)) PickWeekly(w);
            y += (WeeklyH + 10) * s;

            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), recordsTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            float nameW = 84 * s;
            float cw = (r.width - 16 * s - nameW) / BandChart.DifficultyCount;
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, nameW, RecordRowH * s), recordSongNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                    VillageGui.Label(new Rect(r.x + 8 * s + nameW + d * cw, y, cw, RecordRowH * s), recordCells[i, d], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                y += (RecordRowH + 2) * s;
            }

            y += 10 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), boardTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            if (boardCount == 0)
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, RecordRowH * s), boardEmpty, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            for (int i = 0; i < boardCount; i++)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width * 0.6f, RecordRowH * s), boardRows[i], VillageGui.BodySize, TextAnchor.MiddleLeft, i == 0, i == 0 ? VillageGui.Gold : VillageGui.Ink);
                VillageGui.Label(new Rect(r.x + r.width * 0.6f, y, r.width * 0.4f - 8 * s, RecordRowH * s), boardMods[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Dim);
                y += (RecordRowH + 2) * s;
            }
        }

        // ---------- 연습 탭 ----------

        private void RebuildPractice(SaveData save, BandSongId songId, BandDifficulty diff)
        {
            var song = BandSongBook.Get(songId);
            practiceBars = Mathf.Min(MaxBars, BandPractice.BarCount(song));
            int from = save.BandPracticeFrom, to = save.BandPracticeTo;
            BandPractice.ClampRange(song, ref from, ref to);
            practiceHelp = VillageText.Get("band.practice.help", "어려운 마디만 골라 느리게 반복해요. 연습은 기록·보상·주간 의뢰에 들어가지 않아요");
            practiceTarget = VillageText.Format("band.practice.target", "곡: {0} · {1} {2}키{3} (곡·난이도·도전은 악단 탭에서)",
                SongName(songId), DifficultyName(diff), BandChart.KeyCount(diff), ModifierTag(save.BandModifierPick));
            practiceFromTitle = VillageText.Get("band.practice.from", "시작 마디");
            practiceToTitle = VillageText.Get("band.practice.to", "끝 마디");
            practiceSpeedTitle = VillageText.Get("band.practice.speed", "빠르기 (음 높이는 그대로)");
            practiceLoopTitle = VillageText.Get("band.practice.loop", "반복 (끝나면 바로 다시, Esc로 그만)");
            loopOnLabel = VillageText.Get("band.practice.loop_on", "반복 켬");
            loopOffLabel = VillageText.Get("band.practice.loop_off", "한 번만");
            practiceStartLabel = VillageText.Get("band.practice.start", "연습 시작");
            practiceFromLine = practiceFromTitle + " · " + VillageText.Format("band.practice.range", "{0}~{1}마디 / 전체 {2}마디", from, to, BandPractice.BarCount(song));
            for (int i = 0; i < practiceBars; i++) barLabels[i] = (i + 1).ToString();
            for (int i = 0; i < speedLabels.Length; i++) speedLabels[i] = Mathf.RoundToInt((float)(BandPractice.Speeds[i] * 100)) + "%";
        }

        private void DrawPractice(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            var song = BandSongBook.Get(SelectedSong);
            int from = save.BandPracticeFrom, to = save.BandPracticeTo;
            BandPractice.ClampRange(song, ref from, ref to);
            float x = r.x + 8 * s, w = r.width - 16 * s;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 20 * s;
            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceTarget, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            y += 24 * s;

            float gap = 4 * s;
            float bw = (w - gap * (practiceBars - 1)) / Mathf.Max(1, practiceBars);
            // 시작 마디: 끝보다 뒤를 고르면 끝도 같이 민다(구간이 뒤집히지 않게).
            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceFromLine, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 18 * s;
            for (int i = 0; i < practiceBars; i++)
                if (VillageGui.Button(new Rect(x + i * (bw + gap), y, bw, SongH * s), barLabels[i], true, i + 1 == from))
                    SetRange(i + 1, Mathf.Max(i + 1, to));
            y += (SongH + 6) * s;
            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceToTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 18 * s;
            for (int i = 0; i < practiceBars; i++)
                if (VillageGui.Button(new Rect(x + i * (bw + gap), y, bw, SongH * s), barLabels[i], i + 1 >= from, i + 1 == to))
                    SetRange(from, i + 1);
            y += (SongH + 6) * s;

            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceSpeedTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 18 * s;
            float sw = (w - gap * (speedLabels.Length - 1)) / speedLabels.Length;
            for (int i = 0; i < speedLabels.Length; i++)
                if (VillageGui.Button(new Rect(x + i * (sw + gap), y, sw, SongH * s), speedLabels[i], true, save.BandPracticeSpeed == i))
                {
                    save.BandPracticeSpeed = i;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            y += (SongH + 6) * s;

            VillageGui.Label(new Rect(x, y, w, 18 * s), practiceLoopTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 18 * s;
            float lw = (w - gap) / 2;
            if (VillageGui.Button(new Rect(x, y, lw, SongH * s), loopOnLabel, true, save.BandPracticeLoop)) SetLoop(true);
            if (VillageGui.Button(new Rect(x + lw + gap, y, lw, SongH * s), loopOffLabel, true, !save.BandPracticeLoop)) SetLoop(false);
            y += (SongH + 6) * s;

            // 박 보정 값은 옵션에서 바뀌므로 그때그때 글을 다시 만든다(바뀔 때만).
            if (calibStamp != GameSettingsOffset())
            {
                calibStamp = GameSettingsOffset();
                calibrateLabel = VillageText.Format("band.practice.calibrate", "박 보정 (지금 {0}ms)", calibStamp);
            }
            y += 4 * s;
            float half = (w - gap) / 2;
            BandStemVariants.PollPending();
            bool preparing = BandStemVariants.Rendering;
            if (VillageGui.Button(new Rect(x, y, half, ConcertH * s), preparing ? preparingLabel : practiceStartLabel, canPlay == ConcertResult.Played && !preparing)) StartPractice(from, to);
            if (VillageGui.Button(new Rect(x + half + gap, y, half, ConcertH * s), calibrateLabel))
            {
                AudioService.PlaySfx(SoundKeys.UiConfirm);
                if (BrambleSong.UI.UiRoot.Instance != null) BrambleSong.UI.UiRoot.Instance.Push(new BrambleSong.UI.CalibrationScreen());
            }
            y += (ConcertH + 4) * s;
            if (concertReason != null)
                VillageGui.Label(new Rect(x, y, w, 18 * s), concertReason, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
        }

        /// <summary>꾸미기 탭 글: 파트 이름과 그 파트를 맡은 라비(여럿이면 첫 라비 + 수).</summary>
        private void RebuildStyle(SaveData save, BandSongId song)
        {
            styleHelp = VillageText.Get("band.style.help", "라비가 없는 파트는 무대 반주가 채워요. 끄면 그 파트는 조용해요");
            styleTitle = VillageText.Format("band.style.title", "꾸밀 곡: {0}", SongName(song));
            styleLocked = VillageText.Get("band.style.locked", "열린 완성곡만 꾸밀 수 있어요");
            styleOn = VillageText.Get("band.style.on", "무대 반주 켜짐");
            styleOff = VillageText.Get("band.style.off", "꺼짐");
            styleSeated = VillageText.Get("band.style.seated", "라비가 연주");
            styleHouse = VillageText.Get("band.style.house", "무대 반주");
            styleTempoTitle = VillageText.Get("band.style.tempo", "빠르기");
            styleRendering = VillageText.Get("band.style.rendering", "꾸민 소리를 만드는 중이에요…");
            preparingLabel = VillageText.Get("band.style.preparing", "소리 준비 중…");
            for (int t = 0; t < BandTempo.Count; t++)
                tempoLabels[t] = TempoName(t) + " " + Mathf.RoundToInt((float)(BandTempo.Scale(t) * 100)) + "%";
            for (int p = 0; p < BandRules.PartCount; p++)
                toneLabels[p] = ToneName((BandPart)p, BandSongStyleRules.Tone(save, song, (BandPart)p));
            // 꾸민 곡이면 지금 바로 그리기 시작한다(공연 버튼을 누를 때 기다리지 않게). 같은 꾸밈이면 새로 그리지 않는다.
            var scoreNow = BandScoreBook.Get(song);
            if (scoreNow != null && BandSongStyleRules.CanCustomize(save, song))
            {
                BandSongStyleRules.Tones(save, song, styleTones);
                string[] ignored;
                BandStemVariants.TryGet(scoreNow, BandSongStyleRules.Tempo(save, song), styleTones, out ignored);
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

        private void DrawStyle(Rect r)
        {
            float s = VillageGui.S;
            var save = Ctx.Save;
            var song = SelectedSong;
            float x = r.x + 8 * s, w = r.width - 16 * s;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(x, y, w, 18 * s), styleHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 20 * s;
            VillageGui.Label(new Rect(x, y, w, 18 * s), styleTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            y += 22 * s;
            if (!BandSongStyleRules.CanCustomize(save, song))
            {
                VillageGui.Label(new Rect(x, y, w, 18 * s), styleLocked, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                return;
            }
            bool playing = player != null && player.Playing;
            float gap = 4 * s;
            // 빠르기 3단계(느리게 · 보통 · 빠르게). 기록은 단계마다 따로 남는다.
            VillageGui.Label(new Rect(x, y, w, 18 * s), styleTempoTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 18 * s;
            int tempo = BandSongStyleRules.Tempo(save, song);
            float tw = (w - gap * (BandTempo.Count - 1)) / BandTempo.Count;
            for (int i = 0; i < BandTempo.DisplayOrder.Length; i++)
            {
                int t = BandTempo.DisplayOrder[i];
                if (VillageGui.Button(new Rect(x + i * (tw + gap), y, tw, SongH * s), tempoLabels[t], !playing, t == tempo))
                {
                    BandSongStyleRules.SetTempo(save, song, t);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongH + 8) * s;
            float nameW = 58 * s, buttonW = 104 * s, toneW = 84 * s;
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                var row = new Rect(x, y, w, StyleRowH * s);
                VillageGui.Card(row, false);
                bool seated = styleWho[p] != null;
                bool muted = BandSongStyleRules.IsMuted(save, song, (BandPart)p);
                VillageGui.Label(new Rect(row.x + 6 * s, row.y, nameW, row.height), stylePartNames[p], VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
                VillageGui.Label(new Rect(row.x + 6 * s + nameW, row.y, row.width - nameW - buttonW - toneW - 20 * s, row.height),
                    seated ? styleWho[p] : styleHouse, VillageGui.BodySize, TextAnchor.MiddleLeft, false, seated ? (Color?)null : VillageGui.Dim);
                // 라비가 선 파트는 그 라비 노트라 끌 수 없다(버튼을 흐리게, "라비가 연주").
                var btn = new Rect(row.xMax - buttonW - 4 * s, row.y + 3 * s, buttonW, row.height - 6 * s);
                // 음색: 누를 때마다 다음 악기로(끝이면 곡 그대로). 리듬·베이스는 곡 뼈대라 바꾸지 않는다(흐린 버튼).
                var toneBtn = new Rect(btn.x - toneW - 4 * s, btn.y, toneW, btn.height);
                if (VillageGui.Button(toneBtn, toneLabels[p], !playing && BandTones.CountFor((BandPart)p) > 1, false))
                {
                    BandSongStyleRules.CycleTone(save, song, (BandPart)p);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
                string label = seated ? styleSeated : muted ? styleOff : styleOn;
                if (VillageGui.Button(btn, label, !seated && !playing, !seated && !muted))
                {
                    BandSongStyleRules.ToggleMute(save, song, (BandPart)p);
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
                y += (StyleRowH + 4) * s;
            }
            BandStemVariants.PollPending();
            if (BandStemVariants.Rendering)
                VillageGui.Label(new Rect(x, y, w, 18 * s), styleRendering, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
        }

        private static string TempoName(int tempo)
        {
            return tempo == BandTempo.Slow ? VillageText.Get("band.tempo.slow", "느리게")
                : tempo == BandTempo.Fast ? VillageText.Get("band.tempo.fast", "빠르게")
                : VillageText.Get("band.tempo.normal", "보통");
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

        private static int GameSettingsOffset()
        {
            // 달래기와 같은 기준: 옵션 값 + 자동 출력 지연(소리 맞춤 화면은 자동 지연을 뺀 나머지만 저장한다).
            return BrambleSong.Settings.GameSettings.AudioOffsetMs + (int)System.Math.Round(CalmSound.OutputLatencySeconds * 1000);
        }

        private void SetRange(int from, int to)
        {
            Ctx.Save.BandPracticeFrom = from;
            Ctx.Save.BandPracticeTo = to;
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
            if (concert == null || !concert.BeginPractice(SelectedSong, SelectedDifficulty, save.BandModifierPick, from, to,
                    BandPractice.Speed(save.BandPracticeSpeed), save.BandPracticeLoop))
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
                // 꾸민 곡(빠르기·음색)이면 그려 둔 갈래로 듣는다. 아직 그리는 중이면 버튼이 막혀 있다.
                int tempo = BandSongStyleRules.Tempo(Ctx.Save, SelectedSong);
                BandSongStyleRules.Tones(Ctx.Save, SelectedSong, styleTones);
                BandScore play;
                if (!BandStemVariants.TryGetScore(score, tempo, styleTones, out play)) { AudioService.PlaySfx(SoundKeys.UiError); return; }
                if (player != null) player.BeginPreview(song, arranged, play, BandSongStyleRules.MutedMask(Ctx.Save, SelectedSong), BandTempo.Scale(tempo));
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
                : VillageText.Get("band.song.locked_combo", "궁합 필요");
        }

        public static string SongName(BandSongId id)
        {
            var song = BandSongBook.Get(id);
            // 완성곡은 악보에 적힌 한국어 제목을 기본값으로 쓴다(곡이 늘 때마다 여기 고치지 않게).
            var score = BandScoreBook.Get(id);
            string ko = score != null ? score.TitleKo : id == BandSongId.Festival ? "마을 축제" : id == BandSongId.MoonLullaby ? "달빛 자장가" : id == BandSongId.ForestRun ? "숲길 달리기" : id == BandSongId.RainyTeahouse ? "비 오는 찻집" : id == BandSongId.Village ? "마을 노래" : id == BandSongId.Wind ? "바람" : id == BandSongId.Plenty ? "풍요" : id == BandSongId.Moon ? "달빛" : "메아리";
            return VillageText.Get(song.NameKey, ko);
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
