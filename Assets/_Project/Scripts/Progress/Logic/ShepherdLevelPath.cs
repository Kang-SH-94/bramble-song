// 역할: 목동 레벨 창의 "레벨 길" 규칙 — 레벨 표를 길 위의 둥근 자리로 묶고, 다음에 열리는 자리·지나온 만큼·오늘 아직 할 수 있는 것을 셈한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). ShepherdLevelScreen이 창을 열 때 부른다. 배치는 ShepherdLevelLayout.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>길 위의 자리 하나: 같은 레벨에 열리는 것 묶음. 서식지가 있으면 Main, 함께 열리는 것은 Extra.</summary>
    public struct LevelStep
    {
        public int Level;
        public LevelUnlock Main;
        public bool HasExtra;
        public LevelUnlock Extra;
        /// <summary>배경에 깔 서식지: 이 자리에서 열리는 곳. 장소가 아니면 바로 앞에 열린 곳.</summary>
        public HabitatId Place;
    }

    public static class ShepherdLevelPath
    {
        public static bool IsPlace(LevelUnlock u, out HabitatId id)
        {
            switch (u)
            {
                case LevelUnlock.Glade: id = HabitatId.Glade; return true;
                case LevelUnlock.Spring: id = HabitatId.Spring; return true;
                case LevelUnlock.Swamp: id = HabitatId.Swamp; return true;
                case LevelUnlock.Cave: id = HabitatId.Cave; return true;
                default: id = HabitatId.Glade; return false;
            }
        }

        /// <summary>표(레벨 오름차순)를 자리로 묶는다. 아직 닫힌 기능(IsShown)은 뺀다.</summary>
        public static void Build(LevelRow[] table, List<LevelStep> result)
        {
            result.Clear();
            var place = HabitatId.Glade;
            for (int i = 0; i < table.Length; i++)
            {
                var u = table[i].Unlock;
                if (!ShepherdLevelRules.IsShown(u)) continue;
                HabitatId id;
                bool isPlace = IsPlace(u, out id);
                if (isPlace) place = id;
                int last = result.Count - 1;
                if (last >= 0 && result[last].Level == table[i].Level)
                {
                    var s = result[last];
                    s.HasExtra = true;
                    if (isPlace) { s.Extra = s.Main; s.Main = u; } // 표에 적힌 순서와 상관없이 장소가 큰 그림이다
                    else s.Extra = u;
                    s.Place = place;
                    result[last] = s;
                    continue;
                }
                result.Add(new LevelStep { Level = table[i].Level, Main = u, Place = place });
            }
        }

        /// <summary>다음에 열리는 자리. 다 열었으면 -1.</summary>
        public static int NextIndex(List<LevelStep> steps, int level)
        {
            for (int i = 0; i < steps.Count; i++) if (steps[i].Level > level) return i;
            return -1;
        }

        /// <summary>
        /// 길에서 지나온 만큼(자리 번호 단위). 2.5면 2번과 3번 자리 가운데다. inLevel·need = 지금 레벨에서 모은·필요한 경험치.
        /// </summary>
        public static float Walked(List<LevelStep> steps, int level, int inLevel, int need)
        {
            int next = NextIndex(steps, level);
            if (next < 0) return steps.Count - 1;
            if (next == 0) return 0f;
            float from = steps[next - 1].Level, to = steps[next].Level;
            float at = level + (need > 0 ? (float)inLevel / need : 0f);
            return next - 1 + (at - from) / (to - from);
        }

        /// <summary>오늘 첫 공연 경험치를 아직 안 받았는지. 무대가 없으면 할 수 없으니 false.</summary>
        public static bool ConcertLeftToday(SaveData save)
        {
            return save != null && save.Day > 0 && save.LevelOf(BuildingId.Stage) > 0 && !BandRules.PlayedToday(save);
        }

        /// <summary>사나운 라비와 친구가 된 적이 있으면 그 종. 없으면 null(그림자로 보여 준다: 못 만난 라비를 미리 알리지 않는다).</summary>
        public static string FierceFriend(SaveData save)
        {
            if (save == null) return null;
            for (int i = 0; i < save.Dex.Count; i++)
            {
                MonsterSpec m;
                if (save.Dex[i].Caught && MonsterCatalog.All.TryGetValue(save.Dex[i].SpeciesId, out m) && m.IsFierce) return m.Id;
            }
            return null;
        }

        /// <summary>"라비 테이밍" 옆에 세울 라비: 데리고 다니는 동료, 없으면 목장에 가장 최근에 온 라비. 없으면 null.</summary>
        public static string Friend(SaveData save)
        {
            if (save == null || save.Ranch.Count == 0) return null;
            for (int i = 0; i < save.Ranch.Count; i++) if (save.CompanionIds.Contains(save.Ranch[i].Id)) return save.Ranch[i].SpeciesId;
            return save.Ranch[save.Ranch.Count - 1].SpeciesId;
        }
    }
}
