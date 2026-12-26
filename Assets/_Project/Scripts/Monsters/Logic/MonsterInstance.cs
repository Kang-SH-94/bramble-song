// 역할: 목장에 있는 괴물 한 마리(레벨, 경험치, 능력치, 마지막으로 먹은 날).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 저장 파일에 그대로 들어가므로 필드 이름을 바꿀 때는 저장 옮기기를 같이 만든다.
using System;

namespace BrambleSong.Logic
{
    [Serializable]
    public sealed class MonsterInstance
    {
        public int Id;
        public string SpeciesId;
        public bool IsVariant;
        public int Level = 1;
        public int Exp;
        public int Hp;
        public int Attack;
        public int Speed;
        /// <summary>마지막으로 먹이를 먹은 날. 0이면 아직 안 먹었다.</summary>
        public int LastFedDay;
        /// <summary>마지막으로 먹은 먹이가 그 라비가 좋아하는 먹이였는지(다음 아침 재료 덤이 커짐, RanchRules.FavoriteFood). 옛 저장은 false.</summary>
        public bool LastFedFavorite;
        /// <summary>암수(LabiGrowthRules). 옛 저장은 None이고 불러올 때 채운다.</summary>
        public LabiGender Gender;
        /// <summary>다 자랄 때까지 남은 밤. 0이면 다 큰 라비(옛 저장의 라비는 모두 0).</summary>
        public int GrowLeft;
        /// <summary>마지막으로 짝짓기를 한 날. 0이면 아직 안 했다.</summary>
        public int LastBredDay;

        /// <summary>다음 레벨까지 필요한 경험치.</summary>
        public int ExpToNext { get { return ExpFor(Level); } }

        /// <summary>그 레벨에서 다음 레벨로 오르는 데 드는 경험치(경험치 막대도 이 값을 본다).</summary>
        public static int ExpFor(int level) { return level * 20; }

        /// <summary>
        /// 경험치를 더하고 오른 레벨 수를 돌려준다.
        /// 레벨마다 체력 +2, 그리고 힘이나 빠르기 중 하나가 +1 (반반).
        /// </summary>
        public int GainExp(int amount, IRandom random)
        {
            Exp += amount;
            int ups = 0;
            while (Exp >= ExpToNext)
            {
                Exp -= ExpToNext;
                Level++;
                Hp += 2;
                if (random.NextDouble() < 0.5) Attack++;
                else Speed++;
                ups++;
            }
            return ups;
        }

        /// <summary>새로 만난 괴물. 기본 능력치에서 ±10% 흔들리고, 변종이면 20% 강하다.</summary>
        public static MonsterInstance CreateWild(int id, MonsterSpec spec, bool variant, IRandom random)
        {
            double f = variant ? 1.2 : 1.0;
            return new MonsterInstance
            {
                Id = id,
                SpeciesId = spec.Id,
                IsVariant = variant,
                Hp = Roll(spec.BaseHp, f, random),
                Attack = Roll(spec.BaseAttack, f, random),
                Speed = Roll(spec.BaseSpeed, f, random),
            };
        }

        internal static int Roll(double baseValue, double factor, IRandom random)
        {
            return Math.Max(1, (int)Math.Round(baseValue * factor * (0.9 + random.NextDouble() * 0.2)));
        }
    }
}
