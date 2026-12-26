// 역할: "박자 맞춰 보기". 일정한 박자 소리를 들려주고, 사람이 박자에 맞춰 누른 시각의 평균적인 어긋남으로 소리 지연 보정 값을 추천한다.
// 붙이는 곳: 없음 (옵션 화면 소리 탭이 띄운다).
// 시각은 공연·달래기 판정과 같은 소리 시계(CalmSound: 멈춤에 강한 시계)로 잰다. dspTime을 바로 쓰면 에디터에서 시계가 멈춰 값이 틀어졌다.
// 다른 리듬 게임처럼 16번 받아 앞 2번은 빼고 가운데 값을 쓴다. 흔들림이 크면(음감·손이 흔들림) 값을 믿지 않고 다시 하자고 한다.
// 누를 때마다 점으로 일찍(왼쪽)·늦게(오른쪽)를 보여 준다. 소리만 듣고 누르도록 박 점은 크기만 은은하게 바꾼다.
// 박자 소리는 코드로 만든 짧은 나무 두드림 소리다 (파일 없음, 저장하지 않음). 귀가 편하게 낮고 짧게 (작업 규칙 10번 소리).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public sealed class CalibrationScreen : MenuScreen
    {
        private const double BeatInterval = 0.6;  // 100 BPM
        private const double LeadIn = 1.2;        // 첫 박자까지 두 박 쉬기
        private const int BeatsToSchedule = 28; // 16번 누를 박 + 여유

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static AudioClip clickClip;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            clickClip = null;
        }

        private readonly List<double> deltas = new List<double>();
        private GameObject audioObject;
        private AudioSource[] sources;
        private double firstBeat;
        private int scheduled;
        private bool quietedMusic; // 이 창이 배경음악을 쉬게 했다
        private int? suggestion;
        private bool unsteady;     // 흔들림이 커서 다시 해야 함
        private double spreadMs;
        private double lastPressAt; // 마지막 누름(실제 시각). 손을 멈췄는지 본다
        private string title, help, result, countText, keyBack, actBack, keyConfirm, actApply, actKeep, actRetry, stopText, earlyText, lateText;
        private int countShown = -1;

        public override bool DrawsOverPrevious { get { return true; } }
        public override int ItemCount { get { return 0; } }
        public override UiRect ItemRect(int index) { return new UiRect(); }
        protected override void Activate(int index) { }

        public override void OnOpen()
        {
            if (clickClip == null) clickClip = BuildClick();
            audioObject = new GameObject("CalibrationClick");
            Object.DontDestroyOnLoad(audioObject);
            // 겹쳐 울려도 끊기지 않게 소스 둘을 번갈아 쓴다.
            sources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var s = audioObject.AddComponent<AudioSource>();
                s.clip = clickClip;
                s.playOnAwake = false;
                s.ignoreListenerPause = true; // 일시정지 중에도 들려야 한다
                s.volume = 0.5f * Mathf.Max(GameSettings.SfxGain, GameSettings.MusicGain); // 효과음을 꺼 둔 사람도 박은 들어야 잴 수 있다
                sources[i] = s;
            }
            // 일시정지 중이라도 소리 시계를 흐르게 한다. 멈춘 시계에서는 예약한 딸깍이 0.5초까지 일찍 울려 맞춤 값이 틀어졌다.
            PauseService.HoldAudioClock(true);
            // 박 소리만 들리게 배경음악을 쉰다(작업 규칙 2번). 공연 멈춤 메뉴에서 열었으면 이미 쉬는 중이라 건드리지 않는다.
            if (!AudioService.InCalmFocus)
            {
                AudioService.BeginCalmFocus(null);
                quietedMusic = true;
            }
            StartRun();
            base.OnOpen();
        }

        public override void OnClose()
        {
            PauseService.HoldAudioClock(false);
            if (quietedMusic) AudioService.EndCalmFocus();
            quietedMusic = false;
            if (audioObject != null) Object.Destroy(audioObject);
            // 한 번 열어 봤으면 첫 공연 전에 다시 띄우지 않는다(적용하지 않고 닫아도).
            if (!GameSettings.Data.CalibrationDone)
            {
                GameSettings.Data.CalibrationDone = true;
                GameSettings.Commit();
            }
        }

        /// <summary>소리 시계(초): 공연·달래기와 같은 시계. 박 예약도 이 시계로 정해 ToDsp로 바꾼다.</summary>
        private static double Now { get { return CalmSound.JudgeNow + CalmSound.InputOffsetSeconds; } }

        private void StartRun()
        {
            deltas.Clear();
            suggestion = null;
            unsteady = false;
            scheduled = 0;
            firstBeat = Now + LeadIn;
            ScheduleAhead();
            Refresh();
        }

        private void ScheduleAhead()
        {
            // 0.5초 앞까지만 예약한다 (멈추거나 닫을 때 남는 소리가 없게).
            double now = Now;
            while (scheduled < BeatsToSchedule && firstBeat + scheduled * BeatInterval < now + 0.5)
            {
                var s = sources[scheduled % 2];
                s.PlayScheduled(CalmSound.ToDsp(firstBeat + scheduled * BeatInterval));
                scheduled++;
            }
        }

        public override void Refresh()
        {
            title = Loc.Get("options.audio_offset.test");
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            help = Loc.Format("options.audio_offset.help", keyConfirm);
            keyBack = GameInput.KeyLabel(GameInput.Cancel);
            actBack = Loc.Get("action.cancel");
            actApply = Loc.Get("options.audio_offset.apply");
            actKeep = Loc.Get("options.audio_offset.keep");
            stopText = Loc.Get("options.audio_offset.stop");
            actRetry = Loc.Get("options.audio_offset.retry");
            earlyText = Loc.Get("options.audio_offset.early");
            lateText = Loc.Get("options.audio_offset.late");
            result = unsteady ? Loc.Format("options.audio_offset.unsteady", Mathf.RoundToInt((float)spreadMs), keyConfirm)
                : suggestion.HasValue && NewOffset == GameSettings.Data.AudioOffsetMs ? Loc.Format("options.audio_offset.same", AudioOffsetPick.Signed(NewOffset))
                : suggestion.HasValue ? Loc.Format("options.audio_offset.result", AudioOffsetPick.Signed(NewOffset), keyConfirm, AudioOffsetPick.Signed(GameSettings.Data.AudioOffsetMs)) + "  " + Loc.Format("options.audio_offset.spread", Mathf.RoundToInt((float)spreadMs))
                : string.Empty;
            countShown = -1;
        }

        /// <summary>적용하면 저장될 값. 잰 전체 지연을 그대로 보여 주면 적용 뒤 화면의 값과 달라 보여, 이 값을 적는다.</summary>
        private int NewOffset { get { return AudioLatencyRules.ResidualMs(suggestion.Value, CalmSound.OutputLatencySeconds); } }

        /// <summary>박을 따라 누르던 손을 멈췄는가. 그 전에는 결과·적용 안내 대신 "손을 멈춰 주세요"를 띄운다.</summary>
        private bool Rested { get { return CalibrationRules.HandsRested(Time.realtimeSinceStartupAsDouble, lastPressAt); } }

        public override void Tick()
        {
            if (GameInput.Cancel.WasPressedThisFrame()) { Back(); return; }

            bool pressed = GameInput.Confirm.WasPressedThisFrame();
            bool rested = Rested; // 이번 누름을 적기 전에 본다
            if (pressed) lastPressAt = Time.realtimeSinceStartupAsDouble;

            if (unsteady)
            {
                if (pressed && rested) { UiAudio.Play(UiSfx.Confirm); StartRun(); }
                return;
            }
            if (suggestion.HasValue)
            {
                if (pressed && rested)
                {
                    // 잰 값은 출력 지연까지 포함한 전체라, 달래기가 자동으로 더하는 지연(CalmSound.OutputLatencySeconds)을 빼고 나머지만 저장한다.
                    GameSettings.Data.AudioOffsetMs = NewOffset;
                    GameSettings.Commit();
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Pop(this);
                }
                return;
            }

            ScheduleAhead();
            if (pressed)
            {
                double now = Now;
                if (now > firstBeat - BeatInterval / 2)
                    deltas.Add(CalibrationRules.DeltaToNearestBeat(now, firstBeat, BeatInterval));
                if (deltas.Count >= CalibrationRules.TapsNeeded)
                {
                    var used = CalibrationRules.AfterWarmUp(deltas);
                    suggestion = CalibrationRules.Suggest(used);
                    spreadMs = CalibrationRules.SpreadMs(used);
                    foreach (var s in sources) s.Stop();
                    if (!suggestion.HasValue) { StartRun(); return; } // 너무 빗나갔으면 처음부터 다시
                    unsteady = spreadMs > CalibrationRules.MaxSpreadMs;
                    if (unsteady) suggestion = null;
                    Refresh();
                }
            }
            // 박자가 다 끝났는데 덜 눌렀으면 처음부터 다시
            if (!suggestion.HasValue && Now > firstBeat + BeatsToSchedule * BeatInterval + 0.5) StartRun();
        }

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var panel = new UiRect(w / 2 - 200, h / 2 - 100, 400, 200);
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 22), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Wrapped(new UiRect(panel.X + 14, panel.Y + 34, panel.W - 28, 34), help, MenuDraw.TextColor);

            // 박자 점: 박자마다 크게 부풀었다가 천천히 줄어든다 (번쩍이지 않게 크기만 바꾼다).
            double now = Now;
            float pulse = 0f;
            if (!suggestion.HasValue && !unsteady && now >= firstBeat)
            {
                double phase = ((now - firstBeat) % BeatInterval) / BeatInterval;
                pulse = Mathf.Clamp01(1f - (float)phase * 2.5f);
            }
            int r = 6 + Mathf.RoundToInt(pulse * 6);
            int cx = panel.X + panel.W / 2, cy = panel.Y + 86;
            MenuDraw.Fill(new UiRect(cx - r, cy - r + 1, r * 2, r * 2 - 2), MenuDraw.AccentText);
            MenuDraw.Fill(new UiRect(cx - r + 1, cy - r, r * 2 - 2, r * 2), MenuDraw.AccentText);

            if (deltas.Count != countShown)
            {
                countShown = deltas.Count;
                countText = countShown + " / " + CalibrationRules.TapsNeeded; // 누를 때만 새 글자
            }
            // 누른 점 줄: 가운데 = 박, 왼쪽 = 일찍, 오른쪽 = 늦게(±150ms). 앞 익히기 누름은 흐리게.
            int lineW = 300, lineY = panel.Y + 108;
            int lx = panel.X + (panel.W - lineW) / 2;
            MenuDraw.Fill(new UiRect(lx, lineY, lineW, 1), MenuDraw.DimTextColor);
            MenuDraw.Fill(new UiRect(cx, lineY - 6, 1, 13), MenuDraw.DimTextColor);
            for (int i = 0; i < deltas.Count; i++)
            {
                float f = Mathf.Clamp((float)(deltas[i] / 150.0), -1f, 1f);
                int dx = cx + Mathf.RoundToInt(f * lineW / 2);
                var c = i < CalibrationRules.WarmUpTaps ? MenuDraw.DimTextColor : MenuDraw.AccentText;
                MenuDraw.Fill(new UiRect(dx - 2, lineY - 2, 5, 5), c);
            }
            MenuDraw.Text(new UiRect(lx - 60, lineY - 8, 56, 16), earlyText, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.DimTextColor);
            MenuDraw.Text(new UiRect(lx + lineW + 4, lineY - 8, 56, 16), lateText, MenuDraw.Style(1, TextAnchor.MiddleLeft), MenuDraw.DimTextColor);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 120, panel.W, 20), countText, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            bool done = suggestion.HasValue || unsteady, rested = Rested;
            if (done)
                MenuDraw.Text(new UiRect(panel.X, panel.Y + 140, panel.W, 20), rested ? result : stopText, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);

            int x = panel.X + 14;
            if (suggestion.HasValue && rested) x = MenuDraw.KeyHint(x, panel.Bottom - 28, keyConfirm, actApply);
            else if (unsteady && rested) x = MenuDraw.KeyHint(x, panel.Bottom - 28, keyConfirm, actRetry);
            MenuDraw.KeyHint(x, panel.Bottom - 28, keyBack, suggestion.HasValue ? actKeep : actBack);
        }

        /// <summary>짧은 나무 두드림 소리: 낮은 사인파 두 개 + 빠르게 줄어드는 소리 크기. 날카로운 고음을 피한다.</summary>
        private static AudioClip BuildClick()
        {
            int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            int n = rate / 12; // 약 80ms
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-t * 55f);
                data[i] = env * (0.6f * Mathf.Sin(2 * Mathf.PI * 620f * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 310f * t)) * 0.6f;
            }
            var clip = AudioClip.Create("CalibrationClick", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
