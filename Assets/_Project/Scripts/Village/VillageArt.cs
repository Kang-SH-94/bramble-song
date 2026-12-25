// 역할: 마을 그림 키로 Sprite를 받는다. 그림 스레드의 그림이 없으면 건물 크기에 맞는 임시 그림을 준다.
// 붙이는 곳: 없음 (정적 도구). 키 약속: building.<ranch|workshop|nursery|stage>.lv1~3, building.plot, building.cabin,
//   village.ground, village.fence, village.fence.side, village.sign, village.tree / rock / bush / flower / grass,
//   village.well / lamp / flowerbed / bridge (마을 4판 소품, Art/Source/Village/props.txt).
// 새 화풍(NewArtRules.VillageEnabled)이면 같은 키가 village_atlas에서 나오고, 새 화풍에만 있는 키도 쓴다:
//   building.house.0~2(이웃 집), village.fence.run.<울타리 줄 번호>, village.fence.post, village.bigtree / bench / cherry / post / stop,
//   꽃밭·텃밭(VillageGardens): village.shrub.<white|pink>, village.fern, village.flower.<yellow|pink|white|purple>, village.crop.<leaf|lettuce|cabbage>.
// 공용 SpriteRegistry의 임시 그림은 작은 덩어리라 건물로 쓰기 어려워서, 마을 것만 여기서 따로 만든다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillageArt
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, Sprite> placeholders = new Dictionary<string, Sprite>();

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            placeholders.Clear();
        }

        /// <summary>건물 그림 키. 0레벨(아직 안 지음)은 공사 자리 그림.</summary>
        public static string BuildingKey(BuildingId b, int level)
        {
            if (level <= 0) return "building.plot";
            return "building." + b.ToString().ToLowerInvariant() + ".lv" + Mathf.Clamp(level, 1, BuildingRules.MaxLevel);
        }

        public static string DecorKey(DecorKind k)
        {
            switch (k)
            {
                case DecorKind.Tree: return "village.tree";
                case DecorKind.Rock: return "village.rock";
                case DecorKind.Bush: return "village.bush";
                case DecorKind.Flower: return "village.flower";
                case DecorKind.Well: return "village.well";
                case DecorKind.Lamp: return "village.lamp";
                case DecorKind.FlowerBed: return "village.flowerbed";
                case DecorKind.BigTree: return "village.bigtree";
                case DecorKind.Bench: return "village.bench";
                case DecorKind.Cherry: return "village.cherry";
                case DecorKind.PostBox: return "village.post";
                case DecorKind.ShrubWhite: return "village.shrub.white";
                case DecorKind.ShrubPink: return "village.shrub.pink";
                case DecorKind.Fern: return "village.fern";
                case DecorKind.FlowerYellow: return "village.flower.yellow";
                case DecorKind.FlowerPink: return "village.flower.pink";
                case DecorKind.FlowerWhite: return "village.flower.white";
                case DecorKind.FlowerPurple: return "village.flower.purple";
                case DecorKind.CropLeaf: return "village.crop.leaf";
                case DecorKind.CropLettuce: return "village.crop.lettuce";
                case DecorKind.CropCabbage: return "village.crop.cabbage";
                default: return "village.grass";
            }
        }

        public static Sprite Get(string key)
        {
            if (SpriteRegistry.Provider != null)
            {
                var s = SpriteRegistry.Provider(key);
                if (s != null) return s;
            }
            Sprite cached;
            if (placeholders.TryGetValue(key, out cached)) return cached;
            cached = MakePlaceholder(key);
            placeholders[key] = cached;
            return cached;
        }

        /// <summary>임시 그림: 키마다 크기와 색을 정한 단순한 모양. 기준점은 밑동 가운데(땅에 붙어 보이게).</summary>
        private static Sprite MakePlaceholder(string key)
        {
            int w = 16, h = 16;
            Color body = new Color(0.55f, 0.45f, 0.32f), roof = new Color(0.45f, 0.25f, 0.2f);
            bool house = false, tiled = false, round = false;
            if (key.StartsWith("building.ranch")) { w = 64; h = 48; house = true; roof = new Color(0.55f, 0.28f, 0.22f); }
            else if (key.StartsWith("building.workshop")) { w = 48; h = 48; house = true; body = new Color(0.5f, 0.42f, 0.36f); roof = new Color(0.3f, 0.32f, 0.4f); }
            else if (key.StartsWith("building.nursery")) { w = 48; h = 40; house = true; body = new Color(0.62f, 0.55f, 0.4f); roof = new Color(0.62f, 0.5f, 0.25f); }
            else if (key.StartsWith("building.stage")) { w = 64; h = 48; house = true; body = new Color(0.5f, 0.36f, 0.26f); roof = new Color(0.3f, 0.4f, 0.55f); }
            else if (key == "building.cabin") { w = 64; h = 48; house = true; body = new Color(0.5f, 0.38f, 0.26f); roof = new Color(0.35f, 0.24f, 0.18f); }
            else if (key == "building.plot") { w = 48; h = 24; body = new Color(0.45f, 0.36f, 0.24f); }
            else if (key == "village.ground") { tiled = true; body = new Color(0.36f, 0.5f, 0.3f); }
            else if (key == "village.fence") { w = 16; h = 14; body = new Color(0.52f, 0.38f, 0.24f); }
            else if (key == "village.fence.side") { w = 4; h = 16; body = new Color(0.52f, 0.38f, 0.24f); }
            else if (key == "village.sign") { w = 14; h = 18; body = new Color(0.6f, 0.46f, 0.3f); }
            else if (key == "village.tree") { w = 28; h = 40; round = true; body = new Color(0.2f, 0.4f, 0.25f); }
            else if (key == "village.rock") { w = 18; h = 12; round = true; body = new Color(0.5f, 0.5f, 0.48f); }
            else if (key == "village.bush") { w = 18; h = 12; round = true; body = new Color(0.25f, 0.45f, 0.27f); }
            else if (key == "village.flower") { w = 8; h = 6; round = true; body = new Color(0.82f, 0.7f, 0.45f); }
            else if (key == "village.grass") { w = 8; h = 5; round = true; body = new Color(0.32f, 0.52f, 0.3f); }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            var dark = new Color(body.r * 0.7f, body.g * 0.7f, body.b * 0.7f, 1);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.clear;
                    if (tiled) c = ((x * 7 + y * 13) % 11 == 0) ? dark : body;
                    else if (house)
                    {
                        int wallTop = h * 55 / 100;
                        if (y < wallTop) c = (x == 0 || x == w - 1 || y == 0) ? dark : body;
                        else
                        {
                            // 지붕: 위로 갈수록 좁아지는 삼각형
                            int inset = (y - wallTop) * (w / 2) / (h - wallTop);
                            if (x >= inset && x < w - inset) c = roof;
                        }
                        // 문
                        if (y < wallTop * 6 / 10 && Mathf.Abs(x - w / 2) < 4) c = dark;
                    }
                    else if (round)
                    {
                        float nx = (x + 0.5f) / w * 2 - 1, ny = (y + 0.5f) / h * 2 - 1;
                        float d = nx * nx + ny * ny;
                        if (key == "village.tree" && y < h / 4) c = Mathf.Abs(x - w / 2) < 3 ? new Color(0.4f, 0.28f, 0.18f) : Color.clear;
                        else if (d <= 0.7f) c = body;
                        else if (d <= 1f) c = dark;
                    }
                    else c = (y == 0 || x == 0 || x == w - 1) ? dark : body;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), tiled ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f),
                Units.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = "placeholder:" + key;
            return s;
        }
    }
}
