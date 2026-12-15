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
    }
}
