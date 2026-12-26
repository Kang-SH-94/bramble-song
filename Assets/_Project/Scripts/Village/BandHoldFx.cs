// 역할: 공연에서 길게 누르는 노트의 효과. 누르고 있는 동안 노트 띠를 따라 빛이 흘러내려 누르는 자리로 모이고, 끝까지 누르면 크게 터진다.
// 붙이는 곳: 없음 (정적 도구). BandSceneHud가 노트를 그리기 전(띠의 빛)과 후(누르는 자리)에 부른다.
// 노트를 가리지 않게: 띠 밖의 길은 칠하지 않고, 큰 빛은 판정선 둘레에만 둔다(길 전체를 칠하면 내려오는 노트를 가린다는 지적).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class BandHoldFx
    {
        public static readonly int Look = int.Parse(System.Environment.GetEnvironmentVariable("HOLD") ?? "0");

        /// <summary>누르는 동안 1초에 뿜는 조각 수.</summary>
        public static float BitsPerSecond { get { return Look == 2 ? 26 : Look == 1 ? 12 : 9; } }

        /// <summary>띠 위의 빛. from·to는 띠가 보이는 진행도(0 멀리 ~ 1 판정선).</summary>
        public static void Ribbon(BandRoadArt.Piece ribbon, bool left, float cx, float top, float u, float from, float to, float age, Color col)
        {
            if (Look == 0) return;
            BandRoadArt.Draw(ribbon, cx, top, u, left, RhythmRoad.YAt(from), RhythmRoad.YAt(to), A(Color.Lerp(col, Color.white, 0.5f), 0.45f)); // 누르는 동안 띠가 밝다
            if (Look == 2) return;
            // 빛줄기 세 개가 띠를 타고 판정선으로 내려온다. 조각 다섯으로 나눠 가운데가 밝고 앞뒤가 옅다.
            for (int wave = 0; wave < 3; wave++)
            {
                float at = Mathf.Repeat(age * 1.5f + wave / 3f, 1f);
                for (int i = -2; i <= 2; i++)
                {
                    float p0 = Mathf.Max(from, at + i * 0.024f), p1 = Mathf.Min(to, at + (i + 1) * 0.024f);
                    if (p1 > p0) BandRoadArt.Draw(ribbon, cx, top, u, left, RhythmRoad.YAt(p0), RhythmRoad.YAt(p1), A(Color.white, (1 - Mathf.Abs(i) / 3f) * 0.85f));
                }
            }
        }

        /// <summary>누르는 자리의 빛. done은 얼마나 눌렀는지(0~1), age는 누른 뒤 지난 초.</summary>
        public static void Hold(System.Func<float, Rect> pad, System.Func<float, float> radius, float u, float done, float age, Color col, Color gem)
        {
            if (Look == 0) return;
            var r = pad(0);
            float x = r.center.x, y = r.center.y, breath = 0.5f + 0.5f * Mathf.Sin(age * 9);
            RhythmPaint.Glow(x, y, (130 + 50 * done + 10 * breath) * u, col, 0.75f + 0.2f * done);
            RhythmPaint.Bar(pad(0.12f), A(Color.Lerp(col, Color.white, 0.55f + 0.3f * done), 0.95f));
            if (Look == 3)
            {
                // 자리에서 올라오는 짧은 빛기둥 + 차오르는 테
                RhythmPaint.Beam(x, y + 8 * u, (190 + 90 * done) * u, r.width * 2.1f, 180, Color.Lerp(col, Color.white, 0.35f), 0.75f + 0.15f * breath);
                var bar = pad(0.55f);
                RhythmPaint.Bar(new Rect(bar.x, r.yMax + 12 * u, bar.width, 9 * u), new Color(0, 0, 0, 0.6f));
                RhythmPaint.Bar(new Rect(bar.x, r.yMax + 12 * u, bar.width * Mathf.Max(0.08f, done), 9 * u), Color.Lerp(col, Color.white, 0.4f));
                return;
            }
            // 네모 물결이 노트 모양 그대로 퍼진다
            int waves = Look == 1 ? 2 : 1;
            for (int i = 0; i < waves; i++)
            {
                float k = Mathf.Repeat(age * 2.2f + i * 0.5f, 1f), grow = 0.15f + 0.95f * k;
                UiSkin.RoundLine(pad(grow), radius(grow), Mathf.Max(1, (6 * (1 - k) + 1) * u), A(Color.Lerp(col, Color.white, 0.35f), (1 - k) * 0.9f));
            }
            UiSkin.RoundLine(pad(0.2f), radius(0.2f), Mathf.Max(1, 4 * u), A(gem, 0.5f + 0.5f * done));
        }

        /// <summary>끝까지 눌렀을 때. k는 0~1.</summary>
        public static void Finish(System.Func<float, Rect> pad, System.Func<float, float> radius, float u, float k, Color col, Color gem)
        {
            if (Look == 0) return;
            float f = 1 - k, e = 1 - f * f * f;
            var r = pad(0);
            float x = r.center.x, y = r.center.y;
            RhythmPaint.Glow(x, y, (150 + 170 * e) * u, Color.Lerp(col, Color.white, 0.3f), f);
            RhythmPaint.Beam(x, y + 10 * u, (Look == 3 ? 430 : 300) * u, r.width * (Look == 3 ? 2.3f : 1.7f) * (0.6f + 0.4f * f), 180, Color.Lerp(col, Color.white, 0.5f), f);
            for (int i = 0; i < 3; i++)
            {
                float grow = (0.9f + 0.75f * i) * e;
                UiSkin.RoundLine(pad(grow), radius(grow), Mathf.Max(1, ((8 - 2 * i) * f + 1) * u), A(i == 1 ? gem : i == 2 ? Color.white : col, f));
            }
        }

        private static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    }
}
