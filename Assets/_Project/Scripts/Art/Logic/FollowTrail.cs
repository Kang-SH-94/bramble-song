// 역할: 동료 라비가 목동 뒤를 매끄럽게 따라오게 하는 규칙 — 발자취(FollowTrail), 뒤따르는 빠르기(FollowStep), 걷기·방향 판단(FollowGait), 그림 격자 맞춤(FollowSnap).
//   엔진 없는 규칙 코드. 마을과 서식지가 같이 쓴다.
// 붙이는 곳: 없음. VillageWalker·CompanionFollower(마을)와 HabitatController·Actor(서식지)가 부른다.
// 왜: 전에는 뒤따를 자리를 0.1칸(마을)·0.08초(서식지)마다만 새로 정해, 라비가 몇 프레임 섰다가 뚝 건너뛰기를 되풀이했다.
//   목동은 카메라가 붙어 있어 멀쩡한데 라비만 떨려 흐려 보였다(사용자 지적 12-26).
// 성능: 새 메모리를 만들지 않는다(고리 배열 하나를 처음에 한 번).
using System;

namespace BrambleSong.Logic
{
    /// <summary>목동이 지나온 길. 뒤따를 자리는 마지막으로 적은 점이 아니라 "지금 목동 자리"부터 재서 프레임마다 똑같이 나아간다.</summary>
    public sealed class FollowTrail
    {
        /// <summary>길을 적는 간격(타일).</summary>
        public const float Step = 0.1f;
        /// <summary>한 번에 이보다 멀리 옮겨지면 걸은 것이 아니라 순간이동이다: 길을 새로 시작한다(타일).</summary>
        public const float Jump = 3f;

        private readonly float[] xs, ys;
        private int head, count;
        private float nowX, nowY;

        public FollowTrail(int capacity = 160) { xs = new float[capacity]; ys = new float[capacity]; }

        public void Reset(float x, float y)
        {
            head = 0; count = 1;
            xs[0] = nowX = x; ys[0] = nowY = y;
        }

        /// <summary>목동의 지금 자리. 움직인 뒤 프레임마다 부른다.</summary>
        public void Record(float x, float y)
        {
            if (count == 0 || Length(x - nowX, y - nowY) > Jump) { Reset(x, y); return; }
            nowX = x; nowY = y;
            if (Length(x - xs[head], y - ys[head]) >= Step) Add(x, y);
        }

        /// <summary>걷지 않고 곧은 길을 깐다(이야기 장면에서 줄 세울 때): from부터 to까지. 목동은 to에 선다.</summary>
        public void Lay(float fromX, float fromY, float toX, float toY)
        {
            Reset(fromX, fromY);
            nowX = toX; nowY = toY;
            Add(toX, toY);
        }

        private void Add(float x, float y)
        {
            head = (head + 1) % xs.Length;
            xs[head] = x; ys[head] = y;
            if (count < xs.Length) count++;
        }

        /// <summary>길을 따라 distance만큼 뒤의 자리. 길이 모자라면 가장 오래된 자리를 주고, 모자란 거리를 돌려준다(넉넉하면 0).</summary>
        public float Behind(float distance, out float x, out float y)
        {
            float left = distance, ax = nowX, ay = nowY;
            int at = head;
            for (int i = 0; i < count; i++)
            {
                float seg = Length(ax - xs[at], ay - ys[at]);
                if (seg >= left && seg > 0f)
                {
                    float t = left / seg;
                    x = ax + (xs[at] - ax) * t; y = ay + (ys[at] - ay) * t;
                    return 0f;
                }
                left -= seg;
                ax = xs[at]; ay = ys[at];
                at = (at - 1 + xs.Length) % xs.Length;
            }
            x = ax; y = ay;
            return left;
        }

        private static float Length(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
    }

    /// <summary>줄에서 떨어진 라비(싸우다 돌아올 때 등)가 제자리로 돌아오는 걸음.</summary>
    public static class FollowStep
    {
        /// <summary>동료 사이 간격(타일).</summary>
        public const float HabitatSpacing = 1.3f;
        /// <summary>멀수록 이만큼씩 더 빨라진다. 거리에 따라 이어지게 바뀌어 빨랐다 느렸다 하지 않는다.</summary>
        private const float CatchUp = 2.5f;

