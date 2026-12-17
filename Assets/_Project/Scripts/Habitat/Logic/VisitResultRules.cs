// 역할: "다녀왔어요" 결과 창의 나타나는 순서와 숫자 올라가기 시간표. 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (VisitResultWindow가 부른다).
// 왜: 가져온 것이 하나씩 차례로 나타나고 숫자가 올라가야 보람이 느껴진다(사용자 요청). 순서·시간을 한곳에 두어 테스트로 지킨다.
using System;

namespace BrambleSong.Logic
{
    public static class VisitResultRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 처음부터 모두 다 보인 모습(움직임 없음).</summary>
        public static readonly bool Animate = true;

        /// <summary>창이 커지며 나타나는 시간(초).</summary>
        public const double OpenSeconds = 0.3;
        /// <summary>라비 그림이 튀어나오기 시작하는 때(초).</summary>
        public const double LabiAt = 0.55;
        /// <summary>라비 그림이 튀어나오는 데 걸리는 시간(초).</summary>
        public const double PopSeconds = 0.45;
        /// <summary>첫 카드가 나타나는 때(초). 라비가 없으면 더 일찍.</summary>
        public const double FirstCardAt = 1.05, FirstCardAtNoLabi = 0.6;
        /// <summary>카드 사이 간격(초).</summary>
        public const double CardGap = 0.3;
        /// <summary>숫자가 0에서 끝 값까지 올라가는 시간(초).</summary>
        public const double CountSeconds = 0.5;

        public static double CardAt(int index, bool hasLabi)
        {
            return (hasLabi ? FirstCardAt : FirstCardAtNoLabi) + Math.Max(0, index) * CardGap;
        }

        /// <summary>모든 카드와 숫자가 끝나는 때(초). 이 뒤에 "계속" 키를 보인다.</summary>
        public static double DoneAt(int cardCount, bool hasLabi)
        {
            if (cardCount <= 0) return hasLabi ? LabiAt + PopSeconds : OpenSeconds;
            return CardAt(cardCount - 1, hasLabi) + PopSeconds + CountSeconds;
        }

        /// <summary>0~1 진행(나타난 뒤 지난 시간 / 걸리는 시간).</summary>
        public static double Progress(double now, double at, double seconds)
        {
            if (seconds <= 0) return now >= at ? 1 : 0;
            return Math.Max(0, Math.Min(1, (now - at) / seconds));
        }

        /// <summary>
        /// 지금 보일 숫자. 카드가 다 커진 뒤(PopSeconds) 0부터 올라 CountSeconds 뒤 끝 값에 닿는다. 끝 값을 넘지 않는다.
        /// </summary>
        public static int CountValue(int target, double now, double cardAt)
        {
            if (target <= 0) return target;
            double p = Progress(now, cardAt + PopSeconds, CountSeconds);
            // 처음에는 빨리, 끝에서 천천히(ease-out): 마지막 숫자가 눈에 머문다
            p = 1 - (1 - p) * (1 - p);
            int v = (int)Math.Round(target * p);
            return Math.Max(0, Math.Min(target, v));
        }

        /// <summary>튀어나오기(0→1, 잠깐 1을 넘었다 돌아옴). back ease-out.</summary>
        public static double Pop(double p)
        {
            p = Math.Max(0, Math.Min(1, p));
            const double c1 = 1.70158, c3 = c1 + 1;
            return 1 + c3 * Math.Pow(p - 1, 3) + c1 * Math.Pow(p - 1, 2);
        }
    }
}
