// 역할: 무대 창의 "연습" 탭. 곡·키 수·노트 양·노트 속도를 고르고, 곡 막대에서 노래를 들으며 연습할 부분을 정해 바로 연습을 시작한다.
//       막대: 누르면 거기서부터 들리고, 손잡이를 끌면 처음·끝이 옮겨진다. 휠은 0.5초, 단추는 0.1·0.5·1초, 방향키는 0.1초씩.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 연습 탭에서 그리고(Draw), 매 프레임 Tick, 다른 탭으로 가거나 창을 닫으면 Leave를 부른다.
// 규칙: 구간 = BandPracticeRange, 시작 박·악보 = BandPractice·BandConcertChart.BuildPractice. 소리 = BandConcertPlayer.Listen(곡을 풀어 둔 채 자리만 옮긴다).
// 왜: 예전 탭은 곡을 번호 칸으로 나눠 골라 노래의 어디인지 알 수 없었고, 노트 양·키 수를 못 정했고, 라비를 세워야 시작됐고, 글이 많아 굴림 막대가 생겼다(사용자 지적).
//     그래서 듣고 고르는 막대 하나로 바꾸고, 굴리지 않고 한 화면에 다 들어가는 높이(Height)로 묶었다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class PracticeSection
    {
        // ---------- 논리 픽셀 배치 ----------
        private const float Top = 9, Gap = 12;
        private const float RowA = StageNotePicks.KeysHeight, RowB = StageNotePicks.AmountHeight;
        private const float BarH = 46, ScaleH = 16, ButtonsH = 21, HintH = SongLyricLine.TwoLineHeight, FineH = 22;
        private const float PartH = 10 + BarH + ScaleH + 2 + ButtonsH + 3 + HintH + 3 + FineH + 7;
        private const float GoH = 38;
        /// <summary>탭 내용 높이(논리 픽셀). 540 높이 화면에서 굴림 막대 없이 들어가는 한계는 346이다(VillagePanel의 머리줄·탭·아래 줄을 뺀 자리).</summary>
        public const float Height = Top + RowA + Gap + RowB + Gap + PartH + Gap + GoH + 5;

        private const float HandleW = 11;          // 손잡이 너비. 막대 양 끝에도 이만큼 자리를 비워 손잡이가 칸 밖으로 안 나간다
        private const float Nails = 36;            // 판자 단추 양쪽 못 자리. 글이 못에 걸리지 않게 글 너비에 더한다
        private const int WheelStep = 5;           // 휠 한 칸 = 0.5초
        private const float SettleSeconds = 0.25f; // 옮기기를 멈추고 이만큼 지나면 들려주고 저장한다(끄는 동안 소리가 계속 끊기지 않게)
        private const int EndPreview = 30;         // 끝을 옮기면 끝 앞 3초를 들려준다
        private const float RepeatDelay = 0.35f, RepeatEvery = 0.06f;
        private const int FastAfter = 12;          // 방향키를 이만큼 이어 누르면 0.5초씩
        private static readonly int[] Steps = { -10, -5, -1, 1, 5, 10 };
        private static readonly string[] StepLabels = { "-1", "-0.5", "-0.1", "+0.1", "+0.5", "+1" };
        private static readonly int[] ScaleSteps = { 5, 10, 15, 20, 30, 60, 120 };

        private readonly StagePanel panel;
        private readonly VillageContext ctx;
        private readonly BandConcertPlayer player;
        private readonly StageNotePicks picks = new StageNotePicks();
        private readonly SongLyricLine lyricLine = new SongLyricLine();
        private readonly BandPracticeRange range = new BandPracticeRange();

        // 고른 곡
        private int songKey = int.MinValue;
        private BandSong song;
        private BandScore score;
        private SongLyrics lyrics;
        private float[] wave;
        private readonly List<MonsterInstance> players = new List<MonsterInstance>();
        private readonly List<BandNote> listenNotes = new List<BandNote>(), notes = new List<BandNote>();
        private readonly List<BandChartNote> chart = new List<BandChartNote>();
        private int noteCount;

        // 막대 그림(화면 픽셀 크기에 맞춰 한 번 굽는다)
        private Texture2D waveOn, waveOff;
        private bool waveDirty = true;
        private string[] scaleLabels = new string[0];
        private int scaleStep = 10;

        // 고르는 중
        private enum Grip { None, From, To }
        private Grip drag;
        private float dragOffset;    // 손잡이를 잡은 자리와 진짜 자리의 차이(잡는 순간 튀지 않게)
        private bool endPicked;      // 방향키·휠이 옮기는 쪽(false = 처음)
        private float settleAt = -1; // 이 시각에 들려주고 저장한다. −1이면 기다리는 것이 없다
        private Rect track;          // 막대에서 0초~끝에 해당하는 칸
        private Vector2Int held;
        private float repeatTimer;
        private int repeats;

        // 글(값이 바뀔 때만 다시 만든다)
        private int stamp = int.MinValue, rangeStamp = int.MinValue;
        private string secSong, secSpeed, secPart, secAfter, songName, modPill, change, speedNow, listenLabel, stopLabel, fromHere, toHere, whole,
            fromTitle, toTitle, fromText, toText, lengthText, hintText, emptyText, againLabel, onceLabel, startLabel, preparingLabel, calibLabel, loadingText,
            keyPick, keyNudge, keyListen, keyConfirm;

        public PracticeSection(StagePanel panel, VillageContext ctx, BandConcertPlayer player)
        {
            this.panel = panel;
            this.ctx = ctx;
            this.player = player;
        }

        public void Open()
        {
            songKey = stamp = rangeStamp = int.MinValue;
            drag = Grip.None;
            endPicked = false;
            settleAt = -1;
        }

        /// <summary>다른 탭으로 가거나 창을 닫을 때. 듣던 소리와 풀어 둔 곡을 내리고, 아직 저장 안 한 구간을 저장한다. 여러 번 불러도 된다.</summary>
        public void Leave()
        {
            if (song == null) return;
            if (settleAt >= 0) Store();
            settleAt = -1;
            drag = Grip.None;
            if (player != null) player.Stop();
            Release(ref waveOn);
            Release(ref waveOff);
            song = null;
            wave = null;
            songKey = stamp = rangeStamp = int.MinValue;
        }

        private static void Release(ref Texture2D tex)
        {
            if (tex != null) Object.Destroy(tex);
            tex = null;
        }

        private bool Listening { get { return player != null && player.Playing; } }

        // ---------- 글·곡 준비 ----------

        private void Refresh(SaveData save)
        {
            var id = panel.SelectedSong;
            if (songKey != (int)id || song == null) LoadSong(save, id);

            int now = ((((VillageGui.Stamp(save) * 31 + (int)id) * 31 + save.BandDifficultyPick) * 31 + save.BandKeyPick) * 31 + save.BandNoteSpeed) * 31 + save.BandModifierPick;
            foreach (var rec in save.BandRecords) now = now * 31 + rec.BestScore;
            for (int i = 0; i < save.BandSeats.Count; i++) now = now * 31 + save.BandSeats[i];
            if (now != stamp)
            {
                stamp = now;
                rangeStamp = int.MinValue; // 노트 양·키 수가 바뀌면 노트 개수도 다시 센다
                picks.Refresh(save, id);
                secSong = VillageText.Get("band.practice.step_song", "연습할 곡");
                secSpeed = VillageText.Get("band.practice.step_speed", "노트 속도");
                secPart = VillageText.Get("band.practice.step_part", "연습할 부분");
                secAfter = VillageText.Get("band.practice.step_after", "다 치고 나면 · 점수와 보상은 없어요");
                songName = StagePanel.SongName(id);
                string mods = StagePanel.ModifierTag(save.BandModifierPick);
                modPill = mods.Length == 0 ? null : mods.Substring(3); // 앞의 " · " 떼기
                change = VillageText.Get("band.change", "곡 바꾸기");
                speedNow = BandNoteSpeed.Clamp(save.BandNoteSpeed) + "%";
                listenLabel = VillageText.Get("band.practice.listen", "고른 부분 듣기");
                stopLabel = VillageText.Get("band.preview.stop", "듣기 멈추기");
                fromHere = VillageText.Get("band.practice.from_mark", "여기부터");
                toHere = VillageText.Get("band.practice.to_mark", "여기까지");
                whole = VillageText.Get("band.practice.whole", "곡 전체");
                fromTitle = VillageText.Get("band.practice.from", "처음");
                toTitle = VillageText.Get("band.practice.to", "끝");
                hintText = VillageText.Get("band.practice.bar_help", "막대를 누르면 거기서부터 들려요. 손잡이를 끌어 처음과 끝을 정하고, 아래 단추로 0.1초까지 다듬어요");
                emptyText = VillageText.Get("band.practice.no_notes", "이 부분에는 칠 노트가 없어요. 부분을 넓히거나 옮겨 보세요");
                loadingText = VillageText.Get("band.practice.loading", "노래를 불러오는 중이에요…");
                againLabel = VillageText.Get("band.practice.again", "처음부터 다시");
                onceLabel = VillageText.Get("band.practice.once", "한 번만");
                startLabel = VillageText.Get("band.practice.start", "연습 시작");
                preparingLabel = VillageText.Get("band.style.preparing", "소리 준비 중…");
                calibLabel = VillageText.Get("band.practice.calib_button", "박자 맞춰 보기");
                keyPick = VillageText.Get("band.practice.key_pick", "처음·끝 고르기");
                keyNudge = VillageText.Get("band.practice.key_nudge", "0.1초씩 옮기기");
                keyListen = VillageText.Get("band.practice.key_listen", "듣기·멈추기");
                keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            }
            int part = range.From * 100003 + range.To;
            if (part == rangeStamp) return;
            rangeStamp = part;
            fromText = BandPracticeRange.Clock(range.From);
            toText = BandPracticeRange.Clock(range.To);
            if (drag == Grip.None) CountNotes(save); // 끄는 동안에는 세지 않는다(악보를 통째로 만드는 일이라 매번 하면 끌림이 끊긴다)
            lengthText = VillageText.Format("band.practice.length", "{0}초 · 노트 {1}개", Seconds(range.To - range.From), drag == Grip.None ? noteCount.ToString() : "…");
        }

        private static string Seconds(int tenths) { return tenths / BandPracticeRange.PerSecond + "." + tenths % BandPracticeRange.PerSecond; }

        private void LoadSong(SaveData save, BandSongId id)
        {
            if (player != null && songKey != int.MinValue) player.Stop();
            songKey = (int)id;
            stamp = rangeStamp = int.MinValue;
            drag = Grip.None;
            settleAt = -1;
            song = BandSongBook.Get(id);
            score = BandScoreBook.Get(id);
            lyrics = SongLyricSource.For(score);
            range.Load(save, song);
            FillPlayers(save);
            // 듣는 소리: 완성곡은 소리 파일이라 음 목록이 필요 없고, 편성에 맞춰 편곡하는 곡만 음을 하나씩 울린다.
            listenNotes.Clear();
            if (score == null) BandArranger.Arrange(song, players, listenNotes);
            wave = SongWaveSource.For(song, score, listenNotes);
            waveDirty = true;
            BuildScale();
        }

        private void FillPlayers(SaveData save)
        {
            BandRules.Members(save, players);
            if (players.Count == 0) BandPractice.StandIns(players); // 라비를 안 세웠어도 연습한다(BandConcert와 같은 대역)
        }

        /// <summary>지금 고른 부분·노트 양·키 수로 실제로 칠 노트를 센다. 시작했을 때 나오는 악보와 같은 함수를 쓴다.</summary>
        private void CountNotes(SaveData save)
        {
            FillPlayers(save);
            double approach = BandNoteSpeed.ApproachSeconds(save.BandNoteSpeed);
            var start = BandPractice.StartFor(song, score, range.FromSeconds, approach);
            BandConcertChart.BuildPractice(song, players, panel.SelectedDifficulty, BandChart.PickedKeys(save.BandKeyPick), save.BandModifierPick,
                start.Seconds, approach, range.FromSeconds, range.ToSeconds, notes, chart);
            noteCount = chart.Count;
        }

        /// <summary>막대 아래 시각 눈금: 곡 길이에 맞춰 여섯 개 안팎이 나오는 간격.</summary>
        private void BuildScale()
        {
            scaleStep = ScaleSteps[ScaleSteps.Length - 1];
            foreach (int st in ScaleSteps)
                if (range.SongSeconds / st <= 8) { scaleStep = st; break; }
            int n = (int)(range.SongSeconds / scaleStep) + 1;
            scaleLabels = new string[n];
            for (int i = 0; i < n; i++) scaleLabels[i] = i * scaleStep / 60 + ":" + (i * scaleStep % 60).ToString("00");
        }

        // ---------- 옮기기·듣기 ----------

        private void Moved(bool end)
        {
            endPicked = end;
            settleAt = Time.unscaledTime + SettleSeconds;
        }

        private void Nudge(bool end, int delta)
        {
            endPicked = end;
            if (range.Nudge(end, delta))
            {
                Moved(end);
                AudioService.PlaySfx(SoundKeys.UiMove);
            }
        }

        private void Store()
        {
            range.Store(ctx.Save, song.Id);
            ctx.Commit();
        }

        /// <summary>옮기기가 끝났다: 저장하고, 옮긴 자리를 바로 들려준다. 귀로 맞추는 일이라 옮길 때마다 듣기를 따로 누르게 하지 않는다.</summary>
        private void Settle()
        {
            settleAt = -1;
            Store();
            if (endPicked) ListenTo(Mathf.Max(range.From, range.To - EndPreview) / (double)BandPracticeRange.PerSecond, range.ToSeconds);
            else ListenTo(range.FromSeconds, range.ToSeconds);
        }

        private void ListenTo(double from, double to)
        {
            if (player != null && song != null) player.Listen(song, listenNotes, score, from, to);
        }

        private void ToggleListen()
        {
            if (song == null) return; // 탭을 막 연 프레임: 아직 곡을 안 읽었다
            if (Listening) player.Hush();
            else
            {
                if (settleAt >= 0) { settleAt = -1; Store(); }
                ListenTo(range.FromSeconds, range.ToSeconds);
            }
        }

        /// <summary>듣는 중에 "여기부터/여기까지": 지금 들리는 자리를 처음이나 끝으로. 소리는 끊지 않는다(이어 들으며 끝을 마저 고르게).</summary>
        private void MarkHere(bool end)
        {
            int at = BandPracticeRange.ToTenths(player.SongSeconds);
            endPicked = end;
            // 처음을 지금 끝보다 뒤에 두면 끝을 곡 끝으로 보내고, 끝을 지금 처음보다 앞에 두면 처음을 3초 앞으로 당긴다: 순서 때문에 못 고르는 일이 없게.
            if (!end && at > range.To - BandPracticeRange.Shortest) range.SetTo(range.Length);
            if (end && at < range.From + BandPracticeRange.Shortest) range.SetFrom(at - BandPracticeRange.Shortest);
            if (end) range.SetTo(at);
            else range.SetFrom(at);
            settleAt = -1;
            Store();
            AudioService.PlaySfx(SoundKeys.UiToggle);
        }

        // ---------- 키 ----------

        public void Tick()
        {
            if (song == null) return;
            if (drag != Grip.None && BrambleSong.UI.PauseService.Has(PauseReason.FocusLost)) EndDrag(); // 끌던 중에 다른 창으로 가면 손을 놓은 것으로 본다
            if (settleAt >= 0 && drag == Grip.None && Time.unscaledTime >= settleAt) Settle();
            if (drag != Grip.None) return;
            if (PlayInput.Confirm) { ToggleListen(); return; }
            var nav = GameInput.Navigate.ReadValue<Vector2>();
            var dir = new Vector2Int(nav.x > 0.5f ? 1 : nav.x < -0.5f ? -1 : 0, nav.y > 0.5f ? 1 : nav.y < -0.5f ? -1 : 0);
            if (dir != held)
            {
                held = dir;
                repeats = 0;
                repeatTimer = RepeatDelay;
                if (dir.y != 0 && dir.x == 0) { endPicked = dir.y < 0; AudioService.PlaySfx(SoundKeys.UiMove); }
            }
            else
            {
                if (dir.x == 0) return;
                repeatTimer -= Time.unscaledDeltaTime;
                if (repeatTimer > 0) return;
                repeatTimer = RepeatEvery;
                repeats++;
            }
            if (dir.x != 0) Nudge(endPicked, dir.x * (repeats >= FastAfter ? 5 : 1));
        }

        public void DrawFooterHints(float x, float y)
        {
            if (keyPick == null) return;
            x = VillageGui.KeyHintLeft(x, y, "↑↓", keyPick);
            x = VillageGui.KeyHintLeft(x, y, "←→", keyNudge);
            VillageGui.KeyHintLeft(x, y, keyConfirm, keyListen);
        }

        // ---------- 그리기 ----------

        public void Draw(Rect r)
        {
            var save = ctx.Save;
            Refresh(save);
            float s = VillageGui.S, x = r.x + 4 * s, w = r.width - 8 * s, y = r.y + Top * s, gap = 8 * s;

            // 첫 줄: 연습할 곡 | 키 수
            float left = Mathf.Round((w - gap) * 0.56f), right = w - gap - left;
            DrawSong(new Rect(x, y, left, RowA * s), s);
            if (picks.DrawKeys(new Rect(x + left + gap, y, right, RowA * s), save, true)) ctx.Commit();
            y += (RowA + Gap) * s;

            // 둘째 줄: 노트 양(난이도) | 노트 속도
            float speedW = 170 * s;
            if (picks.DrawAmount(new Rect(x, y, w - gap - speedW, RowB * s), save, true)) ctx.Commit();
            DrawSpeed(new Rect(x + w - speedW, y, speedW, RowB * s), save, s);
            y += (RowB + Gap) * s;

            DrawPart(new Rect(x, y, w, PartH * s), s);
            y += (PartH + Gap) * s;

            DrawBottom(new Rect(x, y, w, GoH * s), save, s);
        }

        private void DrawSong(Rect c, float s)
        {
            StageGui.Section(c, secSong, UiSkin.Accent, "icon.harp");
            float cw = Mathf.Max(84 * s, VillageGui.TextWidth(change) + Nails * s);
            var button = new Rect(c.xMax - cw - 8 * s, c.y + 10 * s, cw, 21 * s);
            float nameW = VillageGui.TextWidth(songName, VillageGui.BodySize, true), room = button.x - c.x - 18 * s;
            // 도전 이름표는 자리가 남을 때만: 곡 이름이 먼저다.
            bool pill = modPill != null && nameW + 8 * s + StageGui.PillWidth(modPill) <= room;
            VillageGui.Label(new Rect(c.x + 12 * s, c.y + 11 * s, room, 18 * s), songName, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            if (pill) StageGui.Pill(c.x + 20 * s + nameW, c.y + 14 * s, modPill, UiSkin.RolePlumHi);
            if (StageGui.Button(button, change, StageGui.Look.Normal)) panel.OpenSongPicker();
        }

        private void DrawSpeed(Rect c, SaveData save, float s)
        {
            StageGui.Section(c, secSpeed, UiSkin.Accent);
            int now = BandNoteSpeed.Clamp(save.BandNoteSpeed);
            float aw = 40 * s, h = 24 * s, by = c.y + 15 * s;
            if (StageGui.Button(new Rect(c.x + 8 * s, by, aw, h), "◀", StageGui.Look.Normal, now != BandNoteSpeed.Steps[0])) SetSpeed(save, -1);
            VillageGui.Label(new Rect(c.x + 8 * s + aw, by, c.width - 16 * s - aw * 2, h), speedNow, VillageGui.BodySize, TextAnchor.MiddleCenter, true, UiSkin.Accent);
            if (StageGui.Button(new Rect(c.xMax - 8 * s - aw, by, aw, h), "▶", StageGui.Look.Normal, now != BandNoteSpeed.Steps[BandNoteSpeed.Steps.Length - 1])) SetSpeed(save, 1);
        }

        private void SetSpeed(SaveData save, int direction)
        {
            save.BandNoteSpeed = BandNoteSpeed.Next(save.BandNoteSpeed, direction);
            AudioService.PlaySfx(SoundKeys.UiToggle);
            ctx.Commit();
        }

        private void DrawPart(Rect c, float s)
        {
            StageGui.Section(c, secPart, UiSkin.Lighten(UiSkin.RoleRange, 0.4f));
            float x = c.x + 8 * s, w = c.width - 16 * s, y = c.y + 10 * s;
            DrawBar(new Rect(x, y, w, BarH * s), s);
            y += (BarH + ScaleH + 2) * s;

            // 듣기 | 여기부터·여기까지(듣는 중에만) | 곡 전체 | 길이와 노트 수
            float bx = x, bh = ButtonsH * s;
            bool on = Listening;
            float lw = Mathf.Max(VillageGui.TextWidth(listenLabel), VillageGui.TextWidth(stopLabel)) + 26 * s; // 글이 바뀌어도 단추 크기는 그대로
            if (StageGui.Outline(new Rect(bx, y, lw, bh), on ? stopLabel : listenLabel, UiSkin.RoleTeal, true)) ToggleListen();
            bx += lw + 6 * s;
            bool here = on && !player.Loading;
            float hw = Mathf.Max(VillageGui.TextWidth(fromHere), VillageGui.TextWidth(toHere)) + Nails * s;
            if (StageGui.Button(new Rect(bx, y, hw, bh), fromHere, StageGui.Look.Normal, here)) MarkHere(false);
            bx += hw + 3 * s;
            if (StageGui.Button(new Rect(bx, y, hw, bh), toHere, StageGui.Look.Normal, here)) MarkHere(true);
            bx += hw + 6 * s;
            float ww = VillageGui.TextWidth(whole) + Nails * s;
            if (StageGui.Button(new Rect(bx, y, ww, bh), whole, range.IsWhole ? StageGui.Look.Selected : StageGui.Look.Normal) && !range.IsWhole)
            {
                range.Whole();
                settleAt = -1;
                Store();
                AudioService.PlaySfx(SoundKeys.UiToggle);
            }
            bx += ww + 6 * s;
            VillageGui.Label(new Rect(bx, y, x + w - bx - 2 * s, bh), lengthText, VillageGui.BodySize, TextAnchor.MiddleRight, true, UiSkin.Deep(UiSkin.RoleRange));
            y += (ButtonsH + 3) * s;

            // 가사: 듣는 중이면 지금 부르는 줄, 아니면 마우스가 가리킨 자리의 줄. 없으면 쓰는 법(칠 노트가 없으면 그 까닭).
            var text = new Rect(x + 2 * s, y, w - 4 * s, HintH * s);
            double at = on ? player.SongSeconds : track.Contains(Event.current.mousePosition) ? SecondsAt(Event.current.mousePosition.x) : -1;
            if (on && player.Loading) VillageGui.Label(text, loadingText, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
            else if (noteCount == 0 && !on) VillageGui.Label(text, emptyText, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Short);
            else if (at < 0 || !lyricLine.Draw(text, lyrics, at))
                if (!on)
                {
                    float hh = Mathf.Min(text.height, Hud.TextHeight(hintText, Hud.Style(VillageGui.BodySize, TextAnchor.UpperLeft), text.width));
                    VillageGui.Wrapped(new Rect(text.x, Mathf.Round(text.center.y - hh / 2), text.width, hh), hintText, VillageGui.Dim);
                }
            y += (HintH + 3) * s;

            float half = Mathf.Round((w - 8 * s) / 2);
            DrawFine(new Rect(x, y, half, FineH * s), false, fromTitle, fromText, s);
            DrawFine(new Rect(x + w - half, y, half, FineH * s), true, toTitle, toText, s);
        }

        /// <summary>처음·끝 한쪽: 이름, 시각, 0.1·0.5·1초 단추. 방향키가 옮기는 쪽은 금빛 테를 두른다.</summary>
        private void DrawFine(Rect r, bool end, string title, string time, float s)
        {
            StageGui.Card(r, UiSkin.NoteFill, endPicked == end ? UiSkin.RoleGoldLo : UiSkin.Line);
            if (endPicked == end) Hud.Fill(new Rect(r.x, r.y, 3 * s, r.height), UiSkin.RoleGoldLo);
            float bw = 31 * s, g = 2 * s, bx = r.xMax - 2 * s - Steps.Length * bw - (Steps.Length - 1) * g;
            float timeW = VillageGui.TextWidth("0:00.0", VillageGui.BodySize, true) + 4 * s;
            VillageGui.Label(new Rect(r.x + 6 * s, r.y, bx - timeW - r.x - 8 * s, r.height), title, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            VillageGui.Label(new Rect(bx - timeW - 2 * s, r.y, timeW, r.height), time, VillageGui.BodySize, TextAnchor.MiddleRight, true);
            for (int i = 0; i < Steps.Length; i++)
                if (StageGui.Small(new Rect(bx + i * (bw + g), r.y + 2 * s, bw, r.height - 4 * s), StepLabels[i], range.CanNudge(end, Steps[i])))
                    Nudge(end, Steps[i]);
        }

        // ---------- 곡 막대 ----------

        private float XAt(double seconds) { return track.x + (float)(seconds / range.SongSeconds) * track.width; }

        private double SecondsAt(float px) { return Mathf.Clamp01((px - track.x) / track.width) * range.SongSeconds; }

        private void DrawBar(Rect bar, float s)
        {
            track = new Rect(Mathf.Round(bar.x + HandleW * s), Mathf.Round(bar.y + 2 * s), Mathf.Round(bar.width - 2 * HandleW * s), Mathf.Round(bar.height - 4 * s));
            float fx = Mathf.Round(XAt(range.FromSeconds)), tx = Mathf.Round(XAt(range.ToSeconds));
            HandleMouse(bar, fx, tx, s);
            if (Event.current.type != EventType.Repaint) return;

            VillageGui.Well(bar);
            BakeWave((int)track.width, (int)track.height, s);
            // 안 고른 곳은 흐린 물결, 고른 곳은 밝은 바탕 위 짙은 물결
            GUI.DrawTexture(track, waveOff);
            Hud.Fill(new Rect(fx, track.y, tx - fx, track.height), UiSkin.Soft(UiSkin.RoleRange));
            float u0 = (fx - track.x) / track.width, u1 = (tx - track.x) / track.width;
            GUI.DrawTextureWithTexCoords(new Rect(fx, track.y, tx - fx, track.height), waveOn, new Rect(u0, 0, u1 - u0, 1));
            // 마우스가 가리킨 자리(누르면 여기서부터 들린다)
            var m = Event.current.mousePosition;
            if (drag == Grip.None && track.Contains(m)) Hud.Fill(new Rect(Mathf.Round(m.x), track.y, s, track.height), UiSkin.Line);
            DrawHandle(fx, bar, false, s);
            DrawHandle(tx, bar, true, s);
            if (Listening && !player.Loading)
            {
                float px = Mathf.Round(XAt(System.Math.Max(0, System.Math.Min(range.SongSeconds, player.SongSeconds))));
                Hud.Fill(new Rect(px - s, bar.y, 3 * s, bar.height), UiSkin.NoteFill);
                Hud.Fill(new Rect(px, bar.y, s, bar.height), UiSkin.RoleGo);
            }
            for (int i = 0; i < scaleLabels.Length; i++)
            {
                float at = Mathf.Round(XAt(i * scaleStep));
                Hud.Fill(new Rect(at, bar.yMax, s, 3 * s), UiSkin.Line);
                VillageGui.Label(new Rect(at - 18 * s, bar.yMax + s, 36 * s, ScaleH * s), scaleLabels[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
            }
        }

        /// <summary>손잡이: 처음은 선 왼쪽, 끝은 선 오른쪽에 달린다. 가장 짧은 구간에서 둘이 붙어도 겹치지 않아 따로 잡을 수 있다.</summary>
        private void DrawHandle(float x, Rect bar, bool end, float s)
        {
            bool hot = drag == (end ? Grip.To : Grip.From) || (drag == Grip.None && endPicked == end);
            var fill = hot ? UiSkin.RoleGold : UiSkin.RoleWood;
            var body = new Rect(end ? x : x - HandleW * s, bar.y, HandleW * s, bar.height);
            Hud.Fill(body, UiSkin.Outline);
            Hud.Fill(new Rect(body.x + s, body.y + s, body.width - 2 * s, body.height - 2 * s), fill);
            for (int i = -1; i <= 1; i++) // 잡는 자리라는 가로 홈 셋
                Hud.Fill(new Rect(body.x + 3 * s, Mathf.Round(body.center.y + i * 4 * s), body.width - 6 * s, s), UiSkin.RoleGoldInk);
        }

        private void HandleMouse(Rect bar, float fx, float tx, float s)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !bar.Contains(e.mousePosition)) break;
                    float mx = e.mousePosition.x, slack = 3 * s;
                    var grip = mx >= fx - HandleW * s - slack && mx <= fx + slack ? Grip.From : mx >= tx - slack && mx <= tx + HandleW * s + slack ? Grip.To : Grip.None;
                    if (grip != Grip.None)
                    {
                        drag = grip;
                        endPicked = grip == Grip.To;
                        dragOffset = mx - (endPicked ? tx : fx);
                        GUIUtility.hotControl = id; // 창 밖에서 손을 떼도 뗀 것을 받는다
                        if (Listening) player.Hush();
                    }
                    else
                    {
                        // 고른 부분 안을 누르면 고른 끝까지, 밖을 누르면 곡 끝까지 들려준다.
                        double at = SecondsAt(mx);
                        ListenTo(System.Math.Min(at, range.SongSeconds - 0.5), at >= range.FromSeconds && at < range.ToSeconds - 0.5 ? range.ToSeconds : range.SongSeconds);
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (drag == Grip.None) break;
                    int to = BandPracticeRange.ToTenths(SecondsAt(e.mousePosition.x - dragOffset));
                    if (drag == Grip.To) range.SetTo(to);
                    else range.SetFrom(to);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (drag == Grip.None) break;
                    GUIUtility.hotControl = 0;
                    EndDrag();
                    e.Use();
                    break;
                case EventType.ScrollWheel:
                    if (!bar.Contains(e.mousePosition)) break;
                    Nudge(endPicked, e.delta.y < 0 ? WheelStep : -WheelStep);
                    e.Use();
                    break;
            }
        }

        private void EndDrag()
        {
            bool end = drag == Grip.To;
            drag = Grip.None;
            rangeStamp = int.MinValue; // 놓았으니 노트를 센다
            Moved(end);
            settleAt = Time.unscaledTime; // 놓은 순간 바로 들려준다
        }

        /// <summary>막대 그림을 화면 픽셀 크기로 굽는다: 2칸 막대 + 1칸 틈. 막대 수백 개를 매 프레임 따로 그리면 느려서 두 장(고른 곳·안 고른 곳 색)으로 만들어 둔다.</summary>
        private void BakeWave(int w, int h, float s)
        {
            if (!waveDirty && waveOn != null && waveOn.width == w && waveOn.height == h) return;
            waveDirty = false;
            Release(ref waveOn);
            Release(ref waveOff);
            waveOn = Bake(w, h, s, UiSkin.RoleRange);
            waveOff = Bake(w, h, s, UiSkin.Line);
        }

        private Texture2D Bake(int w, int h, float s, Color32 ink)
        {
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                int column = (int)(x / (3 * s));
                if (x - column * 3 * s >= 2 * s) continue; // 막대 사이 틈
                float v = wave[Mathf.Clamp((int)((column + 0.5f) * 3 * s / w * wave.Length), 0, wave.Length - 1)];
                int tall = Mathf.Max(Mathf.RoundToInt(s), Mathf.RoundToInt(v * v * (h - 6 * s))); // 제곱: 조용한 곳과 터지는 곳이 한눈에 갈리게
                int low = (h - tall) / 2;
                for (int y = low; y < low + tall; y++) px[y * w + x] = ink;
            }
            // 가사가 있는 자리는 맨 아래에 가는 줄로: 노래가 나오는 곳을 눈으로 찾게
            if (lyrics != null)
                for (int i = 0; i < lyrics.Count; i++)
                {
                    int a = Mathf.Clamp((int)(lyrics.Start(i) / range.SongSeconds * w), 0, w), b = Mathf.Clamp((int)(lyrics.End(i) / range.SongSeconds * w - s), 0, w);
                    for (int y = 0; y < 2 * s; y++)
                        for (int x = a; x < b; x++) px[y * w + x] = ink;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // ---------- 맨 아래 줄 ----------

        private void DrawBottom(Rect r, SaveData save, float s)
        {
            float goW = 190 * s, calW = Mathf.Max(96 * s, VillageGui.TextWidth(calibLabel) + 26 * s);
            var go = new Rect(r.xMax - goW, r.y - 2 * s, goW, r.height);
            var cal = new Rect(go.x - calW - 10 * s, r.y + 7 * s, calW, 21 * s);
            var after = new Rect(r.x, r.y, cal.x - 10 * s - r.x, r.height - 2 * s);
            StageGui.Section(after, secAfter, UiSkin.Accent);
            float bw = (after.width - 20 * s) / 2;
            if (StageGui.Button(new Rect(after.x + 8 * s, after.y + 10 * s, bw, 21 * s), againLabel, save.BandPracticeLoop ? StageGui.Look.Selected : StageGui.Look.Normal)) SetLoop(save, true);
            if (StageGui.Button(new Rect(after.x + 12 * s + bw, after.y + 10 * s, bw, 21 * s), onceLabel, !save.BandPracticeLoop ? StageGui.Look.Selected : StageGui.Look.Normal)) SetLoop(save, false);
            if (StageGui.Outline(cal, calibLabel, UiSkin.RoleTeal, true) && BrambleSong.UI.UiRoot.Instance != null)
            {
                AudioService.PlaySfx(SoundKeys.UiConfirm);
                player.Stop(); // 박 소리만 들리게
                BrambleSong.UI.UiRoot.Instance.Push(new BrambleSong.UI.CalibrationScreen());
            }
            BandStemVariants.PollPending();
            bool preparing = BandStemVariants.Rendering;
            if (StageGui.Go(go, preparing ? preparingLabel : startLabel, !preparing && noteCount > 0 && drag == Grip.None))
            {
                Store();
                settleAt = -1;
                if (player != null) player.Stop();
                panel.StartPractice(range.FromSeconds, range.ToSeconds);
            }
        }

        private void SetLoop(SaveData save, bool on)
        {
            if (save.BandPracticeLoop == on) return;
            save.BandPracticeLoop = on;
            AudioService.PlaySfx(SoundKeys.UiToggle);
            ctx.Commit();
        }
    }
}
