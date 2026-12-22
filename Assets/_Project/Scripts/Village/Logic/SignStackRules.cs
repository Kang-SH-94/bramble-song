// 역할: 마을 이름표("부화장 터", "떠돌이 상인이 왔어요" 등)가 서로 겹치거나 화면 밖으로 잘리지 않게 자리를 고른다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillagePlotSigns가 그리기 전에 부른다.
// 왜: 이름표를 정한 높이(밑동 + 1.9타일)에 띄우다 보니 공사 터 팻말 판과 겹쳐 보였고(사용자 지적),
//     나란히 붙은 터(부화장·공방)의 이름표끼리도 맞닿았다. 그래서 (1) 이름표 아래 끝을 그림 위 끝 + 간격에 두고,
//     (2) 앞서 놓은 이름표와 겹치면 그 위로 올리고, (3) 화면 왼쪽·오른쪽 끝에서는 안으로 당긴다.
// 좌표는 GUI 기준(아래로 갈수록 y가 크다).
namespace BrambleSong.Logic
{
    public static class SignStackRules
    {
        /// <summary>
        /// 이름표 자리를 고른다. centerX·bottom은 그림 위 끝에서 잡은 처음 자리, 결과는 같은 배열에 다시 쓴다(왼쪽 위 x는 left에).
        /// active가 false인 칸은 건너뛴다. gap은 이름표끼리 띄울 간격, 화면은 screenLeft~screenRight.
        /// 매 프레임 불리므로 새 메모리를 만들지 않는다.
        /// </summary>
        public static void Resolve(float[] centerX, float[] bottom, float[] width, float height, bool[] active,
            float screenLeft, float screenRight, float gap, float[] left)
        {
            int n = centerX.Length;
            for (int i = 0; i < n; i++)
            {
                if (!active[i]) continue;
                // 화면 끝에서는 안으로 당긴다(글이 잘리지 않게).
                float l = centerX[i] - width[i] / 2;
                if (l < screenLeft + gap) l = screenLeft + gap;
                if (l + width[i] > screenRight - gap) l = screenRight - gap - width[i];
                left[i] = l;
                // 앞서 놓은 이름표와 겹치면 그 위로 올린다. 올린 자리가 또 다른 것과 겹칠 수 있어 다시 처음부터 본다.
                bool moved = true;
                int guard = 0;
                while (moved && guard++ < n)
                {
                    moved = false;
                    for (int j = 0; j < i; j++)
                    {
                        if (!active[j]) continue;
                        bool overlapX = left[i] < left[j] + width[j] + gap && left[j] < left[i] + width[i] + gap;
                        bool overlapY = bottom[i] - height < bottom[j] + gap && bottom[j] - height < bottom[i] + gap;
                        if (overlapX && overlapY)
                        {
                            bottom[i] = bottom[j] - height - gap;
                            moved = true;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// HUD 칸(왼쪽 위 목동·목표·이야기 등)에 걸리는 이름표를 끈다. 화면 끝으로 당겨진 이름표가 "목동 Lv" 칸을 덮었다(사용자 지적, 12-22).
        /// 이름표를 그리기 전에 부른다: 그린 뒤에는 이름표 자신도 HUD 칸으로 적혀 있다.
        /// </summary>
        public static void HideUnderHud(ScreenZones hud, float[] left, float[] bottom, float[] width, float height, bool[] active)
        {
            for (int i = 0; i < left.Length; i++)
                if (active[i] && hud.Blocked(left[i], bottom[i] - height, width[i], height)) active[i] = false;
        }
    }
}
