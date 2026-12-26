// 역할: 노래 테스트 화면에서 해 보는 우두머리전(시험용)의 규칙. 어느 라비가 우두머리인지, 시험용 동료, 고를 수 있는 시작 단계를 정한다.
//       저장(SaveData)을 아예 받지 않는다: 시험이 실제 기회 수·도감을 바꿀 길이 없게.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). SongTestScreen·BossTestRun이 부른다. EditMode 테스트 BossTestRulesTests.
namespace BrambleSong.Logic
{
    /// <summary>우두머리를 골랐을 때 무엇부터 해 볼지. 화면의 단추 순서와 같다. 저장하지 않는다.</summary>
    public enum BossTestStart { FirstStage = 0, ConcertOnly = 1, PlainTaming = 2 }

    public static class BossTestRules
    {
        private static readonly HabitatId[] Habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        /// <summary>함께 겨루는 시험용 동료. 처음 만나는 라비라 누구에게나 익숙하다.</summary>
        public const string Companion = "fox";

        /// <summary>이 종이 우두머리로 나오는 서식지. 우두머리가 아니면 false.</summary>
        public static bool TryHabitat(string speciesId, out HabitatId habitat)
        {
            foreach (var h in Habitats)
            {
                if (TrailBossRules.SpeciesFor(h) != speciesId) continue;
                habitat = h;
                return true;
            }
            habitat = HabitatId.Glade;
            return false;
        }

        public static bool IsBoss(string speciesId)
        {
            HabitatId h;
            return TryHabitat(speciesId, out h);
        }

        /// <summary>
        /// 시험용 우두머리전 하나. 보통 테이밍을 골랐거나 우두머리가 아니면 null.
        /// 기회는 늘 한 번이다: 지면 바로 결과를 보고 다시 고르는 편이 시험하기 빠르다.
        /// </summary>
        public static BossDuelState Open(string speciesId, BossTestStart start)
        {
            HabitatId habitat;
            if (start == BossTestStart.PlainTaming || !TryHabitat(speciesId, out habitat)) return null;
            var duel = new BossDuelState(habitat, Companion);
            if (start == BossTestStart.ConcertOnly) duel.ClearDuel();
            return duel;
        }

        /// <summary>2단계에서 꺾은 기세(0~100%). 다 못 꺾었는데 반올림으로 100이 되지 않게 버린다.</summary>
        public static int BrokenPercent(BossDuelState duel)
        {
            if (duel == null || duel.ConcertNeed <= 0) return 0;
            return System.Math.Min(100, duel.ConcertPoints * 100 / duel.ConcertNeed);
        }
    }
}
