// 역할: 마을 장식(나무, 바위, 덤불, 꽃, 풀) 배치를 씨앗으로 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 화면이 결과 목록대로 그림을 놓는다.
// 규칙(작업 규칙 10번): 고르게 뿌리지 않고 덩어리로 모은다. 나무·바위 둘레는 빽빽하게, 길과 빈터는 비운다.
// 맵 경계는 반듯한 벽 대신 가장자리 나무 덩어리로 자연스럽게 막는다. 같은 씨앗이면 같은 배치(버그 재현용).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>저장되지 않지만 그림 키와 짝이라 숫자를 직접 적는다.</summary>
    public enum DecorKind { Tree = 0, Rock = 1, Bush = 2, Flower = 3, Grass = 4, Well = 5, Lamp = 6, FlowerBed = 7, Peddler = 8,
        // 새 화풍 마을(NewArtRules.VillageEnabled)에만 놓는 것: 큰 나무, 긴 의자 (11~13은 지운 화분·생울타리·텃밭 상자, 다시 쓰지 않는다)
        BigTree = 9, Bench = 10,
        // 정류장 곁(12-23): 벚나무, 광장 게시판 옆 우체통
        Cherry = 14, PostBox = 15,
        // 꽃밭·텃밭(VillageGardens): 작은 덤불, 고사리, 꽃 네 색, 밭작물. 모두 밟고 지나간다
        ShrubWhite = 16, ShrubPink = 17, Fern = 18, FlowerYellow = 19, FlowerPink = 20, FlowerWhite = 21, FlowerPurple = 22,
        CropLeaf = 23, CropLettuce = 24, CropCabbage = 25,
        // 목장 마당 작업대의 막히는 몸(그림은 RanchYard가 따로 놓는다)
        WorkStation = 26 }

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
        /// 울타리 밖 덤불·바위 덩어리 중심 후보(타일). 숲 사이 빈터를 꾸민다(목동은 못 들어가는 곳).
        /// 중심이 보호 구역에 걸려도 덩어리 안의 각 장식을 따로 검사해서 걸리는 것만 뺀다.
        /// </summary>
        private static readonly float[] ClusterCenters =
        {
            -20f, 12.6f,  -8f, 12.8f,  3.6f, 11.6f,  -19f, -15.2f,  -2f, -15.0f,  16f, -14.6f,  27f, 2f,
        };

        /// <summary>울타리 안 꽃·풀 덩어리 중심(막히는 것 없이 꽃·풀만). 구석과 집 사이 빈터.</summary>
        private static readonly float[] FlowerCenters =
        {
            -23.2f, -1.5f,  -14.4f, 7.6f,  -1.2f, 1.4f,  -6.4f, -11.6f,  -19.6f, -11.0f,  -3.0f, 7.8f,  -23.4f, 2.8f,
        };

        /// <summary>숲 후보를 찍는 격자 간격(타일). 후보마다 흔들어 반듯한 줄로 안 보이게 한다.</summary>
        private const float ForestGrid = 0.9f;

        /// <summary>
        /// 숲 빽빽함(0~1): 세계 가장자리는 빽빽하게, 울타리 가까운 빈터는 성기게(울타리 밖 풀밭이 조금 보이게).
        /// 반듯한 띠가 아니라 자리마다 깊이가 달라 들쭉날쭉한 숲 가장자리가 된다(작업 규칙 10번).
        /// </summary>
        public static float ForestDensity(float x, float y)
        {
            float fromEdge = System.Math.Min(HalfW - System.Math.Abs(x), HalfH - System.Math.Abs(y));
            float depth = 2.2f + 0.9f * (float)System.Math.Sin(x * 0.55 + y * 0.4 + 1) + 0.4f * (float)System.Math.Sin(x * 1.7 - y);
            return fromEdge < depth ? 0.95f : 0.45f;
        }

        public static bool Blocks(DecorKind k)
        {
            return k == DecorKind.Tree || k == DecorKind.Rock || k == DecorKind.Well || k == DecorKind.Lamp || k == DecorKind.Peddler
                || k == DecorKind.BigTree || k == DecorKind.Bench
                || k == DecorKind.Cherry || k == DecorKind.PostBox || k == DecorKind.WorkStation;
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
                case DecorKind.Peddler: return NeighborRules.BodyRadius;   // 떠돌이 상인: 이웃과 같은 사람 몸
                case DecorKind.BigTree: return 0.5f;  // 굵은 줄기
                case DecorKind.Bench: return 0.45f;
                case DecorKind.Cherry: return 0.35f;  // 어린 벚나무라 줄기가 가늘다
                case DecorKind.PostBox: return 0.25f;
                case DecorKind.WorkStation: return 0.35f; // 작업대 폭만큼 나란히 놓는다(RanchYardRules.AddSolids)
                default: return 0f;                   // 작은 덤불·밭작물·꽃·풀은 밟고 지나간다
            }
        }

        /// <summary>게임 마을이 쓰는 장식 씨앗. 마을 모양은 날마다 바뀌지 않는다(좁은 틈 테스트도 이 씨앗으로 본다).</summary>
        public const int VillageSeed = 1;

        public static List<DecorItem> Generate(int seed)
        {
            var list = new List<DecorItem>();
            var rng = new SeededRandom(unchecked(seed * 92821 + DecorStageSalt));
            // 1) 숲: 울타리 밖(목동이 못 가는 곳)만. 출구·개울·울타리 둘레는 보호 구역이라 저절로 비워진다.
            for (float gy = -HalfH - 0.4f; gy <= HalfH + 0.4f; gy += ForestGrid)
                for (float gx = -HalfW - 0.4f; gx <= HalfW + 0.4f; gx += ForestGrid)
                {
                    float x = gx + (float)(rng.NextDouble() - 0.5) * 0.6f;
                    float y = gy + (float)(rng.NextDouble() - 0.5) * 0.5f;
                    if (rng.NextDouble() > ForestDensity(x, y) || VillageLayout.InsideFences(x, y)) continue;
                    TryAdd(list, DecorKind.Tree, x, y);
                }
            // 2) 울타리 밖 덩어리: 바위나 덤불 하나가 중심, 둘레에 덤불·꽃·풀.
            for (int c = 0; c < ClusterCenters.Length; c += 2)
            {
                float cx = ClusterCenters[c] + (float)(rng.NextDouble() - 0.5) * 1.2f;
                float cy = ClusterCenters[c + 1] + (float)(rng.NextDouble() - 0.5) * 0.8f;
                DecorKind core = rng.NextDouble() < 0.4 ? DecorKind.Rock : DecorKind.Bush;
                float kx = cx + (float)(rng.NextDouble() - 0.5) * 3.2f, ky = cy + (float)(rng.NextDouble() - 0.5) * 1.4f;
                if (!VillageLayout.InsideFences(kx, ky)) TryAdd(list, core, kx, ky);
                AddSmalls(list, rng, cx, cy, 0.35);
            }
            // 3) 울타리 안 꽃·풀 덩어리(막히는 것 없이). 덤불은 지나가는 작은 덤불이라 둔다.
            for (int c = 0; c < FlowerCenters.Length; c += 2)
                AddSmalls(list, rng, FlowerCenters[c], FlowerCenters[c + 1], 0.15);
            // 4) 좁은 구석(몸이 겨우 들어가 걸리는 틈)은 나무를 더 심어 메운다.
            VillageRoominess.FillNarrowPockets(list);
            return list;
        }

        /// <summary>덩어리 둘레에 덤불(bushShare 비율)·풀·꽃을 빽빽하게.</summary>
        private static void AddSmalls(List<DecorItem> list, SeededRandom rng, float cx, float cy, double bushShare)
        {
            int smalls = 6 + (int)(rng.NextDouble() * 5);
            for (int i = 0; i < smalls; i++)
            {
                double r = rng.NextDouble();
                DecorKind k = r < bushShare ? DecorKind.Bush : r < bushShare + 0.3 ? DecorKind.Grass : DecorKind.Flower;
                TryAdd(list, k, cx + (float)(rng.NextDouble() - 0.5) * 3.6f, cy + (float)(rng.NextDouble() - 0.5) * 2.2f);
            }
        }

        /// <summary>
        /// 걷기 막힘에 쓸 장식만 골라낸다: 막히는 것(나무·바위) 중 울타리 안쪽 땅에서 1.5타일 안에 있는 것.
        /// 울타리 밖 숲 수백 그루는 울타리가 이미 막아 판정에 쓸모가 없는데, 매 걸음 다 훑으면 느려진다(작업 규칙 1번).
        /// </summary>
        public static List<DecorItem> Solid(List<DecorItem> all)
        {
            var list = new List<DecorItem>();
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i];
                if (!Blocks(d.Kind)) continue;
                if (NearInside(d.X, d.Y, 1.5f)) list.Add(d);
            }
            return list;
        }

        private static bool NearInside(float x, float y, float m)
        {
            return VillageLayout.InsideFences(x, y) || VillageLayout.InsideFences(x + m, y) || VillageLayout.InsideFences(x - m, y)
                || VillageLayout.InsideFences(x, y + m) || VillageLayout.InsideFences(x, y - m);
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
