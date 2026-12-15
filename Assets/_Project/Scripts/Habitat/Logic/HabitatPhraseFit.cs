// 역할: 서식지에서 부는 가락 토막의 음 길이를 박 칸에 맞춰 자른다.
// 붙이는 곳: 없음(정적 함수). HabitatPlayer.Emit이 소리를 예약하기 전에 부른다.
// 왜: 사용자 지적(12-15) "박자에 비해 한 음이 너무 길다, 박자에 안 맞는 음악은 음악이 아니다".
//     소리 엔진의 토막(PhraseBook)은 달래기에서 끝 음을 1박 반~2박 반 끌도록 만들어져, 2박짜리 서식지 토막 칸을 넘겨
//     다음 토막과 겹쳐 울렸다. 또 서식지는 음 길이를 무시하고 소리 파일 길이대로 울려 박과 따로 놀았다.
//     이제 모든 음은 (1) 다음 음이 시작하기 전, (2) 토막 칸(2박) 끝 안에서, (3) 반 박(8분음표) 칸 끝에 맞춰 끝난다.
namespace BrambleSong.Logic
{
    public static class HabitatPhraseFit
    {
        /// <summary>음 사이를 살짝 띄우는 비율(칸의 8%). 같은 높이가 이어져도 박마다 새로 들리게.</summary>
        public const double Gap = 0.08;

        /// <summary>
        /// buffer[0..count)의 Length를 고친다(제자리, 할당 없음). stepSeconds = 반 박(초), slotSeconds = 토막 칸(초).
        /// 음은 Offset 순서라고 본다(PhraseBook이 그렇게 만든다). 칸 밖에서 시작하는 음은 Length 0(울리지 않음).
        /// </summary>
        public static void Fit(PhraseNote[] buffer, int count, double stepSeconds, double slotSeconds)
        {
            if (stepSeconds <= 0) return;
            for (int i = 0; i < count; i++)
            {
                double start = buffer[i].Offset;
                if (start >= slotSeconds - 1e-6)
                {
                    buffer[i].Length = 0;
                    continue;
                }
                double end = start + buffer[i].Length;
                // 끝을 반 박 칸 끝으로 맞춘다(짧은 꾸밈음은 그대로: 칸보다 짧으면 이미 박 안이다).
                if (buffer[i].Length >= stepSeconds * 0.75)
                    end = System.Math.Round(end / stepSeconds) * stepSeconds;
                bool cutByNext = false;
                if (i + 1 < count && buffer[i + 1].Offset < end)
                {
                    // 하프 훑기처럼 다음 음이 칸 사이에서 시작하면 그 음 시작에서 끝낸다(겹치지 않게, 틈은 다음 음이 메운다).
                    end = buffer[i + 1].Offset;
                    cutByNext = true;
                }
                if (end > slotSeconds) end = slotSeconds;
                double len = end - start;
                // 한 칸 이상이면 칸 끝 조금 앞에서 끊어 다음 박이 또렷하게 들리게.
                if (!cutByNext && len >= stepSeconds * 0.75) len -= stepSeconds * Gap;
                buffer[i].Length = len > 0 ? len : 0;
            }
        }
    }
}
