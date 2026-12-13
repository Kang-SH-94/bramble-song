// 역할: 마을 장식(나무, 바위, 덤불, 꽃, 풀) 배치를 씨앗으로 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 화면이 결과 목록대로 그림을 놓는다.
// 규칙(작업 규칙 10번): 고르게 뿌리지 않고 덩어리로 모은다. 나무·바위 둘레는 빽빽하게, 길과 빈터는 비운다.
// 맵 경계는 반듯한 벽 대신 가장자리 나무 덩어리로 자연스럽게 막는다. 같은 씨앗이면 같은 배치(버그 재현용).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>저장되지 않지만 그림 키와 짝이라 숫자를 직접 적는다.</summary>
    public enum DecorKind { Tree = 0, Rock = 1, Bush = 2, Flower = 3, Grass = 4 }

    public struct DecorItem
    {
        public DecorKind Kind;
        public float X, Y;
    }

    public static class VillageDecor
    {
        /// <summary>"village.decor" 단계 이름으로 나눈 난수 고정 값. 다른 무작위 단계와 겹치지 않게 한다.</summary>
        private const int DecorStageSalt = 0x5EC0;

        /// <summary>
        /// 덩어리 중심 후보(타일). 가장자리를 두르고, 건물 뒤·빈 구석을 채운다.
        /// 중심이 보호 구역에 걸려도 덩어리 안의 각 장식을 따로 검사해서 걸리는 것만 뺀다.
        /// </summary>
        private static readonly float[] ClusterCenters =
        {
            // 위 가장자리
            -13.5f, 7.6f,  -10f, 7.8f,  -6.5f, 7.6f,  -3f, 7.8f,  0.5f, 7.6f,  4f, 7.8f,  7.5f, 7.6f,  11f, 7.8f,  14f, 7.4f,
            // 아래 가장자리 (출구 둘레는 보호 구역이라 비워진다)
            -13.5f, -7.8f,  -10f, -7.9f,  -7f, -7.8f,  0.5f, -7.9f,  4f, -7.9f,  7.5f, -7.9f,  11f, -7.9f,  14f, -7.6f,
            // 왼쪽·오른쪽 가장자리
            -14.4f, 4.5f,  -14.4f, -1f,  -14.4f, -4.5f,  14.4f, 4f,  14.4f, 0.5f,  14.4f, -3.5f,
            // 안쪽 빈 구석
            0f, 4.4f,  5.5f, 4.6f,  -7.5f, 5f,  -7f, -2f,  -0.5f, -2.5f,  -0.5f, -6f,  -8f, -6.8f,
        };

        public static bool Blocks(DecorKind k)
        {
            return k == DecorKind.Tree || k == DecorKind.Rock;
        }

        /// <summary>막히는 장식의 밑동 반지름(타일). 보이는 줄기·바위 밑 크기에 맞춘다.</summary>
        public static float TrunkRadius(DecorKind k)
        {
            return k == DecorKind.Tree ? 0.45f : k == DecorKind.Rock ? 0.5f : 0f;
        }

        public static List<DecorItem> Generate(int seed)
        {
            var list = new List<DecorItem>();
            var rng = new SeededRandom(unchecked(seed * 92821 + DecorStageSalt));
            for (int c = 0; c < ClusterCenters.Length; c += 2)
            {
                float cx = ClusterCenters[c] + (float)(rng.NextDouble() - 0.5) * 1.2f;
                float cy = ClusterCenters[c + 1] + (float)(rng.NextDouble() - 0.5) * 0.8f;
                bool edge = cx < -13.8f || cx > 13.8f || cy > 7f || cy < -7f;
                // 가장자리 덩어리는 나무가 중심, 안쪽 덩어리는 바위나 덤불이 중심(길을 막지 않게 작게).
                DecorKind core = edge ? DecorKind.Tree : (rng.NextDouble() < 0.4 ? DecorKind.Rock : DecorKind.Bush);
                int cores = edge ? 3 + (int)(rng.NextDouble() * 3) : 1;
                for (int i = 0; i < cores; i++)
                    TryAdd(list, core, cx + (float)(rng.NextDouble() - 0.5) * 3.2f, cy + (float)(rng.NextDouble() - 0.5) * 1.4f);
                // 중심 둘레에 덤불·꽃·풀을 빽빽하게.
                int smalls = 6 + (int)(rng.NextDouble() * 5);
                for (int i = 0; i < smalls; i++)
                {
                    double r = rng.NextDouble();
                    DecorKind k = r < 0.35 ? DecorKind.Bush : r < 0.65 ? DecorKind.Grass : DecorKind.Flower;
                    TryAdd(list, k, cx + (float)(rng.NextDouble() - 0.5) * 3.6f, cy + (float)(rng.NextDouble() - 0.5) * 2.2f);
                }
            }
            return list;
        }

        private static void TryAdd(List<DecorItem> list, DecorKind kind, float x, float y)
        {
            if (x < -VillageLayout.HalfWidth + 0.3f || x > VillageLayout.HalfWidth - 0.3f) return;
            if (y < -VillageLayout.HalfHeight + 0.2f || y > VillageLayout.HalfHeight - 0.2f) return;
            if (VillageLayout.IsProtected(x, y)) return;
            // 막히는 것끼리 너무 붙으면 그림이 겹쳐 보인다.
            float minGap = Blocks(kind) ? 1.1f : 0.5f;
            for (int i = 0; i < list.Count; i++)
            {
                float dx = list[i].X - x, dy = list[i].Y - y;
                if (dx * dx + dy * dy < minGap * minGap) return;
            }
            list.Add(new DecorItem { Kind = kind, X = x, Y = y });
        }

        /// <summary>
        /// 시작 자리에서 모든 문과 출구까지 걸어갈 수 있는지 격자(반 타일)로 확인한다.
        /// 자동 검사가 여러 씨앗으로 돌려 "길이 막힌 마을"이 나오지 않게 지킨다 (작업 규칙 10번).
        /// </summary>
        public static bool AllReachable(List<DecorItem> decor)
        {
            const float step = 0.25f;
            int w = (int)(VillageLayout.HalfWidth * 2 / step) + 1;
            int h = (int)(VillageLayout.HalfHeight * 2 / step) + 1;
            var seen = new bool[w, h];
            var queue = new Queue<int>();
            int sx = (int)((VillageLayout.SpawnX + VillageLayout.HalfWidth) / step);
            int sy = (int)((VillageLayout.SpawnY + VillageLayout.HalfHeight) / step);
            if (VillageLayout.IsBlocked(VillageLayout.SpawnX, VillageLayout.SpawnY, VillageLayout.BodyRadius, decor)) return false;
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
                    float px = nx * step - VillageLayout.HalfWidth, py = ny * step - VillageLayout.HalfHeight;
                    if (VillageLayout.IsBlocked(px, py, VillageLayout.BodyRadius, decor)) continue;
                    seen[nx, ny] = true;
                    queue.Enqueue(ny * w + nx);
                }
            }
            for (int i = 0; i <= (int)VillageSpot.Cabin; i++)
            {
                float dx, dy;
                VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                if (!ReachedNear(seen, w, h, step, dx, dy, VillageLayout.InteractRadius * 0.6f)) return false;
            }
            var e = VillageLayout.Exit;
            return ReachedNear(seen, w, h, step, e.CenterX, e.Y + VillageLayout.BodyRadius + 0.1f, 0.6f);
        }

        private static bool ReachedNear(bool[,] seen, int w, int h, float step, float x, float y, float radius)
        {
            for (int gx = 0; gx < w; gx++)
                for (int gy = 0; gy < h; gy++)
                {
                    if (!seen[gx, gy]) continue;
                    float px = gx * step - VillageLayout.HalfWidth - x, py = gy * step - VillageLayout.HalfHeight - y;
                    if (px * px + py * py <= radius * radius) return true;
                }
            return false;
        }
    }
}
