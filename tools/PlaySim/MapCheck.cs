// 역할: 가상 플레이테스트의 맵 끼임 검사. 서식지 모든 구역(별빛 숲 포함)에서 실제 이동 규칙(HabitatMove.Step)으로
//       도착 자리마다 걸어 다녀 보고, 출구·덤불·재료 자리·노래 자리에 닿는지 센다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Program이 부른다.
// 왜: 칸 단위 검사(Reachable)는 통과해도 목동 상자(반폭 0.3)가 좁은 틈을 못 지나 끼는 일이 있었다(12-20 끼임).
using System;
using System.Collections.Generic;
using System.Text;
using BrambleSong.Logic;

static class MapCheck
{
    // 한 걸음 크기(칸). 실제 걷기(초당 약 4칸, 60fps = 0.07칸)보다 크지만 0.25면 한 칸 틈을 건너뛰지 않는다.
    const float StepSize = 0.25f;
    // 덤불·재료·노래 자리는 상호작용 거리(HabitatController.BushReachRange 1.6) 안이면 닿은 것으로 본다.
    const float ReachRange = 1.6f;
    const float ExitRange = 1.5f;

    public sealed class Problem { public string Where; public string What; }

    public static List<Problem> Run(StringBuilder report)
    {
        var problems = new List<Problem>();
        int zonesChecked = 0, targetsChecked = 0;
        var habitats = (HabitatId[])Enum.GetValues(typeof(HabitatId));
        var zones = new List<int> { 0, 1, 2 };
        for (int g = 0; g < StarGroveRules.ZoneCount; g++) zones.Add(StarGroveRules.FirstZone + g);
        foreach (var h in habitats)
            foreach (int z in zones)
                foreach (bool partyOpens in new[] { false, true })
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    // 잠긴 길(동료 능력이 있어야 지나가는 3구역 입구 등)은 바위로 막는다. 동료가 있으면 열린다.
                    foreach (var e in zone.Exits)
                        if (ZoneLockRules.BlocksWay(e, partyOpens))
                            foreach (var c in ZoneLockRules.Cells(e)) layout.BlockCell(c.X, c.Y);
                    zonesChecked++;
                    string where = h + " " + ZoneName(z) + (partyOpens ? " (동료로 잠금 엶)" : "");
                    foreach (var kind in new[] { ZoneExitKind.Village, ZoneExitKind.Back, ZoneExitKind.Side })
                    {
                        if (!HasArrival(zone, kind)) continue;
                        var cell = ZoneRules.ArrivalCell(zone, kind);
                        float x = cell.X + 0.5f, y = cell.Y + (kind == ZoneExitKind.Side || kind == ZoneExitKind.Back ? 0.5f : 1.5f);
                        // 게임처럼 막혔으면 가까운 트인 자리로 옮긴 뒤 걷는다(HabitatMove.FreeSpotNear).
                        bool startBlocked = HabitatMove.Blocked(layout, x, y);
                        if (startBlocked)
                        {
                            HabitatMove.FreeSpotNear(layout, zone.Entrance, ref x, ref y);
                            problems.Add(new Problem { Where = where, What = kind + " 도착 자리가 막혀 옆으로 옮겨짐 (" + cell.X + "," + cell.Y + ")" });
                        }
                        var seen = Walk(layout, x, y);
                        // 출구: 잠긴 길은 동료 없이 못 가는 게 정상이라 partyOpens일 때만 본다.
                        foreach (var e in zone.Exits)
                        {
                            if (ZoneLockRules.BlocksWay(e, partyOpens)) continue;
                            targetsChecked++;
                            if (!Near(seen, e.At.X + 0.5f, e.At.Y + 0.5f, ExitRange))
                                problems.Add(new Problem { Where = where, What = kind + " 도착 → " + e.Kind + " 출구(" + e.At.X + "," + e.At.Y + ")에 못 감" });
                        }
                        for (int i = 0; i < zone.Spots.Length; i++)
                        {
                            targetsChecked++;
                            var s = zone.SpotShow != null && i < zone.SpotShow.Length ? zone.SpotShow[i] : zone.Spots[i];
                            if (!Near(seen, s.X + 0.5f, s.Y + 0.5f, ReachRange))
                                problems.Add(new Problem { Where = where, What = kind + " 도착 → 숨는 곳 " + i + "(" + s.X + "," + s.Y + ")에 못 감" });
                        }
                        for (int i = 0; i < zone.Nodes.Length; i++)
                        {
                            targetsChecked++;
                            if (!Near(seen, zone.Nodes[i].X + 0.5f, zone.Nodes[i].Y + 0.5f, ReachRange))
                                problems.Add(new Problem { Where = where, What = kind + " 도착 → 재료 자리(" + zone.Nodes[i].X + "," + zone.Nodes[i].Y + ")에 못 감" });
                        }
                        if (zone.HasSongSpot)
                        {
                            targetsChecked++;
                            if (!Near(seen, zone.SongSpot.X + 0.5f, zone.SongSpot.Y + 0.5f, 3f))
                                problems.Add(new Problem { Where = where, What = kind + " 도착 → 노래 자리에 못 감" });
                        }
                    }
                }
        report.AppendLine("## 맵 끼임 검사");
        report.AppendLine();
        report.AppendLine("- 검사한 구역(잠금 닫힘/열림 따로): " + zonesChecked + "곳, 닿는지 본 자리: " + targetsChecked + "곳");
        report.AppendLine("- 실제 걷기 규칙(목동 발밑 상자, 벽 미끄러짐·모서리 비키기)으로 0.25칸씩 걸어 봄");
        if (problems.Count == 0) report.AppendLine("- 문제 없음");
        // 같은 문제가 잠금 열림/닫힘에서 두 번 나오면 한 번만 적는다.
        var printed = new HashSet<string>();
        foreach (var p in problems)
        {
            string key = p.Where.Replace(" (동료로 잠금 엶)", "") + p.What;
            if (!printed.Add(key)) continue;
            report.AppendLine("- **" + p.Where + "**: " + p.What);
        }
        report.AppendLine();
        return problems;
    }

    static string ZoneName(int z) { return StarGroveRules.IsGroveZone(z) ? "별빛 숲 " + (z - StarGroveRules.FirstZone + 1) : (z + 1) + "구역"; }

    static bool HasArrival(HabitatSpec zone, ZoneExitKind kind)
    {
        if (kind == ZoneExitKind.Village) return true;
        foreach (var e in zone.Exits)
        {
            if (kind == ZoneExitKind.Side && e.Kind == ZoneExitKind.Side) return true;
            if (kind == ZoneExitKind.Back && e.Kind == ZoneExitKind.Next) return true;
        }
        return false;
    }

    const int Sub = 4; // 1칸 = 4걸음
    static bool[,] Walk(HabitatLayout layout, float sx, float sy)
    {
        int w = HabitatCatalog.Width * Sub, hgt = HabitatCatalog.Height * Sub;
        var seen = new bool[w, hgt];
        var q = new Queue<(float, float)>();
        Mark(seen, sx, sy, q);
        float[] dx = { StepSize, -StepSize, 0, 0 }, dy = { 0, 0, StepSize, -StepSize };
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                float nx = x, ny = y;
                HabitatMove.Step(layout, ref nx, ref ny, dx[d], dy[d]);
                Mark(seen, nx, ny, q);
            }
        }
        return seen;
    }

    static void Mark(bool[,] seen, float x, float y, Queue<(float, float)> q)
    {
        int ix = (int)Math.Round(x * Sub), iy = (int)Math.Round(y * Sub);
        if (ix < 0 || iy < 0 || ix >= seen.GetLength(0) || iy >= seen.GetLength(1) || seen[ix, iy]) return;
        seen[ix, iy] = true;
        // 걸음 격자에 맞춰 넣어 떠도는 소수 오차가 쌓이지 않게 한다.
        q.Enqueue((ix / (float)Sub, iy / (float)Sub));
    }

    static bool Near(bool[,] seen, float tx, float ty, float range)
    {
        int r = (int)Math.Ceiling(range * Sub);
        int cx = (int)Math.Round(tx * Sub), cy = (int)Math.Round(ty * Sub);
        for (int x = cx - r; x <= cx + r; x++)
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (x < 0 || y < 0 || x >= seen.GetLength(0) || y >= seen.GetLength(1) || !seen[x, y]) continue;
                float ddx = x / (float)Sub - tx, ddy = y / (float)Sub - ty;
                if (ddx * ddx + ddy * ddy <= range * range) return true;
            }
        return false;
    }
}
