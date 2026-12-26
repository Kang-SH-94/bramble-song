// 역할: 서식지에서 목동 발밑 상자가 막힌 칸에 닿는지 보고(Blocked), 한 프레임 걸음을 옮긴다(Step). 미끄러지기·모퉁이 비키기는 마을과 같은 규칙(CornerSlide)이다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController.MovePlayer·Blocked가 부르고, 좁은 틈 검사(HabitatRoominess)도 같은 상자를 쓴다.
namespace BrambleSong.Logic
{
    public static class HabitatMove
    {
        /// <summary>발밑 상자 반폭(타일). 상자는 발밑(y)에서 위로 같은 높이만큼.</summary>
        public const float PlayerRadius = 0.3f;

        /// <summary>모퉁이에서 옆으로 비켜 줄 최대 거리(타일). 몸 폭만큼: 몸 가운데가 벽 끝에서 몸 반쯤 안쪽이어도 돌아 나간다(마을과 같은 기준).</summary>
        public const float CornerNudge = PlayerRadius * 2f;

        // 서식지 막힘 표를 CornerSlide에 넘기는 작은 묶음.
        private struct Block : IWalkBlock
        {
            public HabitatLayout Layout;
            public bool Blocked(float x, float y) { return HabitatMove.Blocked(Layout, x, y); }
        }

        /// <summary>반폭 half, 발밑에서 아래 down·위 up만큼 뻗은 상자가 막힌 칸이나 지도 끝에 닿으면 true.</summary>
        public static bool BoxBlocked(HabitatLayout layout, float px, float py, float half, float down, float up)
        {
            if (px < 1 + half || px > HabitatCatalog.Width - 1 - half) return true;
            if (py - down < 0.5f || py + up > HabitatCatalog.Height - 1 - PlayerRadius) return true;
            for (int i = 0; i < 4; i++)
            {
                float x = px + (i % 2 == 0 ? -half : half);
                float y = py + (i < 2 ? -down : up);
                if (layout.IsBlocked((int)System.Math.Floor(x), (int)System.Math.Floor(y))) return true;
            }
            return false;
        }

        /// <summary>목동 발밑 상자(반폭 0.3, 위로 0.3)가 막혔는지.</summary>
        public static bool Blocked(HabitatLayout layout, float px, float py)
        {
            return BoxBlocked(layout, px, py, PlayerRadius, 0f, PlayerRadius);
        }

        /// <summary>(x, y)에서 (dx, dy)만큼 걸어 본다. 벽은 따라 미끄러지고, 모퉁이에 걸리면 옆으로 비켜 돈다.</summary>
        public static void Step(HabitatLayout layout, ref float x, ref float y, float dx, float dy)
        {
            // 이미 막힌 자리에 서 있으면(도착 자리가 잠긴 길 바위·나무와 겹침 등) 어느 쪽도 "안 막힘"이 아니라 영영 못 움직였다
            // (구역 사이 끼임, 사용자 테스트 12-20). 이때는 누른 방향으로 그냥 걸어 빠져나오게 한다. 지도 끝은 넘지 않는다.
            if (Blocked(layout, x, y))
            {
                float nx = x + dx, ny = y + dy;
                if (nx > 1 + PlayerRadius && nx < HabitatCatalog.Width - 1 - PlayerRadius) x = nx;
                if (ny > 0.5f && ny < HabitatCatalog.Height - 1 - PlayerRadius * 2) y = ny;
                return;
            }
            var world = new Block { Layout = layout };
            CornerSlide.Step(ref world, ref x, ref y, dx, dy, CornerNudge);
        }

        /// <summary>
        /// (x, y)가 막혔으면 가장 가까운 안 막힌 칸 가운데(입구에서 걸어서 닿는 곳)를 돌려준다. 안 막혔으면 그대로.
        /// 구역에 들어설 때 도착 자리를 맞춘다(돌아온 길 끝·샛길 끝이 잠긴 길 바위나 나무와 겹치면 끼었다).
        /// </summary>
        public static void FreeSpotNear(HabitatLayout layout, GridPoint entrance, ref float x, ref float y)
        {
            if (!Blocked(layout, x, y)) return;
            int cx = (int)System.Math.Floor(x), cy = (int)System.Math.Floor(y);
            for (int r = 1; r <= 12; r++)
            {
                float best = float.MaxValue, bx = x, by = y;
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (System.Math.Max(System.Math.Abs(ox), System.Math.Abs(oy)) != r) continue; // 이번 고리만
                        float px = cx + ox + 0.5f, py = cy + oy + 0.5f;
                        if (Blocked(layout, px, py)) continue;
                        if (!layout.Reachable(entrance, new GridPoint(cx + ox, cy + oy))) continue;
                        float d = (px - x) * (px - x) + (py - y) * (py - y);
                        if (d < best) { best = d; bx = px; by = py; }
                    }
                if (best < float.MaxValue) { x = bx; y = by; return; }
            }
        }
    }
}
