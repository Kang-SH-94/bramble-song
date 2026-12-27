// 역할: 서식지의 "흔적 길"을 정한다. 땅에 난 흔적 몇 개가 입구 쪽에서 먼 덤불까지 이어지고,
//       하나씩 살피면 다음 흔적이 보이며, 끝의 덤불에는 그날만 나오는 금빛 변종 괴물이 숨어든다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 HabitatTrail이 이 결과를 받아 그림을 놓는다.
// 왜: 덤불만 다 살피고 돌아가던 서식지에 "목표를 쫓는 흐름"을 준다(몬스터헌터 월드의 흔적 추적 참고).
//     같은 날·시간대·서식지면 같은 길이 나온다(맵 씨앗, 작업 규칙 10번).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>흔적 하나를 살폈을 때 알게 되는 것. 순서대로 하나씩 알려 준다.</summary>
    public enum TrailClue { Direction = 0, Species = 1, Instrument = 2, Den = 3 }

    public sealed class TrailPlan
    {
        /// <summary>흔적 끝 덤불에 숨어드는 괴물(늘 금빛 변종).</summary>
        public string SpeciesId;
        /// <summary>흔적이 끝나는 덤불 번호(HabitatSpec.Spots 순서).</summary>
        public int DenSpotIndex;
        public GridPoint Den;
        /// <summary>땅에 난 흔적 자리(입구 가까운 것부터).</summary>
        public readonly List<GridPoint> Marks = new List<GridPoint>();
    }

    public static class TrailRules
    {
        /// <summary>흔적 개수. 넓은 서식지(64×36)를 가로질러 따라가게 4개.</summary>
        public const int MarkCount = 4;
        /// <summary>한 번 들를 때 흔적 길이 있을 확률. 매번 있으면 당연해지고, 드물면 잊혀서 열에 여섯.</summary>
        public const double Chance = 0.6;
        /// <summary>흔적은 덤불·막힌 자리에서 이만큼(타일) 떨어뜨린다. 살피기 거리(2)보다 멀어야 [E] 안내가 겹치지 않는다.</summary>
        public const double KeepAwayFromSpots = 3.2;
        /// <summary>흔적끼리 최소 거리(타일). 너무 붙으면 따라가는 맛이 없다.</summary>
        public const double MinMarkGap = 5;
        /// <summary>끝 덤불은 입구에서 이만큼(타일) 넘게 떨어진 것만 고른다.</summary>
        public const double MinDenDistance = 14;
        /// <summary>마지막 흔적과 끝 덤불 사이 최대 거리(타일). 화면 안에서 덤불이 보여야 한다.</summary>
        public const double MaxLastGap = 8;
        /// <summary>흔적 하나를 따라갈 때마다 끝 덤불에 이만큼(타일) 넘게 가까워진다.</summary>
        public const double MinProgress = 2;

        /// <summary>흔적 k번째(0부터)를 살폈을 때 알게 되는 것.</summary>
        public static TrailClue ClueAt(int index)
        {
            if (index >= MarkCount - 1) return TrailClue.Den;
            if (index <= 0) return TrailClue.Direction;
            return index == 1 ? TrailClue.Species : TrailClue.Instrument;
        }

        /// <summary>흔적 길을 따라가도 되는 괴물인지. 시간대·날씨는 따지지 않는다(그날만의 특별한 만남이라서).
        /// 동료·목장 구역 조건은 그대로 지킨다(그 조건을 채우는 재미를 깨지 않게).</summary>
        public static bool CanLead(MonsterSpec s, HabitatId habitat, VisitContext ctx)
        {
            var why = EncounterRules.Eligibility(s, habitat, ctx);
            if (why == null) return false;
            return !why.Contains(AbsenceReason.NeedsCompanion) && !why.Contains(AbsenceReason.NeedsRanchArea) && !why.Contains(AbsenceReason.TooShallow);
        }

        /// <param name="avoid">흔적을 두면 안 되는 다른 자리(막힌 자리 등). null이면 덤불만 피한다.</param>
        /// <param name="doneToday">오늘 이 서식지의 흔적 길을 이미 끝냈으면(잡았거나 놓쳤으면) true. 하루 한 번만.</param>
        public static TrailPlan Plan(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, VisitPlan visit, bool doneToday, IList<GridPoint> avoid = null)
        {
            if (doneToday) return null;
            var rng = new SeededRandom(unchecked(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 17 + 3));
            if (rng.NextDouble() >= Chance) return null;
            return Build(habitat, layout, ctx, visit, rng, avoid);
        }

        /// <summary>기다리는 우두머리(TrailBossRules.Waiting)에게 가는 길. 확률도 하루 한 번도 따지지 않는다: 처음 만난 우두머리를 운으로 잃지 않게.</summary>
        public static TrailPlan PlanWaiting(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, VisitPlan visit, IList<GridPoint> avoid = null)
        {
            // 끝 덤불을 잘못 고르면 흔적을 놓을 자리가 없을 수 있어, 씨앗을 바꿔 가며 몇 번 더 해 본다.
            for (int i = 0; i < WaitingTries; i++)
            {
                var plan = Build(habitat, layout, ctx, visit, new SeededRandom(unchecked(EncounterRules.Seed(ctx.Day, ctx.Time, habitat.Id) * 17 + 5 + i)), avoid);
                if (plan != null) return plan;
            }
            return null;
        }

        private const int WaitingTries = 12;

        private static TrailPlan Build(HabitatSpec habitat, HabitatLayout layout, VisitContext ctx, VisitPlan visit, IRandom rng, IList<GridPoint> avoid)
        {

            var ids = new List<string>(MonsterCatalog.All.Keys);
            ids.Sort(StringComparer.Ordinal); // Dictionary 순서에 기대지 않는다(같은 씨앗이면 같은 결과)
            var leads = new List<string>();
            foreach (var id in ids)
                if (CanLead(MonsterCatalog.All[id], habitat.Id, ctx)) leads.Add(id);
            if (leads.Count == 0) return null;

            var e = habitat.Entrance;
            var dens = new List<int>();
            for (int i = 0; i < habitat.Spots.Length; i++)
            {
                var s = habitat.Spots[i];
                if (visit != null && visit.TargetId != null && visit.TargetSpot.X == s.X && visit.TargetSpot.Y == s.Y) continue;
                // 초대한 라비의 덤불도 비켜 둔다(지금 와 있지 않아도 자리 그림이 곁에 있다).
                if (visit != null && visit.HasGuestSpot && visit.GuestSpot.X == s.X && visit.GuestSpot.Y == s.Y) continue;
                if (Dist(s.X, s.Y, e.X, e.Y) < MinDenDistance) continue;
                dens.Add(i);
            }
            if (dens.Count == 0) return null;

            var plan = new TrailPlan { SpeciesId = leads[(int)(rng.NextDouble() * leads.Count)] };
            plan.DenSpotIndex = dens[(int)(rng.NextDouble() * dens.Count)];
            plan.Den = habitat.Spots[plan.DenSpotIndex];

            var reach = ReachableFrom(layout, e);
            // 흔적마다 끝 덤불에 확실히 가까워지게 한다(되돌아가는 흔적은 길을 헷갈리게 한다).
            double prevDen = Dist(e.X, e.Y, plan.Den.X, plan.Den.Y);
            for (int k = 1; k <= MarkCount; k++)
            {
                // 입구에서 끝 덤불까지 곧은 선 위의 점에 조금 흔들림을 더한다(구불구불 이어지게).
                double t = k / (MarkCount + 0.5);
                double tx = e.X + (plan.Den.X - e.X) * t + (rng.NextDouble() - 0.5) * 5;
                double ty = e.Y + 2 + (plan.Den.Y - e.Y - 2) * t + (rng.NextDouble() - 0.5) * 3;
                GridPoint cell;
                if (!NearestFreeCell(habitat, reach, plan.Marks, avoid, tx, ty, plan.Den, prevDen - MinProgress, out cell)) return null;
                plan.Marks.Add(cell);
                prevDen = Dist(cell.X, cell.Y, plan.Den.X, plan.Den.Y);
            }
            var last = plan.Marks[plan.Marks.Count - 1];
            if (Dist(last.X, last.Y, plan.Den.X, plan.Den.Y) > MaxLastGap) return null;
            return plan;
        }

        /// <summary>
        /// 흔적에서 다음 흔적(또는 끝 덤불) 쪽 방향을 8방향 번역 키로. 화면 위가 북쪽.
        /// </summary>
        public static string DirectionKey(GridPoint from, GridPoint to)
        {
            double dx = to.X - from.X, dy = to.Y - from.Y;
            if (Math.Abs(dx) < 0.5 && Math.Abs(dy) < 0.5) return "dir.here";
            // 각도를 45도 칸 8개로 나눈다. 0 = 동쪽, 반시계 방향.
            double a = Math.Atan2(dy, dx);
            int sector = (int)Math.Round(a / (Math.PI / 4));
            if (sector < 0) sector += 8;
            switch (sector % 8)
            {
                case 0: return "dir.e";
                case 1: return "dir.ne";
                case 2: return "dir.n";
                case 3: return "dir.nw";
                case 4: return "dir.w";
                case 5: return "dir.sw";
                case 6: return "dir.s";
                default: return "dir.se";
            }
        }

        private static bool NearestFreeCell(HabitatSpec habitat, bool[,] reach, List<GridPoint> taken, IList<GridPoint> avoid, double tx, double ty, GridPoint den, double maxDenDist, out GridPoint cell)
        {
            cell = default(GridPoint);
            double best = double.MaxValue;
            int cx = (int)Math.Round(tx), cy = (int)Math.Round(ty);
            // 반지름 8칸 안에서 가장 가까운 알맞은 칸(그 이상이면 길이 이상하게 꺾인다).
            for (int y = cy - 8; y <= cy + 8; y++)
                for (int x = cx - 8; x <= cx + 8; x++)
                {
                    if (x < 2 || y < 3 || x >= HabitatCatalog.Width - 2 || y >= HabitatCatalog.Height - 2) continue;
                    if (!reach[x, y]) continue;
                    if (!FarFrom(habitat.Spots, x, y, KeepAwayFromSpots)) continue;
                    if (avoid != null && !FarFrom(avoid, x, y, KeepAwayFromSpots)) continue;
                    if (!FarFrom(taken, x, y, MinMarkGap)) continue;
                    var e = habitat.Entrance;
                    if (Dist(x, y, e.X, e.Y) < 4) continue;
                    if (Dist(x, y, den.X, den.Y) > maxDenDist) continue;
                    double d = Dist(x, y, tx, ty);
                    if (d < best)
                    {
                        best = d;
                        cell = new GridPoint(x, y);
                    }
                }
            return best < double.MaxValue;
        }

        private static bool FarFrom(IList<GridPoint> points, int x, int y, double min)
        {
            for (int i = 0; i < points.Count; i++)
                if (Dist(points[i].X, points[i].Y, x, y) < min) return false;
            return true;
        }

        /// <summary>입구에서 걸어서 닿는 칸 표(4방향 너비 우선 탐색). 둘레 한 칸도 막혀 있지 않아야 "편하게 서는 칸"으로 친다.</summary>
        public static bool[,] ReachableFrom(HabitatLayout layout, GridPoint from)
        {
            int w = HabitatCatalog.Width, h = HabitatCatalog.Height;
            var seen = new bool[w, h];
            var q = new Queue<GridPoint>();
            q.Enqueue(from);
            seen[from.X, from.Y] = true;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.X + (d == 0 ? 1 : d == 1 ? -1 : 0);
                    int ny = p.Y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (layout.IsBlocked(nx, ny) || seen[nx, ny]) continue;
                    seen[nx, ny] = true;
                    q.Enqueue(new GridPoint(nx, ny));
                }
            }
            // 흔적은 사방이 트인 칸에만 둔다(나무 줄기 바로 옆이면 그림이 가려지고 다가가기 어렵다).
            var open = new bool[w, h];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                    open[x, y] = seen[x, y] && seen[x + 1, y] && seen[x - 1, y] && seen[x, y + 1] && seen[x, y - 1];
            return open;
        }

        public static double Dist(double ax, double ay, double bx, double by)
        {
            double dx = ax - bx, dy = ay - by;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
