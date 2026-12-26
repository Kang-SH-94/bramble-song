// 역할: 마을 어디서나 목장·무대·오두막 창을 바로 여는 키(기본 G·T·Z)를 지금 써도 되는지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 키를 눌렀을 때와 아래 키 칸을 그릴 때 부른다. 검사: VillageShortcutRulesTests.
// 왜: 날마다 들르는 곳인데 서로 멀다. 목장은 마을 오른쪽 끝이고, 자려면 오두막까지, 공연하려면 광장까지 걸어야 했다(사용자 지적 12-26).
namespace BrambleSong.Logic
{
    public enum VillageShortcutResult
    {
        Open = 0,
        NotBuilt = 1,  // 아직 짓지 않았다
        NoLabiYet = 2, // 튜토리얼 첫 나들이 전: 라비가 없어 할 일이 없다
        Off = 3,       // 기능 스위치가 꺼져 있거나 바로 열 수 없는 곳이다
    }

    public static class VillageShortcutRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 문 앞까지 걸어가야만 창이 열린다 (작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>바로 열 수 있는 곳. 화면 아래 키 칸도 이 순서로 놓는다.</summary>
        public static readonly VillageSpot[] Spots = { VillageSpot.Ranch, VillageSpot.Stage, VillageSpot.Cabin };

        /// <summary>
        /// tutorialRunning = 순서 튜토리얼이 켜져 있고 아직 안 끝났다. dayOver = 오늘 더 나갈 수 없다.
        /// 첫 라비를 만나기 전에 열리면 소개 카드를 할 일이 없을 때 미리 봐 버리고, 돌아온 뒤 목장 안내(VillageGuideRules)도 사라진다.
        /// 다만 라비를 못 만나고 하루가 끝나면 안내가 오두막에서 자라고 하므로, 오두막은 그때 열린다.
        /// </summary>
        public static VillageShortcutResult Check(SaveData save, VillageSpot spot, bool tutorialRunning, bool dayOver)
        {
            if (!Enabled) return VillageShortcutResult.Off;
            bool noLabiYet = tutorialRunning && save.Ranch.Count == 0;
            switch (spot)
            {
                case VillageSpot.Ranch:
                    if (save.LevelOf(BuildingId.Ranch) <= 0) return VillageShortcutResult.NotBuilt;
                    return noLabiYet ? VillageShortcutResult.NoLabiYet : VillageShortcutResult.Open;
                case VillageSpot.Stage:
                    if (!BandRules.Enabled) return VillageShortcutResult.Off;
                    // 처음 짓는 것은 터에서 한다: 무대가 어디 생기는지 보고 짓게.
                    if (save.LevelOf(BuildingId.Stage) <= 0) return VillageShortcutResult.NotBuilt;
                    return noLabiYet ? VillageShortcutResult.NoLabiYet : VillageShortcutResult.Open;
                case VillageSpot.Cabin: // 처음부터 있는 집이라 짓기 검사는 없다
                    return noLabiYet && !dayOver ? VillageShortcutResult.NoLabiYet : VillageShortcutResult.Open;
                default:
                    return VillageShortcutResult.Off;
            }
        }
    }
}
