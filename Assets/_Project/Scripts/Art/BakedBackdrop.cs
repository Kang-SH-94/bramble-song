// 역할: 미리 구운 바닥 그림(숲속 빈터·서식지 구역, 마을)을 읽어 SpriteRenderer로 까는 공용 코드.
//   두 배 촘촘 그림판(NewArtRules.HiResEnabled)이면 두 배로 구운 넷 조각(<이름>_2x_t0~t3, 64 PPU)을 먼저 찾고,
//   없으면 1배 한 장(<이름>, 32 PPU)을 깐다. 세계 속 크기는 둘이 같다.
// 붙이는 곳: 없음(정적 도구). GladeBackdrop·VillageBackdrop이 부른다. 만든 텍스처·Sprite는 부른 쪽이 지운다.
// 왜 넷 조각: 두 배로 구우면 구역 한 장이 4096×2304라 텍스처 상한(2048, 작업 규칙 1번 용량)을 넘는다.
// 성능: 화면에 들어올 때 한 번만 읽는다(매 프레임 코드 없음). JPG를 풀 때 CPU 사본은 버린다(메모리 절반).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class BakedBackdrop
    {
        /// <summary>
        /// owner 아래에 바닥을 깐다. pivot = 전체 그림에서 owner 자리가 놓일 비율(왼쪽 아래 (0,0), 가운데 (0.5,0.5)).
        /// 만든 텍스처·Sprite를 목록에 넣는다(owner가 OnDestroy에서 지운다). 그림이 없으면 false(아무것도 만들지 않음).
        /// </summary>
        public static bool Lay(GameObject owner, string name, Vector2 pivot, int sortingOrder, List<Texture2D> textures, List<Sprite> sprites)
        {
            if (NewArtRules.HiResEnabled && LayTiles(owner, name, pivot, sortingOrder, textures, sprites)) return true;
            var tex = Load(name);
            if (tex == null) return false;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, Units.ArtPixelsPerUnit, 0, SpriteMeshType.FullRect);
            sp.name = name;
            textures.Add(tex); sprites.Add(sp);
            var sr = owner.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;
            return true;
        }

        private static bool LayTiles(GameObject owner, string name, Vector2 pivot, int sortingOrder, List<Texture2D> textures, List<Sprite> sprites)
        {
            int n = NewArtRules.HiResTileSuffix.Length;
            var tiles = new Texture2D[n];
            for (int i = 0; i < n; i++)
            {
                tiles[i] = Load(name + NewArtRules.HiResTileSuffix[i]);
                if (tiles[i] != null) continue;
                // 한 조각이라도 빠지면 섞어 깔지 않고 1배 한 장으로 돌아간다
                for (int k = 0; k < i; k++) Object.Destroy(tiles[k]);
                return false;
            }
            float ppu = Units.HiResArtPixelsPerUnit;
            // 왼쪽 아래 조각(t0)의 크기가 나누는 선이다. 전체 크기 = t0 + t3(오른쪽 위)
            float splitX = tiles[0].width / ppu, splitY = tiles[0].height / ppu;
            float fullW = splitX + tiles[n - 1].width / ppu, fullH = splitY + tiles[n - 1].height / ppu;
            for (int i = 0; i < n; i++)
            {
                int col, row;
                NewArtRules.HiResTileCell(i, out col, out row);
                var sp = Sprite.Create(tiles[i], new Rect(0, 0, tiles[i].width, tiles[i].height), Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
                sp.name = tiles[i].name;
                textures.Add(tiles[i]); sprites.Add(sp);
                var go = new GameObject(sp.name);
                go.transform.SetParent(owner.transform, false);
                go.transform.localPosition = new Vector3(col * splitX - fullW * pivot.x, row * splitY - fullH * pivot.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = sortingOrder;
            }
            return true;
        }

        private static Texture2D Load(string name)
        {
            var asset = Resources.Load<TextAsset>("NewArt/" + name);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            bool ok = tex.LoadImage(asset.bytes, true); // 픽셀을 다시 읽지 않으니 CPU 사본은 버린다(메모리 절반)
            Resources.UnloadAsset(asset);
            if (!ok)
            {
                Object.Destroy(tex);
                return null;
            }
            tex.name = name;
            // 1배 그림은 그림판 1:1이던 그림이라 점 필터(번지지 않게). 두 배 그림판에서 1배 그림은 두 배로 커지는데,
            // 점 필터면 지금 화면과 같은 모습이다.
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }
    }
}
