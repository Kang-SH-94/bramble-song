// 역할: 게임의 모든 소리 재생 창구(배경음악, 달래기 반주 예약, 플레이어 악기 음, 효과음, 환경음).
// 붙이는 곳: 직접 붙이지 않는다. Play를 누르면 스스로 하나 만들어진다(RuntimeInitializeOnLoadMethod).
// 다른 코드는 정적 함수만 부른다. 예: AudioService.PlaySfx(SoundKeys.UiConfirm); AudioService.PlayMusic(SoundKeys.MusicVillage);
// 소리 파일은 에디터 메뉴(Bramble Song → 소리 다시 만들기)가 Audio/Generated/Resources/Sound에 만든다. 없으면 경고 한 번만 찍고 조용히 넘어간다.
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Settings;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Audio
{
    public sealed class AudioService : MonoBehaviour
    {
        private const int SfxVoices = 14;
        // 세기 박 4개 + 몸짓 울음(엇박·길게 하는 몸짓의 되울음)이 한꺼번에 예약돼도 앞 소리를 빼앗지 않게 넉넉히.
        private const int ScheduledVoices = VoiceStealRules.ScheduledVoices;
        // 가락 토막 음은 한 토막에 최대 12음, 앞 토막 꼬리와 겹칠 수 있어 넉넉히 둔다.
        private const int PhraseVoices = 24;
        // 같은 효과음이 이 시간 안에 또 오면 무시한다. 여러 개가 겹쳐 갑자기 커지는 것을 막는다(소리 규칙).
        private const float SameSfxCooldown = 0.045f;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static AudioService instance;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool shuttingDown;

        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly HashSet<string> missing = new HashSet<string>();
        // 게임 안에서 그린 소리(공연 꾸미기 갈래). 파일에서 읽은 소리가 아니라 내리기(UnloadAudioData)를 하면 안 된다.
        private readonly HashSet<string> runtimeKeys = new HashSet<string>();
        private readonly Dictionary<string, float> lastSfxTime = new Dictionary<string, float>();
        // 악기 음 키 글자를 미리 만들어 둔다. 키를 누를 때마다 글자를 합치면 메모리를 새로 쓴다(성능 규칙).
        private readonly Dictionary<int, string>[] noteKeys = { new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>() };
        // 2단계(전자)·3단계(신시) 악기 음 키. 단계마다 따로 둔다(매번 문자열을 만들지 않게).
        private readonly Dictionary<int, string>[] electricNoteKeys = { new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>() };
        private readonly Dictionary<int, string>[] synthNoteKeys = { new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>() };

        /// <summary>
        /// 악기 버전(1 나무, 2 전자, 3 신시사이저 = 소리)을 알려 주는 함수. GameRoot가 저장을 읽은 뒤 넣는다.
        /// 공방 창에서 고른 버전(InstrumentVersionRules.Current)이고, 키 수(다듬기)와는 따로다. 음색은 CalmSongBook.PlayerVoice. 없으면 모두 나무로 본다.
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics에서 직접 되돌린다
        public static System.Func<Instrument, int> InstrumentVersion;

        private static int Tier(Instrument instrument)
        {
            var f = InstrumentVersion;
            return f != null && CalmSongBook.HasElectricTone(instrument) ? CalmSongBook.ToneTier(f(instrument)) : 1;
        }
        // 달래기 장식 소리(CalmTone) 키도 같은 까닭으로 미리 만들어 둔다. 칸 = CalmTone 번호.
        private readonly Dictionary<int, string>[] toneKeys = { new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>(), new Dictionary<int, string>() };

        private AudioSource[] music;
        private int activeMusic;
        private string currentMusicKey;
        private readonly float[] musicFade = new float[2];
        private readonly float[] musicFadeTarget = new float[2];
        private readonly float[] musicFadeSpeed = new float[2];

        private AudioSource[] ambience;
        private string currentAmbienceKey;
        private string currentWeatherKey;
        private readonly float[] ambFade = new float[2];
        private readonly float[] ambTarget = new float[2];

        private AudioSource[] sfx;
        private int nextSfx;

        // 달래기: 반주 둘, 어울림 겹 둘을 번갈아 예약해서 바퀴가 이음매 없이 이어진다.
        private AudioSource[] calmBacking;
        private AudioSource[] calmHarmony;
        private int nextCalm;
        private float calmHarmonyLevel;
        private float calmHarmonyTarget;
        private float calmLevel = 1f;
        private float calmTarget = 1f;
        // 달래기 반주 바닥 음량(0~1). 몸짓 방식은 라비 부름 가락이 반주에 묻히지 않게 반주를 줄인다(SetCalmBedGain).
        private float calmBed = 1f;

        private AudioSource[] scheduled;
        private int nextScheduled;
        // 예약 효과음 자리마다 시작·끝 소리 시각(VoiceStealRules: 아직 안 울린 예약 효과음을 빼앗지 않게).
        private double[] scheduledStart, scheduledUntil;

        // 공연 완성곡 갈래(파트마다 하나, BandPart 번호 순). 같은 dspTime에 함께 시작해 한 곡처럼 들린다.
        private AudioSource[] bandStems;
        private readonly float[] stemLevel = new float[5];
        private readonly float[] stemTarget = new float[5];
        private const float StemQuickFade = 6f; // 1초에 바뀌는 음량. 0.15초쯤에 다 바뀐다
        private float stemFadeSpeed = StemQuickFade;

        // 음악 플레이어(MusicPlayer) 곡. 공연 갈래와 자리를 나눠야 공연·미리 듣기가 플레이어 곡을 빼앗지 않는다.
        // 일시정지 메뉴에서도 배경음악처럼 이어지게 ignoreListenerPause를 켠다(그래서 SetCalmPlaysWhilePaused에는 넣지 않는다).
        private AudioSource[] songStems;
        private readonly List<AudioClip> unloadLater = new List<AudioClip>(8); // 푸는 중에 그만둔 곡: 다 풀리면 내린다
        private float songLevel, songTarget, songSpeed = 1f;
        // 플레이어가 곡을 트는 동안 배경음악을 줄이는 배율(1 = 그대로, 0 = 안 들림). 배경음악은 멈추지 않고 소리만 줄여
        // 화면이 바뀌며 곡을 바꿔도(PlayMusic) 그대로 따라가고, 플레이어를 끄면 지금 화면의 곡이 바로 나온다.
        private float musicDuck = 1f, musicDuckTarget = 1f;
        private float storyLevel = 1f, storyTarget = 1f; // 이야기 대화 동안 줄인 크기(SetStoryLevel)

        private AudioSource[] phraseVoices;
        private int nextPhrase, lastPhrase;
        // 자리마다 음이 울리기 시작하는(한) 소리 시각과 다 울리는 시각. 빈 자리·오래된 음을 골라 쓰는 데 쓴다(VoiceStealRules).
        private double[] phraseStart, phraseUntil;
        // 긴 음(피리 긴 파일) 자리마다: 줄이기 시작할 dspTime(0 = 없음), 원래 음량, 자리를 다시 쓴 횟수(오래된 손잡이 무시용).
        private double[] phraseEnd;
        private float[] phraseFade; // 0이면 NoteReleaseSeconds 동안 곧게, 아니면 이 빠르기(초)로 서서히 사라진다(ScheduleNoteRing)
        private float[] phraseVolume;
        private int[] phraseGeneration;
        private readonly Dictionary<int, string> longNoteKeys = new Dictionary<int, string>();
        // 긴 음 끝을 줄이는 시간(초). 바로 멈추면 "딸깍" 소리가 난다.
        private const float NoteReleaseSeconds = 0.06f;

        private float musicGain = 1f;
        // 달래기 중에는 배경음악 요청을 미뤄 둔다(BeginCalmFocus).
        private bool calmFocus;
        private string musicAfterCalm;
        private float sfxGain = 1f;

        // ---------------- 다른 코드가 부르는 정적 함수 ----------------

        /// <summary>
        /// 배경음악을 바꾼다. 같은 곡이 이미 나오면 아무것도 안 한다. key가 null이면 멈춘다.
        /// 달래기 중(BeginCalmFocus ~ EndCalmFocus)에는 바로 틀지 않고 기억만 했다가 달래기가 끝나면 튼다.
        /// </summary>
        public static void PlayMusic(string key, float fadeSeconds = 1.5f)
        {
            var s = Get();
            if (s == null) return;
            if (s.calmFocus)
            {
                s.musicAfterCalm = key;
                return;
            }
            s.PlayMusicInternal(key, fadeSeconds);
        }

        /// <summary>
        /// 달래기 시작(괴물이 모습을 드러낸 순간): 배경음악을 끄고 그 괴물의 테마곡(달래기 반주)을 튼다.
        /// 달래기 동안에는 다른 코드가 PlayMusic을 불러도(예: 사나운 괴물이 알아챔, 날씨) 배경음악이 끼어들지 않는다.
        /// 왜: 달래기 중에도 서식지·전투 배경음악이 흘러 괴물 노래에 맞춰 연주하는 느낌이 안 났다(사용자 테스트).
        /// </summary>
        public static void BeginCalmFocus(CalmChart theme)
        {
            var s = Get();
            if (s == null) return;
            if (!s.calmFocus) s.musicAfterCalm = s.currentMusicKey;
            s.calmFocus = true;
            s.calmBed = 1f;
            // 시작 키를 기다리는 동안에도 그 괴물의 곡이 들리게, 같은 반주를 배경음악 칸에서 되풀이한다.
            s.PlayMusicInternal(theme != null ? theme.BackingKey : null, 0.8f);
        }

        /// <summary>달래기 연주가 박에 맞춰 시작될 때: 미리 듣던 테마곡을 짧게 줄이고 박에 맞춘 반주(ScheduleCalmLoop)에 자리를 넘긴다.</summary>
        public static void FadeCalmPreview(float fadeSeconds = 0.25f)
        {
            var s = Get();
            if (s != null && s.calmFocus) s.PlayMusicInternal(null, fadeSeconds);
        }

        /// <summary>달래기가 끝나면: 달래기 동안 미뤄 둔 배경음악(없으면 달래기 전 곡)을 다시 튼다. resume이 false면 틀지 않는다(화면을 떠날 때).</summary>
        public static void EndCalmFocus(bool resume = true)
        {
            var s = Get();
            if (s == null || !s.calmFocus) return;
            s.calmFocus = false;
            s.calmBed = 1f;
            string key = s.musicAfterCalm;
            s.musicAfterCalm = null;
            if (resume) s.PlayMusicInternal(key, 1.2f);
        }

        public static bool InCalmFocus { get { var s = Get(); return s != null && s.calmFocus; } }

        /// <summary>
        /// 지금 틀고 있는 배경음 키(없으면 null). 도입 장면(StoryFilmScreen)이 자장가를 튼 동안 다른 화면(마을)이 정한 곡을
        /// 기억했다가, 장면이 끝나면 그 곡으로 돌려놓으려고 읽는다.
        /// </summary>
        public static string CurrentMusicKey { get { var s = Get(); return s == null ? null : s.currentMusicKey; } }

        public static void StopMusic(float fadeSeconds = 1.5f)
        {
            var s = Get();
            if (s != null) s.PlayMusicInternal(null, fadeSeconds);
        }

        /// <summary>
        /// 달래기 악보 한 바퀴의 반주(와 어울림 겹)를 dspTime에 맞춰 예약한다. 핵심 놀이 쪽이 바퀴마다 한 번 부른다.
        /// 반환값: 실제로 예약한 시작 시간(dspTime). 소리 파일이 없으면 그래도 dspTime을 그대로 돌려준다(박자 판정은 계속 돈다).
        /// </summary>
        public static double ScheduleCalmLoop(CalmChart chart, double dspTime)
        {
            var s = Get();
            return s != null ? s.ScheduleCalmLoopInternal(chart, dspTime) : dspTime;
        }

        /// <summary>
        /// 서식지 연주 반주(HabitatBackingBook) 한 바퀴를 달래기 반주 칸에 예약한다. 달래기 반주 칸을 쓰는 까닭:
        /// 악기를 넣으면 StopCalm으로 서서히 줄여 멈출 수 있어서(그멜 예약한 소리는 바퀴 끝까지 울린다).
        /// 서식지 연주와 달래기는 동시에 돌지 않는다(달래기를 시작하면 서식지 연주 자세가 끝난다).
        /// </summary>
        public static void ScheduleBackingLoop(string key, double dspTime)
        {
            var s = Get();
            if (s == null) return;
            var clip = s.Clip(key);
            if (clip == null) return;
            s.calmTarget = 1f;
            s.calmFadeSpeed = 2f;
            s.calmLevel = Mathf.Max(s.calmLevel, 0.999f);
            int i = s.nextCalm;
            s.nextCalm = 1 - s.nextCalm;
            var src = s.calmBacking[i];
            src.clip = clip;
            src.volume = s.musicGain * s.calmLevel * s.calmBed;
            src.PlayScheduled(dspTime);
        }

        /// <summary>
        /// 달래기 반주 바닥 음량(0~1, 기본 1). 몸짓 방식은 0.6 정도로 낮춰 라비 부름과 내 가락이 앞에 나오게 한다.
        /// BeginCalmFocus·EndCalmFocus가 1로 되돌린다(다음 달래기·공연에 남지 않게).
        /// </summary>
        public static void SetCalmBedGain(float gain)
        {
            var s = Get();
            if (s != null) s.calmBed = Mathf.Clamp01(gain);
        }

        /// <summary>
        /// 공연 완성곡 갈래들을 dspTime에 함께 시작한다. keys는 BandPart 번호 순(BandScore.StemKeys).
        /// 갈래가 다 같은 길이·같은 크기로 만들어져 있어 다 더하면 미리듣기와 같은 곡이 된다.
        /// </summary>
        /// <param name="offsetSeconds">곡 처음부터 몇 초 뒤부터 틀지(연습 구간). 곡 시간 기준.</param>
        /// <param name="rate">재생 빠르기(빠르게 수식어·느린 연습). 소리 높이도 같이 바뀐다.</param>
        public static void ScheduleBandStems(string[] keys, double dspTime, float volume, double offsetSeconds, float rate)
        {
            var s = Get();
            if (s == null || keys == null) return;
            s.stemFadeSpeed = StemQuickFade;
            for (int i = 0; i < s.bandStems.Length && i < keys.Length; i++)
            {
                var src = s.bandStems[i];
                src.Stop();
                var clip = s.Clip(keys[i]);
                if (clip == null) continue;
                src.clip = clip;
                src.pitch = rate > 0 ? rate : 1f;
                src.time = Mathf.Clamp((float)offsetSeconds, 0f, Mathf.Max(0f, clip.length - 0.01f));
                s.stemLevel[i] = s.stemTarget[i] = Mathf.Clamp01(volume);
                src.volume = s.stemLevel[i] * s.musicGain;
                src.PlayScheduled(dspTime);
            }
        }

        /// <summary>갈래 하나의 음량 목표(0~1). 놓치면 줄이고 맞히면 되돌린다. 갑자기 바뀌면 "뚝" 소리가 나서 짧게 미끄러지듯 바꾼다.</summary>
        public static void SetBandStemVolume(int part, float volume)
        {
            var s = Get();
            if (s == null || part < 0 || part >= s.stemTarget.Length) return;
            s.stemTarget[part] = Mathf.Clamp01(volume);
        }

        /// <summary>갈래를 모두 seconds초에 걸쳐 줄여 없앤다(짧은 버전의 끝). 다음 곡을 틀면 원래 빠르기로 돌아온다.</summary>
        public static void FadeOutBandStems(float seconds)
        {
            var s = Get();
            if (s == null) return;
            s.stemFadeSpeed = 1f / Mathf.Max(0.05f, seconds);
            for (int i = 0; i < s.stemTarget.Length; i++) s.stemTarget[i] = 0f;
        }

        /// <summary>
        /// 갈래 소리를 뒤에서 불러오기 시작한다. 부른 쪽은 BandStemsReady가 될 때까지 시작 시각을 정하지 않고 기다린다
        /// (풀기 전에 예약하면 늦게 울려 박이 어긋나고, 그 자리에서 풀면 화면이 1초쯤 멈춘다).
        /// </summary>
        public static void PreloadBandStems(string[] keys)
        {
            var s = Get();
            if (s == null || keys == null) return;
            for (int i = 0; i < s.bandStems.Length && i < keys.Length; i++)
            {
                var clip = s.Clip(keys[i]);
                s.bandStems[i].Stop();
                s.bandStems[i].clip = clip; // 자리에 걸어 둬야 불러오는 중에 그만둬도 StopBandStems가 내린다
                s.RequestLoad(clip);
            }
        }

        /// <summary>PreloadBandStems로 부른 갈래를 다 풀었는지. 못 읽은 소리는 기다리지 않는다(영영 시작하지 않는 일이 없게).</summary>
        public static bool BandStemsReady { get { var s = Get(); return s == null || AllLoaded(s.bandStems); } }

        private void RequestLoad(AudioClip clip)
        {
            if (clip == null) return;
            unloadLater.Remove(clip); // 내리려던 곡을 다시 찾으면 그대로 쓴다
            if (clip.loadState != AudioDataLoadState.Loaded && clip.loadState != AudioDataLoadState.Loading) clip.LoadAudioData();
        }

        // 곡을 메모리에서 내린다. 아직 푸는 중이면 다 풀린 뒤에 내린다(Update): 푸는 중에는 내리기가 듣지 않아 수십 MB가 그대로 남는다.
        private void Unload(AudioClip clip)
        {
            if (clip == null || IsRuntimeClip(clip)) return; // 게임 안에서 그린 소리는 내리면 사라진다
            // 공연과 음악 플레이어가 같은 곡을 쓰면 내리지 않는다(내리면 그 소리가 끊긴다). 그쪽이 끝날 때 내린다.
            if (Holds(bandStems, clip) || Holds(songStems, clip)) return;
            if (clip.loadState != AudioDataLoadState.Loading) clip.UnloadAudioData();
            else if (!unloadLater.Contains(clip)) unloadLater.Add(clip);
        }

        /// <summary>자기 소리 자리에서 튼 쪽(SingVoicePlayer)이 다 쓴 소리를 메모리에서 내린다. 읽는 중이면 끝난 뒤 내린다.</summary>
        public static void UnloadClip(AudioClip clip)
        {
            // Get()을 부르지 않는다: 게임이 끝나는 중에 불리면 소리 재생기가 다시 생긴다.
            if (instance != null) instance.Unload(clip);
        }

        private static bool Holds(AudioSource[] sources, AudioClip clip)
        {
            for (int i = 0; i < sources.Length; i++) if (sources[i].clip == clip) return true;
            return false;
        }

        private void UnloadFinished()
        {
            for (int i = unloadLater.Count - 1; i >= 0; i--)
            {
                var clip = unloadLater[i];
                if (clip != null && clip.loadState == AudioDataLoadState.Loading) continue;
                unloadLater.RemoveAt(i);
                Unload(clip);
            }
        }

        /// <summary>
        /// 지금 울리는 갈래의 곡 위치(초, 갈래 파일 기준). 울리는 갈래가 없으면 false.
        /// 공연은 이 값을 박 시계와 견줘 어긋나면 판정 시계를 음악 쪽으로 당긴다(음악이 기준).
        /// </summary>
        public static bool TryGetBandStemTime(out double clipSeconds)
        {
            clipSeconds = 0;
            var s = Get();
            if (s == null) return false;
            for (int i = 0; i < s.bandStems.Length; i++)
            {
                var src = s.bandStems[i];
                if (src.clip == null || !src.isPlaying) continue;
                clipSeconds = (double)src.timeSamples / src.clip.frequency;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 게임 안에서 그린 소리를 키로 등록한다(공연 꾸미기 갈래, BandStemVariants). 그 뒤로 같은 키를 쓰는 함수
        /// (ScheduleBandStems 등)가 파일 대신 이 소리를 쓴다.
        /// </summary>
        public static void RegisterRuntimeClip(string key, AudioClip clip)
        {
            var s = Get();
            if (s == null || string.IsNullOrEmpty(key) || clip == null) return;
            s.clips[key] = clip;
            s.runtimeKeys.Add(key);
            s.missing.Remove(key);
        }

        /// <summary>등록한 소리를 지운다(울리던 갈래도 멈춘다). 소리 자체(AudioClip)는 만든 쪽이 지운다.</summary>
        public static void ReleaseRuntimeClip(string key)
        {
            var s = Get();
            if (s == null || string.IsNullOrEmpty(key)) return;
            AudioClip clip;
            if (s.clips.TryGetValue(key, out clip))
                for (int i = 0; i < s.bandStems.Length; i++)
                    if (s.bandStems[i].clip == clip) { s.bandStems[i].Stop(); s.bandStems[i].clip = null; }
            s.clips.Remove(key);
            s.runtimeKeys.Remove(key);
        }

        // ---------------- 음악 플레이어 ----------------

        /// <summary>플레이어 곡의 갈래를 불러오기 시작한다(뒤에서 푼다). 앞 곡은 메모리에서 내린다: 풀어 둔 노래는 한 곡에 수십 MB라 늘 한 곡만 둔다.</summary>
        public static void LoadSong(string[] keys)
        {
            var s = Get();
            if (s == null || keys == null) return;
            for (int i = 0; i < s.songStems.Length; i++)
            {
                var next = i < keys.Length && keys[i] != null ? s.Clip(keys[i]) : null;
                if (s.songStems[i].clip != next) s.DropSongClip(i);
                s.songStems[i].Stop();
                s.songStems[i].clip = next;
                s.RequestLoad(next);
            }
        }

        /// <summary>LoadSong으로 부른 곡을 다 풀었는지.</summary>
        public static bool SongReady { get { var s = Get(); return s != null && AllLoaded(s.songStems); } }

        /// <summary>곡 소리가 하나라도 있는지(소리를 아직 안 만든 저장소에서는 false).</summary>
        public static bool SongHasSound { get { var s = Get(); return s != null && AnyClip(s.songStems); } }

        /// <summary>불러 둔 곡을 seconds 자리부터 튼다. 소리는 0에서 fadeSeconds 동안 커진다.</summary>
        public static void PlaySong(double seconds, float fadeSeconds)
        {
            var s = Get();
            if (s == null) return;
            // 갈래 다섯이 어긋나지 않게 같은 소리 시각에 건다.
            double at = AudioSettings.dspTime + 0.1;
            s.songLevel = fadeSeconds > 0 ? 0f : 1f;
            s.songTarget = 1f;
            s.songSpeed = fadeSeconds > 0 ? 1f / fadeSeconds : 1000f;
            for (int i = 0; i < s.songStems.Length; i++)
            {
                var src = s.songStems[i];
                if (src.clip == null) continue;
                src.Stop();
                src.time = Mathf.Clamp((float)seconds, 0f, Mathf.Max(0f, src.clip.length - 0.05f));
                src.volume = s.songLevel * s.musicGain;
                src.PlayScheduled(at);
            }
        }

        /// <summary>플레이어 곡을 줄인다. 다 줄면 스스로 멈춘다.</summary>
        public static void FadeOutSong(float fadeSeconds)
        {
            var s = Get();
            if (s == null) return;
            s.songTarget = 0f;
            s.songSpeed = fadeSeconds > 0 ? 1f / fadeSeconds : 1000f;
        }

        /// <summary>플레이어 곡이 울리는 자리(초). 울리지 않으면 false.</summary>
        public static bool TryGetSongTime(out double seconds)
        {
            seconds = 0;
            var s = Get();
            if (s == null) return false;
            for (int i = 0; i < s.songStems.Length; i++)
            {
                var src = s.songStems[i];
                if (src.clip == null || !src.isPlaying) continue;
                seconds = (double)src.timeSamples / src.clip.frequency;
                return true;
            }
            return false;
        }

        /// <summary>플레이어 곡을 메모리에서 내린다(쉬는 동안 공연 곡과 겹쳐 메모리를 쓰지 않게).</summary>
        public static void UnloadSong()
        {
            var s = Get();
            if (s == null) return;
            for (int i = 0; i < s.songStems.Length; i++) s.DropSongClip(i);
        }

        /// <summary>플레이어가 곡을 트는 동안 배경음악 소리를 끈다(true) / 되돌린다(false).</summary>
        public static void DuckMusic(bool on)
        {
            var s = Get();
            if (s != null) s.musicDuckTarget = on ? 0f : 1f;
        }

        /// <summary>
        /// 이야기 대화 동안 배경음악과 음악 플레이어를 함께 줄인다(1 = 그대로). 슬픈 장면에서 말이 앞에 나오게.
        /// 대화 화면이 닫힐 때 반드시 1로 되돌린다.
        /// </summary>
        public static void SetStoryLevel(float level)
        {
            var s = Get();
            if (s != null) s.storyTarget = Mathf.Clamp01(level);
        }

        private void DropSongClip(int index)
        {
            var src = songStems[index];
            var clip = src.clip;
            if (clip == null) return;
            src.Stop();
            src.clip = null;
            Unload(clip);
        }

        private static bool AllLoaded(AudioSource[] sources)
        {
            for (int i = 0; i < sources.Length; i++)
                if (sources[i].clip != null && sources[i].clip.loadState == AudioDataLoadState.Loading) return false;
            return true;
        }

        private static bool AnyClip(AudioSource[] sources)
        {
            for (int i = 0; i < sources.Length; i++) if (sources[i].clip != null) return true;
            return false;
        }

        /// <summary>
        /// 공연 갈래를 멈추되 메모리에는 남긴다. 연습할 부분을 고르며 같은 곡을 몇 번이고 다시 틀 때 쓴다(내렸다 다시 풀면 누를 때마다 1초쯤 기다린다).
        /// 부른 쪽은 다 쓴 뒤 꼭 StopBandStems로 내린다.
        /// </summary>
        public static void HushBandStems()
        {
            var s = Get();
            if (s == null) return;
            for (int i = 0; i < s.bandStems.Length; i++) s.bandStems[i].Stop();
        }

        /// <summary>공연 갈래를 모두 멈춘다.</summary>
        public static void StopBandStems()
        {
            var s = Get();
            if (s == null) return;
            for (int i = 0; i < s.bandStems.Length; i++)
            {
                var src = s.bandStems[i];
                src.Stop();
                // 갈래는 풀어 둔 채 메모리에 올리므로(정확한 박) 공연이 끝나면 내린다. 다음 공연 때 다시 불러온다.
                var clip = src.clip;
                src.clip = null;
                s.Unload(clip);
            }
        }

        /// <summary>효과음 하나를 dspTime에 예약한다(박에 맞춰 내야 하는 라비 울음 등).</summary>
        public static void ScheduleSfx(string key, double dspTime, float volume = 1f)
        {
            var s = Get();
            if (s != null) s.ScheduleOneShot(key, dspTime, Mathf.Clamp01(volume) * s.sfxGain);
        }

        /// <summary>
        /// 공연 타격음을 dspTime에 예약한다. volume은 옵션 "노트 치는 소리" 크기까지 곱한 값이라 1보다 클 수 있다(효과음 음량을 곱한 뒤에만 1로 자른다).
        /// </summary>
        public static void ScheduleNoteHit(string key, double dspTime, float volume)
        {
            var s = Get();
            if (s != null && volume > 0) s.ScheduleOneShot(key, dspTime, Mathf.Clamp01(volume * s.sfxGain));
        }

        /// <summary>
        /// 울리는 악기 타격음을 예약한다. dspTime + ringSeconds부터 fadeSeconds 빠르기로 건반을 놓듯 사라진다.
        /// 반환: CutNoteRing에 넘길 손잡이(-1 = 소리 없음).
        /// </summary>
        public static int ScheduleNoteRing(string key, double dspTime, float volume, float pitch, double ringSeconds, float fadeSeconds)
        {
            var s = Get();
            var clip = s != null && volume > 0 ? s.Clip(key) : null;
            if (clip == null) return -1;
            var src = s.TakePhraseVoice(dspTime, clip, pitch);
            int i = s.lastPhrase;
            float v = Mathf.Clamp01(volume * s.sfxGain);
            src.clip = clip;
            src.volume = v;
            src.pitch = pitch;
            src.PlayScheduled(dspTime);
            s.phraseEnd[i] = dspTime + ringSeconds;
            s.phraseVolume[i] = v;
            s.phraseFade[i] = fadeSeconds;
            return s.phraseGeneration[i] * PhraseVoices + i;
        }

        /// <summary>긴 노트를 일찍 놓쳤을 때: 울리던 소리를 지금부터 fadeSeconds 빠르기로 없앤다.</summary>
        public static void CutNoteRing(int handle, float fadeSeconds)
        {
            var s = Get();
            if (s == null || handle < 0) return;
            int i = handle % PhraseVoices;
            if (s.phraseGeneration[i] != handle / PhraseVoices || s.phraseEnd[i] <= 0) return;
            s.phraseFade[i] = fadeSeconds;
            s.phraseEnd[i] = System.Math.Min(s.phraseEnd[i], AudioSettings.dspTime);
        }

        /// <summary>옵션에서 타격음 크기를 바꿀 때 그 크기로 한 번 들려준다(메뉴는 일시정지 중이라 예약 대신 메뉴 효과음 자리로 바로 낸다).</summary>
        public static void PlayNoteHitSample(float volume)
        {
            var s = Get();
            var clip = s != null ? s.Clip(SoundKeys.BandHit) : null;
            if (clip == null || volume <= 0) return;
            var src = s.sfx[s.nextSfx];
            s.nextSfx = (s.nextSfx + 1) % s.sfx.Length;
            src.pitch = 1f;
            src.PlayOneShot(clip, Mathf.Clamp01(volume * s.sfxGain));
        }

        /// <summary>효과음을 dspTime에 음 높이(pitch 배율, 1 = 그대로)를 바꿔 예약한다. 달래기 몸짓 울음처럼 한 소리를 여러 높이로 쓸 때.</summary>
        public static void ScheduleSfxPitched(string key, double dspTime, float volume, float pitch)
        {
            var s = Get();
            if (s != null) s.ScheduleOneShot(key, dspTime, Mathf.Clamp01(volume) * s.sfxGain, pitch);
        }

        /// <summary>CalmChart 없이 키만으로 예약할 때(예: 다른 반주). 반주 한 겹만 예약한다.</summary>
        public static void PlayMusicScheduled(string key, double dspTime)
        {
            var s = Get();
            if (s != null) s.ScheduleOneShot(key, dspTime, s.musicGain);
        }

        /// <summary>준비 박(카운트인) 소리를 박마다 예약한다. 첫 박은 조금 세게.</summary>
        public static void ScheduleCountIn(double bpm, double dspStart, int beats)
        {
            ScheduleCountIn(bpm, dspStart, beats, true);
        }

        /// <param name="accentFirst">false면 모든 박을 같은 세기로 친다. 거꾸로 세는 숫자(4·3·2·1)에서 첫 박을 세게 치면
        /// 귀에는 "4"가 "하나"처럼 들려 화면 숫자와 어긋난다(대답 세기 마디).</param>
        public static void ScheduleCountIn(double bpm, double dspStart, int beats, bool accentFirst)
        {
            var s = Get();
            if (s == null) return;
            double beat = 60.0 / bpm;
            for (int i = 0; i < beats; i++)
            {
                s.ScheduleOneShot(i == 0 && accentFirst ? SoundKeys.CalmCountInAccent : SoundKeys.CalmCountIn, dspStart + i * beat, s.sfxGain);
            }
        }

        /// <summary>
        /// 대답 앞 세기 마디(4·3·2·1)의 가이드 박. firstBeat번째 박부터 beats-1번째 박까지 예약하고, 마지막 "1"만 한 음 높게 쳐서
        /// "다음 박이 내 차례"를 귀로 알린다. 첫 박을 세게 치면 "4"가 "하나"처럼 들렸다(PR 219).
        /// firstBeat: 화면이 잠깐 멈춰 늦게 예약할 때 이미 지난 박은 건너뛴다(예전엔 마디 전체를 빼먹어 소리가 안 났다).
        /// </summary>
        public static void ScheduleAnswerCount(double bpm, double dspStart, int firstBeat, int beats)
        {
            var s = Get();
            if (s == null) return;
            double beat = 60.0 / bpm;
            for (int i = firstBeat < 0 ? 0 : firstBeat; i < beats; i++)
            {
                s.ScheduleOneShot(i == beats - 1 ? SoundKeys.CalmCountInAccent : SoundKeys.CalmCountIn, dspStart + i * beat, s.sfxGain);
            }
        }

        /// <summary>
        /// 시험용 노래 테스트 화면(타이틀 메뉴, 테스터 버전 전용)은 일시정지 중에 달래기 곡을 튼다.
        /// 그동안 달래기 반주·어울림 겹·준비 박 소리가 일시정지(AudioListener.pause)에 멈추지 않게 한다. 닫을 때 false로 되돌린다.
        /// </summary>
        public static void SetCalmPlaysWhilePaused(bool on)
        {
            // 소리 시계(dspTime)를 흐르게 한다. 멈춘 시계에서는 예약한 박 소리가 0.2초쯤 일찍 울렸다(PauseService.HoldAudioClock).
            // 시계를 풀면 일시정지에 멈춰 있던 환경음도 다시 날 수 있어 그동안 따로 멈춰 둔다.
            var s = Get();
            PauseService.HoldAudioClock(on);
            if (s == null) return;
            foreach (var src in s.ambience)
            {
                if (on) src.Pause();
                else src.UnPause();
            }
            foreach (var src in s.calmBacking) src.ignoreListenerPause = on;
            foreach (var src in s.calmHarmony) src.ignoreListenerPause = on;
            foreach (var src in s.scheduled) src.ignoreListenerPause = on;
            foreach (var src in s.phraseVoices) src.ignoreListenerPause = on;
            // 공연 완성곡 갈래도 같이. 빠뜨려서 공연 테스트(늘 일시정지 상태인 타이틀 위 메뉴)에서 곡이 하나도 안 들렸다(12-16 소감).
            // 놀이 소리 자리를 새로 만들면 여기에도 꼭 넣는다.
            foreach (var src in s.bandStems) src.ignoreListenerPause = on;
        }

        /// <summary>어울림(콤보 8부터) 켜기·끄기. 괴물이 3도 위로 따라 부르는 겹이 서서히 커지거나 작아진다.</summary>
        public static void SetCalmHarmony(bool on)
        {
            var s = Get();
            if (s != null) s.calmHarmonyTarget = on ? 1f : 0f;
        }

        /// <summary>달래기가 끝나면 부른다. 예약된 반주를 서서히 줄이고 멈춘다.</summary>
        public static void StopCalm(float fadeSeconds = 0.6f)
        {
            var s = Get();
            if (s == null) return;
            s.calmTarget = 0f;
            s.calmFadeSpeed = fadeSeconds <= 0 ? 1000f : 1f / fadeSeconds;
            s.calmHarmonyTarget = 0f;
        }

        /// <summary>플레이어가 연주한 악기 음. midi는 CalmChart.LanePitches 값.</summary>
        public static void PlayNote(Instrument instrument, int midi, float volume = 1f)
        {
            var s = Get();
            if (s == null) return;
            s.PlaySfxInternal(s.NoteKeyCached(instrument, midi, Tier(instrument)), volume, 0f, false);
        }

        /// <summary>
        /// 악기 음 하나를 dspTime에 맞춰 예약한다(가락 토막용: PhraseBook.Render가 준 음을 토막 시작 + Offset에 하나씩).
        /// 소리 파일은 PhraseBook.NoteMin~NoteMax 높이마다 있다. 효과음 음량을 따른다.
        /// </summary>
        public static void ScheduleNote(Instrument instrument, int midi, double dspTime, float volume = 1f)
        {
            var s = Get();
            if (s == null) return;
            var clip = s.Clip(s.NoteKeyCached(instrument, PhraseBook.FitRange(midi), Tier(instrument)));
            if (clip == null) return;
            var src = s.TakePhraseVoice(dspTime, clip, 1f);
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume) * s.sfxGain;
            src.pitch = 1f;
            src.PlayScheduled(dspTime);
        }

        /// <summary>
        /// 달래기 장식 소리 하나(CalmCueBook: 판정 종, 막힌 음, 도입, 끝 화음, 허밍)를 dspTime에 예약한다.
        /// 소리 파일은 4반음마다 하나라 사이 높이는 재생 속도(pitch)로 옮긴다. 가락 토막과 같은 소리 자리를 돌려 쓴다.
        /// </summary>
        public static void ScheduleTone(CalmTone tone, int midi, double dspTime, float volume = 1f)
        {
            var s = Get();
            if (s == null) return;
            float pitch;
            int anchor = CalmCueBook.Anchor(tone, midi, out pitch);
            var clip = s.Clip(s.ToneKeyCached(tone, anchor));
            if (clip == null) return;
            var src = s.TakePhraseVoice(dspTime, clip, pitch);
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume) * s.sfxGain;
            src.pitch = pitch;
            src.PlayScheduled(dspTime);
        }

        /// <summary>CalmCueBook이 채운 소리 n개를 dspStart + Offset에 예약한다.</summary>
        public static void ScheduleCues(CueNote[] cues, int count, double dspStart, float volume = 1f)
        {
            if (cues == null) return;
            for (int i = 0; i < count && i < cues.Length; i++)
            {
                var c = cues[i];
                ScheduleTone(c.Tone, c.Midi, dspStart + c.Offset, c.Velocity * volume);
            }
        }

        /// <summary>
        /// 길이가 있는 악기 음 하나를 예약한다. 피리 음이 짧은 파일보다 길면 길게 이어지는 파일을 틀고,
        /// dspTime + lengthSeconds에서 부드럽게 줄인다(토막의 긴 끝음, 홀드). 반환: ReleaseNote에 넘길 손잡이(-1 = 소리 없음).
        /// </summary>
        public static int ScheduleNote(Instrument instrument, int midi, double dspTime, float volume, double lengthSeconds)
        {
            var s = Get();
            if (s == null) return -1;
            int tier = Tier(instrument);
            if (!CalmSongBook.HasLongNotes(instrument, tier) || lengthSeconds <= CalmSongBook.ShortFluteSeconds)
            {
                ScheduleNote(instrument, midi, dspTime, volume);
                return -1;
            }
            float pitch;
            int anchor = CalmSongBook.LongNoteAnchor(midi, out pitch);
            string key;
            // 표 칸 번호 = 악기·단계·높이를 한 정수로(글자 합치기 없이 찾게).
            int slot = ((int)instrument * 4 + tier) * 256 + anchor;
            if (!s.longNoteKeys.TryGetValue(slot, out key))
            {
                key = CalmSongBook.LongNoteKey(instrument, anchor, tier);
                s.longNoteKeys[slot] = key;
            }
            var clip = s.Clip(key);
            if (clip == null)
            {
                ScheduleNote(instrument, midi, dspTime, volume);
                return -1;
            }
            var src = s.TakePhraseVoice(dspTime, clip, pitch);
            int i = s.lastPhrase;
            src.clip = clip;
            float v = Mathf.Clamp01(volume) * s.sfxGain;
            src.volume = v;
            src.pitch = pitch;
            src.PlayScheduled(dspTime);
            // 파일 길이를 넘기면 파일 끝에서 저절로 줄어든다(긴 음 파일 끝은 숨이 잦아드는 소리).
            s.phraseEnd[i] = dspTime + System.Math.Min(lengthSeconds, CalmSongBook.LongNoteSeconds - NoteReleaseSeconds);
            s.phraseVolume[i] = v;
            return s.phraseGeneration[i] * PhraseVoices + i;
        }

        /// <summary>
        /// 길이에서 반드시 끊기는 악기 음(서식지 가락 토막용). 긴 피리 음은 긴 파일을 쓰고, 짧은 음도 소리 파일 끝까지 울리지 않고
        /// dspTime + lengthSeconds에서 부드럽게 줄인다(박 칸에 맞게). 기존 ScheduleNote(길이)는 달래기·밴드가 쓰므로 그대로 둔다.
        /// </summary>
        public static void ScheduleNoteCut(Instrument instrument, int midi, double dspTime, float volume, double lengthSeconds)
        {
            var s = Get();
            if (s == null) return;
            int tier = Tier(instrument);
            if (CalmSongBook.HasLongNotes(instrument, tier) && lengthSeconds > CalmSongBook.ShortFluteSeconds)
            {
                ScheduleNote(instrument, midi, dspTime, volume, lengthSeconds);
                return;
            }
            var clip = s.Clip(s.NoteKeyCached(instrument, PhraseBook.FitRange(midi), tier));
            if (clip == null) return;
            var src = s.TakePhraseVoice(dspTime, clip, 1f);
            int i = s.lastPhrase;
            src.clip = clip;
            float v = Mathf.Clamp01(volume) * s.sfxGain;
            src.volume = v;
            src.pitch = 1f;
            src.PlayScheduled(dspTime);
            // 파일이 길이보다 짧으면 저절로 끝나고, 길면 길이에서 NoteReleaseSeconds 동안 줄여 멈춘다(ReleaseLongNotes).
            if (clip.length > lengthSeconds)
            {
                s.phraseEnd[i] = dspTime + System.Math.Max(0.02, lengthSeconds - NoteReleaseSeconds);
                s.phraseVolume[i] = v;
            }
        }

        /// <summary>홀드를 일찍 뗐을 때: 그 음만 지금부터 부드럽게 줄인다. 이미 다른 음에 자리를 내줬으면 아무것도 안 한다.</summary>
        public static void ReleaseNote(int handle)
        {
            var s = Get();
            if (s == null || handle < 0) return;
            int i = handle % PhraseVoices;
            if (s.phraseGeneration[i] != handle / PhraseVoices || s.phraseEnd[i] <= 0) return;
            s.phraseEnd[i] = System.Math.Min(s.phraseEnd[i], AudioSettings.dspTime);
        }

        /// <summary>예약해 둔 가락 토막 음을 모두 멈춘다(달래기·연주가 끝날 때).</summary>
        public static void StopPhrases()
        {
            var s = Get();
            if (s == null) return;
            for (int i = 0; i < s.phraseVoices.Length; i++)
            {
                s.phraseVoices[i].Stop();
                s.phraseEnd[i] = 0;
                s.phraseUntil[i] = 0; // 빈 자리로 돌려 다음 예약이 먼저 쓰게
            }
        }

        /// <summary>박에 맞춰 예약해 둔 효과음(노트 치는 소리 등)을 모두 멈춘다. 공연을 멈출 때 부른다: 안 그러면 다시 이을 때 남은 소리가 엉뚱한 박에 울린다.</summary>
        public static void StopScheduledSfx()
        {
            var s = Get();
            if (s == null) return;
            for (int i = 0; i < s.scheduled.Length; i++)
            {
                s.scheduled[i].Stop();
                s.scheduledStart[i] = 0;
                s.scheduledUntil[i] = 0;
            }
        }

        /// <param name="pitchJitter">발소리처럼 자주 나는 소리는 0.05 정도로 높이를 살짝 흔들어 같은 소리처럼 안 들리게 한다.</param>
        public static void PlaySfx(string key, float volume = 1f, float pitchJitter = 0f)
        {
            var s = Get();
            if (s != null) s.PlaySfxInternal(key, volume, pitchJitter, true);
        }

        /// <summary>서식지·마을 환경음(바람, 물, 벌레). null이면 멈춘다.</summary>
        public static void PlayAmbience(string key)
        {
            var s = Get();
            if (s == null || s.currentAmbienceKey == key) return;
            s.currentAmbienceKey = key;
            s.SwapLoop(s.ambience, 0, key, s.ambTarget);
        }

        /// <summary>날씨 환경음(비). 서식지 환경음 위에 겹친다. null이면 멈춘다.</summary>
        public static void PlayWeatherAmbience(string key)
        {
            var s = Get();
            if (s == null || s.currentWeatherKey == key) return;
            s.currentWeatherKey = key;
            s.SwapLoop(s.ambience, 1, key, s.ambTarget);
        }

        /// <summary>시작할 때 끊김 없이 나오게 미리 불러 둔다(예: 달래기 시작 전에 그 괴물 반주).</summary>
        public static void Preload(string key)
        {
            var s = Get();
            if (s != null) s.Clip(key);
        }

        // ---------------- 안쪽 ----------------

        private float calmFadeSpeed = 2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            shuttingDown = false;
            InstrumentVersion = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Get();
        }

        /// <summary>재생기를 돌려준다. 게임을 끄는 중(Play 멈춤 포함)이면 새로 만들지 않고 null을 준다.</summary>
        private static AudioService Get()
        {
            // 왜: Play를 멈추면 화면 오브젝트의 OnDestroy가 "음악 멈춤"을 부르는데, 재생기가 먼저 지워졌으면 여기서 새로 만들어져
            // "Some objects were not cleaned up when closing the scene: AudioService" 경고가 떴다(2026-12-14 테스트).
            if (instance == null && shuttingDown) return null;
            if (instance == null)
            {
                var go = new GameObject("AudioService");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AudioService>();
            }
            return instance;
        }

        private void Awake()
        {
            instance = this;
            // 왜: 소리는 AudioListener(듣는 귀)가 씬에 하나 있어야 들린다. 카메라를 코드로 만들어서 기본 귀가 없었고,
            // "There are no audio listeners in the scene" 경고가 매 프레임 찍히며 소리가 하나도 안 났다(2026-12-14 테스트).
            // 모든 소리가 2D(spatialBlend 0)라 귀의 위치는 상관없으니, 게임 내내 남는 이 재생기에 하나만 붙인다.
            if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            // 일시정지 때 AudioListener.pause가 켜진다(UI 쪽). 배경음과 메뉴 효과음은 일시정지 화면에서도 나야 해서
            // ignoreListenerPause를 켜고, 환경음·달래기 반주·예약 소리는 같이 멈추게 둔다.
            music = MakeSources("Music", 2, true, true);
            ambience = MakeSources("Ambience", 2, true, false);
            sfx = MakeSources("Sfx", SfxVoices, false, true);
            calmBacking = MakeSources("CalmBacking", 2, false, false);
            calmHarmony = MakeSources("CalmHarmony", 2, false, false);
            scheduled = MakeSources("Scheduled", ScheduledVoices, false, false);
            phraseVoices = MakeSources("PhraseNotes", PhraseVoices, false, false);
            bandStems = MakeSources("BandStems", 5, false, false);
            songStems = MakeSources("PlayerSong", 5, false, true);
            phraseEnd = new double[PhraseVoices];
            phraseFade = new float[PhraseVoices];
            phraseVolume = new float[PhraseVoices];
            phraseGeneration = new int[PhraseVoices];
            phraseStart = new double[PhraseVoices];
            phraseUntil = new double[PhraseVoices];
            scheduledStart = new double[ScheduledVoices];
            scheduledUntil = new double[ScheduledVoices];
            ReadGains();
        }

        // 알림 등록은 Start에서 한다(작업 규칙 2번).
        private void Start()
        {
            // 보내는 곳: GameSettings.Commit(옵션 음량), UiAudio(메뉴·튜토리얼 화면의 소리 자리).
            GameSettings.Changed += ReadGains;
            UiAudio.SfxRequested += OnUiSfx;
            UiAudio.MusicRequested += OnUiMusic;
            ReadGains();
            // 이 재생기보다 메뉴가 먼저 곡을 요청했을 수 있어 지금 곡을 한 번 맞춘다.
            OnUiMusic(UiAudio.CurrentMusic);
        }

        private void OnDestroy()
        {
            // 게임 내내 남는 재생기가 지워지는 때는 Play 멈춤·게임 종료뿐이다. 그 뒤에는 새로 만들지 않는다.
            if (instance == this) shuttingDown = true;
            GameSettings.Changed -= ReadGains;
            UiAudio.SfxRequested -= OnUiSfx;
            UiAudio.MusicRequested -= OnUiMusic;
        }

        private void OnUiSfx(UiSfx sfx)
        {
            PlaySfxInternal(UiSfxKey(sfx), 1f, 0f, true);
        }

        private void OnUiMusic(MusicCue cue)
        {
            // None은 "놀이 화면이 정한다"는 뜻이라 지금 곡을 건드리지 않는다.
            if (cue == MusicCue.None) return;
            PlayMusicInternal(UiMusicKey(cue), 1.2f);
        }

        /// <summary>메뉴 효과음 자리 → 소리 키.</summary>
        public static string UiSfxKey(UiSfx sfx)
        {
            switch (sfx)
            {
                case UiSfx.Move: return SoundKeys.UiMove;
                case UiSfx.Confirm: return SoundKeys.UiConfirm;
                case UiSfx.Back: return SoundKeys.UiCancel;
                case UiSfx.Change: return SoundKeys.UiToggle;
                case UiSfx.Denied: return SoundKeys.UiError;
                case UiSfx.Open: return SoundKeys.UiOpen;
                case UiSfx.Arm: return SoundKeys.UiArm;
                case UiSfx.TutorialStep: return SoundKeys.UiTutorialStep;
                case UiSfx.Saved: return SoundKeys.UiTutorialStep; // "해냈다" 소리를 같이 쓴다(새 소리 파일 없이)
                default: return SoundKeys.UiMove;
            }
        }

        public static string UiMusicKey(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Options: return SoundKeys.MusicOptions;
                case MusicCue.Tutorial: return SoundKeys.MusicTutorial;
                default: return SoundKeys.MusicTitle;
            }
        }

        private AudioSource[] MakeSources(string name, int count, bool loop, bool ignorePause)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            var list = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var src = holder.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = loop;
                src.spatialBlend = 0f;
                src.ignoreListenerPause = ignorePause;
                list[i] = src;
            }
            return list;
        }

        private void ReadGains()
        {
            musicGain = GameSettings.MusicGain;
            sfxGain = GameSettings.SfxGain;
        }

        private bool IsRuntimeClip(AudioClip clip)
        {
            foreach (var k in runtimeKeys)
            {
                AudioClip c;
                if (clips.TryGetValue(k, out c) && c == clip) return true;
            }
            return false;
        }

        /// <summary>소리 파일 하나(부름 곡처럼 따로 만든 소리 자리에서 트는 쪽이 쓴다). 없으면 null.</summary>
        public static AudioClip ClipFor(string key)
        {
            var s = Get();
            return s != null ? s.Clip(key) : null;
        }

        private AudioClip Clip(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            AudioClip clip;
            if (clips.TryGetValue(key, out clip)) return clip;
            if (missing.Contains(key)) return null;
            clip = Resources.Load<AudioClip>(SoundBank.ResourceFolder + "/" + SoundBank.FileName(key));
            if (clip == null)
            {
                missing.Add(key);
                Debug.LogWarning("[Audio] 소리 파일이 없어요: " + key + " (메뉴 Bramble Song → 소리 다시 만들기)");
                return null;
            }
            clips[key] = clip;
            return clip;
        }

        /// <summary>
        /// 토막 소리 자리를 하나 꺼낸다(VoiceStealRules: 빈 자리 → 울린 지 오래된 음 → 가장 먼저 울릴 음 순).
        /// 예전엔 차례대로 돌려 써서, 빽빽한 곡에서 아직 울리지 않은 예약 음을 빼앗아 음이 빠졌다.
        /// 앞 소리를 멈추고 긴 음 표시를 지운다(손잡이는 세대가 바뀌어 무효). 고른 번호는 lastPhrase.
        /// </summary>
        private AudioSource TakePhraseVoice(double dspTime, AudioClip clip, float pitch)
        {
            int i = VoiceStealRules.Pick(phraseStart, phraseUntil, AudioSettings.dspTime, nextPhrase);
            if (i < 0) i = nextPhrase;
            nextPhrase = (i + 1) % phraseVoices.Length;
            lastPhrase = i;
            var src = phraseVoices[i];
            src.Stop();
            src.pitch = 1f;
            phraseEnd[i] = 0;
            phraseFade[i] = 0;
            phraseGeneration[i] = (phraseGeneration[i] + 1) & 0xFFFFF;
            phraseStart[i] = dspTime;
            phraseUntil[i] = dspTime + (clip != null ? clip.length / Mathf.Max(0.05f, pitch) : 0.5);
            return src;
        }

        /// <summary>긴 음이 정한 길이에 닿으면 NoteReleaseSeconds 동안 줄여 멈춘다(매 프레임, 메모리 안 씀).</summary>
        private void ReleaseLongNotes(float dt)
        {
            double now = AudioSettings.dspTime;
            for (int i = 0; i < phraseEnd.Length; i++)
            {
                if (phraseEnd[i] <= 0 || now < phraseEnd[i]) continue;
                var src = phraseVoices[i];
                if (!src.isPlaying) { phraseEnd[i] = 0; continue; }
                if (phraseFade[i] > 0)
                {
                    src.volume *= Mathf.Exp(-dt / phraseFade[i]);
                    if (src.volume < 0.002f) src.volume = 0f; // 거의 안 들리면 자리를 비운다
                }
                else src.volume = Mathf.MoveTowards(src.volume, 0f, phraseVolume[i] / NoteReleaseSeconds * dt);
                if (src.volume <= 0f)
                {
                    src.Stop();
                    phraseEnd[i] = 0;
                }
            }
        }

        private string ToneKeyCached(CalmTone tone, int anchorMidi)
        {
            var table = toneKeys[(int)tone];
            string key;
            if (!table.TryGetValue(anchorMidi, out key))
            {
                key = CalmCueBook.Key(tone, anchorMidi);
                table[anchorMidi] = key;
            }
            return key;
        }

        private string NoteKeyCached(Instrument instrument, int midi, int tier = 1)
        {
            tier = CalmSongBook.HasElectricTone(instrument) ? CalmSongBook.ToneTier(tier) : 1;
            var table = (tier == 3 ? synthNoteKeys : tier == 2 ? electricNoteKeys : noteKeys)[(int)instrument];
            string key;
            if (!table.TryGetValue(midi, out key))
            {
                key = CalmSongBook.NoteKey(instrument, midi, tier);
                table[midi] = key;
            }
            return key;
        }

        private void PlayMusicInternal(string key, float fadeSeconds)
        {
            if (key == currentMusicKey) return;
            currentMusicKey = key;
            float speed = fadeSeconds <= 0 ? 1000f : 1f / fadeSeconds;
            // 지금 곡은 줄이고, 새 곡은 다른 소스에서 0부터 키운다(교차 페이드).
            musicFadeTarget[activeMusic] = 0f;
            musicFadeSpeed[activeMusic] = speed;
            var clip = Clip(key);
            if (clip == null) return;
            activeMusic = 1 - activeMusic;
            var src = music[activeMusic];
            src.clip = clip;
            src.time = 0f;
            musicFade[activeMusic] = 0f;
            musicFadeTarget[activeMusic] = 1f;
            musicFadeSpeed[activeMusic] = speed;
            src.volume = 0f;
            src.Play();
        }

        private void SwapLoop(AudioSource[] sources, int index, string key, float[] targets)
        {
            var src = sources[index];
            var clip = Clip(key);
            if (clip == null)
            {
                targets[index] = 0f;
                return;
            }
            src.clip = clip;
            src.Play();
            ambFade[index] = 0f;
            targets[index] = 1f;
        }

        private double ScheduleCalmLoopInternal(CalmChart chart, double dspTime)
        {
            calmTarget = 1f;
            calmLevel = Mathf.Max(calmLevel, 0.999f);
            var backing = Clip(chart.BackingKey);
            var harmony = Clip(chart.HarmonyKey);
            int i = nextCalm;
            nextCalm = 1 - nextCalm;
            if (backing != null)
            {
                var src = calmBacking[i];
                src.clip = backing;
                src.volume = musicGain * calmLevel * calmBed;
                src.PlayScheduled(dspTime);
            }
            if (harmony != null)
            {
                var src = calmHarmony[i];
                src.clip = harmony;
                src.volume = musicGain * calmLevel * calmBed * calmHarmonyLevel;
                src.PlayScheduled(dspTime);
            }
            return dspTime;
        }

        private void ScheduleOneShot(string key, double dspTime, float volume, float pitch = 1f)
        {
            var clip = Clip(key);
            if (clip == null) return;
            int i = VoiceStealRules.Pick(scheduledStart, scheduledUntil, AudioSettings.dspTime, nextScheduled);
            if (i < 0) i = nextScheduled;
            nextScheduled = (i + 1) % scheduled.Length;
            scheduledStart[i] = dspTime;
            scheduledUntil[i] = dspTime + clip.length / Mathf.Max(0.05f, pitch);
            var src = scheduled[i];
            src.Stop();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.PlayScheduled(dspTime);
        }

        private void PlaySfxInternal(string key, float volume, float pitchJitter, bool useCooldown)
        {
            var clip = Clip(key);
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (useCooldown)
            {
                float last;
                if (lastSfxTime.TryGetValue(key, out last) && now - last < SameSfxCooldown) return;
                lastSfxTime[key] = now;
            }
            var src = sfx[nextSfx];
            nextSfx = (nextSfx + 1) % sfx.Length;
            src.pitch = pitchJitter > 0 ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * sfxGain);
        }

        // ---- 모든 소리 멈춤 (창 포커스 잃음, 에디터 일시정지 버튼, Play 멈춤) ----
        // 왜: 배경음·메뉴 효과음은 Esc 일시정지 메뉴에서도 들리게 ignoreListenerPause를 켜 두었다. 그래서 다른 창을 누르거나
        // 에디터의 Pause(일시정지) 버튼을 눌러도 음악이 계속 나왔다(2026-12-14 테스트). 이때는 모든 소리를 직접 멈춘다.
        private bool hardPaused;
        private bool editorPaused;

        private void SetHardPause(bool paused)
        {
            if (hardPaused == paused) return;
            hardPaused = paused;
            PauseAll(music, paused);
            PauseAll(ambience, paused);
            PauseAll(sfx, paused);
            PauseAll(calmBacking, paused);
            PauseAll(calmHarmony, paused);
            PauseAll(scheduled, paused);
            PauseAll(phraseVoices, paused);
            PauseAll(songStems, paused);
        }

        private static void PauseAll(AudioSource[] sources, bool paused)
        {
            if (sources == null) return;
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] == null) continue;
                if (paused) sources[i].Pause();
                else sources[i].UnPause();
            }
        }

        private void OnEnable()
        {
#if UNITY_EDITOR
            // 에디터 일시정지 중에는 Update가 돌지 않으므로 알림으로 바로 멈춘다.
            UnityEditor.EditorApplication.pauseStateChanged += OnEditorPause;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.pauseStateChanged -= OnEditorPause;
#endif
            // Play 멈춤·게임 종료: 지워지기 전에 소리를 모두 끊는다(남은 예약 소리가 이어지지 않게).
            StopAll(music); StopAll(ambience); StopAll(sfx); StopAll(calmBacking); StopAll(calmHarmony); StopAll(scheduled); StopAll(songStems);
        }

        private static void StopAll(AudioSource[] sources)
        {
            if (sources == null) return;
            for (int i = 0; i < sources.Length; i++) if (sources[i] != null) sources[i].Stop();
        }

