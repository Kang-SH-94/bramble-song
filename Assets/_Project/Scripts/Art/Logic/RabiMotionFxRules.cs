// 역할: 라비가 어떤 동작(걷기·공격)을 할 때 어떤 이펙트를 얼마나 자주, 어느 쪽으로 내는지 정하는 표.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RabiMotionFx가 부르고, 테스트가 값을 확인한다.
// 왜: 사용자 요청 "능력이 있을 것 같은 이름은 그에 맞는 이펙트, 상시로 두지 말고 특정 동작에서만".
//     그래서 가만히 있을 때(Idle)는 어떤 라비도 이펙트를 내지 않는다(테스트로 지킨다). 눈 피로도 줄인다(작업 규칙 10번).
namespace BrambleSong.Logic
{
    /// <summary>라비의 동작. 저장하지 않지만 숫자를 직접 적는다.</summary>
    public enum RabiMotion { Idle = 0, Walk = 1, Attack = 2 }

    /// <summary>이펙트 종류. 그림 키는 fx.motion.&lt;소문자 이름&gt;.loop.0~2.</summary>
    public enum MotionFxKind { None = 0, Wind = 1, Shadow = 2, Firefly = 3, Ember = 4, Mist = 5, Spark = 6, Crystal = 7, Thorn = 8, Dust = 9, Note = 10 }

    public struct MotionFxStyle
    {
        public MotionFxKind Kind;
        /// <summary>조각 하나를 내는 사이(초). 공격은 한 번에 Burst개를 낸다.</summary>
        public float Interval;
        /// <summary>조각 하나가 사는 시간(초). 3장을 이 시간에 나눠 보여 준다.</summary>
        public float Life;
        /// <summary>앞쪽(라비가 보는 쪽)을 +로 한 움직임(타일/초). 뒤로 흐르면 음수.</summary>
        public float VelForward, VelUp;
        /// <summary>나오는 자리: 몸 가운데에서 앞쪽(+)으로, 몸 높이 비율(0=발, 1=머리 위).</summary>
        public float OffsetForward, OffsetUpRatio;
        /// <summary>나오는 자리를 흩뜨리는 폭(타일).</summary>
        public float Spread;
        /// <summary>공격 때 한 번에 내는 개수.</summary>
        public int Burst;
        /// <summary>몸 뒤에 그릴지(연기·먼지) 앞에 그릴지(불꽃·음표).</summary>
        public bool Behind;
    }

    public static class RabiMotionFxRules
    {
        /// <summary>한 라비가 동시에 띄우는 조각의 최대 개수(오브젝트 풀 크기). 성능 예산.</summary>
        public const int PoolSize = 6;

        public static readonly MotionFxStyle NoFx = new MotionFxStyle { Kind = MotionFxKind.None };

