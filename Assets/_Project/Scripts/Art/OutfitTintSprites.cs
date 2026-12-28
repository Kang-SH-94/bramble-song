// 역할: 옷장에서 고른 색을 새 화풍 목동에 입힌다 — 그림 창구가 주는 낱장(그림자·작은 창), 뼈대 그림판(걷는 목동), 옷장 큰 모습.
// 붙이는 곳: 없음 (정적 도구). NewArtSprites.Find와 ShepherdRig가 입은 옷을, 옷장 창이 큰 모습(Portrait)을 받아 간다.
// 왜: 새 목동을 넣은 뒤로 그림 창구가 새 그림을 먼저 줘서, 옷장에서 산 색이 게임에 보이지 않았다.
// 성능: 옷을 바꾼 뒤 처음 물을 때 한 번만 칠한다. 기본 옷이면 아무것도 만들지 않고 원래 그림을 쓴다. 매 프레임 새 메모리는 없다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public static class OutfitTintSprites
    {
        private const string PortraitStarMale = "NewArt/wardrobe_star_m", PortraitStarFemale = "NewArt/wardrobe_star_f";
        private const string PortraitVelvetMale = "NewArt/wardrobe_velvet_m", PortraitVelvetFemale = "NewArt/wardrobe_velvet_f";
        private const string PortraitMale = "NewArt/wardrobe_m", PortraitFemale = "NewArt/wardrobe_f";
        /// <summary>옷장 큰 모습 한 장에 나란히 든 칸 수(눈 뜬 모습, 감은 모습).</summary>
        public const int PortraitFrames = 2;
        // 남자 큰 모습에서 배낭 위 담요가 있는 자리(칸 안 비율: 왼쪽 끝, 위에서부터 아래 끝)
        private const float BlanketLeft = 0.62f, BlanketBottom = 0.48f;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int wornCombo;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D wornSheet;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<Sprite, Sprite> wornSprites = new Dictionary<Sprite, Sprite>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D portrait;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int portraitStamp = -1;
        // 옷장에서 입어 보는 색 조합(게임 속 모습). 창을 닫으면 버린다
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int tryCombo;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D trySheet;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<Sprite, Sprite> trySprites = new Dictionary<Sprite, Sprite>();
        private static readonly byte[][] targets = new byte[WardrobeRules.PartCount][]; // 칠하기 직전에 늘 다시 채운다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play의 그림은 이미 지워졌거나 자원 정리 때 치워진다: 가리키는 것만 비운다.
            wornCombo = 0;
            wornSheet = null;
            wornSprites.Clear();
            tryCombo = 0;
            trySheet = null;
            trySprites.Clear();
            portrait = null;
            portraitStamp = -1;
        }

        /// <summary>지금 저장이 입은 의상 세트. 새 화풍 목동에만 그림이 있다.</summary>
        public static OutfitSet WornSet
        {
            get
            {
                if (!NewArtRules.ShepherdEnabled) return OutfitSet.None;
                var root = GameRoot.Instance;
                return OutfitSetRules.Worn(root != null ? root.Save : null);
            }
        }

        /// <summary>지금 저장이 입은 옷 조합(0 = 기본 옷, 의상 세트를 입은 동안도 0). 뼈대가 옷이 바뀌었는지 볼 때도 쓴다.</summary>
        public static int WornCombo
        {
            get
            {
                if (!OutfitTint.Enabled) return 0;
                var root = GameRoot.Instance;
                var save = root != null ? root.Save : null;
                if (save == null || WardrobeRules.IsDefault(save) || WornSet != OutfitSet.None) return 0;
                return OutfitSprites.Combo(WardrobeRules.Worn(save, OutfitPart.Hat), WardrobeRules.Worn(save, OutfitPart.Scarf), WardrobeRules.Worn(save, OutfitPart.Shirt));
            }
        }

        /// <summary>목동 낱장을 입은 옷 색으로. 기본 옷이거나 못 만들면 받은 그림 그대로.</summary>
        public static Sprite Worn(Sprite plain)
        {
            int combo = WornCombo;
            if (combo != wornCombo) { DropWorn(); wornCombo = combo; }
            if (combo == 0) return plain;
            Sprite s;
            if (wornSprites.TryGetValue(plain, out s)) return s;
            if (wornSprites.Count == 0) wornSheet = BuildSheet(combo, wornSprites);
            // 묶음에 없던 그림은 원래 그림으로 적어 두어 다시 칠하려 들지 않는다
            if (!wornSprites.TryGetValue(plain, out s)) wornSprites[plain] = s = plain;
            return s;
        }

        /// <summary>옷장: 그 색 조합을 입어 본 낱장. 조합이 바뀔 때만 다시 칠한다. 못 만들면 받은 그림 그대로.</summary>
        public static Sprite Try(Sprite plain, int combo)
        {
            if (combo == 0 || !OutfitTint.Enabled) return plain;
            if (combo == WornCombo) return Worn(plain);
            if (combo != tryCombo) { DropTry(); tryCombo = combo; }
            Sprite s;
            if (trySprites.TryGetValue(plain, out s)) return s;
            if (trySprites.Count == 0) trySheet = BuildSheet(combo, trySprites);
            if (!trySprites.TryGetValue(plain, out s)) trySprites[plain] = s = plain;
            return s;
        }

        /// <summary>옷장 창을 닫을 때 입어 본 그림을 버린다(메모리).</summary>
        public static void DropTry()
        {
            foreach (var p in trySprites) if (p.Value != null && p.Value != p.Key) Object.Destroy(p.Value);
            trySprites.Clear();
            if (trySheet != null) Object.Destroy(trySheet);
            trySheet = null;
            tryCombo = 0;
        }

        // 목동 낱장만 작은 판 한 장에 모아 칠한다: 큰 묶음(서식지 물건까지 든 판)을 통째로 하나 더 들고 있지 않게.
        private static Texture2D BuildSheet(int combo, Dictionary<Sprite, Sprite> into)
        {
            var plains = NewArtSprites.PlainShepherds();
            if (plains.Count == 0 || !FillTargets(combo)) return null;
            var atlas = NewArtSprites.LoadShepherdAtlas(); // 읽을 수 있는 사본. 칠하고 바로 버린다
            if (atlas == null) return null;
            var from = atlas.GetPixels32();
            int fromW = atlas.width;
            Object.Destroy(atlas);

            const int SheetW = 1024;
            var places = new RectInt[plains.Count];
            int x = 0, y = 0, rowH = 0;
            for (int i = 0; i < plains.Count; i++)
            {
                var r = plains[i].rect;
                int w = (int)r.width, h = (int)r.height;
                if (x + w > SheetW) { x = 0; y += rowH + 1; rowH = 0; }
                places[i] = new RectInt(x, y, w, h);
                x += w + 1;
                rowH = Mathf.Max(rowH, h);
            }
            int sheetH = Mathf.NextPowerOfTwo(y + rowH);
            var to = new Color32[SheetW * sheetH];
            for (int i = 0; i < plains.Count; i++)
            {
                var p = places[i];
                int fx = (int)plains[i].rect.x, fy = (int)plains[i].rect.y;
                for (int row = 0; row < p.height; row++)
                {
                    var area = OutfitTint.AreaOfRow(1f - (row + 0.5f) / p.height); // 텍스처는 아래 줄부터다
                    for (int col = 0; col < p.width; col++)
                        to[(p.y + row) * SheetW + p.x + col] = Tint(from[(fy + row) * fromW + fx + col], area);
                }
            }
            var sheet = NewTexture(SheetW, sheetH, to, FilterMode.Point);
            for (int i = 0; i < plains.Count; i++)
            {
                var p = plains[i];
                var r = new Rect(places[i].x, places[i].y, places[i].width, places[i].height);
                var s = Sprite.Create(sheet, r, new Vector2(p.pivot.x / p.rect.width, p.pivot.y / p.rect.height), p.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                s.name = p.name; // 발밑 그림자·왼쪽 보기 그림을 이름으로 찾는다(GroundBlend)
                into[p] = s;
            }
            return sheet;
        }

        /// <summary>뼈대 그림판을 입은 옷 색으로 읽는다. 부른 쪽(ShepherdRig)이 주인이라 다 쓰면 지운다.</summary>
        public static Texture2D LoadRig(string path, bool female, int combo)
        {
            if (combo == 0 || !FillTargets(combo)) return NewArtSprites.LoadRigTexture(path);
            var tex = NewArtSprites.LoadReadable(path);
            if (tex == null) return null;
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            foreach (var p in female ? ShepherdRigTable.Female : ShepherdRigTable.Male)
            {
                var area = OutfitTint.AreaOfPart(p.Name);
                if (area == OutfitArea.None) continue;
                int pw = Mathf.CeilToInt(p.W * ShepherdRigTable.Scale), ph = Mathf.CeilToInt(p.H * ShepherdRigTable.Scale);
                if (area == OutfitArea.Head) ph = Mathf.Min(ph, OutfitTint.RigHatRows);
                TintBox(px, w, h, p.U, p.V, pw, ph, area);
                TintBox(px, w, h, p.LeftU, p.LeftV, pw, ph, area);
            }
            return NewTexture(w, h, px, FilterMode.Bilinear);
        }

        private static void TintBox(Color32[] px, int w, int h, int x, int fromTop, int bw, int bh, OutfitArea area)
        {
            for (int row = fromTop; row < fromTop + bh && row < h; row++)
                for (int col = x; col < x + bw && col < w; col++)
                {
                    int i = (h - 1 - row) * w + col;
                    px[i] = Tint(px[i], area);
                }
        }

        /// <summary>
        /// 옷장 큰 모습(가로로 PortraitFrames칸). 안 가진 색도 입혀 볼 수 있게 색을 따로 받는다. 색이 바뀔 때만 다시 칠한다. 못 만들면 null.
        /// </summary>
        public static Texture2D Portrait(bool female, int hat, int scarf, int shirt, OutfitSet set)
        {
            if (!OutfitTint.Enabled || !NewArtRules.ShepherdEnabled) return null;
            int combo = set == OutfitSet.None ? OutfitSprites.Combo(hat, scarf, shirt) : 0;
            int stamp = (combo * OutfitSetRules.Count + (int)set) * 2 + (female ? 1 : 0);
            if (stamp == portraitStamp) return portrait;
            DropPortrait();
            portraitStamp = stamp; // 못 만들어도 매 프레임 다시 하지 않는다
            var tex = NewArtSprites.LoadReadable(PortraitPath(set, female));
            if (tex == null) return null;
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            if (combo != 0 && FillTargets(combo))
                for (int row = 0; row < h; row++)
                {
                    var area = OutfitTint.AreaOfRow(1f - (row + 0.5f) / h);
                    if (area == OutfitArea.None) continue;
                    // 남자 목동은 오른쪽 어깨 뒤로 담요가 올라온다: 담요 테가 웃옷 색으로 물들지 않게 그 자리는 건너뛴다
                    bool blanketRow = !female && 1f - (row + 0.5f) / h < BlanketBottom;
                    int cell = w / PortraitFrames;
                    for (int col = 0; col < w; col++)
                    {
                        if (blanketRow && area == OutfitArea.Body && col % cell > cell * BlanketLeft) continue;
                        px[row * w + col] = Tint(px[row * w + col], area);
                    }
                }
            portrait = NewTexture(w, h, px, FilterMode.Bilinear);
            return portrait;
        }

        private static string PortraitPath(OutfitSet set, bool female)
        {
            if (set == OutfitSet.StarStage) return female ? PortraitStarFemale : PortraitStarMale;
            if (set == OutfitSet.VelvetNight) return female ? PortraitVelvetFemale : PortraitVelvetMale;
            return female ? PortraitFemale : PortraitMale;
        }

        /// <summary>옷장 창을 닫을 때 큰 모습을 버린다(메모리).</summary>
        public static void DropPortrait()
        {
            if (portrait != null) Object.Destroy(portrait);
            portrait = null;
            portraitStamp = -1;
        }

        /// <summary>옷장 색 칸 견본: 새 목동에 실제로 입혀지는 색. 팔레트를 못 읽으면 false.</summary>
        public static bool TargetColor(int part, int color, out Color32 result)
        {
            if (color == 0)
            {
                var b = OutfitTint.Base[part];
                result = new Color32(b[0], b[1], b[2], 255);
                return true;
            }
            return OutfitSprites.PaletteColor(WardrobeRules.Ramps[part][color][OutfitTint.RampStep], out result);
        }

        // 기본 색 부위는 null로 두어 건드리지 않는다.
        private static bool FillTargets(int combo)
        {
            for (int p = 0; p < targets.Length; p++)
            {
                int color = p == 0 ? combo / 100 : p == 1 ? combo / 10 % 10 : combo % 10;
                targets[p] = null;
                if (color == 0) continue;
                Color32 c;
                if (!TargetColor(p, color, out c)) return false;
                targets[p] = new[] { c.r, c.g, c.b };
            }
            return true;
        }

        private static Color32 Tint(Color32 c, OutfitArea area)
        {
            if (c.a == 0 || area == OutfitArea.None) return c;
            int part = OutfitTint.PartOf(c.r, c.g, c.b, area);
            if (part >= 0 && targets[part] != null) OutfitTint.Paint(part, targets[part], ref c.r, ref c.g, ref c.b);
            return c;
        }

        private static Texture2D NewTexture(int w, int h, Color32[] px, FilterMode filter)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, name = "OutfitTint" };
            tex.SetPixels32(px);
            tex.Apply(false, true); // CPU 쪽 사본은 버려 메모리를 아낀다
            return tex;
        }

        private static void DropWorn()
        {
            foreach (var p in wornSprites) if (p.Value != null && p.Value != p.Key) Object.Destroy(p.Value);
            wornSprites.Clear();
            if (wornSheet != null) Object.Destroy(wornSheet);
            wornSheet = null;
        }
    }
}
