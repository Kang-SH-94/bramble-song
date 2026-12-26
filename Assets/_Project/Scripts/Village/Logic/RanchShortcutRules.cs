// 역할: 마을 어디서나 목장 창을 바로 여는 키(기본 G)를 지금 써도 되는지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 키를 눌렀을 때와 아래 키 칸을 그릴 때 부른다. 검사: RanchShortcutRulesTests.
// 왜: 목장은 마을 오른쪽 끝이라 멀고, 동료 바꾸기·먹이·저녁 연주·일 맡기기로 날마다 들른다(사용자 지적 12-26).
namespace BrambleSong.Logic
{
    public enum RanchShortcutResult
    {
        Open = 0,
        NotBuilt = 1,  // 목장을 아직 짓지 않았다
        NoLabiYet = 2, // 튜토리얼 첫 나들이 전: 라비가 없어 할 일이 없다
        Off = 3,       // 기능 스위치가 꺼져 있다
    }

    public static class RanchShortcutRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 목장까지 걸어가야만 창이 열린다 (작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// tutorialRunning = 순서 튜토리얼이 켜져 있고 아직 안 끝났다.
        /// 첫 라비를 만나기 전에 열리면 목장 소개 카드를 빈 목장에서 미리 봐 버려, 돌아온 뒤 목장 안내(VillageGuideRules)가 사라진다.
        /// </summary>
        public static RanchShortcutResult Check(SaveData save, bool tutorialRunning)
        {
            if (!Enabled) return RanchShortcutResult.Off;
            if (save.LevelOf(BuildingId.Ranch) <= 0) return RanchShortcutResult.NotBuilt;
            if (tutorialRunning && save.Ranch.Count == 0) return RanchShortcutResult.NoLabiYet;
            return RanchShortcutResult.Open;
        }
    }
}