        public static MotionFxStyle For(string speciesId, RabiMotion motion)
        {
            if (motion == RabiMotion.Idle || speciesId == null) return NoFx;
            bool walk = motion == RabiMotion.Walk;
            switch (speciesId)
            {
                // 폭풍매: 가만히 있을 땐 그대로, 움직이면 바람을 타고(뒤로 흐르는 바람 줄), 덮칠 때 번개 불꽃.
                case "hawk": return walk ? Trail(MotionFxKind.Wind, 0.14f, 0.5f, -3.2f, 0.2f, 0.45f, 0.6f, false) : Hit(MotionFxKind.Spark, 3, 0.35f);
                case "bird": return walk ? Trail(MotionFxKind.Wind, 0.22f, 0.45f, -2.6f, 0.1f, 0.4f, 0.3f, false) : NoFx;
                // 그림자 짐승: 지나간 자리에 그림자 연기가 피어오른다.
                case "panther":
                case "wolf": return walk ? Trail(MotionFxKind.Shadow, 0.16f, 0.7f, -0.4f, 0.6f, 0.05f, 0.25f, true) : Hit(MotionFxKind.Shadow, 4, 0.6f);
                case "deer": return walk ? Trail(MotionFxKind.Firefly, 0.3f, 0.9f, -0.3f, 0.5f, 0.3f, 0.9f, false) : NoFx;
                case "moth": return walk ? Trail(MotionFxKind.Firefly, 0.25f, 0.7f, -0.4f, -0.3f, 0.5f, 0.3f, false) : NoFx;
                case "wisp": return walk ? Trail(MotionFxKind.Ember, 0.12f, 0.5f, -0.6f, 1.2f, 0.5f, 0.6f, false) : Hit(MotionFxKind.Ember, 4, 0.5f);
                case "owl": return walk ? Trail(MotionFxKind.Mist, 0.24f, 0.8f, -0.6f, 0.2f, 0.4f, 0.1f, true) : NoFx;
                // 돌개바람들소: 걸을 때 갈기에서 바람이 일고, 돌진하면 흙먼지.
                case "bison": return walk ? Trail(MotionFxKind.Wind, 0.2f, 0.5f, -2.2f, 0.2f, 0.45f, 0.5f, false) : Hit(MotionFxKind.Dust, 3, 0.45f);
                // 운석코뿔소: 무거운 돌진에 흙먼지(멧돼지와 같은 갈래).
                case "rhino":
                case "boar": return walk ? Trail(MotionFxKind.Dust, 0.2f, 0.45f, -1.2f, 0.4f, 0.45f, 0.05f, true) : Hit(MotionFxKind.Dust, 3, 0.45f);
                case "lizard":
                case "raccoon": return walk ? NoFx : Hit(MotionFxKind.Crystal, 3, 0.45f);
                case "fox":
                case "snake": return walk ? NoFx : Hit(MotionFxKind.Thorn, 3, 0.5f);
                case "songbird": return walk ? Trail(MotionFxKind.Note, 0.5f, 0.9f, -0.2f, 0.8f, 0.3f, 0.8f, false) : Hit(MotionFxKind.Note, 2, 0.8f);
                default: return NoFx;
            }
        }

        /// <summary>그림 키 앞부분. 예: fx.motion.wind (뒤에 .loop.0~2)</summary>
        public static string SpriteKey(MotionFxKind kind)
        {
            switch (kind)
            {
                case MotionFxKind.Wind: return "fx.motion.wind";
                case MotionFxKind.Shadow: return "fx.motion.shadow";
                case MotionFxKind.Firefly: return "fx.motion.firefly";
                case MotionFxKind.Ember: return "fx.motion.ember";
                case MotionFxKind.Mist: return "fx.motion.mist";
                case MotionFxKind.Spark: return "fx.motion.spark";
                case MotionFxKind.Crystal: return "fx.motion.crystal";
                case MotionFxKind.Thorn: return "fx.motion.thorn";
                case MotionFxKind.Dust: return "fx.motion.dust";
                case MotionFxKind.Note: return "fx.motion.note";
                default: return null;
            }
        }

        /// <summary>"monster.hawk.variant" 같은 그림 키에서 종 이름(hawk)을 꺼낸다. 라비가 아니면 null.</summary>
        public static string SpeciesOf(string spriteKey)
        {
            const string prefix = "monster.";
            if (spriteKey == null || !spriteKey.StartsWith(prefix)) return null;
            int end = spriteKey.IndexOf('.', prefix.Length);
            return end < 0 ? spriteKey.Substring(prefix.Length) : spriteKey.Substring(prefix.Length, end - prefix.Length);
        }

        /// <summary>걷기: 몸 뒤쪽(OffsetForward -0.4타일)에서 하나씩 나와 흐른다. spread는 위아래로 흩뜨리는 폭(타일).</summary>
        private static MotionFxStyle Trail(MotionFxKind k, float interval, float life, float velF, float velUp, float offUp, float spread, bool behind)
        {
            return new MotionFxStyle { Kind = k, Interval = interval, Life = life, VelForward = velF, VelUp = velUp, OffsetForward = -0.4f, OffsetUpRatio = offUp, Spread = spread, Burst = 1, Behind = behind };
        }

        private static MotionFxStyle Hit(MotionFxKind k, int burst, float life)
        {
            // 공격: 보는 쪽 앞에서 사방으로 조금 튄다.
            return new MotionFxStyle { Kind = k, Interval = 0f, Life = life, VelForward = 1.2f, VelUp = 0.8f, OffsetForward = 0.6f, OffsetUpRatio = 0.55f, Spread = 0.35f, Burst = burst, Behind = false };
        }
    }
}
