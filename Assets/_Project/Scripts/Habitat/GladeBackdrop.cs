// 역할: 새 화풍 숲속 빈터 구역의 바닥 한 장(길·숲 그늘·나무·울타리·꽃을 미리 구운 그림)을 깐다.
// 붙이는 곳: 서식지 "World" 아래 "GladeBackdrop" 오브젝트(HabitatWorld.Build가 만든다). 화면이 지워질 때 텍스처도 지운다.
// 왜 한 장: 물건 낱장을 칸마다 늘어놓으면 덤불·나무가 층층이 겹쳐 보였다(12-22 사용자 지적). 구역 모양이 늘 같으니
//   그림 도구(art-free-test/tools/g6_scene.py BAKE=1)가 칸 지도에 맞춰 한 장으로 그린다.
// 성능·용량: JPG(.bytes, 약 0.6MB) 한 장, 풀면 2048×1152 RGBA(약 9MB). 지금 구역 것만 읽고 나가면 지운다(작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class GladeBackdrop : MonoBehaviour
    {
        private Texture2D texture;
        private Sprite sprite;

        /// <summary>그림이 있으면 깔고 true. 없으면(그림 파일 빠짐) 아무것도 만들지 않고 false → 옛 방식으로 칠한다.</summary>
        public static bool Create(Transform parent, string name)
        {
            var asset = Resources.Load<TextAsset>("NewArt/" + name);
            if (asset == null) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            bool ok = tex.LoadImage(asset.bytes, true); // 픽셀을 다시 읽지 않으니 CPU 사본은 버린다(메모리 절반)
            Resources.UnloadAsset(asset);
            if (!ok)
            {
                Destroy(tex);
                return false;
            }
            tex.name = name;
            tex.filterMode = FilterMode.Point;   // 세계 그림판 1:1(1칸 32px)로 그린 그림이라 번지지 않게
            tex.wrapMode = TextureWrapMode.Clamp;
            var go = new GameObject("GladeBackdrop");
            go.transform.SetParent(parent, false);
            var me = go.AddComponent<GladeBackdrop>();
            me.texture = tex;
            // 피벗 왼쪽 아래 = 세계 (0,0): 그림 한 칸이 칸 지도 한 칸에 딱 맞는다.
            me.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, Units.RenderPixelsPerUnit, 0, SpriteMeshType.FullRect);
            me.sprite.name = name;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = me.sprite;
            sr.sortingOrder = -100; // 옛 바닥과 같은 자리(모든 물건·캐릭터 아래)
            return true;
        }

        private void OnDestroy()
        {
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
