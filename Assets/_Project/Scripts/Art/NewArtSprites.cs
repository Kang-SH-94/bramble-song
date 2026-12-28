// 역할: 새 화풍 그림 묶음(Resources/NewArt/glade_atlas.bytes)을 한 번 읽어 그림 키마다 Sprite를 만들어 준다.
//   땅 질감 3장(잔디·흙길·숲 그늘)도 여기서 읽는다(HabitatTerrain·HabitatWorld가 쓴다).
// 붙이는 곳: 없음 (정적 도구). PixelArtRegistryHook이 그림 표보다 먼저 묻는다.
// 성능: 처음 물을 때 아틀라스 한 장(512×1024: 빈터·샘가·늪·동굴 물건과 뒤지기 자리, 목동·라비)만 풀고, 그 뒤로는 사전에서 찾기만 한다(매 프레임 새 메모리 없음, 작업 규칙 1번).
//   물건·목동이 한 장에 있어 그리기 호출이 적다.
// 왜 .bytes: 그림 자산(PNG)으로 두면 Unity가 .meta를 다시 써서 변경 목록에 뜬다(PortraitPngLoader와 같은 이유, 작업 규칙 4번).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class NewArtSprites
    {
        private const string AtlasPath = "NewArt/glade_atlas";
        // 마을 이웃은 따로 한 장(256×256)에 묶는다: 마을에서만 나오고, 서식지 그림을 다시 만들 때 서로 덮어쓰지 않는다.
        private const string NeighborAtlasPath = "NewArt/neighbor_atlas";
        // 나래(별보다 크게 퀘스트)는 서식지와 마을에 모두 나오고 도구가 따로 만들어 작은 한 장(256×64)으로 둔다.
        private const string NaraeAtlasPath = "NewArt/narae_atlas";
        // 마을 집·나무·울타리(1024×512). 마을에서만 함께 나와 한 장으로 그린다.
        private const string VillageAtlasPath = "NewArt/village_atlas";
        // 목장 마당 작업대(256×256). 그림 도구가 따로라 마을 묶음을 다시 구울 때 서로 덮어쓰지 않는다.
        private const string RanchYardAtlasPath = "NewArt/ranch_yard_atlas";
        // 서식지 마중 자리: 돗자리와 차림.
        private const string WelcomeAtlasPath = "NewArt/welcome_spot";
        private const string OutingAtlasPath = "NewArt/outing_kit";
        private const string IsletAtlasPath = "NewArt/islet_atlas"; // 늪 작은 섬과 판자 다리
        // "별빛 무대" 의상을 입은 목동 낱장(남녀 걷기, 왼쪽 보기 빛, 발밑 그림자).
        private const string StarAtlasPath = "NewArt/outfit_star_atlas";
        private const string VelvetAtlasPath = "NewArt/outfit_velvet_atlas"; // "벨벳 밤무대"

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, Sprite> sprites;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static System.Func<string, bool> hasKey;
        // 물어본 키 → 답(없으면 null). 라비 키 바꾸기는 문자열을 합치므로 한 번만 하고 다음부터는 여기서 찾는다(작업 규칙 1번).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, Sprite> resolved = new Dictionary<string, Sprite>();

        // 의상 번호마다: 평상복 낱장 → 그 의상의 낱장(처음 입거나 볼 때 만든다)
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<Sprite, Sprite>[] outfitSprites = new Dictionary<Sprite, Sprite>[OutfitSetRules.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play의 텍스처·Sprite는 Play가 끝나며 이미 지워졌다: 표만 비운다.
            sprites = null;
            textures.Clear();
            hasKey = null;
            resolved.Clear();
            System.Array.Clear(outfitSprites, 0, outfitSprites.Length);
        }

        /// <summary>새 그림이 있으면 그 Sprite, 아니면 null(옛 그림 표를 본다).</summary>
        public static Sprite Find(string key)
        {
            if (key == null) return null;
            var s = Plain(key);
            return s != null && IsShepherd(key) ? Dressed(s) : s;
        }

        /// <summary>
        /// 옷장: 지금 입은 옷과 상관없이 그 의상(평상복이면 그 색 조합)을 입은 목동 낱장. 새 화풍 그림이 없으면 null.
        /// </summary>
        public static Sprite ShepherdIn(string key, OutfitSet set, int combo)
        {
            var s = Plain(key);
            if (s == null) return null;
            return set != OutfitSet.None ? InOutfit(s, set) : Art.OutfitTintSprites.Try(s, combo);
        }

        // 옷을 입히기 전 그림
        private static Sprite Plain(string key)
        {
            Sprite s;
            if (resolved.TryGetValue(key, out s)) return s;
            if (sprites == null) Build();
            if (hasKey == null) hasKey = k => sprites.ContainsKey(k);
            var k2 = NewArtRules.AtlasKey(key, hasKey);
            if (k2 == null || !sprites.TryGetValue(k2, out s)) s = null;
            resolved[key] = s; // 옷장 색을 입히기 전 그림을 적어 둔다: 옷은 도중에 바뀐다
            return s;
        }

        /// <summary>목동 낱장(그림자·작은 창·뼈대를 끈 걷기)을 입은 옷으로: 의상 세트면 그 옷의 같은 장, 아니면 옷장 색을 칠한 장.</summary>
        private static Sprite Dressed(Sprite plain)
        {
            var set = Art.OutfitTintSprites.WornSet;
            return set != OutfitSet.None ? InOutfit(plain, set) : Art.OutfitTintSprites.Worn(plain);
        }

        private static Sprite InOutfit(Sprite plain, OutfitSet set)
        {
            Sprite s;
            var made = outfitSprites[(int)set];
            if (made != null && made.TryGetValue(plain, out s)) return s;
            // 의상 묶음은 처음 입거나 옷장에서 볼 때만 푼다(안 산 사람은 메모리를 쓰지 않는다)
            if (made == null)
            {
                outfitSprites[(int)set] = made = new Dictionary<Sprite, Sprite>();
                if (set == OutfitSet.StarStage) AddAtlas(StarAtlasPath, OutfitStarAtlasTable.Entries);
                else if (set == OutfitSet.VelvetNight) AddAtlas(VelvetAtlasPath, OutfitVelvetAtlasTable.Entries);
            }
            if (!sprites.TryGetValue(NewArtRules.OutfitPrefix(set) + plain.name, out s)) s = plain;
            made[plain] = s; // 이름 합치기는 그림마다 한 번만(작업 규칙 1번)
            return s;
        }

        private static bool IsShepherd(string key) { return key.StartsWith("player", System.StringComparison.Ordinal); }

        /// <summary>옷장 색을 입히기 전 목동 낱장 전부(남녀 앞·옆·뒤, 왼쪽 보기 빛 포함). OutfitTintSprites가 옷을 바꿀 때만 부른다.</summary>
        public static List<Sprite> PlainShepherds()
        {
            if (sprites == null) Build();
            var list = new List<Sprite>();
            foreach (var p in sprites) if (IsShepherd(p.Key)) list.Add(p.Value);
            return list;
        }

        /// <summary>목동 낱장이 든 묶음을 픽셀을 읽을 수 있게 새로 푼다. 부른 쪽이 지운다. AddAtlas와 같은 판을 골라야 자리가 맞는다.</summary>
        public static Texture2D LoadShepherdAtlas()
        {
            var tex = NewArtRules.HiResEnabled ? LoadTexture(AtlasPath + NewArtRules.HiResSuffix, true) : null;
            return tex != null ? tex : LoadTexture(AtlasPath, true);
        }

        /// <summary>그림 한 장을 픽셀을 읽을 수 있게 푼다(옷 색 칠하기). 부른 쪽이 지운다.</summary>
        public static Texture2D LoadReadable(string path) { return LoadTexture(path, true); }

        /// <summary>땅 질감(이음새 없는 128px): "glade_grass" · "glade_dirt" · "glade_shade". 픽셀을 읽어야 해서 CPU 사본을 남긴다.</summary>
        public static Texture2D Texture(string name)
        {
            Texture2D t;
            if (textures.TryGetValue(name, out t)) return t;
            t = LoadTexture("NewArt/" + name, true);
            if (t != null) t.wrapMode = TextureWrapMode.Repeat;
            textures[name] = t;
            return t;
        }

        /// <summary>땅 질감을 바닥 한 장(반복 그리기)용 Sprite로. 피벗은 가운데(옛 바닥 그림과 같다).</summary>
        public static Sprite TextureSprite(string name)
        {
            if (sprites == null) Build();
            Sprite s;
            if (sprites.TryGetValue(name, out s)) return s;
            var t = Texture(name);
            s = t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), Units.ArtPixelsPerUnit, 0, SpriteMeshType.FullRect); // 땅 질감은 1칸 32px로 그렸다
            if (s != null) s.name = name;
            sprites[name] = s; // 없으면 null로 남겨 다시 찾지 않는다
            return s;
        }

        private static void Build()
        {
            sprites = new Dictionary<string, Sprite>();
            AddAtlas(AtlasPath, NewArtAtlasTable.Entries);
            if (NewArtRules.NeighborsEnabled) AddAtlas(NeighborAtlasPath, NeighborAtlasTable.Entries);
            if (NewArtRules.NeighborsEnabled) AddAtlas(NaraeAtlasPath, NaraeAtlasTable.Entries);
            if (NewArtRules.VillageEnabled) AddAtlas(VillageAtlasPath, VillageAtlasTable.Entries);
            if (NewArtRules.VillageEnabled && RanchYardRules.Enabled) AddAtlas(RanchYardAtlasPath, RanchYardAtlasTable.Entries);
            if (WelcomeRules.Enabled) AddAtlas(WelcomeAtlasPath, WelcomeAtlasTable.Entries);
            if (OutingRules.Enabled) AddAtlas(OutingAtlasPath, OutingAtlasTable.Entries);
            if (OutingRules.Enabled) AddAtlas(IsletAtlasPath, IsletAtlasTable.Entries);
            if (NewArtRules.LabiRigEnabled && NewArtRules.LabiEnabled) AddRigStills();
        }

        private static readonly string[] StillNames = { ".idle.0", ".idle_down.0", ".idle_up.0" }; // LabiRigEntry.Shapes 순서(옆·앞·뒤)

        /// <summary>
        /// 묶음에 서 있는 그림이 없는 라비(토끼·멧돼지)는 뼈대 그림판에서 잘라 쓴다: 도감·목장 창의 작은 그림이 옛 픽셀 그림으로 남지 않고, 그림자·머리 높이도 몸과 맞는다.
        /// </summary>
        private static void AddRigStills()
        {
            foreach (var e in LabiRigTable.Entries)
            {
                string name = NewArtRules.MonsterPrefix + e.Species;
                if (sprites.ContainsKey(name + StillNames[0])) continue;
                var tex = LabiRigTexture();
                if (tex == null) return;
                for (int v = 0; v < e.Shapes.Length; v++)
                {
                    var s = e.Shapes[v];
                    var foot = new Vector2((s.Foot.X - s.X) / s.W, 1f - (s.Foot.Y - s.Y) / s.H);
                    AddStill(tex, name + StillNames[v], s.AtlasX, s.AtlasY, s, foot);
                    AddStill(tex, name + StillNames[v] + NewArtRules.LeftLightSuffix, s.LeftX, s.LeftY, s, foot);
                }
            }
        }

        private static void AddStill(Texture2D tex, string key, int x, int y, LabiShape s, Vector2 foot)
        {
            var sprite = Sprite.Create(tex, new Rect(x, LabiRigTable.AtlasHeight - y - s.AtlasH, s.AtlasW, s.AtlasH), foot,
                Units.HiResArtPixelsPerUnit * LabiRigTable.Dense, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            sprites[key] = sprite;
        }

        /// <summary>라비 뼈대 그림판 한 장. 모든 라비가 같이 쓰므로 여기서 들고 있고, 부른 쪽은 지우지 않는다. 없으면 null.</summary>
        public static Texture2D LabiRigTexture()
        {
            const string path = "NewArt/labi_rig";
            Texture2D t;
            if (textures.TryGetValue(path, out t)) return t;
            t = LoadRigTexture(path);
            textures[path] = t;
            return t;
        }

        private static void AddAtlas(string path, NewArtAtlasTable.Entry[] entries)
        {
            // 두 배 촘촘 그림판이면 두 배 묶음(<이름>_2x: 같은 칸 배치를 모든 좌표 두 배로 그린 것)을 먼저 쓴다. 없으면 1배 묶음.
            Texture2D tex = NewArtRules.HiResEnabled ? LoadTexture(path + NewArtRules.HiResSuffix, false) : null;
            int k = tex != null ? 2 : 1;
            if (tex == null) tex = LoadTexture(path, false);
            if (tex == null) return; // 그림 묶음이 없으면 모두 옛 그림
            float ppu = Units.ArtPixelsPerUnit * k; // 1배 묶음은 1칸 32px, 두 배 묶음은 64px로 그렸다(세계 속 크기는 같다)
            foreach (var e in entries)
            {
                // 피벗은 발밑 가운데(옛 그림과 같다). 땅 무늬(ground.alt)만 칸 가운데.
                var pivot = e.Key.Contains(".ground.") || e.Key == "village.ground" ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
                var s = Sprite.Create(tex, new Rect(e.X * k, e.Y * k, e.W * k, e.H * k), pivot, ppu, 0, SpriteMeshType.FullRect);
                s.name = e.Key;
                sprites[e.Key] = s;
            }
        }

        /// <summary>
        /// 뼈대용 부위 그림판(목동). 관절마다 돌리고 휘므로 점 필터로 찍으면 가장자리가 계단처럼 떨린다 → 부드럽게 섞는 필터를 쓴다.
        /// 부른 쪽이 주인이다: 다 쓰면 지운다(ShepherdRig.Clear).
        /// </summary>
        public static Texture2D LoadRigTexture(string path)
        {
            var tex = LoadTexture(path, false);
            if (tex != null) tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        private static Texture2D LoadTexture(string path, bool readable)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(asset.bytes, !readable);
            Resources.UnloadAsset(asset);
            if (!ok)
            {
                Object.Destroy(tex);
                return null;
            }
            tex.name = path;
            // 세계 그림판 1:1 크기로 줄여 둔 그림이라 점 필터로 그대로 찍는다(번지지 않게).
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}
