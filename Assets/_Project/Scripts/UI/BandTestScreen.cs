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
        // 줄: 곡, 난이도, 편성, 자리 5개, 노트 속도, 자동 연주, 도전 4개, 시작
        // 편성은 추천 6가지 + "직접 고르기". 직접 고르기면 자리 줄을 눌러(Enter·클릭) 라비 고르기 창을 연다(31종을 ←→로 하나씩 넘기면 오래 걸려서).
        // 자동 연주: 노트를 정확한 박에 대신 쳐 준다(곡이 어떻게 들려야 하는지 듣고 확인하는 용도).
        private const int RowSong = 0, RowDifficulty = 1, RowKeys = 2, RowLineup = 3, RowSeatFirst = 4;
        private static readonly int RowSpeed = RowSeatFirst + BandRules.MaxSeats;
        private static readonly int RowAuto = RowSpeed + 1;
        private static readonly int RowModFirst = RowAuto + 1;
        private static readonly int RowStart = RowModFirst + BandModifiers.All.Length;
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

        // 고를 곡: 언어 버전이 있는 곡은 버전마다 한 줄(무대 창과 달리 바로 비교해 쳐 볼 수 있게).
        private static BandSongId[] BuildSongs()
        {
            var list = new List<BandSongId>();
            foreach (var id in BandSongBook.Order)
            {
                int before = list.Count;
                foreach (var v in BandSongVersions.Ready) if (v.Base == id) list.Add(v.Id);
                if (list.Count == before) list.Add(id);
            }
            return list.ToArray();
        }

        private readonly BandSongId[] songs = BuildSongs();
        private int song, difficulty = (int)BandDifficulty.Normal, lineup, noteSpeed = BandNoteSpeed.Normal, mods;
        private int keyPick; // BandChart.KeyPicks 번호(0 = 난이도대로)
        private readonly string[] rowText = new string[RowCount];
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;
        private string title, help, keyNav, keyConfirm, keyBack, actNav, actPlay, actBack;

        private bool autoPlay;

        // ---- 라비 고르기 창: 세로 PickRows줄 × 가로 칸. 칸 순서는 위→아래, 다음 열(←→는 열을 옮긴다). 0번 칸은 "비우기" ----
        private const int PickRows = 8, PickCellW = 200, PickCellH = 22, PickTop = 84;
        private int pickingSeat = -1; // 고르는 중인 자리(없으면 -1)
        private int listCursor;       // 고르기 창을 닫으면 돌아갈 목록 칸
        private string[] pickText = new string[0];
        private string pickTitle;
        private UiRect[] pickRects = new UiRect[0];
        private int pickRectsW, pickRectsH;
        private bool Picking { get { return pickingSeat >= 0; } }

        private GameObject host;
        private BandConcert concert;
        private VillageContext ctx;
        private bool playing;

        public override int ItemCount { get { return playing ? 0 : Picking ? allSpecies.Count + 1 : RowCount; } }

        public override UiRect ItemRect(int index)
        {
            if (Picking)
            {
                EnsurePickRects();
                return pickRects[index];
            }
            EnsureRects();
            return rects[index];
        }

        public override bool Selectable(int index)
        {
            if (Picking) return true;
            // 추천 편성일 때 자리 줄은 보여 주기만 한다(바꾸려면 편성을 "직접 고르기"로).
            if (index >= RowSeatFirst && index < RowSeatFirst + BandRules.MaxSeats) return lineup == CustomLineup;
            return true;
        }

        public override void OnOpen()
        {
            allSpecies.Clear();
            foreach (var spec in MonsterCatalog.All.Values) allSpecies.Add(spec.Id);
            allSpecies.Sort(string.CompareOrdinal);
            FillPreset();
            ctx = new VillageContext { Root = GameRoot.Instance, Toast = s => { }, TestSave = new SaveData { Day = 5 } };
            host = new GameObject("BandTest");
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
            if (host != null) Object.Destroy(host); // BandConcert.OnDestroy가 남은 음을 멈춘다
            host = null;
            concert = null;
            playing = false;
            AudioService.EndCalmFocus(); // 남은 집중 상태를 풀어 타이틀 배경음악을 되돌린다(작업 규칙 2번)
            AudioService.SetCalmPlaysWhilePaused(false);
            SetRhythmKeys(false);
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
            for (int i = 0; i < RowCount; i++) RowText(i);
            // 고르기 창 칸 글: 0번은 비우기, 나머지는 이름 · 파트(글을 바꿀 때만 만든다).
            pickText = new string[allSpecies.Count + 1];
            pickText[0] = Loc.Get("dev.bandtest.empty");
            for (int i = 0; i < allSpecies.Count; i++)
                pickText[i + 1] = HintText.MonsterName(allSpecies[i]) + " · " + StagePanel.PartName(BandRules.VoiceOf(MonsterCatalog.Get(allSpecies[i])).Part);
            RebuildCombos();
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
            BandRules.Combos(previewMembers, songs[song], previewCombos);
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
            if (i == RowSong) rowText[i] = Loc.Get("dev.bandtest.song") + "   ◀ " + StagePanel.SongName(songs[song]) + " ▶";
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
                rowText[i] = Loc.Format("dev.bandtest.seat", i - RowSeatFirst + 1) + "   " + (lineup == CustomLineup ? "◀ " + who + " ▶" : who);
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
            // 줄이 19개라 보통 목록(줄 간격 26)으로는 아래 키 안내 줄(540 높이에서 506부터)과 겹친다.
            // 간격 23·시작 68로 촘촘히(마지막 줄 끝 504). 줄을 더하면 이 계산을 다시 본다.
            rects = new UiRect[RowCount];
            int x = (w - 480) / 2;
            for (int i = 0; i < RowCount; i++) rects[i] = new UiRect(x, 68 + i * (MenuLayout.RowHeight + 1), 480, MenuLayout.RowHeight);
        }

        private void EnsurePickRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            int n = allSpecies.Count + 1;
            if (pickRects.Length == n && w == pickRectsW && h == pickRectsH) return;
            pickRectsW = w;
            pickRectsH = h;
            pickRects = new UiRect[n];
            int cols = (n + PickRows - 1) / PickRows;
            int left = (w - cols * PickCellW) / 2;
            for (int i = 0; i < n; i++)
                pickRects[i] = new UiRect(left + (i / PickRows) * PickCellW, PickTop + (i % PickRows) * (PickCellH + 2), PickCellW - 8, PickCellH);
        }

        private void OpenPicker(int seat)
        {
            listCursor = Cursor.Index;
            pickingSeat = seat;
            pickTitle = Loc.Format("dev.bandtest.pick_title", seat + 1);
            int cur = seatSpecies[seat] == null ? 0 : allSpecies.IndexOf(seatSpecies[seat]) + 1;
            Cursor.Set(cur < 0 ? 0 : cur);
            UiAudio.Play(UiSfx.Confirm);
        }

        private void ClosePicker()
        {
            pickingSeat = -1;
            Cursor.Set(listCursor);
        }

        protected override void Back()
        {
            if (Picking) { ClosePicker(); UiAudio.Play(UiSfx.Back); return; }
            base.Back();
        }

        protected override void Step(int index, int direction)
        {
            if (Picking)
            {
                // ←→는 옆 열로(같은 줄). 끝 열 밖이면 그대로.
                int next = index + direction * PickRows;
                if (next >= 0 && next < ItemCount) { Cursor.Set(next); UiAudio.Play(UiSfx.Move); }
                return;
            }
            if (index == RowSong) song = Wrap(song + direction, songs.Length);
            else if (index == RowDifficulty) { difficulty = Wrap(difficulty + direction, BandChart.DifficultyCount); RowText(RowKeys); } // "난이도대로 (6키)" 글도 바뀐다
            else if (index == RowKeys) keyPick = Wrap(keyPick + direction, BandChart.KeyPicks.Length);
            else if (index == RowLineup)
            {
                lineup = Wrap(lineup + direction, Lineups.Length + 1); // 마지막 칸이 "직접 고르기"
                if (lineup != CustomLineup) FillPreset();
                for (int k = 0; k < BandRules.MaxSeats; k++) RowText(RowSeatFirst + k);
            }
            else if (index >= RowSeatFirst && index < RowSeatFirst + BandRules.MaxSeats)
            {
                if (lineup != CustomLineup) { UiAudio.Play(UiSfx.Denied); return; }
                // ←→: 이름 순으로 한 칸씩(가까운 종 바꾸기). 많이 옮길 때는 Enter로 고르기 창.
                // 비어 있음(-1) → 종 0 → … → 마지막 종 → 비어 있음
                int seat = index - RowSeatFirst;
                int cur = seatSpecies[seat] == null ? -1 : allSpecies.IndexOf(seatSpecies[seat]);
                int next = Wrap(cur + 1 + direction, allSpecies.Count + 1) - 1;
                seatSpecies[seat] = next < 0 ? null : allSpecies[next];
            }
            else if (index == RowSpeed) noteSpeed = BandNoteSpeed.Steps[Wrap(System.Array.IndexOf(BandNoteSpeed.Steps, noteSpeed) + direction, BandNoteSpeed.Steps.Length)];
            else if (index == RowAuto) autoPlay = !autoPlay;
            else if (index >= RowModFirst && index < RowStart) mods = BandModifiers.Toggle(mods, BandModifiers.All[index - RowModFirst]);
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
            if (!Picking && index != RowStart && index < rowText.Length)
            {
                int dir = MenuDraw.ArrowClick(ItemRect(index), rowText[index], TextAnchor.MiddleCenter, logical.x);
                if (dir != 0) { Step(index, dir); return; }
            }
            base.OnMouseClick(index, logical);
        }

        protected override void Activate(int index)
        {
            if (Picking)
            {
                seatSpecies[pickingSeat] = index == 0 ? null : allSpecies[index - 1];
                int row = RowSeatFirst + pickingSeat;
                ClosePicker();
                RowText(row);
                RebuildCombos();
                UiAudio.Play(UiSfx.Confirm);
                return;
            }
            if (index >= RowSeatFirst && index < RowSeatFirst + BandRules.MaxSeats)
            {
                if (lineup != CustomLineup) { UiAudio.Play(UiSfx.Denied); return; }
                OpenPicker(index - RowSeatFirst);
                return;
            }
            if (index >= RowModFirst && index < RowStart) { Step(index, 1); return; }
            if (index != RowStart) { Step(index, 1); return; }
            UiAudio.Play(UiSfx.Confirm);
            StartConcert();
        }

        private void StartConcert()
        {
            // 처음 공연 전에는 박자 맞춰 보기를 한 번 띄운다(다른 리듬 게임의 첫 실행 싱크 맞추기). 닫으면 다시 안 띄운다.
            if (!BrambleSong.Settings.GameSettings.Data.CalibrationDone) { Root.Push(new CalibrationScreen()); return; }
            var save = ctx.TestSave;
            BuildLineup(save, seatSpecies);
            if (save.BandSeats.Count == 0) { UiAudio.Play(UiSfx.Denied); return; } // 자리가 모두 비었다
            var id = songs[song];
            var s = BandSongBook.Get(id);
            if (s.NeedsSong.HasValue && !save.KnownSongs.Contains((int)s.NeedsSong.Value)) save.KnownSongs.Add((int)s.NeedsSong.Value);
            BandSongUnlocks.OpenAllForTest(save); // 테스트 메뉴는 모든 곡을 칠 수 있어야 한다(궁합으로 잠긴 곡 포함)
            // 연습으로 돌린다: 곡 전체 구간, 반복 없음. 기록·보상은 남지 않는다.
            save.BandKeyPick = BandChart.KeyPicks[keyPick]; // 키 수는 난이도와 따로(BandConcert가 저장 값을 읽는다)
            save.BandNoteSpeed = noteSpeed;
            concert.AutoPlay = autoPlay;
            playing = concert.BeginPractice(id, (BandDifficulty)difficulty, mods, 1, BandPractice.BarCount(s), false);
            if (!playing) UiAudio.Play(UiSfx.Denied);
        }

        /// <summary>시험용 저장의 목장과 무대를 자리대로 채운다(빈 자리는 건너뛴다).</summary>
        private static void BuildLineup(SaveData save, string[] seats)
        {
            save.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            save.Ranch.Clear();
            save.BandSeats.Clear();
            int id = 1;
            foreach (var sp in seats)
            {
                if (sp == null) continue;
                save.Ranch.Add(new MonsterInstance { Id = id, SpeciesId = sp, Hp = 8, Attack = 1, Speed = 4 });
                save.BandSeats.Add(id);
                id++;
            }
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
            if (Picking)
            {
                DrawPicker(w, h);
                return;
            }
            EnsureRects();
            // 줄이 많아(17줄) 위쪽을 촘촘히: 제목, 안내, 지금 편성의 궁합, 그 아래 목록.
            MenuDraw.Text(new UiRect(0, 6, w, 26), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(0, 32, w, 18), help, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            MenuDraw.Text(new UiRect(0, 50, w, 18), comboLine, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            for (int i = 0; i < RowCount; i++)
                MenuDraw.Item(rects[i], rowText[i], i == Selected, Selectable(i), TextAnchor.MiddleCenter);

            var bar = MenuLayout.BottomBar(w, h);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actPlay) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actPlay);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }

        private void DrawPicker(int w, int h)
        {
            EnsurePickRects();
            MenuDraw.Text(new UiRect(0, 6, w, 26), pickTitle, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(0, 32, w, 18), comboLine, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            int n = allSpecies.Count + 1;
            for (int i = 0; i < n; i++)
                MenuDraw.Item(pickRects[i], pickText[i], i == Selected, true, TextAnchor.MiddleLeft);
            var bar = MenuLayout.BottomBar(w, h);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actPlay) + MenuDraw.KeyHintWidth(keyBack, actBack);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actPlay);
            MenuDraw.KeyHint(x, bar.Y, keyBack, actBack);
        }
    }
}
#endif
