// 역할: 아침 라비 소식("오늘 샘가 낮에 솜털쥐가 자주 보여요")과 일 적성으로 라비 찾기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 아침 알림(CabinPanel.Sleep)이 Today를 읽고, HabitatController가
//           소식 속 라비를 그 서식지·시간대에 더 잘 나오게 한다(흔적 무게와 같은 자리, EncounterRules.PickWeight).
// 왜: 사용자 지적(12-21) — 팰월드는 생김새를 보고 "저 라비가 필요하겠다"를 미리 아는데, 이 게임은 숨은 라비가 무작위라
//     "오늘은 어디 가서 무엇을 할지" 정하기 어렵다. 소식은 실제로 더 잘 나오게 만들어 믿을 수 있게 한다.
// 참고: 동물의 숲 아침 방송(오늘의 소식), 포켓몬 대량발생(오늘 이 종이 많다).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public sealed class LabiNews
    {
        public string SpeciesId;
        public HabitatId Habitat;
        public TimeSlot Time;
    }

    /// <summary>일 적성으로 찾은 라비 한 줄(목장 창 "이 일을 잘하는 라비"·도감).</summary>
    public struct WorkFinderEntry
    {
        public string SpeciesId;
        public int Stars;
        public bool Caught;
        public HabitatId Habitat;
    }

    public static class LabiNewsRules
    {
        /// <summary>기능 스위치: 끄면 소식이 없고 무게도 그대로.</summary>
        public static readonly bool Enabled = true;

        /// <summary>소식이 쓰는 후보: 서식지에 사는(우두머리·사나운·전설·별빛 숲 전용이 아닌) 라비.</summary>
        private static bool Plain(MonsterSpec s)
        {
            return !s.IsFierce && !s.IsTrailBoss && !s.IsLegend && !s.GroveOnly && s.Habitats.Length > 0;
        }

        /// <summary>
        /// 오늘의 라비 소식. 열린 서식지에서, 목동 레벨로 나올 수 있고, 오늘 날씨에 나오는 라비 하나.
        /// 아직 못 길들인 종을 먼저 고른다(같은 라비만 잡아 질리던 친구 테스트). 같은 날이면 늘 같다. 없으면 null.
        /// </summary>
        public static LabiNews Today(SaveData save)
        {
            if (!Enabled || save == null) return null;
            var weather = DayRules.WeatherOf(save.Day);
            int level = ShepherdLevelRules.Level(save);
            var fresh = new List<LabiNews>(); var known = new List<LabiNews>();
            var ids = new List<string>(MonsterCatalog.All.Keys); ids.Sort(System.StringComparer.Ordinal);
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!Plain(s)) continue;
                if (s.Weathers.Length > 0 && System.Array.IndexOf(s.Weathers, weather) < 0) continue;
                foreach (var h in s.Habitats)
                {
                    if (!HabitatUnlockRules.IsOpen(save, h) || !EncounterRules.LevelAllows(s, h, level)) continue;
                    var news = new LabiNews { SpeciesId = id, Habitat = h, Time = s.Times.Length > 0 ? s.Times[0] : TimeSlot.Day };
                    var dex = FindDex(save, id);
                    if (dex != null && dex.Caught) known.Add(news); else fresh.Add(news);
                    break; // 종마다 첫 서식지 하나만(한 종이 여러 번 뽑힐 몫을 갖지 않게)
                }
            }
            var pool = fresh.Count > 0 ? fresh : known;
            if (pool.Count == 0) return null;
            var rng = new SeededRandom(unchecked(save.Day * 92821 + 17));
            var pick = pool[(int)(rng.NextDouble() * pool.Count)];
            // 시간대가 여럿이면 그날 씨앗으로 하나를 고른다(소식이 늘 같은 시간대만 말하지 않게).
            var spec = MonsterCatalog.Get(pick.SpeciesId);
            if (spec.Times.Length > 1) pick.Time = spec.Times[(int)(rng.NextDouble() * spec.Times.Length)];
            return pick;
        }

        /// <summary>그 서식지·시간대가 오늘 소식 자리인지(그 라비를 흔적 라비처럼 더 잘 나오게).</summary>
        public static bool Boosts(LabiNews news, HabitatId h, TimeSlot t)
        {
            return news != null && news.Habitat == h && news.Time == t;
        }

        private static DexEntry FindDex(SaveData save, string id)
        {
            if (save.Dex != null) foreach (var d in save.Dex) if (d.SpeciesId == id) return d;
            return null;
        }

        /// <summary>
        /// 그 일을 잘하는 라비 목록(★ 높은 순). 이미 만난 종(도감에 있음)과, 지금 열린 서식지에 사는 종만 보여 준다:
        /// 아직 못 간 곳의 라비까지 다 알려 주면 찾는 재미가 없어서. 사는 곳은 첫 열린 서식지.
        /// </summary>
        public static List<WorkFinderEntry> WhoDoes(SaveData save, WorkKind kind)
        {
            var list = new List<WorkFinderEntry>();
            var ids = new List<string>(MonsterCatalog.All.Keys); ids.Sort(System.StringComparer.Ordinal);
            foreach (var id in ids)
            {
                var s = MonsterCatalog.All[id];
                if (!Plain(s)) continue;
                int stars = WorkAptitudeRules.StarsFor(id, kind);
                if (stars <= 0) continue;
                var dex = FindDex(save, id);
                HabitatId where = s.Habitats[0]; bool open = false;
                foreach (var h in s.Habitats) if (HabitatUnlockRules.IsOpen(save, h)) { where = h; open = true; break; }
                if (!open && dex == null) continue;
                list.Add(new WorkFinderEntry { SpeciesId = id, Stars = stars, Caught = dex != null && dex.Caught, Habitat = where });
            }
            list.Sort((a, b) => b.Stars != a.Stars ? b.Stars.CompareTo(a.Stars) : string.CompareOrdinal(a.SpeciesId, b.SpeciesId));
            return list;
        }
    }
}
