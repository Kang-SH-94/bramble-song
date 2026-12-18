// 역할: 그림 키(예: "monster.fox.walk.0") → Sprite 표. 게임 코드는 키로 그림을 찾는다.
// 붙이는 곳: 없음. 메뉴 "Bramble Song → 그림 만들기"가 Art/Generated/Resources/PixelArtLibrary.asset을 만들고,
// 실행 중에는 처음 찾을 때 한 번 Resources에서 읽어 사전에 담아 둔다.
// 왜 Resources인가: 만들어진 그림은 git에 올리지 않아서(작업 규칙 4번), 씬·프리팹이 직접 가리키면 다른 PC에서 끊긴다.
// 키 이름으로 찾으면 어느 PC에서 메뉴를 돌려도 연결이 유지된다.
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public sealed class PixelArtLibrary : ScriptableObject
    {
        public const string ResourcePath = "PixelArtLibrary";

        [SerializeField, Tooltip("그림 키. sprites와 같은 순서")] private string[] keys = new string[0];
        [SerializeField, Tooltip("키에 맞는 그림")] private Sprite[] sprites = new Sprite[0];
        [SerializeField, Tooltip("동작 키(예: monster.fox.walk)")] private string[] animationKeys = new string[0];
        [SerializeField, Tooltip("동작의 장 수")] private int[] animationFrameCounts = new int[0];
        [SerializeField, Tooltip("동작의 초당 장 수")] private float[] animationFps = new float[0];
        // 옷장 색 바꾸기(OutfitSprites)가 목동 그림을 새 색으로 다시 칠할 때 쓰는 원본 글. 결과물 PNG는 읽을 수 없게(용량·메모리) 두므로 원본을 같이 담는다.
        [SerializeField, Tooltip("팔레트 원본 글(palette.txt)")] private string outfitPalette = "";
        [SerializeField, Tooltip("목동 그림 원본 글(Characters/player.txt)")] private string outfitSource = "";

        /// <summary>목동 그림 원본(팔레트, 그림 글). 표가 없거나 비었으면 false.</summary>
        public static bool OutfitSourceText(out string palette, out string source)
        {
            var lib = Resources.Load<PixelArtLibrary>(ResourcePath);
            palette = lib != null ? lib.outfitPalette : null;
            source = lib != null ? lib.outfitSource : null;
            return !string.IsNullOrEmpty(palette) && !string.IsNullOrEmpty(source);
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, Sprite> byKey;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, Sprite[]> framesByAnimation;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Dictionary<string, float> fpsByAnimation;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] NoFrames = new Sprite[0];
        // 에디터 안전망 경고에 붙일 이유 (표가 없는지, 그림이 비었는지)
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string missingReason = "그림 표에 없는 그림이 있어요.";

        /// <summary>키에 맞는 그림. 없으면 null (부르는 쪽이 임시 그림을 쓴다).</summary>
        public static Sprite Find(string key)
        {
            EnsureLoaded();
            Sprite s;
            if (key != null && byKey.TryGetValue(key, out s)) return s;
#if UNITY_EDITOR
            // 표가 없거나 그 그림만 빠졌으면 원본에서 바로 그린다(에디터 전용 안전망). 원본에도 없는 키면 null.
            s = PixelArtSourceFallback.Find(key);
            if (s != null) PixelArtSourceFallback.WarnOnce(missingReason);
            return s;
#else
            return null;
#endif
        }

        /// <summary>동작의 모든 장. animationKey는 "monster.fox.walk"처럼 그림 이름 + "." + 동작. 없으면 빈 배열.</summary>
        public static Sprite[] FramesOf(string animationKey)
        {
            EnsureLoaded();
            Sprite[] f;
            if (animationKey != null && framesByAnimation.TryGetValue(animationKey, out f)) return f;
#if UNITY_EDITOR
            f = PixelArtSourceFallback.FramesOf(animationKey);
            if (f != null) { PixelArtSourceFallback.WarnOnce(missingReason); return f; }
#endif
            return NoFrames;
        }

        public static float FpsOf(string animationKey)
        {
            EnsureLoaded();
            float v;
            if (animationKey != null && fpsByAnimation.TryGetValue(animationKey, out v)) return v;
#if UNITY_EDITOR
            return PixelArtSourceFallback.FpsOf(animationKey);
#else
            return 0f;
#endif
        }

        /// <summary>메뉴로 그림을 다시 만든 뒤 부른다.</summary>
        public static void ClearCache()
        {
            byKey = null;
            framesByAnimation = null;
            fpsByAnimation = null;
            missingReason = "그림 표에 없는 그림이 있어요."; // 지난 Play(그림 다시 만들기 전)의 까닭이 남지 않게
        }

        // 도메인 다시 읽기를 끈 설정(빠른 Play)에서도 지난 Play의 표가 남지 않게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearCache();
        }

        private static void EnsureLoaded()
        {
            if (byKey != null) return;
            byKey = new Dictionary<string, Sprite>();
            framesByAnimation = new Dictionary<string, Sprite[]>();
            fpsByAnimation = new Dictionary<string, float>();
            var lib = Resources.Load<PixelArtLibrary>(ResourcePath);
            if (lib == null)
            {
                missingReason = "그림 표(PixelArtLibrary)가 없어요.";
#if !UNITY_EDITOR
                Debug.LogWarning("그림 표가 없다. 메뉴 Bramble Song → 그림 만들기를 먼저 실행한다.");
#endif
                return;
            }
            int empty = 0;
            for (int i = 0; i < lib.keys.Length && i < lib.sprites.Length; i++)
            {
                // 텍스처가 없는 그림(가져오기 실패, 아틀라스가 아직 안 묶임)은 그려지지 않고 OnGUI에서 오류를 내므로 표에 넣지 않는다.
                // 이 확인은 처음 읽을 때 한 번만 돈다(매 프레임 아님).
                if (lib.sprites[i] != null && lib.sprites[i].texture != null) byKey[lib.keys[i]] = lib.sprites[i];
                else empty++;
            }
            if (empty > 0) missingReason = "그림 표에 빈 그림이 " + empty + "장 있어요.";
            for (int a = 0; a < lib.animationKeys.Length; a++)
            {
                var name = lib.animationKeys[a];
                var frames = new Sprite[lib.animationFrameCounts[a]];
                bool complete = true;
                for (int i = 0; i < frames.Length; i++)
                {
                    Sprite s;
                    complete &= byKey.TryGetValue(name + "." + i, out s);
                    frames[i] = s;
                }
                // 빠진 장이 있으면 넣지 않는다: 에디터에서는 원본에서 다시 그린 온전한 장들을 쓰게 하고,
                // 빌드에서는 빈 배열이라 부르는 쪽이 한 장짜리 그림으로 버틴다(null 장이 섞여 그림이 깜빡이지 않게).
                if (complete) framesByAnimation[name] = frames;
                fpsByAnimation[name] = lib.animationFps[a];
            }
        }

#if UNITY_EDITOR
        /// <summary>에디터 메뉴가 표를 채울 때만 쓴다.</summary>
        public void EditorFill(string[] newKeys, Sprite[] newSprites, string[] newAnimationKeys, int[] counts, float[] fps)
        {
            keys = newKeys;
            sprites = newSprites;
            animationKeys = newAnimationKeys;
            animationFrameCounts = counts;
            animationFps = fps;
        }

        /// <summary>에디터 메뉴가 목동 그림 원본 글을 담을 때만 쓴다.</summary>
        public void EditorFillOutfit(string palette, string source)
        {
            outfitPalette = palette ?? "";
            outfitSource = source ?? "";
        }
#endif
    }
}
