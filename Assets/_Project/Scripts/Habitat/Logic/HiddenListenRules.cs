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

        /// <summary>
        /// 앞 토막이 끝난 뒤 이 박 수 안에 다음 토막이 시작되면 "이어 분" 것으로 친다(박 기준).
        /// 초(1.5초)로 재면 화면 박 점과 따로 놀아 언제 눌러야 이어지는지 알 수 없었다(사용자 지적).
        /// 2박 = 토막 한 칸만큼 쉬어도 이어진다.
        /// </summary>
        public const double GraceBeats = 2;

        /// <summary>이어 불기 화면 상태.</summary>
        public enum StreakPhase { None = 0, Sounding = 1, Window = 2 }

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
            lastEndBeat = double.NegativeInfinity;
        }

        // 박 기준 기록: 마지막 토막이 끝나는 박(반주 첫 박부터 센 위치).
        private double lastEndBeat = double.NegativeInfinity;

        /// <summary>마지막 토막이 끝나는 박.</summary>
        public double LastEndBeat { get { return lastEndBeat; } }

        /// <summary>이 박이 지나기 전에 다음 토막이 시작돼야 이어진다.</summary>
        public double DeadlineBeat { get { return lastEndBeat + HiddenListenRules.GraceBeats; } }

        /// <summary>토막 하나가 startBeat 박에 시작한다(박 기준). 지금까지 이어 분 토막 수를 돌려준다.</summary>
        public int HearAtBeat(double startBeat)
        {
            if (Count > 0 && startBeat > DeadlineBeat + 1e-6) Count = 0;
            lastEndBeat = startBeat + HabitatPhraseBook.PhraseBeats;
            Count++;
            return Count;
        }

        /// <summary>이어 불던 중인데 마감 박이 지났다(끊김).</summary>
        public bool Expired(double beatPosition)
        {
            return Count > 0 && beatPosition > DeadlineBeat;
        }

        /// <summary>지금 화면에 보일 상태: 토막이 울리는 중(다음 키를 미리 눌러 두면 이어진다) / 지금 눌러야 하는 틈 / 없음.</summary>
        public HiddenListenRules.StreakPhase PhaseAt(double beatPosition)
        {
            if (Count <= 0 || beatPosition > DeadlineBeat) return HiddenListenRules.StreakPhase.None;
            return beatPosition < lastEndBeat ? HiddenListenRules.StreakPhase.Sounding : HiddenListenRules.StreakPhase.Window;
        }

        /// <summary>틈에서 남은 비율(1 → 0). 틈이 아니면 1.</summary>
        public double WindowLeft01(double beatPosition)
        {
            if (beatPosition <= lastEndBeat) return 1;
            double left = (DeadlineBeat - beatPosition) / HiddenListenRules.GraceBeats;
            return left < 0 ? 0 : left > 1 ? 1 : left;
        }
    }
}
