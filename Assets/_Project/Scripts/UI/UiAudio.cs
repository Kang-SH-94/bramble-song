// 역할: 메뉴·안내 화면이 "어떤 소리를 낼 때인지"만 알리는 곳. 실제 소리는 소리 스레드의 재생기가 이 알림을 받아 낸다.
// 붙이는 곳: 없음 (정적 도구).
// 받는 곳: 소리 스레드의 재생기 (SfxRequested, MusicRequested를 구독). 구독이 없으면 소리 없이 조용히 넘어간다 (작업 규칙 2번: 받는 쪽 확인 필요).
// 일시정지 중에도 들려야 하므로 재생기의 AudioSource는 ignoreListenerPause = true로 둔다.
using System;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    /// <summary>메뉴 효과음 자리. 소리 파일 이름과 맞추기 쉽게 숫자를 직접 적고 끝에만 더한다.</summary>
    public enum UiSfx
    {
        Move = 0,     // 칸 옮기기
        Confirm = 1,  // 고르기
        Back = 2,     // 뒤로, 닫기
        Change = 3,   // 옵션 값 바꾸기 (← →)
        Denied = 4,   // 흐린 칸을 눌렀다
        Open = 5,     // 일시정지 메뉴 열기
        Arm = 6,      // "한 번 더 누르면 확정" 첫 누름
        TutorialStep = 7, // 튜토리얼 단계 넘어감
        Saved = 8,    // 직접 저장 칸에 저장됨 (고르기 소리와 구분되게)
    }

    /// <summary>배경음 자리.</summary>
    public enum MusicCue
    {
        None = 0,
        Title = 1,     // 타이틀 화면
        Options = 2,   // 타이틀에서 연 옵션 (같은 곡을 이어도 된다)
        Tutorial = 3,
    }

    public static class UiAudio
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action<UiSfx> SfxRequested;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action<MusicCue> MusicRequested;

        /// <summary>마지막으로 요청한 배경음. 재생기가 늦게 켜져도 지금 곡을 알 수 있게 남긴다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static MusicCue CurrentMusic { get; private set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SfxRequested = null;
            MusicRequested = null;
            CurrentMusic = MusicCue.None;
        }

        public static void Play(UiSfx sfx)
        {
            if (SfxRequested != null) SfxRequested(sfx);
        }

        public static void RequestMusic(MusicCue cue)
        {
            if (CurrentMusic == cue) return;
            CurrentMusic = cue;
            if (MusicRequested != null) MusicRequested(cue);
        }
    }
}
