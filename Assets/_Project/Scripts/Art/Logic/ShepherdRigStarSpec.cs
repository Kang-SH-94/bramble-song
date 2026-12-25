// 역할: "별빛 무대" 의상을 입은 목동의 관절 자리 표. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRigView.JointsOf가 의상을 입었을 때 읽는다.
// 자리는 그림 도구(art-authoring/shepherd-rig/star.py)가 옮긴 칸이다: 발 가운데 (250, 742), 키는 기본 옷과 같다. 그림을 다시 만들면 여기도 같이 본다.
namespace BrambleSong.Logic
{
    public static class ShepherdRigStarSpec
    {
        public static RigJoints JointsOf(bool female, int view) { return female ? Girl(view) : Boy(view); }

        // 연미복: 긴 뒷자락(허리 아래)이 걸음보다 조금 늦게 따라온다
        private static RigJoints Boy(int view)
        {
            var j = new RigJoints
            {
                Foot = P(250, 742), Torso = P(250, 579), Head = P(250, 333), Skirt = P(250, 480), SkirtFrom = 519f, SkirtTo = 633f, Scarf = P(250, 380), Pack = P(250, 400),
                Mouth = P(250, 301), Belly = P(250, 440),
                Shoulder1 = P(179, 361), Elbow1 = P(157, 437), Hand1 = P(145, 524), Shoulder2 = P(321, 361), Elbow2 = P(343, 437), Hand2 = P(355, 524),
                Hip1 = P(221, 568), Ankle1 = P(222, 735), Hip2 = P(279, 568), Ankle2 = P(278, 735),
            };
            if (view == ShepherdRigView.Back)
            {
                j.Hip1 = P(234, 568); j.Ankle1 = P(234, 735); j.Hip2 = P(266, 568); j.Ankle2 = P(266, 735);
                j.Elbow1 = P(163, 437); j.Hand1 = P(152, 526); j.Elbow2 = P(337, 437); j.Hand2 = P(348, 526);
            }
            j.Hem = new[] { P(110, 728), P(400, 728) };
            if (view != ShepherdRigView.Side) return j;
            j.Hem = new[] { P(60, 730), P(150, 686), P(235, 640) };
            j.Bow = 42f; j.Torso = P(236, 579); j.Head = P(220, 323); j.Skirt = P(225, 491);
            j.Mouth = P(340, 300); j.Belly = P(268, 440);
            j.Shoulder1 = P(216, 361); j.Elbow1 = P(217, 437); j.Hand1 = P(219, 511);
            j.Shoulder2 = P(230, 361); j.Elbow2 = P(231, 437); j.Hand2 = P(233, 511);
            j.Hip1 = j.Hip2 = P(250, 562); j.Knee1 = j.Knee2 = P(250, 638); j.Ankle1 = j.Ankle2 = P(250, 709);
            return j;
        }

        // 드레스: 허리부터 치마 전체가 종처럼 흔들린다. 다리는 치마 속에서 움직여 신발만 보인다
        private static RigJoints Girl(int view)
        {
            var j = new RigJoints
            {
                Foot = P(250, 742), Torso = P(250, 550), Head = P(250, 312), Skirt = P(250, 417), SkirtFrom = 430f, SkirtTo = 594f, Scarf = P(250, 380), Pack = P(250, 400),
                Mouth = P(250, 269), Belly = P(250, 415),
                Shoulder1 = P(192, 365), Elbow1 = P(165, 430), Hand1 = P(157, 494), Shoulder2 = P(308, 365), Elbow2 = P(335, 430), Hand2 = P(343, 494),
                Hip1 = P(237, 550), Ankle1 = P(237, 735), Hip2 = P(263, 550), Ankle2 = P(263, 735),
            };
            j.Hem = new[] { P(90, 640), P(170, 676), P(250, 690), P(330, 676), P(415, 640) }; // 앞·옆·뒤가 거의 같은 종 모양
            if (view != ShepherdRigView.Side) return j;
            j.Bow = 32f; j.Torso = P(242, 550); j.Head = P(242, 302); j.Skirt = P(242, 417);
            j.Mouth = P(331, 278); j.Belly = P(280, 412);
            j.Shoulder1 = P(242, 345); j.Elbow1 = P(242, 430); j.Hand1 = P(238, 512);
            j.Shoulder2 = P(252, 345); j.Elbow2 = P(252, 430); j.Hand2 = P(248, 512);
            j.Hip1 = j.Hip2 = P(240, 550); j.Knee1 = j.Knee2 = P(240, 636); j.Ankle1 = j.Ankle2 = P(240, 710);
            return j;
        }

        private static RigPoint P(float x, float y) { return new RigPoint(x, y); }
    }
}
