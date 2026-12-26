// 역할: "다음 목표" 한 줄 고르기. 마을 화면 왼쪽 위(목동 레벨 칸 아래)에 지금 하면 좋은 일 하나를 보여 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙). NextGoalHud가 읽어 글로 바꾼다. 검사: NextGoalRulesTests.
// 왜: 마을에 들어오면 어지럽고 무엇을 해야 할지 모르겠다, 할 일을 몰라 하루를 헛보냈다(12-20 친구 테스트·사용자 지적).
//     건물·이웃·표지가 많아도 "지금 할 일 하나"가 늘 같은 자리에 있으면 따라갈 수 있다.
// 고르는 순서: 튜토리얼 중이면 없음(튜토리얼 안내가 맡는다) → 목장이 가득 참 → 다음 잠긴 서식지의 첫 못 채운 조건 → 새 라비 만나기.
namespace BrambleSong.Logic
{
    public enum NextGoalKind
    {
        None = 0,
        RanchFull = 1,     // 목장이 가득 차 새 라비를 데려올 자리가 없다
        UnlockHabitat = 2, // 다음 서식지를 열 조건 하나(Habitat, Cond)
        MeetLabi = 3,      // 열린 서식지에서 새 라비를 만나기(FriendCount = 지금 친구 종 수)
        RanchFullMax = 4,  // 목장이 가득 찼고 목장도 최고 레벨이다(레벨을 올리라고 하지 않는다)
    }

    public struct NextGoal
    {
        public NextGoalKind Kind;
        public HabitatId Habitat;
        public UnlockCond Cond;
        public int FriendCount;

        public bool SameAs(NextGoal o)
        {
            return Kind == o.Kind && Habitat == o.Habitat && Cond.Kind == o.Cond.Kind && Cond.Need == o.Cond.Need && FriendCount == o.FriendCount;
        }
    }

    public static class NextGoalRules
    {
        /// <summary>기능 스위치: 끄면 다음 목표 줄이 보이지 않는다 (작업 규칙 9번).</summary>
        public const bool Enabled = true;

        private static readonly HabitatId[] Order = { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        /// <summary>지금 보여 줄 목표. tutorialRunning이면 None(튜토리얼 안내와 겹치지 않게).</summary>
        public static NextGoal Pick(SaveData save, bool tutorialRunning)
        {
            var g = new NextGoal();
            if (!Enabled || save == null || tutorialRunning) return g;
            if (!VillageRules.HasRanchRoom(save))
            {
                g.Kind = save.LevelOf(BuildingId.Ranch) >= BuildingRules.MaxLevel ? NextGoalKind.RanchFullMax : NextGoalKind.RanchFull;
                return g;
            }
            if (HabitatUnlockRules.Enabled && HabitatUnlockRules.Mode(save) != HabitatUnlockMode.None)
            {
                for (int i = 0; i < Order.Length; i++)
                {
                    var h = Order[i];
                    if (HabitatUnlockRules.IsOpen(save, h)) continue;
                    var conds = HabitatUnlockRules.Conditions(save, h);
                    for (int c = 0; c < conds.Length; c++)
                    {
                        if (HabitatUnlockRules.Met(save, conds[c])) continue;
                        g.Kind = NextGoalKind.UnlockHabitat;
                        g.Habitat = h;
                        g.Cond = conds[c];
                        return g;
                    }
                    break; // 조건을 다 채웠는데 아직 안 열렸으면(앞 곳 대기) 다음 서식지는 보지 않는다
                }
            }
            int friends = HabitatUnlockRules.FriendSpecies(save);
            if (friends >= MonsterCatalog.All.Count) return g; // 모두 친구가 됐으면 "새 라비를 만나요"라고 하지 않는다
            g.Kind = NextGoalKind.MeetLabi;
            g.FriendCount = friends;
            return g;
        }
    }
}
