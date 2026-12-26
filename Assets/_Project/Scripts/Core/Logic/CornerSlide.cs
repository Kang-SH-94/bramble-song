// 역할: 목동이 한 프레임 걷는 규칙. 벽·둥근 물건에 비스듬히 닿으면 따라 미끄러지고, 모퉁이에 몸이 조금 걸리면 옆으로 비켜 지나간다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageMove(마을)와 HabitatMove(서식지)가 자기 막힘 표를 넘겨 부른다. 두 곳의 걷는 느낌이 같아야 해서 한 파일이다.
// 왜: 전에는 가로·세로를 따로만 막아 보고 옆으로 0.45타일까지만 비켰다. 그래서
//     (1) 이웃·상인·가로등처럼 둥근 것에 대각선으로 닿으면 가로도 세로도 막혀 딱 붙고,
//     (2) 몸이 반쯤만 걸려도 비킬 거리가 모자라 멈췄다(장터와 상인 사이 갈림길, 사용자 지적 12-26).
using System;

namespace BrambleSong.Logic
{
    /// <summary>발밑이 (x, y)일 때 막히는지 답하는 것. 마을과 서식지가 하나씩 만든다.</summary>
    public interface IWalkBlock
    {
        bool Blocked(float x, float y);
    }

    public static class CornerSlide
    {
        /// <summary>한 번에 옮기는 최대 거리(타일). 프레임이 늦어 걸음이 길어지면 나눠 걸어, 가는 기둥이나 울타리를 건너뛰지 않는다.</summary>
        public const float MaxStep = 0.25f;

        /// <summary>
        /// 벽을 따라 미끄러질 때 누른 방향에서 꺾어 볼 최대 각도(도). 이보다 더 꺾어야 하면 거의 정면으로 민 것이라 멈춘다
        /// (정면으로 미는데 옆으로 흘러가지 않게).
        /// </summary>
        private const float MaxTurn = 60f;
        private const int TurnSteps = 8;

        /// <summary>옆으로 비킬 자리를 찾는 간격(타일).</summary>
        private const float NudgeProbe = 0.05f;

        /// <summary>비킨 자리에서 이만큼 앞까지 트여 있어야 지나갈 길로 친다(타일). 벽의 얕은 홈으로 끌려 들어가지 않게.</summary>
        private const float LookAhead = 0.5f;

        // 매 프레임 삼각함수를 부르지 않게 꺾는 각도의 cos·sin을 미리 셈해 둔다. 값이 바뀌지 않는 표라 Play마다 되돌릴 것이 없다.
        private static readonly float[] turnCos = BuildTurns(true), turnSin = BuildTurns(false);

        private static float[] BuildTurns(bool cos)
        {
            var t = new float[TurnSteps];
            for (int i = 0; i < TurnSteps; i++)
            {
                double a = MaxTurn * (i + 1) / TurnSteps * Math.PI / 180.0;
                t[i] = (float)(cos ? Math.Cos(a) : Math.Sin(a));
            }
            return t;
        }

        /// <summary>
        /// (x, y)에서 (dx, dy)만큼 걷는다. nudge는 모퉁이에서 옆으로 비켜 줄 최대 거리(타일).
        /// 옮긴 자리는 늘 막히지 않은 곳만 고르므로, 트인 자리에서 시작하면 벽 속으로 들어가는 일이 없다.
        /// </summary>
        // <T> where T : struct, IWalkBlock 은 "막힘 표를 값 그대로 받는다"는 뜻이다. 매 프레임 불려서 새 메모리를 만들지 않으려고 이렇게 받는다.
        public static void Step<T>(ref T world, ref float x, ref float y, float dx, float dy, float nudge) where T : struct, IWalkBlock
        {
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0f) return;
            int parts = (int)Math.Ceiling(length / MaxStep - 0.001f);
            if (parts < 1) parts = 1;
            for (int i = 0; i < parts; i++)
                if (!StepOnce(ref world, ref x, ref y, dx / parts, dy / parts, nudge)) return;
        }

