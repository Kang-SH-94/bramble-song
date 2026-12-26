// 역할: 첫 나들이에서 마을로 돌아온 뒤 이어지는 안내(목장 들르기 → 공방 짓기 → 다시 서식지로)에서 지금 할 일 하나와 가리킬 곳을 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). TutorialDirector가 안내 글로, VillageScreen이 방향 표시로 쓴다. 검사: VillageGuideRulesTests.
// 왜: 첫 라비가 저절로 동료가 되면서 마을에 오자마자 튜토리얼이 끝났고, 목장은 마을 오른쪽 끝이라 안내가 없으면 안 간다(사용자 지적 12-26).
// 저장에는 "시작함/끝남"만 적고 할 일은 저장 상태에서 그때그때 고른다: 순서를 건너뛰고 먼저 해 버려도 막히지 않는다.
namespace BrambleSong.Logic
{
    public enum VillageGuideStep
    {
        None = 0,
        Ranch = 1,          // 목장 창을 열어 본다(소개 카드가 뜬다)
        WorkshopGather = 2, // 공방 값이 모자라다: 무엇이 모자란지 알리고 서식지로
        WorkshopBuild = 3,  // 공방을 지을 수 있다
        GoOut = 4,          // 다 했다: 다시 서식지로
    }

    public enum VillageGuideTarget { None = 0, Ranch = 1, Workshop = 2, Exit = 3, Cabin = 4 }

    public static class VillageGuideRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 마을에 돌아오면 안내가 끝난다 (작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>늦어서 더 못 나갈 때 오두막에서 쉬라는 글.</summary>
        public const string RestKey = "guide.rest";

        // TutorialData.VillageGuide에 적는 값.
        public const int NotStarted = 0, Running = 1, Finished = 2;

        /// <summary>튜토리얼을 마친 채 처음 마을에 있을 때의 상태. 건너뛴 판과 공방까지 지은 옛 저장은 바로 끝난 것으로 친다.</summary>
        public static int StartState(SaveData save)
        {
            if (!Enabled || HabitatUnlockRules.Mode(save) != HabitatUnlockMode.Tutorial) return Finished;
            return save.LevelOf(BuildingId.Workshop) > 0 ? Finished : Running;
        }

        /// <summary>지금 할 일. ranchSeen = 목장 소개 카드를 봤다(목장 창을 열어 봤다).</summary>
        public static VillageGuideStep StepOf(SaveData save, bool ranchSeen)
        {
            if (!ranchSeen && save.LevelOf(BuildingId.Ranch) > 0) return VillageGuideStep.Ranch;
            if (save.LevelOf(BuildingId.Workshop) > 0) return VillageGuideStep.GoOut;
            return BuildingRules.CanAfford(save, BuildingRules.CostToReach(BuildingId.Workshop, 1)) ? VillageGuideStep.WorkshopBuild : VillageGuideStep.WorkshopGather;
        }

        /// <summary>마을에서 가리킬 곳. 늦어서 못 나가는데(dayOver) 나가야 하는 단계면 오두막(쉬기)을 가리킨다.</summary>
        public static VillageGuideTarget TargetOf(VillageGuideStep step, bool dayOver)
        {
            switch (step)
            {
                case VillageGuideStep.Ranch: return VillageGuideTarget.Ranch;
                case VillageGuideStep.WorkshopBuild: return VillageGuideTarget.Workshop;
                case VillageGuideStep.WorkshopGather:
                case VillageGuideStep.GoOut: return dayOver ? VillageGuideTarget.Cabin : VillageGuideTarget.Exit;
                default: return VillageGuideTarget.None;
            }
        }

        /// <summary>안내 글 키. inHabitat = 서식지에 있다(모으는 중일 때만 글이 있고, 다 모이면 돌아가라고 한다). 없으면 null.</summary>
        public static string TextKey(VillageGuideStep step, bool dayOver, bool inHabitat)
        {
            if (inHabitat)
            {
                if (step == VillageGuideStep.WorkshopGather) return "guide.workshop_gather";
                return step == VillageGuideStep.WorkshopBuild ? "guide.workshop_ready" : null;
            }
            switch (step)
            {
                case VillageGuideStep.Ranch: return "guide.ranch";
                case VillageGuideStep.WorkshopBuild: return "guide.workshop_build";
                case VillageGuideStep.WorkshopGather: return dayOver ? RestKey : "guide.workshop_gather";
                case VillageGuideStep.GoOut: return dayOver ? RestKey : "guide.go_out";
                default: return null;
            }
        }

        /// <summary>
        /// 방향 표시가 향할 점. 마을과 목장 사이는 다리 하나로만 오가므로, 건너편이 목표면 다리 끝을 향하게 한다
        /// (목표로 곧장 가리키면 울타리나 개울로 이끈다).
        /// </summary>
        public static void Heading(float px, float targetX, float targetY, out float x, out float y)
        {
            float townSide = VillageLayout.Bridge.X, ranchSide = VillageLayout.RanchFence.X;
            x = targetX;
            y = targetY;
            if (targetX >= ranchSide && px < ranchSide) { x = ranchSide; y = VillageLayout.EastGateY; }
            else if (targetX < townSide && px > townSide) { x = townSide; y = VillageLayout.EastGateY; }
        }
    }
}
