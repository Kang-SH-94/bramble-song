// 역할: 목장이 가득 찼을 때 새로 길들인 라비를 받으려고 "겹치는 라비 한 마리를 보내고 바꿀지" 정하는 규칙(엔진 없는 Logic 코드).
// 붙이는 곳: 없음. HabitatController가 테이밍 성공 때 Candidate를 부르고, 결과 창에서 바꾸기를 고르면 Swap을 부른다.
// 왜: 가상 플레이테스트(12-21)에서 목장이 ★1 겹치기로 차면 새 종(★3 솜털 라비 등)을 길들여도 숲으로 돌아가,
//     솜털·비늘이 안 나와 목장2·무대2가 막혔다. 친구 테스트에서도 같은 라비가 목장을 채웠다.
//     마을까지 가서 팔고 다시 오지 않아도, 결과 창에서 바로 겹치는 라비와 바꿀 수 있게 한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class RanchSwapRules
    {
        /// <summary>기능 스위치. false면 예전처럼 목장이 가득 차면 숲으로 돌려보내기만 한다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// 새 라비 대신 보낼 목장 라비 Id. 없으면 -1.
        /// 보낼 수 있는 라비: 동료가 아님, 작업대에서 일하지 않음, 루미(변종) 아님, 새끼 아님. 먼저 겹치는(같은 종 둘 이상) 라비 중
        /// 새 라비보다 등급이 높지 않은 것, 없으면 새 라비보다 등급이 낮은 라비. 그중 등급 낮은 순 → 레벨 낮은 순 → 먼저 온 순.
        /// 새 라비가 목장에 이미 있는 종이고 루미도 아니면 바꿔도 얻는 게 없어 묻지 않는다.
        /// </summary>
        public static int Candidate(SaveData save, MonsterSpec newSpec, bool newIsVariant)
        {
            if (!Enabled || save == null || newSpec == null) return -1;
            var counts = new Dictionary<string, int>();
            foreach (var m in save.Ranch) counts[m.SpeciesId] = (counts.TryGetValue(m.SpeciesId, out int c) ? c : 0) + 1;
            if (!newIsVariant && counts.ContainsKey(newSpec.Id)) return -1;

            // 1) 겹치는 라비(같은 종 두 마리 이상) 중 새 라비보다 등급이 높지 않은 것.
            int pick = Pick(save, counts, newSpec.Grade, true);
            if (pick >= 0) return pick;
            // 2) 겹치는 라비가 없으면 새 라비보다 등급이 낮은 라비. 왜: 가상 플레이테스트(12-21)에서 목장 1단계(6칸)가
            //    3일째에 서로 다른 ★1·★2로 차서 ★3 솜털 라비를 영영 못 넣었고, 목장2는 솜털이 있어야 지어져 막혔다(돌고 도는 막힘).
            //    친구·대충 성향은 30일 내내 솜털 0. 도감에는 적혀 있으니 보내도 기록은 남는다.
            return Pick(save, counts, newSpec.Grade - 1, false);
        }

        /// <summary>바꿀 후보가 겹치는 라비(같은 종이 목장에 둘 이상)인지. 결과 창 물음 글을 고른다.</summary>
        public static bool IsDuplicate(SaveData save, int id)
        {
            var m = save != null ? save.FindMonster(id) : null;
            if (m == null) return false;
            int n = 0;
            foreach (var o in save.Ranch) if (o.SpeciesId == m.SpeciesId) n++;
            return n >= 2;
        }

        private static int Pick(SaveData save, Dictionary<string, int> counts, int maxGrade, bool duplicatesOnly)
        {
            MonsterInstance best = null;
            int bestGrade = 0;
            foreach (var m in save.Ranch)
            {
                if (duplicatesOnly && counts[m.SpeciesId] < 2) continue;
                if (m.IsVariant) continue;
                if (LabiGrowthRules.IsKid(m)) continue; // 공들여 얻은 새끼가 1레벨이라는 까닭으로 먼저 뽑혀 나가지 않게
                if (save.CompanionIds.Contains(m.Id) || IsWorking(save, m.Id)) continue;
                var spec = MonsterCatalog.Get(m.SpeciesId);
                int grade = spec != null ? spec.Grade : 1;
                if (grade > maxGrade) continue;
                if (best == null || grade < bestGrade
                    || (grade == bestGrade && (m.Level < best.Level || (m.Level == best.Level && m.Id < best.Id))))
                {
                    best = m;
                    bestGrade = grade;
                }
            }
            return best != null ? best.Id : -1;
        }

        /// <summary>
        /// 바꾸기: outId 라비를 보내고(팔기 값만큼 멜, RanchRules.SellPrice) 새 라비를 목장에 넣는다. 받은 멜을 돌려준다(못 바꾸면 -1).
        /// </summary>
        public static int Swap(SaveData save, int outId, MonsterInstance incoming)
        {
            if (save == null || incoming == null) return -1;
            var old = save.FindMonster(outId);
            if (old == null) return -1;
            var spec = MonsterCatalog.Get(old.SpeciesId);
            int price = spec != null ? RanchRules.SellPrice(old, spec) : 0;
            save.RemoveMonster(outId);
            save.Coins += price;
            save.Ranch.Add(incoming);
            return price;
        }

        private static bool IsWorking(SaveData save, int id)
        {
            if (save.RanchStations == null) return false;
            foreach (var st in save.RanchStations) if (st.WorkerId == id) return true;
            return false;
        }
    }
}
