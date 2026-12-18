// 역할: 큰 라비 그림(초상) 층을 Resources의 PNG 바이트(.bytes 글 자산)에서 읽어 Sprite로 만든다. 종이 바뀌면 만든 그림을 지운다.
// 붙이는 곳: 없음 (정적 도구). RabiPortrait.Load가 부른다.
//
// 왜 PNG를 그림 자산이 아닌 .bytes로 두나:
//   PNG를 그림(TextureImporter)으로 두면 Unity가 처음 열 때 .meta를 자기 형식(내부 ID 표, 새 항목)으로 다시 써서
//   GitHub Desktop 변경 목록에 236개가 떴다(작업 규칙 4번: 받아오기 → Play 뒤 변경 목록이 비어야 한다).
//   .bytes(TextScriptImporter)의 .meta는 몇 줄뿐이라 Unity가 다시 쓰지 않는다. 덤으로 설치 용량도 PNG 그대로라 작다.
// 성능: 종이 바뀔 때만 9장 남짓 푼다(320×256, 몇 ms). 그릴 때는 만든 Sprite만 쓴다(작업 규칙 1번).
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class PortraitPngLoader
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly List<Object> created = new List<Object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play에서 만든 그림은 Play가 끝나며 이미 지워졌다: 목록만 비운다.
            created.Clear();
        }

        /// <summary>resourcePath(확장자 없이)의 .bytes PNG를 Sprite로. 없으면 null. 피벗은 발밑 가운데.</summary>
        public static Sprite Load(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(asset.bytes, true); // true: 다 읽은 뒤 CPU 쪽 사본을 버려 메모리를 아낀다
            Resources.UnloadAsset(asset);              // 바이트는 더 필요 없다
            if (!ok)
            {
                Object.Destroy(tex);
                return null;
            }
            tex.name = resourcePath;
            tex.filterMode = FilterMode.Bilinear; // 매끈한 그림: RabiPortrait가 Point가 아니면 칸에 꼭 맞게 키운다
            tex.wrapMode = TextureWrapMode.Clamp;  // 가장자리 반대편 색이 번져 들어오지 않게
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = resourcePath;
            created.Add(sprite);
            created.Add(tex);
            return sprite;
        }

        /// <summary>
        /// resourcePath의 .bytes PNG를 루미(색 다른 변종) 털빛으로 바꿔 Sprite로. 없으면 null. Load와 같이 ReleaseAll이 지운다.
        /// 성능: 테이밍 결과 창에서 루미가 나올 때 한 번만 부른다(320×256 픽셀을 한 번 훑는다).
        /// </summary>
        public static Sprite LoadLumi(string resourcePath, string speciesId)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(asset.bytes, false); // false: 픽셀을 바꿔야 하므로 CPU 사본을 남긴다
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            // RGBA32라 원본 바이트가 R,G,B,A 차례로 놓여 있다: 엔진 없는 규칙(LumiPortraitRules)에 그대로 넘긴다.
            var raw = tex.GetRawTextureData();
            BrambleSong.Logic.LumiPortraitRules.RecolorAll(raw, speciesId);
            tex.LoadRawTextureData(raw);
            tex.Apply(false, true); // true: 바꾼 뒤 CPU 사본을 버려 메모리를 아낀다
            tex.name = resourcePath + ".lumi";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            created.Add(sprite);
            created.Add(tex);
            return sprite;
        }

        /// <summary>
        /// resourcePath의 .bytes PNG에서 그림이 있는(투명하지 않은) 영역을 위→아래 좌표(왼쪽 위가 0,0)로 구한다. 없으면 false.
        /// 왜: 반응 표시(음표·하트)를 종마다 머리 자리에 띄우려면 머리 층이 어디 있는지 알아야 한다(PortraitMarks).
        /// 성능: 종이 바뀔 때 한 번만 부른다. 읽을 수 있는 사본을 잠깐 만들고 바로 지운다.
        /// </summary>
        public static bool OpaqueBounds(string resourcePath, out RectInt bounds)
        {
            bounds = default;
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) return false;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(asset.bytes, false); // false: 픽셀을 읽어야 하므로 CPU 사본을 남긴다
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return false; }
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[row + x].a < 32) continue; // 거의 투명한 번짐은 빼고 실제 그림만
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < 0) return false;
            // GetPixels32는 아래 줄부터라 위→아래 좌표로 뒤집는다.
            bounds = new RectInt(minX, h - 1 - maxY, maxX - minX + 1, maxY - minY + 1);
            return true;
        }

        /// <summary>지금까지 만든 그림을 모두 지운다(종이 바뀔 때). 안 지우면 도감을 넘길 때마다 메모리가 쌓인다.</summary>
        public static void ReleaseAll()
        {
            for (int i = 0; i < created.Count; i++)
                if (created[i] != null) Object.Destroy(created[i]);
            created.Clear();
        }
    }
}
