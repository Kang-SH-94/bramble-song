// 역할: 한 프레임에 화면에 그린 판(창·칸·장)의 자리를 모아, 서로 걸쳐 겹치는지 찾고 안내 창이 놓일 빈자리를 찾는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음 (일반 클래스). 화면 쪽 HudZones가 프레임마다 채운다.
// 왜: 화면마다 안내·알림 창 자리를 숫자로 따로 정해 두어, 다른 화면이 커지면(달래기 장이 위까지 올라옴) 서로 덮었다.
// "글자가 가린다"는 지적이 여러 번 나왔다(작업 규칙 10번 UI). 이제 판 자리를 모아 겹침을 기록하고, 떠 있는 안내 창은 빈자리를 찾아 놓는다.
// 성능: 정해 둔 크기의 배열을 다시 쓴다(매 프레임 새 메모리 없음, 작업 규칙 1번).
namespace BrambleSong.Logic
{
    public struct ZoneBox
    {
        public float X, Y, W, H;
        /// <summary>그린 순서 묶음(GUI.depth). 같은 묶음끼리만 겹침을 따진다(메뉴는 놀이 화면 위에 일부러 뜬다).</summary>
        public int Group;
        /// <summary>떠 있는 안내(튜토리얼 안내 등): 놀이 화면 묶음(HudGroup)의 판과도 겹치면 안 된다.</summary>
        public bool Floating;
        /// <summary>
        /// 겹(모달 층). 어두운 막(Backdrop)을 깐 새 창은 새 겹이다. 다른 겹끼리는 겹침을 따지지 않는다:
        /// 아래 깔린 옛 창(타이틀 메뉴)은 막에 덮여 보이지 않는다(저장 칸 화면이 타이틀 메뉴와 "화면겹침"으로 잘못 적힌 일지).
        /// </summary>
        public int Layer;

        public float Right { get { return X + W; } }
        public float Bottom { get { return Y + H; } }
    }

    public sealed class ScreenZones
    {
        /// <summary>한 프레임에 모으는 판 수의 상한. 넘으면 더 적지 않는다(겹침 검사만 덜 할 뿐 게임은 그대로).</summary>
        public const int Capacity = 128;
        /// <summary>놀이 화면 HUD 묶음(GuiOrder.Hud와 같은 값).</summary>
        public const int HudGroup = 0;
        /// <summary>테 두께만큼 스치는 겹침은 겹침으로 치지 않는다(화면 픽셀).</summary>
        public const float Touch = 2f;

        private readonly ZoneBox[] boxes = new ZoneBox[Capacity];
        public int Count { get; private set; }

        public ZoneBox this[int i] { get { return boxes[i]; } }

        private int layer;

        public void Clear() { Count = 0; layer = 0; }

        /// <summary>이 뒤로 적는 판은 새 겹(어두운 막 위에 뜬 창)이다.</summary>
        public void NewLayer() { layer++; }

        public void Add(float x, float y, float w, float h, int group, bool floating)
        {
            if (Count >= Capacity || w <= 0 || h <= 0) return;
            boxes[Count++] = new ZoneBox { X = x, Y = y, W = w, H = h, Group = group, Floating = floating, Layer = layer };
        }

        /// <summary>두 판이 걸쳐 겹치는가: 겹치는데 한쪽이 다른 쪽 안에 통째로 들어 있지 않다(판 안의 칸은 겹침이 아니다).</summary>
        public static bool PartialOverlap(ZoneBox a, ZoneBox b)
        {
            bool hit = a.X < b.Right - Touch && b.X < a.Right - Touch && a.Y < b.Bottom - Touch && b.Y < a.Bottom - Touch;
            if (!hit) return false;
            return !Contains(a, b) && !Contains(b, a);
        }

        private static bool Contains(ZoneBox outer, ZoneBox inner)
        {
            return inner.X >= outer.X - Touch && inner.Y >= outer.Y - Touch && inner.Right <= outer.Right + Touch && inner.Bottom <= outer.Bottom + Touch;
        }

        /// <summary>두 판을 견줄 대상인가: 같은 묶음이거나, 한쪽이 떠 있는 안내이고 다른 쪽이 놀이 화면 HUD.</summary>
        public static bool Comparable(ZoneBox a, ZoneBox b)
        {
            if (a.Layer != b.Layer) return false;
            if (a.Group == b.Group) return true;
            return (a.Floating && b.Group == HudGroup) || (b.Floating && a.Group == HudGroup);
        }

