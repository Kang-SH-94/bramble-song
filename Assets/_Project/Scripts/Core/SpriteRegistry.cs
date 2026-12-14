// 역할: 그림 키("monster.mouse.idle.0" 등)로 Sprite를 받는 한곳.
// 붙이는 곳: 없음 (정적 도구). 그림 스레드가 Provider를 꽂고, 없거나 null이면 단색 임시 그림을 준다.
// 키 약속: monster.<id>[.variant].idle.0~1 / .walk.0~3, player.idle.0~1 / player.walk.0~3,
//         habitat.<glade|spring|swamp|cave>.ground / bush / bush.rustle.0~1 / tree / rock / reed / exit, shadow.s / m / l.
using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class SpriteRegistry
    {
        /// <summary>그림 스레드가 꽂는다. 모르는 키는 null을 돌려준다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Func<string, Sprite> Provider;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, Sprite> placeholders = new Dictionary<string, Sprite>();

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            placeholders.Clear();
            // Provider는 PixelArtRegistryHook이 BeforeSceneLoad에서 다시 꽂는다.
        }

        public static Sprite Get(string key)
        {
            if (Provider != null)
            {
                var s = Provider(key);
                if (s != null) return s;
            }
            return Placeholder(key);
        }

        /// <summary>그 애니메이션의 첫 프레임 그림이 실제로 있는지(임시 그림 말고). 새 동작 그림이 아직 없을 때 건너뛰는 데 쓴다.</summary>
        public static bool HasFrame(string baseKey, string anim)
        {
            return Provider != null && Provider(baseKey + "." + anim + ".0") != null;
        }

        /// <summary>애니메이션 프레임. 그 프레임이 없으면 0번, 그것도 없으면 키 그대로.</summary>
        public static Sprite Frame(string baseKey, string anim, int frame)
        {
            if (Provider != null)
            {
                var s = Provider(baseKey + "." + anim + "." + frame) ?? Provider(baseKey + "." + anim + ".0") ?? Provider(baseKey);
                if (s != null) return s;
            }
            return Placeholder(baseKey);
        }

        /// <summary>임시 그림: 키마다 정해진 색의 둥근 덩어리(피벗 발밑). 진짜 그림이 들어오면 안 쓰인다.</summary>
        private static Sprite Placeholder(string key)
        {
            Sprite cached;
            if (placeholders.TryGetValue(key, out cached)) return cached;
            int w = 14, h = 12;
            if (key.Contains("tree")) { w = 28; h = 36; }
            else if (key.Contains("bush")) { w = 20; h = 14; }
            else if (key.Contains("rock")) { w = 18; h = 12; }
            else if (key.StartsWith("player")) { w = 12; h = 20; }
            else if (key.Contains("boar") || key.Contains("bear") || key.Contains("wolf")) { w = 20; h = 16; }
            else if (key.Contains("ground")) { w = 16; h = 16; }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var color = ColorFor(key);
            var dark = color * 0.6f;
            dark.a = 1;
            var px = new Color[w * h];
            bool square = key.Contains("ground");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2 - 1, ny = (y + 0.5f) / h * 2 - 1;
                    float d = nx * nx + ny * ny;
                    Color c = square ? color : d <= 0.75f ? color : d <= 1f ? dark : Color.clear;
                    px[y * w + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, square ? 0.5f : 0f), Units.PixelsPerUnit);
            s.name = "placeholder:" + key;
            placeholders[key] = s;
            return s;
        }

        private static Color ColorFor(string key)
        {
            if (key.Contains("ground"))
            {
                if (key.Contains("swamp")) return new Color(0.29f, 0.4f, 0.28f);
                if (key.Contains("cave")) return new Color(0.33f, 0.32f, 0.29f);
                if (key.Contains("spring")) return new Color(0.31f, 0.54f, 0.35f);
                return new Color(0.36f, 0.56f, 0.29f);
            }
            if (key.StartsWith("player")) return new Color(0.85f, 0.45f, 0.3f);
            if (key.Contains("bush")) return new Color(0.2f, 0.45f, 0.25f);
            if (key.Contains("tree")) return new Color(0.18f, 0.42f, 0.25f);
            if (key.Contains("rock")) return new Color(0.5f, 0.5f, 0.52f);
            if (key.Contains("exit")) return new Color(0.72f, 0.6f, 0.4f);
            // 괴물: 키 글자로 색을 정한다(종마다 다르게)
            int h = 0;
            foreach (char c in key) h = h * 31 + c;
            float hue = (h & 0xffff) / 65535f;
            return Color.HSVToRGB(hue, 0.45f, 0.85f);
        }
    }
}
