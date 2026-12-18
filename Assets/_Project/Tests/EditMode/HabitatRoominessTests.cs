// 역할: 서식지 구역마다 몸이 걸리는 좁은 구석이 없는지, 모서리에 스쳐도 비켜 지나가는지 지키는 테스트.
// 왜: 마을 다리 끼임 뒤 서식지도 재검사했더니 숲 벽 홈·물과 벽 사이 틈에 몸이 들어가 걸렸다(사용자 요청 12-19).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatRoominessTests
    {
        private static System.Collections.Generic.IEnumerable<HabitatSpec> AllZones()
        {
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++) yield return HabitatCatalog.Zone(h, z);
                for (int z = StarGroveRules.FirstZone; z < StarGroveRules.FirstZone + StarGroveRules.ZoneCount; z++) yield return HabitatCatalog.Zone(h, z);
            }
        }

        [Test]
        public void NoNarrowPocketsInAnyZone()
        {
            foreach (var spec in AllZones())
            {
                var layout = HabitatLayout.Generate(spec);
                foreach (var part in HabitatRoominess.FindNarrowPockets(layout, spec.Entrance))
                {
                    var c = HabitatRoominess.CellOf(part[0]);
                    Assert.Less(part.Count, HabitatRoominess.AllowedPocketSamples, spec.Id + " 구역" + spec.Zone + " 좁은 틈 " + c.X + "," + c.Y);
                }
            }
        }

        [Test]
        public void FilledPocketsKeepEveryExitAndSpotReachable()
        {
            // 메우기 나무가 출구·덤불 곁을 막지 않았다: 입구에서 모든 출구 칸, 모든 덤불(또는 그 곁)에 걸어서 닿는다.
            foreach (var spec in AllZones())
            {
                var layout = HabitatLayout.Generate(spec);
                foreach (var e in spec.Exits)
                    Assert.IsTrue(ReachNear(layout, spec.Entrance, e.At), spec.Id + " 구역" + spec.Zone + " 출구 " + e.At.X + "," + e.At.Y);
                foreach (var s in spec.Spots)
                    Assert.IsTrue(ReachNear(layout, spec.Entrance, s), spec.Id + " 구역" + spec.Zone + " 덤불 " + s.X + "," + s.Y);
            }
        }

        private static bool ReachNear(HabitatLayout layout, GridPoint from, GridPoint t)
        {
            for (int d = 0; d < 5; d++)
            {
                var p = new GridPoint(t.X + (d == 1 ? 1 : d == 2 ? -1 : 0), t.Y + (d == 3 ? 1 : d == 4 ? -1 : 0));
                if (!layout.IsBlocked(p.X, p.Y) && layout.Reachable(from, p)) return true;
            }
            return false;
        }

        [Test]
        public void GrazingATreeSlidesAround()
        {
            // 나무 한 칸 모서리에 몸 끝만 걸리게 곧장 걸어도 옆으로 비켜 지나간다(예전엔 딱 멈췄다).
            var layout = new HabitatLayout();
            layout.BlockCell(20, 10);
            foreach (float y0 in new[] { 10.85f, 10.95f, 9.85f, 9.75f })
            {
                float x = 18f, y = y0;
                Assert.IsTrue(HabitatMove.Blocked(layout, 19.8f, y), "정말 부딪히는 높이 " + y0);
                for (int i = 0; i < 80; i++) HabitatMove.Step(layout, ref x, ref y, 0.06f, 0f);
                Assert.Greater(x, 21.5f, "나무 옆 " + y0);
            }
        }

        [Test]
        public void WallStillStopsHeadOn()
        {
            // 넓은 벽에 정면으로 걸으면 비키지 않고 멈춘다.
            var layout = new HabitatLayout();
            for (int y = 5; y <= 15; y++) layout.BlockCell(20, y);
            float x = 18f, py = 10.2f;
            for (int i = 0; i < 60; i++) HabitatMove.Step(layout, ref x, ref py, 0.06f, 0f);
            Assert.Less(x, 20f);
            Assert.AreEqual(10.2f, py, 0.001f);
        }

        [Test]
        public void ControllerBoxMatchesOldRule()
        {
            // 상자 모양이 예전 컨트롤러 규칙과 같다: 반폭 0.3, 발밑에서 위로 0.3.
            var layout = new HabitatLayout();
            layout.BlockCell(10, 10);
            Assert.IsTrue(HabitatMove.Blocked(layout, 9.75f, 9.75f), "오른쪽 위 귀퉁이가 칸에 닿음");
            Assert.IsFalse(HabitatMove.Blocked(layout, 9.65f, 9.65f));
            Assert.IsFalse(HabitatMove.Blocked(layout, 10.5f, 11.0f), "발밑이 칸 위 끝이면 닿지 않음");
        }
    }
}
