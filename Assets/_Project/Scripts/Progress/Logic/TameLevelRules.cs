// 역할: 라비 등급(★)마다 알맞은 목동 레벨을 정하고, 목동 레벨이 모자라면 테이밍 중 경계가 더 빨리 오르게,
// 너무 모자라면 아예 테이밍을 못 하게 하는 규칙. 엔진 없는 Logic 코드(서식지 숨은 라비·사나운 라비가 함께 쓴다).
// 왜: 첫 지역에서 ★5 폭풍매를 만나 힘들게 싸우고도 테이밍하지 못했다(12-17 사용자 지적).
//     "너무 낮은 레벨로 높은 레벨 라비를 테이밍 못 하게, 레벨 차이에 따라 경계 오르는 값 조정".
namespace BrambleSong.Logic
{
    public static class TameLevelRules
    {
        /// <summary>기능 스위치. false면 레벨과 상관없이 예전처럼 테이밍한다.</summary>
        public static readonly bool Enabled = true; // const면 "닿지 않는 코드" 경고가 나서 readonly로 둔다

        /// <summary>이만큼 이상 레벨이 모자라면 테이밍을 시작할 수 없다.</summary>
        public const int BlockGap = 3;

        /// <summary>한 레벨 모자랄 때마다 경계가 더 오르는 비율(0.35 = 35%).</summary>
        public const double AlertPerLevel = 0.35;

        // ★1~★5에 알맞은 목동 레벨(★1·2 Lv1, ★3 Lv3, ★4 Lv5, ★5 Lv7). 서식지가 열리는 레벨과 맞췄다(샘가 Lv3, 늪 Lv5, 동굴 Lv7).
        private static readonly int[] recommended = { 1, 1, 1, 3, 5, 7 };

        /// <summary>이 등급 라비에 알맞은 목동 레벨(라비 레벨).</summary>
        public static int RecommendedLevel(int grade)
        {
            if (grade < 1) grade = 1;
            if (grade >= recommended.Length) grade = recommended.Length - 1;
            return recommended[grade];
        }

        /// <summary>모자란 레벨 수(0이면 넉넉함).</summary>
        public static int Gap(int grade, int shepherdLevel)
        {
            if (!Enabled) return 0;
            int g = RecommendedLevel(grade) - shepherdLevel;
            return g > 0 ? g : 0;
        }

        public static bool CanTame(int grade, int shepherdLevel)
        {
            return Gap(grade, shepherdLevel) < BlockGap;
        }

        /// <summary>테이밍 중 경계가 오르는 배수. 모자란 레벨마다 35%씩 더 오른다.</summary>
        public static double AlertMultiplier(int gap)
        {
            return gap > 0 ? 1.0 + AlertPerLevel * gap : 1.0;
        }
    }
}
