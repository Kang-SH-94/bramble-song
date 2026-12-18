// 역할: 괴물 모으기 목표. 서식지 하나에 사는 괴물을 모두 길들이면 한 번 보상을 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 달래기에 성공한 뒤 HabitatController가 부른다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class CollectionRules
    {
        /// <summary>서식지 하나를 다 모았을 때 받는 멜.</summary>
        public const int SetRewardCoins = 20;
        /// <summary>서식지 하나를 다 모았을 때 받는, 그 서식지에서 나는 재료 개수.</summary>
        public const int SetRewardMaterials = 3;

        /// <summary>이 서식지의 모으기 목록: 이 서식지에 숨는 괴물(사나운 괴물·전설 제외). Id 순.</summary>
        public static List<string> SetOf(HabitatId habitat)
        {
            var list = new List<string>();
            foreach (var s in MonsterCatalog.All.Values)
                if (!s.IsFierce && !s.IsLegend && !s.IsTrailBoss && System.Array.IndexOf(s.Habitats, habitat) >= 0) list.Add(s.Id);
            list.Sort(System.StringComparer.Ordinal);
            return list;
        }

        /// <summary>이 서식지에서 길들인 수와 전체 수.</summary>
        public static void Progress(SaveData save, HabitatId habitat, out int caught, out int total)
        {
            caught = 0;
            var set = SetOf(habitat);
            total = set.Count;
            foreach (var id in set)
            {
                foreach (var d in save.Dex)
                    if (d.SpeciesId == id && d.Caught) { caught++; break; }
            }
        }

        /// <summary>
        /// 새로 다 모은 서식지를 기록하고 돌려준다(보상은 부른 쪽이 준다). 이미 보상을 받은 서식지는 다시 돌려주지 않는다.
        /// </summary>
        public static List<HabitatId> NewlyCompleted(SaveData save)
        {
            var result = new List<HabitatId>();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                if (save.CompletedSets.Contains((int)h)) continue;
                int caught, total;
                Progress(save, h, out caught, out total);
                if (total > 0 && caught >= total)
                {
                    save.CompletedSets.Add((int)h);
                    result.Add(h);
                }
            }
            return result;
        }
    }
}
