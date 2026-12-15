// 역할: 노래 테스트(시험용). 타이틀 메뉴에서 열고, 괴물과 기분을 골라 그 달래기 곡을 실제 달래기 창 그대로 연주해 본다.
//       저장·도감·멜·튜토리얼은 건드리지 않는다. 끝나면 등급만 보여 주고 다시 고르는 화면으로 돌아온다.
// 붙이는 곳: 없음 (TitleScreen이 띄운다). 에디터와 개발 빌드에서만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
#if UNITY_EDITOR || DEBUG // DEVELOPMENT_BUILD는 Unity 6.7에서 폐기(UAC0009). DEBUG는 에디터·개발 빌드에서만 켜진다
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SongTestScreen : MenuScreen, ICalmView
    {
        private static readonly Mood[] AllMoods = { Mood.Anxious, Mood.Curious, Mood.Angry };

        // 고르는 줄: 괴물 하나에 한 줄, 기분은 ←→로 바꾼다(곡이 있는 기분만).
        private readonly List<MonsterSpec> specs = new List<MonsterSpec>();
        private readonly List<Mood[]> moods = new List<Mood[]>();
        private int[] moodIndex = new int[0];
        private string[] rowText = new string[0];
        private UiRect[] rects = new UiRect[0];
        private int rectsForW, rectsForH;
        private string title, help, playHelp, lastResult;
        private string keyNav, keyConfirm, keyBack, actNav, actPlay, actBack;

        // 연주 중 상태 (ICalmView: CalmHud가 그대로 그린다)
        public CalmSession Session { get; private set; }
        public MonsterSpec CalmSpec { get; private set; }
        public Instrument CalmInstrument { get; private set; }
        /// <summary>노래 테스트는 늘 4줄 노트 길(줄 방식)이라 4키.</summary>
        public int CalmKeyCount { get { return 4; } }
        public double CalmNow { get { return CalmSound.JudgeNow; } }
        public float Elapsed { get { return Time.unscaledTime; } }
        public int LastLane { get; private set; } = -1;
        public float LastLaneAt { get; private set; } = -10;
        public Judgement LastJudgement { get; private set; }
        public double LastOffset { get; private set; }
        public float LastJudgeAt { get; private set; } = -10;
        private int scheduledLoops;
        private readonly SeededRandom random = new SeededRandom(1234);

        public override int ItemCount { get { return Session != null ? 0 : specs.Count; } }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return rects[index];
        }

        public override void OnOpen()
        {
            specs.Clear();
            moods.Clear();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var list = new List<Mood>();
                foreach (var m in AllMoods) if (CalmSongBook.Has(spec.Id, m)) list.Add(m);
                if (list.Count == 0) continue;
                specs.Add(spec);
                moods.Add(list.ToArray());
            }
            moodIndex = new int[specs.Count];
            for (int i = 0; i < specs.Count; i++)
            {
                // 처음에는 그 괴물이 실제 게임에서 시작하는 기분을 고른다.
                int start = System.Array.IndexOf(moods[i], specs[i].StartMood);
                moodIndex[i] = start < 0 ? 0 : start;
            }
            rowText = new string[specs.Count];
            // 일시정지(타이틀이 깔려 있음) 중에도 달래기 곡과 리듬 키가 돌게 한다. 닫을 때 되돌린다.
            AudioService.SetCalmPlaysWhilePaused(true);
            SetRhythmKeys(true);
            base.OnOpen();
        }

        public override void OnClose()
        {
            StopPlaying();
            AudioService.EndCalmFocus(); // 혹시 남은 달래기 상태도 풀어 타이틀 배경음악을 되돌린다
            AudioService.SetCalmPlaysWhilePaused(false);
            SetRhythmKeys(false);
        }

        private static void SetRhythmKeys(bool on)
        {
            // 일시정지 중에는 놀이 조작(Gameplay)이 통째로 꺼져 있다. 리듬 키만 따로 켠다.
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
            title = Loc.Get("dev.songtest.title");
            help = Loc.Get("dev.songtest.help");
            playHelp = Loc.Get("dev.songtest.play_help");
            keyNav = "↑↓ ←→";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actNav = Loc.Get("dev.songtest.pick");
            actPlay = Loc.Get("dev.songtest.play");
            actBack = Loc.Get("action.cancel");
            for (int i = 0; i < specs.Count; i++) RowText(i);
        }

        private void RowText(int i)
        {
            var m = moods[i][moodIndex[i]];
            var chart = CalmSongBook.Get(specs[i].Id, m);
            // 고를 때(키를 누를 때)만 만드는 글이라 매 프레임 할당이 아니다.
            rowText[i] = HintText.MonsterName(specs[i].Id) + "   ◀ " + HintText.MoodName(m) + " ▶   " + Mathf.RoundToInt((float)chart.Bpm) + " BPM";
        }

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == specs.Count && w == rectsForW && h == rectsForH) return;
            rectsForW = w;
            rectsForH = h;
            rects = MenuLayout.GridList(w, h, specs.Count, 70);
        }

        protected override void Step(int index, int direction)
        {
            if (index < 0 || index >= specs.Count) return;
            int n = moods[index].Length;
            if (n <= 1) { UiAudio.Play(UiSfx.Denied); return; }
            moodIndex[index] = (moodIndex[index] + direction + n) % n;
            RowText(index);
            UiAudio.Play(UiSfx.Move);
        }

        protected override void Activate(int index)
        {
            if (index < 0 || index >= specs.Count) return;
            UiAudio.Play(UiSfx.Confirm);
            StartPlaying(specs[index], moods[index][moodIndex[index]]);
        }

        // ---------- 연주 ----------

        private void StartPlaying(MonsterSpec spec, Mood mood)
        {
            CalmSpec = spec;
            CalmInstrument = spec.LikedInstrument;
            lastResult = null;
            // 시험용이라 동료·건물 보너스 없이, 첫 이틀 할인도 없는 날(5일째)로 연다.
            Session = new CalmSession(spec, CalmNow + 0.1, 5, 0, new AlertModifiers(), random, mood);
            scheduledLoops = 0;
            LastJudgeAt = -10;
            LastLaneAt = -10;
            // 연주하는 동안 타이틀 배경음악을 끄고 라비 곡만 들리게 한다(작업 규칙 2번).
            // 왜: 빼먹어서 배경음악과 라비 곡이 겹쳐 테마곡이 들리는지도 알 수 없었다(사용자 테스트).
            AudioService.BeginCalmFocus(null);
            ScheduleMusic();
        }

        private void StopPlaying()
        {
            if (Session == null) return;
            CalmSound.Current.StopMusic();
            AudioService.SetCalmHarmony(false);
            AudioService.EndCalmFocus(); // 끝나면 타이틀 배경음악을 다시 튼다
            Session = null;
        }

        private void ScheduleMusic()
        {
            var loops = Session.Loops;
            while (scheduledLoops < loops.Count)
            {
                var loop = loops[scheduledLoops];
                double at = System.Math.Max(CalmSound.ToDsp(loop.StartTime), AudioSettings.dspTime + 0.02);
                CalmSound.Current.ScheduleLoop(CalmSpec.Id, loop, at);
                scheduledLoops++;
            }
        }

        public override void Tick()
        {
            if (Session == null)
            {
                base.Tick();
                return;
            }
            if (GameInput.Cancel.WasPressedThisFrame())
            {
                UiAudio.Play(UiSfx.Back);
                lastResult = Loc.Get("dev.songtest.stopped");
                StopPlaying();
                return;
            }
            double now = CalmNow;
            var tick = Session.Tick(now);
            ScheduleMusic();
            if (tick.Misses > 0) Judge(Judgement.Miss, 0);
            if (tick.Failed || Session.IsFailed) { Finish(false); return; }

            int k = PressedLane();
            if (k < 0) return;
            LastLane = k;
            LastLaneAt = Elapsed;
            CalmSound.Current.PlayNote(CalmInstrument, CalmSpec.Id, Session.CurrentMood, k, MoodMelodies.Octave(Session.CurrentMood));
            bool wasHarmony = Session.IsHarmony;
            var o = Session.Play(k, now);
            if (o.Judgement != Judgement.Ignored) Judge(o.Judgement, o.Offset);
            if (wasHarmony != Session.IsHarmony) AudioService.SetCalmHarmony(Session.IsHarmony);
            if (o.Failed) { Finish(false); return; }
            if (o.Completed) Finish(true);
        }

        private static int PressedLane()
        {
            var keys = GameInput.Rhythm;
            if (keys == null) return -1;
            // 노래 테스트는 4줄이라 앞 네 키만 읽는다(5번부터는 6·8키 악기용).
            for (int i = 0; i < keys.Length && i < 4; i++)
                if (keys[i] != null && keys[i].WasPressedThisFrame()) return i;
            return -1;
        }

        private void Judge(Judgement j, double offset)
        {
            LastJudgement = j;
            LastOffset = offset;
            LastJudgeAt = Elapsed;
        }

        private void Finish(bool success)
        {
            var s = Session;
            var rank = CalmGrade.Rank(s.PerfectCount, s.GoodCount, s.MissCount);
            lastResult = Loc.Format(success ? "dev.songtest.result" : "dev.songtest.failed",
                HintText.MonsterName(CalmSpec.Id), rank, s.PerfectCount, s.GoodCount, s.MissCount, s.BestCombo);
            UiAudio.Play(success ? UiSfx.Confirm : UiSfx.Denied);
            // 실패·끝 처리 뒤에는 비워진 상태를 다시 쓰지 않는다(작업 규칙 2번).
            StopPlaying();
        }

        protected override void Back()
        {
            UiAudio.Play(UiSfx.Back);
            Root.Pop(this);
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            TitleBackdrop.Draw(w, h);
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            if (Session != null)
            {
                var view = GameRoot.Instance != null && GameRoot.Instance.View != null ? GameRoot.Instance.View.ScreenRect : new Rect(0, 0, Screen.width, Screen.height);
                CalmHud.DrawCalmView(this, view, Hud.UiScale);
                MenuDraw.Text(new UiRect(0, 8, w, 20), playHelp, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
                return;
            }

            EnsureRects();
            MenuDraw.Text(new UiRect(0, 16, w, 28), title, MenuDraw.Style(2, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Text(new UiRect(0, 44, w, 20), help, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            for (int i = 0; i < specs.Count; i++)
                MenuDraw.Item(rects[i], rowText[i], i == Selected, true, TextAnchor.MiddleCenter);
            if (lastResult != null && rects.Length > 0)
            {
                // 여러 열로 놓이면 마지막 칸이 맨 아래가 아니니, 가장 아래 칸 밑에 결과를 쓴다.
                int bottom = 0;
                for (int i = 0; i < rects.Length; i++) bottom = Mathf.Max(bottom, rects[i].Bottom);
                MenuDraw.Wrapped(new UiRect(w / 2 - 300, bottom + 10, 600, 40), lastResult, MenuDraw.AccentText);
            }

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
