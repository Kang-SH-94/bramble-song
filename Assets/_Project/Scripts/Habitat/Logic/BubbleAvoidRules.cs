// 역할: 물건 위 알림 말풍선이 목동 머리 위 칸(상호작용 키 말풍선, 연주 결과 줄)을 가리지 않게 자리를 고르는 계산. 엔진 없는 계산.
// 붙이는 곳: 없음(정적 함수). HabitatScreen.DrawNotices가 말풍선을 놓기 전에 부른다.
// 왜: 노래하는 돌 알림 말풍선이 "E 돌의 노래 듣기" 키 말풍선과 박자 칸을 덮어 무엇을 눌러야 할지 안 보였다(사용자 지적).
//     비켜야 할 칸은 그 프레임에 미리 적어 두고(최대 Capacity개, 새 메모리 할당 없음), 겹치면 그 칸 위로 올린다.
namespace BrambleSong.Logic
{
    public sealed class BubbleAvoidRules
    {
        // 위쪽 고정 칸 3 + 머리 위 칸 3~4개 + 숨은 라비 안내 1 + 알림 말풍선(WorldNoticeLog.Capacity 3) + 얻은 것 알림(GainPopupLog.MaxPopups)이 서로 비킬 만큼.
        public const int Capacity = 24;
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

        private bool AnyHit(float x, float y, float w, float h, float gap)
        {
            for (int i = 0; i < Count; i++) if (Hits(i, x, y, w, h, gap)) return true;
            return false;
        }
    }
}
