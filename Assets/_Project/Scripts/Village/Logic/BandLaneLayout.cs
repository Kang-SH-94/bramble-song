// 역할: 공연 노트 길의 색 무리(손가락)와 두 손 사이 틈을 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcertHud가 길 색·길 자리를 그릴 때 부른다. EditMode 테스트 BandLaneLayoutTests.
// 왜: 6·8키에서 길마다 무지개색이 다 달라 어느 손가락인지 헷갈렸다(테스트 소감). 다른 리듬게임처럼
//     같은 손가락은 같은 색(왼손·오른손 거울 대칭)으로 칠하고, 가운데에 두 손을 나누는 틈을 둔다(승인된 시안).
//     4키는 지금 색(몸짓 색) 그대로 둔다.
namespace BrambleSong.Logic
{
    /// <summary>길 색 무리. 숫자는 BandConcertHud의 색 표 순서.</summary>
    public enum BandFinger
    {
        Index = 0,  // 검지: 금빛
        Middle = 1, // 중지: 하늘빛
        Ring = 2,   // 약지: 초록
        Pinky = 3,  // 새끼: 분홍
    }

    public static class BandLaneLayout
    {
        /// <summary>두 손 사이 틈 너비(논리 픽셀). 6·8키만.</summary>
        public const float HandGap = 8f;

        /// <summary>손가락 색을 쓰는 키 수인지(6·8키). 4키는 예전 몸짓 색.</summary>
        public static bool UsesFingerColors(int keyCount) => keyCount >= 6;

        /// <summary>
        /// 칸 번호(왼쪽부터)의 손가락. 가운데 두 칸이 검지이고 바깥으로 갈수록 중지·약지·새끼.
        /// 6키 S D F | J K L = 약지 중지 검지 | 검지 중지 약지, 8키는 바깥에 새끼가 더 붙는다.
        /// </summary>
        public static BandFinger FingerOf(int keyCount, int column)
        {
            int half = keyCount / 2;
            int fromCenter = column < half ? half - 1 - column : column - half; // 0 = 가운데(검지)
            if (fromCenter < 0) fromCenter = 0;
            if (fromCenter > 3) fromCenter = 3;
            return (BandFinger)fromCenter;
        }

        /// <summary>길 색 번호(0 하늘, 1 풀, 2 금, 3 분홍). 6·8키는 같은 손가락 같은 색, 4키는 몸짓 색(왼쪽부터 차례).</summary>
        public static int ColorIndex(int keyCount, int column)
        {
            if (!UsesFingerColors(keyCount)) return column & 3;
            switch (FingerOf(keyCount, column))
            {
                case BandFinger.Index: return 2;
                case BandFinger.Middle: return 0;
                case BandFinger.Ring: return 1;
                default: return 3;
            }
        }

        /// <summary>칸 앞에 더해지는 틈(논리 픽셀). 오른손 칸들만 틈만큼 오른쪽으로 민다.</summary>
        public static float GapBefore(int keyCount, int column)
        {
            return UsesFingerColors(keyCount) && column >= keyCount / 2 ? HandGap : 0f;
        }

        /// <summary>길 전체에 더해지는 틈 너비(논리 픽셀).</summary>
        public static float TotalGap(int keyCount) => UsesFingerColors(keyCount) ? HandGap : 0f;
    }
}
