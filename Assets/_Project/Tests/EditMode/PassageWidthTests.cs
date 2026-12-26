// 역할: 맵 위에 "그날만 놓이는 것"(노래하는 돌, 별똥별, 나래, 상인, 자리를 옮긴 소소, 잠긴 길 바위)이 길을 막거나 좁히지 않는지 검사한다.
// 붙이는 곳: 없음 (자동 테스트). 늘 같은 지형의 좁은 틈은 HabitatRoominessTests·VillageRoominessTests가 본다.
// 왜: 지형만 보면 넉넉해도, 돌 하나가 길목 가운데 서면 몸을 비집고 지나가야 한다(통행로 재확인 요청 12-25).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PassageWidthTests
    {
        private const int Days = 40;

        private static float Dist2(float ax, float ay, float bx, float by) { return (ax - bx) * (ax - bx) + (ay - by) * (ay - by); }

        private static bool Near(bool[,] set, float x, float y, float range, float step, float offX, float offY)
        {
            int k = (int)System.Math.Ceiling(range / step);
            int ci = (int)System.Math.Round((x + offX) / step), cj = (int)System.Math.Round((y + offY) / step);
            for (int i = ci - k; i <= ci + k; i++)
                for (int j = cj - k; j <= cj + k; j++)
                    if (i >= 0 && j >= 0 && i < set.GetLength(0) && j < set.GetLength(1) && set[i, j]
                        && Dist2(i * step, j * step, x + offX, y + offY) <= range * range) return true;
            return false;
        }

        private static bool[,] Roomy(HabitatLayout layout, GridPoint start)
        {
            return HabitatRoominess.Reach(layout, start, HabitatRoominess.RoomyHalf, HabitatRoominess.RoomyDown, HabitatRoominess.RoomyUp);
        }

        /// <summary>넉넉한 몸으로 닿아야 하는데 못 닿는 곳들.</summary>
        private static List<string> Missing(HabitatSpec zone, bool[,] roomy, bool party)
        {
            var bad = new List<string>();
            foreach (var e in zone.Exits)
                if (!ZoneLockRules.BlocksWay(e, party) && !Near(roomy, e.At.X + 0.5f, e.At.Y + 0.5f, 1.5f, HabitatRoominess.Step, 0, 0)) bad.Add(e.Kind + " 출구 " + e.At.X + "," + e.At.Y);
            for (int i = 0; i < zone.Spots.Length; i++)
                if (!Near(roomy, zone.Spots[i].X + 0.5f, zone.Spots[i].Y + 0.5f, 1.6f, HabitatRoominess.Step, 0, 0)) bad.Add("덤불 " + zone.Spots[i].X + "," + zone.Spots[i].Y);
            foreach (var n in zone.Nodes)
                if (!Near(roomy, n.X + 0.5f, n.Y + 0.5f, 1.6f, HabitatRoominess.Step, 0, 0)) bad.Add("재료 " + n.X + "," + n.Y);
            return bad;
        }

        private static HabitatLayout Locked(HabitatSpec zone, bool party)
        {
            var layout = HabitatLayout.Generate(zone);
            foreach (var e in zone.Exits)
                if (ZoneLockRules.BlocksWay(e, party))
                    foreach (var c in ZoneLockRules.Cells(e)) layout.BlockCell(c.X, c.Y);
            return layout;
        }

        [Test]
        public void EveryZoneHasRoomyWaysWithRocksClosedAndOpen()
        {
            var bad = new List<string>();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                for (int z = 0; z < StarGroveRules.FirstZone + StarGroveRules.ZoneCount; z++)
                {
                    if (z > 2 && !StarGroveRules.IsGroveZone(z)) continue;
                    var zone = HabitatCatalog.Zone(h, z);
                    foreach (bool party in new[] { false, true })
                        foreach (var m in Missing(zone, Roomy(Locked(zone, party), zone.Entrance), party)) bad.Add(h + " " + (z + 1) + "구역 " + m);
                }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void EventThingsNeverSqueezeTheWay()
        {
            var bad = new List<string>();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                for (int z = 0; z <= 2; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var clean = Locked(zone, false);
                    var avoid = new List<GridPoint>();
                    foreach (var g in zone.Gates) avoid.Add(g.At);
                    avoid.AddRange(zone.Nodes);
                    if (zone.HasClearSpot) avoid.Add(zone.ClearSpot);
                    var cells = new HashSet<int>();
                    for (int day = 1; day <= Days; day++)
                        for (int t = 0; t < 4; t++)
                            for (int mode = 0; mode < 4; mode++)
                            {
                                var ctx = new VisitContext { Day = day, Time = (TimeSlot)t, Zone = z, NeedStoneSong = mode == 1, ForceMeteor = mode == 3, NaraeSings = mode == 2 && h == HabitatId.Glade && z == 0 };
                                var plan = HabitatEventRules.Plan(zone, clean, ctx, avoid);
                                if (plan == null || !HabitatEventRules.BlocksCell(plan.Kind) || !cells.Add(plan.At.Y * 1000 + plan.At.X)) continue;
                                var layout = Locked(zone, false);
                                layout.BlockCell(plan.At.X, plan.At.Y);
                                foreach (var m in Missing(zone, Roomy(layout, zone.Entrance), false))
                                    bad.Add(h + " " + (z + 1) + "구역 " + plan.Kind + " " + plan.At.X + "," + plan.At.Y + " → " + m);
                            }
                }
            Assert.IsEmpty(bad, bad.Count + "곳\n" + string.Join("\n", bad));
        }

        [Test]
        public void VisitingPeopleLeaveTheVillageRoomy()
        {
            var decor = VillageDecor.Generate(VillageDecor.VillageSeed);
            var cases = new List<KeyValuePair<string, DecorItem[]>>
            {
                new KeyValuePair<string, DecorItem[]>("상인", new[] { PeddlerRules.Body }),
                new KeyValuePair<string, DecorItem[]>("나래", new[] { NaraeSongRules.Body }),
                new KeyValuePair<string, DecorItem[]>("소소 정류장 + 상인", new[] { PeddlerRules.Body, Soso(UnsentLetterRules.StopX, UnsentLetterRules.StopY) }),
                new KeyValuePair<string, DecorItem[]>("소소 창가 + 상인", new[] { PeddlerRules.Body, Soso(UnsentLetterRules.WindowX, UnsentLetterRules.WindowY) }),
                new KeyValuePair<string, DecorItem[]>("소소 우체통 + 상인", new[] { PeddlerRules.Body, Soso(UnsentLetterRules.PostX, UnsentLetterRules.PostY) }),
            };
            const float step = VillageRoominess.FillStep;
            var bad = new List<string>();
            foreach (var c in cases)
            {
                var with = new List<DecorItem>(VillageDecor.Solid(decor));
                with.AddRange(c.Value);
                var roomy = VillageRoominess.Reach(with, VillageRoominess.RoomyRadius, step);
                for (int i = 0; i < VillageLayout.SpotCount; i++)
                {
                    float x, y;
                    VillageLayout.DoorOf((VillageSpot)i, out x, out y);
                    Check(bad, roomy, c.Key, ((VillageSpot)i).ToString(), x, y, VillageLayout.InteractRadius * 0.8f);
                }
                for (int i = 0; i < NeighborRules.Count; i++)
                {
                    float x, y;
                    NeighborRules.PositionOf((NeighborId)i, out x, out y);
                    Check(bad, roomy, c.Key, ((NeighborId)i).ToString(), x, y, VillageLayout.InteractRadius * 0.9f);
                }
                foreach (var d in c.Value) Check(bad, roomy, c.Key, "그 사람", d.X, d.Y, VillageLayout.InteractRadius * 0.9f);
                Check(bad, roomy, c.Key, "시간표", UnsentLetterRules.TimetableX, UnsentLetterRules.TimetableY, VillageLayout.InteractRadius * 0.9f);
                Check(bad, roomy, c.Key, "의자", UnsentLetterRules.ChairX, UnsentLetterRules.ChairY, VillageLayout.InteractRadius * 0.9f);
                Check(bad, roomy, c.Key, "출구", VillageLayout.Exit.CenterX, VillageLayout.Exit.Y + 0.7f, 0.6f);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        private static DecorItem Soso(float x, float y) { return new DecorItem { Kind = DecorKind.Peddler, X = x, Y = y }; }

        private static void Check(List<string> bad, bool[,] roomy, string who, string what, float x, float y, float range)
        {
            if (!Near(roomy, x, y, range, VillageRoominess.FillStep, VillageLayout.HalfWidth, VillageLayout.HalfHeight)) bad.Add(who + " → " + what);
        }
    }
}
