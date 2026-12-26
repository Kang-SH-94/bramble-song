// 역할: "별보다 크게" 장면 영상 하나를 소리 없이 틀고, 노래의 실제 위치에 맞춰 따라가게 한다.
// 붙이는 곳: 없음. NaraeFilmScreen이 열 때 만들고 닫을 때 Dispose로 지운다.
// 왜 StreamingAssets: Unity가 영상을 다시 압축하지 않고 파일 그대로 넣는다(화질·용량이 우리가 정한 그대로, PC마다 다시 만드는 시간 없음).
//     그래서 이 파일만 Assets/_Project 밖에 있다(Unity가 정한 폴더 이름과 자리).
using System;
using System.IO;
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.Video;

namespace BrambleSong.Story
{
    public sealed class NaraeFilmVideo : IDisposable
    {
        private const int Width = 1280, Height = 720;
        // 노래와 이만큼(초) 어긋나면 자리를 옮긴다(잠깐 멈칫할 수 있어 크게 어긋날 때만). 그보다 작으면 빠르기를 조금 바꿔 따라잡는다.
        private const double JumpDrift = 0.4, NudgeDrift = 0.04;
        private const float MaxNudge = 0.06f, JumpRestSeconds = 2f;

        private GameObject host;
        private VideoPlayer player;
        private RenderTexture frame;
        private float jumpedAt = -JumpRestSeconds;
        private bool playing;

        public NaraeFilmVideo()
        {
            string file = Path.Combine(Application.streamingAssetsPath, NaraeFilmRules.VideoPath);
            if (!File.Exists(file))
            {
                Debug.LogWarning("장면 영상이 없어 그림으로 보여요: " + file);
                return;
            }
            host = new GameObject("NaraeFilmVideo");
            UnityEngine.Object.DontDestroyOnLoad(host);
            frame = new RenderTexture(Width, Height, 0) { name = "NaraeFilmVideo" };
            player = host.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.source = VideoSource.Url;
            player.url = file;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = frame;
            player.aspectRatio = VideoAspectRatio.Stretch;
            player.audioOutputMode = VideoAudioOutputMode.None;
#if UNITY_2022_2_OR_NEWER // 자동 검사(compile-check)의 2021.3 참조에는 이 항목이 없다
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // 장면 동안 게임이 멈춰 있어(timeScale 0) 기본 시계로는 안 흐른다
#endif
            player.errorReceived += OnError;
            player.Prepare();
        }

        private void OnError(VideoPlayer p, string message)
        {
            Debug.LogWarning("장면 영상을 못 읽어 그림으로 보여요: " + message);
            Dispose();
        }

        public bool Loading { get { return player != null && !player.isPrepared; } }

        public void Play()
        {
            if (player == null || !player.isPrepared) return;
            playing = true;
            player.Play();
        }

        /// <summary>그 자리에 멈춰 둔다(on) / 이어서 튼다(off). 건너뛸지 묻는 창이 떠 있는 동안 쓴다.</summary>
        public void Hold(bool on)
        {
            if (!playing || player == null) return;
            if (on) player.Pause();
            else player.Play();
        }

        /// <summary>매 프레임: 노래의 지금 위치(초)에 맞춘다. 노래가 기준이다.</summary>
        public void Follow(double songSeconds)
        {
            if (!playing || player == null || player.frame < 0) return;
            double drift = songSeconds - player.time;
            if (Math.Abs(drift) > JumpDrift)
            {
                if (!player.canSetTime || Time.unscaledTime - jumpedAt < JumpRestSeconds) return;
                jumpedAt = Time.unscaledTime;
                player.time = songSeconds;
                return;
            }
            if (!player.canSetPlaybackSpeed) return;
            float speed = Math.Abs(drift) > NudgeDrift ? 1f + Mathf.Clamp((float)drift * 0.3f, -MaxNudge, MaxNudge) : 1f;
            if (Mathf.Abs(player.playbackSpeed - speed) > 0.005f) player.playbackSpeed = speed;
        }

        /// <summary>지금 화면. 영상이 없거나 첫 화면이 아직이면 null.</summary>
        public Texture Frame { get { return playing && player != null && player.frame >= 0 ? frame : null; } }
        /// <summary>영상으로 보고 있는지(첫 화면을 기다리는 동안에도 true: 그 사이 예비 그림이 번쩍 나오지 않게).</summary>
        public bool Active { get { return playing && player != null; } }

        public void Dispose()
        {
            playing = false;
            if (player != null)
            {
                player.errorReceived -= OnError;
                player.Stop();
                player.targetTexture = null;
            }
            player = null;
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
            if (frame != null)
            {
                frame.Release();
                UnityEngine.Object.Destroy(frame);
            }
            frame = null;
        }
    }
}
