// 역할: 들판 군데군데에 낮은 풀포기를 심어, 캐릭터가 풀 앞뒤로 지나다니게 한다(맵과 캐릭터가 같은 풀을 나눠 갖게).
// 붙이는 곳: 없음 (정적 도구). HabitatController·VillageScreen이 화면을 만들 때 한 번 부른다.
// 성능: 움직이지 않는 작은 그림이고 화면 밖은 Unity가 그리지 않는다. 수는 FootGrassRules.MaxTufts까지.
using System;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public static class GrassTufts
    {
        /// <summary>서식지는 그림 가운데 높이로 앞뒤를 정한다: 목동·라비 몸 가운데쯤(타일)으로 기준점을 올려 발밑끼리 견주게 한다.</summary>
        public const float HabitatSortRise = 0.6f;

        public static void Create(Transform parent, FootGroundMap ground, Rect area, int seed, float sortRise, Func<float, float, bool> free)
        {
            if (!NewArtRules.BlendEnabled || ground == null) return;
            var sprites = new Sprite[FootGrassRules.TuftVariants];
            for (int i = 0; i < sprites.Length; i++)
            {
                var s = NewArtSprites.Find("blend.tuft." + i);
                if (s == null) return; // 그림 묶음이 없으면 옛 모습 그대로
                sprites[i] = GroundBlend.Raised(s, sortRise);
            }
            var root = new GameObject("GrassTufts").transform;
            root.SetParent(parent, false);
            var tint = new Color(ground.TintR, ground.TintG, ground.TintB);
            foreach (var t in FootGrassRules.Tufts(ground, area.x, area.y, area.width, area.height, seed, free))
            {
                var go = new GameObject("Tuft");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(Units.SnapToRender(t.X), Units.SnapToRender(t.Y) + sortRise, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[t.Variant];
                sr.color = tint;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
            }
        }
    }
}
