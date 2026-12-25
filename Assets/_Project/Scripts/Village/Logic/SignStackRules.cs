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
        /// 사람 머리·느낌표에 살짝 걸린 이름표를 옆으로 비킨다. 자기 그림 가운데(centerX) 양옆 keep만큼은 계속 덮고 있어야 하고,
        /// 다른 사람·다른 이름표·화면 끝에 새로 걸리면 그대로 둔다(그때는 LiftOverPeople이 위로 올린다).
        /// </summary>
        public static void SlideBesidePeople(float[] centerX, float[] left, float[] bottom, float[] width, float height, bool[] active, float gap, float keep,
            float screenLeft, float screenRight, float[] personLeft, float[] personTop, float[] personWidth, float[] personHeight)
        {
            for (int i = 0; i < left.Length; i++)
            {
                if (!active[i]) continue;
                int hit = HitPerson(left[i], bottom[i], width[i], height, personLeft, personTop, personWidth, personHeight);
                if (hit < 0) continue;
                float toLeft = personLeft[hit] - gap - width[i], toRight = personLeft[hit] + personWidth[hit] + gap;
                bool leftFirst = left[i] - toLeft <= toRight - left[i];
                for (int t = 0; t < 2; t++)
                {
                    float x = (t == 0) == leftFirst ? toLeft : toRight;
                    if (x > centerX[i] - keep || x + width[i] < centerX[i] + keep) continue;
                    if (x < screenLeft + gap || x + width[i] > screenRight - gap) continue;
                    if (HitPerson(x, bottom[i], width[i], height, personLeft, personTop, personWidth, personHeight) >= 0) continue;
                    bool free = true;
                    for (int j = 0; j < left.Length && free; j++)
                        free = j == i || !active[j] || x >= left[j] + width[j] + gap || left[j] >= x + width[i] + gap
                            || bottom[i] - height >= bottom[j] + gap || bottom[j] - height >= bottom[i] + gap;
                    if (!free) continue;
                    left[i] = x;
                    break;
                }
            }
        }

        private static int HitPerson(float left, float bottom, float width, float height,
            float[] personLeft, float[] personTop, float[] personWidth, float[] personHeight)
        {
            for (int p = 0; p < personLeft.Length; p++)
            {
                if (personWidth[p] <= 0) continue; // 마을에 없는 사람
                if (left >= personLeft[p] + personWidth[p] || left + width <= personLeft[p]) continue;
                if (bottom <= personTop[p] || bottom - height >= personTop[p] + personHeight[p]) continue;
                return p;
            }
            return -1;
        }

        /// <summary>
        /// 사람 머리(와 그 위 퀘스트 느낌표)에 걸리는 이름표를 그 위로 올린다. 게시판 이름표가 소소 얼굴과 느낌표를 덮었다(12-23 화면 확인).
        /// 사람 칸은 왼쪽·위 끝·너비·높이(화면 픽셀, 아래로 갈수록 큰 y). 이름표가 두 사람에 걸릴 수 있어 더 올릴 것이 없을 때까지 본다.
        /// </summary>
        public static void LiftOverPeople(float[] left, float[] bottom, float[] width, float height, bool[] active, float gap,
            float[] personLeft, float[] personTop, float[] personWidth, float[] personHeight)
        {
            for (int i = 0; i < left.Length; i++)
            {
                if (!active[i]) continue;
                for (int pass = 0; pass <= personLeft.Length; pass++)
                {
                    bool moved = false;
                    for (int p = 0; p < personLeft.Length; p++)
                    {
                        if (personWidth[p] <= 0) continue; // 마을에 없는 사람
                        if (left[i] >= personLeft[p] + personWidth[p] || left[i] + width[i] <= personLeft[p]) continue;
                        if (bottom[i] <= personTop[p] || bottom[i] - height >= personTop[p] + personHeight[p]) continue;
                        bottom[i] = personTop[p] - gap;
                        moved = true;
                    }
                    if (!moved) break;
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
