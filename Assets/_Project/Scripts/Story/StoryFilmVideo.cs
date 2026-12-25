// 역할: 도입 장면(StoryFilmScreen)의 그림 자리에 움직이는 영상을 틀어 준다. 영상이 없거나 못 읽으면 화면이 지금 수채 그림을 그대로 쓴다.
// 붙이는 곳: 없음. StoryFilmScreen이 열 때 만들고 닫을 때 Dispose로 지운다.
// 왜 시험판에서만: 지금 영상은 클링 무료판으로 만든 보기용이라 로고가 찍혀 있고 상업 이용이 안 된다(CREDITS.md).
//     그래서 파일을 Assets 밖(DevMedia/StoryFilm)에 두고, 이 코드의 알맹이도 테스터 버전(LABI_TESTER)에서만 컴파일한다.
//     공유용 빌드에는 DevMediaBuildCopy가 파일을 옮겨 담는다. 출시 빌드에는 영상도 재생기도 들어가지 않는다.
// 정식 영상이 생기면: 상업 이용이 되는 파일로 바꾸고 #if를 걷어 낸다.
using System;
using UnityEngine;
#if UNITY_EDITOR || LABI_TESTER
using System.IO;
using BrambleSong.Logic;
using UnityEngine.Video;
#endif

namespace BrambleSong.Story
{
    public sealed class StoryFilmVideo : IDisposable
    {
#if UNITY_EDITOR || LABI_TESTER
        // 영상 원본 크기. 화면에 맞춰 늘리는 일은 StoryFilmScreen이 한다.
        private const int Width = 1280, Height = 720;

        private readonly VideoPlayer[] players = new VideoPlayer[StoryFilmRules.SceneCount];
        private readonly RenderTexture[] frames = new RenderTexture[StoryFilmRules.SceneCount];
        private GameObject host;

        public StoryFilmVideo()
        {
            if (!TesterMode.On) return; // 끄면 출시판처럼 그림으로 보인다
            for (int i = 0; i < players.Length; i++)
            {
                // 에디터: 저장소 맨 위의 DevMedia. 개발 빌드: <게임>_Data 안의 DevMedia(DevMediaBuildCopy가 넣는다).
                string root = Application.isEditor ? Path.GetDirectoryName(Application.dataPath) : Application.dataPath;
                string file = Path.Combine(root, StoryFilmRules.DevVideoFolder, StoryFilmRules.DevVideoName(i));
                if (File.Exists(file)) Prepare(i, file);
            }
        }

        private void Prepare(int i, string file)
        {
            if (host == null)
            {
                host = new GameObject("StoryFilmVideo");
                UnityEngine.Object.DontDestroyOnLoad(host); // 도입 중에 마을 화면이 열려도 끊기지 않게
            }
            frames[i] = new RenderTexture(Width, Height, 0) { name = "StoryFilmVideo" + i };
            var p = host.AddComponent<VideoPlayer>();
            p.playOnAwake = false;
            p.isLooping = false;
            p.skipOnDrop = true;
            p.source = VideoSource.Url;
            p.url = file;
            p.renderMode = VideoRenderMode.RenderTexture;
            p.targetTexture = frames[i];
            p.aspectRatio = VideoAspectRatio.Stretch;
            p.audioOutputMode = VideoAudioOutputMode.None; // 음악은 게임의 자장가를 쓴다
#if UNITY_2022_2_OR_NEWER // 자동 검사(compile-check)의 2021.3 참조에는 이 항목이 없다
            // 도입 동안 게임이 멈춰 있어(timeScale 0) 기본 시계로는 영상이 첫 장면에 멈춘다.
            p.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
#endif
            p.errorReceived += OnError;
            players[i] = p;
            p.Prepare();
        }

        // 못 읽는 영상은 버리고 그 장면은 그림으로 보인다.
        private void OnError(VideoPlayer p, string message)
        {
            Debug.LogWarning("도입 영상을 못 읽어 그림으로 보여요: " + message);
            for (int i = 0; i < players.Length; i++)
                if (players[i] == p) Release(i);
        }

        /// <summary>이 장면에 쓸 영상이 있지만 아직 준비 중인지.</summary>
        public bool Loading(int scene)
        {
            return players[scene] != null && !players[scene].isPrepared;
        }

        /// <summary>장면이 시작될 때 부른다. 영상을 틀었으면 true, 없거나 준비가 안 됐으면 false(그 장면은 끝까지 그림).</summary>
        public bool Begin(int scene)
        {
            var p = players[scene];
            if (p == null || !p.isPrepared) return false;
            p.Play();
            return true;
        }

        /// <summary>영상이 살아 있는지(트는 중에 오류가 나면 false가 되어 그림으로 돌아간다).</summary>
        public bool Has(int scene) { return players[scene] != null; }

        /// <summary>지금 장면 화면. 첫 화면이 나오기 전에는 null(검은 화면이 번쩍하지 않게 그리지 않는다).</summary>
        public Texture Frame(int scene)
        {
            var p = players[scene];
            return p != null && p.frame >= 0 ? frames[scene] : null;
        }

        /// <summary>다 본 장면을 치운다(영상 셋을 끝까지 들고 있지 않는다). 여러 번 불러도 된다.</summary>
        public void Release(int scene)
        {
            var p = players[scene];
            if (p != null)
            {
                p.errorReceived -= OnError;
                p.Stop();
                p.targetTexture = null;
                UnityEngine.Object.Destroy(p);
                players[scene] = null;
            }
            if (frames[scene] != null)
            {
                frames[scene].Release();
                UnityEngine.Object.Destroy(frames[scene]);
                frames[scene] = null;
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < players.Length; i++) Release(i);
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
        }
#else
        // 출시 빌드: 영상이 없다. 늘 그림으로 보인다.
        public bool Loading(int scene) { return false; }
        public bool Begin(int scene) { return false; }
        public bool Has(int scene) { return false; }
        public Texture Frame(int scene) { return null; }
        public void Release(int scene) { }
        public void Dispose() { }
#endif
    }
}
