// 역할: 라비의 암수, 새끼가 자라는 규칙, 짝짓기를 할 수 있는 라비, 부모의 힘을 물려받는 셈.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 테이밍(HabitatController)·알 깨기(RanchRules.Hatch, DayFlow)·저장 옮기기(SaveMigrator)·
//   짝짓기(VillageRules.CheckBreed)와, 동료·작업대·무대처럼 새끼를 막아야 하는 규칙들이 부른다.
// 왜: 알에서 나온 라비가 바로 다 큰 모습인 것이 어색했고, 옛 규칙은 부모가 키운 힘을 통째로 물려줘 세대마다 끝없이 세졌다.
// 참고: 스타듀 밸리(새끼는 며칠 자라야 어른 몫을 함), 팰월드(암수가 맞아야 알을 낳고 부모의 장점을 물려받음).
using System;

namespace BrambleSong.Logic
{
    /// <summary>저장되는 값이라 숫자를 직접 적는다. None = 정하지 않음(짝짓기를 하지 않는 우두머리·전설).</summary>
    public enum LabiGender { None = 0, Male = 1, Female = 2 }

    public static class LabiGrowthRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 암수·자라기·하루 한 번 짝짓기가 없던 때처럼 돈다.</summary>
        public static readonly bool Enabled = true;

        // ---------- 자라기 ----------

        /// <summary>새끼가 다 자라는 데 걸리는 밤 수.</summary>
        public const int GrowNights = 3;
        /// <summary>그날 저녁 연주를 했으면 하룻밤에 자라는 몫. 매일 연주하면 두 밤 만에 다 큰다.</summary>
        public const int GrowPerSerenadeNight = 2;

        /// <summary>아직 새끼인지. 새끼는 동료·작업대·무대·짝짓기를 쉬고, 아침 재료는 어른처럼 가져온다.</summary>
        public static bool IsKid(MonsterInstance m)
        {
            return Enabled && m != null && m.GrowLeft > 0;
        }

        /// <summary>앞으로 몇 밤이면 다 크는지(저녁 연주를 안 할 때).</summary>
        public static int NightsLeft(MonsterInstance m)
        {
            return IsKid(m) ? m.GrowLeft : 0;
        }

        /// <summary>하룻밤 자란다. 이번에 다 컸으면 true.</summary>
        public static bool GrowOneNight(MonsterInstance m, bool serenadeToday)
        {
            if (!IsKid(m)) return false;
            m.GrowLeft = Math.Max(0, m.GrowLeft - (serenadeToday ? GrowPerSerenadeNight : 1));
            return m.GrowLeft == 0;
        }

        // ---------- 암수 ----------

        /// <summary>짝짓기를 하는 종인지. 우두머리와 전설은 한 마리뿐인 특별한 라비라 암수도 짝도 없다.</summary>
        public static bool CanPair(string speciesId)
        {
            var spec = MonsterCatalog.Get(speciesId);
            return spec == null || (!spec.IsLegend && !spec.IsTrailBoss);
        }

        public static LabiGender Opposite(LabiGender g)
        {
            return g == LabiGender.Male ? LabiGender.Female : g == LabiGender.Female ? LabiGender.Male : LabiGender.None;
        }

        /// <summary>
        /// 새로 온 라비의 성별을 정한다. 목장에 넣기 전에 부른다.
        /// 같은 종이 딱 한 마리 있으면 꼭 다른 성별(두 마리만 모아도 짝이 맞게), 그 밖에는 반반이다.
        /// </summary>
        public static void GiveGender(SaveData save, MonsterInstance m, IRandom random)
        {
            if (!Enabled || m == null || m.Gender != LabiGender.None || !CanPair(m.SpeciesId)) return;
            MonsterInstance only = null;
            int same = 0;
            foreach (var o in save.Ranch)
            {
                if (o == m || o.SpeciesId != m.SpeciesId) continue;
                same++;
                only = o;
            }
            if (same == 1 && only.Gender != LabiGender.None) m.Gender = Opposite(only.Gender);
            else m.Gender = random.NextDouble() < 0.5 ? LabiGender.Male : LabiGender.Female;
        }

