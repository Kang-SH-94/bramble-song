// 역할: 라비 고르기 창이 "이 라비를 이 자리에 세우면" 궁합이 어떻게 바뀌는지 미리 재는 규칙. 다음 빈 자리 찾기도 여기서.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). LabiPickerScreen이 부른다. EditMode 테스트 LineupRulesTests.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class LineupRules
    {
        /// <summary>monsterId를 seat에 세운(이미 서 있으면 옮긴) 뒤의 편성을 members에 담는다. 저장은 바꾸지 않는다.</summary>
        public static void MembersWith(SaveData save, int seat, int monsterId, List<MonsterInstance> members)
        {
            members.Clear();
            int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
            for (int i = 0; i < seats && i < save.BandSeats.Count; i++)
            {
                int id = i == seat ? monsterId : save.BandSeats[i] == monsterId ? 0 : save.BandSeats[i];
                var m = id != 0 ? save.FindMonster(id) : null;
                if (m != null) members.Add(m);
            }
        }

        /// <summary>has에는 있고 not에는 없는 궁합.</summary>
        public static void Only(List<BandCombo> has, List<BandCombo> not, List<BandCombo> result)
        {
            result.Clear();
            for (int i = 0; i < has.Count; i++) if (!not.Contains(has[i])) result.Add(has[i]);
        }

        /// <summary>from 다음 자리부터 돌며 처음 만나는 빈 자리. 다 찼으면 from.</summary>
        public static int NextEmpty(SaveData save, int from)
        {
            int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
            for (int k = 1; k <= seats; k++)
            {
                int i = (from + k) % seats;
                if (save.BandSeats[i] == 0) return i;
            }
            return from;
        }
    }
}
