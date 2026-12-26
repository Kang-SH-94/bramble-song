// 역할: 오늘의 노래 소리를 튼다. 하프 반주, 노래 가락, 둘째 목소리(화음이나 길을 벗어난 음) 세 줄기를 같은 시각에 시작해 끝까지 흘린다.
// 붙이는 곳: TodaySongStage가 노래할 때마다 하나 만들어 붙이고, 끝나면 End로 작게 줄이며 스스로 사라지게 한다.
// 왜: 누를 때마다 소리를 새로 틀면 노래가 끊긴다. 가락은 늘 정확한 박으로 흐르고, 놀이는 그 크기만 여닫는다.
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Settings;
using BrambleSong.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong.Audio
{
    public sealed class SingVoicePlayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("노래 전체 크기(배경음악 크기 설정에 곱한다)")] private float volume = 0.95f;
        [SerializeField, Tooltip("가락과 둘째 목소리가 커지고 작아지는 시간(초). 짧으면 딸깍 소리가 난다")] private float voiceFade = 0.04f;
        [SerializeField, Tooltip("둘째 목소리의 높이가 미끄러지는 시간(초)")] private float glide = 0.03f;

        private const double LeadSeconds = 0.3;  // 예약하고 울릴 때까지의 여유
        private const double SnapSeconds = 0.12; // 이보다 어긋나면 천천히 맞추지 않고 바로 맞춘다
        private const float FollowPerSecond = 5f;

        // 가장 나중에 만든 것. 시범 뒤 바로 직접 부르면 같은 소리를 이어 쓰니, 앞의 것이 사라지며 내리지 않게 견준다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static SingVoicePlayer newest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { newest = null; }

        private AudioSource back, voice, hold;
        private int holdMidi;
        private bool started, ending;
        private float master = 1f, endPerSecond = 1f;
        private float voiceWant, holdWant, semitone, semitoneWant;
        private double clock = -LeadSeconds;

        /// <summary>소리 파일의 흐른 자리(초). 0 = 시작 카운트 첫 박. 스피커에서 들리는 순간에 맞춘 값이라 화면과 판정이 그대로 쓴다.</summary>
        public double HeardSeconds { get { return clock - CalmSound.InputOffsetSeconds; } }
        public bool Started { get { return started; } }

        public static SingVoicePlayer Create(Transform parent, SongId id)
        {
            var go = new GameObject("SingVoice");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<SingVoicePlayer>();
            p.back = p.Source(SingVoiceBook.BackKey(id), false);
            p.voice = p.Source(SingVoiceBook.VoiceKey(id), false);
            p.hold = p.Source(SingVoiceBook.HoldKey(id), true);
            p.holdMidi = SingVoiceBook.HoldMidi(SingBook.Of(id));
            newest = p;
            return p;
        }

        private AudioSource Source(string key, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.clip = AudioService.ClipFor(key);
            if (s.clip != null && s.clip.loadState == AudioDataLoadState.Unloaded) s.clip.LoadAudioData();
            return s;
        }

        private static bool Loading(AudioSource s) { return s.clip != null && s.clip.loadState == AudioDataLoadState.Loading; }

        /// <summary>노래 가락을 들려줄지, 둘째 목소리가 부를 음(소수면 음 사이)과 크기(0~1).</summary>
        public void Sing(bool melody, double secondMidi, float secondVolume)
        {
            voiceWant = melody ? 1f : 0f;
            holdWant = secondVolume;
            semitoneWant = (float)(secondMidi - holdMidi);
            if (hold.volume <= 0.001f) semitone = semitoneWant; // 안 들릴 때는 미끄러지지 않고 바로 그 음에서 시작한다
        }

        /// <summary>작아지며 끝나고 스스로 사라진다.</summary>
        public void End(float seconds)
        {
            if (ending) return;
            ending = true;
            endPerSecond = 1f / Mathf.Max(0.02f, seconds);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (!started)
            {
                if (ending) { Destroy(gameObject); return; }
                // 다 읽히기 전에 예약하면 세 줄기의 시작이 서로 어긋난다.
                if (Loading(back) || Loading(voice) || Loading(hold) || PauseService.IsPaused) return;
                double at = AudioSettings.dspTime + LeadSeconds;
                if (back.clip != null) back.PlayScheduled(at);
                if (voice.clip != null) voice.PlayScheduled(at);
                if (hold.clip != null) hold.PlayScheduled(at);
                started = true;
                clock = -LeadSeconds;
            }
            // 창이 포커스를 잃으면 소리도 멈춘다(AudioListener.pause). 화면 시계도 같이 멈춰야 돌아왔을 때 박이 맞는다.
            else if (!PauseService.IsPaused) clock += dt;

            if (back.clip != null && back.isPlaying && back.timeSamples > 0)
            {
                // 소리가 실제로 있는 자리를 따라간다. 자리 값은 소리 버퍼마다 계단처럼 올라서 조금씩만 당긴다.
                double drift = (double)back.timeSamples / back.clip.frequency - clock;
                clock += System.Math.Abs(drift) > SnapSeconds ? drift : drift * Mathf.Min(1f, FollowPerSecond * dt);
            }

            if (ending) master = Mathf.MoveTowards(master, 0f, endPerSecond * dt);
            if (ending && master <= 0f) { Destroy(gameObject); return; }
            float all = volume * master * GameSettings.MusicGain, k = 1f - Mathf.Exp(-dt / voiceFade);
            back.volume = all;
            voice.volume = Mathf.Lerp(voice.volume, voiceWant * all, k);
            hold.volume = Mathf.Lerp(hold.volume, holdWant * all, k);
            semitone = Mathf.Lerp(semitone, semitoneWant, 1f - Mathf.Exp(-dt / glide));
            hold.pitch = Mathf.Pow(2f, semitone / 12f);
        }

        private void OnDestroy()
        {
            // 풀어 둔 소리는 한 곡에 몇 MB라 끝나면 바로 내린다.
            bool shared = newest != null && newest != this && newest.back.clip == back.clip;
            if (shared) return;
            Drop(back);
            Drop(voice);
        }

        private static void Drop(AudioSource s)
        {
            if (s == null || s.clip == null) return;
            var clip = s.clip;
            s.Stop();
            s.clip = null;
            AudioService.UnloadClip(clip);
        }
    }
}
