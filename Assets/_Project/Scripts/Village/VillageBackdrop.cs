// 역할: 새 화풍 마을의 땅 한 장(잔디·흙길·개울·연못·광장 돌 테·물건 그림자를 미리 구운 그림)을 깐다.
// 붙이는 곳: 마을 화면(VillageScreen.BuildStatic)이 "VillageBackdrop" 오브젝트를 만들어 붙인다. 화면이 지워질 때 텍스처도 지운다.
// 왜 한 장: 부드러운 붓질 땅과 누운 그림자는 들어올 때 코드로 칠하기에 느리다. 마을 배치는 늘 같으니
//   그림 도구(art-authoring/village-game/build.py)가 배치 표대로 굽고, 배치가 바뀌면 VillageArtTests가 다시 구우라고 알린다.
// 성능·용량: JPG(.bytes, 약 0.4MB) 한 장, 풀면 1792×1062(약 8MB)로 옛 VillageGround와 같다(작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageBackdrop : MonoBehaviour
    {
        private Texture2D texture;
        private Sprite sprite;

        /// <summary>그림이 있으면 깔고 true. 없으면 아무것도 만들지 않고 false(부른 쪽이 옛 방식으로 칠한다).</summary>
        public static bool Create(Transform parent, int sortingOrder)
        {
            var asset = Resources.Load<TextAsset>("NewArt/" + NewArtRules.VillageBackdrop);
            if (asset == null) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            bool ok = tex.LoadImage(asset.bytes, true); // 픽셀을 다시 읽지 않으니 CPU 사본은 버린다(메모리 절반)
            Resources.UnloadAsset(asset);
            if (!ok)
            {
                Destroy(tex);
                return false;
            }
            tex.name = NewArtRules.VillageBackdrop;
            tex.filterMode = FilterMode.Point;   // 세계 그림판 1:1(1칸 32px)로 그린 그림이라 번지지 않게
            tex.wrapMode = TextureWrapMode.Clamp;
            var go = new GameObject("VillageBackdrop");
            go.transform.SetParent(parent, false);
            var me = go.AddComponent<VillageBackdrop>();
            me.texture = tex;
            // 원점은 세계 가운데. 위아래 3줄씩은 화면 끝을 덮는 여유라 가운데 맞춤이면 칸이 어긋나지 않는다.
            me.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Units.RenderPixelsPerUnit, 0, SpriteMeshType.FullRect);
            me.sprite.name = tex.name;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = me.sprite;
            sr.sortingOrder = sortingOrder;
            return true;
        }

        private void OnDestroy()
        {
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
