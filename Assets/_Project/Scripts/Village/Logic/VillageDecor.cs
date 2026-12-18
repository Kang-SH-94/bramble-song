// 역할: 마을 장식(나무, 바위, 덤불, 꽃, 풀) 배치를 씨앗으로 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 화면이 결과 목록대로 그림을 놓는다.
// 규칙(작업 규칙 10번): 고르게 뿌리지 않고 덩어리로 모은다. 나무·바위 둘레는 빽빽하게, 길과 빈터는 비운다.
// 맵 경계는 반듯한 벽 대신 가장자리 나무 덩어리로 자연스럽게 막는다. 같은 씨앗이면 같은 배치(버그 재현용).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>저장되지 않지만 그림 키와 짝이라 숫자를 직접 적는다.</summary>
    public enum DecorKind { Tree = 0, Rock = 1, Bush = 2, Flower = 3, Grass = 4, Well = 5, Lamp = 6, FlowerBed = 7 }

    public struct DecorItem
    {
        public DecorKind Kind;
        public float X, Y;
    }

    public static class VillageDecor
    {
        private const float HalfW = VillageLayout.HalfWidth, HalfH = VillageLayout.HalfHeight;

        /// <summary>"village.decor" 단계 이름으로 나눈 난수 고정 값. 다른 무작위 단계와 겹치지 않게 한다.</summary>
        private const int DecorStageSalt = 0x5EC0;

        /// <summary>
        /// 안쪽 장식 덩어리 중심 후보(타일). 둘레의 숲은 ForestBand가 따로 채운다.
        /// 중심이 보호 구역에 걸려도 덩어리 안의 각 장식을 따로 검사해서 걸리는 것만 뺀다.
        /// </summary>
        private static readonly float[] ClusterCenters =
        {
            // 건물 뒤(숲과 지붕 사이)와 개울 건너 목장 뒤
            -6.6f, 5.6f,  0.2f, 5.6f,  8.6f, 4.8f,  11.8f, 4.6f,  4.8f, 4.6f,
            // 길 사이 빈터와 아래 숲 앞
            -13.6f, -1.2f,  -8.6f, -6.6f,  -0.6f, -6.4f,  5.0f, -4.4f,
        };

        /// <summary>둘레 숲 후보를 찍는 격자 간격(타일). 후보마다 흔들고, 띠 깊이 안쪽이면 나무를 둔다.</summary>
        private const float ForestGrid = 0.9f;

        /// <summary>
        /// 둘레 숲 띠의 깊이(타일). 반듯한 두 줄이 아니라 자리마다 깊이가 달라 들쭉날쭉한 숲 가장자리가 된다(작업 규칙 10번).
        /// 위쪽은 화면 위 끝을 덮는 나무 머리 때문에 조금 깊게, 아래는 얕게.
        /// </summary>
        public static float ForestDepthSide(float y) { return 1.6f + 0.9f * (float)System.Math.Sin(y * 0.9 + 1) + 0.5f * (float)System.Math.Sin(y * 2.3); }
        public static float ForestDepthTopBottom(float x, bool top) { return (top ? 1.6f : 1.2f) + 0.9f * (float)System.Math.Sin(x * 0.55 + 1) + 0.4f * (float)System.Math.Sin(x * 1.7); }

        public static bool Blocks(DecorKind k)
        {
            return k == DecorKind.Tree || k == DecorKind.Rock || k == DecorKind.Well || k == DecorKind.Lamp;
        }

        /// <summary>막히는 장식의 밑동 반지름(타일). 보이는 줄기·바위 밑 크기에 맞춘다.</summary>
        public static float TrunkRadius(DecorKind k)
        {
            switch (k)
            {
                case DecorKind.Tree: return 0.45f;
                case DecorKind.Rock: return 0.5f;
                case DecorKind.Well: return 0.6f;   // 우물 돌 테두리 폭 44px의 반쯤
                case DecorKind.Lamp: return 0.15f;  // 가는 기둥
                default: return 0f;
            }
        }

        /// <summary>게임 마을이 쓰는 장식 씨앗. 마을 모양은 날마다 바뀌지 않는다(좁은 틈 테스트도 이 씨앗으로 본다).</summary>
        public const int VillageSeed = 1;

        public static List<DecorItem> Generate(int seed)
        {
            var list = new List<DecorItem>();
            var rng = new SeededRandom(unchecked(seed * 92821 + DecorStageSalt));
            // 1) 둘레 숲: 격자 후보를 흔들어 찍고, 가장자리에서 띠 깊이 안쪽인 것만 나무로. 출구·개울·길 둘레는 보호 구역이라 저절로 비워진다.
            for (float gy = -HalfH - 0.4f; gy <= HalfH + 0.4f; gy += ForestGrid)
                for (float gx = -HalfW - 0.4f; gx <= HalfW + 0.4f; gx += ForestGrid)
                {
                    float x = gx + (float)(rng.NextDouble() - 0.5) * 0.6f;
                    float y = gy + (float)(rng.NextDouble() - 0.5) * 0.5f;
                    float fromSide = HalfW - System.Math.Abs(x);
                    float fromEdge = y > 0 ? HalfH - y : HalfH + y;
                    if (fromSide > ForestDepthSide(y) && fromEdge > ForestDepthTopBottom(x, y > 0)) continue;
                    TryAdd(list, DecorKind.Tree, x, y);
                }
            // 2) 안쪽 덩어리: 바위나 덤불 하나가 중심(길을 막지 않게 작게), 둘레에 덤불·꽃·풀.
            for (int c = 0; c < ClusterCenters.Length; c += 2)
            {
                float cx = ClusterCenters[c] + (float)(rng.NextDouble() - 0.5) * 1.2f;
                float cy = ClusterCenters[c + 1] + (float)(rng.NextDouble() - 0.5) * 0.8f;
                DecorKind core = rng.NextDouble() < 0.4 ? DecorKind.Rock : DecorKind.Bush;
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
            // 3) 숲 가장자리의 좁은 구석(몸이 겨우 들어가 걸리는 틈)은 나무를 더 심어 메운다.
            VillageRoominess.FillNarrowPockets(list);
            return list;
        }

        /// <summary>좁은 구석 메우기용 나무. 숲 안이라 서로 조금 더 붙어도(0.9타일) 그림이 자연스럽다.</summary>
        public const float PocketTreeGap = 0.9f;

        /// <summary>좁은 구석 메우기 나무는 건물 뒤 틈에도 심는다(건물 밑동에서 이만큼만 비운다).</summary>
        public const float PocketTreeBuildingMargin = 0.5f;

        public static void TryAddTree(List<DecorItem> list, float x, float y)
        {
            TryAdd(list, DecorKind.Tree, x, y, PocketTreeGap, PocketTreeBuildingMargin);
        }

        private static void TryAdd(List<DecorItem> list, DecorKind kind, float x, float y)
        {
            TryAdd(list, kind, x, y, Blocks(kind) ? 1.1f : 0.5f, 1f);
        }

        private static void TryAdd(List<DecorItem> list, DecorKind kind, float x, float y, float minGap, float buildingMargin)
        {
            if (x < -VillageLayout.HalfWidth + 0.3f || x > VillageLayout.HalfWidth - 0.3f) return;
            if (y < -VillageLayout.HalfHeight + 0.2f || y > VillageLayout.HalfHeight - 0.2f) return;
            if (VillageLayout.IsProtected(x, y, buildingMargin)) return;
            // 막히는 것끼리 너무 붙으면 그림이 겹쳐 보인다.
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
            for (int i = 0; i < VillageLayout.SpotCount; i++)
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
