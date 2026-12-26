// 역할: 물건 위 알림 말풍선이 목동 머리 위 칸(상호작용 키 말풍선, 연주 결과 줄)을 가리지 않게 자리를 고르는 계산. 엔진 없는 계산.
// 붙이는 곳: 없음(정적 함수). HabitatScreen.DrawNotices가 말풍선을 놓기 전에 부른다.
// 왜: 노래하는 돌 알림 말풍선이 "E 돌의 노래 듣기" 키 말풍선과 박자 칸을 덮어 무엇을 눌러야 할지 안 보였다(사용자 지적).
//     비켜야 할 칸은 그 프레임에 미리 적어 두고(최대 Capacity개, 새 메모리 할당 없음), 겹치면 그 칸 위로 올린다.
namespace BrambleSong.Logic
{
    public sealed class BubbleAvoidRules
    {
        // 위쪽 고정 칸 3 + 머리 위 칸 3~4개 + 숨은 라비 안내 1 + 알림 말풍선(WorldNoticeLog.Capacity 3) + 얻은 것 알림(GainPopupLog.MaxPopups)이 서로 비킬 만큼.
        public const int Capacity = 40; // 합주·돌 가락 칸, 이정표 이름까지 적어도 남게(넘치면 말없이 겹친다)
        private readonly float[] xs = new float[Capacity], ys = new float[Capacity], ws = new float[Capacity], hs = new float[Capacity];
        public int Count { get; private set; }

        /// <summary>새 프레임: 비켜야 할 칸을 비운다.</summary>
        public void Clear() { Count = 0; }

        /// <summary>말풍선이 덮으면 안 되는 칸을 적는다(화면 좌표, 넘치면 무시).</summary>
        public void Reserve(float x, float y, float w, float h)
        {
            if (Count >= Capacity || w <= 0 || h <= 0) return;
            xs[Count] = x; ys[Count] = y; ws[Count] = w; hs[Count] = h;
            Count++;
        }

        private bool Hits(int i, float x, float y, float w, float h, float gap)
        {
            return x < xs[i] + ws[i] && x + w > xs[i] && y < ys[i] + hs[i] + gap && y + h + gap > ys[i];
        }

        /// <summary>
        /// 말풍선(x, y, w, h)을 적힌 칸과 겹치지 않는 y로 옮긴다. 먼저 겹친 칸 위로 올리고(꼬리가 아래를 가리키게),
        /// 화면 위(minY)를 넘으면 모든 칸 아래로 내린다. 겹치지 않으면 y를 그대로 돌려준다.
        /// </summary>
        public float PlaceY(float x, float y, float w, float h, float minY, float gap)
        {
            float up = y;
            // 칸 수만큼 되풀이: 한 칸 위로 올렸더니 다른 칸에 닿는 경우까지 푼다.
            for (int pass = 0; pass <= Count; pass++)
            {
                bool moved = false;
                for (int i = 0; i < Count; i++)
                    if (Hits(i, x, up, w, h, gap)) { up = ys[i] - h - gap; moved = true; }
                if (!moved) break;
            }
            if (up >= minY && !AnyHit(x, up, w, h, gap)) return up;
            // 아래로: 겹치는 칸 바로 아래로 내리기를 더 겹치지 않을 때까지 되풀이한다
            // (한 번만 내리면 그 아래 다른 말풍선과 겹쳤다, 12-17 일지).
            float down = y;
            for (int pass = 0; pass <= Count; pass++)
            {
                bool moved = false;
                for (int i = 0; i < Count; i++)
                    if (Hits(i, x, down, w, h, gap)) { down = ys[i] + hs[i] + gap; moved = true; }
                if (!moved) break;
            }
            return down;
        }

        /// <summary>
        /// 말풍선을 영역(minX~maxX, minY~maxY) 안의 빈자리에 놓는다. 이미 안쪽이고 안 겹치면 그대로 둔다.
        /// 아니면 적힌 칸들의 위·아래·왼쪽·오른쪽에 붙는 자리 가운데 가장 가까운 곳으로 옮긴다. 빈자리가 없으면 false(자리는 그대로).
        /// 왜: PlaceY는 위아래로만 밀어서, 칸이 몰리면 화면 아래 키 띠 밑까지 내려갔다(12-26 일지 "화면겹침").
        /// 겹칠 때만 자리를 찾으니 평소에는 한 번 훑고 끝난다.
        /// </summary>
        public bool PlaceInside(ref float x, ref float y, float w, float h, float minX, float minY, float maxX, float maxY, float gap)
        {
            float bestX = 0, bestY = 0, best = float.MaxValue;
            // 후보 번호: 0 = 원래 자리, 그다음은 칸마다 앞쪽(왼쪽·위)과 뒤쪽(오른쪽·아래)에 붙는 자리.
            for (int a = 0; a <= Count * 2; a++)
            {
                float cy = Clamp(a == 0 ? y : a % 2 == 1 ? ys[(a - 1) / 2] - h - gap : ys[(a - 1) / 2] + hs[(a - 1) / 2] + gap, minY, maxY - h);
                for (int b = 0; b <= Count * 2; b++)
                {
                    float cx = Clamp(b == 0 ? x : b % 2 == 1 ? xs[(b - 1) / 2] - w - gap : xs[(b - 1) / 2] + ws[(b - 1) / 2] + gap, minX, maxX - w);
                    float d = System.Math.Abs(cx - x) + System.Math.Abs(cy - y);
                    if (d >= best || AnyHit(cx, cy, w, h, gap)) continue;
                    best = d;
                    bestX = cx;
                    bestY = cy;
                    if (d <= 0) break;
                }
                if (best <= 0) break;
            }
            if (best == float.MaxValue) return false;
            x = bestX;
            y = bestY;
            return true;
        }

        private static float Clamp(float v, float min, float max) { return v > max ? (max < min ? min : max) : v < min ? min : v; }

        private bool AnyHit(float x, float y, float w, float h, float gap)
        {
            for (int i = 0; i < Count; i++) if (Hits(i, x, y, w, h, gap)) return true;
            return false;
        }
    }
}
