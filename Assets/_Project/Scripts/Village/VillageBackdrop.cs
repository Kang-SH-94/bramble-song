// 역할: 새 화풍 마을의 땅 한 장(잔디·흙길·개울·연못·광장 돌 테·물건 그림자를 미리 구운 그림)을 깐다.
// 붙이는 곳: 마을 화면(VillageScreen.BuildStatic)이 "VillageBackdrop" 오브젝트를 만들어 붙인다. 화면이 지워질 때 텍스처도 지운다.
// 왜 한 장: 부드러운 붓질 땅과 누운 그림자는 들어올 때 코드로 칠하기에 느리다. 마을 배치는 늘 같으니
//   그림 도구(art-authoring/village-game/build.py)가 배치 표대로 굽고, 배치가 바뀌면 VillageArtTests가 다시 구우라고 알린다.
// 성능·용량: JPG(.bytes, 약 0.4MB) 한 장, 풀면 1792×1062(약 8MB)로 옛 VillageGround와 같다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageBackdrop : MonoBehaviour
    {
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly List<Sprite> sprites = new List<Sprite>();

        /// <summary>그림이 있으면 깔고 true. 없으면 아무것도 만들지 않고 false(부른 쪽이 옛 방식으로 칠한다).</summary>
        public static bool Create(Transform parent, int sortingOrder)
        {
            var go = new GameObject("VillageBackdrop");
            go.transform.SetParent(parent, false);
            var me = go.AddComponent<VillageBackdrop>();
            // 원점은 세계 가운데. 위아래 3줄씩은 화면 끝을 덮는 여유라 가운데 맞춤이면 칸이 어긋나지 않는다.
            if (BakedBackdrop.Lay(go, NewArtRules.VillageBackdrop, new Vector2(0.5f, 0.5f), sortingOrder, me.textures, me.sprites)) return true;
            Destroy(go);
            return false;
        }

        private void OnDestroy()
        {
            foreach (var s in sprites) if (s != null) Destroy(s);
            foreach (var t in textures) if (t != null) Destroy(t);
        }
    }
}
