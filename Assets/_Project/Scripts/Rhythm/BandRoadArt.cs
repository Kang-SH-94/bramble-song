// 역할: 공연창 "누운 길" 그림을 굽는다. 어두운 바닥·칸 줄·난간·아래 모서리 장식을 원근에 맞춰 한 장으로, 길게 누르는 띠·누름 빛·게이지 빛은 칸마다 한 장으로.
// 붙이는 곳: 없음 (보통 C# 클래스). BandSceneHud가 하나 들고 공연을 시작할 때 Build, 끝나면 Release를 부른다.
// 왜 굽나: OnGUI는 비스듬한 그림을 못 그린다(네모만 된다). 매 프레임 가는 가로줄 수백 개로 흉내 내면 그리기 호출이 너무 많다.
//     길은 움직이지 않으니 공연마다 한 번만 만들고, 매 프레임은 그림 몇 장만 그린다(작업 규칙 1번: 성능).
// 좌우가 같아 오른쪽 반만 만들고 왼쪽은 뒤집어 그린다(메모리 절반).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class BandRoadArt
    {
        /// <summary>구운 조각 하나와 놓일 자리(설계 픽셀, x는 길 가운데에서의 거리).</summary>
        public sealed class Piece
        {
            public Texture2D Texture;
            public float X0, X1, Y0, Y1;
        }

        private const float RoadBottom = RhythmRoad.DesignHeight;
        private const float CornerHeight = 330, CornerDrop = 4, CornerInset = 6;
        /// <summary>길게 누르는 띠 너비(칸의 비율).</summary>
        private const float RibbonFill = 0.56f;
        /// <summary>띠·빛은 부드러운 그림이라 반 크기로 구워도 티가 안 난다(메모리 1/4).</summary>
        private const float SoftScale = 0.5f;
        /// <summary>난간 그림이 화면 아래 끝까지 이어지는 진행 범위(-0.02 ~ 1.15).</summary>
        private const float RailStart = 0.02f, RailSpan = 1.17f;

        /// <summary>칸 줄·난간·모서리 장식. 바탕은 투명도를 바꿀 수 있게 따로 그린다(DrawRoad).</summary>
        public Piece Road { get; private set; }
        /// <summary>길 바탕: 먼 쪽이 옅은 것과 전체가 진한 것(흰 그림에 바탕색을 칠해 그린다). 투명도를 바꿀 때 큰 그림을 다시 굽지 않으려고 둘로 나눴다.</summary>
        private Piece floor, solid;
        /// <summary>오른쪽 반의 칸마다(가운데에서 바깥 차례).</summary>
        public Piece[] Ribbons { get; private set; }
        public Piece[] PressGlows { get; private set; }
        public Piece Gauge { get; private set; }
        /// <summary>난간 위를 흐르는 윤기(난간 폭의 흰 띠). 박자에 맞춰 일부만 잘라 그린다.</summary>
        public Piece Shine { get; private set; }

        private RhythmSkin builtSkin;
        private int builtKeys;
        private float builtScale;
        private bool builtCorners;

        /// <summary>
        /// 같은 테두리·키 수·크기면 아무것도 하지 않는다. scale = 화면 높이 / 1080.
        /// corners를 끄면 아래 모서리 장식을 뺀다(보스전·폭풍 공연은 그 자리에 다른 칸이 있다).
        /// </summary>
        public void Build(RhythmSkin skin, int keys, float scale, bool corners)
        {
            scale = Mathf.Clamp(Mathf.Ceil(scale * 8 - 0.05f) / 8, 0.25f, 1.5f); // 무대 창의 작은 미리 보기도 같은 코드로 굽는다. 4K에서도 2048을 넘지 않게, 창 크기를 끌 때 매번 다시 굽지 않게
            if (Road != null && Road.Texture != null && skin == builtSkin && keys == builtKeys && scale == builtScale && corners == builtCorners) return;
            Release();
            builtSkin = skin;
            builtKeys = keys;
            builtScale = scale;
            builtCorners = corners;
            Road = BakeRoad(skin, keys, scale, corners);
            floor = BakeStrip(0, RhythmRoad.HalfWidth(keys) + 1, 2, RhythmRoad.TopY, RoadBottom, RhythmRoad.FloorAlphaAtY);
            solid = BakeStrip(0, RhythmRoad.HalfWidth(keys) + 1, 2, RhythmRoad.TopY, RoadBottom, false);
            int half = keys / 2;
            Ribbons = new Piece[half];
            PressGlows = new Piece[half];
            for (int i = 0; i < half; i++)
            {
                float at = RhythmRoad.LaneOffset(keys, half + i), lane = RhythmRoad.LaneWidth(keys);
                Ribbons[i] = BakeStrip(at, lane * RibbonFill / 2, 5, RhythmRoad.TopY, RhythmRoad.JudgeY, false);
                PressGlows[i] = BakeStrip(at, lane / 2, 2, RhythmRoad.YAt(0.82f), RhythmRoad.JudgeY, true);
            }
            Gauge = BakeStrip(RhythmRoad.HalfWidth(keys), 2.5f, 12, RhythmRoad.TopY, RoadBottom, false);
            Shine = BakeStrip(RhythmRoad.HalfWidth(keys) + RhythmRoad.RailWidth / 2, RhythmRoad.RailWidth / 2 - 6, 4, RhythmRoad.TopY, RoadBottom, false);
        }

        public void Release()
        {
            Drop(Road);
            Drop(floor);
            Drop(solid);
            Drop(Gauge);
            Drop(Shine);
            if (Ribbons != null) foreach (var p in Ribbons) Drop(p);
            if (PressGlows != null) foreach (var p in PressGlows) Drop(p);
            Road = floor = solid = Gauge = Shine = null;
            Ribbons = PressGlows = null;
        }

        private static void Drop(Piece p) { if (p != null && p.Texture != null) Object.Destroy(p.Texture); }

        /// <summary>노트 길 전체(바탕 + 줄·난간)를 그린다. clear = 바탕 투명도(0~100, 0이면 뒤가 안 비침). 난간과 노트는 투명해지지 않는다.</summary>
        public void DrawRoad(float centerX, float top, float u, int clear)
        {
            if (Road == null) return;
            var color = builtSkin.Floor;
            for (int side = 0; side < 2; side++)
            {
                color.a = RhythmRoad.FloorLayer(clear);
                Draw(floor, centerX, top, u, side == 0, RhythmRoad.TopY, RoadBottom, color);
                color.a = RhythmRoad.SolidLayer(clear);
                Draw(solid, centerX, top, u, side == 0, RhythmRoad.TopY, RoadBottom, color);
                Draw(Road, centerX, top, u, side == 0, RhythmRoad.TopY, RoadBottom, Color.white);
            }
        }

        /// <summary>
        /// 조각을 그린다. centerX·top은 화면 픽셀(길 가운데, 화면 위 끝), u는 설계 1픽셀의 화면 크기. fromY~toY만 잘라 그린다(설계 픽셀).
        /// </summary>
        public static void Draw(Piece p, float centerX, float top, float u, bool left, float fromY, float toY, Color c)
        {
            if (p == null || p.Texture == null || c.a <= 0.004f) return;
            fromY = Mathf.Max(fromY, p.Y0);
            toY = Mathf.Min(toY, p.Y1);
            if (toY <= fromY) return;
            float v1 = 1 - (fromY - p.Y0) / (p.Y1 - p.Y0), v0 = 1 - (toY - p.Y0) / (p.Y1 - p.Y0); // 텍스처는 아래가 0
            float w = (p.X1 - p.X0) * u;
            var dst = new Rect(left ? centerX - p.X1 * u : centerX + p.X0 * u, top + fromY * u, w, (toY - fromY) * u);
            var uv = left ? new Rect(1, v0, -1, v1 - v0) : new Rect(0, v0, 1, v1 - v0);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(dst, p.Texture, uv);
            GUI.color = old;
        }

        // ---------- 굽기 ----------

        /// <summary>칸을 따라 원근으로 좁아지는 흰 띠. glow면 아래가 진하고 위로 사라진다.</summary>
        private static Piece BakeStrip(float offset, float half, float soft, float y0, float y1, bool glow)
        {
            return BakeStrip(offset, half, soft, y0, y1, y => { float row = glow ? (y - y0) / (y1 - y0) : 1f; return row * row; });
        }

        /// <summary>rowAlpha = 높이(설계 픽셀)마다의 진하기.</summary>
        private static Piece BakeStrip(float offset, float half, float soft, float y0, float y1, System.Func<float, float> rowAlpha)
        {
            float kTop = RhythmRoad.ScaleAtY(y0), kBottom = RhythmRoad.ScaleAtY(y1), pad = soft + 2;
            var p = new Piece { Y0 = y0, Y1 = y1, X0 = Mathf.Max(0, (offset - half) * Mathf.Min(kTop, kBottom) - pad), X1 = (offset + half) * kBottom + pad };
            int w = Mathf.CeilToInt((p.X1 - p.X0) * SoftScale), h = Mathf.CeilToInt((y1 - y0) * SoftScale);
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                float y = y0 + (j + 0.5f) / h * (y1 - y0), k = RhythmRoad.ScaleAtY(y);
                float row = rowAlpha(y);
                for (int i = 0; i < w; i++)
                {
                    float x = p.X0 + (i + 0.5f) / w * (p.X1 - p.X0);
                    float outside = Mathf.Abs(x - offset * k) - half * k;
                    float a = outside <= 0 ? 1f : 1f - outside / (soft * Mathf.Max(0.4f, k));
                    a = Mathf.Clamp01(a);
                    if (outside > 0) a *= a * 0.7f; // 가장자리 밖은 옅게 번진다
                    px[(h - 1 - j) * w + i] = new Color32(255, 255, 255, (byte)(255 * a * row));
                }
            }
            p.Texture = Upload(px, w, h);
            return p;
        }

        private static Texture2D Upload(Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>읽을 수 있는 그림 한 장(굽는 동안만 쥔다).</summary>
        private struct Image
        {
            public Color32[] Px;
            public int W, H;

            public static Image Load(string path)
            {
                var tex = RhythmSkin.LoadReadable(path);
                if (tex == null) return new Image();
                var im = new Image { Px = tex.GetPixels32(), W = tex.width, H = tex.height };
                Object.Destroy(tex);
                return im;
            }

            /// <summary>(u, v)는 0~1(왼쪽 위에서), du·dv는 한 픽셀이 덮는 크기. 멀리 작게 그릴 때 자글거리지 않게 여러 점을 평균 낸다.</summary>
            public Color Sample(float u, float v, float du, float dv)
            {
                int nx = Mathf.Clamp(Mathf.CeilToInt(du * W), 1, 6), ny = Mathf.Clamp(Mathf.CeilToInt(dv * H), 1, 6);
                float r = 0, g = 0, b = 0, a = 0;
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        var c = Point(u + ((i + 0.5f) / nx - 0.5f) * du, v + ((j + 0.5f) / ny - 0.5f) * dv);
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                    }
                return a <= 0.001f ? Color.clear : new Color(r / a, g / a, b / a, a / (nx * ny));
            }

            private Color Point(float u, float v)
            {
                float x = u * W - 0.5f, y = (1 - v) * H - 0.5f;
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                return Color.Lerp(Color.Lerp(At(x0, y0), At(x0 + 1, y0), x - x0), Color.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), x - x0), y - y0);
            }

            private Color At(int x, int y) { return Px[Mathf.Clamp(y, 0, H - 1) * W + Mathf.Clamp(x, 0, W - 1)]; }
        }

        private static void Over(ref Color dst, Color src, float alpha)
        {
            float a = src.a * alpha, outA = a + dst.a * (1 - a);
            if (outA <= 0.0001f) return;
            float s = a / outA;
            dst = new Color(Mathf.Lerp(dst.r, src.r, s), Mathf.Lerp(dst.g, src.g, s), Mathf.Lerp(dst.b, src.b, s), outA);
        }

        private static Piece BakeRoad(RhythmSkin skin, int keys, float scale, bool corners)
        {
            var rail = Image.Load(skin.RailPath);
            var corner = corners ? Image.Load(skin.CornerPath) : new Image();
            float half = RhythmRoad.HalfWidth(keys), outer = RhythmRoad.OuterHalf(keys), lane = RhythmRoad.LaneWidth(keys);
            float bottomK = RhythmRoad.ScaleAtY(RoadBottom), shadow = 16;
            float cornerW = corner.Px != null ? CornerHeight * corner.W / corner.H : 0;
            float cornerX = outer * bottomK - CornerInset;
            var p = new Piece { X0 = 0, X1 = Mathf.Max(outer * bottomK + shadow, cornerX + cornerW), Y0 = RhythmRoad.TopY, Y1 = RoadBottom };
            int w = Mathf.Min(2048, Mathf.CeilToInt(p.X1 * scale)), h = Mathf.CeilToInt((p.Y1 - p.Y0) * scale);
            float step = 1f / scale;
            var px = new Color32[w * h];
            // 칸 사이 줄 자리(오른쪽 반). 4키는 한가운데에도 줄이 있고, 6·8키는 한가운데가 두 손 틈이다.
            int inner = keys / 2;
            var lines = new float[inner];
            for (int i = 0; i < inner; i++) lines[i] = RhythmRoad.LaneOffset(keys, inner + i) - lane / 2;
            var white = Color.white;
            for (int j = 0; j < h; j++)
            {
                float y = p.Y0 + (j + 0.5f) * step, k = RhythmRoad.ScaleAtY(y);
                float railL = half * k, railR = outer * k, t = (y - p.Y0) / (p.Y1 - p.Y0);
                float at = (RhythmRoad.ProgressAtY(y) + RailStart) / RailSpan * skin.Repeat, atNext = (RhythmRoad.ProgressAtY(y + step) + RailStart) / RailSpan * skin.Repeat;
                int n = Mathf.FloorToInt(at);
                float rv = at - n;
                if (skin.Flip && (n & 1) != 0) rv = 1 - rv;
                float shade = Mathf.Lerp(0.45f, 0, t * 1.4f); // 먼 쪽 난간은 어둡게: 노트가 나타나는 자리로 눈이 끌려가지 않게
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) * step;
                    var c = Color.clear;
                    if (x < railL + 1)
                    {
                        for (int q = 0; q < inner; q++)
                        {
                            float d = Mathf.Abs(x - lines[q] * k) - 0.75f;
                            if (d < step) Over(ref c, white, 0.12f * Mathf.Clamp01(1 - d / step));
                        }
                        if (keys > 4 && x < lines[0] * k) Over(ref c, Color.black, 0.45f); // 두 손 사이 틈
                    }
                    else if (x > railR && x < railR + shadow * k) c = new Color(0.02f, 0.02f, 0.06f, 0.5f * (1 - (x - railR) / (shadow * k)));
                    if (cornerW > 0)
                    {
                        // 모서리 장식: 난간 바깥 선의 기울기를 따라 기울여 붙인다(그림은 오른쪽 끝이 난간에 닿게 그려져 있어 뒤집어 읽는다)
                        float dy = y - (RoadBottom + CornerDrop), cx = x - (cornerX + dy * outer / (RhythmRoad.JudgeY - RhythmRoad.VanishY));
                        float cu = 1 - cx / cornerW, cv = 1 + dy / CornerHeight;
                        if (cu > 0 && cu < 1 && cv > 0 && cv < 1) Over(ref c, corner.Sample(cu, cv, step / cornerW, step / CornerHeight), 1);
                    }
                    if (rail.Px != null && x > railL - step && x < railR + step)
                    {
                        float edge = Mathf.Clamp01((x - railL) / step + 0.5f) * Mathf.Clamp01((railR - x) / step + 0.5f);
                        var rc = rail.Sample(Mathf.Clamp01((x - railL) / (railR - railL)), rv, step / (railR - railL), Mathf.Abs(atNext - at));
                        rc = Color.Lerp(rc, new Color(0.03f, 0.03f, 0.1f, rc.a), Mathf.Max(0, shade));
                        Over(ref c, rc, edge);
                    }
                    px[(h - 1 - j) * w + i] = c;
                }
            }
            p.Texture = Upload(px, w, h);
            return p;
        }
    }
}
