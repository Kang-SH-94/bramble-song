// 역할: 서식지에서 목동이 악기를 불 때 함께 다니는 동료 라비가 어떻게 답하는지 정하는 규칙(엔진 없음).
//       1) 춤: 곁(ReactRange)에서 연주하면 박마다 통통 뛴다. 좋아하는 악기면 더 크게 뛰고 하트가 뜬다.
//       2) 따라 부르기: 곁에 동료가 있으면 한 박 뒤 울음으로 따라 부르고, 가락이 닿는 거리가 조금 넓어진다.
//       3) 신남: 좋아하는 악기로 토막을 이어 불면(ExciteStreak) "신났어요!" — 이번 나들이 테이밍이 조금 쉬워진다.
//          동료마다 하루 한 번(저장된 날짜로 막아 껐다 켜도 다시 안 됨). 반복으로 끝없이 얻는 보상이 없게 한다.
// 어디에 쓰나: Habitat/CompanionMusic(화면·소리)이 부른다. 테스트 CompanionMusicRulesTests.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class CompanionMusicRules
    {
        /// <summary>기능 스위치: 끄면 동료가 연주에 반응하지 않는다(예전과 같음).</summary>
        public static readonly bool Enabled = true;

        /// <summary>동료가 연주를 듣고 반응하는 거리(타일). 따라다니는 동료는 보통 이 안에 있다.</summary>
        public const double ReactRange = 3.0;

        /// <summary>동료가 따라 부를 때 가락이 닿는 거리(타일). 혼자일 때는 HabitatPhraseBook.HearRange(3.6).</summary>
        public const double EchoHearRange = 4.5;

        /// <summary>따라 부르는 울음은 목동 토막 시작 뒤 이만큼(박) 뒤에 낸다.</summary>
        public const double EchoDelayBeats = 1;

        /// <summary>좋아하는 악기로 이만큼 이어 불면 신난다.</summary>
        public const int ExciteStreakNeeded = 3;

        /// <summary>앞 토막과 이 토막 사이가 토막 길이의 이 배를 넘으면 "이어 불기"가 끊긴다.</summary>
        public const double StreakGapPhrases = 2.5;

        /// <summary>신난 동료가 있으면 이번 나들이 테이밍을 편안함 이만큼(0~100) 찬 채 시작한다.</summary>
        public const double ExcitedStartCalm = 10;

        // 뛰는 높이(설계 픽셀, Actor.Hop과 같은 단위). 좋아하지 않는 악기는 고개만 까딱하는 정도로 작게.
        public const float HopPlain = 1;
        public const float HopLiked = 3;
        public const float HopExcited = 5;

        /// <summary>
        /// 박 위치(소수)에 따른 뛰는 높이. 박 소리가 나는 바로 그 순간 가장 높고 다음 박 전까지 내려온다
        /// (박 앞에서 미리 올라가면 눈이 엇박에 바뀌어 보인다, BeatGlowRules와 같은 원칙). 박 위치가 음수면 0.
        /// </summary>
        public static float HopHeight(double beatPosition, float peak)
        {
            if (beatPosition < 0) return 0;
            double frac = beatPosition - System.Math.Floor(beatPosition);
            double fall = 1 - frac;
            return (float)(peak * fall * fall);
        }

        /// <summary>이 동료가 지금 연주를 듣는지(쓰러지지 않았고 곁에 있음).</summary>
        public static bool Hears(double distance, bool down)
        {
            return Enabled && !down && distance <= ReactRange;
        }

        /// <summary>오늘 이 동료가 아직 신날 수 있는지. 저장의 날짜가 오늘이 아니면 목록은 지난 날 것이라 무시한다.</summary>
        public static bool CanExcite(int savedDay, List<int> excitedIds, int today, int monsterId)
        {
            if (!Enabled) return false;
            if (savedDay != today || excitedIds == null) return true;
            return !excitedIds.Contains(monsterId);
        }

        /// <summary>
        /// 동료가 연주에 반응할지(춤·하트·따라 부르기·신남). 연주를 들을 다른 것이 가까이 있으면 동료는 가만히 있는다.
        /// 왜: 반딧불에게 들려주는데 "가시여우: 좋아하는 악기예요! 2/3"이 섞여 무엇이 된 것인지 헷갈렸다(사용자 지적 12-26).
        /// target = 가까이에서 듣는 것, busy = 합주·돌·부르기·노래 자리·악보 곡·덤비는 라비.
        /// </summary>
        public static bool Reacts(PlayTarget target, bool busy)
        {
            return Enabled && target == PlayTarget.None && !busy;
        }

        /// <summary>오늘 신났다고 적는다. 날이 바뀌었으면 목록을 비우고 새로 쓴다. 바뀐 날짜를 돌려준다.</summary>
        public static int MarkExcited(int savedDay, List<int> excitedIds, int today, int monsterId)
        {
            if (savedDay != today) excitedIds.Clear();
            if (!excitedIds.Contains(monsterId)) excitedIds.Add(monsterId);
            return today;
        }
    }

    /// <summary>
    /// 동료 하나가 좋아하는 악기로 이어 들은 토막 수. 다른 악기로 불거나 오래 쉬면 끊긴다.
    /// 동료마다 하나씩 만들어 둔다(토막마다 새로 만들지 않게).
    /// </summary>
    public sealed class ExciteStreak
    {
        private double lastAt = double.NegativeInfinity;
        public int Count { get; private set; }

        /// <summary>토막 하나를 듣는다. liked = 동료가 좋아하는 악기인지. 이어진 수를 돌려준다.</summary>
        public int Hear(bool liked, double now, double phraseSeconds)
        {
            if (!liked || now - lastAt > phraseSeconds * CompanionMusicRules.StreakGapPhrases) Count = 0;
            lastAt = now;
            if (liked) Count++;
            return Count;
        }

        public void Reset()
        {
            Count = 0;
            lastAt = double.NegativeInfinity;
        }
    }
}
