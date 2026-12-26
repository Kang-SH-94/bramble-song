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
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int restSpot = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string restSpecies;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Vector2? stayAt;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pendingZone = -1;
            pendingArrival = ZoneExitKind.Village;
            carried = null;
            restSpot = -1;
            restSpecies = null;
            stayAt = null;
        }

        /// <summary>지금 지역에서 시간만 보냈다: 다시 연 같은 구역에서 목동을 있던 자리에 그대로 세운다.</summary>
        public static void SetStay(Vector2 position)
        {
            stayAt = position;
        }

        /// <summary>맡긴 자리를 꺼낸다(한 번만). 시간 보내기로 온 것이 아니면 null.</summary>
        public static Vector2? TakeStay()
        {
            var at = stayAt;
            stayAt = null;
            return at;
        }

        /// <summary>흔적 덤불 곁에서 쉬었다: 다시 연 같은 구역에서 그 자리(Spots 번호)에 그 라비를 숨기고 목동을 그 곁에 세운다.</summary>
        public static void SetRest(int spotIndex, string speciesId)
        {
            restSpot = spotIndex;
            restSpecies = speciesId;
        }

        /// <summary>맡긴 쉬기 값을 꺼낸다(한 번만). 없으면 -1·null.</summary>
        public static int TakeRest(out string speciesId)
        {
            int spot = restSpot;
            speciesId = restSpecies;
            restSpot = -1;
            restSpecies = null;
            return spot;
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
            // 쉬기 값(restSpot)은 TakeRest가 따로 꺼내므로 여기서는 구역 값만 비운다.
            pendingZone = -1;
            pendingArrival = ZoneExitKind.Village;
            carried = null;
            return zone;
        }
    }
}
