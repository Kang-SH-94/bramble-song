// 역할: 라비 한 마리가 경험치를 받아 자란 기록(전·후 레벨, 오른 능력치)과, 막대가 차오르는 중간 모습 계산.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). SerenadeRules.Play가 만들고 목장 창(RanchPanel)이 막대와 "무엇이 올랐는지" 글에 쓴다.
// 왜: 경험치는 전에도 올랐지만 화면 어디에도 안 보여 "자란 건 어떻게 알아?"라는 지적을 받았다(12-26).
namespace BrambleSong.Logic
{
    public sealed class MonsterGrowth
    {
        public MonsterInstance Monster;
        public int FromLevel, FromExp, Gained;
        public int LevelUps, HpUp, AttackUp, SpeedUp;

        /// <summary>경험치를 주고(MonsterInstance.GainExp) 무엇이 얼마나 올랐는지 적어 돌려준다.</summary>
        public static MonsterGrowth Give(MonsterInstance m, int exp, IRandom random)
        {
            var g = new MonsterGrowth { Monster = m, FromLevel = m.Level, FromExp = m.Exp, Gained = exp };
            int hp = m.Hp, attack = m.Attack, speed = m.Speed;
            g.LevelUps = m.GainExp(exp, random);
            g.HpUp = m.Hp - hp;
            g.AttackUp = m.Attack - attack;
            g.SpeedUp = m.Speed - speed;
            return g;
        }

        /// <summary>막대가 progress(0~1)만큼 찼을 때 보일 레벨과 경험치. 레벨이 오르면 막대는 0부터 다시 찬다.</summary>
        public void At(double progress, out int level, out double exp)
        {
            double k = progress < 0 ? 0 : progress > 1 ? 1 : progress;
            level = FromLevel;
            exp = FromExp + Gained * k;
            while (exp >= MonsterInstance.ExpFor(level))
            {
                exp -= MonsterInstance.ExpFor(level);
                level++;
            }
        }
    }
}
