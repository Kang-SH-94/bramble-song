// 역할: 음악 플레이어의 몸통. 재생 목록의 노래를 배경음악 대신 틀고, 다음 곡으로 넘기고, 소리가 중요한 순간(테이밍·공연·이야기 장면 등)에는 쉬었다가 이어 튼다.
// 붙이는 곳: 직접 붙이지 않는다. Play를 누르면 스스로 하나 만들어진다(RuntimeInitializeOnLoadMethod).
// 고르는 규칙은 Logic/MusicPlayerRules, 소리는 AudioService(LoadSong·PlaySong), 그리기는 MusicPlayerHud·MusicPlayerScreen이 맡는다.
// 메모리: 풀어 둔 노래는 한 곡에 수십 MB라 늘 한 곡만 올린다. 쉬는 동안에는 그 곡도 내린다(공연 곡과 겹치지 않게).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public sealed class MusicPlayer : MonoBehaviour
    {
        private enum Phase { Stopped, Loading, Playing, Held }

        private const float PauseFade = 0.25f, RestFade = 0.5f, ResumeFade = 0.8f;
        /// <summary>"이전 곡"을 누를 때 이 시간(초)보다 많이 들었으면 앞 곡 대신 이 곡 처음으로 간다(다른 플레이어와 같게).</summary>
        private const double RestartAfter = 4;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static MusicPlayer Instance { get; private set; }
        // 서식지에서 악기를 꺼내 든 프레임. 켜고 끄기로 두면 화면을 떠날 때 켜진 채 남을 수 있어 프레임으로 적는다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int instrumentFrame = -10;
        // 위쪽 칸을 그린 프레임. 칸이 보이는 화면에서만 키(기본 P)를 받는다: 달래기·건물 창 위에서 목록 창이 열리지 않게.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int hudFrame = -10;

        private readonly List<BandSongId> queue = new List<BandSongId>();
        private readonly PlayerQueue picker = new PlayerQueue(n => Random.Range(0, n));
        private SaveData save; // 지금 목록의 주인. 다른 저장을 불러오면 멈춘다.
        private Phase phase = Phase.Stopped;
        private bool userPaused, resting;
        private float resumeAt, unloadAt = -1f, checkEndAt;
        private double position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            instrumentFrame = -10;
            hudFrame = -10;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!MusicPlayerRules.Enabled || Instance != null) return;
            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicPlayer>();
        }

        private void Awake() { Instance = this; }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        // ---------- 다른 코드가 읽고 부르는 것 ----------

        /// <summary>지금 고른 노래. 꺼져 있으면 null.</summary>
        public BandSongId? Current { get; private set; }
        /// <summary>노래가 울리는 중인지(사용자가 멈췄거나 쉬는 중이면 false).</summary>
        public bool Playing { get { return Current.HasValue && !userPaused && !resting; } }
        /// <summary>켜 두었지만 소리가 중요한 순간이라 잠깐 쉬는 중인지.</summary>
        public bool Resting { get { return Current.HasValue && !userPaused && resting; } }
        /// <summary>들은 자리(초).</summary>
        public double Position { get { return position; } }

        /// <summary>서식지에서 악기를 꺼내 든 동안 매 프레임 부른다. 내 연주와 노래가 섞이지 않게 쉰다.</summary>
        public static void NoteInstrumentOut() { instrumentFrame = Time.frameCount; }

        /// <summary>위쪽 칸을 그릴 때 부른다(MusicPlayerHud).</summary>
        public static void NoteHudDrawn() { hudFrame = Time.frameCount; }

        /// <summary>이 노래를 처음부터 튼다.</summary>
        public void Play(BandSongId song)
        {
            if (save == null || !MusicPlayerRules.IsPlayable(save, song)) return;
            Current = song;
            userPaused = false;
            position = 0;
            Hold(0f);
            resumeAt = 0f;
            PlayJournal.Write("음악", "틂 " + song);
        }

        /// <summary>멈춤 ↔ 이어 듣기. 아직 아무것도 안 틀었으면 목록 첫 곡부터(섞기면 아무 곡이나).</summary>
        public void TogglePause()
        {
            if (!Current.HasValue) { Step(1); return; }
            userPaused = !userPaused;
            if (userPaused) Hold(PauseFade);
            resumeAt = 0f;
            PlayJournal.Write("음악", userPaused ? "멈춤" : "이어 듣기");
        }

        /// <summary>다음(+1)·이전(-1) 곡.</summary>
        public void Step(int direction)
        {
            if (save == null) return;
            if (direction < 0 && Current.HasValue && position > RestartAfter) { Play(Current.Value); return; }
            MusicPlayerRules.Queue(save, Loc.Current, queue);
            var mode = MusicPlayerRules.ModeOf(save);
            var next = direction > 0 ? picker.Next(queue, Current, mode, false) : picker.Previous(queue, Current, mode);
            if (next.HasValue) Play(next.Value);
        }

        /// <summary>곡 안의 자리(0~1)로 옮긴다.</summary>
        public void Seek(float part)
        {
            if (!Current.HasValue) return;
            position = MusicPlayerRules.Seconds(Current.Value) * Mathf.Clamp01(part);
            if (phase == Phase.Playing) phase = Phase.Held; // 다음 Update가 새 자리에서 다시 튼다
        }

        /// <summary>플레이어를 끈다. 배경음악이 돌아온다.</summary>
        public void TurnOff()
        {
            Current = null;
            userPaused = false;
            position = 0;
            phase = Phase.Stopped;
            AudioService.FadeOutSong(RestFade);
            unloadAt = Time.unscaledTime + RestFade + 0.2f;
        }

        // ---------- 매 프레임 ----------

        private void Update()
        {
            var root = GameRoot.Instance;
            if (root == null) return;
            if (save != root.Save)
            {
                if (Current.HasValue) TurnOff();
                save = root.Save;
            }
            if (PlayInput.Music && Time.frameCount - hudFrame <= 1) MusicPlayerScreen.TryOpen(save);

            float now = Time.unscaledTime;
            bool rest = MusicPlayerRules.ShouldRest(SceneNow());
            if (resting && !rest) resumeAt = now + MusicPlayerRules.ResumeDelay;
            resting = rest;
            if (rest && (phase == Phase.Playing || phase == Phase.Loading)) Hold(RestFade);
            if (rest && phase == Phase.Held && unloadAt < 0f) unloadAt = now + RestFade + 0.2f;

            bool want = Playing;
            AudioService.DuckMusic(want);
            if (unloadAt >= 0f && now >= unloadAt)
            {
                unloadAt = -1f;
                if (!want) { AudioService.UnloadSong(); if (phase == Phase.Held) unloadAt = float.MaxValue; }
            }
            if (!want) return;
            // 창 포커스를 잃으면 AudioService가 소리를 모두 세운다. 그동안 "곡이 끝났다"로 잘못 보지 않게 기다린다.
            if (PauseService.Has(PauseReason.FocusLost)) { checkEndAt = now + 0.5f; return; }

            if (phase == Phase.Held || phase == Phase.Stopped)
            {
                if (now < resumeAt) return;
                AudioService.LoadSong(BandScoreBook.Get(Current.Value).StemKeys);
                unloadAt = -1f;
                phase = Phase.Loading;
            }
            if (phase == Phase.Loading)
            {
                if (!AudioService.SongReady) return;
                if (!AudioService.SongHasSound) { TurnOff(); return; } // 소리를 아직 안 만든 저장소(AudioService가 경고를 남긴다)
                AudioService.PlaySong(position, position > 0 ? ResumeFade : 0f);
                phase = Phase.Playing;
                checkEndAt = now + 0.5f;
                return;
            }
            double at;
            if (AudioService.TryGetSongTime(out at)) { if (at > 0 || now >= checkEndAt) position = at; }
            else if (now >= checkEndAt) PlayAfterEnd();
        }

        private void PlayAfterEnd()
        {
            MusicPlayerRules.Queue(save, Loc.Current, queue);
            var next = picker.Next(queue, Current, MusicPlayerRules.ModeOf(save), true);
            if (next.HasValue) Play(next.Value); else TurnOff();
        }

        private void Hold(float fade)
        {
            AudioService.FadeOutSong(fade);
            phase = Phase.Held;
            unloadAt = -1f;
        }

        private static PlayerScene SceneNow()
        {
            var ui = UiRoot.Instance;
            return new PlayerScene
            {
                SoundFocus = AudioService.InCalmFocus,
                Story = ui != null && (ui.IsOpen<BrambleSong.Story.StoryScreen>() || ui.IsOpen<BrambleSong.Story.StoryFilmScreen>()),
                InstrumentOut = Time.frameCount - instrumentFrame <= 1,
                Danger = AudioService.CurrentMusicKey == SoundKeys.MusicBattle,
                Title = PauseService.Has(PauseReason.Title),
            };
        }
    }
}
