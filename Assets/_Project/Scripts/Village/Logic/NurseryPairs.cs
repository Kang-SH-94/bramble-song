// 역할: 부화장에서 짝을 고르는 규칙 — 어떤 종을 먼저 보일지, 부모로 누구를 먼저 골라 둘지, 새끼가 무엇을 물려받을지.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). NurseryShelfView가 저장 값이 바뀔 때마다 Rebuild를 부른다.
// 왜: 예전 창은 서로 다른 종이나 같은 성별을 골라 놓고서야 안 된다고 알렸다. 이제 짝이 되는 종을 앞에 놓고 부모도 알아서 골라 둔다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>고르기 카드 한 장: 한 종의 다 큰 라비 수.</summary>
    public struct NurseryKind
    {
        public string SpeciesId;
        public int Males, Females;
        /// <summary>오늘 짝을 지을 수 있는 수컷과 암컷이 모두 있다.</summary>
        public bool Ready;
        public bool HasPair { get { return Males > 0 && Females > 0; } }
    }

    public sealed class NurseryPairs
    {
        /// <summary>짝이 되는 종 먼저(오늘 되는 종이 맨 앞), 짝이 없는 종은 뒤.</summary>
        public readonly List<NurseryKind> Kinds = new List<NurseryKind>();
        /// <summary>자라는 새끼(곧 다 크는 순서).</summary>
        public readonly List<MonsterInstance> Kids = new List<MonsterInstance>();

        public void Rebuild(SaveData save)
        {
            Kinds.Clear();
            Kids.Clear();
            foreach (var m in save.Ranch)
            {
                if (LabiGrowthRules.IsKid(m)) { Kids.Add(m); continue; }
                if (!LabiGrowthRules.CanPair(m.SpeciesId)) continue;
                int at = Kinds.FindIndex(k => k.SpeciesId == m.SpeciesId);
                if (at < 0) { at = Kinds.Count; Kinds.Add(new NurseryKind { SpeciesId = m.SpeciesId }); }
                var kind = Kinds[at];
                if (m.Gender == LabiGender.Male) kind.Males++;
                else kind.Females++;
                Kinds[at] = kind;
            }
            for (int i = 0; i < Kinds.Count; i++)
            {
                var k = Kinds[i];
                k.Ready = HasReady(save, k.SpeciesId, LabiGender.Male) && HasReady(save, k.SpeciesId, LabiGender.Female);
                Kinds[i] = k;
            }
            Kinds.Sort(CompareKinds);
            Kids.Sort((a, b) => a.GrowLeft != b.GrowLeft ? a.GrowLeft.CompareTo(b.GrowLeft) : a.Id.CompareTo(b.Id));
        }

        private static int CompareKinds(NurseryKind a, NurseryKind b)
        {
            int ra = a.Ready ? 0 : a.HasPair ? 1 : 2, rb = b.Ready ? 0 : b.HasPair ? 1 : 2;
            if (ra != rb) return ra.CompareTo(rb);
            int da = DexNumbers.Of(a.SpeciesId), db = DexNumbers.Of(b.SpeciesId);
            return da != db ? da.CompareTo(db) : string.CompareOrdinal(a.SpeciesId, b.SpeciesId);
        }

        private static bool HasReady(SaveData save, string species, LabiGender gender)
        {
            foreach (var m in save.Ranch)
                if (m.SpeciesId == species && m.Gender == gender && LabiGrowthRules.ReadyToPair(save, m)) return true;
            return false;
        }

        /// <summary>그 종·그 성별의 다 큰 라비. 오늘 짝을 지을 수 있는 라비가 먼저, 그 안에서는 힘과 체력이 센 순서.</summary>
        public static void Fill(SaveData save, string species, LabiGender gender, List<MonsterInstance> into)
        {
            into.Clear();
            foreach (var m in save.Ranch)
                if (m.SpeciesId == species && m.Gender == gender && !LabiGrowthRules.IsKid(m)) into.Add(m);
            into.Sort((a, b) =>
            {
                bool ra = LabiGrowthRules.ReadyToPair(save, a), rb = LabiGrowthRules.ReadyToPair(save, b);
                if (ra != rb) return ra ? -1 : 1;
                int pa = a.Attack * 4 + a.Hp, pb = b.Attack * 4 + b.Hp;
                return pa != pb ? pb.CompareTo(pa) : a.Id.CompareTo(b.Id);
            });
        }

        /// <summary>새끼가 종 기본값보다 더 받는 몫과 루미가 나올 확률(%). 실제 짝짓기와 같은 함수로 센다.</summary>
        public static void Preview(SaveData save, MonsterInstance a, MonsterInstance b, out int attack, out int hp, out int lumiPercent)
        {
            var spec = MonsterCatalog.Get(a.SpeciesId);
            attack = spec == null ? 0 : (int)Math.Round(LabiGrowthRules.Inherit((a.Attack + b.Attack) / 2.0, spec.BaseAttack));
            hp = spec == null ? 0 : (int)Math.Round(LabiGrowthRules.Inherit((a.Hp + b.Hp) / 2.0, spec.BaseHp));
            double bonus = BuildingRules.VariantBonus(save.LevelOf(BuildingId.Nursery));
            lumiPercent = (int)Math.Round(100 * RanchRules.LumiChance(a.IsVariant || b.IsVariant, a.IsVariant && b.IsVariant, bonus));
        }

        public static int PageCount(int items, int perPage) { return Math.Max(1, (items + perPage - 1) / perPage); }
    }
}
