// 역할: 달래기 소리(악기 음, 배경 음악 예약, 효과음)를 내는 한곳.
// 붙이는 곳: 없음 (정적 도구). 소리 스레드의 AudioService가 Backend를 꽂으면 그쪽 소리를 쓰고,
// 없으면 아래 임시 합성음(작게, 귀가 편하게, 작업 규칙 10번)을 쓴다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public interface ICalmSoundBackend
    {
        /// <param name="note">0 도, 1 레, 2 미, 3 솔.</param>
        /// <param name="octave">불안한 괴물에게는 0.5(한 옥타브 아래).</param>
        void PlayNote(Instrument instrument, string speciesId, Mood mood, int note, double octave);

        /// <summary>배경 음악 한 바퀴를 소리 시계 dspTime에 맞춰 예약한다.</summary>
        void ScheduleLoop(string speciesId, LoopEvent loop, double dspTime);

        void StopMusic();

        /// <summary>효과음. 키: calm.perfect, calm.good, calm.miss, calm.harmony, calm.success, calm.fail, ui.blip, habitat.rustle, habitat.gather, habitat.windup(사나운 괴물 공격 예고)</summary>
        void PlaySfx(string key);
    }

    public static class CalmSound
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static ICalmSoundBackend Backend;

        /// <summary>
        /// 입력 지연 보정(초). 옵션의 "소리 지연 보정"(밀리초)을 그대로 쓴다. 양수면 소리가 늦게 들리는 기기:
        /// 판정 시계를 그만큼 늦추고, 음악은 진짜 소리 시계에 그대로 예약한다.
        /// </summary>
        public static double InputOffsetSeconds { get { return BrambleSong.Settings.GameSettings.AudioOffsetMs / 1000.0 + OutputLatencySeconds; } }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static double outputLatency = -1;

        /// <summary>
        /// 소리 장치 출력 지연 어림(초, AudioLatencyRules). 처음 한 번만 잰다(매 프레임 묻지 않게).
        /// 판정·화면 시계를 이만큼 늦춰, 화면 몸짓·박 소리·판정이 귀에 들리는 소리와 같은 순간이 되게 한다.
        /// </summary>
        public static double OutputLatencySeconds
        {
            get
            {
                if (!AudioLatencyRules.AutoEnabled) return 0;
                if (outputLatency < 0)
                {
                    int length, count;
                    AudioSettings.GetDSPBufferSize(out length, out count);
                    outputLatency = AudioLatencyRules.Estimate(length, count, AudioSettings.outputSampleRate);
                }
                return outputLatency;
            }
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static FallbackSynth fallback;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static StallProofClock clock = new StallProofClock();

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static SmoothClock smooth = new SmoothClock();

        /// <summary>
        /// 달래기 판정 시계(초) = 소리 시계 - 입력 보정. dspTime을 바로 읽지 않고 이것을 쓴다:
        /// 에디터에서 소리 장치가 바뀌면 dspTime이 멈춰 노트·준비 숫자·키 입력이 모두 멈춘 것처럼 보이기 때문이다(StallProofClock).
        /// 그 값은 소리 버퍼 단위로 계단처럼 올라 높은 프레임에서 노트가 끊겨 보이므로 고르게 편다(SmoothClock).
        /// </summary>
        public static double JudgeNow
        {
            get
            {
                double real = Time.realtimeSinceStartupAsDouble;
                return smooth.Sample(clock.Sample(AudioSettings.dspTime, real), real) - InputOffsetSeconds;
            }
        }

        /// <summary>
        /// 고르게 펴기 전 소리 시계(초, 입력 보정 없음). 음악 위치(timeSamples)와 견줄 때만 쓴다:
        /// 음악 위치도 같은 버퍼 계단으로 오르므로, 계단끼리 견줘야 어긋남이 흔들리지 않는다(BandMusicSync).
        /// </summary>
        public static double SoundBlockNow
        {
            get { return clock.Sample(AudioSettings.dspTime, Time.realtimeSinceStartupAsDouble); }
        }

        /// <summary>판정 시계로 정한 소리 시각(악보 바퀴 시작 등)을 실제 소리 장치 시각으로 바꾼다. 소리를 예약할 때 쓴다.</summary>
        public static double ToDsp(double judgeClockTime)
        {
            return clock.ToDsp(judgeClockTime);
        }

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Backend = null; // AudioCalmBackend가 BeforeSceneLoad에서 다시 꽂는다
            fallback = null; // 지난 Play의 임시 소리 오브젝트는 이미 지워졌다
            smooth = new SmoothClock();
            clock = new StallProofClock(); // 지난 Play에서 쌓인 멈춤 보정을 버린다
            outputLatency = -1; // 소리 장치 설정이 바뀌었을 수 있어 다시 잰다
        }

        public static ICalmSoundBackend Current
        {
            get
            {
                if (Backend != null) return Backend;
                if (fallback == null) fallback = new FallbackSynth();
                return fallback;
            }
        }

        /// <summary>소리 스레드 작업 전 임시 소리. 사인파·삼각파를 미리 만들어 둔다.</summary>
        private sealed class FallbackSynth : ICalmSoundBackend
        {
            private static readonly float[] Freq = { 261.63f, 293.66f, 329.63f, 392.0f };
            private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
            private readonly AudioSource oneShot;
            private readonly List<AudioSource> music = new List<AudioSource>();
            private readonly GameObject host;

            public FallbackSynth()
            {
                host = new GameObject("CalmSoundFallback");
                Object.DontDestroyOnLoad(host);
                oneShot = host.AddComponent<AudioSource>();
                oneShot.playOnAwake = false;
            }

            public void PlayNote(Instrument instrument, string speciesId, Mood mood, int note, double octave)
            {
                var key = "n" + (int)instrument + "_" + note + "_" + octave;
                AudioClip clip;
                if (!clips.TryGetValue(key, out clip))
                {
                    float f = Freq[Mathf.Clamp(note, 0, 3)] * (float)octave;
                    if (instrument == Instrument.Drum) f *= 0.25f;
                    float dur = instrument == Instrument.Harp ? 0.8f : instrument == Instrument.Drum ? 0.2f : 0.4f;
                    clip = Tone(key, f, dur, instrument == Instrument.Flute ? 0 : 1);
                    clips[key] = clip;
                }
                oneShot.PlayOneShot(clip, 0.35f * BrambleSong.Settings.GameSettings.SfxGain);
            }

            public void ScheduleLoop(string speciesId, LoopEvent loop, double dspTime)
            {
                // 박자 소리만: 한 박마다 낮은 톡, 첫 박은 조금 더 크게.
                var key = "loop_" + loop.Chart.Bpm + "_" + loop.Chart.LoopBeats;
                AudioClip clip;
                if (!clips.TryGetValue(key, out clip))
                {
                    int rate = AudioSettings.outputSampleRate;
                    int len = (int)(loop.Chart.LoopSeconds * rate);
                    var data = new float[len];
                    int beatLen = (int)(loop.Chart.SecondsPerBeat * rate);
                    for (int b = 0; b < loop.Chart.LoopBeats; b++)
                    {
                        float amp = b % 4 == 0 ? 0.22f : 0.12f;
                        for (int i = 0; i < rate / 12 && b * beatLen + i < len; i++)
                        {
                            float t = (float)i / rate;
                            data[b * beatLen + i] += amp * Mathf.Sin(2 * Mathf.PI * 110 * t) * Mathf.Exp(-t * 40);
                        }
                    }
                    clip = AudioClip.Create(key, len, 1, rate, false);
                    clip.SetData(data, 0);
                    clips[key] = clip;
                }
                var src = host.AddComponent<AudioSource>();
                src.clip = clip;
                src.volume = 0.6f * BrambleSong.Settings.GameSettings.MusicGain;
                src.PlayScheduled(dspTime);
                music.Add(src);
                // 다 쓴 소리 칸은 정리한다.
                for (int i = music.Count - 1; i >= 0; i--)
                {
                    if (music[i] != src && !music[i].isPlaying && music.Count > 3)
                    {
                        Object.Destroy(music[i]);
                        music.RemoveAt(i);
                    }
                }
            }

            public void StopMusic()
            {
                foreach (var m in music) if (m != null) Object.Destroy(m);
                music.Clear();
            }

            public void PlaySfx(string key)
            {
                AudioClip clip;
                if (!clips.TryGetValue("sfx_" + key, out clip))
                {
                    float f = key.EndsWith("miss") || key.EndsWith("fail") ? 140 : key.EndsWith("perfect") || key.EndsWith("success") ? 660 : 440;
                    clip = Tone("sfx_" + key, f, 0.15f, 0);
                    clips["sfx_" + key] = clip;
                }
                oneShot.PlayOneShot(clip, 0.2f * BrambleSong.Settings.GameSettings.SfxGain);
            }

            private static AudioClip Tone(string name, float freq, float seconds, int wave)
            {
                int rate = AudioSettings.outputSampleRate;
                int len = (int)(seconds * rate);
                var data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / rate;
                    float ph = freq * t;
                    float v = wave == 0 ? Mathf.Sin(2 * Mathf.PI * ph) : 1 - 4 * Mathf.Abs(ph - Mathf.Floor(ph + 0.5f));
                    float env = Mathf.Min(1, t * 80) * Mathf.Exp(-t * 6 / seconds);
                    data[i] = v * env * 0.5f;
                }
                var clip = AudioClip.Create(name, len, 1, rate, false);
                clip.SetData(data, 0);
                return clip;
            }
        }
    }
}
