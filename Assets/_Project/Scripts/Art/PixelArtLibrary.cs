// 역할: 그림 키(예: "monster.fox.walk.0") → Sprite 표. 게임 코드는 키로 그림을 찾는다.
// 붙이는 곳: 없음. 메뉴 "Bramble Song → 그림 만들기"가 Art/Generated/Resources/PixelArtLibrary.asset을 만들고,
// 실행 중에는 처음 찾을 때 한 번 Resources에서 읽어 사전에 담아 둔다.
// 왜 Resources인가: 만들어진 그림은 git에 올리지 않아서(작업 규칙 4번), 씬·프리팹이 직접 가리키면 다른 PC에서 끊긴다.
// 키 이름으로 찾으면 어느 PC에서 메뉴를 돌려도 연결이 유지된다.
using System.Collections.Generic;
using UnityEngine;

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

        private static Dictionary<string, Sprite> byKey;
        private static Dictionary<string, Sprite[]> framesByAnimation;
        private static Dictionary<string, float> fpsByAnimation;
        private static readonly Sprite[] NoFrames = new Sprite[0];

        /// <summary>키에 맞는 그림. 없으면 null (부르는 쪽이 임시 그림을 쓴다).</summary>
        public static Sprite Find(string key)
        {
            EnsureLoaded();
            Sprite s;
            return key != null && byKey.TryGetValue(key, out s) ? s : null;
        }

        /// <summary>동작의 모든 장. animationKey는 "monster.fox.walk"처럼 그림 이름 + "." + 동작. 없으면 빈 배열.</summary>
        public static Sprite[] FramesOf(string animationKey)
        {
            EnsureLoaded();
            Sprite[] f;
            return animationKey != null && framesByAnimation.TryGetValue(animationKey, out f) ? f : NoFrames;
        }

        public static float FpsOf(string animationKey)
        {
            EnsureLoaded();
            float v;
            return animationKey != null && fpsByAnimation.TryGetValue(animationKey, out v) ? v : 0f;
        }

        /// <summary>메뉴로 그림을 다시 만든 뒤 부른다.</summary>
        public static void ClearCache()
        {
            byKey = null;
            framesByAnimation = null;
            fpsByAnimation = null;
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
                Debug.LogWarning("그림 표가 없다. 메뉴 Bramble Song → 그림 만들기를 먼저 실행한다.");
                return;
            }
            for (int i = 0; i < lib.keys.Length && i < lib.sprites.Length; i++)
                if (lib.sprites[i] != null) byKey[lib.keys[i]] = lib.sprites[i];
            for (int a = 0; a < lib.animationKeys.Length; a++)
            {
                var name = lib.animationKeys[a];
                var frames = new Sprite[lib.animationFrameCounts[a]];
                for (int i = 0; i < frames.Length; i++)
                {
                    Sprite s;
                    byKey.TryGetValue(name + "." + i, out s);
                    frames[i] = s;
                }
                framesByAnimation[name] = frames;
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
#endif
    }
}
