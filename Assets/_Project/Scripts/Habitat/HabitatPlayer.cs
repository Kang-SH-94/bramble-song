// 역할: 서식지에서 목동이 악기를 꺼내 "가락 토막"을 부는 것을 맡는다. 연주 자세(꺼내기·넣기), 악기 바꾸기(Q),
//       토막 소리 내기(반 박에 맞춰, 서식지 화음에서 음을 고름), 최근 토막 기억(악보 곡 알아보기용),
//       동료·돌이 부르는 토막 소리.
// 붙이는 곳: 없음. HabitatController가 Begin에서 만들고(평범한 클래스) 키를 누를 때 Play를 부른다.
// 소리: 음악 스레드의 PhraseBook.Render(악기마다 다른 리듬·꾸밈)로 음 목록을 받아 AudioService.ScheduleNote로 예약한다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatPlayer
    {
        /// <summary>악기를 꺼내 들고 있는지. 들고 있는 동안은 걷지 않고 리듬 키가 토막이 된다(D가 이동 키와 겹쳐서).</summary>
        public bool Raised { get; private set; }
        public Instrument Instrument { get; private set; }
        /// <summary>마지막으로 분 토막과 그 시각(게임 시간). 글자 화면이 그 칸을 밝힌다.</summary>
        public PhraseKind LastPhrase { get; private set; }
        /// <summary>방금 분 토막이 시작되는 박(반주 첫 박부터 센 위치). 숨은 라비 이어 불기를 박으로 센다.</summary>
        public double LastStartBeat { get; private set; }
        public float LastAt { get; private set; } = -10;
        /// <summary>마지막 토막이 울리기 시작하는 소리 시각(dspTime). 동료가 이 박에 맞춰 따라 부른다(CompanionMusic).</summary>
        public double LastStartDsp { get; private set; }
        /// <summary>최근 토막(오래된 것부터, 최대 RecentMax개). 악보 곡을 알아보는 데 쓴다.</summary>
        public readonly List<PhraseKind> Recent = new List<PhraseKind>(RecentMax + 1);
        public const int RecentMax = 6;

        // 토막 음을 받을 배열은 한 번만 만든다(키를 누를 때 메모리를 새로 쓰지 않게, 작업 규칙 1번).
        private readonly PhraseNote[] buffer = new PhraseNote[PhraseBook.MaxNotes];
        private readonly ChordSpan[] chords;
        private readonly HabitatBacking backing;
        private double busyUntil;
        // 박자 시계: anchor(소리 시계 초)가 반주 첫 박. 악기를 꺼낼 때마다 다음 반 박으로 새로 잡고 반주를 그때부터 튼다.
        private double anchor;
        private double nextLoopAt;
        // 다음에 예약할 길잡이 북 박 번호(anchor부터 센다).
        private long nextGuideBeat;

        /// <summary>한 박(초). 서식지 반주의 빠르기를 따른다(빈터 84, 샘가 72, 늪 70, 동굴 60 BPM).</summary>
        public double SecondsPerBeat { get { return 60.0 / backing.Bpm; } }

        public HabitatPlayer(HabitatId habitat, SaveData save)
        {
            backing = HabitatBackingBook.Get(habitat);
            chords = PhraseBook.ChordsPerBeat(backing.Chords);
            Instrument = save.OwnedInstruments.Count > 0 ? save.OwnedInstruments[0] : Instrument.Flute;
        }

        private static double Now { get { return AudioSettings.dspTime; } }

        /// <summary>악기를 꺼낸다. 서식지 배경음악을 줄이고 조용한 반주를 다음 반 박부터 튼다(부르는 쪽이 배경음악을 멈춘다).</summary>
        public void Raise(SaveData save)
        {
            Raised = true;
            if (!save.OwnedInstruments.Contains(Instrument) && save.OwnedInstruments.Count > 0) Instrument = save.OwnedInstruments[0];
            StartClock();
        }

        /// <summary>박자 시계와 반주를 처음부터 다시 시작한다.</summary>
        private void StartClock()
        {
            Quiet = false;
            anchor = Now + 0.15;
            nextLoopAt = anchor;
            nextGuideBeat = 0;
            busyUntil = 0;
            Tick();
        }

        /// <summary>부름 곡이 흐르는 동안인지: 반주와 길잡이 북을 쉰다(곡 둘이 겹쳐 울리지 않게).</summary>
        public bool Quiet { get; private set; }

        /// <summary>반주와 북을 멈춘다. 가락 키를 치면(Play) 다시 시작한다.</summary>
        public void Hush()
        {
            Quiet = true;
            AudioService.StopCalm(0.4f);
        }

        /// <summary>든 악기를 바꾼다(부르기에서 악기와 소리를 함께 고를 때).</summary>
        public void Take(Instrument instrument)
        {
            Instrument = instrument;
            Recent.Clear(); // 악보 곡은 한 악기로 이어 불어야 한다
        }

        public void Lower()
        {
            Raised = false;
            Recent.Clear();
            AudioService.StopCalm(0.8f);
        }

        /// <summary>매 프레임(연주 자세일 때): 반주 다음 바퀴를 끝나기 조금 전에 미리 예약한다.</summary>
        public void Tick()
        {
            if (!Raised || Quiet) return;
            ScheduleGuide();
            if (Now < nextLoopAt - 1.0) return;
            AudioService.ScheduleBackingLoop(backing.Key, nextLoopAt);
            nextLoopAt += backing.LoopSeconds;
        }

        /// <summary>
        /// 가이드 리듬: 반주(화음만)에 조용한 북 박을 얹어 박을 느끼게 한다. 조금 앞서 한 박씩 예약한다.
        /// 프레임이 오래 멈췄다 돌아오면 지난 박은 건너뛴다(한꺼번에 몰아 울리지 않게).
        /// </summary>
        private void ScheduleGuide()
        {
            if (!BeatGuideRules.Enabled) return;
            double spb = SecondsPerBeat;
            double now = Now;
            while (anchor + nextGuideBeat * spb < now + BeatGuideRules.LookAheadSeconds)
            {
                double t = anchor + nextGuideBeat * spb;
                if (t >= now - 0.02)
                    AudioService.ScheduleNote(Instrument.Drum, BeatGuideRules.MidiFor(nextGuideBeat), t, BeatGuideRules.VolumeFor(nextGuideBeat));
                nextGuideBeat++;
            }
        }

        /// <summary>반주 첫 박부터 센 지금 박 위치(소수). 화면 박 점이 쓴다. 악기를 안 들었으면 -1.</summary>
        public double BeatPosition { get { return Raised ? (Now - anchor) / SecondsPerBeat : -1; } }

        /// <summary>목동이 분 토막이 지금 울리는지.</summary>
        public bool PhraseSounding { get { double now = Now; return Raised && now >= LastStartDsp && now < busyUntil; } }

        /// <summary>지금 누르면 토막이 시작될 박 위치(반 박에 맞춤, 앞 토막이 울리면 그 뒤).</summary>
        public double NextStartBeat
        {
            get
            {
                double start = System.Math.Max(NextHalfBeat(Now + 0.03), busyUntil);
                return (start - anchor) / SecondsPerBeat;
            }
        }

        /// <summary>지금 이후 첫 반 박(anchor 기준). 누른 순간이 아니라 박에 맞춰 시작해야 음악처럼 들린다.</summary>
        private double NextHalfBeat(double t)
        {
            double half = SecondsPerBeat / 2;
            return anchor + System.Math.Ceiling((t - anchor) / half - 1e-6) * half;
        }

        /// <summary>가진 악기 중 다음 것으로(Q). 바뀌었으면 true.</summary>
        public bool Cycle(SaveData save)
        {
            var owned = save.OwnedInstruments;
            if (owned.Count < 2) return false;
            int i = owned.IndexOf(Instrument);
            Instrument = owned[(i + 1) % owned.Count];
            Recent.Clear(); // 악보 곡은 한 악기로 이어 불어야 한다
            return true;
        }

        /// <summary>지금 토막을 더 받을 수 있는지(울리는 토막 뒤에 한 토막까지만 줄 선다, HabitatPhraseBook.AcceptsPhrase).</summary>
        public bool CanQueuePhrase { get { return HabitatPhraseBook.AcceptsPhrase(busyUntil - Now, PhraseSeconds, SecondsPerBeat / 2); } }

        /// <summary>목동이 토막 하나를 분다. 다음 반 박(앞 토막이 아직 울리면 그 뒤)부터 소리가 난다.</summary>
        public void Play(PhraseKind kind, float gameTime)
        {
            if (Quiet) StartClock();
            double start = System.Math.Max(NextHalfBeat(Now + 0.03), busyUntil);
            Emit(kind, Instrument, backing.BaseMidi, start, HabitatPhraseBook.PlayerVolume);
            LastStartDsp = start;
            busyUntil = start + HabitatPhraseBook.PhraseBeats * SecondsPerBeat;
            LastStartBeat = (start - anchor) / SecondsPerBeat;
            LastPhrase = kind;
            LastAt = gameTime;
            Recent.Add(kind);
            if (Recent.Count > RecentMax) Recent.RemoveAt(0);
        }

        /// <summary>
        /// 동료·노래하는 돌이 토막을 부른다. 목동 악기와 헷갈리지 않게 하프 소리로 한 옥타브 위에서, 목동 악기보다 작게(HabitatPhraseBook.EchoVoiceVolume).
        /// delayBeats 뒤 반 박에 맞춰 시작한다. 시작까지 남은 초를 돌려준다.
        /// </summary>
        public double Voice(PhraseKind kind, double delayBeats)
        {
            double start = NextHalfBeat(Now + 0.03) + delayBeats * SecondsPerBeat;
            Emit(kind, Instrument.Harp, backing.BaseMidi + 12, start, HabitatPhraseBook.EchoVoiceVolume);
            return start - Now;
        }

        private void Emit(PhraseKind kind, Instrument inst, int baseMidi, double start, float volume)
        {
            // 반주 첫 박(anchor)부터 센 박 위치로 그때 반주가 치는 화음을 고른다(토막 음이 반주와 어울리게).
            double beat = (start - anchor) / SecondsPerBeat;
            var chord = PhraseBook.ChordAt(chords, beat);
            int n = PhraseBook.Render(kind, inst, chord, baseMidi, backing.StepSeconds, buffer);
            // 음 길이를 토막 칸(2박)과 반 박 칸에 맞추고, 그 길이에서 끊어 울린다(박과 따로 놀지 않게).
            HabitatPhraseFit.Fit(buffer, n, backing.StepSeconds, PhraseSeconds);
            for (int i = 0; i < n; i++)
            {
                if (buffer[i].Length <= 0) continue;
                AudioService.ScheduleNoteCut(inst, buffer[i].Midi, start + buffer[i].Offset, buffer[i].Velocity * volume, buffer[i].Length);
            }
        }

        /// <summary>서식지를 떠나거나 달래기를 시작할 때 예약된 음을 멈춘다.</summary>
        public void Silence()
        {
            AudioService.StopPhrases();
            busyUntil = 0;
        }

        /// <summary>토막 길이(초): 부르는 쪽이 "다 불렀다"를 셀 때 쓴다.</summary>
        public double PhraseSeconds { get { return HabitatPhraseBook.PhraseBeats * SecondsPerBeat; } }
    }
}
