// 역할: 저장 칸 규칙. 자동 저장 칸 하나(0번)와 직접 저장하는 칸 다섯(1~5번)의 파일 이름, 칸 번호 검사.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일을 실제로 읽고 쓰는 일은 Unity 쪽 SaveService가 맡는다.
// 자동 저장 칸은 예전부터 쓰던 save.json 그대로라 옛 저장이 그대로 자동 저장 칸으로 보인다 (작업 규칙 8번).
namespace BrambleSong.Logic
{
    public static class SaveSlotRules
    {
        /// <summary>자동 저장 칸 번호. 중요한 일이 있을 때마다 저절로 여기에 쓴다. 직접 저장 칸 수에 들지 않는다.</summary>
        public const int AutoSlot = 0;
        /// <summary>직접 저장하는 칸 수 (1번부터 이 번호까지).</summary>
        public const int ManualCount = 5;
        /// <summary>자동 칸 + 직접 칸 전부. 불러오기 화면의 칸 수.</summary>
        public const int TotalCount = ManualCount + 1;

        public static bool IsValid(int slot)
        {
            return slot >= AutoSlot && slot <= ManualCount;
        }

        public static bool IsManual(int slot)
        {
            return slot >= 1 && slot <= ManualCount;
        }

        /// <summary>저장 파일 이름. 자동 칸은 옛 이름 save.json을 그대로 쓴다.</summary>
        public static string FileName(int slot)
        {
            // 왜 미리 만든 표: 문자열 합치기를 부를 때마다 하지 않게 (불러오기 화면이 칸마다 부른다).
            return IsValid(slot) ? Names[slot] : null;
        }

        /// <summary>쓰는 도중 꺼져도 옛 파일이 남게 먼저 쓰는 임시 파일 이름.</summary>
        public static string TempName(int slot)
        {
            return IsValid(slot) ? Temps[slot] : null;
        }

        /// <summary>읽을 수 없는 파일을 옮겨 두는 이름 (나중에 살펴볼 수 있게).</summary>
        public static string BrokenName(int slot)
        {
            return IsValid(slot) ? Brokens[slot] : null;
        }

        /// <summary>
        /// 그 칸과 짝인 튜토리얼 진행 파일 이름. 자동 칸은 옛 이름 tutorial.json 그대로.
        /// 왜: 튜토리얼 진행이 파일 하나뿐이라 "새로 시작" 뒤 앞선 저장 칸을 불러오면 다 큰 판에 첫 안내가 다시 떴고,
        ///     반대로 튜토리얼 중에 저장한 칸을 불러오면 이미 끝난 것으로 보여 안내가 사라졌다. 저장 칸마다 진행을 함께 둔다.
        /// </summary>
        public static string TutorialName(int slot)
        {
            return IsValid(slot) ? Tutorials[slot] : null;
        }

        private static readonly string[] Tutorials = { "tutorial.json", "tutorial_slot1.json", "tutorial_slot2.json", "tutorial_slot3.json", "tutorial_slot4.json", "tutorial_slot5.json" };
        private static readonly string[] Names = { "save.json", "save_slot1.json", "save_slot2.json", "save_slot3.json", "save_slot4.json", "save_slot5.json" };
        private static readonly string[] Temps = { "save.tmp", "save_slot1.tmp", "save_slot2.tmp", "save_slot3.tmp", "save_slot4.tmp", "save_slot5.tmp" };
        private static readonly string[] Brokens = { "save.broken.json", "save_slot1.broken.json", "save_slot2.broken.json", "save_slot3.broken.json", "save_slot4.broken.json", "save_slot5.broken.json" };
    }
}
