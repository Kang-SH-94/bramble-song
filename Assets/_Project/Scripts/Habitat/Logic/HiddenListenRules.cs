// 역할: 숨은 라비가 모습을 드러내려면 좋아하는 악기로 가락을 몇 토막 이어 불어야 하는지 정하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음 (정적 도구 + 작은 기록 클래스). HabitatController.ListenTarget이 쓴다.
// 왜: 예전엔 좋아하는 악기로 아무 키 한 번만 눌러도 바로 나와 어색했다(서식지 시험 소감).
// 이제 끊지 않고 세 토막 이상(라비 등급이 높을수록 더) 들려줘야 나온다.
namespace BrambleSong.Logic
{
    public static class HiddenListenRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 한 토막에 바로 나온다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>앞 토막이 끝난 뒤 이만큼(초) 안에 다음 토막을 불어야 "이어 분" 것으로 친다.</summary>
        public const double MaxPauseSeconds = 1.5;

        /// <summary>모습을 드러내는 데 필요한 토막 수. 가장 적어도 3, 등급(★1~5)이 높을수록 늘어난다.</summary>
        public static int RequiredPhrases(int grade)
        {
            if (!Enabled) return 1;
            if (grade >= 5) return 5;
            if (grade >= 3) return 4;
            return 3;
        }
    }

    /// <summary>숨은 라비 덤불 하나에 이어 분 토막 수 기록. 쉬는 틈이 길면 처음부터 다시 센다.</summary>
    public sealed class PhraseStreak
    {
        private double lastAt = double.NegativeInfinity;

        public int Count { get; private set; }

        /// <summary>토막 하나를 불었다(now: 토막 시작 시각, phraseSeconds: 토막 길이). 지금까지 이어 분 토막 수를 돌려준다.</summary>
        public int Hear(double now, double phraseSeconds)
        {
            if (now - lastAt > phraseSeconds + HiddenListenRules.MaxPauseSeconds) Count = 0;
            lastAt = now;
            Count++;
            return Count;
        }

        public void Reset()
        {
            Count = 0;
            lastAt = double.NegativeInfinity;
        }
    }
}
