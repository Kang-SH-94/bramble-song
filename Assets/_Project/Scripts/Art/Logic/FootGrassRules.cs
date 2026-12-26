// 역할: 캐릭터 발밑이 풀밭인지 흙길인지(FootGroundMap)와, 발을 살짝 가리는 풀·들판 풀포기를 어디에 놓을지(FootGrassRules) 정하는 규칙. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. GroundBlend(캐릭터 발밑)·GrassTufts(들판 풀포기)가 읽는다.
// 왜: 맵과 캐릭터가 스티커처럼 따로 놀아 보인다는 지적(12-25) → 둘이 같은 풀을 나눠 갖게 한다. 풀 자리는 땅에 고정이라
//   캐릭터가 걸어도 풀이 따라 미끄러지지 않고, 발에 가까운 것만 자라 보인다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>발밑 땅. None = 물·벽·다리·길 가장자리(풀도 먼지도 없음).</summary>
    public enum FootGround { None = 0, Grass = 1, Dust = 2 }

    /// <summary>자리마다 발밑 땅을 알려 준다. 마을 길 검사는 원 수백 개를 훑어 무거우니 1/4칸마다 한 번만 묻고 적어 둔다.</summary>
    public sealed class FootGroundMap
    {
        private const float CellsPerTile = 4f;
        private readonly Func<float, float, FootGround> ask;
        private readonly float left, bottom;
        private readonly int w, h;
        private readonly byte[] known; // 0 = 아직 안 물음, 그 밖 = 땅 + 1

        /// <summary>풀 색에 곱하는 색(곳마다 잔디 빛깔이 다르다).</summary>
        public readonly float TintR, TintG, TintB;

        public FootGroundMap(float left, float bottom, float width, float height, float[] tint, Func<float, float, FootGround> ask)
        {
            this.left = left; this.bottom = bottom; this.ask = ask;
            w = (int)Math.Ceiling(width * CellsPerTile); h = (int)Math.Ceiling(height * CellsPerTile);
            known = new byte[w * h];
            TintR = tint[0]; TintG = tint[1]; TintB = tint[2];
        }

        public FootGround At(float x, float y)
        {
            int cx = (int)Math.Floor((x - left) * CellsPerTile), cy = (int)Math.Floor((y - bottom) * CellsPerTile);
            if (cx < 0 || cy < 0 || cx >= w || cy >= h) return FootGround.None;
            int i = cy * w + cx;
            if (known[i] == 0) known[i] = (byte)(1 + (int)ask(left + (cx + 0.5f) / CellsPerTile, bottom + (cy + 0.5f) / CellsPerTile));
            return (FootGround)(known[i] - 1);
        }

        // 구운 바닥의 길·물 가장자리는 칸보다 둥글게 그려졌다: 칸 경계에서 이만큼(타일)은 풀을 놓지 않는다.
        private const float EdgeMargin = 0.3f;
        /// <summary>마을 길가에 이미 그려진 풀 띠 너비(타일). 여기까지는 풀을 새로 놓지 않는다.</summary>
        private const float VillagePathMargin = 0.35f;

        /// <summary>서식지 구역의 발밑. 땅 지도가 없는 옛 한 판이면 null(풀·먼지 없음).</summary>
        public static FootGroundMap ForHabitat(HabitatSpec spec)
        {
            var map = spec.Map;
            if (map == null) return null;
            bool grove = StarGroveRules.IsGroveZone(spec.Zone);
            bool cave = spec.Id == HabitatId.Cave && !grove; // 동굴 바닥은 흙과 돌뿐이라 풀이 자라지 않는다
            return new FootGroundMap(0, 0, ZoneMap.W, ZoneMap.H, HabitatTint(spec.Id, grove), (x, y) =>
            {
                var here = Cell(map, x, y);
                if (here == ZoneTerrain.Path) return FootGround.Dust;
                if (here != ZoneTerrain.Open) return FootGround.None;
                if (cave) return FootGround.Dust;
                bool inside = Cell(map, x - EdgeMargin, y) == ZoneTerrain.Open && Cell(map, x + EdgeMargin, y) == ZoneTerrain.Open
                    && Cell(map, x, y - EdgeMargin) == ZoneTerrain.Open && Cell(map, x, y + EdgeMargin) == ZoneTerrain.Open;
                return inside ? FootGround.Grass : FootGround.None;
            });
        }

        /// <summary>마을의 발밑.</summary>
        public static FootGroundMap ForVillage()
        {
            return new FootGroundMap(-VillageLayout.HalfWidth, -VillageLayout.HalfHeight, VillageLayout.HalfWidth * 2, VillageLayout.HalfHeight * 2, VillageTint, (x, y) =>
            {
                if (VillageLayout.OnBridgeOrLanding(x, y) || VillageLayout.InWater(x, y, 0.3f) || VillageLayout.InPond(x, y, 0.3f)) return FootGround.None;
                if (VillageLayout.IsOnPath(x, y)) return FootGround.Dust;
                if (VillageLayout.InSamples(VillageLayout.PathSamples, x, y, VillagePathMargin) || VillageLayout.InSamples(VillageLayout.PavedSamples, x, y, VillagePathMargin)) return FootGround.None;
                return FootGround.Grass;
            });
        }

        private static ZoneTerrain Cell(ZoneMap map, float x, float y) { return map.At((int)Math.Floor(x), (int)Math.Floor(y)); }

        // 풀 조각은 숲속 빈터 잔디색으로 그렸다. 다른 곳은 그곳 바닥 그림의 잔디 평균 색에 맞춰 곱한다.
        private static readonly float[] VillageTint = { 0.79f, 0.94f, 0.95f }, GladeTint = { 1f, 1f, 1f }, SpringTint = { 1f, 1f, 1f },
            SwampTint = { 0.88f, 0.88f, 0.95f }, GroveTint = { 0.55f, 0.68f, 1f };

        private static float[] HabitatTint(HabitatId id, bool grove)
        {
            if (grove) return GroveTint;
            return id == HabitatId.Swamp ? SwampTint : id == HabitatId.Spring ? SpringTint : GladeTint;
        }
    }

    /// <summary>풀 하나. X·Y는 밑동 자리(타일), Size 0~2는 자란 정도, Alpha는 진하기.</summary>
    public struct GrassBlade
    {
        public float X, Y, Alpha;
        public int Variant, Size;
    }

    public static class FootGrassRules
    {
        public const int Variants = 4, Sizes = 3, TuftVariants = 3;
        /// <summary>한 캐릭터 발 앞(또는 뒤)에 놓는 풀 최대 수.</summary>
        public const int MaxBlades = 16;

        // 풀 자리 간격과 퍼지는 폭(타일). 시안(12-25 확정)의 픽셀 값을 1칸 64픽셀로 나눈 것이다.
        private const float StepX = 11f / 64f, StepY = 7f / 64f, Spread = 8f / 64f, FrontDepth = 10f / 64f, BackDepth = 7f / 64f;
        private const double SkipChance = 0.25;

        /// <summary>몸 그림 폭에서 발 둘레 반폭(타일).</summary>
        public static float HalfWidth(float spriteWidth) { return Math.Min(0.9f, spriteWidth * 0.36f); }

        /// <summary>
        /// 발 둘레 풀을 buffer에 채우고 수를 돌려준다. front = 발 앞(캐릭터 위에 그려 발을 가림), 아니면 발 뒤.
        /// 움직이는 동안 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// </summary>
        public static int Fill(FootGroundMap ground, float footX, float footY, float halfWidth, bool front, GrassBlade[] buffer)
        {
            float rx = halfWidth + Spread, depth = front ? FrontDepth : BackDepth;
            int i0 = (int)Math.Floor((footX - rx) / StepX), i1 = (int)Math.Floor((footX + rx) / StepX);
            int j0 = (int)Math.Floor((footY - depth) / StepY), j1 = (int)Math.Floor((footY + depth) / StepY);
            int n = 0;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    if (Hash(i, j, 3) < SkipChance) continue; // 고르게 심지 않고 군데군데 비운다
                    float x = (i + (float)Hash(i, j, 1)) * StepX, y = (j + (float)Hash(i, j, 2)) * StepY;
                    if (y < footY != front) continue;
                    float dx = (x - footX) / rx, dy = (y - footY) / depth;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f || ground.At(x, y) != FootGround.Grass) continue;
                    float near = Math.Min(1f, (1f - d) * 2.6f);
                    if (n == buffer.Length) return n;
                    buffer[n++] = new GrassBlade
                    {
                        X = x, Y = y, Alpha = near, Variant = (int)(Hash(i, j, 4) * Variants),
                        Size = near < 0.35f ? 0 : near < 0.75f ? 1 : 2,
                    };
                }
            return n;
        }

        // 들판 풀포기: 이만큼 떨어진 자리마다 제비를 뽑는다. 수는 그리기 부담을 막으려고 위 끝을 둔다.
        private const float TuftStep = 1f;
        private const double TuftChance = 0.17;
        public const int MaxTufts = 170;

        /// <summary>들판에 심는 풀포기 자리(X·Y·Variant). 자리마다 정해진 난수라 들를 때마다 같다. free가 false인 곳(길목·덤불 앞·물건)은 비운다.</summary>
        public static List<GrassBlade> Tufts(FootGroundMap ground, float left, float bottom, float width, float height, int seed, Func<float, float, bool> free)
        {
            var list = new List<GrassBlade>();
            int cols = (int)(width / TuftStep), rows = (int)(height / TuftStep);
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    if (Hash(i, j, seed * 16 + 5) >= TuftChance) continue;
                    float x = left + (i + (float)Hash(i, j, seed * 16 + 6)) * TuftStep, y = bottom + (j + (float)Hash(i, j, seed * 16 + 7)) * TuftStep;
                    // 포기 폭(반 칸)만큼 양옆도 풀밭이어야 길·물 위로 삐져나오지 않는다.
                    if (ground.At(x, y) != FootGround.Grass || ground.At(x - 0.28f, y) != FootGround.Grass || ground.At(x + 0.28f, y) != FootGround.Grass || !free(x, y)) continue;
                    if (list.Count == MaxTufts) return list;
                    list.Add(new GrassBlade { X = x, Y = y, Alpha = 1f, Variant = (int)(Hash(i, j, seed * 16 + 8) * TuftVariants), Size = 2 });
                }
            return list;
        }

        /// <summary>서식지에서 풀포기를 심어도 되는 자리인지: 막힌 칸, 덤불·재료·막힌 자리·노래 자리, 입구·출구 둘레는 비운다(작업 규칙 10번 보호 구역).</summary>
        public static bool HabitatFree(HabitatSpec spec, HabitatLayout layout, float x, float y)
        {
            if (layout.IsBlocked((int)Math.Floor(x), (int)Math.Floor(y))) return false;
            if (Near(spec.Entrance, x, y, 2f) || (spec.HasClearSpot && Near(spec.ClearSpot, x, y, 1.3f))) return false;
            foreach (var p in spec.Spots) if (Near(p, x, y, 1.3f)) return false;
            foreach (var p in spec.Nodes) if (Near(p, x, y, 1.1f)) return false;
            foreach (var g in spec.Gates) if (Near(g.At, x, y, 2f)) return false;
            foreach (var e in spec.Exits) if (Near(e.At, x, y, 2.5f)) return false;
            foreach (var p in layout.Props) if (Near(p.At, x, y, 0.8f)) return false;
            return true;
        }

        private static bool Near(GridPoint p, float x, float y, float r)
        {
            float dx = x - p.X - 0.5f, dy = y - p.Y - 0.5f;
            return dx * dx + dy * dy < r * r;
        }

        /// <summary>자리 (x, y)의 k번째 정해진 난수(0 이상 1 미만). 같은 자리는 늘 같은 값이다.</summary>
        public static double Hash(int x, int y, int k)
        {
            unchecked
            {
                uint n = (uint)(x * 374761 + y * 668265 + k * 9176 + 13) * 1274126177u;
                n = (n ^ (n >> 15)) * 2246822519u;
                return (n ^ (n >> 13)) / 4294967296.0;
            }
        }
    }
}
