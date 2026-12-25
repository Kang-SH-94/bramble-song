// 역할: 가야 할 곳을 가리키는 표시. 목표가 화면 안이면 그 위에서 아래를 가리키는 화살표, 밖이면 화면 가장자리에 이름 칸 + 그쪽 화살표.
// 붙이는 곳: 없음 (정적 도구). 마을 안내(VillageScreen)가 OnGUI에서 부른다.
// 왜: 목장처럼 화면 밖 멀리 있는 곳은 글로만 "오른쪽"이라고 하면 안 간다(사용자 지적 12-26). 움직임은 은은하게(깜빡임 없음).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class WayMarker
    {
        private static readonly Color Gold = new Color(0.98f, 0.86f, 0.55f);

        /// <param name="target">목표 위 끝(세계 자리). 화면 안이면 이 점 위에 화살표를 띄운다.</param>
        /// <param name="heading">화면 밖일 때 향할 점(돌아가는 길이 있으면 길목).</param>
        /// <param name="from">목동 자리.</param>
        /// <param name="lift">화면 안일 때 더 띄울 높이(화면 픽셀). 이미 떠 있는 이름표를 덮지 않게.</param>
        public static void Draw(LowResView view, float s, Vector2 target, Vector2 heading, Vector2 from, string label, float lift)
        {
            if (Event.current.type != EventType.Repaint || view == null || view.ScreenRect.width <= 0) return;
            var area = view.ScreenRect;
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 2.2f)) * s;
            var tp = view.WorldToGui(target);
            float m = 14 * s;
            if (tp.x > area.x + m && tp.x < area.xMax - m && tp.y - lift - 16 * s > area.y + 34 * s && tp.y < area.yMax - 36 * s)
            {
                Arrow(new Vector2(tp.x, tp.y - lift - 4 * s + bob), EdgeDir.Down, s);
                return;
            }
            // 화면 밖: 목동에서 길목으로 가는 방향의 가장자리.
            var dir = view.WorldToGui(heading) - view.WorldToGui(from);
            if (dir.sqrMagnitude < 1f) return;
            dir = dir.normalized * (area.width + area.height);
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            float w = Mathf.Round(Hud.TextWidth(label, st) + 16 * s), h = 18 * s, gap = 14 * s;
            float x, y;
            EdgeArrowRules.Place(area.center.x + dir.x, area.center.y + dir.y, area.x + gap + w / 2, area.y + gap + h / 2,
                area.xMax - gap - w / 2, area.yMax - 40 * s - h / 2, out x, out y);
            var side = EdgeArrowRules.Direction((x - area.center.x) / area.width, (y - area.center.y) / area.height);
            bool upright = side == EdgeDir.Left || side == EdgeDir.Right;
            // 튜토리얼 안내·음악 칸 같은 판과 겹치면 가장자리를 따라 비킨다. 위쪽 정보 줄처럼 길게 막혀 있으면 한 줄씩 안쪽으로 들어와 다시 찾는다.
            float inX = side == EdgeDir.Left ? 1 : side == EdgeDir.Right ? -1 : 0, inY = side == EdgeDir.Up ? 1 : side == EdgeDir.Down ? -1 : 0;
            bool placed = false;
            for (int row = 0; row < 8 && !placed; row++)
            {
                for (int i = 0; i < 24 && !placed; i++)
                {
                    float d = ((i + 1) / 2) * 8 * s * ((i & 1) == 0 ? 1 : -1), into = row * 10 * s;
                    float nx = upright ? x + inX * into : Mathf.Clamp(x + d, area.x + gap + w / 2, area.xMax - gap - w / 2);
                    float ny = upright ? Mathf.Clamp(y + d, area.y + gap + h / 2, area.yMax - 40 * s - h / 2) : y + inY * into;
                    // 화살표(이름 칸 밖으로 나온 세모)까지 넉넉히 본다.
                    if (HudZones.LastDrawn.Touches(nx - w / 2 - 14 * s, ny - h / 2 - 14 * s, w + 28 * s, h + 28 * s)) continue;
                    x = nx; y = ny;
                    placed = true;
                }
            }
            var box = new Rect(Mathf.Round(x - w / 2), Mathf.Round(y - h / 2), w, h);
            // 판 목록에 적지 않는다: 적으면 다음 프레임에 자기 자신을 피하고, 튜토리얼 안내 칸도 이 표시를 피해 옮겨 다닌다.
            HudZones.BeginAllowEdge();
            Hud.Box(box, 0.88f);
            Hud.Label(box, label, st);
            HudZones.EndAllowEdge();
            float push = 3 * s + Mathf.Abs(bob);
            var tip = side == EdgeDir.Right ? new Vector2(box.xMax + push + 7 * s, box.center.y) : side == EdgeDir.Left ? new Vector2(box.x - push - 7 * s, box.center.y)
                : side == EdgeDir.Down ? new Vector2(box.center.x, box.yMax + push + 7 * s) : new Vector2(box.center.x, box.y - push - 7 * s);
            Arrow(tip, side, s);
        }

        /// <summary>뾰족한 끝이 tip인 작은 세모(줄을 쌓아 그린다, 어두운 테를 먼저 깔아 밝은 땅에서도 보인다).</summary>
        private static void Arrow(Vector2 tip, EdgeDir dir, float s)
        {
            Rows(tip, dir, s, 9, UiSkin.NoticeText);
            Vector2 inset = dir == EdgeDir.Down ? new Vector2(0, -1.5f * s) : dir == EdgeDir.Up ? new Vector2(0, 1.5f * s) : dir == EdgeDir.Right ? new Vector2(-1.5f * s, 0) : new Vector2(1.5f * s, 0);
            Rows(tip + inset, dir, s, 7, Gold);
        }

        private static void Rows(Vector2 tip, EdgeDir dir, float s, int rows, Color color)
        {
            for (int i = 0; i < rows; i++)
            {
                float half = (i + 1) * s;
                Rect line;
                if (dir == EdgeDir.Down) line = new Rect(tip.x - half, tip.y - (i + 1) * s, half * 2, s);
                else if (dir == EdgeDir.Up) line = new Rect(tip.x - half, tip.y + i * s, half * 2, s);
                else if (dir == EdgeDir.Right) line = new Rect(tip.x - (i + 1) * s, tip.y - half, s, half * 2);
                else line = new Rect(tip.x + i * s, tip.y - half, s, half * 2);
                Hud.Fill(line, color);
            }
        }
    }
}