        /// <summary>한 걸음. 조금이라도 옆으로 비키거나 나아갔으면 true, 막혀 멈췄으면 false.</summary>
        private static bool StepOnce<T>(ref T world, ref float x, ref float y, float dx, float dy, float nudge) where T : struct, IWalkBlock
        {
            if (!world.Blocked(x + dx, y + dy)) { x += dx; y += dy; return true; }

            // 1) 벽에 닿을 때까지 먼저 다가간다(반씩 줄여 가며 네 번). 틈을 남겨 두면 아래에서 벽이 비스듬한지 정면인지 헷갈린다.
            float used = 0f, part = 0.5f;
            for (int i = 0; i < 4; i++, part *= 0.5f)
                if (!world.Blocked(x + dx * (used + part), y + dy * (used + part))) used += part;
            x += dx * used; y += dy * used;
            float rx = dx * (1f - used), ry = dy * (1f - used); // 아직 못 걸은 만큼

            // 2) 미끄러지기: 조금씩 꺾어 보고 가장 덜 꺾이는 쪽으로 간다. 많이 꺾일수록 느려진다(벽에 비스듬히 닿은 만큼만 나아감).
            bool straight = Math.Min(Math.Abs(dx), Math.Abs(dy)) < Math.Max(Math.Abs(dx), Math.Abs(dy)) * 0.5f;
            for (int i = 0; i < TurnSteps; i++)
            {
                float c = turnCos[i] * turnCos[i], s = turnCos[i] * turnSin[i];
                float lx = rx * c - ry * s, ly = ry * c + rx * s; // 왼쪽으로 꺾음
                float qx = rx * c + ry * s, qy = ry * c - rx * s; // 오른쪽으로 꺾음
                bool left = !world.Blocked(x + lx, y + ly), right = !world.Blocked(x + qx, y + qy);
                if (!left && !right) continue;
                if (left && right)
                {
                    // 양쪽이 똑같이 트였다 = 한가운데로 부딪힘. 곧게 밀 때는 멈추고, 대각선이면 늘 같은 쪽(왼쪽)을 골라 떨리지 않게 한다.
                    if (straight) break;
                    right = false;
                }
                x += left ? lx : qx; y += left ? ly : qy;
                return true;
            }

            // 3) 모퉁이 비키기: 거의 정면으로 닿았지만 옆으로 조금만 가면 앞이 트이는 곳.
            if (Sidestep(ref world, ref x, ref y, rx, ry, nudge, straight)) return true;
            return used > 0f;
        }

        /// <summary>
        /// 옆으로 조금 비키면 앞이 트이는지 가까운 쪽부터 찾아, 트이는 쪽으로 남은 걸음만큼 비킨다. 양쪽이 같은 거리에서 트이면 곧게 밀 때는(정면) 그대로 둔다.
        /// 옆으로 가는 길이 막히면 그쪽은 더 보지 않는다(벽 너머 자리를 고르지 않게).
        /// </summary>
        private static bool Sidestep<T>(ref T world, ref float x, ref float y, float rx, float ry, float nudge, bool straight) where T : struct, IWalkBlock
        {
            float rest = (float)Math.Sqrt(rx * rx + ry * ry);
            if (rest <= 0f) return false;
            float ux = rx / rest, uy = ry / rest; // 걷는 쪽
            float sx = -uy, sy = ux;              // 옆쪽(왼쪽)
            bool plusOpen = true, minusOpen = true;
            for (int i = 1; i * NudgeProbe <= nudge + 0.0001f && (plusOpen || minusOpen); i++)
            {
                float o = i * NudgeProbe;
                bool plus = plusOpen && WayOpens(ref world, x + sx * o, y + sy * o, ux, uy, ref plusOpen);
                bool minus = minusOpen && WayOpens(ref world, x - sx * o, y - sy * o, ux, uy, ref minusOpen);
                if (plus && minus)
                {
                    if (straight) return false;
                    minus = false; // 대각선은 늘 같은 쪽으로
                }
                if (!plus && !minus) continue;
                float shift = Math.Min(rest, o);
                if (minus) shift = -shift;
                if (world.Blocked(x + sx * shift, y + sy * shift)) return false;
                x += sx * shift; y += sy * shift;
                return true;
            }
            return false;
        }

        /// <summary>옆자리 (x, y)에 설 수 있고 거기서 앞으로 LookAhead만큼 트였는지. 설 수 없으면 sideOpen을 끈다.</summary>
        private static bool WayOpens<T>(ref T world, float x, float y, float ux, float uy, ref bool sideOpen) where T : struct, IWalkBlock
        {
            if (world.Blocked(x, y)) { sideOpen = false; return false; }
            return !world.Blocked(x + ux * LookAhead * 0.5f, y + uy * LookAhead * 0.5f) && !world.Blocked(x + ux * LookAhead, y + uy * LookAhead);
        }
    }
}
