// 역할: 소리 자리(AudioSource 묶음)가 모자랄 때 어느 자리를 다시 쓸지 고르는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). AudioService가 예약 음(가락 토막·공연 반주·효과음 예약)을 걸 때 부른다.
// 왜: 예전에는 자리를 차례대로 돌려 썼다. 노트가 아주 빽빽한 곡(나중에 플레이어가 만든 곡)에서는 0.25초 앞서 예약해 둔,
//     아직 울리지도 않은 음의 자리를 다음 음이 빼앗아 음이 통째로 사라질 수 있다(소리가 빠져 박이 어긋나 들린다).
//     그래서 ① 빈 자리 ② 이미 울리기 시작한 가장 오래된 음 ③ (모두 앞으로 울릴 음이면) 가장 먼저 울릴 음 순서로 고른다.
//     ③은 0.25초 안에 자리 수보다 많은 음이 몰린 경우뿐이라 악보 한계(BandChartLimits)로 거의 생기지 않는다.
// 성능: 배열만 훑는다(매 음 예약마다 불려도 메모리를 새로 쓰지 않는다).
namespace BrambleSong.Logic
{
    public static class VoiceStealRules
    {
        /// <summary>
        /// 예약 효과음(박 소리·라비 울음·타격음) 자리 수. 한 프레임에 이보다 많이 예약하면 먼저 울릴 소리부터 사라진다(③).
        /// 그래서 예약하는 쪽은 바로 앞(0.25초) 것만 건다. 테이밍은 TamingCountSoundTests가 지킨다.
        /// </summary>
        public const int ScheduledVoices = 12;

        /// <summary>
        /// 다시 쓸 자리 번호를 고른다. start[i] = 그 자리 음이 울리기 시작하는(했던) 소리 시각, until[i] = 다 울리고 끝나는 시각
        /// (0 이하 = 비어 있음). now = 지금 소리 시각. from = 같은 조건이면 여기부터 찾는다(돌려 쓰기 순서 유지).
        /// </summary>
        public static int Pick(double[] start, double[] until, double now, int from)
        {
            int n = start.Length;
            if (n == 0) return -1;
            if (from < 0 || from >= n) from = 0;
            int oldestStarted = -1, earliestFuture = -1;
            for (int k = 0; k < n; k++)
            {
                int i = (from + k) % n;
                // ① 비었거나 다 울린 자리: 바로 쓴다.
                if (until[i] <= now) return i;
                if (start[i] <= now)
                {
                    if (oldestStarted < 0 || start[i] < start[oldestStarted]) oldestStarted = i;
                }
                else if (earliestFuture < 0 || start[i] < start[earliestFuture]) earliestFuture = i;
            }
            // ② 울리는 중인 가장 오래된 음(끝 꼬리라 빠져도 티가 덜 난다). ③ 없으면 가장 먼저 울릴 음.
            return oldestStarted >= 0 ? oldestStarted : earliestFuture;
        }
    }
}
