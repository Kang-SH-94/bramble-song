// 역할: 마을 땅 그림 한 장(흙길·잔디 광장 돌 테·개울·목장 연못)을 배치 표(VillageLayout)의 모양대로 칠해 잔디 바닥 위에 깐다.
// 붙이는 곳: 마을 화면(VillageScreen.BuildStatic)이 "Ground" 오브젝트를 만들어 붙인다. 화면이 지워질 때 텍스처도 지운다.
// 왜: 마을 3판은 길이 반듯한 네모 타일이라 "특색 없고 다 사각"이라는 지적을 받았다. 굽은 길·타원 광장·개울은
//     타일 몇 장으로 이음매 없이 만들기 어려워, 서식지 땅(HabitatTerrain)처럼 들어올 때 한 번 칠한다(약 10ms).
//     매 프레임에는 아무것도 하지 않는다(작업 규칙 1번). 마을 5판 세계(56×33타일)라 1792×1062로 텍스처 상한(2048) 안이다.
//     막힘·발소리 판정과 같은 표본(VillageLayout.PathSamples 등)으로 칠해서 보이는 길과 판정이 어긋나지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageGround : MonoBehaviour
    {
        private Texture2D texture;
        private Sprite sprite;

        // 마스터 팔레트(Art/Source/palette.txt)의 색. 땅 그림도 같은 색만 쓴다.
        private static readonly Color32 E1 = Hex(0x5a3f2e), E2 = Hex(0x7d5a3e), E3 = Hex(0xa37a52), E4 = Hex(0xc9a070), E5 = Hex(0xe6c896);
        private static readonly Color32 W1 = Hex(0x2d5a6b), W2 = Hex(0x3f7f88), W3 = Hex(0x6aa8a4), W4 = Hex(0xa8d4c4);
        private static readonly Color32 S1 = Hex(0x4a4548), S2 = Hex(0x6b6462), S3 = Hex(0x8f877e), S4 = Hex(0xb5ab9c), S5 = Hex(0xd6ccba), C0 = Hex(0xefe6d0);
        private static readonly Color32 G3 = Hex(0x5a8a52), G4 = Hex(0x82a862);

        /// <summary>잔디 광장 둘레 돌 테 두께(타일).</summary>
        private const float PlazaCurb = 0.2f;

        // 칠하는 땅 종류(칸마다 하나).
        private const byte None = 0, Dirt = 1, Stone = 2, Water = 3, Paved = 4;

        public static VillageGround Create(Transform parent, int sortingOrder)
        {
            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<VillageGround>();
            g.Paint();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = g.sprite;
            sr.sortingOrder = sortingOrder;
            return g;
        }

        private void Paint()
        {
            int ppu = Units.ArtPixelsPerUnit; // 칠하는 격자는 1칸 32px(두 배 그림판이어도 그대로: 텍스처가 2048을 넘지 않게)
            int w = Mathf.CeilToInt(VillageLayout.HalfWidth * 2 * ppu);
            int h = Mathf.CeilToInt(VillageLayout.HalfHeight * 2 * ppu) + 6; // 화면 위아래 끝까지 덮게 몇 줄 더
            float ox = w / 2f, oy = h / 2f;
            var kind = new byte[w * h];

            // 1) 개울·연못 → 2) 흙길 → 3) 돌 길(6판은 없음) → 4) 잔디 광장 돌 테 순서로 덮는다.
            Stamp(kind, w, h, ox, oy, ppu, VillageLayout.StreamSamples, Water);
            FillEllipse(kind, w, h, ox, oy, ppu, VillageLayout.PondX, VillageLayout.PondY, VillageLayout.PondRX, VillageLayout.PondRY, Water);
            Stamp(kind, w, h, ox, oy, ppu, VillageLayout.PathSamples, Dirt);
            Stamp(kind, w, h, ox, oy, ppu, VillageLayout.PavedSamples, Paved);
            int px0 = Mathf.FloorToInt(ox + (VillageLayout.PlazaX - VillageLayout.PlazaRX * 1.1f) * ppu), px1 = Mathf.CeilToInt(ox + (VillageLayout.PlazaX + VillageLayout.PlazaRX * 1.1f) * ppu);
            int py0 = Mathf.FloorToInt(oy + (VillageLayout.PlazaY - VillageLayout.PlazaRY * 1.1f) * ppu), py1 = Mathf.CeilToInt(oy + (VillageLayout.PlazaY + VillageLayout.PlazaRY * 1.1f) * ppu);
            for (int y = Mathf.Max(0, py0); y < Mathf.Min(h, py1); y++)
                for (int x = Mathf.Max(0, px0); x < Mathf.Min(w, px1); x++)
                {
                    // 잔디 광장은 잔디 그대로(투명) 두고, 둘레에만 돌 테를 두른다(고리 길과 잔디 섬 경계가 또렷하게).
                    float tx = (x + 0.5f - ox) / ppu, ty = (y + 0.5f - oy) / ppu;
                    if (VillageLayout.InPlaza(tx, ty, 0f) && !VillageLayout.InPlaza(tx, ty, -PlazaCurb)) kind[y * w + x] = Stone;
                }

            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte k = kind[y * w + x];
                    int i = y * w + x;
                    uint n = Hash(x, y);
                    if (k == None)
                    {
                        // 물가 흙 테: 물과 맞닿은 잔디 두 줄을 젖은 흙으로(물이 잔디 위에 떠 보이지 않게).
                        if (Near(kind, w, h, x, y, Water, 2)) px[i] = n % 3 == 0 ? E1 : E2;
                        continue; // 나머지는 투명: 아래 잔디 타일이 보인다
                    }
                    int edge = EdgeDistance(kind, w, h, x, y, k);
                    if (k == Water) px[i] = WaterColor(x, y, n, edge, kind, w, h);
                    else if (k == Dirt) px[i] = edge == 1 ? E2 : edge == 2 && ((x + y) & 1) == 0 ? E3 : DirtColor(x, y, n);
                    else if (k == Paved) px[i] = edge == 1 ? S1 : edge == 2 ? S2 : EdgeBand(kind, w, h, x, y, k) ? CurbColor(x, y) : PavedColor(x, y);
                    else px[i] = edge == 1 ? S1 : edge == 2 && ((x + y) & 1) == 0 ? S2 : CobbleColor(x, y);
                }
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(px);
            texture.Apply(false, true); // 다시 읽지 않으니 CPU 쪽 사본을 버려 메모리를 아낀다
            sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }

        /// <summary>표본 원마다 그 둘레 사각형만 돌며 칠한다(화면 전체를 원마다 돌지 않게).</summary>
        private static void Stamp(byte[] kind, int w, int h, float ox, float oy, int ppu, float[] samples, byte value)
        {
            for (int s = 0; s < samples.Length; s += 3)
            {
                float cx = ox + samples[s] * ppu, cy = oy + samples[s + 1] * ppu, r = samples[s + 2] * ppu;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r));
                float r2 = r * r;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        if (dx * dx + dy * dy <= r2) kind[y * w + x] = value;
                    }
            }
        }

        /// <summary>타원 안을 칠한다(목장 연못).</summary>
        private static void FillEllipse(byte[] kind, int w, int h, float ox, float oy, int ppu, float cx, float cy, float rx, float ry, byte value)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(ox + (cx - rx) * ppu)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(ox + (cx + rx) * ppu));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(oy + (cy - ry) * ppu)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(oy + (cy + ry) * ppu));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = ((x + 0.5f - ox) / ppu - cx) / rx, ny = ((y + 0.5f - oy) / ppu - cy) / ry;
                    if (nx * nx + ny * ny <= 1f) kind[y * w + x] = value;
                }
        }

        /// <summary>큰길 가장자리 테두리 돌 띠(안쪽 3~6칸): 다른 땅이 6칸 안에 있으면 true.</summary>
        private static bool EdgeBand(byte[] kind, int w, int h, int x, int y, byte k)
        {
            for (int d = 3; d <= 6; d++)
                if (Other(kind, w, h, x + d, y, k) || Other(kind, w, h, x - d, y, k) || Other(kind, w, h, x, y + d, k) || Other(kind, w, h, x, y - d, k))
                    return true;
            return false;
        }

        private static Color32 CurbColor(int x, int y)
        {
            // 테두리 돌: 6칸마다 이음매가 있는 긴 돌(큰길이 골목·풀밭과 또렷이 갈리게).
            return ((x / 6 + y / 6) & 1) == 0 ? S3 : S4;
        }

        private static Color32 PavedColor(int x, int y)
        {
            // 큰길: 네모 돌 11×7칸을 한 줄마다 반 칸씩 엇갈려 줄 맞춰 깐다(광장의 둥근 돌과 다르게).
            int row = y / 8, ry = y % 8;
            int cx = x + (row & 1) * 6;
            int col = cx / 12, rx = cx % 12;
            if (rx == 0 || ry == 7) return S3;                 // 틈
            if (ry == 0) return S2;                            // 돌 아래 그림자(텍스처는 아래가 0줄)
            uint c = Hash(col, row) % 6;
            return c == 0 ? S5 : c == 1 ? C0 : S4;
        }

        /// <summary>가장자리까지 거리: 1 = 바로 옆 칸이 다른 땅, 2 = 두 칸 안, 0 = 안쪽.</summary>
        private static int EdgeDistance(byte[] kind, int w, int h, int x, int y, byte k)
        {
            for (int d = 1; d <= 2; d++)
            {
                if (Other(kind, w, h, x + d, y, k) || Other(kind, w, h, x - d, y, k) || Other(kind, w, h, x, y + d, k) || Other(kind, w, h, x, y - d, k))
                    return d;
            }
            return 0;
        }

        private static bool Other(byte[] kind, int w, int h, int x, int y, byte k)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false; // 화면 밖은 같은 땅으로 친다(끝에 테가 생기지 않게)
            return kind[y * w + x] != k;
        }

        private static bool Near(byte[] kind, int w, int h, int x, int y, byte k, int dist)
        {
            for (int d = 1; d <= dist; d++)
            {
                if (x + d < w && kind[y * w + x + d] == k) return true;
                if (x - d >= 0 && kind[y * w + x - d] == k) return true;
                if (y + d < h && kind[(y + d) * w + x] == k) return true;
                if (y - d >= 0 && kind[(y - d) * w + x] == k) return true;
            }
            return false;
        }

        private static Color32 DirtColor(int x, int y, uint n)
        {
            // 잔자갈: 2×2 돌 하나를 드문드문(밝은 위, 어두운 아래). 칸 묶음(2×2)마다 한 번만 고른다.
            uint cell = Hash(x >> 1, y >> 1);
            if (cell % 113 == 0) return (y & 1) == 1 ? S4 : S3;
            if (n % 17 == 0) return E3;
            if (n % 41 == 0) return E5;
            return E4;
        }

        private static Color32 CobbleColor(int x, int y)
        {
            // 둥근 돌 9×6칸을 한 줄마다 반 칸씩 엇갈려 깐다. 돌 사이 틈은 어둡고, 돌 아래 한 줄은 그림자.
            int row = y / 7, ry = y % 7;
            int cx = x + (row & 1) * 5;
            int col = cx / 10, rx = cx % 10;
            if (rx == 0 || ry == 6) return S3;                 // 틈
            bool corner = (rx == 1 || rx == 9) && (ry == 0 || ry == 5);
            if (corner) return S3;
            if (ry == 0) return S2;                            // 돌 아래 그림자(텍스처는 아래가 0줄)
            uint c = Hash(col, row) % 5;
            return c == 0 ? S5 : c == 1 ? C0 : S4;
        }

        private static Color32 WaterColor(int x, int y, uint n, int edge, byte[] kind, int w, int h)
        {
            if (edge == 1) return W1;
            // 물결: 가로로 짧은 밝은 줄. 줄 시작점을 해시로 드문드문 고르고 오른쪽으로 몇 칸 잇는다.
            for (int k = 0; k < 8; k++)
            {
                uint s = Hash(x - k, y);
                if (s % 211 == 0) return k < 3 && s % 3 == 0 ? W4 : W3;
            }
            return edge == 2 ? W1 : W2;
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
            // 마을에 들어올 때마다 새로 만드는 텍스처라 화면이 지워질 때 같이 지운다(안 지우면 오갈 때마다 메모리가 샌다).
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
