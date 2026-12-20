// 역할: 마을에서 "몸이 겨우 비집고 들어가는 좁은 틈·구석"을 찾고, 숲 가장자리의 좁은 구석은 나무로 메운다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageDecor.Generate 끝에서 FillNarrowPockets를 부르고, 자동 테스트가 FindNarrow로 검사한다.
// 왜: 다리 끝, 개울가와 울타리 사이, 가로등·이웃 옆 틈처럼 몸 폭보다 조금 넓은 곳에서 목동이 자주 걸렸다(사용자 지적).
//     규칙: 걸어 들어갈 수 있는 곳은 "넉넉한 몸"(RoomyRadius)도 지나갈 만큼 넓거나, 아예 막혀 있어야 한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class VillageRoominess
    {
        /// <summary>
        /// 넉넉한 몸 반지름(타일). 실제 몸(BodyRadius 0.35)보다 양쪽 0.25씩 여유를 둔 폭(1.2타일)이 지나가야 "넓은 길"로 친다.
        /// 이보다 좁은데 들어갈 수 있는 곳은 걸리는 틈이다.
        /// </summary>
        public const float RoomyRadius = 0.6f;

        /// <summary>검사 격자 간격(타일). 마을에 들어올 때 한 번만 돌고, 0.1이어야 몸 폭보다 조금 넓은 틈까지 잡힌다.</summary>
        public const float FillStep = 0.1f;

        /// <summary>이 칸 수보다 작은 좁은 조각은 둥근 물건이 벽에 닿는 모서리라 그냥 둔다(0.1 격자 기준 0.3타일²).</summary>
        public const int AllowedPocketCells = 30;

        /// <summary>시작 자리에서 radius 몸으로 걸어서 닿는 칸. [x, y], x = i*step - HalfWidth.</summary>
        public static bool[,] Reach(List<DecorItem> decor, float radius, float step)
        {
            int w = (int)(VillageLayout.HalfWidth * 2 / step) + 1;
            int h = (int)(VillageLayout.HalfHeight * 2 / step) + 1;
            var seen = new bool[w, h];
            int sx = (int)System.Math.Round((VillageLayout.SpawnX + VillageLayout.HalfWidth) / step);
            int sy = (int)System.Math.Round((VillageLayout.SpawnY + VillageLayout.HalfHeight) / step);
            var queue = new Queue<int>();
            seen[sx, sy] = true;
            queue.Enqueue(sy * w + sx);
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % w, cy = cur / w;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0);
                    int ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[nx, ny]) continue;
                    if (VillageLayout.IsBlocked(nx * step - VillageLayout.HalfWidth, ny * step - VillageLayout.HalfHeight, radius, decor)) continue;
                    seen[nx, ny] = true;
                    queue.Enqueue(ny * w + nx);
                }
            }
            return seen;
        }

        /// <summary>
        /// 좁은 칸: 실제 몸으로는 닿지만, 넉넉한 몸이 닿는 칸에서 (RoomyRadius - BodyRadius) 넘게 떨어진 칸.
        /// 넉넉한 몸이 못 들어가는 골목·틈·구석 안쪽이다. thin/roomy는 Reach 결과(같은 step).
        /// </summary>
        public static bool[,] FindNarrow(bool[,] thin, bool[,] roomy, float step)
        {
            int w = thin.GetLength(0), h = thin.GetLength(1);
            var narrow = new bool[w, h];
            int k = (int)System.Math.Ceiling((RoomyRadius - VillageLayout.BodyRadius) / step) + 1;
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                    if (thin[i, j] && !NearAny(roomy, i, j, k)) narrow[i, j] = true;
            return narrow;
        }

        /// <summary>(i, j)에서 r칸 원 안에 set 칸이 하나라도 있으면 true.</summary>
        public static bool NearAny(bool[,] set, int i, int j, int r)
        {
            int w = set.GetLength(0), h = set.GetLength(1);
            for (int u = -r; u <= r; u++)
                for (int v = -r; v <= r; v++)
                {
                    if (u * u + v * v > r * r) continue;
                    int p = i + u, q = j + v;
                    if (p >= 0 && q >= 0 && p < w && q < h && set[p, q]) return true;
                }
            return false;
        }

        /// <summary>
        /// 좁은 구석(숲 가장자리 틈)에 나무를 더 심어 메운다. 넉넉한 몸이 다니는 곳에서 나무 줄기 + 넉넉한 몸만큼 떨어진 칸에만 심어서
        /// 넓은 길과 문·출구로 가는 길은 전혀 좁히지 않는다. 같은 배치면 같은 결과(난수 없음).
        /// </summary>
        public static void FillNarrowPockets(List<DecorItem> decor)
        {
            // 한 번 심으면 구석 모양이 바뀌어 안쪽에 새 틈이 드러날 수 있어 두 번 돈다.
            // 두 번째는 넉넉한 길에 조금 더 가까이(줄기 + 실제 몸 + 한 칸)까지 심어 구석 입구의 비스듬한 틈도 메운다.
            float far = VillageDecor.TrunkRadius(DecorKind.Tree) + RoomyRadius;
            float near = VillageDecor.TrunkRadius(DecorKind.Tree) + VillageLayout.BodyRadius + FillStep;
            if (!FillOnce(decor, far)) return;
            FillOnce(decor, near);
        }

        /// <summary>한 번 메우기. 나무를 하나라도 심었으면 true.</summary>
        private static bool FillOnce(List<DecorItem> decor, float keepAwayTiles)
        {
            float step = FillStep;
            int before = decor.Count;
            // 울타리 밖 숲은 판정에 쓸모가 없어 걸러서 훑는다(VillageDecor.Solid, 마을에 처음 들어올 때 멈칫하지 않게).
            var solid = VillageDecor.Solid(decor);
            var thin = Reach(solid, VillageLayout.BodyRadius, step);
            var roomy = Reach(solid, RoomyRadius, step);
            var narrow = FindNarrow(thin, roomy, step);
            int keepAway = (int)System.Math.Ceiling(keepAwayTiles / step);
            int w = narrow.GetLength(0), h = narrow.GetLength(1);
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    if (!narrow[i, j] || NearAny(roomy, i, j, keepAway)) continue;
                    VillageDecor.TryAddTree(decor, i * step - VillageLayout.HalfWidth, j * step - VillageLayout.HalfHeight);
                }
            return decor.Count > before;
        }
    }
}
