// 역할: "부치지 못한 편지"에서 마을을 배경으로 이야기하는 장면의 자리표. 목동이 소소 옆 어디에 서는지, 떨어진 봉투가 어디에 놓이는지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageLetterQuest·LetterScreen이 부르고, UnsentLetterTests가 겹치지 않는지 지킨다.
// 왜: 목동이 말을 건 쪽에 그대로 서 있으면 소소를 가리고, 봉투가 게시판에 겹쳐 보였다(사용자 지적 12-26). 그래서 장면을 열 때 늘 같은 빈자리에 나란히 세운다.
namespace BrambleSong.Logic
{
    public static class LetterStaging
    {
        /// <summary>목동과 소소 사이(타일). 모자와 목도리까지 서로 닿지 않는 거리.</summary>
        public const float Beside = 1.75f;

        /// <summary>떨어진 봉투의 너비·높이(타일). 소소 손에 든 편지와 비슷하게, 얼굴보다 훨씬 작게.</summary>
        public const float EnvelopeWidth = 0.36f, EnvelopeHeight = 0.25f;

        /// <summary>목동을 소소 옆에 세우는 장면이면 true. side는 목동이 서는 쪽(+1 오른쪽, -1 왼쪽)이고, 동료 라비는 그 바깥쪽으로 줄을 선다.</summary>
        public static bool ShepherdSide(LetterScene scene, out int side)
        {
            side = 1;
            switch (scene)
            {
                case LetterScene.Plaza:      // 왼쪽은 게시판
                case LetterScene.Sunny:
                case LetterScene.Stop:       // 표지판을 사이에 두고 선다
                case LetterScene.Timetable:
                case LetterScene.Window: return true;
                case LetterScene.Handover: side = -1; return true; // 오른쪽은 우체통
                default: return false;       // 소소가 없거나 그림만 나오는 장면
            }
        }

        /// <summary>봉투가 놓이는 자리(그림 가운데 아래): 소소와 목동 사이, 발 앞 빈 땅.</summary>
        public static void Envelope(int side, float sosoX, float sosoY, out float x, out float y)
        {
            x = sosoX + side * Beside * 0.45f;
            y = sosoY - 0.2f;
        }
    }
}
