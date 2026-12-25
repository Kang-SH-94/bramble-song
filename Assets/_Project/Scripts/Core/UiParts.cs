// 역할: 창 그림 부품(나무 액자·펼친 책·두루마리·종이·단추)을 Resources의 .bytes PNG에서 읽어, 어떤 크기로든 모서리는 그대로 두고 가운데만 늘려 그린다.
// 붙이는 곳: 없음 (정적 도구). UiSkin과 이야기 수첩 창이 OnGUI 안에서 부른다. 자르는 자리는 UiPartTable 한 표에만 적는다.
// 성능: 그림은 처음 쓸 때 한 번만 풀어 계속 쓴다. 그릴 때 새 메모리를 만들지 않는다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class UiParts
    {
        /// <summary>끄면 그림 부품 대신 코드로 그린 단순한 종이·나무 판이 나온다(그림에 문제가 생겼을 때 이 값만 바꿔 패치한다).</summary>
        public static readonly bool Enabled = true;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Texture2D[] textures = new Texture2D[UiPartTable.Count];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly bool[] missing = new bool[UiPartTable.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < textures.Length; i++) { textures[i] = null; missing[i] = false; }
        }

        /// <summary>부품 그림. 스위치가 꺼졌거나 파일이 없으면 null(부르는 쪽이 코드로 그린다).</summary>
        public static Texture2D Texture(UiPart part)
        {
            int i = (int)part;
            if (!Enabled || missing[i]) return null;
            if (textures[i] != null) return textures[i];
            string path = UiPartTable.Folder + UiPartTable.Get(part).File;
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                missing[i] = true; // 한 번만 알린다(매 프레임 경고가 쌓이면 에디터가 느려진다)
                Debug.LogWarning("[UI] 창 그림 부품이 없어요: " + path);
                return null;
            }
            // 밉맵을 켠다: 작은 화면에서 줄여 그릴 때 나뭇결·잉크 선이 자글거리지 않게.
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            bool ok = tex.LoadImage(asset.bytes, true); // true: 다 읽은 뒤 CPU 쪽 사본을 버려 메모리를 아낀다
            Resources.UnloadAsset(asset);
            if (!ok)
            {
                Object.Destroy(tex);
                missing[i] = true;
                return null;
            }
            tex.name = path;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSave;
            textures[i] = tex;
            return tex;
        }

        /// <summary>
        /// 부품을 칸에 맞춰 그린다. px는 논리 1픽셀이 화면 몇 픽셀인지, thickness는 모서리 크기 배율(작은 칸은 얇게).
        /// 그림이 없으면 false.
        /// </summary>
        public static bool Draw(UiPart part, Rect r, float px, float thickness = 1f, float alpha = 1f)
        {
            var tex = Texture(part);
            if (tex == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            r = UiSkin.Snapped(r);
            if (r.width <= 0 || r.height <= 0) return true;
            var info = UiPartTable.Get(part);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (info.Cut.IsZero) GUI.DrawTexture(r, tex);
            else
            {
                float m = px * thickness;
                var d = new UiEdges(info.Draw.Top * m, info.Draw.Right * m, info.Draw.Bottom * m, info.Draw.Left * m);
                m = UiPartTable.Shrink(d, r.width, r.height);
                // 이음매를 정수 픽셀에 맞춘다: 소수 자리에 걸치면 조각 사이에 실금이 보인다.
                float x1 = r.x + Mathf.Round(d.Left * m), x2 = Mathf.Max(x1, r.xMax - Mathf.Round(d.Right * m));
                float y1 = r.y + Mathf.Round(d.Top * m), y2 = Mathf.Max(y1, r.yMax - Mathf.Round(d.Bottom * m));
                float w = tex.width, h = tex.height;
                float u1 = info.Cut.Left / w, u2 = 1f - info.Cut.Right / w;
                float v1 = info.Cut.Top / h, v2 = 1f - info.Cut.Bottom / h; // 위에서부터
                Row(tex, r.x, x1, x2, r.xMax, r.y, y1, u1, u2, 0f, v1);
                Row(tex, r.x, x1, x2, r.xMax, y1, y2, u1, u2, v1, v2);
                Row(tex, r.x, x1, x2, r.xMax, y2, r.yMax, u1, u2, v2, 1f);
            }
            GUI.color = old;
            return true;
        }

        private static void Row(Texture2D tex, float x0, float x1, float x2, float x3, float y0, float y1, float u1, float u2, float v0, float v1)
        {
            if (y1 <= y0) return;
            // 텍스처 좌표는 아래에서부터라 뒤집는다.
            float v = 1f - v1, vh = v1 - v0;
            if (x1 > x0) GUI.DrawTextureWithTexCoords(new Rect(x0, y0, x1 - x0, y1 - y0), tex, new Rect(0f, v, u1, vh));
            if (x2 > x1) GUI.DrawTextureWithTexCoords(new Rect(x1, y0, x2 - x1, y1 - y0), tex, new Rect(u1, v, u2 - u1, vh));
            if (x3 > x2) GUI.DrawTextureWithTexCoords(new Rect(x2, y0, x3 - x2, y1 - y0), tex, new Rect(u2, v, 1f - u2, vh));
        }

        /// <summary>늘리지 않는 그림(깃털·방울 등)을 칸 안에 비율대로 가운데 그린다. faded면 흐리게(아직 못 모은 것).</summary>
        public static bool Icon(UiPart part, Rect box, bool faded = false)
        {
            var tex = Texture(part);
            if (tex == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            float k = Mathf.Min(box.width / tex.width, box.height / tex.height);
            float w = tex.width * k, h = tex.height * k;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, faded ? 0.22f : 1f);
            GUI.DrawTexture(new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.center.y - h / 2), w, h), tex);
            GUI.color = old;
            return true;
        }
    }
}
