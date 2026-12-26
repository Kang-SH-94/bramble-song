// 역할: 노트를 맞힐 때 솟는 이펙트(꽃·별·음표·눈송이·나뭇잎·반딧불·물방울)의 그림과 움직임 표.
// 붙이는 곳: 없음 (정적 표). BandSceneHud가 고른 이펙트의 줄을 읽어 RhythmBits에 넘긴다.
// 왜 표로 두나: 솟고 터지는 때와 세기는 모든 이펙트가 같고(같은 느낌), 그림과 떨어지는 버릇만 다르다.
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public sealed class RhythmBurstLook
    {
        /// <summary>길 색 차례(하늘·풀·금·분홍)의 그림 넷.</summary>
        public string[] Pictures;
        /// <summary>길 색 조각과 번갈아 솟는 두 번째 색(Pictures 번호). 한 색만 솟으면 밝은 길에 묻힌다. 길 색과 같으면 이웃 색을 쓴다.</summary>
        public int Second;
        public int SecondFor(int color) { return Second != color ? Second : color == 0 ? 1 : 0; }
        /// <summary>조각 크기·머무는 시간·떨어지는 힘의 배율. 꽃이 1.</summary>
        public float Size = 1, Life = 1, Gravity = 1;
        /// <summary>도는 빠르기 배율. 0이면 돌지 않는다(음표·물방울이 거꾸로 서면 이상하다).</summary>
        public float Spin = 1;
        /// <summary>처음 기울기(도). 돌지 않는 조각이 조금씩 다르게 기운다.</summary>
        public float Tilt = 180;
        /// <summary>옆으로 하늘거리는 정도.</summary>
        public float Sway;

        private static string[] Set(string name)
        {
            return new[] { "RhythmFx/b_" + name + "_blue", "RhythmFx/b_" + name + "_green", "RhythmFx/b_" + name + "_gold", "RhythmFx/b_" + name + "_pink" };
        }

        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly RhythmBurstLook[] table =
        {
            new RhythmBurstLook { Pictures = new[] { "RhythmFx/f_blue", "RhythmFx/leaf", "RhythmFx/f_gold", "RhythmFx/f_pink" } },
            new RhythmBurstLook { Pictures = Set("star"), Second = 2, Spin = 1.2f },
            new RhythmBurstLook { Pictures = Set("note"), Second = 2, Size = 1.35f, Spin = 0, Tilt = 16, Gravity = 0.75f, Life = 1.1f },
            new RhythmBurstLook { Pictures = Set("snow"), Second = 0, Size = 1.3f, Spin = 0.35f, Gravity = 0.35f, Life = 1.3f, Sway = 50 },
            new RhythmBurstLook { Pictures = Set("leaf"), Second = 2, Size = 1.1f, Spin = 0.6f, Gravity = 0.5f, Life = 1.25f, Sway = 90 },
            new RhythmBurstLook { Pictures = Set("fly"), Second = 2, Size = 1.9f, Spin = 0, Tilt = 0, Gravity = -0.12f, Life = 1.35f, Sway = 80 },
            new RhythmBurstLook { Pictures = Set("drop"), Second = 0, Size = 1.1f, Spin = 0, Tilt = 8, Gravity = 1.35f },
        };

        public static RhythmBurstLook Of(RhythmBurst b) { return table[(int)b]; }
    }
}
