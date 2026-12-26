// 역할: 음높이 따라가기의 길(비스듬히 이어진 띠)을 노래마다 한 번 그림으로 만든다. 바탕 띠와, 부른 만큼 색칠하는 띠 두 장.
// 붙이는 곳: 없음(평범한 클래스). TodaySongStage가 화면을 열 때 만들고 닫을 때 버린다.
// 왜 그림으로 굽나: OnGUI에는 굵은 곡선을 긋는 함수가 없다. 매 프레임 조각을 늘어놓으면 가장자리가 울퉁불퉁하고 그리기 호출이 는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class SingPathTexture
    {
        /// <summary>그림 한 칸이 논리 픽셀의 몇 분의 1인지(1080p에서 한 픽셀씩 맞는다).</summary>
        private const int Fine = 2;
        public const float BandHalf = 18.5f; // 띠 굵기의 절반(논리 픽셀)
        private const float EdgeWidth = 2.5f, FillInset = 3.5f, EndBeats = 0.65f;

        public Texture2D Band { get; private set; }
        public Texture2D Fill { get; private set; }

        public static float LaneY(double lane, UiRect play) { return play.Bottom - 38 - (float)lane * (play.H - 76) / (SingPitchGame.LaneCount - 1); }

        public void Build(SingPitchGame game, UiRect play, TodaySongColors colors)
        {
            Release();
            int w = play.W * Fine, h = play.H * Fine;
            double beats = game.Song.Beats;
            var ys = new float[w];
            for (int x = 0; x < w; x++) ys[x] = (LaneY(game.HeightAt((x + 0.5) / w * beats), play) - play.Y) * Fine;
            int from = (int)(EndBeats / beats * w), to = w - 1 - from;
            float half = BandHalf * Fine, outer = half + EdgeWidth * Fine, fill = half - FillInset * Fine;
            int reach = Mathf.CeilToInt(outer) + 1;
            var band = new Color32[w * h];
            var paint = new Color32[w * h];
            Color32 paper = new Color32(255, 250, 240, 255), edge = colors.Deep;
            for (int x = 0; x < w; x++)
            {
                int a = Mathf.Max(from, x - reach), b = Mathf.Min(to, x + reach);
                if (a > b) continue;
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = a; i <= b; i += 2) { lo = Mathf.Min(lo, ys[i]); hi = Mathf.Max(hi, ys[i]); }
                int y0 = Mathf.Max(0, (int)(lo - reach)), y1 = Mathf.Min(h - 1, (int)(hi + reach));
                for (int y = y0; y <= y1; y++)
                {
                    float best = float.MaxValue;
                    for (int i = a; i <= b; i += 2)
                    {
                        float dx = i - x, dy = ys[i] - y;
                        float d = dx * dx + dy * dy;
                        if (d < best) best = d;
                    }
                    best = Mathf.Sqrt(best);
                    if (best > outer + 1) continue;
                    int at = (h - 1 - y) * w + x; // 텍스처는 아래줄부터
                    var c = Color32.Lerp(edge, paper, Mathf.Clamp01(half - best + 0.5f));
                    c.a = (byte)(255 * Mathf.Clamp01(outer - best + 0.5f));
                    band[at] = c;
                    paint[at] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(fill - best + 0.5f)));
                }
            }
            Band = Make(w, h, band);
            Fill = Make(w, h, paint);
        }

        private static Texture2D Make(int w, int h, Color32[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        public void Release()
        {
            if (Band != null) Object.Destroy(Band);
            if (Fill != null) Object.Destroy(Fill);
            Band = Fill = null;
        }
    }
}
