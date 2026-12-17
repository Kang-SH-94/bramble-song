// 역할: 공연 결과 창의 나타나는 순서 시간표. 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (BandResultWindow가 부른다).
// 왜: 다녀왔어요·길들였어요 창처럼 악단 → 등급 도장 → 점수 올라가기 → 판정 카드 → 소식 줄 순으로 하나씩 나와야 보람이 느껴진다(사용자 요청).

namespace BrambleSong.Logic
{
    public static class BandResultRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 처음부터 모두 다 보인 모습(움직임 없음).</summary>
        public static readonly bool Animate = true;

        public const double OpenSeconds = 0.3;
        /// <summary>악단(라비들)이 하나씩 무대에 올라오는 첫 때와 간격(초).</summary>
        public const double SeatAt = 0.45, SeatGap = 0.1;
        /// <summary>등급 도장이 찍히는 때(초).</summary>
        public const double RankAt = 1.1, StampSeconds = 0.28;
        /// <summary>점수가 0에서 끝 값까지 올라가는 때와 시간(초).</summary>
        public const double ScoreAt = 1.2, ScoreSeconds = 0.9;
        /// <summary>판정 카드(완벽·좋아요·놓침·홀드·최대 콤보) 첫 카드와 간격(초).</summary>
        public const double CardAt0 = 1.5, CardGap = 0.12;
        public const double PopSeconds = 0.25;
        /// <summary>소식 줄(보상·새 궁합·새 곡) 첫 줄과 간격(초).</summary>
        public const double NoteGap = 0.15;

        /// <summary>판정 카드 수(완벽·좋아요·놓침·홀드·최대 콤보).</summary>
        public const int CardCount = 5;

        /// <summary>결과 창 아이콘 그림 키. 없으면 임시 색 덩어리가 보이므로 테스트로 지킨다.</summary>
        public const string IconHold = "icon.hud.hold";

        public static double SeatAtOf(int i) { return SeatAt + (i < 0 ? 0 : i) * SeatGap; }
        public static double CardAt(int i) { return CardAt0 + (i < 0 ? 0 : i) * CardGap; }
        public static double NoteAt(int i) { return CardAt(CardCount - 1) + PopSeconds + (i < 0 ? 0 : i) * NoteGap; }

        /// <summary>모든 것이 다 나온 때(초). 이 뒤에 버튼을 보인다.</summary>
        public static double DoneAt(int noteCount)
        {
            double score = ScoreAt + ScoreSeconds;
            double notes = NoteAt(noteCount <= 0 ? 0 : noteCount - 1) + PopSeconds;
            return score > notes ? score : notes;
        }

        /// <summary>지금 보일 점수(처음엔 빨리, 끝에서 천천히). 끝 값을 넘지 않는다.</summary>
        public static int ScoreValue(int target, double now)
        {
            if (target <= 0) return target;
            double p = VisitResultRules.Progress(now, ScoreAt, ScoreSeconds);
            p = 1 - (1 - p) * (1 - p) * (1 - p);
            int v = (int)System.Math.Round(target * p);
            return v < 0 ? 0 : v > target ? target : v;
        }

        /// <summary>등급 도장 크기 배율: 2.2배에서 1배로 줄어든다. 찍히기 전에는 0.</summary>
        public static double StampScale(double now)
        {
            if (now < RankAt) return 0;
            double p = VisitResultRules.Progress(now, RankAt, StampSeconds);
            return 1 + 1.2 * (1 - p) * (1 - p) * (1 - p);
        }
    }
}
