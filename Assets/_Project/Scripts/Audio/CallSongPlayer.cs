// 역할: 부름 곡을 흘린다. 부는 동안은 또렷하게, 손을 떼면 작고 먹먹하게 줄였다가 다시 불면 흐르던 자리에서 돌아온다.
// 붙이는 곳: HabitatCall이 서식지마다 하나 만들어 붙인다(서식지가 사라지면 같이 사라진다).
// 왜: 떼고 누를 때마다 곡을 끊고 처음부터 틀면 토막 소리처럼 들린다(12-25 사용자: 끊었다 불렀다를 반복하는 점도 생각해야 한다).
using BrambleSong.Settings;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Audio
{
    public sealed class CallSongPlayer : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("부는 동안의 곡 크기(배경음악 크기 설정에 곱한다)")] private float blowingVolume = 0.95f;
        [SerializeField, Range(0f, 1f), Tooltip("손을 뗀 동안의 곡 크기")] private float restingVolume = 0.32f;
        [SerializeField, Tooltip("손을 뗀 동안 남기는 소리 높이의 위 끝(Hz). 낮을수록 먹먹하다")] private float restingCutoff = 900f;
        [SerializeField, Tooltip("또렷해지고 줄어드는 빠르기(1초에 바뀌는 양)")] private float changePerSecond = 5f;

        private const float OpenCutoff = 22000f;
        private AudioSource source;
        private AudioLowPassFilter filter;
        private string key;
        private bool on, waiting, blowing;
        private float level, open, fadePerSecond = 2f;

        /// <summary>곡이 나오고 있는지(사라지는 중은 아님).</summary>
        public bool Playing { get { return on; } }

        /// <summary>곡이 흐른 자리(한 바퀴 0~1). 아직 안 나오면 -1. 소리의 실제 자리라 화면이 노래와 어긋나지 않는다.</summary>
        public float LoopPosition { get { return on && !waiting && source.isPlaying ? source.time / source.clip.length : -1f; } }

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            filter = gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = OpenCutoff;
        }

        /// <summary>곡을 첫머리부터 튼다. 이미 그 곡이 나오고 있으면 그대로 둔다. 파일을 읽는 중이면 다 읽힌 뒤 시작한다.</summary>
        public void Begin(string songKey)
        {
            if (on && key == songKey) return;
            var clip = AudioService.ClipFor(songKey);
            if (clip == null) return;
            source.Stop();
            source.clip = clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            key = songKey;
            on = waiting = true;
            level = 0f;
            open = 1f;
        }

        public void SetBlowing(bool value) { blowing = value; }

        /// <summary>작아지며 끝낸다. 다음 Begin은 첫머리부터.</summary>
        public void End(float seconds)
        {
            on = blowing = false;
            fadePerSecond = 1f / Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            if (!on && level <= 0f) return;
            if (waiting)
            {
                if (source.clip.loadState == AudioDataLoadState.Loading) return;
                waiting = false;
                source.Play();
            }
            // 일시정지 메뉴에서도 부드럽게 줄어들게 실제 시간을 쓴다.
            float dt = Time.unscaledDeltaTime;
            if (on)
            {
                float want = PauseService.IsPaused ? 0f : blowing ? 1f : restingVolume / Mathf.Max(0.01f, blowingVolume);
                level = Mathf.MoveTowards(level, want, changePerSecond * dt);
                open = Mathf.MoveTowards(open, blowing ? 1f : 0f, changePerSecond * dt);
            }
            else
            {
                level = Mathf.MoveTowards(level, 0f, fadePerSecond * dt);
                if (level <= 0f) source.Stop();
            }
            source.volume = level * blowingVolume * GameSettings.MusicGain;
            // 귀는 높이를 곱셈으로 느껴서, 900에서 22000까지 고르게 열리도록 지수로 바꾼다.
            filter.cutoffFrequency = restingCutoff * Mathf.Pow(OpenCutoff / restingCutoff, open);
        }
    }
}