#if UNITY_EDITOR
        private void OnEditorPause(UnityEditor.PauseState state)
        {
            editorPaused = state == UnityEditor.PauseState.Paused;
            SetHardPause(editorPaused || PauseService.Has(PauseReason.FocusLost));
        }
#endif

        private void Update()
        {
            SetHardPause(editorPaused || PauseService.Has(PauseReason.FocusLost));
            if (unloadLater.Count > 0) UnloadFinished();
            // 일시정지(timeScale 0) 중에도 페이드는 돌아야 해서 unscaledDeltaTime을 쓴다.
            float dt = Time.unscaledDeltaTime;
            musicDuck = Mathf.MoveTowards(musicDuck, musicDuckTarget, 1.2f * dt); // 0.8초쯤에 걸쳐 자리를 바꾼다
            storyLevel = Mathf.MoveTowards(storyLevel, storyTarget, 0.6f * dt);
            songLevel = Mathf.MoveTowards(songLevel, songTarget, songSpeed * dt);
            for (int i = 0; i < songStems.Length; i++)
            {
                if (!songStems[i].isPlaying) continue;
                songStems[i].volume = songLevel * musicGain * storyLevel;
                if (songLevel <= 0f && songTarget <= 0f) songStems[i].Stop();
            }
            for (int i = 0; i < 2; i++)
            {
                musicFade[i] = Mathf.MoveTowards(musicFade[i], musicFadeTarget[i], musicFadeSpeed[i] * dt);
                var src = music[i];
                src.volume = musicFade[i] * musicGain * musicDuck * storyLevel;
                if (musicFade[i] <= 0f && src.isPlaying && musicFadeTarget[i] <= 0f) src.Stop();

                ambFade[i] = Mathf.MoveTowards(ambFade[i], ambTarget[i], 0.6f * dt);
                var amb = ambience[i];
                // 환경음은 효과음 음량을 따르고, 배경음보다 작게 둔다.
                amb.volume = ambFade[i] * sfxGain * 0.7f;
                if (ambFade[i] <= 0f && amb.isPlaying && ambTarget[i] <= 0f) amb.Stop();
            }

            ReleaseLongNotes(dt);
            for (int i = 0; i < bandStems.Length; i++)
            {
                stemLevel[i] = Mathf.MoveTowards(stemLevel[i], stemTarget[i], stemFadeSpeed * dt);
                if (bandStems[i].isPlaying) bandStems[i].volume = stemLevel[i] * musicGain;
            }
            calmHarmonyLevel = Mathf.MoveTowards(calmHarmonyLevel, calmHarmonyTarget, 1.5f * dt);
            calmLevel = Mathf.MoveTowards(calmLevel, calmTarget, calmFadeSpeed * dt);
            for (int i = 0; i < 2; i++)
            {
                calmBacking[i].volume = musicGain * calmLevel * calmBed;
                calmHarmony[i].volume = musicGain * calmLevel * calmBed * calmHarmonyLevel;
                if (calmLevel <= 0f)
                {
                    if (calmBacking[i].isPlaying) calmBacking[i].Stop();
                    if (calmHarmony[i].isPlaying) calmHarmony[i].Stop();
                }
            }
        }
    }
}
