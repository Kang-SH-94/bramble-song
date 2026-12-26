// 역할: 공연 테스트(시험용). 타이틀 메뉴에서 열고, 곡·난이도·편성·도전·노트 속도를 골라 하모니 밴드 공연을 바로 쳐 본다.
//       저장·기록·보상은 건드리지 않는다(메모리 안의 시험용 저장만 쓴다). 끝나면 고르는 화면으로 돌아온다.
// 붙이는 곳: 없음 (TitleScreen이 띄운다). 테스터 버전(TesterMode)에만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
// 공연 자체는 마을과 같은 BandConcert·BandConcertHud를 임시 오브젝트에 붙여 돌린다(같은 판정·악보·화면).
#if UNITY_EDITOR || LABI_TESTER
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class BandTestScreen : MenuScreen
    {
        // 왼쪽 액자: 곡(누르면 곡 고르기 창), 최근 곡 셋. 가운데 풀밭: 편성, 라비 다섯. 오른쪽 액자: 난이도, 키 수, 노트 속도, 자동 연주, 도전, 시작.
        // 그리기는 마을 무대 창과 같은 BandPickBoard가 맡고, 여기서는 값과 누른 뒤의 일만 다룬다.
        // 라비를 누르면 마을 무대와 같은 라비 고르기 창이 뜨고, 추천 편성은 "직접 고르기"로 바뀐다.
        // 자동 연주: 노트를 정확한 박에 대신 쳐 준다(곡이 어떻게 들려야 하는지 듣고 확인하는 용도).
        private const int RowSong = BandPickBoard.RowSong, RowLength = BandPickBoard.RowLength, RowChange = BandPickBoard.RowChange, RowRecentFirst = BandPickBoard.RowRecentFirst, RowRecentPick = BandPickBoard.RowRecentPick,
            RowLineup = BandPickBoard.RowLineup, RowSeatFirst = BandPickBoard.RowSeatFirst, RowDifficulty = BandPickBoard.RowDifficulty, RowKeys = BandPickBoard.RowKeys, RowSpeed = BandPickBoard.RowSpeed,
            RowOffset = BandPickBoard.RowOffset, RowOffsetZero = BandPickBoard.RowOffsetZero, RowOffsetTune = BandPickBoard.RowOffsetTune,
            RowAuto = BandPickBoard.RowSwitchFirst, RowModFirst = RowAuto + 1;
        private readonly BandPickBoard board = new BandPickBoard(1 + BandModifiers.All.Length, false);

        // 편성 미리 만든 것: 파트 목록(같은 파트가 여럿이면 다른 종을 차례로 세운다).
        private static readonly BandPart[][] Lineups =
        {
            new[] { BandPart.Rhythm, BandPart.Melody },
            new[] { BandPart.Rhythm, BandPart.Bass, BandPart.Melody },
            new[] { BandPart.Rhythm, BandPart.Bass, BandPart.Harmony, BandPart.Melody, BandPart.Sparkle },
            new[] { BandPart.Rhythm, BandPart.Rhythm, BandPart.Rhythm, BandPart.Melody },
            new[] { BandPart.Melody, BandPart.Melody, BandPart.Bass },
            new[] { BandPart.Harmony, BandPart.Sparkle, BandPart.Melody },
        };

        private static int CustomLineup { get { return Lineups.Length; } }
        private readonly string[] seatSpecies = new string[BandRules.MaxSeats];
        private readonly List<string> allSpecies = new List<string>();
        private readonly List<MonsterInstance> previewMembers = new List<MonsterInstance>();
        private readonly List<BandCombo> previewCombos = new List<BandCombo>();

        private const string FavoriteKey = "test.band.favorites", RecentKey = "test.band.recents", HeartsGivenKey = "test.band.hearts_given", PicksKey = "test.band.picks";
        private readonly List<int> favorites = new List<int>(), recents = new List<int>();
        private readonly List<BandSongId> recentIds = new List<BandSongId>();
        private BandSongId song = BandSongId.Village;
        private SongPreview preview;
        private int difficulty = (int)BandDifficulty.Normal, lineup, noteSpeed = BandNoteSpeed.Normal, mods;
        private int keyPick; // BandChart.KeyPicks 번호(처음은 4키). 난이도와 따로다
        private float openedAt;
        private string title, keyNav, keyConfirm, keyBack, actNav, actPlay, actBack;

        private bool autoPlay;
        private bool fullSongs; // 곡 길이: 전체가 처음

        private GameObject host;
        private BandConcert concert;
        private VillageContext ctx;
        private bool playing;

        public override int ItemCount { get { return playing ? 0 : board.RowCount; } }

        public override UiRect ItemRect(int index) { return board.Rect(index); }

        public override bool Selectable(int index) { return board.Selectable(index); }

        public override void OnOpen()
        {
            allSpecies.Clear();
            foreach (var spec in MonsterCatalog.All.Values) allSpecies.Add(spec.Id);
            allSpecies.Sort(string.CompareOrdinal);
            FillPreset();
            TestMarks.Load(FavoriteKey, favorites);
            var given = new List<int>();
            TestMarks.Load(HeartsGivenKey, given);
            if (StarterHearts.Give(favorites, given)) // 새 노래는 처음부터 하트
            {
                TestMarks.Save(FavoriteKey, favorites);
                TestMarks.Save(HeartsGivenKey, given);
            }
            TestMarks.Load(RecentKey, recents);
            openedAt = Time.unscaledTime;
            ctx = new VillageContext { Root = GameRoot.Instance, Toast = s => { }, TestSave = new SaveData { Day = 5 } };
            host = new GameObject("BandTest");
            FillRanch(ctx.TestSave);
            preview = new SongPreview(host.AddComponent<BandConcertPlayer>());
            concert = host.AddComponent<BandConcert>();
            concert.Setup(ctx);
            concert.AllowedPause = PauseReason.Title | PauseReason.Menu; // 이 화면 자체가 타이틀 위 메뉴라 늘 일시정지 상태다
            concert.Closed = OnConcertClosed;
            host.AddComponent<BandConcertHud>().Setup(concert);
            var saved = new List<int>();
            TestMarks.Load(PicksKey, saved);
            var last = BandTestPicks.Read(saved); // 지난번에 고른 그대로(나갔다 올 때마다 노트 속도를 다시 맞추던 지적)
            noteSpeed = last.NoteSpeed;
            difficulty = last.Difficulty;
            keyPick = last.KeyPick;
            fullSongs = last.FullSongs;
            SetSong(last.Song);
            // 일시정지(타이틀이 깔려 있음) 중에도 공연 소리와 리듬 키가 돌게 한다. 닫을 때 되돌린다.
            AudioService.SetCalmPlaysWhilePaused(true);
            SetRhythmKeys(true);
            base.OnOpen();
        }

        public override void OnClose()
        {
            if (preview != null) preview.Stop();
            if (host != null) Object.Destroy(host); // BandConcert.OnDestroy가 남은 음을 멈춘다
            host = null;
            concert = null;
            playing = false;
            AudioService.EndCalmFocus(); // 남은 집중 상태를 풀어 타이틀 배경음악을 되돌린다(작업 규칙 2번)
            AudioService.SetCalmPlaysWhilePaused(false);
            SetRhythmKeys(false);
            PictureCache.ReleaseAll();
        }

        private static void SetRhythmKeys(bool on)
        {
            // 일시정지 중에는 놀이 조작(Gameplay)이 통째로 꺼져 있다. 리듬 키 8개만 따로 켠다.
            var keys = GameInput.Rhythm;
            if (keys == null) return;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                if (on) keys[i].Enable();
                else if (PauseService.IsPaused) keys[i].Disable();
            }
        }

        public override void Refresh()
        {
            title = Loc.Get("dev.bandtest.menu");
            keyNav = "↑↓ ←→";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("dev.bandtest.pick");
            actPlay = Loc.Get("dev.bandtest.choose");
            actBack = Loc.Get("action.cancel");
            board.ChangeLabel = Loc.Get("band.change");
            board.RecentTitle = Loc.Get("band.recent");
            board.RecentPick = Loc.Get("band.recent.pick");
            RebuildSong();
            board.RefreshLevels();
            board.HeadSong = Loc.Get("dev.bandtest.song");
            board.HeadDifficulty = Loc.Get("find.difficulty");
            board.HeadKeys = Loc.Get("dev.bandtest.keys");
            board.HeadSpeed = Loc.Get("dev.bandtest.speed");
            board.HeadSwitches = Loc.Get("dev.bandtest.helpers");
            board.StartLabel = Loc.Get("dev.bandtest.start");
            for (int i = 0; i < board.DifficultyNames.Length; i++) board.DifficultyNames[i] = StagePanel.DifficultyName((BandDifficulty)i);
            for (int i = 0; i < board.KeyNames.Length; i++) board.KeyNames[i] = BandChart.KeyPicks[i] + Loc.Get("band.keys");
            board.SwitchNames[0] = Loc.Get("dev.bandtest.auto");
            for (int i = 0; i < BandModifiers.All.Length; i++) board.SwitchNames[i + 1] = StagePanel.ModifierName(BandModifiers.All[i]);
            board.SpeedName = noteSpeed + "%";
            board.HeadOffset = Loc.Get("options.audio_offset");
            board.OffsetZeroLabel = Loc.Get("options.audio_offset.zero");
            board.OffsetTuneLabel = Loc.Get("options.audio_offset.test");
            board.OffsetName = AudioOffsetPick.ValueText(); // 값을 바꾸거나 박자 맞춰 보기를 다녀오면 Refresh가 다시 불린다
            board.OffsetIsZero = AudioOffsetPick.IsZero;
            RebuildLineup();
        }

        private void RebuildSong()
        {
            board.Song = song;
            board.SongName = StagePanel.SongName(song);
            board.SongTags = SongPickerScreen.TagsOf(song);
            board.SongPicture = SongPickerScreen.PictureOf(song);
            board.HasShort = BandShortSongs.Has(song);
            board.LengthNames[0] = StagePanel.LengthLabel(song, true);
            board.LengthNames[1] = StagePanel.LengthLabel(song, false);
            recentIds.Clear();
            board.PendingRecent = -1; // 목록이 바뀌면 눌러 둔 칸이 다른 곡을 가리킨다
            foreach (int r in recents)
            {
                var id = (BandSongId)r;
                if (recentIds.Count < BandPickBoard.RecentShown && id != BandSongVersions.BaseOf(song) && System.Array.IndexOf(BandSongBook.Order, id) >= 0) recentIds.Add(id);
            }
            board.RecentCount = recentIds.Count;
            for (int i = 0; i < recentIds.Count; i++)
            {
                board.RecentNames[i] = StagePanel.SongName(recentIds[i]);
                board.RecentPictures[i] = SongPickerScreen.PictureOf(recentIds[i]);
            }
        }

        /// <summary>고른 값을 바꿀 때마다 적는다. 닫을 때만 적으면 게임을 바로 껐을 때 잊는다.</summary>
        private void SavePicks()
        {
            var values = new List<int>();
            new BandTestPicks { NoteSpeed = noteSpeed, Difficulty = difficulty, KeyPick = keyPick, Song = song, FullSongs = fullSongs }.Write(values);
            TestMarks.Save(PicksKey, values);
        }

        private void SetSong(BandSongId id)
        {
            if (BandSongVersions.LanguageOf(id).HasValue) BandSongVersions.Pick(ctx.TestSave, id);
            else id = BandSongVersions.Ensure(ctx.TestSave, id, Loc.Current);
            song = id;
            SavePicks();
            RebuildSong();
            RebuildCombos();
        }

        private void OpenSongPicker()
        {
            Root.Push(new SongPickerScreen(new SongPickerSetup
            {
                Save = ctx.TestSave, Favorites = favorites, Recents = recents, Current = song, Difficulty = (BandDifficulty)difficulty, Preview = preview,
                OwnsPausedAudio = false, Keys = BandChart.KeyPicks[keyPick], FullSongs = fullSongs, Picked = SetSong, FavoritesChanged = () => TestMarks.Save(FavoriteKey, favorites), DifficultyPicked = d => { difficulty = (int)d; SavePicks(); },
            }));
        }

        private void OpenLabiPicker(int seat)
        {
            lineup = CustomLineup;
            var save = ctx.TestSave;
            SeatsToSave(save);
            Root.Push(new LabiPickerScreen(save, song, seat, () =>
            {
                for (int i = 0; i < seatSpecies.Length; i++)
                {
                    var m = save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                    seatSpecies[i] = m != null ? m.SpeciesId : null;
                }
            })); // 창을 닫으면 UiRoot가 Refresh를 불러 줄 글을 다시 만든다
        }

        /// <summary>추천 편성을 자리 다섯에 채운다(파트마다 그 파트를 맡는 종을 이름 순으로, 같은 종은 한 번만).</summary>
        private void FillPreset()
        {
            for (int i = 0; i < seatSpecies.Length; i++) seatSpecies[i] = null;
            var parts = Lineups[lineup];
            var used = new HashSet<string>();
            int seat = 0;
            foreach (var part in parts)
            {
                foreach (var id in allSpecies)
                {
                    if (used.Contains(id) || BandRules.VoiceOf(MonsterCatalog.Get(id)).Part != part) continue;
                    used.Add(id);
                    seatSpecies[seat++] = id;
                    break;
                }
            }
        }

        /// <summary>지금 자리로 이룬 궁합 한 줄(마을 무대 창과 같은 계산).</summary>
        private void RebuildCombos()
        {
            previewMembers.Clear();
            for (int i = 0; i < seatSpecies.Length; i++)
                if (seatSpecies[i] != null) previewMembers.Add(new MonsterInstance { Id = i + 1, SpeciesId = seatSpecies[i] });
            BandRules.Combos(previewMembers, song, previewCombos);
            var sb = new System.Text.StringBuilder(Loc.Get("dev.bandtest.combos"));
            sb.Append(": ");
            if (previewCombos.Count == 0) sb.Append(Loc.Get("find.no_combo"));
            for (int i = 0; i < previewCombos.Count; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(StagePanel.ComboName(previewCombos[i]));
            }
            board.ComboLine = sb.ToString();
        }

        /// <summary>편성 이름, 자리마다 라비 이름과 파트, 궁합. 고를 때만 만드는 글이라 매 프레임 할당이 아니다.</summary>
        private void RebuildLineup()
        {
            board.LineupName = lineup == CustomLineup ? Loc.Get("dev.bandtest.custom") : LineupName(lineup);
            for (int i = 0; i < seatSpecies.Length; i++)
            {
                string sp = seatSpecies[i];
                board.SeatNames[i] = sp == null ? Loc.Get("dev.bandtest.empty") : HintText.MonsterName(sp);
                board.SeatParts[i] = sp == null ? null : StagePanel.PartName(BandRules.VoiceOf(MonsterCatalog.Get(sp)).Part);
            }
            RebuildCombos();
        }

        private static string LineupName(int index)
        {
            var parts = Lineups[index];
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) sb.Append(" + ");
                sb.Append(StagePanel.PartName(parts[i]));
            }
            return sb.ToString();
        }

        protected override void Step(int index, int direction)
        {
            if (BandPickBoard.IsRecent(index) || BandPickBoard.IsSeat(index))
            {
                // 옆으로 나란히 놓인 그림들: 좌우 키로도 옆 칸에 간다.
                int first = BandPickBoard.IsSeat(index) ? RowSeatFirst : RowRecentFirst, count = BandPickBoard.IsSeat(index) ? BandRules.MaxSeats : recentIds.Count;
                Cursor.Set(first + BandPickBoard.Wrap(index - first + direction, count));
                UiAudio.Play(UiSfx.Move);
                return;
            }
            if (index == RowOffset) { UiAudio.Play(AudioOffsetPick.Step(direction) ? UiSfx.Move : UiSfx.Denied); return; } // 옵션과 같은 저장 값
            if (index == RowDifficulty) difficulty = BandPickBoard.Wrap(difficulty + direction, BandChart.DifficultyCount);
            else if (index == RowLength) fullSongs = !fullSongs;
            else if (index == RowKeys) keyPick = BandPickBoard.Wrap(keyPick + direction, BandChart.KeyPicks.Length);
            else if (index == RowLineup)
            {
                var labels = new string[Lineups.Length + 1]; // 마지막 줄이 "직접 고르기"
                for (int i = 0; i < Lineups.Length; i++) labels[i] = LineupName(i);
                labels[CustomLineup] = Loc.Get("dev.bandtest.custom");
                UiAudio.Play(UiSfx.Open);
                Root.Push(new ChoiceListScreen(new ChoiceListSetup { Title = Loc.Get("dev.bandtest.lineup"), Labels = labels, Current = lineup, Apply = PickLineup }));
                return;
            }
            else if (index == RowSpeed)
            {
                UiAudio.Play(UiSfx.Open);
                Root.Push(ChoiceListScreen.ForNoteSpeed(noteSpeed, PickNoteSpeed));
                return;
            }
            else if (index == RowAuto) autoPlay = !autoPlay;
            else if (index >= RowModFirst && index < board.RowStart) mods = BandModifiers.Toggle(mods, BandModifiers.All[index - RowModFirst]);
            else return; // 곡·곡 선택하기·시작은 누르는 칸이다
            SavePicks();
            UiAudio.Play(UiSfx.Move);
        }

        private void PickLineup(int index)
        {
            lineup = index;
            if (lineup != CustomLineup) FillPreset();
            RebuildLineup();
            UiAudio.Play(UiSfx.Change);
        }

        private void PickNoteSpeed(int percent)
        {
            noteSpeed = percent;
            board.SpeedName = noteSpeed + "%";
            SavePicks();
            UiAudio.Play(UiSfx.Change);
        }

        /// <summary>난이도·키 수는 누른 단추로 바로, 편성·노트 속도는 목록 창, ◀ ▶ 줄은 누른 화살표 쪽으로 바꾼다.</summary>
        protected override void OnMouseClick(int index, Vector2 logical)
        {
            if (index == RowDifficulty || index == RowKeys || index == RowLength)
            {
                int hit = board.ChipAt(index, logical);
                if (hit < 0) return;
                if (index == RowDifficulty) difficulty = hit; else if (index == RowKeys) keyPick = hit; else fullSongs = hit == 1;
                SavePicks();
                UiAudio.Play(UiSfx.Move);
                return;
            }
            if (index == RowSpeed || index == RowLineup || index == RowOffset) { Step(index, board.ArrowAt(index, logical)); return; }
            base.OnMouseClick(index, logical);
        }

        protected override void Activate(int index)
        {
            if (index == RowSong || index == RowChange) { UiAudio.Play(UiSfx.Confirm); OpenSongPicker(); return; }
            if (BandPickBoard.IsRecent(index))
            {
                board.PendingRecent = index - RowRecentFirst;
                Cursor.Set(RowRecentPick); // 키보드는 Enter를 한 번 더 누르면 정해진다
                UiAudio.Play(UiSfx.Move);
                return;
            }
            if (index == RowRecentPick)
            {
                if (board.PendingRecent < 0) return;
                UiAudio.Play(UiSfx.Change);
                Cursor.Set(RowSong); // 이 단추는 곧 사라진다
                SetSong(recentIds[board.PendingRecent]);
                return;
            }
            if (BandPickBoard.IsSeat(index)) { UiAudio.Play(UiSfx.Confirm); OpenLabiPicker(index - RowSeatFirst); return; }
            if (index == RowOffsetZero)
            {
                Cursor.Set(RowOffset); // 0이 되면 이 단추는 못 누른다
                if (AudioOffsetPick.Zero()) UiAudio.Play(UiSfx.Change);
                return;
            }
            if (index == RowOffsetTune) { preview.Stop(); UiAudio.Play(UiSfx.Confirm); Root.Push(new CalibrationScreen()); return; }
            if (index != board.RowStart) { Step(index, 1); return; }
            UiAudio.Play(UiSfx.Confirm);
            StartConcert();
        }

        private void StartConcert()
        {
            // 처음 공연 전에는 박자 맞춰 보기를 한 번 띄운다(다른 리듬 게임의 첫 실행 싱크 맞추기). 닫으면 다시 안 띄운다.
            if (!BrambleSong.Settings.GameSettings.Data.CalibrationDone) { Root.Push(new CalibrationScreen()); return; }
            AudioService.SetCalmPlaysWhilePaused(true); // 박자 맞춰 보기를 다녀오면 소리 시계 잡아 둔 것이 풀려 있다
            var save = ctx.TestSave;
            SeatsToSave(save);
            BandRules.Members(save, previewMembers);
            if (previewMembers.Count == 0) { UiAudio.Play(UiSfx.Denied); return; } // 자리가 모두 비었다
            save.BandKeyPick = BandChart.KeyPicks[keyPick]; // 키 수는 난이도와 따로(BandConcert가 저장 값을 읽는다)
            save.BandNoteSpeed = noteSpeed;
            concert.AutoPlay = autoPlay;
            playing = concert.BeginTrial(song, (BandDifficulty)difficulty, mods, !fullSongs); // 연습으로 돌린다: 기록·보상은 남지 않는다
            if (!playing) { UiAudio.Play(UiSfx.Denied); return; }
            SongFinderRules.AddRecent(recents, song);
            TestMarks.Save(RecentKey, recents);
        }

        /// <summary>시험용 저장: 다 지은 무대, 모든 종이 한 마리씩 있는 목장, 모든 곡 열림(잠긴 곡도 쳐 볼 수 있어야 한다).</summary>
        private void FillRanch(SaveData save)
        {
            save.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            for (int i = 0; i < allSpecies.Count; i++) save.Ranch.Add(new MonsterInstance { Id = i + 1, SpeciesId = allSpecies[i], Hp = 8, Attack = 1, Speed = 4 });
            foreach (var id in BandSongBook.Order)
            {
                var s = BandSongBook.Get(id);
                if (s.NeedsSong.HasValue && !save.KnownSongs.Contains((int)s.NeedsSong.Value)) save.KnownSongs.Add((int)s.NeedsSong.Value);
            }
            BandSongUnlocks.OpenAllForTest(save);
            RhythmFrameRules.OpenAllForTest(save);
            RhythmBurstRules.OpenAllForTest(save);
            BandRules.Normalize(save);
        }

        private void SeatsToSave(SaveData save)
        {
            BandRules.Normalize(save);
            for (int i = 0; i < seatSpecies.Length; i++) save.BandSeats[i] = seatSpecies[i] == null ? 0 : allSpecies.IndexOf(seatSpecies[i]) + 1;
        }

        private int closedFrame = -1;

        private void OnConcertClosed()
        {
            playing = false;
            if (noteSpeed != concert.NoteSpeed) { noteSpeed = concert.NoteSpeed; board.SpeedName = noteSpeed + "%"; SavePicks(); } // 멈춤 메뉴에서 바꾼 속도
            closedFrame = Time.frameCount; // 결과창을 닫은 Esc가 같은 프레임에 이 화면까지 닫지 않게
        }

        public override void Tick()
        {
            // 공연 중에는 BandConcert가 키(리듬·Esc·Enter)를 읽는다. 메뉴 이동은 쉰다.
            if (playing || closedFrame == Time.frameCount) return;
            AudioOffsetPick.TickMouseHold();
            base.Tick();
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            // 공연 중에는 아무것도 그리지 않는다: 공연 화면(BandConcertHud)이 그 아래 칸에서 그린다.
            if (playing) return;
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            GladeGui.BackAlone(1f);
            TitleGlade.DrawBits(Time.unscaledTime - openedAt);
            FillBoard();
            board.Draw();
            GladeGui.Sign(w / 2, 14, title);

            var bar = MenuLayout.BottomBar(w, h);
            int x = (w - GladeGui.KeyWidth(keyNav, actNav) - GladeGui.KeyWidth(keyConfirm, actPlay) - GladeGui.KeyWidth(keyBack, actBack)) / 2;
            x = GladeGui.Key(x, bar.Y, keyNav, actNav);
            x = GladeGui.Key(x, bar.Y, keyConfirm, actPlay);
            GladeGui.Key(x, bar.Y, keyBack, actBack);
        }

        /// <summary>자주 바뀌는 값(고른 번호, 켠 도전)을 그림판에 옮긴다. 글은 바뀔 때만 따로 만든다.</summary>
        private void FillBoard()
        {
            board.Selected = Selected;
            board.Difficulty = difficulty;
            board.KeyPick = keyPick;
            board.Full = fullSongs;
            for (int i = 0; i < board.SwitchOn.Length; i++) board.SwitchOn[i] = i == 0 ? autoPlay : BandModifiers.Has(mods, BandModifiers.All[i - 1]);
            for (int i = 0; i < seatSpecies.Length; i++) board.SeatSpecies[i] = seatSpecies[i];
        }
    }
}
#endif
