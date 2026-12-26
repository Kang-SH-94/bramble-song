// 역할: 노트를 맞힐 때 솟는 이펙트(꽃·별·음표·눈송이·나뭇잎·반딧불·물방울)의 모양·색·움직임 표.
// 붙이는 곳: 없음 (정적 표). RhythmBurstPictures가 모양과 색으로 그림을 만들고, BandSceneHud·BurstSection이 움직임을 RhythmBits에 넘긴다.
// 왜 표로 두나: 솟고 터지는 때와 세기는 모든 이펙트가 같고(같은 느낌), 모양·색·떨어지는 버릇만 다르다.
// 왜 길 색을 따르지 않나: 모두 길 색 넷을 쓰면 모양이 달라도 색감이 똑같아 보인다(사용자 지적). 어느 길인지는 노트와 누르는 자리가 이미 알려 준다.
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public sealed class RhythmBurstLook
    {
        /// <summary>모양 그림(명암만 있는 회색 그림). 하나면 네 색이 같은 모양을 쓴다.</summary>
        public string[] Shapes;
        /// <summary>이 이펙트만의 색 넷. 길마다 두 색(lane, lane + 2)이 섞여 솟는다.</summary>
        public Color[] Colors;
        /// <summary>조각 크기·머무는 시간·떨어지는 힘의 배율. 꽃이 1.</summary>
        public float Size = 1, Life = 1, Gravity = 1;
        /// <summary>도는 빠르기 배율. 0이면 돌지 않는다(음표·물방울이 거꾸로 서면 이상하다).</summary>
        public float Spin = 1;
        /// <summary>처음 기울기(도). 돌지 않는 조각이 조금씩 다르게 기운다.</summary>
        public float Tilt = 180;
        /// <summary>옆으로 하늘거리는 정도.</summary>
        public float Sway;

        /// <summary>길 색 조각과 번갈아 솟는 두 번째 그림 번호.</summary>
        public static int SecondFor(int lane) { return (lane + 2) & 3; }

        private static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }
        private static string[] One(string name) { return new[] { "RhythmFx/b_" + name + "_0" }; }
        private static string[] Four(string name) { return new[] { "RhythmFx/b_" + name + "_0", "RhythmFx/b_" + name + "_1", "RhythmFx/b_" + name + "_2", "RhythmFx/b_" + name + "_3" }; }

        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly RhythmBurstLook[] table =
        {
            // 꽃: 벚꽃 분홍과 크림
            new RhythmBurstLook { Shapes = One("flower"), Colors = new[] { C(240, 126, 168), C(250, 172, 194), C(250, 230, 224), C(214, 118, 192) } },
            // 별: 금과 은
            new RhythmBurstLook { Shapes = One("star"), Colors = new[] { C(246, 190, 62), C(252, 220, 128), C(238, 146, 54), C(214, 216, 232) }, Spin = 1.2f },
            // 음표: 보라와 금
            new RhythmBurstLook { Shapes = Four("note"), Colors = new[] { C(142, 98, 224), C(196, 136, 240), C(242, 192, 84), C(104, 112, 220) }, Size = 1.35f, Spin = 0, Tilt = 16, Gravity = 0.75f, Life = 1.1f },
            // 눈송이: 얼음 같은 흰빛 하늘
            new RhythmBurstLook { Shapes = Four("snow"), Colors = new[] { C(168, 212, 248), C(222, 238, 252), C(238, 244, 255), C(200, 200, 246) }, Size = 1.3f, Spin = 0.35f, Gravity = 0.35f, Life = 1.3f, Sway = 50 },
            // 나뭇잎: 단풍
            new RhythmBurstLook { Shapes = One("leaf"), Colors = new[] { C(212, 66, 48), C(236, 126, 38), C(238, 180, 52), C(146, 156, 58) }, Size = 1.1f, Spin = 0.6f, Gravity = 0.5f, Life = 1.25f, Sway = 90 },
            // 반딧불: 연둣빛
            new RhythmBurstLook { Shapes = One("fly"), Colors = new[] { C(178, 232, 74), C(232, 232, 96), C(118, 216, 110), C(212, 240, 120) }, Size = 1.9f, Spin = 0, Tilt = 0, Gravity = -0.12f, Life = 1.35f, Sway = 80 },
            // 물방울: 청록과 깊은 파랑
            new RhythmBurstLook { Shapes = One("drop"), Colors = new[] { C(48, 172, 210), C(78, 210, 194), C(44, 112, 216), C(150, 220, 238) }, Size = 1.1f, Spin = 0, Tilt = 8, Gravity = 1.35f },
        };

        public static RhythmBurstLook Of(RhythmBurst b) { return table[(int)b]; }
    }
}
