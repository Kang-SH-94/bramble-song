// 역할: 하모니 밴드 공연 소리를 박에 맞춰 튼다. 편곡된 음 목록(BandArranger)을 조금씩 앞서 AudioService.ScheduleNote로 예약한다.
// 붙이는 곳: 직접 붙이지 않는다. 마을 화면(VillageScreen)이 시작할 때 자기 오브젝트에 하나 붙여 무대 창에 넘긴다.
// 왜 한꺼번에 예약하지 않나: 가락 음 소리 칸(AudioService의 PhraseVoices)이 정해져 있어서, 곡 전체(수백 음)를 미리 넣으면
//     앞서 넣은 음이 소리 칸을 빼앗겨 사라진다. 그래서 0.25초 앞까지만 예약한다(달래기 반주와 같은 방식).
// 완성곡(BandScoreBook)은 음을 하나씩 내지 않고 공연처럼 파트 갈래 소리를 함께 튼다. 무대에 선 라비 파트는 크게, 빈 파트는 작게
//     울려서 "지금 편성이 맡는 소리"를 들어 볼 수 있다(예전에는 완성곡도 옛 조합식 편곡으로 들려 공연과 다른 곡처럼 들렸다).
// 공연 동안은 배경음악을 끈다(작업 규칙: 미니게임 동안은 그 곡만 들리게 BeginCalmFocus/EndCalmFocus).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandConcertPlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("음을 몇 초 앞서 예약할지. 너무 크면 소리 칸이 모자라 음이 끊긴다")] private double lookAheadSeconds = 0.25;
        [SerializeField, Tooltip("공연 시작 전 잠깐 쉬는 시간(초). 버튼 소리와 첫 음이 겹치지 않게")] private double leadInSeconds = 0.6;
        [SerializeField, Tooltip("자리 불빛이 음을 낸 뒤 켜져 있는 칸 수")] private double litSteps = 1.0;
        [SerializeField, Tooltip("음 크기 배율(공연 반주와 같게). 1보다 크면 편곡 세기보다 크게 낸다(최대 1)")] private float gain = 1.3f;
        [SerializeField, Tooltip("완성곡 미리 듣기에서 무대에 라비가 없는 파트 갈래의 크기(0~1). 선 라비 파트는 1")] private float emptyPartLevel = 0.3f;

        private readonly List<BandNote> notes = new List<BandNote>();
        private int nextToSchedule, nextToLight;
        private double startDsp, stepSeconds;
        private double totalSteps;
        private readonly double[] seatLastStep = new double[BandRules.MaxSeats];
        private bool stems; // 완성곡: 갈래 소리로 튼다(음 예약 없음)
        private double firstStep; // 실제로 울리는 자리(BandSwing.Map)
        private bool fading; // 구간 끝: 갈래 소리를 줄이는 중
        private bool section; // 곡 일부만 트는 중(목장 합주)
        private bool waiting; // 완성곡 갈래를 뒤에서 푸는 중: 시작 시각을 아직 정하지 않았다
        private string[] stemKeys;
        private double lead; // 이번에 틀 때 첫 음 앞에 두는 틈(초)
        // 골라 듣기(연습 탭): 소리가 멈춰도 곡을 내리지 않고 붙들어 두는 중인지, 그 곡
        private bool kept;
        private BandSongId keptSong;
        private readonly float[] partLevel = new float[BandRules.PartCount];

        public bool Playing { get; private set; }
        /// <summary>곡을 뒤에서 푸는 중이라 아직 소리가 안 난다(골라 듣기 막대가 움직이는 선을 그리지 않게).</summary>
        public bool Loading { get { return Playing && waiting; } }
        /// <summary>방금 끝난 공연이 있으면 true. 무대 창이 결과를 알린 뒤 false로 돌린다.</summary>
        public bool JustFinished { get; set; }

        /// <summary>곡 안 지금 칸(시작 전이면 음수).</summary>
        public double CurrentStep { get { return Playing ? (AudioSettings.dspTime - startDsp) / stepSeconds : 0; } }

        /// <summary>곡 처음부터 흐른 시간(초). 가사 자막(SongLyricLine)이 읽는다.</summary>
        public double SongSeconds { get { return CurrentStep * stepSeconds; } }
        /// <summary>지금 트는 곡의 가사, 노래가 없거나 멈춰 있으면 null.</summary>
        public SongLyrics Lyrics { get { return Playing ? lyrics : null; } }
        private SongLyrics lyrics;

        /// <summary>0~1 진행.</summary>
        public float Progress { get { return Playing && totalSteps > firstStep ? Mathf.Clamp01((float)((CurrentStep - firstStep) / (totalSteps - firstStep))) : 0; } }

        /// <summary>이 자리 라비가 방금 음을 냈는지(무대 창에서 자리 카드를 반짝이게).</summary>
        public bool SeatLit(int seat)
        {
            if (!Playing || seat < 0 || seat >= seatLastStep.Length) return false;
            double now = CurrentStep;
            return now - seatLastStep[seat] < litSteps && now >= seatLastStep[seat];
        }

        public void Begin(BandSong song, List<BandNote> arranged)
        {
            Begin(song, arranged, null);
        }

        /// <summary>score가 있으면 완성곡: arranged는 자리 불빛용(무대 라비 파트 음, BandScoreBook.ToNotes), 소리는 갈래로.</summary>
        public void Begin(BandSong song, List<BandNote> arranged, BandScore score)
        {
            Begin(song, arranged, score, emptyPartLevel);
        }

        /// <summary>무대 창 미리 듣기: 꾸미기에서 끈 무대 반주 파트(mutedParts 비트)는 빼고 튼다.</summary>
        public void BeginPreview(BandSong song, List<BandNote> arranged, BandScore score, int mutedParts)
        {
            Begin(song, arranged, score, emptyPartLevel, 0, -1, mutedParts);
        }

        /// <summary>emptyLevel = 라비가 없는 파트 갈래 크기(목장 합주는 0: 모인 라비 소리만).</summary>
        public void Begin(BandSong song, List<BandNote> arranged, BandScore score, float emptyLevel)
        {
            Begin(song, arranged, score, emptyLevel, 0, -1);
        }

        /// <summary>
        /// 곡의 한 구간 [fromStep, toStep)만 튼다(toStep −1 = 끝까지). 완성곡이면 끝에서 갈래 소리를 짧게 줄여 닫는다.
        /// 왜: 목장 합주는 잠깐 듣는 일이라 완성곡 전체(1분 넘게)가 아니라 가 부분(8마디)만 튼다.
        /// </summary>
        public void Begin(BandSong song, List<BandNote> arranged, BandScore score, float emptyLevel, int fromStep, int toStep)
        {
            Begin(song, arranged, score, emptyLevel, fromStep, toStep, 0);
        }

        /// <summary>mutedParts: 꾸미기에서 끈 무대 반주 파트 비트(BandSongStyleRules.MutedMask). 라비가 없는 그 파트는 소리 0.</summary>
        public void Begin(BandSong song, List<BandNote> arranged, BandScore score, float emptyLevel, int fromStep, int toStep, int mutedParts)
        {
            Stop();
            notes.Clear();
            // 음 목록은 이미 실제 자리로 옮겨져 있다(BandSwing.Apply). 구간의 처음·끝도 같은 자리로 옮겨 견준다.
            double from = fromStep > 0 ? BandSwing.Map(fromStep, score) : 0;
            double to = BandSwing.Map(toStep >= 0 ? toStep : BandArranger.TotalSteps(song), score);
            foreach (var n in arranged)
                if (n.Step >= from - 1e-9 && (toStep < 0 || n.Step < to - 1e-9)) notes.Add(n);
            nextToSchedule = nextToLight = 0;
            stepSeconds = song.StepSeconds;
            totalSteps = to;
            firstStep = from;
            fading = false;
            section = toStep >= 0;
            for (int i = 0; i < seatLastStep.Length; i++) seatLastStep[i] = -100;
            AudioService.BeginCalmFocus(null); // 배경음악 끄기(공연 곡만 들리게)
            stems = score != null;
            lyrics = SongLyricSource.For(score);
            lead = leadInSeconds;
            SetStartFromNow();
            if (stems)
            {
                stemKeys = score.StemKeys;
                AudioService.PreloadBandStems(stemKeys); // 뒤에서 푼다. 다 풀리면 Update가 시각을 정하고 튼다
                for (int p = 0; p < BandRules.PartCount; p++)
                {
                    // 녹음 곡(노래가 있는 곡)은 한 파일이라 편성과 상관없이 그대로 튼다.
                    bool seated = score.IsRecording;
                    for (int i = 0; i < notes.Count && !seated; i++) seated = (int)notes[i].Part == p;
                    partLevel[p] = seated ? 1f : (mutedParts & (1 << p)) != 0 ? 0f : emptyLevel;
                }
            }
            waiting = stems;
            if (waiting && AudioService.BandStemsReady) StartStems(); // 이미 풀려 있으면(음악 플레이어가 듣던 곡) 바로
            Playing = true;
            JustFinished = false;
        }

        /// <summary>
        /// 골라 듣기: 곡 시각 fromSeconds부터 toSeconds까지 바로 튼다. 같은 곡을 다시 부르면 풀어 둔 소리를 그대로 써서 기다림 없이 자리만 옮긴다.
        /// 라비가 없는 파트도 줄이지 않는다(부분을 고르려면 노래가 또렷해야 한다). 다 쓰면 Stop을 불러 곡을 내린다.
        /// </summary>
        public void Listen(BandSong song, List<BandNote> arranged, BandScore score, double fromSeconds, double toSeconds)
        {
            bool same = kept && keptSong == song.Id;
            if (same) AudioService.StopPhrases();
            else Stop();
            stepSeconds = song.StepSeconds;
            firstStep = fromSeconds / stepSeconds;
            totalSteps = toSeconds / stepSeconds;
            notes.Clear();
            foreach (var n in arranged)
                if (n.Step >= firstStep - 1e-9 && n.Step < totalSteps - 1e-9) notes.Add(n);
            nextToSchedule = nextToLight = 0;
            for (int i = 0; i < seatLastStep.Length; i++) seatLastStep[i] = -100;
            fading = false;
            section = toSeconds < BandPracticeRange.SecondsOf(song) - 0.05;
            stems = score != null;
            lyrics = SongLyricSource.For(score);
            lead = ListenLeadSeconds;
            SetStartFromNow();
            if (!same) AudioService.BeginCalmFocus(null);
            if (stems)
            {
                stemKeys = score.StemKeys;
                if (!same) AudioService.PreloadBandStems(stemKeys);
                for (int p = 0; p < BandRules.PartCount; p++) partLevel[p] = 1f;
            }
            kept = true;
            keptSong = song.Id;
            waiting = stems;
            if (waiting && AudioService.BandStemsReady) StartStems();
            Playing = true;
            JustFinished = false;
        }

        /// <summary>골라 듣기 소리만 멈춘다. 곡은 붙들어 둔다(바로 다시 들을 수 있게). 골라 듣기가 아니면 Stop과 같다.</summary>
        public void Hush()
        {
            if (!kept) { Stop(); return; }
            Playing = false;
            AudioService.StopPhrases();
            AudioService.HushBandStems();
        }

        private const double ListenLeadSeconds = 0.08;

        // 지금부터 준비 시간 뒤가 구간 첫 칸이 되게 시계를 맞춘다. 갈래를 푸는 동안은 매 프레임 불러 시계를 세워 둔다.
        private void SetStartFromNow()
        {
            startDsp = AudioSettings.dspTime + lead - firstStep * stepSeconds;
        }

        private void StartStems()
        {
            waiting = false;
            SetStartFromNow();
            AudioService.ScheduleBandStems(stemKeys, startDsp + firstStep * stepSeconds, 1f, firstStep * stepSeconds, 1f);
            for (int p = 0; p < BandRules.PartCount; p++) AudioService.SetBandStemVolume(p, partLevel[p]);
        }

        /// <summary>공연을 멈춘다(창을 닫거나 화면을 떠날 때). 예약된 음도 지운다.</summary>
        public void Stop()
        {
            if (!Playing && !kept) return;
            Playing = false;
            kept = false;
            AudioService.StopPhrases();
            if (stems) AudioService.StopBandStems();
            AudioService.EndCalmFocus();
        }

        private void Update()
        {
            if (!Playing) return;
            if (waiting)
            {
                if (AudioService.BandStemsReady) StartStems();
                else SetStartFromNow();
                return;
            }
            double now = AudioSettings.dspTime;
            double until = now + lookAheadSeconds;
            while (nextToSchedule < notes.Count)
            {
                var n = notes[nextToSchedule];
                double at = startDsp + n.Step * stepSeconds;
                if (at > until) break;
                // 길이대로 긴 음 파일로 울린다(짧은 음 파일만 쓰면 화음·베이스가 0.3초 만에 끊겨 반주가 비어 들린다).
                if (at >= now - 0.02 && !stems)
                {
                    if (n.IsCue) AudioService.ScheduleTone(n.CueTone, n.Midi, at, Mathf.Clamp01(n.Velocity * gain));
                    else AudioService.ScheduleNote(n.Tone, n.Midi, at, Mathf.Clamp01(n.Velocity * gain), n.Length * stepSeconds);
                }
                nextToSchedule++;
            }
            double step = (now - startDsp) / stepSeconds;
            while (nextToLight < notes.Count && notes[nextToLight].Step <= step)
            {
                var n = notes[nextToLight];
                if (n.Seat >= 0 && n.Seat < seatLastStep.Length) seatLastStep[n.Seat] = n.Step;
                nextToLight++;
            }
            // 구간으로 자른 완성곡: 구간 끝에서 갈래를 짧게 줄여(뚝 끊기지 않게) 닫는다.
            if (stems && section && !fading && step >= totalSteps)
            {
                fading = true;
                for (int p = 0; p < BandRules.PartCount; p++) AudioService.SetBandStemVolume(p, 0f);
            }
            // 끝맺음 화음이 울릴 시간을 조금 두고 끝낸다. 완성곡 전체면 마지막 화음(4박 = 8칸)이 다 울린 뒤.
            if (step > totalSteps + (stems && !section ? 8 : 2))
            {
                if (kept) { Hush(); return; }
                Playing = false;
                JustFinished = true;
                if (stems) AudioService.StopBandStems();
                AudioService.EndCalmFocus();
            }
        }

        private void OnDestroy()
        {
            // 화면을 떠날 때: 공연 중이었으면 배경음악 미룸만 풀고 다시 틀지는 않는다(다음 화면이 자기 곡을 튼다).
            if (Playing || kept)
            {
                Playing = kept = false;
                AudioService.StopPhrases();
                if (stems) AudioService.StopBandStems();
                AudioService.EndCalmFocus(false);
            }
        }
    }
}
