// 역할: 서식지에 떠다니는 작은 것(반딧불, 떨어지는 잎·꽃잎, 동굴 포자)을 언제 몇 개 띄울지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). AmbientMotes가 서식지에 들어갈 때 한 번 부르고, 테스트가 값을 확인한다.
// 왜 규칙으로 뺐나: "비 오는 밤에 반딧불이 날면 안 된다" 같은 조합을 Unity 없이 자동 검사로 지키기 위해서다.
namespace BrambleSong.Logic
{
    /// <summary>떠다니는 것의 종류. 저장하지 않지만 다른 규칙처럼 숫자를 직접 적는다.</summary>
    public enum MoteKind { None = 0, Firefly = 1, Leaf = 2, Petal = 3, Spore = 4 }

    public struct MotePlan
    {
        public MoteKind Kind;
        /// <summary>화면에 동시에 떠 있는 개수(오브젝트 풀 크기).</summary>
        public int Count;
        /// <summary>그림 키. 잎·꽃잎은 "fall" 애니메이션을 가진다.</summary>
        public string SpriteKey;
    }

    public static class AmbientMoteRules
    {
        /// <summary>한 화면에 띄우는 최대 개수. 성능 예산(그림 오브젝트 수)을 지키는 상한.</summary>
        public const int MaxCount = 16;

        public static MotePlan For(HabitatId habitat, TimeSlot time, Weather weather)
        {
            // 비가 오면 떠다니는 것은 모두 쉰다(빗줄기와 겹치면 어지럽다). 동굴 안은 날씨와 상관없다.
            if (habitat == HabitatId.Cave) return Plan(MoteKind.Spore, 12, "fx.spore");
            if (weather == Weather.Rain) return Plan(MoteKind.None, 0, null);
            bool dark = time == TimeSlot.Night || time == TimeSlot.Evening;
            if (dark)
            {
                // 저녁에는 반딧불이 막 나오기 시작해 밤의 절반만 띄운다. 안개 속에서도 몇 마리는 보인다.
                int n = time == TimeSlot.Night ? 14 : 7;
                if (weather == Weather.Fog) n /= 2;
                return Plan(MoteKind.Firefly, n, "fx.firefly");
            }
            if (weather == Weather.Fog) return Plan(MoteKind.None, 0, null);
            switch (habitat)
            {
                case HabitatId.Glade: return Plan(MoteKind.Leaf, 7, "fx.leaf");
                case HabitatId.Spring: return Plan(MoteKind.Petal, 8, "fx.petal");
                default: return Plan(MoteKind.None, 0, null);   // 늪의 낮은 고요하게 둔다(안개·물 소리가 주인공)
            }
        }

        private static MotePlan Plan(MoteKind kind, int count, string key)
        {
            return new MotePlan { Kind = kind, Count = count > MaxCount ? MaxCount : count, SpriteKey = key };
        }
    }
}
