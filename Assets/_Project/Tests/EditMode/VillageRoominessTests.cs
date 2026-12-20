// 역할: 마을 길에 몸이 걸리는 좁은 틈이 없는지, 다리·모서리를 막힘 없이 지나가는지 지키는 테스트.
// 왜: 목장 쪽 다리 끝과 소소(파란 모자 이웃) 쪽 개울가에서 목동이 자주 걸렸다(사용자 지적, 12-19).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageRoominessTests
    {
        private const float Step = 0.1f;

        private static List<DecorItem> Village()
        {
            return VillageDecor.Generate(VillageDecor.VillageSeed);
        }

        private static bool Near(bool[,] reach, float x, float y, float radius)
        {
            int w = reach.GetLength(0), h = reach.GetLength(1);
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    if (!reach[i, j]) continue;
                    float dx = i * Step - VillageLayout.HalfWidth - x, dy = j * Step - VillageLayout.HalfHeight - y;
                    if (dx * dx + dy * dy <= radius * radius) return true;
                }
            return false;
        }

        [Test]
        public void RoomyBodyReachesEveryDoorNeighborAndExit()
        {
            // 넉넉한 몸(양쪽 0.25타일 여유)으로도 모든 문·이웃·출구에 닿아야 한다: 가는 길에 비집고 지나는 틈이 없다.
            var roomy = VillageRoominess.Reach(Village(), VillageRoominess.RoomyRadius, Step);
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                float dx, dy;
                VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                Assert.IsTrue(Near(roomy, dx, dy, VillageLayout.InteractRadius * 0.8f), (VillageSpot)i + " 문");
            }
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float nx, ny;
                NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                Assert.IsTrue(Near(roomy, nx, ny, VillageLayout.InteractRadius * 0.9f), (NeighborId)i + " 이웃");
            }
            var e = VillageLayout.Exit;
            Assert.IsTrue(Near(roomy, e.CenterX, e.Y + 0.7f, 0.6f), "출구");
        }

        [Test]
        public void RoomyBodyCrossesBridgeAndWalksStreamBankBesidePen()
        {
            var roomy = VillageRoominess.Reach(Village(), VillageRoominess.RoomyRadius, Step);
            var b = VillageLayout.Bridge;
            Assert.IsTrue(Near(roomy, b.XMax + 1.0f, b.Y + b.H / 2, 0.2f), "다리를 건너 목장 쪽");
            // 개울과 방목지 울타리 사이 길: 소소(파란 모자 이웃) 옆을 지나 아래로 넉넉히 걸어 내려간다.
            float sx, sy;
            NeighborRules.PositionOf(NeighborId.Soso, out sx, out sy);
            Assert.IsTrue(Near(roomy, sx - 1.2f, sy - 1.5f, 0.6f), "소소 옆 개울가 길");
        }

        [Test]
        public void NoLargeNarrowPockets()
        {
            // 몸이 겨우 들어가는 틈·골목·구석: 둥근 물건이 벽에 닿는 작은 모서리만 남아야 한다.
            var decor = Village();
            var thin = VillageRoominess.Reach(decor, VillageLayout.BodyRadius, Step);
            var roomy = VillageRoominess.Reach(decor, VillageRoominess.RoomyRadius, Step);
            var narrow = VillageRoominess.FindNarrow(thin, roomy, Step);
            int w = narrow.GetLength(0), h = narrow.GetLength(1);
            var seen = new bool[w, h];
            var queue = new Queue<int>();
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    if (!narrow[i, j] || seen[i, j]) continue;
                    int count = 0;
                    seen[i, j] = true;
                    queue.Enqueue(j * w + i);
                    while (queue.Count > 0)
                    {
                        int cur = queue.Dequeue();
                        int cx = cur % w, cy = cur / w;
                        count++;
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[nx, ny] || !narrow[nx, ny]) continue;
                            seen[nx, ny] = true;
                            queue.Enqueue(ny * w + nx);
                        }
                    }
                    Assert.Less(count, VillageRoominess.AllowedPocketCells,
                        "좁은 틈 " + (i * Step - VillageLayout.HalfWidth).ToString("0.0") + "," + (j * Step - VillageLayout.HalfHeight).ToString("0.0"));
                }
        }

        /// <summary>한 방향 입력만으로 n프레임 걸은 뒤 자리.</summary>
        private static void Walk(ref float x, ref float y, float dx, float dy, int frames, List<DecorItem> decor)
        {
            for (int i = 0; i < frames; i++) VillageMove.Step(ref x, ref y, dx, dy, decor);
        }

        [Test]
        public void HoldingRightCrossesBridgeFromAnyLaneHeight()
        {
            // 다리 앞 길 어느 높이에서든 → 키만 누르고 있으면 다리를 건너 목장 쪽 땅에 닿는다(다리 끝에서 멈추지 않음).
            var decor = Village();
            var b = VillageLayout.Bridge;
            for (float y0 = b.Y - 0.1f; y0 <= b.YMax + 0.25f; y0 += 0.1f)
            {
                float x = b.X - 1.2f, y = y0;
                if (VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, decor)) continue;
                Walk(ref x, ref y, 0.08f, 0f, 200, decor);
                Assert.Greater(x, b.XMax + 0.5f, "시작 높이 " + y0.ToString("0.00"));
            }
        }

        [Test]
        public void GrazingRoundThingsSlidesAround()
        {
            // 가로등 기둥 가장자리에 몸이 살짝 걸리게 곧장 걸어도 옆으로 비켜 지나간다.
            // 양옆이 트인 가로등(큰길가, 아랫길 모퉁이). 다른 가로등은 한쪽이 건물에 붙어 지나갈 수 없다.
            var lamp = VillageLayout.Props[3];
            var decor = new List<DecorItem>();
            float reach = VillageLayout.BodyRadius + VillageDecor.TrunkRadius(DecorKind.Lamp);
            foreach (float off in new[] { 0.15f, -0.15f, 0.3f, -0.3f })
            {
                float x = lamp.X - 1.5f, y = lamp.Y + off;
                Assert.Less(System.Math.Abs(off), reach, "정말 부딪히는 높이");
                if (VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, decor)) continue;
                Walk(ref x, ref y, 0.06f, 0f, 80, decor);
                Assert.Greater(x, lamp.X + 0.6f, "가로등 옆 " + off);
            }
        }

        [Test]
        public void WallStillStopsHeadOn()
        {
            // 곧은 벽(마을 서쪽 울타리)에 정면으로 걸으면 비키지 않고 멈춘다(엉뚱하게 미끄러지지 않음).
            var fence = VillageLayout.TownFence;
            float x = fence.X + 1.0f, y = -6.0f, y0 = y;
            Walk(ref x, ref y, -0.08f, 0f, 60, null);
            Assert.Greater(x, fence.X);
            Assert.AreEqual(y0, y, 0.001f);
        }
    }
}
