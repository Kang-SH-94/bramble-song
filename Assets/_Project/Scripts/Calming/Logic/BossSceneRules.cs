// 역할: 우두머리전 한 장면의 자리표. 우두머리는 왼쪽에서 오른쪽을, 동료와 목동은 오른쪽에서 왼쪽을 보며 같은 땅에 선다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). TamingSceneHud(1단계)·BossSceneCast(동료·목동, 2단계)가 읽는다. 테스트 BossSceneTests.
// 왜: 오른쪽 위에 붉은 막 무대 칸을 따로 두면 숲 풍경과 안 어울리고, 같은 우두머리가 두 곳에 보였다(사용자 12-26).
namespace BrambleSong.Logic
{
    public static class BossSceneRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 오른쪽 위 무대 칸이 돌아온다.</summary>
        public static readonly bool Enabled = true;

        // 설계 픽셀(화면 높이 1080). X는 화면 가운데에서의 거리, 키는 그림 칸 높이.
        public const float BossX = -120, CompanionX = 235, ShepherdX = 440;
        public const float CompanionHeight = 270, ShepherdHeight = 270;
        /// <summary>목동은 동료보다 반 걸음 뒤(위)에 선다: 동료가 앞에서 우두머리와 겨룬다.</summary>
        public const float ShepherdFootUp = 16;
        /// <summary>판정 글 높이. 동료·목동 머리 위 하늘에 띄운다.</summary>
        public const float JudgeY = 226;
        /// <summary>콤보 숫자를 평소보다 옮기는 양(음수 = 위로).</summary>
        public const float ComboUp = -410;

        // 2단계: 가운데 노트 길 양옆 아래
        public const float ConcertFootY = 1010, ConcertBossX = -735, ConcertBossHeight = 380;
        public const float ConcertCompanionX = 640, ConcertShepherdX = 835;
    }
}
