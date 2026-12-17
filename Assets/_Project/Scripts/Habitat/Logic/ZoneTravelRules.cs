// 역할: 구역 사이를 옮길 때 시간이 흐르는지, 늦은 밤에 막히는지 정하는 규칙(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatController.UseExit/TravelTo와 지도(RegionMapPanel)의 바로 가기가 부른다.
// 왜: 다른 지역으로 옮기면 앞 구역으로 돌아가는 길이어도 늘 시간이 한 칸 흐른다(사용자 결정).
//     대신 돌아간 지역은 처음 온 것처럼 라비·재료가 다시 생긴다(ZoneMemoryRules.ResetZoneGathered).
namespace BrambleSong.Logic
{
    public static class ZoneTravelRules
    {
        /// <summary>이 길로 옮기면 시간대가 한 칸 흐르는지. 마을 길(서식지 나가기) 말고는 모두 흐른다.</summary>
        public static bool CostsTime(ZoneExitKind kind)
        {
            return kind != ZoneExitKind.Village;
        }

        /// <summary>늦어서(더 흐를 시간대가 없어서) 이 길로 못 가는지.</summary>
        public static bool TooLate(ZoneExitKind kind, int nextSlot, int lastSlot)
        {
            return CostsTime(kind) && nextSlot > lastSlot;
        }

        /// <summary>
        /// 밤에 앞 구역으로 돌아가는 길을 쓰면, 시간이 남지 않아 그 구역에 들르지 않고 곧장 마을로 돌아간다.
        /// 2·3구역에는 마을 길이 없어서, 이것이 없으면 밤에 깊은 구역에 갇힌다.
        /// </summary>
        public static bool GoesHomeInstead(ZoneExitKind kind, int nextSlot, int lastSlot)
        {
            return kind == ZoneExitKind.Back && nextSlot > lastSlot;
        }

        /// <summary>지도에서 바로 갈 때 시간대가 넉넉한지(바로 가기도 시간이 한 칸 흐른다).</summary>
        public static bool CanFastTravel(int nextSlot, int lastSlot)
        {
            return nextSlot <= lastSlot;
        }
    }
}
