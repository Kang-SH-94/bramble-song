// 역할: 서식지 구역에서 "발밑 상자가 겨우 비집고 들어가는 좁은 구석"을 찾고, 덤불·출구 같은 갈 곳이 없는 구석은 나무(동굴은 바위)로 메운다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatLayout.GenerateZone 끝에서 FillNarrowPockets를 부르고, 테스트가 FindNarrowPockets로 검사한다.
// 왜: 숲 벽의 한 칸짜리 홈, 물과 벽 사이 틈에 몸이 들어가 걸렸다(마을 다리 끼임 뒤 서식지도 재검사, 사용자 요청 12-19).
//     규칙: 걸어 들어갈 수 있는 곳은 넉넉한 상자(양쪽 0.25 여유)도 들어가거나, 아예 막혀 있어야 한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class HabitatRoominess
    {
        /// <summary>검사 격자 간격(타일).</summary>
        public const float Step = 0.1f;
        /// <summary>넉넉한 상자: 반폭 0.55, 발밑 아래 0.25, 위 0.55 (실제 상자보다 사방 0.25 여유).</summary>
        public const float RoomyHalf = 0.55f, RoomyDown = 0.25f, RoomyUp = 0.55f;
        /// <summary>이보다 작은 좁은 조각은 모서리 끝이라 그냥 둔다(0.3타일²).</summary>
        public const int AllowedPocketSamples = 30;

        /// <summary>start 칸에서 상자로 걸어서 닿는 표본점. [i, j] = (i*Step, j*Step).</summary>
        public static bool[,] Reach(HabitatLayout layout, GridPoint start, float half, float down, float up)
        {
            int w = (int)(HabitatCatalog.Width / Step) + 1, h = (int)(HabitatCatalog.Height / Step) + 1;
            var seen = new bool[w, h];
            int si = -1, sj = -1;
            // 도착 칸 가운데에서 가까운 빈 자리부터 찾는다(가운데가 막혀도 칸 안 어딘가는 선다).
            for (int d = 0; d <= 10 && si < 0; d++)
                for (int u = -d; u <= d && si < 0; u++)
                    for (int v = -d; v <= d && si < 0; v++)
                    {
                        int i = (int)System.Math.Round((start.X + 0.5f) / Step) + u, j = (int)System.Math.Round((start.Y + 0.5f) / Step) + v;
                        if (i >= 0 && j >= 0 && i < w && j < h && !HabitatMove.BoxBlocked(layout, i * Step, j * Step, half, down, up)) { si = i; sj = j; }
                    }
            if (si < 0) return seen;
            var queue = new Queue<int>();
            seen[si, sj] = true;
            queue.Enqueue(sj * w + si);
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % w, cy = cur / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = cy + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[nx, ny]) continue;
                    if (HabitatMove.BoxBlocked(layout, nx * Step, ny * Step, half, down, up)) continue;
                    seen[nx, ny] = true;
                    queue.Enqueue(ny * w + nx);
                }
            }
            return seen;
        }

        /// <summary>좁은 조각들: 실제 상자는 닿지만 넉넉한 상자가 닿는 곳에서 0.25 넘게 떨어진 표본점 묶음.</summary>
        public static List<List<int>> FindNarrowPockets(HabitatLayout layout, GridPoint start)
        {
            var thin = Reach(layout, start, HabitatMove.PlayerRadius, 0f, HabitatMove.PlayerRadius);
            var roomy = Reach(layout, start, RoomyHalf, RoomyDown, RoomyUp);
            int w = thin.GetLength(0), h = thin.GetLength(1);
            int k = (int)System.Math.Ceiling((RoomyHalf - HabitatMove.PlayerRadius) / Step) + 1;
            var narrow = new bool[w, h];
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                    if (thin[i, j] && !Near(roomy, i, j, k)) narrow[i, j] = true;
            var result = new List<List<int>>();
            var seen = new bool[w, h];
            var queue = new Queue<int>();
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    if (!narrow[i, j] || seen[i, j]) continue;
                    var part = new List<int>();
                    seen[i, j] = true;
                    queue.Enqueue(j * w + i);
                    while (queue.Count > 0)
                    {
                        int cur = queue.Dequeue();
                        part.Add(cur);
                        int cx = cur % w, cy = cur / w;
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || seen[nx, ny] || !narrow[nx, ny]) continue;
                            seen[nx, ny] = true;
                            queue.Enqueue(ny * w + nx);
                        }
                    }
                    result.Add(part);
                }
            return result;
        }

        /// <summary>표본 번호(j*w+i)를 칸으로.</summary>
        public static GridPoint CellOf(int sample)
        {
            int w = (int)(HabitatCatalog.Width / Step) + 1;
            return new GridPoint((int)System.Math.Floor(sample % w * Step), (int)System.Math.Floor(sample / w * Step));
        }

        private static bool Near(bool[,] set, int i, int j, int r)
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
    }
}
