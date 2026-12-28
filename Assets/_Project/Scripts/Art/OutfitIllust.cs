// 역할: 옷장에 크게 서는 목동 일러스트(의상·남녀마다 한 장, Resources/NewArt/illust_*.bytes)를 읽어 준다.
// 붙이는 곳: 없음 (정적 도구). 옷장 화면(WardrobeSection)이 그릴 때 받아 가고, 닫을 때 Drop을 부른다.
// 성능: 옷장을 여는 동안만 메모리에 둔다. 한 번에 다 읽지 않고 부른 그림만 읽는다(목록에 보이는 의상만).
//   카드에는 절반보다 작게 줄여 그려 거칠어지므로 줄인 그림(밉맵)을 함께 만든다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Art
{
    public static class OutfitIllust
    {
        // OutfitSet 번호 순서. 의상을 더하면 그림과 함께 끝에 적는다(OutfitSetTests가 빠진 그림을 잡는다).
        private static readonly string[] male = { "NewArt/illust_m", "NewArt/illust_star_m", "NewArt/illust_velvet_m" };
        private static readonly string[] female = { "NewArt/illust_f", "NewArt/illust_star_f", "NewArt/illust_velvet_f" };

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Texture2D[] loaded = new Texture2D[OutfitSetRules.Count];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly bool[] asked = new bool[OutfitSetRules.Count];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool loadedFemale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play의 그림은 이미 지워졌다: 가리키는 것만 비운다.
            System.Array.Clear(loaded, 0, loaded.Length);
            System.Array.Clear(asked, 0, asked.Length);
            loadedFemale = false;
        }

        /// <summary>그 의상의 일러스트. 그림이 없으면 null(매 프레임 다시 찾지 않는다).</summary>
        public static Texture2D Get(bool isFemale, int set)
        {
            if (isFemale != loadedFemale) { Drop(); loadedFemale = isFemale; }
            if (asked[set]) return loaded[set];
            asked[set] = true;
            var asset = Resources.Load<TextAsset>((isFemale ? female : male)[set]);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            bool ok = tex.LoadImage(asset.bytes, true);
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            tex.name = "OutfitIllust";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return loaded[set] = tex;
        }

        /// <summary>옷장을 닫을 때 모두 버린다(메모리).</summary>
        public static void Drop()
        {
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null) Object.Destroy(loaded[i]);
                loaded[i] = null;
                asked[i] = false;
            }
        }
    }
}
