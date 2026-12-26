// 역할: 오두막에서 오늘 남은 시간대를 골라 그때까지 쉬는 규칙(어느 때로 갈 수 있는지, 나들이를 몇 번 건너뛰는지).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CabinPanel이 단추 상태로, GameRoot.RestUntil이 실제로 시간을 옮길 때 다시 확인한다. 검사: CabinRestTests.
// 왜: 저녁에만 만날 수 있는 이웃이 있는데 마을에는 시간을 보낼 방법이 없어, 서식지를 여러 번 다녀와야 저녁이 됐다(사용자 지적).
// 쉬는 것은 나들이 수만 쓴다: 목장 일은 노래 기운으로, 산물·알·먹이는 자고 날짜가 넘어갈 때만 움직이므로 쉬어서 얻거나 잃는 것이 없다.
namespace BrambleSong.Logic
{
    public enum RestChoice
    {
        Past = 0,   // 오늘은 이미 지났다(내일 아침은 "자고 내일로"가 맡는다)
        Now = 1,    // 지금 마을의 시간대
        Ahead = 2,  // 골라서 쉴 수 있다
        Locked = 3, // 첫 나들이 튜토리얼 중: 첫 라비를 만나는 때가 바뀌면 안내가 어긋난다
    }

    public static class CabinRestRules
    {
        /// <summary>기능 스위치: 끄면 오두막에 "자고 내일로"만 남는다 (작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>고를 수 있는 시간대 수(아침·낮·저녁·밤).</summary>
        public const int SlotCount = (int)TimeSlot.Night + 1;

        /// <summary>nextSlot은 DayProgress.NextSlot(마을에 보이는 시간대, 4면 밤 나들이까지 다녀왔고 마을은 아직 밤).</summary>
        public static RestChoice StateOf(TimeSlot slot, int nextSlot, bool tutorialRunning)
        {
            int now = (int)AmbientLightRules.VillageSlot(nextSlot);
            if ((int)slot < now) return RestChoice.Past;
            if ((int)slot == now) return RestChoice.Now;
            return tutorialRunning ? RestChoice.Locked : RestChoice.Ahead;
        }

        public static bool CanRest(TimeSlot slot, int nextSlot, bool tutorialRunning)
        {
            return Enabled && StateOf(slot, nextSlot, tutorialRunning) == RestChoice.Ahead;
        }

        /// <summary>그때까지 쉬면 건너뛰는 나들이 수.</summary>
        public static int TripsSkipped(TimeSlot slot, int nextSlot)
        {
            return System.Math.Max(0, (int)slot - nextSlot);
        }
    }
}
