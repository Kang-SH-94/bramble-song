// 역할: 몸짓 달래기 박 줄에 놓는 방울(몸짓 표시)의 크기와 가운데 자리를 정하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음 (정적 도구). GestureCalmHud.MarkCell이 부른다.
// 왜: 예전엔 엇박이 붙은 방울만 작고 나머지는 커서 크기가 들쭉날쭉했고, 마지막 엇박(3.5박) 큰 방울은 줄 끝에 걸쳐
// 반쪽이 게임 화면(유리 장) 밖으로 나갔다. 나타날 때 커졌다 작아지는 연출도 줄 밖으로 넘쳤다(시험 소감).
// 이제 모든 방울은 같은 크기(반 박 간격에도 안 겹치는 크기)이고, 줄 안에 들어오게 가운데를 당긴다.
namespace BrambleSong.Logic
{
    public static class MarkLayoutRules
    {
        /// <summary>방울 지름 = 박 칸 너비 × 이 값. 반 박 간격(0.5)보다 작아야 붙은 엇박끼리 안 겹친다.</summary>
        public const float DiameterRatio = 0.46f;

        /// <summary>방울이 나타날 때 잠깐 커지는 최대 배율. 커진 방울도 줄 안에 들어오게 가운데를 당겨 둔다.</summary>
        public const float MaxPop = 1.15f;

        /// <summary>모든 방울의 지름(같은 크기). 줄 안쪽 높이보다 크지 않다.</summary>
        public static float Diameter(float slotWidth, float innerHeight)
        {
            float d = slotWidth * DiameterRatio;
            return d < innerHeight ? d : innerHeight;
        }

        /// <summary>박 자리(0~3.5)의 방울 가운데 x. 커진 방울(MaxPop)까지 줄 [rowX, rowX+rowWidth] 안에 들어오게 당긴다.</summary>
        public static float CenterX(float rowX, float rowWidth, float slotWidth, double beat, float diameter)
        {
            float cx = rowX + (float)(beat + 0.5) * slotWidth;
            float half = diameter * MaxPop * 0.5f;
            if (cx < rowX + half) cx = rowX + half;
            if (cx > rowX + rowWidth - half) cx = rowX + rowWidth - half;
            return cx;
        }

        /// <summary>방울 바깥 테(어두운 테 2 + 틈 1)의 논리 픽셀. 반 박 이웃 사이에 이만큼 비워야 글자가 이웃 테에 안 가린다.</summary>
        public const float NeighborGap = 3f;

        /// <summary>
        /// 방울 지름(화면 픽셀). 테까지 반 박 간격 안에 들어가게 slotWidth/2 - NeighborGap×scale 을 넘지 않는다.
        /// 왜: 4키(박 칸 32)에서 방울 14.7 + 테 2가 반 박 간격 16보다 커서, 어려운 난이도의 붙은 엇박끼리 테가 겹쳐 키 글자를 가렸다(시험 소감).
        /// </summary>
        public static float Diameter(float slotWidth, float innerHeight, float scale)
        {
            float d = Diameter(slotWidth, innerHeight);
            float max = slotWidth * 0.5f - NeighborGap * scale;
            return d < max ? d : max;
        }

        /// <summary>
        /// CenterX와 같되 줄 양옆으로 overhang만큼은 넘어가도 된다(줄 바깥 유리 여백). 
        /// 왜: 박 3.5 방울을 줄 안으로 당기면 박 3 방울과 겹쳐 글자가 가려졌다. 유리 안쪽 여백(RowInset)까지는 써도 장 밖으로 나가지 않는다.
        /// </summary>
        [System.Obsolete("대신 BeatX·CenterInside를 쓴다 (줄 밖 유리로 삐져나왔다)")]
        public static float CenterX(float rowX, float rowWidth, float slotWidth, double beat, float diameter, float overhang)
        {
            return CenterX(rowX - overhang, rowWidth + 2 * overhang, slotWidth, beat + overhang / slotWidth, diameter);
        }
    
        /// <summary>
        /// 박 칸 안에서 박 자리가 놓이는 비율. 정박 = 칸의 1/4, 반 박 = 칸의 3/4.
        /// 왜: 예전엔 정박을 칸 가운데(1/2)에 두어 반 박 3.5가 줄 오른쪽 끝(칸 경계)에 걸렸고, 큰 방울이 칸 밖 유리·나무 테로
        /// 삐져나왔다(테이밍 시험 소감 반복). 8개 반 박 자리를 줄 안에 고르게 놓으면 양 끝 여백이 같아 모든 방울이 칸 안에 든다.
        /// </summary>
        public const float BeatOffset = 0.25f;

        /// <summary>박 자리(0~3.5, 지나가는 선은 0~4 미만)의 x. 방울·반 박 점·지나가는 선이 모두 이 함수로 같은 자리를 쓴다.</summary>
        public static float BeatX(float rowX, float slotWidth, double beat)
        {
            return rowX + (float)(beat + BeatOffset) * slotWidth;
        }

        /// <summary>방울 어두운 테 두께(논리 픽셀, CalmCabinet.Circle d+2 = 한쪽 1).</summary>
        public const float Outline = 1f;

        /// <summary>칸 그림이 줄 양 끝에서 들여 그려지는 폭(논리 픽셀, GestureCalmHud.DrawSlots의 2).</summary>
        public const float CellPad = 2f;

        /// <summary>방울 지름 상한(논리 픽셀). 키 글자(12px) + 여유. 칸이 넓어져도 방울만 커지지 않게.</summary>
        public const float MaxDiameter = 24f;

        /// <summary>
        /// 칸 안에 다 들어가는 방울 지름(화면 픽셀). 줄 끝 자리(칸 1/4 여백)에 커진 방울(MaxPop) + 테 + 칸 들임까지 들어가게 줄인다.
        /// 왜: 지름이 박 칸 너비를 따라 커져서 줄 끝 방울이 어떻게 당겨도 칸 밖으로 삐져나오거나 이웃과 겹쳤다(테이밍 시험 소감).
        /// 칸이 좁으면 방울이 작아지므로, 장 너비(CalmHud.GestureLaneMinWidth)를 넉넉히 잡아 키 글자가 들어갈 크기를 지킨다.
        /// </summary>
        public static float FitDiameter(float slotWidth, float innerHeight, float scale)
        {
            float d = Diameter(slotWidth, innerHeight, scale);
            float cap = MaxDiameter * scale;
            if (d > cap) d = cap;
            float edge = (slotWidth * BeatOffset - (CellPad + Outline) * scale) * 2f / MaxPop;
            if (d > edge) d = edge;
            return d < 0 ? 0 : d;
        }

        /// <summary>
        /// 방울 가운데 x. 커진 방울(MaxPop)까지 줄 안쪽(양옆 pad만큼 뺀 칸 안)에 들어오게 당긴다.
        /// pad = 칸 사이 틈(칸 그림이 줄 끝에서 들여 그려지는 만큼).
        /// </summary>
        public static float CenterInside(float rowX, float rowWidth, float slotWidth, double beat, float diameter, float pad)
        {
            float cx = BeatX(rowX, slotWidth, beat);
            float half = diameter * MaxPop * 0.5f;
            float lo = rowX + pad + half, hi = rowX + rowWidth - pad - half;
            if (cx < lo) cx = lo;
            if (cx > hi) cx = hi;
            return cx;
        }
    }
}
