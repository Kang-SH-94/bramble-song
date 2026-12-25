// 역할: 공연 테스트(시험용). 타이틀 메뉴에서 열고, 곡·난이도·편성·도전·노트 속도를 골라 하모니 밴드 공연을 바로 쳐 본다.
//       저장·기록·보상은 건드리지 않는다(메모리 안의 시험용 저장만 쓴다). 끝나면 고르는 화면으로 돌아온다.
// 붙이는 곳: 없음 (TitleScreen이 띄운다). 에디터와 개발 빌드에서만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
// 공연 자체는 마을과 같은 BandConcert·BandConcertHud를 임시 오브젝트에 붙여 돌린다(같은 판정·악보·화면).
#if UNITY_EDITOR || DEBUG // DEVELOPMENT_BUILD는 Unity 6.7에서 폐기(UAC0009). DEBUG는 에디터·개발 빌드에서만 켜진다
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
        // 왼쪽 열: 곡(누르면 곡 고르기 창), 최근 곡 셋, 난이도, 키 수, 노트 속도, 자동 연주, 도전. 오른쪽 열: 편성, 자리 다섯. 맨 아래: 시작.
        // 왜 두 열 + 창인가: 곡 23개를 ←→로 하나씩 넘기면 원하는 곡을 찾기 힘들었다(사용자 지적).
        // 자리를 누르면 마을 무대와 같은 라비 고르기 창이 뜨고, 추천 편성은 "직접 고르기"로 바뀐다.
        // 자동 연주: 노트를 정확한 박에 대신 쳐 준다(곡이 어떻게 들려야 하는지 듣고 확인하는 용도).
        private const int RecentShown = 3;
        private const int RowSong = 0, RowRecentFirst = 1, RowDifficulty = RowRecentFirst + RecentShown, RowKeys = RowDifficulty + 1, RowSpeed = RowKeys + 1,
            RowAuto = RowSpeed + 1, RowModFirst = RowAuto + 1;
        private static readonly int RowLineup = RowModFirst + BandModifiers.All.Length;
        private static readonly int RowSeatFirst = RowLineup + 1;
        private static readonly int RowStart = RowSeatFirst + BandRules.MaxSeats;
        private static readonly int RowCount = RowStart + 1;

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
        private string comboLine;

        private const string FavoriteKey = "test.band.favorites", RecentKey = "test.band.recents";
        private readonly List<int> favorites = new List<int>(), recents = new List<int>();
        private readonly List<BandSongId> recentIds = new List<BandSongId>();
        private BandSongId song = BandSongId.Village;
        private SongPreview preview;
        private string songName, songTags, songPicture, changeSong, recentTitle;
        private int difficulty = (int)BandDifficulty.Normal, lineup, noteSpeed = BandNoteSpeed.Normal, mods;
        private int keyPick; // BandChart.KeyPicks 번호(0 = 난이도대로)
        private readonly string[] rowText = new string[RowCount];
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;
        private string title, help, keyNav, keyConfirm, keyBack, actNav, actPlay, actBack;

        private bool autoPlay;

        private GameObject host;
        private BandConcert concert;
        private VillageContext ctx;
        private bool playing;

        public override int ItemCount { get { return playing ? 0 : RowCount; } }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return rects[index];
        }

        public override bool Selectable(int index)
        {
            return index < RowRecentFirst || index >= RowRecentFirst + RecentShown || index - RowRecentFirst < recentIds.Count;
        }

        public override void OnOpen()
        {
            allSpecies.Clear();
            foreach (var spec in MonsterCatalog.All.Values) allSpecies.Add(spec.Id);
            allSpecies.Sort(string.CompareOrdinal);
            FillPreset();
            TestMarks.Load(FavoriteKey, favorites);
            TestMarks.Load(RecentKey, recents);
            ctx = new VillageContext { Root = GameRoot.Instance, Toast = s => { }, TestSave = new SaveData { Day = 5 } };
            host = new GameObject("BandTest");
            FillRanch(ctx.TestSave);
            preview = new SongPreview(host.AddComponent<BandConcertPlayer>());
            concert = host.AddComponent<BandConcert>();
            concert.Setup(ctx);
            concert.AllowedPause = PauseReason.Title | PauseReason.Menu; // 이 화면 자체가 타이틀 위 메뉴라 늘 일시정지 상태다
            concert.Closed = OnConcertClosed;
            host.AddComponent<BandConcertHud>().Setup(concert);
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
            title = Loc.Get("dev.bandtest.title");
            help = Loc.Get("dev.bandtest.help");
            keyNav = "↑↓ ←→";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("dev.bandtest.pick");
            actPlay = Loc.Get("dev.bandtest.choose");
            actBack = Loc.Get("action.cancel");
            changeSong = Loc.Get("band.change");
            recentTitle = Loc.Get("band.recent");
            RebuildSong();
            for (int i = 0; i < RowCount; i++) RowText(i);
            RebuildCombos();
        }

        private void RebuildSong()
        {
            songName = StagePanel.SongName(song);
            songTags = SongPickerScreen.TagsOf(song);
            songPicture = SongPickerScreen.PictureOf(song);
            recentIds.Clear();
            foreach (int r in recents)
            {
                var id = (BandSongId)r;
                if (recentIds.Count < RecentShown && id != BandSongVersions.BaseOf(song) && System.Array.IndexOf(BandSongBook.Order, id) >= 0) recentIds.Add(id);
            }
            for (int i = 0; i < RecentShown; i++) RowText(RowRecentFirst + i);
        }

        private void SetSong(BandSongId id)
        {
            if (BandSongVersions.LanguageOf(id).HasValue) BandSongVersions.Pick(ctx.TestSave, id);
            else id = BandSongVersions.Ensure(ctx.TestSave, id, Loc.Current);
            song = id;
            RebuildSong();
            RebuildCombos();
        }

        private void OpenSongPicker()
        {
            Root.Push(new SongPickerScreen(new SongPickerSetup
            {
                Save = ctx.TestSave, Favorites = favorites, Recents = recents, Current = song, Difficulty = (BandDifficulty)difficulty, Preview = preview,
                OwnsPausedAudio = false, Picked = SetSong, FavoritesChanged = () => TestMarks.Save(FavoriteKey, favorites),
            }));
        }

        private void OpenLabiPicker(int seat)
        {
            lineup = CustomLineup;
            RowText(RowLineup);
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
            if (previewCombos.Count == 0) sb.Append(Loc.Get("dev.bandtest.no_combo"));
            for (int i = 0; i < previewCombos.Count; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(StagePanel.ComboName(previewCombos[i]));
            }
            comboLine = sb.ToString();
        }

        // 고를 때(키를 누를 때)만 만드는 글이라 매 프레임 할당이 아니다.
        private void RowText(int i)
        {
            if (i == RowSong) rowText[i] = ""; // 곡 칸은 그림과 함께 따로 그린다(DrawSong)
            else if (i >= RowRecentFirst && i < RowRecentFirst + RecentShown)
                rowText[i] = i - RowRecentFirst < recentIds.Count ? StagePanel.SongName(recentIds[i - RowRecentFirst]) : "";
            else if (i == RowDifficulty)
                rowText[i] = Loc.Get("dev.bandtest.difficulty") + "   ◀ " + StagePanel.DifficultyName((BandDifficulty)difficulty) + " ▶";
            else if (i == RowKeys)
                rowText[i] = Loc.Get("dev.bandtest.keys") + "   ◀ "
                    + (BandChart.KeyPicks[keyPick] == 0 ? Loc.Get("band.keymode.auto") + " (" + BandChart.KeyCount((BandDifficulty)difficulty) + Loc.Get("band.keys") + ")"
                        : BandChart.KeyPicks[keyPick] + Loc.Get("band.keys")) + " ▶";
            else if (i == RowLineup)
                rowText[i] = Loc.Get("dev.bandtest.lineup") + "   ◀ " + (lineup == CustomLineup ? Loc.Get("dev.bandtest.custom") : LineupName(lineup)) + " ▶";
            else if (i >= RowSeatFirst && i < RowSeatFirst + BandRules.MaxSeats)
            {
                string sp = seatSpecies[i - RowSeatFirst];
                string who = sp == null ? Loc.Get("dev.bandtest.empty")
                    : HintText.MonsterName(sp) + " · " + StagePanel.PartName(BandRules.VoiceOf(MonsterCatalog.Get(sp)).Part);
                rowText[i] = Loc.Format("dev.bandtest.seat", i - RowSeatFirst + 1) + "   " + who;
            }
            else if (i == RowSpeed)
                rowText[i] = Loc.Get("dev.bandtest.speed") + "   ◀ " + noteSpeed + "% ▶";
            else if (i == RowAuto) rowText[i] = Loc.Get("dev.bandtest.auto") + "   " + Loc.Get(autoPlay ? "dev.bandtest.on" : "dev.bandtest.off");
            else if (i == RowStart) rowText[i] = Loc.Get("dev.bandtest.start");
            else
            {
                var m = BandModifiers.All[i - RowModFirst];
                rowText[i] = StagePanel.ModifierName(m) + "   " + Loc.Get(BandModifiers.Has(mods, m) ? "dev.bandtest.on" : "dev.bandtest.off");
            }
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

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == RowCount && w == rectsForW && h == rectsForH) return;
            rectsForW = w;
            rectsForH = h;
            // 왼쪽 열: 곡 칸(높이 60) + 최근 곡 한 줄 + 값 줄. 오른쪽 열: 편성 + 자리. 시작은 가운데 아래.
            rects = new UiRect[RowCount];
            var p = PanelRect(w, h);
            int colW = (p.W - 2 * Pad - 14) / 2, lx = p.X + Pad, rx = lx + colW + 14, top = p.Y + 78, step = MenuLayout.RowHeight + 4;
            rects[RowSong] = new UiRect(lx, top, colW, 60);
            int y = top + 82, rw = (colW - 4 * (RecentShown - 1)) / RecentShown;
            for (int i = 0; i < RecentShown; i++) rects[RowRecentFirst + i] = new UiRect(lx + i * (rw + 4), y, rw, MenuLayout.RowHeight);
            y += step + 2;
            for (int i = RowDifficulty; i < RowLineup; i++, y += step) rects[i] = new UiRect(lx, y, colW, MenuLayout.RowHeight);
            y = top;
            for (int i = RowLineup; i < RowStart; i++, y += step) rects[i] = new UiRect(rx, y, colW, MenuLayout.RowHeight);
            rects[RowStart] = new UiRect(rx + (colW - 220) / 2, p.Bottom - Pad - 38, 220, 38);
        }

        private const int Pad = 16;

        /// <summary>판 자리: 아래 키 안내 줄 위까지.</summary>
        private static UiRect PanelRect(int w, int h)
        {
            int pw = Mathf.Min(w - 20, 900), ph = Mathf.Min(440, MenuLayout.BottomBar(w, h).Y - 16);
            return new UiRect((w - pw) / 2, (MenuLayout.BottomBar(w, h).Y - ph) / 2, pw, ph);
        }

        protected override void Step(int index, int direction)
        {
            if (index == RowSong || (index >= RowRecentFirst && index < RowDifficulty) || (index >= RowSeatFirst && index < RowStart)) return; // 누르는 줄
            if (index == RowDifficulty)
            {
                difficulty = Wrap(difficulty + direction, BandChart.DifficultyCount);
                RowText(RowKeys); // "난이도대로 (6키)" 글도 바뀐다
            }
            else if (index == RowKeys) keyPick = Wrap(keyPick + direction, BandChart.KeyPicks.Length);
            else if (index == RowLineup)
            {
                lineup = Wrap(lineup + direction, Lineups.Length + 1); // 마지막 칸이 "직접 고르기"
                if (lineup != CustomLineup) FillPreset();
                for (int k = 0; k < BandRules.MaxSeats; k++) RowText(RowSeatFirst + k);
            }
            else if (index == RowSpeed) noteSpeed = BandNoteSpeed.Steps[Wrap(System.Array.IndexOf(BandNoteSpeed.Steps, noteSpeed) + direction, BandNoteSpeed.Steps.Length)];
            else if (index == RowAuto) autoPlay = !autoPlay;
            else if (index >= RowModFirst && index < RowLineup) mods = BandModifiers.Toggle(mods, BandModifiers.All[index - RowModFirst]);
            else { UiAudio.Play(UiSfx.Denied); return; }
            RowText(index);
            RebuildCombos();
            UiAudio.Play(UiSfx.Move);
        }

        private static int Wrap(int v, int n)
        {
            return (v % n + n) % n;
        }

        /// <summary>줄의 ◀·▶를 누르면 그 방향으로 바꾼다(예전엔 어디를 눌러도 다음으로 넘어갔다).</summary>
        protected override void OnMouseClick(int index, Vector2 logical)
        {
            if ( index < rowText.Length)
            {
                int dir = MenuDraw.ArrowClick(ItemRect(index), rowText[index], TextAnchor.MiddleCenter, logical.x);
                if (dir != 0) { Step(index, dir); return; }
            }
            base.OnMouseClick(index, logical);
        }

        protected override void Activate(int index)
        {
            if (index == RowSong) { UiAudio.Play(UiSfx.Confirm); OpenSongPicker(); return; }
            if (index >= RowRecentFirst && index < RowDifficulty) { UiAudio.Play(UiSfx.Change); SetSong(recentIds[index - RowRecentFirst]); return; }
            if (index >= RowSeatFirst && index < RowStart) { UiAudio.Play(UiSfx.Confirm); OpenLabiPicker(index - RowSeatFirst); return; }
            if (index != RowStart) { Step(index, 1); return; }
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
            var s = BandSongBook.Get(song);
            // 연습으로 돌린다: 곡 전체 구간, 반복 없음. 기록·보상은 남지 않는다.
            save.BandKeyPick = BandChart.KeyPicks[keyPick]; // 키 수는 난이도와 따로(BandConcert가 저장 값을 읽는다)
            save.BandNoteSpeed = noteSpeed;
            concert.AutoPlay = autoPlay;
            playing = concert.BeginPractice(song, (BandDifficulty)difficulty, mods, 1, BandPractice.BarCount(s), false);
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
            closedFrame = Time.frameCount; // 결과창을 닫은 Esc가 같은 프레임에 이 화면까지 닫지 않게
        }

        public override void Tick()
        {
            // 공연 중에는 BandConcert가 키(리듬·Esc·Enter)를 읽는다. 메뉴 이동은 쉰다.
            if (playing || closedFrame == Time.frameCount) return;
            base.Tick();
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            // 공연 중에는 아무것도 그리지 않는다: 공연 화면(BandConcertHud)이 그 아래 칸에서 그린다.
            if (playing) return;
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            TitleBackdrop.Draw(w, h);
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            EnsureRects();
            var p = PanelRect(w, h);
            MenuDraw.Panel(p);
            MenuDraw.Text(new UiRect(p.X, p.Y + 8, p.W, 26), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), UiSkin.Accent);
            MenuDraw.Text(new UiRect(p.X + Pad, p.Y + 34, p.W - 2 * Pad, 18), help, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Dim);
            DrawSong(rects[RowSong], Selected == RowSong);
            if (recentIds.Count > 0) MenuDraw.Text(new UiRect(rects[RowSong].X, rects[RowSong].Bottom + 3, 300, 18), recentTitle, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);
            for (int i = RowRecentFirst; i < RowStart; i++)
                if (Selectable(i)) MenuDraw.Item(rects[i], rowText[i], i == Selected, true, TextAnchor.MiddleCenter);
            // 지금 편성의 궁합: 자리 줄 바로 아래(길면 두 줄로)
            var last = rects[RowStart - 1];
            MenuDraw.Wrapped(new UiRect(last.X, last.Bottom + 6, last.W, 52), comboLine, UiSkin.Text);
            var go = rects[RowStart];
            if (Selected == RowStart) MenuDraw.Fill(new UiRect(go.X - 2, go.Y - 2, go.W + 4, go.H + 4), UiSkin.Accent);
            StageGui.Go(MenuDraw.ToScreen(go), rowText[RowStart], true);

            var bar = MenuLayout.BottomBar(w, h);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actPlay) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actPlay);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }

        /// <summary>고른 곡 칸: 그림 + 이름 + 분위기, 오른쪽에 "곡 바꾸기". 칸 어디를 눌러도 곡 고르기 창이 열린다.</summary>
        private void DrawSong(UiRect r, bool selected)
        {
            if (selected) MenuDraw.Fill(new UiRect(r.X - 2, r.Y - 2, r.W + 4, r.H + 4), UiSkin.Accent);
            StageGui.Card(MenuDraw.ToScreen(r), selected ? UiSkin.Selected : UiSkin.NoteFill, UiSkin.Line);
            SongPickerScreen.DrawPicture(new UiRect(r.X + 4, r.Y + 4, 76, 52), songPicture, false);
            var change = new UiRect(r.Right - 114, r.Y + 6, 108, 22);
            MenuDraw.Text(new UiRect(r.X + 88, r.Y + 6, change.X - r.X - 92, 22), songName, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Text);
            MenuDraw.Text(new UiRect(r.X + 88, r.Y + 34, r.W - 96, 18), songTags, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);
            StageGui.Button(MenuDraw.ToScreen(change), changeSong, StageGui.Look.Normal);
        }
    }
}
#endif
