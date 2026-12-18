// 역할: 테이밍 결과 창에서 루미(색 다른 변종)의 큰 그림 털빛을 바꾸는 규칙(엔진 없는 규칙 코드).
//       어느 픽셀을 바꾸는지, 무슨 색으로 바꾸는지, 언제 아래→위로 바뀌는지를 정한다.
// 붙이는 곳: 없음. Art/RabiPortrait(바꾼 그림 만들기)와 Calming/TameResultWindow(연출 시각)가 부른다.
// 왜: 사용자 12-19 "루미 색이 바뀌는 연출은 테이밍할 때 덤불에 가려 안 보이니 결과 창에서", 승인 시안 lumi-result.
//     원칙(사용자 12-17): 몸 바탕(밝고 채도 낮은 털)만 바꾸고 특징 색(눈·코·볼·무늬)은 그대로 둔다.
//     색(사용자 12-19 답 3번): 금빛·장밋빛·복숭아빛·하늘빛 중 원래 털과 가장 먼 색(시안 mockups/star-grove/lumi-colors.png 3번 줄).
using System;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class LumiPortraitRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 결과 창 그림은 보통 색 그대로이고 "루미" 표만 붙는다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>털빛이 바뀌기 시작하는 때(결과 창 연 뒤 초). 그림이 다 튀어나온 뒤(LabiAt 0.5 + 0.45).</summary>
        public const double WipeAt = 1.1;
        /// <summary>아래에서 위까지 다 바뀌는 데 걸리는 초.</summary>
        public const double WipeSeconds = 0.7;
        /// <summary>다 바뀐 뒤 오로라 띠가 짙어지는 데 걸리는 초.</summary>
        public const double BandFadeSeconds = 0.4;

        /// <summary>
        /// 몸 바탕 찾기 결과. 0 이상이면 그 색상 칸(HueBins 중 하나, 주황 여우·갈색 곰처럼 색 있는 털),
        /// LightNeutral = 밝고 채도 낮은 털(흰 쥐·토끼), DarkNeutral = 채도 낮은 털 전체(회색 늑대·매·돌 등딱지).
        /// </summary>
        public const int LightNeutral = -1, DarkNeutral = -2;
        /// <summary>색상(0~1)을 나누는 칸 수. 가장 많은 칸 ±1칸이 몸 바탕 후보.</summary>
        public const int HueBins = 24;
        /// <summary>색 있는 털로 바꿀 때 가운데 칸에서 몇 칸까지 같은 털로 볼지.</summary>
        public const double HueReach = 2.0;
        // 픽셀 나누기 기준(HSV). 어두운 선·눈(V 0.25 이하)은 언제나 그대로 둔다.
        public const double LineValue = 0.25;
        public const double NeutralSaturation = 0.3;
        public const double LightValue = 0.55;
        /// <summary>색 있는 털 갈래에서 이보다 채도 낮은 픽셀은 털이 아니다(흰 배·회색 그림자).</summary>
        public const double MinBandSaturation = 0.15;

        /// <summary>루미 털빛 후보(색상 0~1, 채도). 사용자 12-19 답 3번: 따뜻한 색(금빛·장밋빛·복숭아빛) + 하늘빛.</summary>
        public const int PaletteCount = 4;
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly double[] paletteHue = { 0.115, 0.96, 0.06, 0.57 };   // 금빛, 장밋빛, 복숭아빛, 하늘빛
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly double[] paletteSat = { 0.78, 0.55, 0.6, 0.55 };

        /// <summary>
        /// 몸 바탕(FindBody 결과)에 맞는 루미 색 번호. 색 있는 털이면 원래 털 색과 색상이 가장 먼 후보를 고르고
        /// (주황 여우 → 하늘빛, 털빛이 바뀐 게 확실히 보이게), 흰·회색 털이면 종 이름으로 정한다(같은 종은 늘 같은 색).
        /// </summary>
        public static int ColorIndexFor(string speciesId, int body)
        {
            if (body >= 0)
            {
                double hue = (body + 0.5) / HueBins;
                int best = 0; double bestDist = -1;
                for (int i = 0; i < PaletteCount; i++)
                {
                    double d = Math.Abs(paletteHue[i] - hue);
                    d = Math.Min(d, 1 - d);
                    if (d > bestDist) { bestDist = d; best = i; }
                }
                return best;
            }
            int sum = 0;
            if (speciesId != null) for (int i = 0; i < speciesId.Length; i++) sum += speciesId[i];
            return sum % PaletteCount;
        }

        /// <summary>테스트용: 색 번호의 색상(0~1).</summary>
        public static double PaletteHue(int index) { return paletteHue[index]; }

        /// <summary>털빛이 아래에서 몇만큼(0~1) 바뀌었는지. now는 결과 창 연 뒤 초.</summary>
        public static double Wipe(double now)
        {
            if (now <= WipeAt) return 0;
            return Math.Min(1.0, (now - WipeAt) / WipeSeconds);
        }

        /// <summary>오로라 띠 짙기 0~1(털빛이 다 바뀐 뒤 천천히).</summary>
        public static double Band(double now)
        {
            double start = WipeAt + WipeSeconds;
            if (now <= start) return 0;
            return Math.Min(1.0, (now - start) / BandFadeSeconds);
        }

        /// <summary>
        /// 그림 전체(RGBA 4바이트씩, 아래 줄부터든 위 줄부터든 상관없음)에서 몸 바탕 갈래를 고른다.
        /// 왜: 털 색이 종마다 다르다(흰 쥐, 주황 여우, 회색 늑대). 가장 넓은 갈래가 몸 바탕이고,
        ///     코·볼·무늬 같은 특징 색은 좁아서 뽑히지 않는다(사용자 12-17 "몸 바탕만, 특징 색 유지").
        /// </summary>
        public static int FindBody(byte[] rgba)
        {
            var hist = new int[HueBins];
            int light = 0, dark = 0;
            for (int i = 0; i + 3 < rgba.Length; i += 4)
            {
                if (rgba[i + 3] < 128) continue; // 거의 투명한 번짐은 세지 않는다
                double h, s, v;
                ToHsv(rgba[i], rgba[i + 1], rgba[i + 2], out h, out s, out v);
                if (v <= LineValue) continue;
                if (s < NeutralSaturation) { if (v > LightValue) light++; else dark++; }
                else hist[BinOf(h)]++;
            }
            int best = 0, bestCount = -1;
            for (int b = 0; b < HueBins; b++)
            {
                int c = hist[(b + HueBins - 1) % HueBins] + hist[b] + hist[(b + 1) % HueBins];
                if (c > bestCount) { bestCount = c; best = b; }
            }
            // 가장 넓은 갈래가 몸 바탕(색 있는 털 / 밝은 흰 털 / 회색 털). 시안 비교로 맞춘 기준(mockups/star-grove/lumi-fur).
            if (bestCount >= light && bestCount >= dark) return best;
            return light >= dark ? LightNeutral : DarkNeutral;
        }

        /// <summary>body 갈래(FindBody 결과)에서 이 픽셀이 바꿀 털인지. 어두운 선·눈은 늘 아니다.</summary>
        public static bool IsBody(byte r, byte g, byte b, int body)
        {
            double h, s, v;
            ToHsv(r, g, b, out h, out s, out v);
            if (v <= LineValue) return false;
            if (body == LightNeutral) return v > LightValue && s < NeutralSaturation;
            if (body == DarkNeutral) return s < NeutralSaturation;
            if (s < MinBandSaturation) return false;
            double d = Math.Abs(h * HueBins - (body + 0.5));
            d = Math.Min(d, HueBins - d);
            return d <= HueReach;
        }

        /// <summary>
        /// 털 한 픽셀의 루미 색(color = 색 번호). 밝기 차례(그늘·결)는 그대로 살리고, 어두운 털도 색이 보이게 밝기를 0.3~0.9로 올린다.
        /// </summary>
        public static void LumiColor(byte r, byte g, byte b, int color, out byte nr, out byte ng, out byte nb)
        {
            double h, l, s;
            ToHls(r / 255.0, g / 255.0, b / 255.0, out h, out l, out s);
            int c = ((color % PaletteCount) + PaletteCount) % PaletteCount;
            double rr, gg, bb;
            FromHls(paletteHue[c], Math.Min(0.9, 0.3 + 0.65 * l), paletteSat[c], out rr, out gg, out bb);
            nr = ToByte(rr); ng = ToByte(gg); nb = ToByte(bb);
        }

        /// <summary>그림 전체를 제자리에서 루미 색으로 바꾼다(결과 창에서 한 번). 바꾼 픽셀 수를 돌려준다.</summary>
        public static int RecolorAll(byte[] rgba, string speciesId)
        {
            int body = FindBody(rgba), changed = 0;
            int color = ColorIndexFor(speciesId, body);
            for (int i = 0; i + 3 < rgba.Length; i += 4)
            {
                if (rgba[i + 3] == 0) continue;
                byte r = rgba[i], g = rgba[i + 1], b = rgba[i + 2];
                if (!IsBody(r, g, b, body)) continue;
                LumiColor(r, g, b, color, out rgba[i], out rgba[i + 1], out rgba[i + 2]);
                changed++;
            }
            return changed;
        }

        private static int BinOf(double h) { return ((int)(h * HueBins) % HueBins + HueBins) % HueBins; }

        // HSV: 밝기 V = 가장 큰 값, 채도 S = (최대-최소)/최대. 색상 H는 0~1.
        private static void ToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            v = max / 255.0;
            s = max == 0 ? 0 : (max - min) / (double)max;
            if (max == min) { h = 0; return; }
            double d = max - min;
            if (max == r) h = (g - b) / d;
            else if (max == g) h = 2 + (b - r) / d;
            else h = 4 + (r - g) / d;
            h /= 6;
            h -= Math.Floor(h);
        }

        private static byte ToByte(double v) { return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 255))); }

        // Python colorsys와 같은 HLS 변환(시안과 같은 결과가 나오게).
        private static void ToHls(double r, double g, double b, out double h, out double l, out double s)
        {
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2;
            if (max == min) { h = 0; s = 0; return; }
            double d = max - min;
            s = l <= 0.5 ? d / (max + min) : d / (2 - max - min);
            double rc = (max - r) / d, gc = (max - g) / d, bc = (max - b) / d;
            if (r == max) h = bc - gc;
            else if (g == max) h = 2 + rc - bc;
            else h = 4 + gc - rc;
            h = h / 6;
            h -= Math.Floor(h);
        }

        private static void FromHls(double h, double l, double s, out double r, out double g, out double b)
        {
            if (s == 0) { r = g = b = l; return; }
            double m2 = l <= 0.5 ? l * (1 + s) : l + s - l * s;
            double m1 = 2 * l - m2;
            r = V(m1, m2, h + 1.0 / 3); g = V(m1, m2, h); b = V(m1, m2, h - 1.0 / 3);
        }

        private static double V(double m1, double m2, double hue)
        {
            hue -= Math.Floor(hue);
            if (hue < 1.0 / 6) return m1 + (m2 - m1) * hue * 6;
            if (hue < 0.5) return m2;
            if (hue < 2.0 / 3) return m1 + (m2 - m1) * (2.0 / 3 - hue) * 6;
            return m1;
        }
    }
}
