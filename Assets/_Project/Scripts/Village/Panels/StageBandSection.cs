// 역할: 무대 창 공연 탭. 공연 테스트 창과 같은 그림판(BandPickBoard)에 진짜 저장 값을 채우고, 누른 칸의 일을 한다.
//       무대 창에만 있는 것: 가운데 안내 쪽지(왜 하는지, 합주 보너스, 라비 세우기), 미리 듣기, 마치면 받는 것.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 하나 들고 Refresh(값이 바뀔 때)와 Draw(OnGUI)를 부른다.
// 왜: 공연 테스트 창이 훨씬 보기 좋으니 그 창을 가져다 쓰라는 사용자 결정. 처음 보는 사람을 위한 까닭과 차례(1 곡 → 2 라비 → 3 공연)는 그대로 둔다.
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
        private const int NoteGap = 7, LineH = 15;

        private readonly StagePanel panel;
        private readonly VillageContext ctx;
        private readonly BandConcertPlayer player;
        private readonly BandPickBoard board = new BandPickBoard(BandModifiers.All.Length, true);
        private readonly SongLyricLine lyric = new SongLyricLine(TextAnchor.MiddleCenter);

        // Refresh에서만 다시 만드는 값(그리기에서는 읽기만 해서 매 프레임 할당이 없다)
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private readonly List<BandCombo> combos = new List<BandCombo>();
        private readonly List<BandSongId> recents = new List<BandSongId>();
        private readonly string[] keyCaps = new string[8], modTells = new string[BandModifiers.All.Length];
        private int keyCount;
        private StageStep step;
        private bool canFill, firstTime, canPlay;
        private string why, seatTitle, seatHint, fill, howText, bonusText, thirdLine;
        private Color thirdColor;
        private string start, preparing, preview, stopPreview;

        public StageBandSection(StagePanel panel, VillageContext ctx, BandConcertPlayer player)
        {
            this.panel = panel;
            this.ctx = ctx;
            this.player = player;
        }

        public void Open() { board.PendingRecent = -1; }

        /// <summary>글과 편성을 다시 만든다. 저장 값·언어가 바뀔 때만 StagePanel.Rebuild가 부른다.</summary>
        public void Refresh(BandSongId song, BandDifficulty difficulty, string concertReason)
        {
            var save = ctx.Save;
            BandRules.Members(save, members);
            BandRules.Combos(members, song, combos);
            step = StageGuideRules.CurrentStep(save, members.Count);
            firstTime = StageGuideRules.IsFirstTime(save);
            canFill = StageGuideRules.CanFill(save);
            canPlay = BandRules.CanPlay(save, song) == ConcertResult.Played;

            RefreshSong(save, song);
            RefreshOptions(save, song, difficulty);
            RefreshSeats(save);
            RefreshRewards(save, difficulty, concertReason);

            why = VillageText.Get("band.guide.why1", "라비가 무대에서 연주하면, 나는 그 소리를 박자에 맞춰 눌러요.") + "\n"
                + VillageText.Get("band.guide.why2", "공연을 마치면 마을 사람들이 멜을 주고, 무대에 선 라비가 자라요.");
            howText = VillageText.Get("band.guide.how_text", "노트가 누르는 선에 닿을 때\n그 줄의 키를 눌러요");
            start = VillageText.Get("band.start", "공연 시작");
            preparing = VillageText.Get("band.style.preparing", "소리 준비 중…");
            preview = VillageText.Get("band.preview", "미리 듣기");
            stopPreview = VillageText.Get("band.preview.stop", "듣기 멈추기");
        }

        private void RefreshSong(SaveData save, BandSongId song)
        {
            board.HeadSong = VillageText.Get("band.guide.step_song", "곡 고르기");
            board.NumberSong = "1";
            board.Song = song;
            board.RefreshLevels();
            board.SongName = StagePanel.SongName(song);
            board.SongTags = SongPickerScreen.TagsOf(song);
            board.SongPicture = SongPickerScreen.PictureOf(song);
            int news = NewSongRules.Count(save);
            board.NewTag = news > 0 ? VillageText.Format("band.new_songs", "NEW {0}", news) : null;
            board.ChangeLabel = VillageText.Get("band.change", "곡 바꾸기");
            board.HasShort = BandShortSongs.Has(song);
            board.Full = !save.BandShortPick;
            board.LengthNames[0] = StagePanel.LengthLabel(song, true);
            board.LengthNames[1] = StagePanel.LengthLabel(song, false);

            var pending = board.PendingRecent >= 0 && board.PendingRecent < recents.Count ? recents[board.PendingRecent] : (BandSongId?)null;
            recents.Clear();
            foreach (int r in save.BandRecents)
            {
                var id = (BandSongId)r;
                if (recents.Count == BandPickBoard.RecentShown) break;
                if (id == BandSongVersions.BaseOf(song) || System.Array.IndexOf(BandSongBook.Order, id) < 0 || !BandSongBook.IsUnlocked(save, id)) continue;
                board.RecentNames[recents.Count] = StagePanel.SongName(id);
                board.RecentPictures[recents.Count] = SongPickerScreen.PictureOf(id);
                recents.Add(id);
            }
            board.RecentCount = recents.Count;
            board.PendingRecent = pending.HasValue ? recents.IndexOf(pending.Value) : -1; // 목록이 바뀌어도 눌러 둔 그 곡을 가리키게
            board.RecentTitle = VillageText.Get("band.recent", "최근에 친 곡");
            board.RecentPick = VillageText.Get("band.recent.pick", "곡 선택하기");
        }

        private void RefreshOptions(SaveData save, BandSongId song, BandDifficulty difficulty)
        {
            board.HeadDifficulty = VillageText.Get("band.guide.step_play", "노트 양 고르고 공연");
            board.NumberDifficulty = "3";
            board.HeadKeys = VillageText.Get("band.guide.keys", "키 수");
            board.HeadSpeed = VillageText.Get("band.guide.speed", "노트 속도");
            board.HeadSwitches = VillageText.Get("band.guide.mods", "도전하면 멜을 더 받아요");
            board.Difficulty = (int)difficulty;
            for (int i = 0; i < board.DifficultyNames.Length; i++)
            {
                board.DifficultyNames[i] = StagePanel.DifficultyName((BandDifficulty)i);
                board.DifficultySubs[i] = StageNotePicks.ShortSubText(save, song, (BandDifficulty)i);
            }
            keyCount = BandChart.PickedKeys(save.BandKeyPick);
            board.KeyPick = System.Math.Max(0, System.Array.IndexOf(BandChart.KeyPicks, keyCount));
            string keys = VillageText.Get("band.keys", "키");
            for (int i = 0; i < board.KeyNames.Length; i++) board.KeyNames[i] = BandChart.KeyPicks[i] + keys;
            board.SpeedName = BandNoteSpeed.Clamp(save.BandNoteSpeed) + "%";
            for (int i = 0; i < BandModifiers.All.Length; i++)
            {
                var m = BandModifiers.All[i];
                board.SwitchNames[i] = StagePanel.ModifierName(m) + " +" + Percent(BandModifiers.Bonus(m)) + "%";
                board.SwitchOn[i] = BandModifiers.Has(save.BandModifierPick, m);
                modTells[i] = ModifierTells(m);
            }
            var columns = GestureCalmHud.ColumnsFor(keyCount);
            for (int i = 0; i < keyCaps.Length; i++) keyCaps[i] = i < columns.Length ? CalmHud.RhythmKeyLabel(columns[i]) : null;
        }

        private void RefreshSeats(SaveData save)
        {
            int level = save.LevelOf(BuildingId.Stage);
            board.SeatCount = BandRules.SeatCount(level);
            string pick = VillageText.Get("band.seat.pick", "라비 고르기");
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var m = i < board.SeatCount && save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                board.SeatSpecies[i] = m == null ? null : m.SpeciesId;
                board.SeatVariant[i] = m != null && m.IsVariant;
                board.SeatNames[i] = m == null ? pick : VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : "");
                board.SeatParts[i] = m == null ? null : WordOf(StageGuideGui.PartOf(m));
            }
            seatTitle = VillageText.Get("band.guide.step1", "라비 세우기");
            fill = VillageText.Get("band.guide.fill", "빈 자리 알아서 채우기");
            if (save.Ranch.Count == 0) seatHint = VillageText.Get("band.ranch.empty", "목장에 라비가 없어요");
            else if (members.Count == 0) seatHint = VillageText.Get("band.guide.fill_hint", "잘 모르겠으면 눌러 보세요");
            else if (members.Count == board.SeatCount && level < BuildingRules.MaxLevel) seatHint = VillageText.Format("band.guide.next_seat", "무대 {0}레벨이면 자리가 늘어요", level + 1);
            else seatHint = VillageText.Get("band.guide.seat_hint", "라비를 누르면 바꿀 수 있어요");
        }

        /// <summary>이름표 아랫줄: 자리가 셋 이하면 넓으니 쉬운 말("쿵짝, 박자를 잡아요")로, 넷·다섯이면 짧은 파트 이름으로 적는다.</summary>
        private string WordOf(BandPart part) { return board.SeatCount <= 3 ? StageGuideGui.Does(part) : StagePanel.PartName(part); }

        private void RefreshRewards(SaveData save, BandDifficulty difficulty, string concertReason)
        {
            board.RewardHead = VillageText.Get("band.guide.get", "마치면 받아요");
            for (int i = 0; i < board.Rewards.Length; i++) { board.Rewards[i] = null; board.RewardColors[i] = UiSkin.Text; }
            thirdLine = null;
            if (members.Count == 0)
            {
                // 라비가 없으면 받을 값도 없다. 두 줄로 적힌 안내를 한 줄씩 놓는다.
                var lines = VillageText.Get("band.guide.get_none", "라비를 한 마리만 세워도\n공연할 수 있어요").Split('\n');
                for (int i = 0; i < lines.Length && i < board.Rewards.Length; i++) { board.Rewards[i] = lines[i]; board.RewardColors[i] = UiSkin.Dim; }
            }
            else if (BandRules.PlayedToday(save))
            {
                board.Rewards[0] = VillageText.Get("band.reward.done1", "오늘 보상은 받았어요");
                board.Rewards[1] = VillageText.Get("band.reward.done2", "기록 도전은 계속 할 수 있어요");
            }
            else
            {
                board.Rewards[0] = VillageText.Format("band.guide.get_mel", "약 {0}멜 · 하루 한 번", BandRecords.ExpectedCoins(save, members, combos, difficulty, save.BandModifierPick));
                board.Rewards[1] = VillageText.Format("band.guide.get_exp", "무대에 선 라비 경험치 +{0}", BandRules.ConcertExp);
            }
            int mods = save.BandModifierPick;
            if (members.Count > 0 && concertReason != null) { thirdLine = concertReason; thirdColor = UiSkin.Warn; }
            else if (mods != 0)
            {
                thirdLine = VillageText.Format("band.mod.line", "보상 ×{0} · S 이상이면 금빛 기운 알 {1}%", BandModifiers.Multiplier(mods).ToString("0.00"), Percent(BandModifiers.GoldenEggChance(mods, BandRank.S)));
                thirdColor = UiSkin.RolePlum;
            }

            if (combos.Count == 0) { bonusText = VillageText.Get("band.guide.no_bonus", "어울리는 라비끼리 세우면\n합주 보너스를 더 받아요"); return; }
            bonusText = VillageText.Format("band.guide.bonus", "합주 보너스 · 멜 +{0}%", Percent(BandRules.TotalBonus(combos))) + "\n";
            for (int i = 0; i < combos.Count; i++) bonusText += (i == 0 ? "" : ", ") + StagePanel.ComboName(combos[i]);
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

        /// <summary>탭 줄 자리(다른 탭에서도 같은 자리에 그린다).</summary>
        public UiRect TabRow { get { return board.Layout.Tabs; } }

        // ---------- 누르기 ----------

        /// <summary>그림판에서 누른 칸의 일을 한다. 값이 바뀌면 저장하고, 글은 다음 그리기 때 StagePanel.Rebuild가 다시 만든다.</summary>
        private void Click(int row, Vector2 at)
        {
            var save = ctx.Save;
            if (row == board.RowStart)
            {
                if (canPlay && !BandStemVariants.Rendering) panel.StartConcert(); // 미리 듣는 중이면 StartConcert가 멈춘다
                else AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            bool playing = player != null && player.Playing;
            if (row == board.RowPreview)
            {
                if (playing) player.Stop();
                else if (canPlay && !BandStemVariants.Rendering) panel.StartPreview();
                else AudioService.PlaySfx(SoundKeys.UiError);
                return;
            }
            if (BandPickBoard.IsRecent(row))
            {
                board.PendingRecent = row - BandPickBoard.RowRecentFirst;
                AudioService.PlaySfx(SoundKeys.UiToggle);
                return;
            }
            // 여기부터는 듣던 소리와 달라지는 일이라 미리 듣기를 멈춘다(노트 양·키·속도·도전은 소리가 그대로다).
            bool changesSound = row == BandPickBoard.RowSong || row == BandPickBoard.RowChange || row == BandPickBoard.RowRecentPick || row == BandPickBoard.RowLength || BandPickBoard.IsSeat(row);
            if (playing && changesSound) player.Stop();
            if (row == BandPickBoard.RowSong || row == BandPickBoard.RowChange) { panel.OpenSongPicker(); return; }
            if (BandPickBoard.IsSeat(row)) { panel.OpenLabiPicker(row - BandPickBoard.RowSeatFirst); return; }
            if (row == BandPickBoard.RowRecentPick)
            {
                var id = recents[board.PendingRecent];
                board.PendingRecent = -1;
                panel.PickSong(id);
                return;
            }
            if (row == BandPickBoard.RowSpeed)
            {
                int n = BandNoteSpeed.Steps.Length, now = System.Array.IndexOf(BandNoteSpeed.Steps, BandNoteSpeed.Clamp(save.BandNoteSpeed));
                panel.SetNoteSpeed(BandNoteSpeed.Steps[BandPickBoard.Wrap(now + board.ArrowAt(row, at), n)]);
                return;
            }
            if (board.IsSwitch(row)) save.BandModifierPick = BandModifiers.Toggle(save.BandModifierPick, BandModifiers.All[row - BandPickBoard.RowSwitchFirst]);
            else
            {
                int chip = board.ChipAt(row, at);
                if (chip < 0) return;
                if (row == BandPickBoard.RowDifficulty) save.BandDifficultyPick = chip;
                else if (row == BandPickBoard.RowKeys) save.BandKeyPick = BandChart.KeyPicks[chip];
                else save.BandShortPick = chip != 1;
            }
            AudioService.PlaySfx(SoundKeys.UiToggle);
            ctx.Commit();
        }

        // ---------- 그리기 ----------

        /// <summary>화면 전체에 그린다(배경은 StagePanel이 먼저 깐다).</summary>
        public void Draw()
        {
            var e = Event.current;
            var mouse = MenuDraw.ToLogical(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                int row = board.RowAt(mouse);
                if (row >= 0)
                {
                    Click(row, mouse);
                    e.Use();
                    return;
                }
            }
            bool playing = player != null && player.Playing;
            BandStemVariants.PollPending();
            bool rendering = BandStemVariants.Rendering;
            for (int i = 0; i < BandRules.MaxSeats; i++) board.SeatLit[i] = playing && i < board.SeatCount && player.SeatLit(i); // 미리 듣는 중에는 음을 낸 라비 이름표가 금빛으로 켜진다
            board.PreviewLabel = playing ? stopPreview : preview;
            board.PreviewEnabled = playing || (canPlay && !rendering);
            board.PreviewProgress = playing ? player.Progress : -1f;
            board.StartLabel = rendering ? preparing : start;
            board.StartEnabled = canPlay && !rendering;
            board.StartNow = step == StageStep.Play;
            // 셋째 줄: 도전에 마우스를 올리면 그 도전이 무엇인지, 아니면 지금 켠 도전으로 받는 것
            int over = board.RowAt(mouse);
            bool tells = board.IsSwitch(over);
            board.Rewards[BandTestLayout.RewardLines - 1] = tells ? modTells[over - BandPickBoard.RowSwitchFirst] : thirdLine;
            board.RewardColors[BandTestLayout.RewardLines - 1] = tells ? UiSkin.RolePlum : thirdColor;
            board.Draw();
            DrawNotes(playing);
        }

        /// <summary>간판과 라비 사이의 쪽지들: 왜 하는지(미리 듣는 중이면 가사) → 치는 법이나 합주 보너스 → 라비 세우기.</summary>
        private void DrawNotes(bool playing)
        {
            var g = board.Layout.Guide;
            int y = g.Y;
            if (playing && player.Lyrics != null && BrambleSong.Settings.GameSettings.ShowLyrics)
            {
                var strip = new UiRect(g.X, y, g.W, Mathf.CeilToInt(SongLyricLine.TwoLineHeight) + 10);
                GladeGui.Paper(strip, false); // 가사 사이 쉬는 동안에도 칸은 비워 둔다(안내 글과 번갈아 바뀌면 어지럽다)
                lyric.Draw(MenuDraw.ToScreen(new UiRect(strip.X + 8, strip.Y + 5, strip.W - 16, strip.H - 10)), player.Lyrics, player.SongSeconds);
                y = strip.Bottom + NoteGap;
            }
            else y = GladeGui.WrappedNote(g.X, y, g.W, why, 0) + NoteGap;

            if (firstTime)
            {
                int capsW = Mathf.Min(keyCount * 25, g.W / 2), top = y;
                y = GladeGui.WrappedNote(g.X, y, g.W, howText, capsW + 6) + NoteGap;
                DrawKeyCaps(g.X + 10, top + (y - NoteGap - top - 21) / 2, capsW);
            }
            else y = GladeGui.WrappedNote(g.X, y, g.W, bonusText, 0) + NoteGap;

            // 2 라비 세우기: 바로 아래 풀밭의 라비들을 가리킨다. 지금 할 차례면 짙은 테를 두른다.
            var box = new UiRect(g.X, y, g.W, 2 * LineH + 14);
            if (step == StageStep.Seat) GladeGui.Focus(box);
            GladeGui.Paper(box, false);
            int buttonW = Mathf.Min(168, box.W * 45 / 100), textW = box.W - buttonW - 30;
            GladeGui.Head(box.X + 10, box.Y + 5, textW, seatTitle, "2");
            GladeGui.Fit(new UiRect(box.X + 10, box.Y + 6 + GladeGui.HeadH, textW, LineH), seatHint, UiSkin.Dim, TextAnchor.MiddleLeft);
            var button = new UiRect(box.Right - buttonW - 9, box.Y + 9, buttonW, box.H - 18);
            bool pressed = StageGui.Button(MenuDraw.ToScreen(button), "", !canFill ? StageGui.Look.Locked : step == StageStep.Seat ? StageGui.Look.Selected : StageGui.Look.Normal, canFill);
            GladeGui.Fit(new UiRect(button.X + 9, button.Y, button.W - 18, button.H), fill, canFill ? UiSkin.RoleGoldInk : UiSkin.RoleLockText);
            if (!pressed) return;
            if (playing) player.Stop(); // 편성이 바뀌면 듣던 소리와 달라진다
            StageGuideRules.FillEmpty(ctx.Save, panel.SelectedSong);
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            ctx.Commit();
        }

        /// <summary>지금 고른 키 수만큼, 옵션에서 정한 키 글자로 키 판을 그린다.</summary>
        private void DrawKeyCaps(int x, int y, int w)
        {
            int step = w / keyCount;
            for (int i = 0; i < keyCount; i++)
            {
                var key = new UiRect(x + i * step, y, step - 3, 21);
                MenuDraw.Fill(key, UiSkin.KeyShade);
                MenuDraw.Fill(new UiRect(key.X + 1, key.Y + 1, key.W - 2, key.H - 4), UiSkin.KeyFace);
                GladeGui.Fit(new UiRect(key.X, key.Y, key.W, key.H - 2), keyCaps[i], UiSkin.KeyText);
            }
        }
    }
}
