// 역할: 새 화풍 숲속 빈터 구역의 바닥 한 장(길·숲 그늘·나무·울타리·꽃을 미리 구운 그림)을 깐다.
// 붙이는 곳: 서식지 "World" 아래 "GladeBackdrop" 오브젝트(HabitatWorld.Build가 만든다). 화면이 지워질 때 텍스처도 지운다.
// 왜 한 장: 물건 낱장을 칸마다 늘어놓으면 덤불·나무가 층층이 겹쳐 보였다(12-22 사용자 지적). 구역 모양이 늘 같으니
//   그림 도구(art-free-test/tools/g6_scene.py BAKE=1)가 칸 지도에 맞춰 한 장으로 그린다.
// 성능·용량: JPG(.bytes, 약 0.6MB) 한 장, 풀면 2048×1152 RGB(약 7MB). 두 배 그림판이면 넷 조각(BakedBackdrop). 지금 구역 것만 읽고 나가면 지운다(작업 규칙 1번).
using System.Collections.Generic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class GladeBackdrop : MonoBehaviour
    {
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly List<Sprite> sprites = new List<Sprite>();

        /// <summary>그림이 있으면 깔고 true. 없으면(그림 파일 빠짐) 아무것도 만들지 않고 false → 옛 방식으로 칠한다.</summary>
        public static bool Create(Transform parent, string name)
        {
            var go = new GameObject("GladeBackdrop");
            go.transform.SetParent(parent, false);
            var me = go.AddComponent<GladeBackdrop>();
            // 피벗 왼쪽 아래 = 세계 (0,0): 그림 한 칸이 칸 지도 한 칸에 딱 맞는다. 바닥(-100) = 옛 바닥과 같은 자리(모든 물건·캐릭터 아래)
            if (BakedBackdrop.Lay(go, name, Vector2.zero, -100, me.textures, me.sprites)) return true;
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
