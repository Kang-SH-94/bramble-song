// 역할: 공연에서 길게 누르는 노트의 효과("꽃 분수"). 누르는 동안 누르는 자리가 빛나며 네모 물결이 퍼지고, 끝까지 누르면 크게 터진다.
//       솟는 꽃과 별은 BandSceneHud.Step이 RhythmBits로 뿜는다(여기 숫자를 쓴다).
// 붙이는 곳: 없음 (정적 도구). BandSceneHud가 노트를 그리기 전(띠)과 후(누르는 자리)에 부른다.
// 노트를 가리지 않게: 길을 칠하지 않고, 큰 빛은 판정선 둘레에만 둔다(길 전체를 칠하면 내려오는 노트를 가린다).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class BandHoldFx
    {
        /// <summary>누르는 동안 1초에 꽃을 뿜는 횟수(한 번에 둘).</summary>
        public const float SpraysPerSecond = 26f;
        public const int SprayBits = 2, FinishBits = 20;
        /// <summary>끝까지 눌렀을 때 터지는 빛의 길이(초).</summary>
        public const float FinishSeconds = 0.5f;

        /// <summary>누르는 동안 노트 띠를 밝힌다. from·to는 띠가 보이는 진행도(0 멀리 ~ 1 판정선).</summary>
        public static void Ribbon(BandRoadArt.Piece ribbon, bool left, float cx, float top, float u, float from, float to, Color col)
        {
            BandRoadArt.Draw(ribbon, cx, top, u, left, RhythmRoad.YAt(from), RhythmRoad.YAt(to), Fade(Color.Lerp(col, Color.white, 0.5f), 0.45f));
        }

        /// <summary>누르는 자리의 빛. pad는 누르는 자리, done은 얼마나 눌렀는지(0~1), age는 누른 뒤 지난 초. fx가 꺼져 있으면 밝기만 바뀐다.</summary>
        public static void Hold(Rect pad, float radius, float u, float done, float age, Color col, Color gem, bool fx)
        {
            float breath = 0.5f + 0.5f * Mathf.Sin(age * 9);
            RhythmPaint.Glow(pad.center.x, pad.center.y, (130 + 50 * done + 10 * breath) * u, col, 0.75f + 0.2f * done);
            RhythmPaint.Bar(Grow(pad, 0.12f, u), Fade(Color.Lerp(col, Color.white, 0.55f + 0.3f * done), 0.95f));
            if (!fx) return;
            Ring(pad, radius, u, 0.15f + 0.95f * Mathf.Repeat(age * 2.2f, 1f), 7 - 6 * Mathf.Repeat(age * 2.2f, 1f), Fade(Color.Lerp(col, Color.white, 0.35f), (1 - Mathf.Repeat(age * 2.2f, 1f)) * 0.9f));
            Ring(pad, radius, u, 0.2f, 4, Fade(gem, 0.5f + 0.5f * done));
        }

        /// <summary>끝까지 눌렀을 때. k는 0(방금)~1(끝). fx가 꺼져 있으면 고리 하나만 퍼진다.</summary>
        public static void Finish(Rect pad, float radius, float u, float k, Color col, Color gem, bool fx)
        {
            float f = 1 - k, e = 1 - f * f * f;
            Ring(pad, radius, u, 0.9f * e, 8 * f + 1, Fade(col, f));
            if (!fx) return;
            RhythmPaint.Glow(pad.center.x, pad.center.y, (150 + 170 * e) * u, Color.Lerp(col, Color.white, 0.3f), f);
            RhythmPaint.Beam(pad.center.x, pad.center.y + 10 * u, 300 * u, pad.width * 1.7f * (0.6f + 0.4f * f), 180, Color.Lerp(col, Color.white, 0.5f), f);
            Ring(pad, radius, u, 1.65f * e, 6 * f + 1, Fade(gem, f));
            Ring(pad, radius, u, 2.4f * e, 4 * f + 1, Fade(Color.white, f));
        }

        /// <summary>누르는 자리를 바깥으로 grow만큼 키운 네모(노트와 같은 모양).</summary>
        public static Rect Grow(Rect pad, float grow, float u)
        {
            float x = grow * 46 * u, y = x * 0.55f;
            return new Rect(pad.x - x, pad.y - y, pad.width + 2 * x, pad.height + 2 * y);
        }

        private static void Ring(Rect pad, float radius, float u, float grow, float line, Color color)
        {
            UiSkin.RoundLine(Grow(pad, grow, u), radius + grow * 18 * u, Mathf.Max(1, line * u), color);
        }

        private static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    }
}