        /// <summary>
        /// 글·버튼 자리가 이번 프레임의 판(같은 묶음)에 걸쳐 칸 밖으로 삐져나가면 그 판 번호, 없으면 -1.
        /// 판 안에 통째로 들어 있거나 판과 아예 안 겹치면(세계 위 글) 괜찮다. "글·버튼이 창을 뚫고 나왔다"는 지적(12-17)을 자동으로 잡는다.
        /// </summary>
        public int Spill(float x, float y, float w, float h, int group)
        {
            if (w <= 0 || h <= 0) return -1;
            var c = new ZoneBox { X = x, Y = y, W = w, H = h, Group = group };
            for (int i = Count - 1; i >= 0; i--)
            {
                var o = boxes[i];
                if (o.Group != group || o.Layer != layer) continue; // 막 아래 깔린 옛 창과는 견주지 않는다
                // 나중에(위에) 그린 판 안에 다 들어가면 그 판의 글이다. 그 아래 깔린 옛 창(타이틀 메뉴 등)과는 견주지 않는다
                // (저장 칸 화면의 "자동 저장은…" 글이 뒤에 깔린 타이틀 메뉴 판을 걸쳤다고 잘못 적힌 지적).
                if (Contains(o, c)) return -1;
                if (PartialOverlap(c, o)) return i;
            }
            return -1;
        }

        /// <summary>
        /// 자리(x,y,w,h)가 지금 겹의 판(같은 묶음) 안에 통째로 들어 있는가. 키 안내처럼 판 위에도 세계 위에도 놓이는 글이
        /// 자기 바탕을 깔지 정할 때 쓴다(밝은 종이 판 위 글은 어두운 색이라, 판 밖에서는 바탕이 없으면 안 보인다).
        /// </summary>
        public bool Covered(float x, float y, float w, float h, int group)
        {
            var c = new ZoneBox { X = x, Y = y, W = w, H = h };
            for (int i = Count - 1; i >= 0; i--)
                if (boxes[i].Group == group && boxes[i].Layer == layer && Contains(boxes[i], c)) return true;
            return false;
        }

        /// <summary>새로 넣은 판(index)이 앞서 넣은 판과 걸쳐 겹치면 그 판 번호, 없으면 -1.</summary>
        public int OverlapWithEarlier(int index)
        {
            var z = boxes[index];
            for (int i = 0; i < index; i++)
            {
                var o = boxes[i];
                if (Comparable(z, o) && PartialOverlap(z, o)) return i;
            }
            return -1;
        }

