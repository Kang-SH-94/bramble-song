// 역할: 달래기 화면의 큰 라비 그림이 판마다 어느 쪽을 보고 시작할지 정하는 seed를 고른다(무작위).
// 붙이는 곳: 없음 (정적 도구). CalmHud.DrawPortrait가 그릴 때마다 Seed(판, 종)을 부른다.
// 왜 따로 두나: 시작을 기다리는 동안(판 없음)과 판이 시작된 뒤에 seed가 달라지면 시작 순간 그림이 홱 뒤집힌다.
//   그래서 "기다림 → 시작"은 같은 seed를 이어 쓰고, 판이 끝나거나 다른 종이 오면 새로 뽑는다.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class PortraitFacingPicker
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static object lastSession;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string lastId;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastSession = null;
            lastId = null;
            seed = 0;
        }

        /// <summary>판(session, 없으면 null)과 종 id에 맞는 방향 seed. 할당 없음(매 프레임 불려도 된다).</summary>
        public static int Seed(object session, string id)
        {
            bool newId = id != lastId;
            bool sessionEnded = session == null && lastSession != null;      // 판이 끝나 다시 기다림
            bool switched = session != null && lastSession != null && !ReferenceEquals(session, lastSession); // 기다림 없이 다음 판
            if (newId || sessionEnded || switched || lastId == null)
                seed = Random.Range(int.MinValue, int.MaxValue);              // 무작위 시작(노래 테스트 포함)
            lastSession = session;
            lastId = id;
            return seed;
        }
    }
}
