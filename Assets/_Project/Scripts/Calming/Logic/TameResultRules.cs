// 역할: "길들였어요!" 테이밍 결과 창의 나타나는 순서 시간표. 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (TameResultWindow가 부른다).
// 왜: 다녀왔어요 창처럼 라비 → 능력치 → 등급 도장 → 연주 카드 → 받은 것 순으로 하나씩 나와야 보람이 느껴진다(사용자 요청).
//     튀어나오기·숫자 올라가기 계산은 VisitResultRules(Progress·Pop·CountValue)를 같이 쓴다.

namespace BrambleSong.Logic
{
    public static class TameResultRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 처음부터 모두 다 보인 모습(움직임 없음).</summary>
        public static readonly bool Animate = true;

        /// <summary>창이 커지며 나타나는 시간(초).</summary>
        public const double OpenSeconds = 0.3;
        /// <summary>라비 그림이 튀어나오기 시작하는 때(초).</summary>
        public const double LabiAt = 0.5;
        /// <summary>능력치 칩(체력·힘·빠르기) 첫 칩과 칩 사이 간격(초).</summary>
        public const double StatAt = 0.95, StatGap = 0.12;
        /// <summary>연주 등급 도장이 찍히는 때와 걸리는 시간(초). 크게 시작해 제자리로 줄어든다.</summary>
        public const double RankAt = 1.35, StampSeconds = 0.28;
        /// <summary>연주 카드(완벽·좋아요·놓침·최고 콤보) 첫 카드와 간격(초).</summary>
        public const double RowAt = 1.7, RowGap = 0.12;
        /// <summary>받은 것 카드(멜·송곳니·목장·경험치) 첫 카드와 간격(초).</summary>
        public const double CardAt0 = 2.25, CardGap = 0.25;
        /// <summary>결과 창 아이콘 그림 키(Art/Source/Shared/icons_hud.txt). 없으면 임시 색 덩어리가 보이므로 테스트로 지킨다.</summary>
        public const string IconHp = "icon.hud.hp", IconPower = "icon.hud.power", IconSpeed = "icon.hud.speed",
            IconPerfect = "icon.hud.perfect", IconGood = "icon.hud.good", IconMiss = "icon.hud.miss", IconCombo = "icon.hud.combo", IconRanch = "icon.hud.ranch";
        public static readonly string[] IconKeys = { IconHp, IconPower, IconSpeed, IconPerfect, IconGood, IconMiss, IconCombo, IconRanch };

        /// <summary>한 칸이 커지는 시간(초).</summary>
        public const double PopSeconds = 0.25;

        /// <summary>나무 테 두께(UiSkin.Frame: 바깥 선 + 나무 3 + 안쪽 선 = 5칸).</summary>
        public const int FrameThickness = 5;
        /// <summary>받은 것 카드 안 글 칸을 양쪽에서 비키는 칸 수. 테 두께보다 커야 글 끝이 테에 걸리지 않는다(12-17 "목장에 두면 하루" 잘림).</summary>
        public const int CardTextInset = 7;

        public static double StatAtOf(int i) { return StatAt + (i < 0 ? 0 : i) * StatGap; }
        public static double RowAtOf(int i) { return RowAt + (i < 0 ? 0 : i) * RowGap; }
        public static double CardAt(int i) { return CardAt0 + (i < 0 ? 0 : i) * CardGap; }

        /// <summary>모든 카드와 숫자가 끝나는 때(초). 이 뒤에 설명 줄과 "계속" 키를 보인다.</summary>
        public static double DoneAt(int cardCount)
        {
            double rows = RowAtOf(3) + PopSeconds + VisitResultRules.CountSeconds;
            double cards = cardCount <= 0 ? 0 : CardAt(cardCount - 1) + PopSeconds + VisitResultRules.CountSeconds;
            return cards > rows ? cards : rows;
        }

        /// <summary>등급 도장 크기 배율: 2.2배에서 1배로 줄어든다(넘지 않고 멈춤). 찍히기 전에는 0.</summary>
        public static double StampScale(double now)
        {
            if (now < RankAt) return 0;
            double p = VisitResultRules.Progress(now, RankAt, StampSeconds);
            double e = 1 - (1 - p) * (1 - p) * (1 - p);
            return 1 + 1.2 * (1 - e);
        }
    }
}
