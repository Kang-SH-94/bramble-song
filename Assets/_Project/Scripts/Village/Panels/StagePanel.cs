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


        public StagePanel(VillageContext ctx, BandConcertPlayer player, BandConcert concert) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Stage);
            this.player = player;
            this.concert = concert;
        }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Stage); } }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Stage; } }

        protected override string[] Tabs
        {
            get
            {
                if (Ctx.Save.LevelOf(BuildingId.Stage) <= 0) return null;
                return new[]
                {
                    VillageText.Get("band.tab.band", "악단"), VillageText.Get("band.tab.combos", "궁합"), VillageText.Get("band.tab.records", "기록"),
                    VillageText.Get("village.tab.building", "건물"),
                };
            }
        }

        private bool ShowsBuilding { get { return Tabs == null || Tab == 3; } }

        public override void Open()
        {
            base.Open();
            stamp = int.MinValue;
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
            if (save.BandWeekly != null) now = now * 31 + save.BandWeekly.Week * 2 + (save.BandWeekly.Done ? 1 : 0);
            for (int i = 0; i < save.BandSeats.Count; i++) now = now * 31 + save.BandSeats[i];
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
                var rec = BandRecords.Find(save, song, (BandDifficulty)i);
                diffLabels[i] = DifficultyName((BandDifficulty)i) + " " + BandChart.KeyCount((BandDifficulty)i) + VillageText.Get("band.keys", "키")
                    + (rec != null && rec.Plays > 0 && rec.BestScore > 0 ? " · " + BandPlaySession.RankText((BandRank)rec.BestRank) + (rec.FullCombo ? "★" : "") : "");
            }
            var best = BandRecords.Find(save, song, diff);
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
                songLabels[i] = songOpen[i] ? SongName(id) : VillageText.Get("band.song.locked", "악보 필요");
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

            comboCount = VillageText.Format("band.combo.found", "찾은 궁합 {0}/{1}", save.FoundCombos.Count, BandRules.ComboCount);
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                var c = (BandCombo)i;
                comboNames[i] = save.FoundCombos.Contains(i) ? ComboName(c) : "???";
                comboDescs[i] = VillageText.Get(BandRules.ComboDescKey(c), ComboDescKo(c));
                comboBonus[i] = "+" + Mathf.RoundToInt((float)(BandRules.ComboBonus(c) * 100)) + "%";
            }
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
            if (Tab == 1) return (4 + 20 + BandRules.ComboCount * (ComboRowH + 18) + 6) * s;
            if (Tab == 2) return RecordsHeight() * s;
            return (4 + 20 + SeatH + 6 + SongH + 6 + SongH + 6 + SongH + 2 + 16 + 6 + 18 + 4 + 18 + ConcertH + 4 + 18 + 8 + 20 + Mathf.Max(1, PickRows) * (PickH + 4) + 6) * s;
        }

        protected override void DrawContent(Rect r)
        {
            if (ShowsBuilding) { building.Draw(r); return; }
            Rebuild();
            if (player != null && player.JustFinished) player.JustFinished = false;
            if (Tab == 1) { DrawCombos(r); return; }
            if (Tab == 2) { DrawRecords(r); return; }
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
            float bw = (r.xMax - 6 * s - bx - gap * (songLabels.Length - 1)) / songLabels.Length;
            var selected = SelectedSong;
            for (int i = 0; i < songLabels.Length; i++)
            {
                var id = BandSongBook.Order[i];
                if (VillageGui.Button(new Rect(bx + i * (bw + gap), y, bw, SongH * s), songLabels[i], songOpen[i] && !playing, id == selected))
                {
                    save.BandSong = (int)id;
                    AudioService.PlaySfx(SoundKeys.UiToggle);
                    Ctx.Commit();
                }
            }
            y += (SongH + 6) * s;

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
            if (VillageGui.Button(start, startLabel, canPlay == ConcertResult.Played && !playing)) StartConcert();
            if (VillageGui.Button(listen, playing ? stopPreviewLabel : previewLabel, canPlay == ConcertResult.Played || playing))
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

        private void DrawCombos(Rect r)
        {
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), comboCount, VillageGui.BodySize, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            y += 20 * s;
            for (int i = 0; i < BandRules.ComboCount; i++)
            {
                var row = new Rect(r.x + 6 * s, y, r.width - 12 * s, (ComboRowH + 14) * s);
                VillageGui.Card(row, combos.Contains((BandCombo)i));
                bool found = Ctx.Save.FoundCombos.Contains(i);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 2 * s, 200 * s, 16 * s), comboNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, found ? VillageGui.Gold : VillageGui.Dim);
                VillageGui.Label(new Rect(row.xMax - 60 * s, row.y + 2 * s, 54 * s, 16 * s), comboBonus[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                VillageGui.Label(new Rect(row.x + 8 * s, row.y + 17 * s, row.width - 16 * s, 16 * s), comboDescs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                y += (ComboRowH + 18) * s;
            }
        }

        // ---------- 기록 탭 ----------

        /// <summary>기록 탭 높이(논리 픽셀). 순위표 칸을 더할 때 여기만 늘린다.</summary>
        private float RecordsHeight()
        {
            return 4 + 20 + WeeklyH + 10 + 20 + BandSongBook.Order.Length * (RecordRowH + 2) + 6;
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
            for (int i = 0; i < BandSongBook.Order.Length; i++)
            {
                var id = BandSongBook.Order[i];
                recordSongNames[i] = BandSongBook.IsUnlocked(save, id) ? SongName(id) : VillageText.Get("band.song.locked", "악보 필요");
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
            if (concert == null || !concert.Begin(SelectedSong, SelectedDifficulty, Ctx.Save.BandModifierPick)) { AudioService.PlaySfx(SoundKeys.UiError); return; }
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            ConcertStarted = true;
        }

        /// <summary>미리 듣기: 지금 편성으로 편곡한 소리만 튼다(보상·기록 없음). 공연 전에 편성 소리를 비교해 볼 수 있다.</summary>
        private void StartPreview()
        {
            var song = BandSongBook.Get(SelectedSong);
            BandRules.Members(Ctx.Save, members);
            BandArranger.Arrange(song, members, arranged);
            if (player != null) player.Begin(song, arranged);
        }

        // ---------- 글 ----------

        public static string PartName(BandPart p)
        {
            string ko = p == BandPart.Rhythm ? "리듬" : p == BandPart.Bass ? "베이스" : p == BandPart.Harmony ? "화음" : p == BandPart.Melody ? "주선율" : "반짝이";
            return VillageText.Get(BandRules.PartKey(p), ko);
        }

        public static string SongName(BandSongId id)
        {
            var song = BandSongBook.Get(id);
            string ko = id == BandSongId.Village ? "마을 노래" : id == BandSongId.Wind ? "바람" : id == BandSongId.Plenty ? "풍요" : id == BandSongId.Moon ? "달빛" : "메아리";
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
