// 역할: 서식지 구역을 옮길 때 다음 구역으로 넘길 값(몇 번 구역, 어느 길로 왔는지, 이번 나들이 결과)을 잠깐 맡아 둔다.
// 붙이는 곳: 없음 (정적 클래스). HabitatController가 구역 출구에서 채우고, 다음 구역의 Begin이 꺼내 쓴다.
// 왜: 구역을 옮기면 서식지 화면을 새로 만든다(GameRoot.GoTo). 화면 오브젝트가 지워져도 "다녀왔어요" 창에 쌓인
//     결과(길들인 라비, 재료, 멜)는 마을로 돌아갈 때까지 이어져야 한다.
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public static class HabitatZoneTravel
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int pendingZone = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static ZoneExitKind pendingArrival;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static VisitSummary carried;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pendingZone = -1;
            pendingArrival = ZoneExitKind.Village;
            carried = null;
        }

        /// <summary>다음 서식지 화면이 열 구역과 이어 쓸 결과를 맡긴다.</summary>
        public static void Set(int zone, ZoneExitKind arrival, VisitSummary summary)
        {
            pendingZone = zone;
            pendingArrival = arrival;
            carried = summary;
        }

        /// <summary>
        /// 맡긴 값을 꺼낸다(한 번만). 지도에서 바로 들어오면 맡긴 것이 없어 1구역(0번), 마을 길로 도착, 새 결과다.
        /// </summary>
        public static int Take(out ZoneExitKind arrival, out VisitSummary summary)
        {
            int zone = pendingZone < 0 ? 0 : pendingZone;
            arrival = pendingZone < 0 ? ZoneExitKind.Village : pendingArrival;
            summary = carried;
            ResetStatics();
            return zone;
        }
    }
}
