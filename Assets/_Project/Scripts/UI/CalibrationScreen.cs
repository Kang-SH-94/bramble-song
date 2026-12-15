// 역할: "박자 맞춰 보기". 일정한 박자 소리를 들려주고, 사람이 박자에 맞춰 누른 시각의 평균적인 어긋남으로 소리 지연 보정 값을 추천한다.
// 붙이는 곳: 없음 (옵션 화면 소리 탭이 띄운다).
// 시각은 AudioSettings.dspTime(소리 장치 시계)으로 잰다. 달래기 리듬 판정도 같은 시계를 쓰므로 둘이 맞는다.
// 박자 소리는 코드로 만든 짧은 나무 두드림 소리다 (파일 없음, 저장하지 않음). 귀가 편하게 낮고 짧게 (작업 규칙 10번 소리).
using System.Collections.Generic;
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
        private const int BeatsToSchedule = 24;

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
        private int? suggestion;
        private string title, help, result, countText, keyBack, actBack, keyConfirm, actApply;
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
                s.volume = 0.5f * GameSettings.SfxGain;
                sources[i] = s;
            }
            StartRun();
            base.OnOpen();
        }

        public override void OnClose()
        {
            if (audioObject != null) Object.Destroy(audioObject);
        }

        private void StartRun()
        {
            deltas.Clear();
            suggestion = null;
            scheduled = 0;
            firstBeat = AudioSettings.dspTime + LeadIn;
            ScheduleAhead();
            Refresh();
        }

        private void ScheduleAhead()
        {
            // 0.5초 앞까지만 예약한다 (멈추거나 닫을 때 남는 소리가 없게).
            double now = AudioSettings.dspTime;
            while (scheduled < BeatsToSchedule && firstBeat + scheduled * BeatInterval < now + 0.5)
            {
                var s = sources[scheduled % 2];
                s.PlayScheduled(firstBeat + scheduled * BeatInterval);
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
            result = suggestion.HasValue ? Loc.Format("options.audio_offset.result", Signed(suggestion.Value), keyConfirm) : string.Empty;
            countShown = -1;
        }

        private static string Signed(int v)
        {
            return v > 0 ? "+" + v : v.ToString();
        }

        public override void Tick()
        {
            if (GameInput.Cancel.WasPressedThisFrame()) { Back(); return; }

            if (suggestion.HasValue)
            {
                if (GameInput.Confirm.WasPressedThisFrame())
                {
                    // 잰 값은 출력 지연까지 포함한 전체라, 달래기가 자동으로 더하는 지연(CalmSound.OutputLatencySeconds)을 빼고 나머지만 저장한다.
                    GameSettings.Data.AudioOffsetMs = AudioLatencyRules.ResidualMs(suggestion.Value, CalmSound.OutputLatencySeconds);
                    GameSettings.Commit();
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Pop(this);
                }
                return;
            }

            ScheduleAhead();
            if (GameInput.Confirm.WasPressedThisFrame())
            {
                double now = AudioSettings.dspTime;
                if (now > firstBeat - BeatInterval / 2)
                    deltas.Add(CalibrationRules.DeltaToNearestBeat(now, firstBeat, BeatInterval));
                if (deltas.Count >= CalibrationRules.PressesNeeded)
                {
                    suggestion = CalibrationRules.Suggest(deltas);
                    foreach (var s in sources) s.Stop();
                    if (!suggestion.HasValue) { StartRun(); return; } // 너무 빗나갔으면 처음부터 다시
                    Refresh();
                }
            }
            // 박자가 다 끝났는데 덜 눌렀으면 처음부터 다시
            if (!suggestion.HasValue && AudioSettings.dspTime > firstBeat + BeatsToSchedule * BeatInterval + 0.5) StartRun();
        }

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var panel = new UiRect(w / 2 - 200, h / 2 - 90, 400, 180);
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 8, panel.W, 22), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            MenuDraw.Wrapped(new UiRect(panel.X + 14, panel.Y + 34, panel.W - 28, 34), help, MenuDraw.TextColor);

            // 박자 점: 박자마다 크게 부풀었다가 천천히 줄어든다 (번쩍이지 않게 크기만 바꾼다).
            double now = AudioSettings.dspTime;
            float pulse = 0f;
            if (!suggestion.HasValue && now >= firstBeat)
            {
                double phase = ((now - firstBeat) % BeatInterval) / BeatInterval;
                pulse = Mathf.Clamp01(1f - (float)phase * 2.5f);
            }
            int r = 6 + Mathf.RoundToInt(pulse * 6);
            int cx = panel.X + panel.W / 2, cy = panel.Y + 96;
            MenuDraw.Fill(new UiRect(cx - r, cy - r + 1, r * 2, r * 2 - 2), MenuDraw.AccentText);
            MenuDraw.Fill(new UiRect(cx - r + 1, cy - r, r * 2 - 2, r * 2), MenuDraw.AccentText);

            if (deltas.Count != countShown)
            {
                countShown = deltas.Count;
                countText = countShown + " / " + CalibrationRules.PressesNeeded; // 누를 때만 새 글자
            }
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 116, panel.W, 20), countText, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
            if (suggestion.HasValue)
                MenuDraw.Text(new UiRect(panel.X, panel.Y + 136, panel.W, 20), result, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);

            int x = panel.X + 14;
            if (suggestion.HasValue) x = MenuDraw.KeyHint(x, panel.Bottom - 28, keyConfirm, actApply);
            MenuDraw.KeyHint(x, panel.Bottom - 28, keyBack, actBack);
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