        /// <summary>자리(x,y,w,h)가 놀이 화면 HUD 판과 겹치는가(떠 있는 안내를 놓을 때). 판 안에 들어가도 겹침이다(가린다).</summary>
        public bool Blocked(float x, float y, float w, float h)
        {
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup || o.Floating) continue;
                if (x < o.Right && o.X < x + w && y < o.Bottom && o.Y < y + h) return true;
            }
            return false;
        }

        /// <summary>자리(x,y,w,h)가 놀이 화면 HUD 판이나 떠 있는 안내에 닿는가(방향 표시를 놓을 때).</summary>
        public bool Touches(float x, float y, float w, float h)
        {
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup && !o.Floating) continue;
                if (x < o.Right && o.X < x + w && y < o.Bottom && o.Y < y + h) return true;
            }
            return false;
        }

        /// <summary>
        /// 자리(x,y,w,h)가 화면 가장자리에 붙은 HUD 판(왼쪽 위 정보 칸, 오른쪽 위 안내, 아래 키 띠)에 조금이라도 가리는가.
        /// 가장자리에서 edge보다 떨어진 판(머리 위 말풍선·이름표)은 치지 않는다: 물건을 따라다녀서, 넣으면 영영 "가려짐"이 될 수 있다.
        /// </summary>
        public bool HiddenByEdgePanel(float x, float y, float w, float h, float viewX, float viewY, float viewW, float viewH, float edge)
        {
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup && !o.Floating) continue;
                bool attached = o.X <= viewX + edge || o.Y <= viewY + edge || o.Right >= viewX + viewW - edge || o.Bottom >= viewY + viewH - edge;
                if (attached && x < o.Right && o.X < x + w && y < o.Bottom && o.Y < y + h) return true;
            }
            return false;
        }

        /// <summary>
        /// 자리(x,y,w,h)가 화면 가장자리에 붙은 HUD 판(왼쪽 위 정보 칸, 오른쪽 위 안내, 아래 키 띠)에 조금이라도 가리는가.
        /// 가장자리에서 edge보다 떨어진 판(머리 위 말풍선·이름표)은 치지 않는다: 물건을 따라다녀서, 넣으면 영영 "가려짐"이 될 수 있다.
        /// </summary>
        public bool HiddenByEdgePanel(float x, float y, float w, float h, float viewX, float viewY, float viewW, float viewH, float edge)
        {
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup && !o.Floating) continue;
                bool attached = o.X <= viewX + edge || o.Y <= viewY + edge || o.Right >= viewX + viewW - edge || o.Bottom >= viewY + viewH - edge;
                if (attached && x < o.Right && o.X < x + w && y < o.Bottom && o.Y < y + h) return true;
            }
            return false;
        }

        /// <summary>
        /// 보기 영역(view) 안에서 HUD 판을 가리지 않는 자리를 찾는다. preferY에서 아래로, 그다음 위로 훑고,
        /// x는 가운데 → 왼쪽 끝 → 오른쪽 끝 → 판들의 바로 옆 자리 순서로 본다. 못 찾으면 false(부른 쪽이 좁은 칸으로 다시 찾는다).
        /// </summary>
        public bool FindFreeSpot(float viewX, float viewY, float viewW, float viewH, float w, float h, float preferY, float margin, float step, out float x, out float y)
        {
            x = y = 0;
            if (w > viewW - 2 * margin || h > viewH - 2 * margin) return false;
            float top = viewY + margin, bottom = viewY + viewH - margin - h;
            if (preferY < top) preferY = top;
            if (preferY > bottom) preferY = bottom;
            for (float yy = preferY; yy <= bottom; yy += step)
                if (TryRow(viewX, viewW, w, h, margin, yy, out x)) { y = yy; return true; }
            for (float yy = preferY - step; yy >= top; yy -= step)
                if (TryRow(viewX, viewW, w, h, margin, yy, out x)) { y = yy; return true; }
            return false;
        }

        /// <summary>
        /// 빈자리가 없을 때(달래기처럼 판이 화면을 거의 다 덮을 때): HUD 판을 가장 적게 가리는 자리를 고른다.
        /// 예전에는 무조건 맨 아래에 두어 키 판 위를 통째로 덮었다(12-17 일지 "화면겹침"). 자리를 바꿀 때만 부른다(매 프레임 아님).
        /// </summary>
        public void LeastCoveredSpot(float viewX, float viewY, float viewW, float viewH, float w, float h, float margin, float step, out float x, out float y)
        {
            float left = viewX + margin, right = viewX + viewW - margin - w;
            float top = viewY + margin, bottom = viewY + viewH - margin - h;
            if (right < left) right = left;
            if (bottom < top) bottom = top;
            x = left; y = top;
            float best = float.MaxValue;
            if (step <= 0) step = 4;
            for (float yy = top; yy <= bottom + 0.01f; yy += step)
            {
                for (int k = -3; k < Count * 2; k++)
                {
                    float xx;
                    if (k == -3) xx = viewX + (viewW - w) / 2;
                    else if (k == -2) xx = left;
                    else if (k == -1) xx = right;
                    else
                    {
                        var o = boxes[k / 2];
                        if (o.Group != HudGroup || o.Floating) continue;
                        xx = (k & 1) == 0 ? o.Right + margin : o.X - margin - w;
                        if (xx < left || xx > right) continue;
                    }
                    float c = CoveredArea(xx, yy, w, h);
                    if (c < best) { best = c; x = xx; y = yy; if (c <= 0) return; }
                }
            }
        }

        /// <summary>자리(x,y,w,h)가 HUD 판을 가리는 넓이의 합.</summary>
        public float CoveredArea(float x, float y, float w, float h)
        {
            float sum = 0;
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup || o.Floating) continue;
                float ox = System.Math.Min(x + w, o.Right) - System.Math.Max(x, o.X);
                float oy = System.Math.Min(y + h, o.Bottom) - System.Math.Max(y, o.Y);
                if (ox > 0 && oy > 0) sum += ox * oy;
            }
            return sum;
        }

        private bool TryRow(float viewX, float viewW, float w, float h, float margin, float y, out float x)
        {
            float left = viewX + margin, right = viewX + viewW - margin - w;
            x = viewX + (viewW - w) / 2;
            if (!Blocked(x, y, w, h)) return true;
            x = left;
            if (!Blocked(x, y, w, h)) return true;
            x = right;
            if (!Blocked(x, y, w, h)) return true;
            for (int i = 0; i < Count; i++)
            {
                var o = boxes[i];
                if (o.Group != HudGroup || o.Floating) continue;
                x = o.Right + margin;
                if (x >= left && x <= right && !Blocked(x, y, w, h)) return true;
                x = o.X - margin - w;
                if (x >= left && x <= right && !Blocked(x, y, w, h)) return true;
            }
            return false;
        }
    }
}
