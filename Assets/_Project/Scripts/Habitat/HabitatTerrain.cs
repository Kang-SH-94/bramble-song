// 역할: 구역 땅 그림 한 장(흙길·둑길·징검돌·물·숲 그늘)을 구역 땅 지도(ZoneMap)로 칠해 바닥 위에 깐다.
// 붙이는 곳: 서식지 "World" 아래 "Terrain" 오브젝트(HabitatWorld.Build가 만든다). 화면이 지워질 때 텍스처도 지운다.
// 새 화풍 숲속 빈터는 흙길·숲 그늘을 질감 그림(NewArtSprites)에서 따 온다(NewArtRules.GladeEnabled).
// 왜: 길과 물은 구역마다 모양이 달라 타일 그림 몇 장으로는 이음매가 어색하다. 들어올 때 한 번만 칠하고(약 10ms),
//     매 프레임에는 아무것도 하지 않는다(작업 규칙 1번). 크기 1024×576이라 텍스처 상한(2048) 안이다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatTerrain : MonoBehaviour
    {
        private Texture2D texture;
        private Sprite sprite;

        // 마스터 팔레트(Art/Source/palette.txt)의 색. 땅 그림도 같은 색만 쓴다.
        private static readonly Color32 E1 = Hex(0x5a3f2e), E2 = Hex(0x7d5a3e), E3 = Hex(0xa37a52), E4 = Hex(0xc9a070), E5 = Hex(0xe6c896);
        private static readonly Color32 W0 = Hex(0x1e3a4a), W1 = Hex(0x2d5a6b), W2 = Hex(0x3f7f88), W3 = Hex(0x6aa8a4);
        private static readonly Color32 G0 = Hex(0x1f3a32), G1 = Hex(0x2c5240), G2 = Hex(0x3f6e4a);
        private static readonly Color32 S0 = Hex(0x2f2c30), S1 = Hex(0x4a4548), S2 = Hex(0x6b6462), S3 = Hex(0x8f877e), S4 = Hex(0xb5ab9c);

        public static HabitatTerrain Create(Transform parent, HabitatSpec habitat)
        {
            var go = new GameObject("Terrain");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var t = go.AddComponent<HabitatTerrain>();
            t.Paint(habitat);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = t.sprite;
            // 바닥(-100) 위, 바닥 무늬(-90)·흔적·사람 아래.
            sr.sortingOrder = -95;
            return t;
        }

        private void Paint(HabitatSpec habitat)
        {
            var map = habitat.Map;
            // 세계 그림판(두 배 해상도)과 같은 칸으로 칠한다: 가장자리 선·잔물결·잔돌이 1배 그림보다 곱다.
            // 64×36칸 × 32 = 2048×1152, 아틀라스 상한(2048) 안이다.
            int ppu = Units.ArtPixelsPerUnit; // 칠하는 격자는 1칸 32px(두 배 그림판이어도 그대로: 텍스처가 2048을 넘지 않게)
            int w = ZoneMap.W * ppu, h = ZoneMap.H * ppu;
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            bool cave = habitat.Id == HabitatId.Cave;
            // 새 화풍(숲속 빈터): 흙길·숲 그늘을 질감 그림에서 따 오고, 가장자리를 들쭉날쭉 부드럽게 한다.
            Color32[] dirt = null, shade = null;
            if (NewArtRules.GladeEnabled && habitat.Id == HabitatId.Glade)
            {
                var dt = NewArtSprites.Texture("glade_dirt");
                var st = NewArtSprites.Texture("glade_shade");
                if (dt != null && st != null) { dirt = dt.GetPixels32(); shade = st.GetPixels32(); }
            }
            for (int cy = 0; cy < ZoneMap.H; cy++)
                for (int cx = 0; cx < ZoneMap.W; cx++)
                {
                    var t = map.At(cx, cy);
                    if (t == ZoneTerrain.Open) continue; // 트인 땅은 서식지 바닥 그림이 그대로 보인다
                    bool nearWater = map.At(cx + 1, cy) == ZoneTerrain.Water || map.At(cx - 1, cy) == ZoneTerrain.Water
                        || map.At(cx, cy + 1) == ZoneTerrain.Water || map.At(cx, cy - 1) == ZoneTerrain.Water;
                    for (int y = 0; y < ppu; y++)
                        for (int x = 0; x < ppu; x++)
                        {
                            int gx = cx * ppu + x, gy = cy * ppu + y;
                            uint n = Hash(gx, gy);
                            // 이 픽셀이 칸 가장자리에서 옆 칸(다른 땅)과 닿는지: 가장자리 한 줄을 진하게.
                            bool edge = (x == 0 && map.At(cx - 1, cy) != t) || (x == ppu - 1 && map.At(cx + 1, cy) != t)
                                || (y == 0 && map.At(cx, cy - 1) != t) || (y == ppu - 1 && map.At(cx, cy + 1) != t);
                            if (dirt != null && t != ZoneTerrain.Water)
                                px[gy * w + gx] = NewGladeColor(map, t, cx, cy, x, y, gx, gy, ppu, n, dirt, shade);
                            else
                                px[gy * w + gx] = Color(t, habitat.Id, cave, nearWater, edge, x, y, n);
                        }
                }
            texture.SetPixels32(px);
            texture.Apply(false, true); // 다시 읽지 않으니 CPU 쪽 사본을 버려 메모리를 아낀다
            sprite = Sprite.Create(texture, new Rect(0, 0, w, h), Vector2.zero, ppu);
        }

        private static Color32 Color(ZoneTerrain t, HabitatId id, bool cave, bool nearWater, bool edge, int x, int y, uint n)
        {
            switch (t)
            {
                case ZoneTerrain.Water:
                    if (edge) return W0;
                    // 잔물결: 가로로 짧은 밝은 줄을 드문드문.
                    if (n % 97 < 3) return W3;
                    return n % 5 == 0 ? W2 : W1;
                case ZoneTerrain.Path:
                    if (id == HabitatId.Swamp && nearWater)
                    {
                        // 나무 둑길: 세로 8칸(설계 4픽셀)마다 판자 틈.
                        if (y % 8 == 0) return E1;
                        return n % 7 == 0 ? E3 : E2;
                    }
                    if (id == HabitatId.Spring && nearWater)
                    {
                        // 여울의 징검돌: 물 위 둥근 돌.
                        // 칸 가운데(32칸 타일의 16)를 중심으로 한 둥근 돌. 반지름 기준은 두 배 칸에 맞춰 4배(거리 제곱).
                        int dx = x - 16, dy = y - 16;
                        int r2 = dx * dx + dy * dy;
                        if (r2 > 168) return r2 > 208 ? W1 : W2;
                        return r2 > 120 ? S2 : (dx < 0 && dy > 0 ? S4 : S3);
                    }
                    if (cave)
                    {
                        if (edge) return S1;
                        return n % 9 == 0 ? S4 : S3;
                    }
                    if (edge) return E3;
                    if (n % 23 == 0) return E5;
                    if (n % 31 == 0) return E2;
                    return E4;
                default: // 벽(숲 그늘·바위): 나무 사이로 보이는 어두운 덤불 바닥
                    if (cave) return n % 6 == 0 ? S1 : S0;
                    if (id == HabitatId.Swamp && n % 5 == 0) return G0;
                    return n % 4 == 0 ? G2 : G1;
            }
        }

        private const int TexSize = 128; // 땅 질감 그림 한 변(이음새 없이 반복)

        /// <summary>
        /// 새 화풍 숲속 빈터의 길·숲 그늘 한 픽셀. 다른 땅과 닿는 변까지의 거리가 들쭉날쭉한 띠(2~5픽셀)보다 가까우면 비워
        /// 바닥 잔디가 보이게 하고, 그다음 2픽셀은 진한 테로 칠한다. 칸 모양 그대로 네모난 길이 보이지 않게(작업 규칙 10번).
        /// </summary>
        private static Color32 NewGladeColor(ZoneMap map, ZoneTerrain t, int cx, int cy, int x, int y, int gx, int gy, int ppu, uint n, Color32[] dirt, Color32[] shade)
        {
            int d = ppu;
            if (map.At(cx - 1, cy) != t && x < d) d = x;
            if (map.At(cx + 1, cy) != t && ppu - 1 - x < d) d = ppu - 1 - x;
            if (map.At(cx, cy - 1) != t && y < d) d = y;
            if (map.At(cx, cy + 1) != t && ppu - 1 - y < d) d = ppu - 1 - y;
            // 띠 두께는 두 칸 단위로 천천히 바뀌게(픽셀마다 바뀌면 가장자리가 자글거린다).
            int band = 2 + (int)(Hash(gx >> 2, gy >> 2) % 4);
            if (d < band) return new Color32(0, 0, 0, 0);
            var src = t == ZoneTerrain.Path ? dirt : shade;
            var c = src[(gy % TexSize) * TexSize + (gx % TexSize)];
            if (t == ZoneTerrain.Path && d < band + 2)
                return new Color32((byte)(c.r * 4 / 5), (byte)(c.g * 4 / 5), (byte)(c.b * 4 / 5), 255);
            return c;
        }

        private static uint Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h;
            }
        }

        private static Color32 Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 0xff), (byte)(rgb & 0xff), 255);
        }

        private void OnDestroy()
        {
            // 들어올 때마다 새로 만드는 텍스처라 화면이 지워질 때 같이 지운다(안 지우면 구역을 옮길 때마다 메모리가 샌다).
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
