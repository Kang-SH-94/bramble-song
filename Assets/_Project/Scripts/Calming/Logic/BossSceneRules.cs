// 역할: 우두머리전 한 장면의 자리표. 우두머리는 왼쪽에서 오른쪽을, 동료와 목동은 오른쪽에서 왼쪽을 보며 같은 땅에 선다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). TamingSceneHud(1단계)·BossSceneCast(동료·목동, 2단계)가 읽는다. 테스트 BossSceneTests.
// 왜: 오른쪽 위에 붉은 막 무대 칸을 따로 두면 숲 풍경과 안 어울리고, 같은 우두머리가 두 곳에 보였다(사용자 12-26).
using System;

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
        /// <summary>판정 글 높이. 동료·목동 머리 위 하늘, 부르는 몸짓 이름(약 264부터) 위에 띄운다.</summary>
        public const float JudgeY = 158;
        /// <summary>콤보 숫자를 평소보다 옮기는 양(음수 = 위로).</summary>
        public const float ComboUp = -410;

        /// <summary>목동 모자·배낭까지의 오른쪽 끝. 알림 줄은 이보다 오른쪽에 쌓는다.</summary>
        public const float ShepherdRight = 548;

        // 2단계: 가운데 노트 길 양옆 아래
        public const float ConcertFootY = 1010, ConcertBossHeight = 380;
        /// <summary>2단계를 기다릴 때 알림 줄의 아래 끝. 동료·목동 머리 위.</summary>
        public const float WaitMessageY = 700;
        private const float BossX2 = 735, CompanionX2 = 640, ShepherdX2 = 835;
        /// <summary>그림 반 너비(크기 1일 때). 자리를 정할 때 쓴다.</summary>
        public const float BossHalf = 205, CompanionHalf = 112, ShepherdHalf = 105;
        /// <summary>화면 끝에서 띄우는 틈.</summary>
        public const float EdgeGap = 12;
        private const float SmallestScale = 0.7f;

        /// <summary>
        /// 2단계에서 설 자리. half는 화면 반 너비(설계 픽셀), keys는 노트 길 키 수. 자리는 화면 가운데에서의 거리다.
        /// 왜 셈하나: 16:10 화면이나 6·8키 넓은 길에서 그대로 두면 화면 밖으로 잘리거나 노트 길을 덮는다. 좁으면 셋을 함께 조금 줄인다.
        /// </summary>
        public static void ConcertSpots(float half, int keys, out float scale, out float bossX, out float companionX, out float shepherdX)
        {
            float road = RhythmRoad.ClearHalf(keys, ConcertFootY), room = half - EdgeGap - road;
            scale = Math.Max(SmallestScale, Math.Min(1f, room / (BossHalf * 2)));
            bossX = -Math.Min(half - EdgeGap - BossHalf * scale, Math.Max(BossX2, road + BossHalf * scale));
            shepherdX = Math.Min(half - EdgeGap - ShepherdHalf * scale, ShepherdX2);
            // 동료는 노트 길을 덮지 않는 만큼 바깥으로. 자리가 모자라면 목동 앞에 겹쳐 선다(동료가 앞이다).
            companionX = Math.Min(shepherdX - 80 * scale, Math.Max(CompanionX2, road + CompanionHalf * scale));
        }
    }
}
