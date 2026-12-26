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

        /// <summary>
        /// 이 길로 나가면 마을에 닿는지. 길 안내 글·한 번 더 묻기·실제 이동이 모두 이 판단 하나를 쓴다.
        /// 마을과 이어진 1구역 아래 길은 늘 마을, 앞 구역 길은 밤에 시간이 없을 때만 마을이다. 나머지 길은 이어진 구역 이름을 적고 그리로 간다.
        /// 왜: "마을로 돌아가기"라고 적힌 길에서 서식지 고르는 지도가 뜨고, 밤에 마을로 가는 길에 앞 구역 이름이 적혀 글과 실제가 달랐다(사용자 지적).
        /// 별빛 숲 안의 두 구역은 시간이 흐르지 않아 밤이어도 앞 구역으로 갈 수 있다.
        /// </summary>
        public static bool LeadsToVillage(ZoneExitKind kind, int nextSlot, int lastSlot, bool inStarGrove)
        {
            return kind == ZoneExitKind.Village || (!inStarGrove && GoesHomeInstead(kind, nextSlot, lastSlot));
        }

        /// <summary>지도에서 바로 갈 때 시간대가 넉넉한지(바로 가기도 시간이 한 칸 흐른다).</summary>
        public static bool CanFastTravel(int nextSlot, int lastSlot)
        {
            return nextSlot <= lastSlot;
        }

        /// <summary>기능 스위치: 지도에서 지금 있는 지역을 골라 제자리에서 시간만 보내기.</summary>
        public static readonly bool StayEnabled = true;

        /// <summary>
        /// 지금 지역에서 시간을 보내면 될 시간대. 밤이라 더 흐를 시간이 없으면 -1.
        /// 왜: 이 지역에서 다른 시간대 라비를 기다리려면 옆 지역에 갔다 와야 해서 시간이 두 칸 흘렀다(사용자 지적).
        /// 도시락을 쓴 나들이는 다음 시간대가 지금과 같다. 그대로 쓰면 눌러도 시간이 안 흐르니 꼭 지금보다 뒤로 보낸다.
        /// </summary>
        public static int StaySlot(int currentSlot, int nextSlot, int lastSlot)
        {
            int slot = nextSlot > currentSlot ? nextSlot : currentSlot + 1;
            return StayEnabled && slot <= lastSlot ? slot : -1;
        }
    }
}
