// 역할: 게임 멈춤 한곳. 이유(메뉴, 포커스 잃음, 타이틀, 튜토리얼)가 하나라도 있으면 시간을 멈추고 놀이 입력을 끈다.
// 붙이는 곳: 없음 (정적 도구). 놀이 화면은 PauseService.IsPaused(또는 GameRoot.FocusPaused)를 읽어 멈춘다.
// 놀이 입력을 끄는 이유: 멈춘 사이 손을 뗀 키가 "눌린 채" 남지 않게 한다 (작업 규칙 2번 포커스 규칙).
using System;
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class PauseService
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly PauseState state = new PauseState();

        /// <summary>멈춤이 시작되거나 풀렸을 때 울린다. 받는 곳: UiRoot(포커스 안내), 소리 스레드(음악 낮추기 등, 필요하면).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action<bool> PausedChanged;

        /// <summary>
        /// 화면이 Esc를 스스로 쓰는 중이면(대화창 등) true를 돌려주는 함수를 넣는다. 하나라도 true면 Esc로 일시정지 메뉴를 열지 않는다.
        /// 예: PauseService.EscBlockers.Add(() => dialogOpen); 화면을 닫을 때 Remove 한다.
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static readonly List<Func<bool>> EscBlockers = new List<Func<bool>>();

        public static bool IsPaused { get { return state.IsPaused; } }
        public static PauseReason Reasons { get { return state.Reasons; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            state.Clear();
            PausedChanged = null;
            EscBlockers.Clear();
        }

        public static bool Has(PauseReason reason)
        {
            return state.Has(reason);
        }

        public static void Set(PauseReason reason, bool on)
        {
            bool wasPaused = state.IsPaused;
            if (!state.Set(reason, on)) return;
            if (wasPaused == state.IsPaused) return;
            Apply();
            if (PausedChanged != null) PausedChanged(state.IsPaused);
        }

        public static bool EscBlocked()
        {
            for (int i = 0; i < EscBlockers.Count; i++)
                if (EscBlockers[i] != null && EscBlockers[i]()) return true;
            return false;
        }

        private static void Apply()
        {
            bool paused = state.IsPaused;
            // 놀이 시간·물리를 멈춘다. 메뉴는 Time.unscaledDeltaTime과 AudioSettings.dspTime으로 움직인다.
            Time.timeScale = paused ? 0f : 1f;
            // 놀이 소리도 멈춘다. 메뉴 소리·배경음 재생기는 ignoreListenerPause = true라 계속 들린다.
            AudioListener.pause = paused;
            if (GameInput.Gameplay != null)
            {
                if (paused) GameInput.Gameplay.Disable();
                else if (!GameInput.IsRebinding) GameInput.Gameplay.Enable();
            }
        }
    }
}
