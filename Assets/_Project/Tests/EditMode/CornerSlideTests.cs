// 역할: 갈림길·모퉁이에서 조작이 조금 어긋나도 안 걸리고, 벽을 정면으로 밀 때는 가만히 서 있고, 벽을 뚫지 않는지 지키는 테스트.
// 왜: 장터와 떠돌이 상인 사이 갈림길에서 조금만 잘못 눌러도 벽에 걸렸다(사용자 지적, 12-26).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CornerSlideTests
    {
        // 60프레임에서 한 프레임 걸음(빠르기 4.5타일/초)
        private const float Pace = 4.5f / 60f;
        private const float Diagonal = 0.70710678f;

        private static readonly float[][] Directions =
        {
            new[] { 1f, 0f }, new[] { -1f, 0f }, new[] { 0f, 1f }, new[] { 0f, -1f },
            new[] { Diagonal, Diagonal }, new[] { Diagonal, -Diagonal }, new[] { -Diagonal, Diagonal }, new[] { -Diagonal, -Diagonal },
        };

        private static List<DecorItem> VillageWithPeddler()
        {
            return new List<DecorItem>(VillageDecor.Generate(VillageDecor.VillageSeed)) { PeddlerRules.Body };
        }

        private static bool Free(float x, float y, List<DecorItem> decor)
        {
            return !VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, decor);
        }

        [Test]
        public void DiagonalSlidesAroundPeopleAndPosts()
        {
            // 둥근 것(상인)에 대각선으로 닿으면 예전에는 가로도 세로도 막혀 딱 붙었다. 네 대각선 모두, 어디에 닿든 돌아 나간다.
            var decor = new List<DecorItem> { new DecorItem { Kind = DecorKind.Peddler, X = 16f, Y = -3f } }; // 목장 안 빈 땅
            for (int d = 4; d < 8; d++)
                for (float off = -0.6f; off <= 0.601f; off += 0.1f)
                {
                    float ux = Directions[d][0], uy = Directions[d][1];
                    float x = 16f - ux * 1.2f - uy * off, y = -3f - uy * 1.2f + ux * off;
                    for (int i = 0; i < 60; i++) VillageMove.Step(ref x, ref y, ux * Pace, uy * Pace, decor);
                    Assert.Greater((x - 16f) * ux + (y + 3f) * uy, 0.7f, "방향 " + ux + "," + uy + " 어긋남 " + off.ToString("0.0"));
                }
        }

        [Test]
        public void StraightWalkPassesForkBesidePeddler()
        {
            // 사진 속 자리: 장터·상인과 정류장 사이 길목. 길 가장자리에 치우쳐 위·아래 키만 눌러도 상인 옆을 지나간다.
            var decor = VillageWithPeddler();
            for (float x0 = -13.4f; x0 <= -11.8f; x0 += 0.1f)
            {
                float x = x0, y = -9.6f;
                if (!Free(x, y, decor)) continue;
                for (int i = 0; i < 90; i++) VillageMove.Step(ref x, ref y, 0f, Pace, decor);
                Assert.Greater(y, PeddlerRules.StandY + 0.8f, "위로 " + x0.ToString("0.0"));
            }
        }

        [Test]
        public void HalfBodyOverHouseCornerSlidesPast()
        {
            // 몸이 반 넘게 걸린 집 모퉁이도 비켜 지나간다. 더 깊이 걸리면(정면) 멈춘다.
            var house = VillageLayout.Footprint(VillageSpot.Ranch);
            var decor = new List<DecorItem>();
            float x = house.XMax - 0.25f, y = house.Y - 0.8f;
            for (int i = 0; i < 60; i++) VillageMove.Step(ref x, ref y, 0f, Pace, decor);
            Assert.Greater(y, house.Y + 0.5f, "모퉁이를 돌아 위로");
            x = house.CenterX; y = house.Y - 0.8f;
            for (int i = 0; i < 60; i++) VillageMove.Step(ref x, ref y, 0f, Pace, decor);
            Assert.AreEqual(house.CenterX, x, 0.001f, "벽 가운데를 밀면 옆으로 흐르지 않는다");
            Assert.Less(y, house.Y);
        }

        [Test]
        public void VillageNeverSticksWhereASmallShiftWouldPass()
        {
            // 마을 어디서든 여덟 방향으로 걸어 보고, 멈춘 자리에서 조금만 비키면 지나갈 수 있었는데 멈춘 곳이 없는지 본다. 가는 동안 벽 속에 들어가지도 않는다.
            var decor = VillageDecor.Solid(VillageWithPeddler());
            var reach = VillageRoominess.Reach(decor, VillageLayout.BodyRadius, 0.1f);
            var stuck = new List<string>();
            for (int i = 0; i < reach.GetLength(0); i += 6)
                for (int j = 0; j < reach.GetLength(1); j += 6)
                {
                    if (!reach[i, j]) continue;
                    foreach (var d in Directions)
                    {
                        float x = i * 0.1f - VillageLayout.HalfWidth, y = j * 0.1f - VillageLayout.HalfHeight, px = x, py = y;
                        for (int f = 0; f < 40; f++)
                        {
                            px = x; py = y;
                            VillageMove.Step(ref x, ref y, d[0] * Pace, d[1] * Pace, decor);
                            float moved = (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                            Assert.LessOrEqual(moved, Pace + 0.0001f, "한 프레임에 걷는 빠르기보다 멀리 가지 않는다(동료가 끊겨 보인다)");
                        }
                        Assert.IsTrue(Free(x, y, decor), "벽 속 " + x + "," + y);
                        if (Math.Abs(x - px) + Math.Abs(y - py) > 0.002f) continue;
                        if (OneSideOpens(x, y, d[0], d[1], decor)) stuck.Add(x.ToString("0.00") + "," + y.ToString("0.00") + " (" + d[0].ToString("0.0") + "," + d[1].ToString("0.0") + ")");
                    }
                }
            Assert.IsEmpty(stuck, stuck.Count + "곳: " + string.Join(" / ", stuck.GetRange(0, Math.Min(12, stuck.Count))));
        }

        [Test]
        public void HoldingAKeyNeverTremblesInVillage()
        {
            // 오래 누르고 있을 때 나아가지도 않으면서 앞뒤·좌우로 왔다 갔다 하는 곳이 없다.
            var decor = VillageDecor.Solid(VillageWithPeddler());
            var reach = VillageRoominess.Reach(decor, VillageLayout.BodyRadius, 0.1f);
            for (int i = 0; i < reach.GetLength(0); i += 12)
                for (int j = 0; j < reach.GetLength(1); j += 12)
                    if (reach[i, j])
                        foreach (var d in Directions)
                            AssertSettles(i * 0.1f - VillageLayout.HalfWidth, j * 0.1f - VillageLayout.HalfHeight, d,
                                (ref float x, ref float y) => VillageMove.Step(ref x, ref y, d[0] * Pace, d[1] * Pace, decor), "마을");
        }

        [Test]
        public void HoldingAKeyNeverTremblesOrEntersWallsInHabitats()
        {
            foreach (HabitatId h in Enum.GetValues(typeof(HabitatId)))
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var spec = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(spec);
                    for (int cx = 1; cx < HabitatCatalog.Width; cx += 2)
                        for (int cy = 1; cy < HabitatCatalog.Height; cy += 2)
                        {
                            float x0 = cx + 0.37f, y0 = cy + 0.31f;
                            if (HabitatMove.Blocked(layout, x0, y0)) continue;
                            foreach (var d in Directions)
                            {
                                var end = AssertSettles(x0, y0, d, (ref float x, ref float y) => HabitatMove.Step(layout, ref x, ref y, d[0] * Pace, d[1] * Pace), h + " " + z);
                                Assert.IsFalse(HabitatMove.Blocked(layout, end[0], end[1]), h + " 벽 속");
                            }
                        }
                }
        }

        private delegate void Walk(ref float x, ref float y);

        private static float[] AssertSettles(float x, float y, float[] d, Walk step, string where)
        {
            const int Tail = 20;
            float mx = 0f, my = 0f, path = 0f;
            for (int f = 0; f < 140; f++)
            {
                if (f == 140 - Tail) { mx = x; my = y; path = 0f; }
                float px = x, py = y;
                step(ref x, ref y);
                path += (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
            }
            float net = (float)Math.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
            Assert.LessOrEqual(path, net * 1.6f + 0.05f, where + " 떨림 " + x.ToString("0.00") + "," + y.ToString("0.00") + " (" + d[0].ToString("0.0") + "," + d[1].ToString("0.0") + ")");
            return new[] { x, y };
        }

        /// <summary>옆으로 0.4타일 안에서 한쪽만 앞이 0.6타일 트이는지(두 쪽이 다 트이면 정면이라 멈추는 것이 맞다).</summary>
        private static bool OneSideOpens(float x, float y, float ux, float uy, List<DecorItem> decor)
        {
            bool l = SideOpens(x, y, ux, uy, 1f, decor), r = SideOpens(x, y, ux, uy, -1f, decor);
            return l != r;
        }

        private static bool SideOpens(float x, float y, float ux, float uy, float side, List<DecorItem> decor)
        {
            for (float o = 0.05f; o <= 0.401f; o += 0.05f)
            {
                float px = x - uy * o * side, py = y + ux * o * side;
                if (!Free(px, py, decor)) return false;
                bool open = true;
                for (float a = 0.1f; a <= 0.601f && open; a += 0.1f) open = Free(px + ux * a, py + uy * a, decor);
                if (open) return true;
            }
            return false;
        }

        [Test]
        public void PushingFlatWallDoesNotDriftOrTremble()
        {
            // 서식지 벽을 정면으로 밀면 자리가 그대로다. 대각선으로 밀면 한쪽으로만 고르게 미끄러진다.
            var layout = new HabitatLayout();
            for (int cy = 3; cy <= 17; cy++) layout.BlockCell(20, cy);
            float x = 19f, y = 10.2f;
            for (int i = 0; i < 30; i++) HabitatMove.Step(layout, ref x, ref y, Pace, 0f);
            float restX = x;
            for (int i = 0; i < 60; i++) HabitatMove.Step(layout, ref x, ref y, Pace, 0f);
            Assert.AreEqual(10.2f, y, 0.0001f);
            Assert.AreEqual(restX, x, 0.001f);
            for (int i = 0; i < 40; i++)
            {
                float before = y;
                HabitatMove.Step(layout, ref x, ref y, Pace * Diagonal, Pace * Diagonal);
                Assert.AreEqual(Pace * Diagonal, y - before, Pace * 0.15f, "고른 빠르기로 미끄러짐");
            }
        }

        [Test]
        public void LongFrameDoesNotJumpThroughThinThings()
        {
            // 화면이 한 번 크게 멈춰 걸음이 2타일이 되어도 한 칸짜리 벽을 건너뛰지 않는다.
            var layout = new HabitatLayout();
            for (int cy = 1; cy <= 18; cy++) layout.BlockCell(20, cy);
            float x = 19f, y = 10.2f;
            HabitatMove.Step(layout, ref x, ref y, 2f, 0f);
            Assert.Less(x, 20f);
        }

        [Test]
        public void WalksOutWhenSomeoneStandsOnTheSpot()
        {
            // 상인이 온 날 목동이 하필 그 자리에 있어도 갇히지 않는다.
            var decor = VillageWithPeddler();
            float x = PeddlerRules.StandX + 0.1f, y = PeddlerRules.StandY - 0.1f;
            for (int i = 0; i < 40; i++) VillageMove.Step(ref x, ref y, 0f, -Pace, decor);
            Assert.IsTrue(Free(x, y, decor));
            Assert.Less(y, PeddlerRules.StandY - 0.6f);
        }

        [Test]
        public void ExitTextNeverSharesPlaceWithExitSign()
        {
            // "서식지 지도" 표지가 "아래쪽 길 끝에서…" 글을 덮어 안 읽혔다. 표지가 키 안내 줄 위에 온전히 보이면 글은 쉰다.
            foreach (float s in new[] { 1f, 2f, 2.6667f })
                for (float anchor = 0f; anchor <= 700f * s; anchor += 2f * s)
                {
                    bool sign = VillageExitSignRules.SignVisible(anchor, 540f * s, s);
                    if (sign) Assert.LessOrEqual(anchor + VillageExitSignRules.BobRoom * s, 540f * s - VillageExitSignRules.KeyRowHeight * s, "키 안내 줄을 덮지 않는다");
                    Assert.IsFalse(sign && VillageExitSignRules.TextVisible(sign, false));
                    Assert.IsFalse(VillageExitSignRules.TextVisible(sign, true), "길 안내 화살표가 떠 있으면 글은 쉰다");
                }
            Assert.IsTrue(VillageExitSignRules.TextVisible(VillageExitSignRules.SignVisible(900f, 540f, 1f), false), "출구가 화면 밖이면 글로 알린다");
        }
    }
}
