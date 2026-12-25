// 역할: 테이밍창에 쓰는 그림을 코드로 한 번 굽는다: 몸짓 방울(길 색마다), 게이지 덩굴(꽃덩굴·가시덩굴), 라비 둘레부터 번지는 밝은 풍경.
// 붙이는 곳: 없음 (보통 C# 클래스). TamingSceneHud가 하나 들고, 창이 닫히면 Release를 부른다.
// 왜 굽나: OnGUI로 휘어진 줄기나 둥근 번짐을 매 프레임 조각조각 그리면 그리기 호출이 너무 많다(작업 규칙 1번).
using UnityEngine;

namespace BrambleSong
{
    public sealed class TamingArt
    {
        private readonly Texture2D[] orbs = new Texture2D[8];
        private Texture2D bloomVine, thornVine, bloomScene;
        private string bloomPath;

        public void Release()
        {
            for (int i = 0; i < orbs.Length; i++) Drop(ref orbs[i]);
            Drop(ref bloomVine);
            Drop(ref thornVine);
            Drop(ref bloomScene);
            bloomPath = null;
        }

        private static void Drop(ref Texture2D tex)
        {
            if (tex != null) Object.Destroy(tex);
            tex = null;
        }

        private static Texture2D Finish(int w, int h, Color32[] px, bool mips)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mips) { wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(mips, true);
            return tex;
        }

        // ---------- 방울 ----------

        private const int OrbPixels = 96;
        /// <summary>방울 그림 가운데 색이 있는 반지름(그림 반지름의 비율). 나머지는 어두운 얇은 테와 여백.</summary>
        public const float OrbFill = 0.88f;

        /// <summary>몸짓 방울: 왼쪽 위에서 빛을 받은 구슬. 키 글자가 읽히게 가운데는 고른 색으로 둔다.</summary>
        public Texture2D Orb(int kind, Color c)
        {
            if (orbs[kind] != null) return orbs[kind];
            var px = new Color32[OrbPixels * OrbPixels];
            for (int j = 0; j < OrbPixels; j++)
                for (int i = 0; i < OrbPixels; i++)
                {
                    float x = (i + 0.5f) / OrbPixels * 2 - 1, y = (j + 0.5f) / OrbPixels * 2 - 1; // y는 위가 +
                    float d = Mathf.Sqrt(x * x + y * y), edge = OrbPixels / 2f;
                    float lx = x + 0.32f, ly = y - 0.4f, shine = Mathf.Clamp01(1 - Mathf.Sqrt(lx * lx + ly * ly) / 0.5f);
                    var col = Color.Lerp(c, c * 0.68f, Mathf.Clamp01((d - 0.45f) / 0.45f));
                    col = Color.Lerp(col, Color.white, 0.85f * shine * shine);
                    col = Color.Lerp(new Color(0.08f, 0.05f, 0.14f), col, Mathf.Clamp01((OrbFill - d) * edge));
                    col.a = Mathf.Clamp01((0.98f - d) * edge);
                    px[j * OrbPixels + i] = col;
                }
            return orbs[kind] = Finish(OrbPixels, OrbPixels, px, true);
        }

        // ---------- 게이지 덩굴 ----------

        public const int VineWidth = 124, VineHeight = 290;

        /// <summary>덩굴 줄기 가운데의 x(그림 왼쪽에서). k는 밑동 0 ~ 끝 1.</summary>
        public static float VineX(float k, bool thorn)
        {
            return VineWidth / 2f + Mathf.Sin(k * 7 + (thorn ? 2 : 0)) * 20 * (0.7f + k * 0.5f);
        }

        /// <summary>줄기 그림. 아래에서 찬 만큼만 잘라 그리면 덩굴이 자라 보인다.</summary>
        public Texture2D Vine(bool thorn)
        {
            if (thorn) return thornVine != null ? thornVine : thornVine = BakeVine(true);
            return bloomVine != null ? bloomVine : bloomVine = BakeVine(false);
        }

        private static Texture2D BakeVine(bool thorn)
        {
            Color rim = new Color32(20, 14, 30, 255), body = thorn ? new Color32(168, 60, 72, 255) : new Color32(95, 174, 78, 255), light = thorn ? new Color32(240, 138, 128, 255) : new Color32(182, 236, 148, 255), spike = new Color32(122, 36, 54, 255);
            var px = new Color32[VineWidth * VineHeight];
            for (int j = 0; j < VineHeight; j++)
            {
                float k = (j + 0.5f) / VineHeight, at = VineX(k, thorn), slope = (VineX(k + 0.01f, thorn) - at) / (0.01f * VineHeight);
                float across = 1 / Mathf.Sqrt(1 + slope * slope); // 비스듬한 곳도 굵기가 같게
                for (int i = 0; i < VineWidth; i++)
                {
                    float dx = i + 0.5f - at, d = Mathf.Abs(dx) * across;
                    float alpha = Mathf.Clamp01(8.5f - d);
                    var col = Color.Lerp(rim, body, Mathf.Clamp01(6f - d));
                    col = Color.Lerp(col, light, Mathf.Clamp01(2.5f - Mathf.Abs(dx * across + 1.2f)));
                    if (thorn && d > 5f)
                    {
                        // 가시: 열 군데, 좌우 번갈아. 뿌리는 넓고 끝은 뾰족하다
                        int n = Mathf.RoundToInt(k * 10);
                        float side = (n & 1) == 0 ? -1 : 1, reach = dx * side - 5, half = 8 * (1 - reach / 23f);
                        float up = Mathf.Abs(j + 0.5f - n / 10f * VineHeight - reach * 0.25f);
                        if (n > 0 && n < 10 && reach > 0 && half > 0 && up < half) { col = spike; alpha = Mathf.Max(alpha, Mathf.Clamp01(half - up)); }
                    }
                    col.a = alpha;
                    px[j * VineWidth + i] = col;
                }
            }
            return Finish(VineWidth, VineHeight, px, false);
        }

        // ---------- 번지는 풍경 ----------

        /// <summary>
        /// 밝은 풍경을 라비 둘레만 남기고 바깥으로 갈수록 투명하게 만든 그림. 편안함이 오르면 이것이 먼저, 전체 그림이 나중에 드러난다.
        /// 창을 열 때 한 번만 만든다. 파일이 없으면 null.
        /// </summary>
        public Texture2D BloomAround(string path)
        {
            if (path == bloomPath) return bloomScene;
            bloomPath = path;
            Drop(ref bloomScene);
            var tex = RhythmSkin.LoadReadable(path);
            if (tex == null) return null;
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            for (int j = 0; j < h; j++)
            {
                float y = ((j + 0.5f) / h - 0.45f) * h / (0.46f * w);
                for (int i = 0; i < w; i++)
                {
                    float x = ((i + 0.5f) / w - 0.5f) / 0.46f, a = Mathf.Clamp01(1.25f * (1 - Mathf.Sqrt(x * x + y * y)));
                    px[j * w + i].a = (byte)(255 * a * a * (3 - 2 * a));
                }
            }
            Object.Destroy(tex);
            return bloomScene = Finish(w, h, px, false);
        }
    }
}
