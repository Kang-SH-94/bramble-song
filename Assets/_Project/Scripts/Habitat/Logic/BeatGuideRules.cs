// 역할: 서식지 연주 자세의 박자 길잡이(가이드 리듬) 규칙. 반주가 화음만 깔려 박을 느끼기 어렵다는 지적(12-15)에
//       조용한 북 박(마디 첫 박은 낮고 조금 크게, 나머지는 높고 작게)과 화면 박 점 네 개로 박을 알려 준다.
// 붙이는 곳: 없음(정적 함수). HabitatPlayer가 소리를 예약하고 HabitatScreen이 박 점을 그린다.
namespace BrambleSong.Logic
{
    public static class BeatGuideRules
    {
        /// <summary>기능 스위치: 끄면 길잡이 북 소리와 박 점을 내지 않는다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        public const int BeatsPerBar = 4;
        /// <summary>미리 예약하는 거리(초). 프레임이 끊겨도 박이 빠지지 않게 조금 앞서 예약한다.</summary>
        public const double LookAheadSeconds = 0.3;

        /// <summary>박 번호(0부터)의 마디 안 자리(0~3).</summary>
        public static int BeatInBar(long beat)
        {
            long r = beat % BeatsPerBar;
            return (int)(r < 0 ? r + BeatsPerBar : r);
        }

        /// <summary>길잡이 북 음 높이: 첫 박은 낮은 북, 나머지는 높은 북(어디가 마디 처음인지 들리게).</summary>
        public static int MidiFor(long beat)
        {
            return BeatInBar(beat) == 0 ? PhraseBook.DrumLow : PhraseBook.DrumHigh;
        }

        /// <summary>길잡이 북 음량: 귀가 피로하지 않게 작게(작업 규칙 10번 소리). 토막(0.9)보다 훨씬 작다.</summary>
        public static float VolumeFor(long beat)
        {
            return BeatInBar(beat) == 0 ? 0.22f : 0.12f;
        }

        /// <summary>박 위치(소수)에서 그 박 안 진행(0~1). 박 점이 박마다 밝았다가 흐려지는 데 쓴다.</summary>
        public static double Phase(double beatPosition)
        {
            double f = beatPosition - System.Math.Floor(beatPosition);
            return f;
        }
    }
}
