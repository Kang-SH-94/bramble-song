// 역할: 옷장에서 고른 색으로 다시 칠한 목동 그림을 만들어 두고, 그림 창구(SpriteRegistry)에 "player…" 그림 대신 내준다.
// 붙이는 곳: 없음 (정적 도구). PixelArtRegistryHook이 그림 창구 앞에 꽂고, 옷장 창이 미리 입혀 보기(Preview)를 부른다.
// 왜: 목동 그림은 모든 화면(마을·서식지·결과 창)이 키로 찾아 쓴다. 키 창구 한곳에서 바꿔 주면 화면마다 따로 고칠 것이 없다.
// 성능: 옷을 바꿀 때 한 번만 칠한다(장 수 26장, 32~48칸). 모든 장을 텍스처 한 장에 모아 그리기 호출이 늘지 않게 한다.
//       기본 옷이면 아무것도 만들지 않고 원래 그림(아틀라스)을 그대로 쓴다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public static class OutfitSprites
    {
        // 칠한 묶음 하나(색 조합 하나). 입은 옷과 옷장 미리 보기, 두 개까지만 들고 있는다.
        private sealed class Set
        {
            public int Combo = -1;
            public Texture2D Texture;
            public readonly Dictionary<string, Sprite> ByKey = new Dictionary<string, Sprite>();
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Set worn;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Set preview;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static List<PixelSprite> source;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static PixelPalette palette;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool sourceFailed;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<char, string> map = new Dictionary<char, string>();

        /// <summary>옷 색이 바뀌었다. 그림을 미리 받아 두는 화면(마을 목동)이 다시 받는다. 받는 쪽: VillageScreen.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play의 그림은 가리키는 것만 비운다(쓰는 곳이 없어 다음 씬 읽기·자원 정리 때 Unity가 치운다). 이 시점에 Destroy를 부르면 이미 지워진 객체를 건드릴 수 있다.
            worn = null;
            preview = null;
            source = null;
            palette = null;
            sourceFailed = false;
            map.Clear();
            Changed = null;
        }

        public static int Combo(int hat, int scarf, int shirt) { return hat * 100 + scarf * 10 + shirt; }

        /// <summary>그림 창구가 부른다. 목동 그림이고 기본 옷이 아니면 칠한 그림, 아니면 null(원래 그림을 쓴다).</summary>
        public static Sprite Find(string key)
        {
            if (!OutfitPixels.IsPlayerKey(key)) return null;
            var root = GameRoot.Instance;
            var save = root != null ? root.Save : null;
            if (save == null || WardrobeRules.IsDefault(save)) return null;
            int combo = Combo(WardrobeRules.Worn(save, OutfitPart.Hat), WardrobeRules.Worn(save, OutfitPart.Scarf), WardrobeRules.Worn(save, OutfitPart.Shirt));
            if (worn == null || worn.Combo != combo)
            {
                // 옷장에서 미리 본 조합을 그대로 샀으면 새로 칠하지 않고 넘겨받는다
                if (preview != null && preview.Combo == combo) { Release(worn); worn = preview; preview = null; }
                else { var s = Build(combo); if (s == null) return null; Release(worn); worn = s; }
            }
            Sprite sp;
            return worn.ByKey.TryGetValue(key, out sp) ? sp : null;
        }

        /// <summary>옷장 미리 보기: 안 가진 색도 입혀 본 그림. 기본 옷이면 원래 그림. 못 만들면 null.</summary>
        public static Sprite Preview(string key, int hat, int scarf, int shirt)
        {
            int combo = Combo(hat, scarf, shirt);
            if (combo == 0) return PixelArtLibrary.Find(key);
            if (worn != null && worn.Combo == combo) { Sprite w; return worn.ByKey.TryGetValue(key, out w) ? w : null; }
            if (preview == null || preview.Combo != combo)
            {
                var s = Build(combo);
                if (s == null) return null;
                Release(preview);
                preview = s;
            }
            Sprite sp;
            return preview.ByKey.TryGetValue(key, out sp) ? sp : null;
        }

        /// <summary>팔레트 색(옷장 색 칸 견본). 원본을 못 읽으면 false.</summary>
        public static bool PaletteColor(string name, out Color32 color)
        {
            color = default(Color32);
            uint p;
            if (!LoadSource() || !palette.Colors.TryGetValue(name, out p)) return false;
            color = new Color32((byte)(p >> 24), (byte)(p >> 16), (byte)(p >> 8), (byte)p);
            return true;
        }

        /// <summary>옷장이 옷을 바꾼 뒤 부른다(미리 보기 정리 + 화면에 알림).</summary>
        public static void NotifyChanged()
        {
            if (Changed != null) Changed();
        }

        /// <summary>옷장 창을 닫을 때 미리 보기 그림을 버린다(메모리).</summary>
        public static void DropPreview()
        {
            Release(preview);
            preview = null;
        }

        private static Set Build(int combo)
        {
            if (!LoadSource()) return null;
            WardrobeRules.ColorMap(combo / 100, combo / 10 % 10, combo % 10, map);
            var set = new Set { Combo = combo };
            // 장들을 한 줄씩 쌓아 텍스처 한 장에 모은다(가로 512칸, 장 사이 1칸 띄움 — 점 필터라 번지지 않지만 안전하게).
            const int AtlasW = 512;
            int x = 0, y = 0, rowH = 0;
            var places = new List<RectInt>();
            foreach (var s in source)
                foreach (var f in s.Frames)
                {
                    if (x + s.Width > AtlasW) { x = 0; y += rowH + 1; rowH = 0; }
                    places.Add(new RectInt(x, y, s.Width, s.Height));
                    x += s.Width + 1;
                    rowH = Mathf.Max(rowH, s.Height);
                }
            int h = Mathf.NextPowerOfTwo(y + rowH);
            var tex = new Texture2D(AtlasW, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, // 픽셀 그림이 번지지 않게
                wrapMode = TextureWrapMode.Clamp,
                name = "OutfitSprites",
            };
            var cols = new Color32[AtlasW * h];
            int i = 0;
            foreach (var s in source)
                foreach (var f in s.Frames)
                {
                    var r = places[i++];
                    var px = OutfitPixels.Recolor(s, f, map, palette);
                    for (int py = 0; py < s.Height; py++)
                        for (int pxX = 0; pxX < s.Width; pxX++)
                        {
                            uint p = px[py * s.Width + pxX];
                            cols[(r.y + py) * AtlasW + r.x + pxX] = new Color32((byte)(p >> 24), (byte)(p >> 16), (byte)(p >> 8), (byte)p);
                        }
                }
            tex.SetPixels32(cols);
            tex.Apply(false, true); // 다 쓴 뒤 CPU 쪽 사본은 버려 메모리를 아낀다
            set.Texture = tex;
            i = 0;
            foreach (var s in source)
            {
                var pivot = new Vector2(s.PivotX / (float)s.Width, s.PivotY / (float)s.Height);
                foreach (var f in s.Frames)
                {
                    var r = places[i++];
                    var sp = Sprite.Create(tex, new Rect(r.x, r.y, r.width, r.height), pivot, s.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sp.name = f.Key;
                    set.ByKey[f.Key] = sp;
                }
            }
            return set;
        }

        private static bool LoadSource()
        {
            if (source != null) return true;
            if (sourceFailed) return false;
            string pal, src;
            bool ok = PixelArtLibrary.OutfitSourceText(out pal, out src);
#if UNITY_EDITOR
            // 에디터: 그림 표가 아직 옛것(원본 글 칸이 비어 있음)이면 원본 파일을 바로 읽는다.
            if (!ok)
            {
                string root = PixelArtSources.FindSourceRoot(System.IO.Directory.GetCurrentDirectory());
                if (root != null)
                {
                    pal = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "palette.txt"));
                    src = System.IO.File.ReadAllText(System.IO.Path.Combine(root, OutfitPixels.SourceFile));
                    ok = true;
                }
            }
#endif
            if (!ok) { sourceFailed = true; Debug.LogWarning("[Art] 옷장 색을 칠할 목동 원본이 그림 표에 없어요. 메뉴 Bramble Song → 그림 만들기를 한 번 눌러 주세요."); return false; }
            try
            {
                palette = PixelPalette.Parse(pal);
                source = PixelSheetParser.Parse(src, palette, OutfitPixels.SourceFile);
                return true;
            }
            catch (System.Exception e)
            {
                sourceFailed = true;
                Debug.LogError("[Art] 목동 그림 원본을 읽지 못했어요: " + e.Message);
                return false;
            }
        }

        private static void Release(Set s)
        {
            if (s == null) return;
            foreach (var sp in s.ByKey.Values) if (sp != null) Object.Destroy(sp);
            if (s.Texture != null) Object.Destroy(s.Texture);
        }
    }
}
