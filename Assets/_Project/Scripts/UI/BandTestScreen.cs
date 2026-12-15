// 역할: 공연 테스트(시험용). 타이틀 메뉴에서 열고, 곡·난이도·편성·도전·빠르기를 골라 하모니 밴드 공연을 바로 쳐 본다.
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
        // 줄: 곡, 난이도, 편성, 빠르기, 도전 5개, 시작
        private const int RowSong = 0, RowDifficulty = 1, RowLineup = 2, RowSpeed = 3, RowModFirst = 4;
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

        private int song, difficulty = (int)BandDifficulty.Normal, lineup, speed = BandPractice.DefaultSpeedIndex, mods;
        private readonly string[] rowText = new string[RowCount];
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;
        private string title, help, keyNav, keyConfirm, keyBack, actNav, actPlay, actBack;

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

        public override void OnOpen()
        {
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
        }

        // 고를 때(키를 누를 때)만 만드는 글이라 매 프레임 할당이 아니다.
        private void RowText(int i)
        {
            if (i == RowSong) rowText[i] = Loc.Get("dev.bandtest.song") + "   ◀ " + StagePanel.SongName(BandSongBook.Order[song]) + " ▶";
            else if (i == RowDifficulty)
                rowText[i] = Loc.Get("dev.bandtest.difficulty") + "   ◀ " + StagePanel.DifficultyName((BandDifficulty)difficulty) + " "
                    + BandChart.KeyCount((BandDifficulty)difficulty) + Loc.Get("band.keys") + " ▶";
            else if (i == RowLineup) rowText[i] = Loc.Get("dev.bandtest.lineup") + "   ◀ " + LineupName(lineup) + " ▶";
            else if (i == RowSpeed)
                rowText[i] = Loc.Get("dev.bandtest.speed") + "   ◀ " + Mathf.RoundToInt((float)(BandPractice.Speeds[speed] * 100)) + "% ▶";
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
            rects = MenuLayout.VerticalList(w, h, RowCount, 480, 70);
        }

        protected override void Step(int index, int direction)
        {
            if (index == RowSong) song = Wrap(song + direction, BandSongBook.Order.Length);
            else if (index == RowDifficulty) difficulty = Wrap(difficulty + direction, BandChart.DifficultyCount);
            else if (index == RowLineup) lineup = Wrap(lineup + direction, Lineups.Length);
            else if (index == RowSpeed) speed = Wrap(speed + direction, BandPractice.Speeds.Length);
            else if (index >= RowModFirst && index < RowStart) mods = BandModifiers.Toggle(mods, BandModifiers.All[index - RowModFirst]);
            else { UiAudio.Play(UiSfx.Denied); return; }
            RowText(index);
            UiAudio.Play(UiSfx.Move);
        }

        private static int Wrap(int v, int n)
        {
            return (v % n + n) % n;
        }

        protected override void Activate(int index)
        {
            if (index >= RowModFirst && index < RowStart) { Step(index, 1); return; }
            if (index != RowStart) { Step(index, 1); return; }
            UiAudio.Play(UiSfx.Confirm);
            StartConcert();
        }

        private void StartConcert()
        {
            var save = ctx.TestSave;
            BuildLineup(save, Lineups[lineup]);
            var id = BandSongBook.Order[song];
            var s = BandSongBook.Get(id);
            if (s.NeedsSong.HasValue && !save.KnownSongs.Contains((int)s.NeedsSong.Value)) save.KnownSongs.Add((int)s.NeedsSong.Value);
            // 연습으로 돌린다: 곡 전체 구간, 고른 빠르기, 반복 없음. 기록·보상은 남지 않는다.
            playing = concert.BeginPractice(id, (BandDifficulty)difficulty, mods, 1, BandPractice.BarCount(s), BandPractice.Speeds[speed], false);
            if (!playing) UiAudio.Play(UiSfx.Denied);
        }

        /// <summary>시험용 저장의 목장과 무대를 편성대로 채운다(파트마다 그 파트를 맡는 종을 차례로).</summary>
        private static void BuildLineup(SaveData save, BandPart[] parts)
        {
            save.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            save.Ranch.Clear();
            save.BandSeats.Clear();
            var used = new HashSet<string>();
            int id = 1;
            foreach (var part in parts)
            {
                string pick = null;
                foreach (var spec in MonsterCatalog.All.Values)
                {
                    if (used.Contains(spec.Id) || BandRules.VoiceOf(spec).Part != part) continue;
                    if (pick == null || string.CompareOrdinal(spec.Id, pick) < 0) pick = spec.Id; // 늘 같은 종이 서게 이름 순
                }
                if (pick == null) continue;
                used.Add(pick);
                save.Ranch.Add(new MonsterInstance { Id = id, SpeciesId = pick, Hp = 8, Attack = 1, Speed = 4 });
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
            EnsureRects();
            MenuDraw.Text(new UiRect(0, 16, w, 28), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(0, 44, w, 20), help, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            for (int i = 0; i < RowCount; i++)
                MenuDraw.Item(rects[i], rowText[i], i == Selected, true, TextAnchor.MiddleCenter);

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
