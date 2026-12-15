// 역할: 공연 챌린지 수식어(빠르게·노트 숨김·거울·놓치면 끝·블라인드)와 그 보상 배율, 금빛 기운 알 확률.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창이 켜고 끄고, 공연(BandConcert)이 판정·그리기·보상에 반영한다.
// 왜: 리듬게임 고수는 같은 곡을 스스로 어렵게 만들어 다시 친다(osu!의 모드, 태고의 달인 "도롱"·"아베코베").
//     켤수록 멜과 금빛 라비를 얻을 기회가 늘어서 다시 칠 이유가 된다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>수식어 비트. 저장(기록·설정)에 숫자로 들어가므로 끝에만 추가하고 숫자를 직접 적는다.</summary>
    [System.Flags]
    public enum BandModifier
    {
        None = 0,
        Fast = 1,        // 곡이 1.5배 빠르다(음 하나하나를 따로 내므로 음 높이는 그대로)
        Hidden = 2,      // 노트가 판정선 가까이에서 사라진다
        Mirror = 4,      // 노트 길이 좌우로 뒤집힌다
        SuddenDeath = 8, // 하나라도 놓치면 공연이 멈춘다
        Blind = 16,      // 판정 글·콤보·점수를 숨긴다(끝나고 결과창에서만)
    }

    public static class BandModifiers
    {
        public static readonly BandModifier[] All = { BandModifier.Fast, BandModifier.Hidden, BandModifier.Mirror, BandModifier.SuddenDeath, BandModifier.Blind };

        public const double FastTempo = 1.5;
        /// <summary>노트 숨김: 판정선에서 이 비율(노트 길 높이)보다 가까워지면 그리지 않는다.</summary>
        public const float HiddenFraction = 0.35f;
        /// <summary>금빛 기운 알 확률 상한.</summary>
        public const double MaxGoldenEggChance = 0.4;

        public static bool Has(int mods, BandModifier m)
        {
            return (mods & (int)m) != 0;
        }

        public static int Toggle(int mods, BandModifier m)
        {
            return mods ^ (int)m;
        }

        /// <summary>수식어 하나의 보상 덧셈 몫(0.3 = +30%). 거울은 손이 헷갈릴 뿐이라 작다.</summary>
        public static double Bonus(BandModifier m)
        {
            switch (m)
            {
                case BandModifier.Fast: return 0.3;
                case BandModifier.Hidden: return 0.15;
                case BandModifier.Mirror: return 0.05;
                case BandModifier.SuddenDeath: return 0.2;
                case BandModifier.Blind: return 0.1;
                default: return 0;
            }
        }

        /// <summary>켠 수식어 모두의 보상 배율(1 + 몫의 합).</summary>
        public static double Multiplier(int mods)
        {
            double m = 1;
            foreach (var x in All) if (Has(mods, x)) m += Bonus(x);
            return m;
        }

        /// <summary>곡 빠르기 배율(칸 길이는 이 값으로 나눈다).</summary>
        public static double Tempo(int mods)
        {
            return Has(mods, BandModifier.Fast) ? FastTempo : 1;
        }

        /// <summary>거울이면 길을 좌우로 뒤집는다.</summary>
        public static void Apply(int mods, int keyCount, List<BandChartNote> chart)
        {
            if (!Has(mods, BandModifier.Mirror)) return;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                n.Lane = keyCount - 1 - n.Lane;
                chart[i] = n;
            }
        }

        /// <summary>
        /// 금빛 기운 알 확률: 수식어를 켜고 S 이상이면 (배율 - 1) × 0.5, 상한 40%. 수식어가 없거나 A 이하면 0.
        /// </summary>
        public static double GoldenEggChance(int mods, BandRank rank)
        {
            if (rank < BandRank.S) return 0;
            double c = (Multiplier(mods) - 1) * 0.5;
            return c > MaxGoldenEggChance ? MaxGoldenEggChance : c;
        }

        /// <summary>
        /// 금빛 기운 알을 굴린다(그날 보상을 받을 때 한 번). 무대에 선 라비 가운데 한 종의 알, 부모가 금빛인 알처럼 금빛이 잘 나온다.
        /// 목장 자리가 없으면 주지 않는다. 받은 종 Id(없으면 null).
        /// </summary>
        public static string RollGoldenEgg(SaveData save, IList<MonsterInstance> members, int mods, BandRank rank, IRandom random)
        {
            if (members.Count == 0 || !VillageRules.HasRanchRoom(save)) return null;
            if (random.NextDouble() >= GoldenEggChance(mods, rank)) return null;
            var m = members[(int)(random.NextDouble() * members.Count) % members.Count];
            var spec = MonsterCatalog.Get(m.SpeciesId);
            if (spec == null) return null;
            save.Eggs.Add(new EggData { SpeciesId = spec.Id, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed, ParentVariant = true });
            return spec.Id;
        }
    }
}
