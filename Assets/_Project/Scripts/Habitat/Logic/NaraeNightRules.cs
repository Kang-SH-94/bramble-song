// 역할: 나래의 밤 언덕을 찾아가게 돕는 안내 규칙. 오늘 밤에 갈 수 있는지, 몇 번 더 다녀오면 밤인지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). QuestText(할 일 아래 한 줄), VillageScreen(마을에 돌아왔을 때 알림), CabinPanel(자기 확인), RegionMapPanel(지도 표시), 가상 테스트(PlaySim)가 부른다.
// 왜: 할 일이 "밤에 가요"뿐이라, 하루를 저녁까지만 하고 자는 사람은 이야기를 끝내지 못했다(가상 테스트 "대충 하는 사람" 0/20).
//     시간은 나들이마다 한 칸 흐르므로 "몇 번 더"로 알려 준다. 안내만 하고 밤으로 보내거나 자기를 막지는 않는다.
namespace BrambleSong.Logic
{
    /// <summary>언제 가면 되는지.</summary>
    public enum NightHint
    {
        None = 0,     // 밤 언덕에 갈 일이 없다
        Later = 1,    // 오늘 몇 번 더 다녀오면 밤이다
        Next = 2,     // 다음 나들이가 밤이다: 지금 가면 된다
        Tomorrow = 3, // 오늘 나들이가 끝났다: 자고 내일 밤에
    }

    public static class NaraeNightRules
    {
        /// <summary>밤 언덕에 갈 일이 남았는지(노래하는 사람 찾기, 고슴도치에게 노래하기).</summary>
        public static bool Waiting(SaveData save)
        {
            var stage = NaraeSongRules.Stage(save);
            return stage == NaraeStage.Hill || stage == NaraeStage.Friend;
        }

        /// <summary>nextSlot은 다음에 나갈 시간대(DayProgress.NextSlot: 0 아침 ~ 3 밤, 4면 오늘은 끝).</summary>
        public static NightHint Hint(SaveData save, int nextSlot)
        {
            if (!Waiting(save)) return NightHint.None;
            int trips = TripsBeforeNight(nextSlot);
            return trips > 0 ? NightHint.Later : trips == 0 ? NightHint.Next : NightHint.Tomorrow;
        }

        /// <summary>밤이 되기 전에 다녀올 나들이 수. 0이면 다음 나들이가 밤, 음수면 오늘 밤은 지났다.</summary>
        public static int TripsBeforeNight(int nextSlot) { return (int)TimeSlot.Night - nextSlot; }

        /// <summary>지도에서 노랫소리 표시를 할 구역인지.</summary>
        public static bool MarksZone(SaveData save, HabitatId habitat, int zone)
        {
            return habitat == NaraeSongRules.HillHabitat && zone == NaraeSongRules.HillZone && Waiting(save);
        }
    }
}
