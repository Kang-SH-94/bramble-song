// 역할: 마을에서 목동이 한 프레임 걷는 거리를 막힘 표(VillageLayout.IsBlocked)에 맞춰 옮긴다. 모서리에 스치면 옆으로 비켜 지나간다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageWalker.Update가 입력으로 구한 이동량을 넘겨 부른다.
// 왜: 가로·세로를 따로 막기만 하면 곧은 벽은 따라 미끄러지지만, 둥근 것(가로등 기둥, 이웃, 나무 밑동, 개울 둑, 다리 끝)에
//     몸 가장자리만 살짝 걸려도 그 자리에 딱 멈췄다(다리·목장 쪽에서 자주 걸린다는 사용자 지적).
//     막힌 방향 옆으로 조금만 비키면 지나갈 수 있으면, 걷는 속도만큼 옆으로 비켜 준다(2D 게임의 "모서리 보정").
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class VillageMove
    {
        /// <summary>막혔을 때 옆으로 비켜 볼 최대 거리(타일). 몸 반지름보다 조금 크게: 가로등·이웃 하나쯤은 돌아 나간다.</summary>
        public const float CornerNudge = 0.45f;

        /// <summary>비킬 자리를 찾는 간격(타일).</summary>
        private const float NudgeProbe = 0.05f;

        /// <summary>
        /// (x, y)에서 (dx, dy)만큼 걸어 본다. 가로·세로를 따로 막아 벽을 따라 미끄러지고,
        /// 주로 한 방향으로 걷다 막히면 옆으로 비켜서 모서리를 돌아 나간다. 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// away: 자리를 비운 이웃(VillageLayout.IsBlocked와 같은 뜻).
        /// </summary>
        public static void Step(ref float x, ref float y, float dx, float dy, List<DecorItem> decor, int away = -1)
        {
            float r = VillageLayout.BodyRadius;
            float ax = dx < 0 ? -dx : dx, ay = dy < 0 ? -dy : dy;
            if (ax > 0f)
            {
                if (!VillageLayout.IsBlocked(x + dx, y, r, decor, away)) x += dx;
                else if (ay < ax * 0.5f) y += Sidestep(x, y, dx, true, ax, decor, away);
            }
            if (ay > 0f)
            {
                if (!VillageLayout.IsBlocked(x, y + dy, r, decor, away)) y += dy;
                else if (ax < ay * 0.5f) x += Sidestep(x, y, dy, false, ay, decor, away);
            }
        }

        /// <summary>
        /// 앞(along 방향으로 move)이 막혔을 때 옆으로 얼마나 비킬지. 가까운 쪽부터 찾아 앞이 트이는 첫 자리 쪽으로
        /// 최대 speed만큼 옮긴다. 양쪽이 같은 거리에서 트이면(정면으로 부딪침) 비키지 않는다. 옆으로 옮길 자리도 막히면 0.
        /// </summary>
        private static float Sidestep(float x, float y, float move, bool alongX, float speed, List<DecorItem> decor, int away)
        {
            float r = VillageLayout.BodyRadius;
            for (float o = NudgeProbe; o <= CornerNudge + 0.0001f; o += NudgeProbe)
            {
                bool plus = alongX ? !VillageLayout.IsBlocked(x + move, y + o, r, decor, away) && !VillageLayout.IsBlocked(x, y + o, r, decor, away)
                                   : !VillageLayout.IsBlocked(x + o, y + move, r, decor, away) && !VillageLayout.IsBlocked(x + o, y, r, decor, away);
                bool minus = alongX ? !VillageLayout.IsBlocked(x + move, y - o, r, decor, away) && !VillageLayout.IsBlocked(x, y - o, r, decor, away)
                                    : !VillageLayout.IsBlocked(x - o, y + move, r, decor, away) && !VillageLayout.IsBlocked(x - o, y, r, decor, away);
                if (plus == minus)
                {
                    if (plus) return 0f;
                    continue;
                }
                float shift = speed < o ? speed : o;
                if (!plus) shift = -shift;
                // 옆으로 옮길 자리가 막히면(좁은 틈) 그대로 둔다.
                bool free = alongX ? !VillageLayout.IsBlocked(x, y + shift, r, decor, away) : !VillageLayout.IsBlocked(x + shift, y, r, decor, away);
                return free ? shift : 0f;
            }
            return 0f;
        }
    }
}
