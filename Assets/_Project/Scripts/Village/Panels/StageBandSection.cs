// 역할: 무대 창 공연 탭. 처음 보는 사람도 알게 "1 라비 세우기 → 2 곡과 노트 양 → 3 공연하기" 차례로 보여 준다.
//       키 수·노트 속도·도전·최근 곡은 "더 고르기" 안에 두고, 공연 시작 버튼은 늘 오른쪽에 보인다.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 하나 들고 Refresh(값이 바뀔 때)와 Draw(OnGUI)를 부른다.
// 왜: 처음 본 사람은 라비를 왜 골라 넣는지 하나도 모르겠다는 사용자 지적. 까닭을 맨 위에 적고 지금 할 일에만 금빛 테를 두른다.
//     차례·채우기 판단은 Logic/StageGuideRules가 한다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class StageBandSection
    {
        // 배치(논리 픽셀). 전체가 1080p에서 굴리지 않고 한 화면에 들어오는 높이다. 바꾸면 tools/fonts/check_text_widths.py 표도 본다.
        private const float ColumnH = 284, ConcertW = 196, ColumnGap = 10, SeatsH = 133, SongH = 98, MoreBarH = 25, StepGap = 14, SeatGap = 6;
        public const float Height = 2 + StageGuideGui.WhyStep + ColumnH + 3;
        /// <summary>자리 칸이 이보다 넓으면 파트를 쉬운 말로, 좁으면(4·5자리) 짧은 파트 이름으로 적는다.</summary>
        private const float WideSeat = 118;
        private const int RecentShown = 3;

        private readonly StagePanel panel;
        private readonly VillageContext ctx;
        private readonly BandConcertPlayer player;
        private readonly StageNotePicks picks = new StageNotePicks();
        private readonly SongLyricLine lyric = new SongLyricLine(TextAnchor.MiddleCenter);
        private int pendingRecent = -1; // 눌러 둔 최근 곡(-1 = 없음). "곡 선택하기"까지 눌러야 바뀐다(실수로 누르면 앞 곡을 다시 찾아야 한다는 지적)
        private bool more; // "더 고르기"를 폈는지

        // Refresh에서만 다시 만드는 값(그리기에서는 읽기만 해서 매 프레임 할당이 없다)
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private readonly List<BandCombo> combos = new List<BandCombo>();
        private readonly MonsterInstance[] seats = new MonsterInstance[BandRules.MaxSeats];
        private readonly string[] seatNames = new string[BandRules.MaxSeats], seatNames2 = new string[BandRules.MaxSeats], seatWords = new string[BandRules.MaxSeats], seatParts = new string[BandRules.MaxSeats];
        private readonly int[] seatPart = new int[BandRules.MaxSeats];
        private readonly string[] keyCaps = new string[8];
        private readonly string[] modLabels = new string[BandModifiers.All.Length], modBonus = new string[BandModifiers.All.Length];
        private readonly string[] speedLabels = new string[BandNoteSpeed.Steps.Length];
        private readonly List<BandSongId> versions = new List<BandSongId>(), recents = new List<BandSongId>();
        private readonly List<string> versionLabels = new List<string>(), recentLabels = new List<string>();
        private int seatCount, keyCount;
        private StageStep step;
        private string shortLabel, fullLabel; // 길이 단추("짧게 1:06" · "전체 3:14"). 짧은 버전이 없는 곡이면 null
        private bool canFill, firstTime, canPlay;
        private string why1, why2, step1, step2, step3, fill, seatHint, pick, pickSub, changeSong, newSongs, moreLabel, moreNow, moreTitle, moreDone;
        private string songName, songTags, songPicture, speedTitle, modTitle, modLine, recentTitle, recentPick, recentKeep, recentAsk;
        private string howTitle, howText, bestTitle, best1, best2, getTitle, getNone, get1, get2, bonus, bonusNames, noBonus, modNow, reason, start, preparing, preview, stopPreview;

        public StageBandSection(StagePanel panel, VillageContext ctx, BandConcertPlayer player)
        {
            this.panel = panel;
            this.ctx = ctx;
            this.player = player;
        }

        public void Open() { more = false; pendingRecent = -1; }

        /// <summary>글과 편성을 다시 만든다. 저장 값·언어가 바뀔 때만 StagePanel.Rebuild가 부른다.</summary>
        public void Refresh(BandSongId song, BandDifficulty difficulty, string concertReason, string best1, string best2)
        {
            var save = ctx.Save;
            seatCount = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
            BandRules.Members(save, members);
            BandRules.Combos(members, song, combos);
            picks.Refresh(save, song);
            step = StageGuideRules.CurrentStep(save, members.Count);
            firstTime = StageGuideRules.IsFirstTime(save);
            canFill = StageGuideRules.CanFill(save);
            canPlay = BandRules.CanPlay(save, song) == ConcertResult.Played;
            RefreshSeats(save);

            why1 = VillageText.Get("band.guide.why1", "라비가 무대에서 연주하면, 나는 그 소리를 박자에 맞춰 눌러요.");
            why2 = VillageText.Get("band.guide.why2", "공연을 마치면 마을 사람들이 멜을 주고, 무대에 선 라비가 자라요.");
            step1 = VillageText.Get("band.guide.step1", "라비 세우기");
            step2 = VillageText.Get("band.guide.step2", "곡과 노트 양 고르기");
            step3 = VillageText.Get("band.guide.step3", "공연하기");

            changeSong = VillageText.Get("band.change", "곡 바꾸기");
            int news = NewSongRules.Count(save);
            newSongs = news > 0 ? VillageText.Format("band.new_songs", "NEW {0}", news) : null;
            songName = StagePanel.SongName(song);
            songTags = SongPickerScreen.TagsOf(song);
            songPicture = SongPickerScreen.PictureOf(song);
            bool hasShort = BandShortSongs.Has(song);
            shortLabel = hasShort ? StagePanel.LengthLabel(song, true) : null;
            fullLabel = hasShort ? StagePanel.LengthLabel(song, false) : null;
            BandSongVersions.Choices(save, song, BandSongVersions.Ready, versions);
            if (versions.Count > 0) songName = StagePanel.SongName(BandSongVersions.BaseOf(song)); // 부르는 언어는 바로 아래 단추가 보여 주니 이름에서 뺀다(길이 단추 자리)
            versionLabels.Clear();
            foreach (var v in versions) versionLabels.Add(StagePanel.LanguageName(BandSongVersions.LanguageOf(v).Value));
            RefreshMore(save, song);
            RefreshConcert(save, difficulty, concertReason, best1, best2);
        }

        private void RefreshSeats(SaveData save)
        {
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var m = i < seatCount && save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                seats[i] = m;
                if (m == null) continue;
                var part = StageGuideGui.PartOf(m);
                seatPart[i] = (int)part;
                SplitName(VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : ""), i);
                seatWords[i] = StageGuideGui.Does(part);
                seatParts[i] = StagePanel.PartName(part);
            }
            pick = VillageText.Get("band.seat.pick", "라비 고르기");
            pickSub = VillageText.Get("band.guide.pick_sub", "눌러서 골라요");
            fill = VillageText.Get("band.guide.fill", "빈 자리 알아서 채우기");
            int level = save.LevelOf(BuildingId.Stage);
            if (save.Ranch.Count == 0) seatHint = VillageText.Get("band.ranch.empty", "목장에 라비가 없어요");
            else if (members.Count == 0) seatHint = VillageText.Get("band.guide.fill_hint", "잘 모르겠으면 눌러 보세요");
            else if (members.Count == seatCount && level < BuildingRules.MaxLevel) seatHint = VillageText.Format("band.guide.next_seat", "무대 {0}레벨이면 자리가 늘어요", level + 1);
            else seatHint = VillageText.Get("band.guide.seat_hint", "라비를 누르면 바꿀 수 있어요");
        }

        /// <summary>자리가 넷·다섯이면 칸이 좁아 긴 이름이 칸 밖으로 나간다. 그때만 두 줄로 나눈다: 띄어쓰기가 있으면 거기서, 없으면 가운데서.</summary>
        private void SplitName(string name, int seat)
        {
            seatNames[seat] = name;
            seatNames2[seat] = null;
            if (VillageGui.TextWidth(name, VillageGui.BodySize, true) <= (SeatWidth(seatCount) - 6) * VillageGui.S) return;
            int middle = (name.Length + 1) / 2, cut = middle;
            for (int i = 1; i < name.Length - 1; i++)
                if (name[i] == ' ' && (name[cut] != ' ' || Mathf.Abs(i - middle) < Mathf.Abs(cut - middle))) cut = i;
            seatNames[seat] = name.Substring(0, cut).TrimEnd();
            seatNames2[seat] = name.Substring(cut).TrimStart();
        }

        /// <summary>자리 칸 너비(논리 픽셀). 왼쪽 칸 = 내용 620 - 양쪽 2 - 공연 칸 - 틈.</summary>
        private static float SeatWidth(int seats) { return (616 - ConcertW - ColumnGap - 16 - SeatGap * (seats - 1)) / seats; }

        private void RefreshMore(SaveData save, BandSongId song)
        {
            keyCount = BandChart.PickedKeys(save.BandKeyPick);
            int speed = BandNoteSpeed.Clamp(save.BandNoteSpeed), on = 0;
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                var m = BandModifiers.All[i];
                if (BandModifiers.Has(save.BandModifierPick, m)) on++;
                modLabels[i] = StagePanel.ModifierName(m) + ": " + ModifierTells(m);
                modBonus[i] = VillageText.Format("band.guide.mod.bonus", "멜 +{0}%", Percent(BandModifiers.Bonus(m)));
            }
            for (int i = 0; i < speedLabels.Length; i++) speedLabels[i] = BandNoteSpeed.Steps[i] + "%";
            moreLabel = VillageText.Get("band.guide.more", "더 고르기");
            moreNow = VillageText.Format("band.guide.more_now", "{0}키 · 노트 속도 {1}% · {2}", keyCount, speed,
                on == 0 ? VillageText.Get("band.concert.no_mod", "도전 없음") : VillageText.Format("band.guide.more_mods", "도전 {0}개", on));
            moreTitle = VillageText.Get("band.guide.more_title", "더 고르기 · 익숙해지면 바꿔 보세요");
            moreDone = VillageText.Get("band.guide.more_done", "다 골랐어요");
            speedTitle = VillageText.Get("band.notespeed.title", "노트 속도 · 노래 빠르기는 그대로예요");
            modTitle = VillageText.Get("band.sec.mods", "도전 · 켤수록 보상이 늘어요");
            modLine = on == 0
                ? VillageText.Get("band.mod.none", "켜면 보상이 늘고, S 이상이면 금빛 기운 알을 얻을 수 있어요")
                : VillageText.Format("band.mod.line", "보상 ×{0} · S 이상이면 금빛 기운 알 {1}%", BandModifiers.Multiplier(save.BandModifierPick).ToString("0.00"),
                    Percent(BandModifiers.GoldenEggChance(save.BandModifierPick, BandRank.S)));
            modNow = on == 0 ? null : VillageText.Format("band.guide.more_mods", "도전 {0}개", on) + " · ×" + BandModifiers.Multiplier(save.BandModifierPick).ToString("0.00");

            recentTitle = VillageText.Get("band.recent", "최근에 친 곡");
            var pending = pendingRecent >= 0 && pendingRecent < recents.Count ? recents[pendingRecent] : (BandSongId?)null;
            recents.Clear();
            recentLabels.Clear();
            foreach (int r in save.BandRecents)
            {
                var id = (BandSongId)r;
                if (recents.Count == RecentShown) break;
                if (id == BandSongVersions.BaseOf(song) || System.Array.IndexOf(BandSongBook.Order, id) < 0 || !BandSongBook.IsUnlocked(save, id)) continue;
                recents.Add(id);
                recentLabels.Add(StagePanel.SongName(id));
            }
            pendingRecent = pending.HasValue ? recents.IndexOf(pending.Value) : -1; // 목록이 바뀌어도 눌러 둔 그 곡을 가리키게
            recentPick = VillageText.Get("band.recent.pick", "곡 선택하기");
            recentKeep = VillageText.Get("band.recent.keep", "그대로 두기");
            recentAsk = pendingRecent < 0 ? null : VillageText.Format("band.recent.ask", "이 곡으로 바꿀까요? {0}", recentLabels[pendingRecent]);
        }

        private void RefreshConcert(SaveData save, BandDifficulty difficulty, string concertReason, string bestLine1, string bestLine2)
        {
            howTitle = VillageText.Get("band.guide.how", "이렇게 쳐요");
            howText = VillageText.Get("band.guide.how_text", "노트가 누르는 선에 닿을 때\n그 줄의 키를 눌러요");
            var columns = GestureCalmHud.ColumnsFor(keyCount);
            for (int i = 0; i < keyCaps.Length; i++) keyCaps[i] = i < columns.Length ? CalmHud.RhythmKeyLabel(columns[i]) : null;
            bestTitle = VillageText.Get("band.concert.best", "내 최고 기록");
            best1 = bestLine1;
            best2 = bestLine2;

            getTitle = VillageText.Get("band.guide.get", "마치면 받아요");
            getNone = VillageText.Get("band.guide.get_none", "라비를 한 마리만 세워도\n공연할 수 있어요");
            if (BandRules.PlayedToday(save))
            {
                get1 = VillageText.Get("band.reward.done1", "오늘 보상은 받았어요");
                get2 = VillageText.Get("band.reward.done2", "기록 도전은 계속 할 수 있어요");
            }
            else
            {
                get1 = VillageText.Format("band.guide.get_mel", "약 {0}멜 · 하루 한 번", BandRecords.ExpectedCoins(save, members, combos, difficulty, save.BandModifierPick));
                get2 = VillageText.Format("band.guide.get_exp", "무대에 선 라비 경험치 +{0}", BandRules.ConcertExp);
            }
            bonus = combos.Count == 0 ? null : VillageText.Format("band.guide.bonus", "합주 보너스 · 멜 +{0}%", Percent(BandRules.TotalBonus(combos)));
            noBonus = VillageText.Get("band.guide.no_bonus", "어울리는 라비끼리 세우면\n합주 보너스를 더 받아요");
            bonusNames = "";
            for (int i = 0; i < combos.Count; i++) bonusNames += (i == 0 ? "" : ", ") + StagePanel.ComboName(combos[i]);
            reason = members.Count == 0 ? null : concertReason; // 라비가 없으면 아래 안내(getNone)가 까닭을 말한다
            start = VillageText.Get("band.start", "공연 시작");
            preparing = VillageText.Get("band.style.preparing", "소리 준비 중…");
            preview = VillageText.Get("band.preview", "미리 듣기");
            stopPreview = VillageText.Get("band.preview.stop", "듣기 멈추기");
        }

        private static int Percent(double ratio) { return Mathf.RoundToInt((float)(ratio * 100)); }

        private static string ModifierTells(BandModifier m)
        {
            switch (m)
            {
                case BandModifier.Hidden: return VillageText.Get("band.guide.mod.hidden", "노트가 끝에서 사라져요");
                case BandModifier.Mirror: return VillageText.Get("band.guide.mod.mirror", "줄이 좌우로 뒤집혀요");
                case BandModifier.SuddenDeath: return VillageText.Get("band.guide.mod.sudden", "하나 놓치면 끝나요");
                default: return VillageText.Get("band.guide.mod.blind", "점수가 안 보여요");
            }
        }

        // ---------- 그리기 ----------

        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            bool playing = player != null && player.Playing;
            float x = r.x + 2 * s, w = r.width - 4 * s, y = r.y + 2 * s;
            // 미리 듣는 동안 안내 띠 자리는 지금 부르는 가사가 쓴다(번역까지 두 줄이 들어가는 높이).
            var strip = new Rect(x, y, w, StageGuideGui.WhyHeight * s);
            if (playing && player.Lyrics != null && BrambleSong.Settings.GameSettings.ShowLyrics)
            {
                StageGui.Card(strip, UiSkin.NoteFill, UiSkin.Line); // 가사 사이 쉬는 동안에도 칸은 비워 둔다(안내 글과 번갈아 바뀌면 어지럽다)
                lyric.Draw(strip, player.Lyrics, player.SongSeconds);
            }
            else StageGuideGui.Why(x, y, w, why1, why2);
            y += StageGuideGui.WhyStep * s;

            float rw = ConcertW * s, lw = w - rw - ColumnGap * s;
            DrawConcert(new Rect(x + lw + ColumnGap * s, y, rw, ColumnH * s), playing);
            if (more) { DrawMore(new Rect(x, y, lw, ColumnH * s), playing); return; }
            DrawSeats(new Rect(x, y, lw, SeatsH * s), playing);
            DrawSong(new Rect(x, y + (SeatsH + StepGap) * s, lw, SongH * s), playing);

            var bar = new Rect(x, y + (ColumnH - MoreBarH) * s, lw, MoreBarH * s);
            if (StageGui.Button(bar, "", StageGui.Look.Normal))
            {
                more = true;
                AudioService.PlaySfx(SoundKeys.UiToggle);
            }
            StageGuideGui.Text(bar.x + 24 * s, bar.y, 100 * s, moreLabel, UiSkin.RoleGoldInk, true, TextAnchor.MiddleLeft, MoreBarH);
            StageGuideGui.Text(bar.x + 126 * s, bar.y, lw - 150 * s, moreNow, UiSkin.RoleGoldInk, false, TextAnchor.MiddleRight, MoreBarH);
        }

        private void DrawSeats(Rect c, bool playing)
        {
            float s = VillageGui.S;
            StageGuideGui.Step(c, "1", step1, step == StageStep.Seat, members.Count > 0);
            float gap = SeatGap * s, sw = (c.width - 16 * s - gap * (seatCount - 1)) / seatCount;
            for (int i = 0; i < seatCount; i++)
            {
                var card = new Rect(c.x + 8 * s + i * (sw + gap), c.y + 11 * s, sw, 88 * s);
                DrawSeat(card, i, playing);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) panel.OpenLabiPicker(i); // 바꾸기·내리기도 고르기 창에서
            }
            float by = c.y + 104 * s, bw = 150 * s;
            if (StageGui.Button(new Rect(c.x + 8 * s, by, bw, 23 * s), fill, step == StageStep.Seat && canFill ? StageGui.Look.Selected : StageGui.Look.Normal, canFill))
            {
                if (playing) player.Stop(); // 편성이 바뀌면 듣던 소리와 달라진다
                StageGuideRules.FillEmpty(ctx.Save, panel.SelectedSong);
                AudioService.PlaySfx(SoundKeys.UiConfirm);
                ctx.Commit();
            }
            StageGuideGui.Text(c.x + bw + 16 * s, by, c.width - bw - 24 * s, seatHint, UiSkin.Dim, false, TextAnchor.MiddleLeft, 23);
        }

        private void DrawSeat(Rect card, int i, bool playing)
        {
            float s = VillageGui.S;
            var m = seats[i];
            if (m == null)
            {
                StageGui.EmptySlot(card);
                StageGuideGui.Text(card.x, card.y + 52 * s, card.width, pick, UiSkin.Text, false, TextAnchor.MiddleCenter);
                if (card.width >= WideSeat * s) StageGuideGui.Text(card.x, card.y + 67 * s, card.width, pickSub, UiSkin.Dim, false, TextAnchor.MiddleCenter);
                return;
            }
            var col = UiSkin.PartColors[seatPart[i]];
            bool lit = playing && player.SeatLit(i); // 미리 듣는 중에는 음을 낸 자리가 금빛으로 켜진다
            StageGui.Card(card, lit ? UiSkin.RoleGold : UiSkin.Selected, UiSkin.Darken(col, 0.2f));
            Hud.Fill(new Rect(card.x + s, card.y + s, card.width - 2 * s, 2 * s), col);
            bool twoLines = seatNames2[i] != null;
            StageGuideGui.Labi(new Rect(card.x + 3 * s, card.y + 5 * s, card.width - 6 * s, (twoLines ? 37 : 49) * s), m, true);
            StageGuideGui.Text(card.x, card.y + (twoLines ? 43 : 55) * s, card.width, seatNames[i], UiSkin.Text, true, TextAnchor.MiddleCenter);
            if (twoLines) StageGuideGui.Text(card.x, card.y + 56 * s, card.width, seatNames2[i], UiSkin.Text, true, TextAnchor.MiddleCenter);
            StageGuideGui.Text(card.x, card.y + 70 * s, card.width, card.width >= WideSeat * s ? seatWords[i] : seatParts[i], UiSkin.Deep(col), false, TextAnchor.MiddleCenter);
        }

        private void DrawSong(Rect c, bool playing)
        {
            float s = VillageGui.S;
            StageGuideGui.Step(c, "2", step2, false, members.Count > 0);
            var pic = new Rect(c.x + 8 * s, c.y + 11 * s, 64 * s, 42 * s);
            UiSkin.Fill(pic, UiSkin.RoleLock); // 그림을 읽어 오는 한두 프레임 동안의 바탕
            if (Event.current.type == EventType.Repaint) PictureCache.DrawCover(pic, PictureCache.Get(songPicture), Color.white);
            float tx = pic.xMax + 8 * s, right = c.xMax - 8 * s, bw = 108 * s;
            // 길이 단추는 분위기 글 오른쪽에 둔다. 노래 언어가 여럿인 곡은 그 줄을 언어가 다 쓰므로 이름 줄로 올라가고, NEW는 그림 위로 비킨다.
            bool lengthUp = shortLabel != null && versions.Count > 0;
            float lw = lengthUp ? 68 * s : bw, lengthW = shortLabel == null ? 0 : 2 * lw + 4 * s;
            if (lengthUp) bw = 94 * s;
            float tagW = newSongs != null && !lengthUp ? 66 * s : 0;
            if (newSongs != null)
            {
                // 새로 열린 곡이 있으면 "NEW 2"를 "곡 바꾸기" 바로 옆에 알린다(없으면 이 자리는 곡 이름이 쓴다).
                var tag = lengthUp ? new Rect(pic.x, pic.y, pic.width, 17 * s) : new Rect(right - bw - 4 * s - tagW, pic.y + s, tagW, 17 * s);
                UiSkin.Fill(tag, UiSkin.RoleGo);
                VillageGui.Label(tag, newSongs, VillageGui.BodySize, TextAnchor.MiddleCenter, false, Color.white);
            }
            StageGuideGui.Text(tx, pic.y, right - bw - tagW - (lengthUp ? lengthW + 4 * s : 0) - 8 * s - tx, songName, UiSkin.Text, true, TextAnchor.MiddleLeft, 20);
            if (StageGui.Button(new Rect(right - bw, pic.y - s, bw, 21 * s), changeSong, StageGui.Look.Normal)) panel.OpenSongPicker();
            float line = pic.y + 22 * s;
            if (shortLabel != null && DrawLength(lengthUp ? new Rect(right - bw - 4 * s - lengthW, pic.y - s, lengthW, 21 * s) : new Rect(right - lengthW, line, lengthW, 21 * s), playing)) return;
            if (versions.Count == 0) StageGuideGui.Text(tx, line, right - tx - (shortLabel != null ? lengthW + 4 * s : 0), songTags, UiSkin.Dim, false, TextAnchor.MiddleLeft, 20);
            else if (DrawVersions(new Rect(tx, line, right - tx, 20 * s), playing)) return; // 고르면 글을 다시 만드니 이번 그리기는 여기서 멈춘다
            if (picks.DrawAmountButtons(new Rect(c.x + 8 * s, c.y + 59 * s, c.width - 16 * s, 32 * s), ctx.Save, !playing)) ctx.Commit();
        }

        /// <summary>곡 길이: 짧게 · 전체. 바꿨으면 true(최고 기록 글을 다시 만드니 이번 그리기는 여기서 멈춘다).</summary>
        private bool DrawLength(Rect c, bool playing)
        {
            float gap = 4 * VillageGui.S, w = (c.width - gap) / 2;
            var save = ctx.Save;
            bool full = save.BandFullSongs;
            bool pickShort = StageGui.Button(new Rect(c.x, c.y, w, c.height), shortLabel, full ? StageGui.Look.Normal : StageGui.Look.Selected, !playing);
            bool pickFull = StageGui.Button(new Rect(c.x + w + gap, c.y, w, c.height), fullLabel, full ? StageGui.Look.Selected : StageGui.Look.Normal, !playing);
            if (!(full ? pickShort : pickFull)) return false;
            save.BandFullSongs = !full;
            AudioService.PlaySfx(SoundKeys.UiToggle);
            ctx.Commit();
            return true;
        }

        /// <summary>노래 언어(여러 언어로 부른 곡만). 안 열린 언어는 자물쇠.</summary>
        private bool DrawVersions(Rect c, bool playing)
        {
            float s = VillageGui.S, gap = 4 * s, w = (c.width - gap * (versions.Count - 1)) / versions.Count;
            var now = panel.SelectedSong;
            for (int i = 0; i < versions.Count; i++)
            {
                bool open = BandSongVersions.IsOpen(ctx.Save, versions[i]);
                var look = !open ? StageGui.Look.Locked : versions[i] == now ? StageGui.Look.Selected : StageGui.Look.Normal;
                if (!StageGui.Button(new Rect(c.x + i * (w + gap), c.y, w, c.height), versionLabels[i], look, !playing) || !BandSongVersions.Pick(ctx.Save, versions[i])) continue;
                AudioService.PlaySfx(SoundKeys.UiToggle);
                ctx.Commit();
                return true;
            }
            return false;
        }

        /// <summary>"더 고르기": 최근 곡, 키 수, 노트 속도, 도전. 처음 하는 사람이 몰라도 되는 것만 모았다.</summary>
        private void DrawMore(Rect c, bool playing)
        {
            float s = VillageGui.S;
            var save = ctx.Save;
            StageGui.Section(c, moreTitle, UiSkin.Accent);
            float x = c.x + 6 * s, w = c.width - 12 * s, y = c.y + 17 * s;
            const float boxH = StageNotePicks.KeysHeight, gap = 11;
            if (recents.Count > 0)
            {
                StageGui.Section(new Rect(x, y, w, boxH * s), recentTitle, UiSkin.Accent, "icon.flute");
                float rw = (w - 16 * s - 4 * s * (RecentShown - 1)) / RecentShown;
                for (int i = 0; i < recents.Count; i++)
                    if (StageGui.Button(new Rect(x + 8 * s + i * (rw + 4 * s), y + 10 * s, rw, 21 * s), recentLabels[i], i == pendingRecent ? StageGui.Look.Selected : StageGui.Look.Normal, !playing))
                    {
                        pendingRecent = i;
                        recentAsk = VillageText.Format("band.recent.ask", "이 곡으로 바꿀까요? {0}", recentLabels[i]);
                        AudioService.PlaySfx(SoundKeys.UiToggle);
                    }
                y += (boxH + gap) * s;
            }
            // 최근 곡을 눌러 둔 동안에는 바로 아래 칸(키 수)이 "바꿀까요?"가 된다. 칸 높이가 같아 창이 들썩이지 않는다.
            if (pendingRecent >= 0) { if (DrawRecentPick(new Rect(x, y, w, boxH * s), playing)) return; }
            else if (picks.DrawKeys(new Rect(x, y, w, boxH * s), save, !playing)) ctx.Commit();
            y += (boxH + gap) * s;

            StageGui.Section(new Rect(x, y, w, boxH * s), speedTitle, UiSkin.Lighten(UiSkin.DifficultyColors[1], 0.4f), "icon.hud.speed");
            int n = BandNoteSpeed.Steps.Length, speed = BandNoteSpeed.Clamp(save.BandNoteSpeed);
            float nw = (w - 16 * s - 4 * s * (n - 1)) / n;
            for (int i = 0; i < n; i++)
                if (StageGui.Button(new Rect(x + 8 * s + i * (nw + 4 * s), y + 10 * s, nw, 21 * s), speedLabels[i], BandNoteSpeed.Steps[i] == speed ? StageGui.Look.Selected : StageGui.Look.Normal, !playing))
                    panel.SetNoteSpeed(BandNoteSpeed.Steps[i]);
            y += (boxH + gap) * s;

            StageGui.Section(new Rect(x, y, w, 88 * s), modTitle, UiSkin.RolePlumText, "icon.hud.power");
            float mw = (w - 16 * s - 4 * s) / 2;
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                var m = BandModifiers.All[i];
                var b = new Rect(x + 8 * s + (i % 2) * (mw + 4 * s), y + 9 * s + (i / 2) * 31 * s, mw, 29 * s);
                if (!StageGui.Toggle(b, modLabels[i], modBonus[i], BandModifiers.Has(save.BandModifierPick, m), !playing)) continue;
                save.BandModifierPick = BandModifiers.Toggle(save.BandModifierPick, m);
                AudioService.PlaySfx(SoundKeys.UiToggle);
                ctx.Commit();
            }
            StageGuideGui.Text(x + 8 * s, y + 71 * s, w - 16 * s, modLine, save.BandModifierPick == 0 ? UiSkin.Dim : UiSkin.RolePlum, false, TextAnchor.MiddleCenter);
            if (StageGui.Button(new Rect(x, c.yMax - 28 * s, w, 23 * s), moreDone, StageGui.Look.Normal))
            {
                more = false;
                pendingRecent = -1;
                AudioService.PlaySfx(SoundKeys.UiToggle);
            }
        }

        /// <summary>눌러 둔 최근 곡으로 바꿀지 묻는 칸. 곡을 바꿨으면 true(글을 다시 만드니 이번 그리기는 여기서 멈춘다).</summary>
        private bool DrawRecentPick(Rect c, bool playing)
        {
            float s = VillageGui.S, bw = (c.width - 20 * s) / 2;
            StageGui.Section(c, recentAsk, UiSkin.Accent, "icon.flute");
            if (StageGui.Button(new Rect(c.x + 8 * s, c.y + 10 * s, bw, 21 * s), recentPick, StageGui.Look.Selected, !playing))
            {
                var id = recents[pendingRecent];
                pendingRecent = -1;
                panel.PickSong(id);
                return true;
            }
            if (StageGui.Button(new Rect(c.x + 12 * s + bw, c.y + 10 * s, bw, 21 * s), recentKeep, StageGui.Look.Normal))
            {
                pendingRecent = -1;
                AudioService.PlaySfx(SoundKeys.UiToggle);
            }
            return false;
        }

        /// <summary>오른쪽 공연 칸: 처음이면 치는 법, 해 봤으면 내 최고 기록 → 마치면 받는 것 → 공연 시작·미리 듣기.</summary>
        private void DrawConcert(Rect c, bool playing)
        {
            float s = VillageGui.S;
            StageGuideGui.Step(c, "3", step3, step == StageStep.Play, false);
            float x = c.x + 10 * s, w = c.width - 20 * s, y = c.y + 11 * s;
            if (firstTime)
            {
                StageGuideGui.Text(x, y, w, howTitle, UiSkin.Accent, true);
                DrawKeyCaps(x, y + 17 * s, w);
                VillageGui.Wrapped(new Rect(x, y + 42 * s, w, 32 * s), howText, UiSkin.Text);
                y += 78 * s;
            }
            else
            {
                StageGuideGui.Text(x, y, w, bestTitle, UiSkin.Accent, true);
                StageGuideGui.Text(x, y + 16 * s, w, best1, UiSkin.Text);
                if (best2 != null) StageGuideGui.Text(x, y + 31 * s, w, best2, UiSkin.Dim);
                y += (best2 != null ? 49 : 34) * s;
            }
            StageGui.Divider(c.x + 6 * s, y, c.width - 12 * s);
            y += 5 * s;
            StageGuideGui.Text(x, y, w, getTitle, UiSkin.Accent, true);
            y += 17 * s;
            if (members.Count == 0) VillageGui.Wrapped(new Rect(x, y, w, 32 * s), getNone, UiSkin.Dim);
            else
            {
                VillageGui.Icon(new Rect(x, y, 14 * s, 14 * s), VillageGui.CoinIcon, 1);
                StageGuideGui.Text(x + 18 * s, y, w - 18 * s, get1, UiSkin.Text);
                StageGuideGui.Text(x, y + 16 * s, w, get2, UiSkin.Text);
                y += 34 * s;
                if (bonus == null) { VillageGui.Wrapped(new Rect(x, y, w, 32 * s), noBonus, UiSkin.Dim); y += 34 * s; }
                else
                {
                    StageGui.Pill(x, y, bonus, UiSkin.Good);
                    y += 17 * s;
                    if (!firstTime)
                    {
                        float h = Mathf.Min(32 * s, Hud.TextHeight(bonusNames, Hud.Style(VillageGui.BodySize, TextAnchor.UpperLeft), w));
                        VillageGui.Wrapped(new Rect(x, y, w, h), bonusNames, UiSkin.Dim);
                        y += h + 2 * s;
                    }
                }
                if (modNow != null) StageGuideGui.Text(x, y, w, modNow, UiSkin.RolePlum);
            }

            BandStemVariants.PollPending();
            bool rendering = BandStemVariants.Rendering;
            float gy = c.yMax - 74 * s;
            if (playing)
            {
                var bar = new Rect(x, gy - 10 * s, w, 6 * s); // 미리 듣는 중: 진행 막대
                Hud.Fill(bar, VillageGui.CardLo);
                Hud.Fill(new Rect(bar.x, bar.y, bar.width * player.Progress, bar.height), UiSkin.RoleTeal);
            }
            else if (reason != null) StageGuideGui.Text(x, gy - 17 * s, w, reason, UiSkin.Warn);
            if (StageGui.Go(new Rect(x, gy, w, 38 * s), rendering ? preparing : start, canPlay && !playing && !rendering)) panel.StartConcert();
            if (StageGui.Outline(new Rect(x, gy + 46 * s, w, 20 * s), playing ? stopPreview : preview, UiSkin.RoleTeal, (canPlay && !rendering) || playing))
            {
                if (playing) player.Stop(); else panel.StartPreview();
            }
        }

        /// <summary>지금 고른 키 수만큼, 옵션에서 정한 키 글자로 키 판을 그린다.</summary>
        private void DrawKeyCaps(float x, float y, float w)
        {
            float s = VillageGui.S;
            float step = Mathf.Min(27 * s, Mathf.Floor(w / keyCount));
            for (int i = 0; i < keyCount; i++)
            {
                var key = new Rect(x + i * step, y, step - 3 * s, 21 * s);
                Hud.Fill(key, UiSkin.KeyShade);
                Hud.Fill(new Rect(key.x + s, key.y + s, key.width - 2 * s, key.height - 4 * s), UiSkin.KeyFace);
                VillageGui.Label(new Rect(key.x, key.y, key.width, key.height - 2 * s), keyCaps[i], VillageGui.BodySize, TextAnchor.MiddleCenter, true, UiSkin.KeyText);
            }
        }
    }
}