        /// <summary>
        /// goal 쪽으로 한 걸음. leaderSpeed는 목동의 지금 빠르기, own은 라비의 제 빠르기(타일/초).
        /// 줄에 닿은 뒤에는 자리를 그대로 밟으므로 목동과 똑같은 빠르기로 간다.
        /// </summary>
        public static void Toward(ref float x, ref float y, float goalX, float goalY, float leaderSpeed, float own, float dt)
        {
            float dx = goalX - x, dy = goalY - y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = (Math.Max(leaderSpeed, own) + d * CatchUp) * dt;
            if (d <= step || d < 0.0001f) { x = goalX; y = goalY; return; }
            x += dx / d * step; y += dy / d * step;
        }
    }

    /// <summary>
    /// 라비가 실제로 옮겨 간 거리로 걷는 중인지와 보는 쪽을 정한다. 한 프레임 값으로 바로 바꾸지 않아,
    /// 멈춤·걷기나 옆·앞모습이 프레임마다 오가지 않는다(대각선으로 걸으면 가로와 세로가 똑같아 잔 오차로도 뒤집혔다).
    /// </summary>
    public struct FollowGait
    {
        private const float WalkSpeed = 0.25f; // 이보다 느리면 선 것(타일/초)
        private const float HoldSeconds = 0.08f;
        // 세로가 가로보다 이만큼 커야 앞·뒷모습, 이보다 작아지면 옆모습. 그 사이는 보던 대로(대각선은 목동처럼 옆모습)
        private const float ToFront = 1.15f, ToSide = 1.05f;

        public bool Moving { get; private set; }
        public bool Left { get; private set; }
        public string Suffix { get { return suffix ?? ""; } }
        private string suffix;
        private float still;

        public void Look(string newSuffix, bool left) { suffix = newSuffix; Left = left; }

        public void Step(float dx, float dy, float dt)
        {
            if (dt <= 0f) return;
            float ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (Math.Max(ax, ay) < WalkSpeed * dt)
            {
                still += dt;
                if (still >= HoldSeconds) Moving = false;
                return;
            }
            still = 0f;
            Moving = true;
            if (ay > ax * ToFront || (ay > ax * ToSide && Suffix.Length > 0)) suffix = dy < 0f ? "_down" : "_up";
            else suffix = "";
            if (ax > ay * 0.1f) Left = dx < 0f;
        }
    }

    /// <summary>
    /// 라비 그림을 그림판 격자에 맞추는 자리. 목동과 라비를 따로 반올림하면 같이 걸어도 둘 사이가 1칸씩 벌어졌다 붙었다 한다.
    /// 같이 걷는 동안은 목동 그림에서 몇 칸 떨어졌는지를 맞추고, 한쪽만 움직이면 땅(세계 격자)에 맞춘다.
    /// 둘 다 서면 방금까지의 방식을 그대로 둬서 멈추는 순간 튀지 않는다.
    /// </summary>
    public struct FollowSnap
    {
        private const float Hold = 0.7f; // 반올림 경계에서 오가지 않게, 이만큼(칸) 벗어나야 옮긴다
        private bool together;
        private float gapX, gapY, lastX, lastY, lastLeadX, lastLeadY;

        /// <summary>그릴 자리(타일). perUnit은 1타일의 그림판 칸 수.</summary>
        public void Place(float x, float y, float leadX, float leadY, float perUnit, out float drawX, out float drawY)
        {
            bool moved = x != lastX || y != lastY, led = leadX != lastLeadX || leadY != lastLeadY;
            if (moved || led)
            {
                bool now = moved && led;
                if (now && !together) { gapX = Round((x - leadX) * perUnit); gapY = Round((y - leadY) * perUnit); }
                together = now;
            }
            lastX = x; lastY = y; lastLeadX = leadX; lastLeadY = leadY;
            if (!together) { drawX = Round(x * perUnit) / perUnit; drawY = Round(y * perUnit) / perUnit; return; }
            gapX = Keep(gapX, (x - leadX) * perUnit); gapY = Keep(gapY, (y - leadY) * perUnit);
            drawX = (Round(leadX * perUnit) + gapX) / perUnit; drawY = (Round(leadY * perUnit) + gapY) / perUnit;
        }

        private static float Keep(float had, float want) { return Math.Abs(want - had) > Hold ? Round(want) : had; }
        // Units.SnapToRender와 같은 반올림이라야 카메라와 어긋나지 않는다
        private static float Round(float v) { return (float)Math.Round(v); }
    }
}
