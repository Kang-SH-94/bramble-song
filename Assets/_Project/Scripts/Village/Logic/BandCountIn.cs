// 역할: 공연 시작 전 4박 카운트다운(4·3·2·1) 규칙. 준비 시간 길이와 지금 보여 줄 숫자를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert(박 소리 예약)·BandConcertHud(숫자)가 부른다. EditMode 테스트 BandCountInTests.
// 왜: 공연이 "준비…" 글만 띄우고 박 없이 시작해서 첫 노트 박을 잡을 수 없었다(테스트 소감). 달래기처럼 박에 맞춰 4박을 센다.
namespace BrambleSong.Logic
{
    public static class BandCountIn
    {
        /// <summary>세는 박 수.</summary>
        public const int Beats = 4;
        /// <summary>노트가 위에서 판정선까지 내려올 가장 짧은 시간(초). 빠른 곡이라도 첫 노트가 길 중간에서 갑자기 나타나지 않게.</summary>
        public const double MinLeadSeconds = 2.0;
        /// <summary>
        /// 보통 노트 속도(100%)에서 노트가 길 맨 위에 나타나 판정선까지 내려오는 시간(초). 고른 속도의 시간은 BandNoteSpeed.ApproachSeconds.
        /// 곡 시각 t의 노트는 t - (내려오는 시간)부터 보인다. 카운트 동안 노트가 안 보이게 하는 규칙(BandConcertChart)도 이 값을 쓴다.
        /// </summary>
        public const double ApproachSeconds = 2.0;
        /// <summary>시작 버튼 소리와 첫 박이 겹치지 않게 두는 틈(초).</summary>
        public const double Gap = 0.25;

        /// <summary>시작 버튼을 누른 뒤 곡 첫 칸까지의 시간(초). 4박이 다 들어가고 노트가 내려올 시간도 된다.</summary>
        public static double LeadSeconds(double beatSeconds)
        {
            double beats = Beats * beatSeconds;
            return (beats > MinLeadSeconds ? beats : MinLeadSeconds) + Gap;
        }

        /// <summary>곡 시각 noteTime의 노트가 지금(now) 화면 길 위에 보이는가(위에서 내려오는 중이거나 판정선 근처). 보통 노트 속도.</summary>
        public static bool IsOnScreen(double noteTime, double now)
        {
            return IsOnScreen(noteTime, now, ApproachSeconds);
        }

        /// <summary>노트가 내려오는 시간(approachSeconds, BandNoteSpeed)을 정해서 본다.</summary>
        public static bool IsOnScreen(double noteTime, double now, double approachSeconds)
        {
            double ahead = noteTime - now;
            return ahead <= approachSeconds && ahead >= -0.5;
        }

        /// <summary>곡 첫 칸 시각 start까지 남은 박 숫자(4·3·2·1). 세기 전이나 시작 뒤면 0.</summary>
        public static int Left(double now, double start, double beatSeconds)
        {
            if (now >= start || beatSeconds <= 0) return 0;
            int left = (int)System.Math.Ceiling((start - now) / beatSeconds - 1e-9);
            return left >= 1 && left <= Beats ? left : 0;
        }
    }
}
