// 역할: 에디터에서 Play 할 때 그림 표(PixelArtLibrary)가 없거나 비어 있으면, 그림 원본(Art/Source/*.txt)을 바로 읽어 그림을 만든다.
// 붙이는 곳: 없음 (PixelArtLibrary가 표에서 못 찾을 때 부른다). 빌드된 게임에는 들어가지 않는다(UNITY_EDITOR 안에서만).
// 왜: "그림 만들기"가 어떤 이유로든(가져오기 설정, 첫 열기 순서 등) 실패하면 Play 화면이 단색 덩어리로만 나와 테스트가 막힌다.
// 에디터에서는 원본 글자 파일이 늘 있으니, 이 경우에도 진짜 그림으로 바로 테스트할 수 있게 한다.
// 아틀라스로 묶이지 않아 그리기 호출이 늘지만 에디터 테스트용 안전망이라 괜찮다. 콘솔에 한 번 경고를 남겨 원인을 알 수 있게 한다.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public static class PixelArtSourceFallback
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, Sprite> byKey;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, Sprite[]> framesByAnimation;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, float> fpsByAnimation;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool warned;

        /// <summary>키에 맞는 그림을 원본에서 만든다. 없으면 null.</summary>
        public static Sprite Find(string key)
        {
            EnsureLoaded();
            Sprite s;
            return key != null && byKey.TryGetValue(key, out s) ? s : null;
        }

        public static Sprite[] FramesOf(string animationKey)
        {
            EnsureLoaded();
            Sprite[] f;
            return animationKey != null && framesByAnimation.TryGetValue(animationKey, out f) ? f : null;
        }

        public static float FpsOf(string animationKey)
        {
            EnsureLoaded();
            float v;
            return animationKey != null && fpsByAnimation.TryGetValue(animationKey, out v) ? v : 0f;
        }

        // 빠른 Play(도메인 다시 읽기 끔)에서 원본을 고친 뒤 Play 해도 새 원본을 읽게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            byKey = null;
            framesByAnimation = null;
            fpsByAnimation = null;
            warned = false;
        }

        private static void EnsureLoaded()
        {
            if (byKey != null) return;
            byKey = new Dictionary<string, Sprite>();
            framesByAnimation = new Dictionary<string, Sprite[]>();
            fpsByAnimation = new Dictionary<string, float>();

            string root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            if (root == null) return;
            List<PixelSprite> sprites;
            try
            {
                sprites = PixelArtSources.LoadAll(root);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Art] 그림 원본을 읽지 못했어요: " + e.Message);
                return;
            }

            foreach (var s in sprites)
            {
                var pivot = new Vector2(s.PivotX / (float)s.Width, s.PivotY / (float)s.Height);
                var seen = new HashSet<string>();
                foreach (var f in s.Frames)
                {
                    byKey[f.Key] = MakeSprite(s.Width, s.Height, f.Pixels, pivot, f.Key, s.PixelsPerUnit);
                    if (f.Animation == "-" || !seen.Add(f.Animation)) continue;
                    string animKey = s.Name + "." + f.Animation;
                    float v;
                    fpsByAnimation[animKey] = s.Fps.TryGetValue(f.Animation, out v) ? v : 0f;
                }
                foreach (var anim in seen)
                {
                    var frames = new Sprite[s.CountOf(anim)];
                    for (int i = 0; i < frames.Length; i++)
                    {
                        Sprite fs;
                        byKey.TryGetValue(s.Name + "." + anim + "." + i, out fs);
                        frames[i] = fs;
                    }
                    framesByAnimation[s.Name + "." + anim] = frames;
                }
            }
        }

        /// <summary>표에서 못 찾아 원본을 썼다는 경고를 한 번만 남긴다.</summary>
        public static void WarnOnce(string reason)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning("[Art] " + reason + " 그림 원본에서 바로 그려서 보여 줘요(에디터 전용). 메뉴 Bramble Song → 그림 만들기를 한 번 눌러 주세요.");
        }

        private static Sprite MakeSprite(int w, int h, uint[] pixels, Vector2 pivot, string key, int pixelsPerUnit)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, // 픽셀 그림이 번지지 않게
                wrapMode = TextureWrapMode.Clamp,
                name = key,
            };
            var cols = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                uint p = pixels[i];
                cols[i] = new Color32((byte)(p >> 24), (byte)(p >> 16), (byte)(p >> 8), (byte)p);
            }
            tex.SetPixels32(cols);
            tex.Apply(false, true); // 다 쓴 뒤 CPU 쪽 사본은 버려 메모리를 아낀다
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect); // 두 배 그림(res 2)은 PPU도 두 배
            sprite.name = key;
            return sprite;
        }
    }
}
#endif
