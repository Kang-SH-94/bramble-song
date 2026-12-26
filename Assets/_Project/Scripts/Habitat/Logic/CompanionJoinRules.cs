// 역할: 라비를 테이밍한 뒤 그 라비를 바로 동료로 데려갈지 정하는 규칙(엔진 없는 Logic 코드).
// 붙이는 곳: 없음. HabitatController가 테이밍 성공 때 Decide를 부르고, 결과 창의 고르기(동료로·마을로)에 따라 Join을 부른다.
// 왜: 처음 테이밍한 뒤 마을에서 동료로 골라야 같이 다닐 수 있다는 걸 몰랐다(12-17 사용자). 사용자 결정:
//     동료가 하나도 없으면 첫 라비는 바로 동료로 따라오고, 그다음부터는 결과 창에서 마을로 보낼지 동료로 데려갈지 묻는다.
//     동료 칸 수(처음 1칸, 목동 Lv4·Lv8에 오두막에서 늘림)는 그대로다. 칸이 다 찼으면 "가장 먼저 데려온 동료"와 바꾼다.
namespace BrambleSong.Logic
{
    /// <summary>테이밍 뒤 동료 처리. 결과 창에 보이는 값이라 숫자를 적는다.</summary>
    public enum CompanionJoin
    {
        None = 0,      // 목장이 가득 차 돌려보냄 등: 묻지 않는다
        AutoJoin = 1,  // 동료가 하나도 없어 바로 동료가 됐다
        Ask = 2,       // 빈 칸이 있다: 데려갈지 묻는다
        AskSwap = 3,   // 칸이 다 찼다: 가장 먼저 데려온 동료와 바꿀지 묻는다
    }

    public static class CompanionJoinRules
    {
        /// <summary>기능 스위치. false면 예전처럼 마을 오두막·목장에서만 동료를 고른다.</summary>
        public static readonly bool Enabled = true;

        public static CompanionJoin Decide(SaveData save, bool ranchFull)
        {
            if (!Enabled || ranchFull || save.CompanionSlots <= 0) return CompanionJoin.None;
            if (save.CompanionIds.Count == 0) return CompanionJoin.AutoJoin;
            return save.CompanionIds.Count < save.CompanionSlots ? CompanionJoin.Ask : CompanionJoin.AskSwap;
        }

        /// <summary>칸이 다 찼을 때 마을로 돌아갈 동료 id(가장 먼저 데려온 동료). 빈 칸이 있으면 -1.</summary>
        public static int SwapOutId(SaveData save)
        {
            return save.CompanionIds.Count >= save.CompanionSlots && save.CompanionIds.Count > 0 ? save.CompanionIds[0] : -1;
        }

        /// <summary>라비를 동료로 넣는다. 칸이 다 찼으면 가장 먼저 데려온 동료를 빼고 그 id를 돌려준다(없으면 -1).</summary>
        public static int Join(SaveData save, int monsterId)
        {
            if (save.CompanionIds.Contains(monsterId) || save.FindMonster(monsterId) == null) return -1;
            if (LabiGrowthRules.IsKid(save.FindMonster(monsterId))) return -1;
            int swapped = SwapOutId(save);
            if (swapped >= 0) save.CompanionIds.Remove(swapped);
            save.CompanionIds.Add(monsterId);
            return swapped;
        }
    }
}
