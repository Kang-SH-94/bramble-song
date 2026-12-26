// 역할: 마을에서 목동이 한 프레임 걷는 거리를 막힘 표(VillageLayout.IsBlocked)에 맞춰 옮긴다. 미끄러지기·모퉁이 비키기는 서식지와 같은 규칙(CornerSlide)이다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageWalker.Update가 입력으로 구한 이동량을 넘겨 부른다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class VillageMove
    {
        /// <summary>모퉁이에서 옆으로 비켜 줄 최대 거리(타일). 몸 폭만큼: 몸 가운데가 벽 끝에서 몸 반쯤 안쪽이어도 돌아 나간다.</summary>
        public const float CornerNudge = VillageLayout.BodyRadius * 2f;

        /// <summary>막힌 자리에 서 있을 때 빠져나올 자리를 찾는 가장 먼 거리(타일).</summary>
        private const float EscapeReach = 2f;

        // 마을 막힘 표를 CornerSlide에 넘기는 작은 묶음.
        private struct Block : IWalkBlock
        {
            public List<DecorItem> Decor;
            public int Away;
            public bool Blocked(float x, float y) { return VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, Decor, Away); }
        }

        /// <summary>
        /// (x, y)에서 (dx, dy)만큼 걸어 본다. 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// away: 자리를 비운 이웃(VillageLayout.IsBlocked와 같은 뜻).
        /// </summary>
        public static void Step(ref float x, ref float y, float dx, float dy, List<DecorItem> decor, int away = -1)
        {
            var world = new Block { Decor = decor, Away = away };
            // 막힌 자리에 서 있으면(이웃·상인이 그 자리로 돌아온 날 등) 어느 쪽도 트이지 않아 영영 못 움직인다. 가까운 트인 자리로 걸어 나오게 한다.
            if (world.Blocked(x, y)) { Escape(ref world, ref x, ref y, (float)Math.Sqrt(dx * dx + dy * dy)); return; }
            CornerSlide.Step(ref world, ref x, ref y, dx, dy, CornerNudge);
        }

        private static void Escape(ref Block world, ref float x, ref float y, float step)
        {
            for (float r = 0.1f; r <= EscapeReach; r += 0.1f)
                for (int i = 0; i < 16; i++)
                {
                    float ux = (float)Math.Cos(i * Math.PI / 8), uy = (float)Math.Sin(i * Math.PI / 8);
                    if (world.Blocked(x + ux * r, y + uy * r)) continue;
                    float go = Math.Min(step, r);
                    x += ux * go; y += uy * go;
                    return;
                }
        }
    }
}
