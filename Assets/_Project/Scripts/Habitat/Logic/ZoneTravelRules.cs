// 역할: 구역 사이를 옮길 때 시간이 흐르는지, 늦은 밤에 막히는지 정하는 규칙(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatController.UseExit/TravelTo가 부른다.
// 왜: 구역을 옮길 때마다 시간대가 흘러, 왔던 길로 앞 구역에 돌아가기만 해도 하루가 줄었다.
//     들어갈 때(더 깊은 구역·샛길)만 시간을 쓰고, 앞 구역으로 돌아가는 길은 시간이 흐르지 않는다(사용자 결정).
namespace BrambleSong.Logic
{
    public static class ZoneTravelRules
    {
        /// <summary>이 길로 옮기면 시간대가 한 칸 흐르는지.</summary>
        public static bool CostsTime(ZoneExitKind kind)
        {
            return kind == ZoneExitKind.Next || kind == ZoneExitKind.Side;
        }

        /// <summary>늦어서(더 흐를 시간대가 없어서) 이 길로 못 가는지. 시간이 안 드는 길은 늘 갈 수 있다.</summary>
        public static bool TooLate(ZoneExitKind kind, int nextSlot, int lastSlot)
        {
            return CostsTime(kind) && nextSlot > lastSlot;
        }
    }
}
