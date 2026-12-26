// 역할: 서식지에서 악기를 들었을 때 목동 발밑에 부채꼴로 놓는 가락 키 칸 자리와 듣는 범위 원의 점 자리를 계산한다(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatScreen.DrawPlayKeyFan이 부른다.
// 왜: 연주할 때 화면 아래 키 띠만 보면 눈이 캐릭터에서 멀어져 불편했다(사용자 지적). 승인 시안 3번 = 발밑 부채꼴, 키 글자만.
using System;

namespace BrambleSong.Logic
{
    public static class PlayKeyFanRules
    {
        /// <summary>기능 스위치: 끄면 발밑 부채꼴 키와 범위 원을 그리지 않는다(아래 키 띠는 그대로, 작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>키 칸 한 변(설계 픽셀). 아래 키 띠 키 판(20)보다 조금 작게 해서 캐릭터를 가리지 않는다.</summary>
        public const float KeySize = 18f;
        /// <summary>부채꼴 가로·세로 반지름(설계 픽셀, 발 기준). 세로를 작게 해 발밑에 납작한 호로 놓인다.</summary>
        public const float RadiusX = 45f, RadiusY = 22f;
        /// <summary>부채꼴 중심을 발보다 조금 위로(설계 픽셀). 가운데 키가 발에 붙지 않고, 양 끝 키가 무릎 옆에 온다.</summary>
        public const float CenterLift = 4f;
        /// <summary>왼쪽 끝·오른쪽 끝 각도(도). 아래쪽 반원 안에서 왼쪽(D)부터 오른쪽(K)으로.</summary>
        public const double StartDeg = 155, EndDeg = 25;
        /// <summary>범위 원 점 개수. 점선이 끊겨 보이되 너무 많이 그리지 않게(그리기 호출 수).</summary>
        public const int RingDots = 72;

        /// <summary>
        /// i번째 키 칸의 가운데(발에서 떨어진 설계 픽셀, 아래가 +). count는 키 수(서식지는 4).
        /// </summary>
        public static void KeyCenter(int i, int count, out float dx, out float dy)
        {
            double t = count <= 1 ? (StartDeg + EndDeg) / 2 : StartDeg - (StartDeg - EndDeg) * i / (count - 1);
            double r = t * Math.PI / 180.0;
            dx = (float)(RadiusX * Math.Cos(r));
            dy = (float)(RadiusY * Math.Sin(r)) - CenterLift;
        }

        /// <summary>
        /// 부채꼴 전체를 화면 안에 넣기 위해 옮길 양. 발 자리(fx, fy)에서 그린 칸 묶음이 [minX,maxX]×[minY,maxY]를 넘으면 안쪽으로 민다.
        /// 아래 키 띠 위까지만 내려가게 maxY를 띠 위로 준다.
        /// </summary>
        public static void FitShift(float fx, float fy, float s, int count, float minX, float minY, float maxX, float maxY, out float shiftX, out float shiftY)
        {
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue, bottom = float.MinValue;
            float half = KeySize * s / 2;
            for (int i = 0; i < count; i++)
            {
                KeyCenter(i, count, out var dx, out var dy);
                float cx = fx + dx * s, cy = fy + dy * s;
                left = Math.Min(left, cx - half); right = Math.Max(right, cx + half);
                top = Math.Min(top, cy - half); bottom = Math.Max(bottom, cy + half);
            }
            shiftX = 0; shiftY = 0;
            if (left < minX) shiftX = minX - left;
            else if (right > maxX) shiftX = maxX - right;
            if (bottom > maxY) shiftY = maxY - bottom;
            else if (top < minY) shiftY = minY - top;
        }

        /// <summary>듣는 범위 원의 점 사이 간격(설계 픽셀).</summary>
        public const float RingGap = 11f;
        /// <summary>한 원에 그리는 점의 위 한계(그리기 호출 수).</summary>
        public const int MaxRingDots = 270; // 가장 넓은 부르기 범위(다듬은 악기 13칸 + 동료 1.2칸)까지 점 간격이 유지되는 수. 화면 밖 점은 그리지 않는다

        /// <summary>
        /// 반지름(설계 픽셀)에 맞는 점 개수. 왜: 부르기 범위가 3.6칸에서 9칸으로 커졌는데 점 수가 그대로라
        /// 점이 띄엄띄엄 흩어져 원으로 안 보였다(사용자 지적). 원이 커지면 점도 늘린다.
        /// </summary>
        public static int RingDotsFor(float radius)
        {
            return Math.Max(24, Math.Min(MaxRingDots, (int)Math.Round(2 * Math.PI * radius / RingGap)));
        }

        /// <summary>점이 count개인 범위 원의 k번째 점 방향(단위 벡터).</summary>
        public static void RingDir(int k, int count, out float x, out float y)
        {
            double a = 2 * Math.PI * k / count;
            x = (float)Math.Cos(a);
            y = (float)Math.Sin(a);
        }

        /// <summary>범위 원 k번째 점의 방향(단위 벡터). 화면에서 위가 -y.</summary>
        public static void RingDir(int k, out float x, out float y)
        {
            RingDir(k, RingDots, out x, out y);
        }
    }
}
