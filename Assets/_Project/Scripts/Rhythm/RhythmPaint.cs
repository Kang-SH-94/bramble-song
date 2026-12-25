// 역할: 리듬 화면에서 쓰는 빛·막대 그림을 코드로 한 번 만들어 두고 그린다(둥근 빛, 조명 빛줄기, 누운 그림자, 노트 막대).
// 붙이는 곳: 없음 (정적 도구). BandSceneHud·TamingSceneHud가 OnGUI 안에서 부른다.
// 성능: 텍스처는 처음 쓸 때 한 번만 만들고 GUI.color로 색만 입힌다. 매 프레임 새 메모리를 쓰지 않는다.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class RhythmPaint
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D glow, beam, bar, ring;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { glow = beam = bar = ring = null; } // DontSave 그림은 Unity null 검사로 다시 만든다

        private delegate float Alpha(float x, float y); // x, y는 0~1(왼쪽 위에서)

        private static Texture2D Make(int w, int h, Alpha alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    px[(h - 1 - j) * w + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha((i + 0.5f) / w, (j + 0.5f) / h))));
            tex.SetPixels32(px);
            tex.Apply(false, true); // 다시 읽을 일이 없어 CPU 쪽 복사본은 버린다(메모리)
            return tex;
        }

        public static void Tex(Rect r, Texture tex, Color c)
        {
            if (tex == null || c.a <= 0.004f) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// <summary>둥근 빛. flat은 위아래로 누르는 비율(바닥에 고인 빛은 0.28쯤).</summary>
        public static void Glow(float x, float y, float radius, Color c, float alpha, float flat = 1f)
        {
            if (alpha <= 0.01f) return;
            if (glow == null)
                glow = Make(64, 64, (a, b) =>
                {
                    float d = Mathf.Sqrt((a * 2 - 1) * (a * 2 - 1) + (b * 2 - 1) * (b * 2 - 1));
                    float q = Mathf.Clamp01(1 - d);
                    return q * q * (0.55f + 0.45f * q);
                });
            c.a = Mathf.Clamp01(alpha);
            Tex(new Rect(x - radius, y - radius * flat, radius * 2, radius * 2 * flat), glow, c);
        }

        /// <summary>위에서 내리는 조명 빛줄기. (x, y)가 빛이 나오는 자리, angle은 기울기(도, 0 = 똑바로 아래).</summary>
        public static void Beam(float x, float y, float length, float width, float angle, Color c, float alpha)
        {
            if (alpha <= 0.01f) return;
            if (beam == null)
                beam = Make(96, 192, (a, b) =>
                {
                    float half = 0.03f + 0.47f * b, d = Mathf.Abs(a - 0.5f) / half;
                    float side = Mathf.Clamp01(1 - d);
                    return side * side * (3 - 2 * side) * (1 - b) * 0.75f;
                });
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, new Vector2(x, y));
            c.a = Mathf.Clamp01(alpha);
            Tex(new Rect(x - width / 2, y, width, length), beam, c);
            GUI.matrix = old;
        }

        /// <summary>땅 위로 번지는 고리. flat은 위아래로 누르는 비율(땅에 누운 고리는 0.3쯤).</summary>
        public static void Ring(float x, float y, float radius, Color c, float alpha, float flat = 1f)
        {
            if (alpha <= 0.01f) return;
            if (ring == null)
                ring = Make(256, 256, (a, b) =>
                {
                    // 바깥 끝 바로 안쪽이 가장 밝고 안으로 갈수록 옅어진다(물결처럼)
                    float d = Mathf.Sqrt((a * 2 - 1) * (a * 2 - 1) + (b * 2 - 1) * (b * 2 - 1));
                    if (d > 1) return 0;
                    return d > 0.95f ? (1 - d) / 0.05f : Mathf.Clamp01((d - 0.72f) / 0.23f) * Mathf.Clamp01((d - 0.72f) / 0.23f);
                });
            c.a = Mathf.Clamp01(alpha);
            Tex(new Rect(x - radius, y - radius * flat, radius * 2, radius * 2 * flat), ring, c);
        }

        private const int BarW = 150, BarH = 41; // 노트 칸 비율(RhythmRoad: 178 × 0.84 대 41)과 같다

        /// <summary>
        /// 노트 막대(둥근 네모): 위가 밝고 아래가 어둡다. 굵은 테와 가운데 무늬는 없다(테가 도드라지고 무늬가 밖으로 나와 보인다는 지적).
        /// 길마다 색이 달라 색을 구워 둔다: 흰 그림에 색을 곱하면 위쪽을 색보다 밝게 만들 수 없다.
        /// </summary>
        public static Texture2D MakeNote(Color c)
        {
            var tex = new Texture2D(BarW, BarH, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[BarW * BarH];
            for (int j = 0; j < BarH; j++)
                for (int i = 0; i < BarW; i++)
                {
                    float v = (j + 0.5f) / BarH;
                    var col = v < 0.45f ? Color.Lerp(Color.Lerp(c, Color.white, 0.45f), c, v / 0.45f) : Color.Lerp(c, c * 0.72f, (v - 0.45f) / 0.55f);
                    // 가운데 짧은 흰 줄: 멀리서도 노트 가운데가 보이게
                    float line = RoundCoverage(i + 0.5f - BarW / 2f, j + 0.5f - BarH * 0.5f, BarW * 0.15f, BarH * 0.07f, BarH * 0.07f);
                    col = Color.Lerp(col, Color.white, 0.85f * line);
                    col.a = RoundCoverage(i + 0.5f - BarW / 2f, j + 0.5f - BarH / 2f, BarW / 2f, BarH / 2f, BarH * 0.42f);
                    px[(BarH - 1 - j) * BarW + i] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>노트와 같은 모양의 흰 막대(그림자·맞힘 빛).</summary>
        public static void Bar(Rect r, Color c)
        {
            if (bar == null) bar = Make(BarW, BarH, (a, b) => RoundCoverage((a - 0.5f) * BarW, (b - 0.5f) * BarH, BarW / 2f, BarH / 2f, BarH * 0.42f));
            Tex(r, bar, c);
        }

        /// <summary>가운데가 (0,0)인 둥근 네모가 이 픽셀을 덮는 정도(0~1).</summary>
        private static float RoundCoverage(float x, float y, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Max(0, Mathf.Abs(x) - (halfW - radius)), qy = Mathf.Max(0, Mathf.Abs(y) - (halfH - radius));
            return Mathf.Clamp01(radius - Mathf.Sqrt(qx * qx + qy * qy) + 0.5f);
        }
    }
}