        /// <summary>
        /// 암수가 생기기 전 저장의 라비에게 성별을 준다. 같은 종끼리는 번갈아 주어 두 마리면 꼭 짝이 맞는다.
        /// 번호로만 정해서 몇 번을 불러도 같고, 이미 정해진 라비는 건드리지 않는다.
        /// </summary>
        public static void FillMissingGenders(SaveData save)
        {
            if (!Enabled) return;
            foreach (var m in save.Ranch)
            {
                if (m == null || m.Gender != LabiGender.None || !CanPair(m.SpeciesId)) continue;
                int males = 0, females = 0;
                foreach (var o in save.Ranch)
                {
                    if (o == null || o.SpeciesId != m.SpeciesId) continue;
                    if (o.Gender == LabiGender.Male) males++;
                    else if (o.Gender == LabiGender.Female) females++;
                }
                m.Gender = males < females ? LabiGender.Male : females < males ? LabiGender.Female
                    : m.Id % 2 == 0 ? LabiGender.Male : LabiGender.Female;
            }
        }

        // ---------- 짝짓기 ----------

        /// <summary>
        /// 부화장이 한 번에 품는 알 수(둥지 수). 알은 다음 날 아침에 모두 깨므로 하루에 태어나는 새끼 수의 한계이기도 하다.
        /// 짝짓기뿐 아니라 알을 주는 모든 곳(높은 둥지·상인·공연 보상)이 HasEggRoom으로 함께 지킨다.
        /// </summary>
        public const int MaxEggs = 3;

        /// <summary>알을 하나 더 품을 수 있는지: 빈 둥지가 있고, 깬 뒤 들어갈 목장 자리도 있다.</summary>
        public static bool HasEggRoom(SaveData save)
        {
            return VillageRules.HasRanchRoom(save) && save.Eggs.Count < MaxEggs;
        }

        /// <summary>오늘 이미 짝짓기를 했는지(한 라비는 하루 한 번).</summary>
        public static bool BredToday(SaveData save, MonsterInstance m)
        {
            return Enabled && m.LastBredDay > 0 && m.LastBredDay == save.Day;
        }

        /// <summary>오늘 짝을 지을 수 있는 라비인지(혼자 볼 때). 부화장 창이 고를 수 있는 라비와 흐린 라비를 나눌 때도 쓴다.</summary>
        public static bool ReadyToPair(SaveData save, MonsterInstance m)
        {
            return m != null && CanPair(m.SpeciesId) && !IsKid(m) && !BredToday(save, m);
        }

        // ---------- 물려받기 ----------

        /// <summary>부모가 종 기본값보다 오른 몫 가운데 새끼가 물려받는 비율.</summary>
        public const double InheritShare = 0.5;
        /// <summary>물려받는 몫의 한계(종 기본값의 비율). 세대가 이어져도 야생 라비가 쓸모없어지지 않게 막는다.</summary>
        public const double InheritCap = 0.5;

        /// <summary>능력치 하나에서 새끼가 물려받는 몫. 기본값이 아주 작은 능력치도 1까지는 받을 수 있다.</summary>
        public static double Inherit(double parentAverage, int speciesBase)
        {
            return CapBonus((parentAverage - speciesBase) * InheritShare, speciesBase);
        }

        /// <summary>물려받은 몫을 한계 안으로 넣는다. 옛 규칙으로 품은 알(부모 능력치가 그대로 적힌 알)도 깰 때 여기를 지난다.</summary>
        public static double CapBonus(double bonus, int speciesBase)
        {
            return Math.Min(Math.Max(1, speciesBase * InheritCap), Math.Max(0, bonus));
        }
    }
}
