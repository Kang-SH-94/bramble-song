// 역할: 라비 종마다의 뼈대 자리 표(옆·앞·뒤), 그림판(labi_rig) 속 자리, 움직임 성격. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. LabiRig·NewArtSprites와 테스트가 Find로 찾는다. 좌표는 원본 그림의 칸이다.
//   이 파일은 그림 도구(art-authoring/labi-rig/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public sealed class LabiRigEntry
    {
        public string Species;
        /// <summary>두 배 그림판(1칸 64)에서 서 있는 키.</summary>
        public float GameHeight;
        public LabiGait Gait;
        /// <summary>옆·앞·뒤 순서.</summary>
        public LabiShape[] Shapes;
    }

    public static class LabiRigTable
    {
        public const int AtlasWidth = 1024, AtlasHeight = 1260;
        /// <summary>그림판은 게임 그림판(1칸 64)보다 이만큼 촘촘하다.</summary>
        public const int Dense = 2;

        public static readonly LabiRigEntry[] Entries =
        {
            new LabiRigEntry
            {
                Species = "mouse", GameHeight = 47f, Gait = new LabiGait { Move = LabiMove.Hop, Rate = 4.2f, Height = 0.12f, Tilt = 7f, Squash = 0.1f, Ear = 9f, Tail = 16f, Stride = 0.5f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 101, Y = 74, W = 704, H = 685, Foot = new RigPoint(530, 735), Tall = 650,
                        AtlasX = 0, AtlasY = 1123, LeftX = 105, LeftY = 1123, AtlasW = 102, AtlasH = 99,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 650, 378, 120, 130, 650, 270),
                            LabiRegion.At(LabiBone.Ear1, 500, 265, 75, 25, 460, 205),
                            LabiRegion.At(LabiBone.Ear2, 670, 190, 60, 20, 672, 145),
                            LabiRegion.Tail(28, 26, 25, 345, 590, 270, 630, 180, 660, 125, 730),
                        },
                    },
                    new LabiShape
                    {
                        X = 450, Y = 310, W = 317, H = 407, Foot = new RigPoint(608, 708), Tall = 388,
                        AtlasX = 210, AtlasY = 1123, LeftX = 290, LeftY = 1123, AtlasW = 77, AtlasH = 99,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 608, 506.5f, 85, 90, 608, 430),
                            LabiRegion.At(LabiBone.Ear1, 545, 395, 45, 14, 523, 365),
                            LabiRegion.At(LabiBone.Ear2, 675, 395, 45, 14, 697, 365),
                        },
                    },
                    new LabiShape
                    {
                        X = 840, Y = 316, W = 377, H = 470, Foot = new RigPoint(995, 712), Tall = 387,
                        AtlasX = 118, AtlasY = 896, LeftX = 212, LeftY = 896, AtlasW = 91, AtlasH = 114,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 990, 522, 80, 90, 990, 450),
                            LabiRegion.At(LabiBone.Ear1, 930, 400, 45, 14, 905, 370),
                            LabiRegion.At(LabiBone.Ear2, 1046, 400, 45, 14, 1071, 370),
                            LabiRegion.Tail(22, 20, 14, 1015, 630, 1070, 675, 1140, 720, 1200, 770),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "fox", GameHeight = 69f, Gait = new LabiGait { Move = LabiMove.Trot, Rate = 2f, Height = 0.09f, Tilt = 6f, Squash = 0.06f, Ear = 10f, Tail = 13f, Head = 8f, Stride = 0.42f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 19, Y = 19, W = 437, H = 408, Foot = new RigPoint(245, 412), Tall = 387,
                        AtlasX = 790, AtlasY = 183, LeftX = 0, LeftY = 351, AtlasW = 156, AtlasH = 145,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 325, 215, 75, 60, 370, 140),
                            LabiRegion.Tail(62, 70, 20, 190, 235, 125, 240, 105, 190, 125, 130),
                            LabiRegion.At(LabiBone.Ear1, 315, 120, 26, 10, 307, 105, 295, 45),
                            LabiRegion.At(LabiBone.Ear2, 375, 95, 18, 10, 383, 85, 395, 40),
                        },
                        Legs = new[]
                        {
                            new LabiLeg { Bone = LabiBone.LegD, Near = false, Hip = new RigPoint(228, 300), Knee = new RigPoint(203, 352), Ankle = new RigPoint(232, 392), X = 189.88f, Y = 291.94f, W = 81.24f, H = 120.99f, AtlasX = 780, AtlasY = 1123, LeftX = 812, LeftY = 1123, AtlasW = 29, AtlasH = 43 },
                            new LabiLeg { Bone = LabiBone.LegB, Near = false, Hip = new RigPoint(330, 296), Knee = new RigPoint(331, 356), Ankle = new RigPoint(336, 398), X = 301.93f, Y = 289.12f, W = 64.43f, H = 126.62f, AtlasX = 728, AtlasY = 1123, LeftX = 754, LeftY = 1123, AtlasW = 23, AtlasH = 45 },
                            new LabiLeg { Bone = LabiBone.LegC, Near = true, Hip = new RigPoint(178, 284), Knee = new RigPoint(150, 350), Ankle = new RigPoint(170, 398), X = 133.85f, Y = 272.24f, W = 78.44f, H = 143.50f, AtlasX = 584, AtlasY = 1123, LeftX = 615, LeftY = 1123, AtlasW = 28, AtlasH = 51 },
                            new LabiLeg { Bone = LabiBone.LegA, Near = true, Hip = new RigPoint(294, 284), Knee = new RigPoint(296, 352), Ankle = new RigPoint(302, 404), X = 257.11f, Y = 272.24f, W = 70.03f, H = 154.76f, AtlasX = 528, AtlasY = 1123, LeftX = 556, LeftY = 1123, AtlasW = 25, AtlasH = 55 },
                        },
                    },
                    new LabiShape
                    {
                        X = 19, Y = 19, W = 296, H = 408, Foot = new RigPoint(150, 414), Tall = 390,
                        AtlasX = 527, AtlasY = 351, LeftX = 635, LeftY = 351, AtlasW = 105, AtlasH = 144,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 110, 205, 75, 40, 110, 130),
                            LabiRegion.Tail(45, 52, 15, 190, 275, 222, 250, 240, 190, 225, 130),
                            LabiRegion.At(LabiBone.Ear1, 62, 95, 26, 10, 55, 80, 45, 50),
                            LabiRegion.At(LabiBone.Ear2, 142, 95, 26, 10, 150, 80, 160, 50),
                            LabiRegion.At(LabiBone.LegD, 200, 290, 20, 8, 200, 330, 200, 398).Within(40, 200, 290, 0, 1),
                            LabiRegion.At(LabiBone.LegA, 105, 280, 20, 6, 105, 320, 108, 408).Within(50, 105, 280, 0, 1),
                            LabiRegion.At(LabiBone.LegB, 150, 280, 22, 6, 150, 320, 148, 414).Within(50, 150, 280, 0, 1),
                        },
                    },
                    new LabiShape
                    {
                        X = 40, Y = 19, W = 235, H = 408, Foot = new RigPoint(175, 410), Tall = 388,
                        AtlasX = 159, AtlasY = 351, LeftX = 246, LeftY = 351, AtlasW = 84, AtlasH = 145,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 110, 190, 70, 50, 110, 110),
                            LabiRegion.Tail(42, 50, 22, 195, 310, 180, 250, 168, 190, 165, 150),
                            LabiRegion.At(LabiBone.Ear1, 75, 95, 26, 10, 68, 80, 60, 45),
                            LabiRegion.At(LabiBone.Ear2, 160, 95, 26, 10, 167, 80, 175, 45),
                            LabiRegion.At(LabiBone.LegB, 158, 310, 16, 6, 160, 345, 158, 378).Within(30, 158, 310, 0, 1),
                            LabiRegion.At(LabiBone.LegA, 113, 300, 18, 6, 113, 330, 112, 385).Within(40, 113, 300, 0, 1),
                            LabiRegion.At(LabiBone.LegC, 200, 295, 25, 8, 198, 330, 188, 410).Within(50, 200, 295, 0, 1),
                            LabiRegion.At(LabiBone.LegD, 240, 290, 25, 8, 240, 320, 243, 400).Within(45, 240, 290, 0, 1),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "squirrel", GameHeight = 60f, Gait = new LabiGait { Move = LabiMove.Hop, Rate = 2.9f, Height = 0.2f, Tilt = 12f, Squash = 0.12f, Ear = 9f, Tail = 11f, Stride = 0.7f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 148, Y = 82, W = 727, H = 664, Foot = new RigPoint(580, 728), Tall = 633,
                        AtlasX = 230, AtlasY = 643, LeftX = 371, LeftY = 643, AtlasW = 138, AtlasH = 126,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 650, 445, 150, 110, 650, 310),
                            LabiRegion.At(LabiBone.Ear1, 590, 240, 50, 25, 540, 110, 575, 205),
                            LabiRegion.At(LabiBone.Ear2, 650, 185, 35, 18, 630, 110, 655, 160),
                            LabiRegion.Tail(75, 185, 25, 440, 650, 330, 560, 330, 370, 325, 250),
                        },
                    },
                    new LabiShape
                    {
                        X = 435, Y = 358, W = 317, H = 361, Foot = new RigPoint(642, 708), Tall = 340,
                        AtlasX = 0, AtlasY = 643, LeftX = 115, LeftY = 643, AtlasW = 112, AtlasH = 127,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 642, 537.5f, 75, 60, 642, 470),
                            LabiRegion.At(LabiBone.Ear1, 590, 425, 28, 12, 585, 395),
                            LabiRegion.At(LabiBone.Ear2, 690, 425, 28, 12, 695, 395),
                            LabiRegion.Tail(45, 75, 14, 520, 660, 525, 580, 510, 500, 510, 440),
                        },
                    },
                    new LabiShape
                    {
                        X = 850, Y = 362, W = 369, H = 356, Foot = new RigPoint(990, 702), Tall = 334,
                        AtlasX = 698, AtlasY = 499, LeftX = 832, LeftY = 499, AtlasW = 131, AtlasH = 128,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 965, 532, 80, 50, 965, 460),
                            LabiRegion.At(LabiBone.Ear1, 925, 425, 28, 12, 917, 400),
                            LabiRegion.At(LabiBone.Ear2, 1017, 425, 28, 12, 1025, 400),
                            LabiRegion.Tail(55, 95, 14, 1080, 660, 1100, 570, 1120, 500, 1120, 460),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "hedgehog", GameHeight = 51f, Gait = new LabiGait { Move = LabiMove.Waddle, Rate = 2.1f, Height = 0.03f, Tilt = 8f, Squash = 0.12f, Ear = 6f, Head = 6f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 171, Y = 89, W = 679, H = 663, Foot = new RigPoint(560, 732), Tall = 632,
                        AtlasX = 716, AtlasY = 896, LeftX = 829, LeftY = 896, AtlasW = 110, AtlasH = 107,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 700, 476, 140, 160, 700, 350),
                            LabiRegion.At(LabiBone.Foot1, 510, 690, 48, 25, 490, 705, 540, 712),
                            LabiRegion.At(LabiBone.Foot2, 650, 670, 38, 20, 640, 680, 680, 678),
                        },
                    },
                    new LabiShape
                    {
                        X = 443, Y = 328, W = 345, H = 390, Foot = new RigPoint(618, 708), Tall = 370,
                        AtlasX = 306, AtlasY = 896, LeftX = 404, LeftY = 896, AtlasW = 95, AtlasH = 108,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 618, 581, 90, 90, 618, 500),
                            LabiRegion.At(LabiBone.Ear1, 540, 435, 20, 12, 525, 420),
                            LabiRegion.At(LabiBone.Ear2, 696, 435, 20, 12, 711, 420),
                            LabiRegion.At(LabiBone.Foot1, 545, 690, 28, 18, 545, 692),
                            LabiRegion.At(LabiBone.Foot2, 699, 690, 28, 18, 699, 692),
                        },
                    },
                    new LabiShape
                    {
                        X = 834, Y = 334, W = 371, H = 387, Foot = new RigPoint(1020, 710), Tall = 365,
                        AtlasX = 502, AtlasY = 896, LeftX = 609, LeftY = 896, AtlasW = 104, AtlasH = 108,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 1020, 541, 90, 100, 1020, 460),
                            LabiRegion.At(LabiBone.Foot1, 940, 695, 22, 15, 935, 702),
                            LabiRegion.At(LabiBone.Foot2, 1100, 695, 22, 15, 1105, 702),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "owl", GameHeight = 67f, Gait = new LabiGait { Move = LabiMove.Waddle, Rate = 1.6f, Height = 0.03f, Tilt = 7f, Squash = 0.1f, Ear = 7f, Tail = 7f, Head = 6f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 140, Y = 72, W = 624, H = 681, Foot = new RigPoint(540, 725), Tall = 645,
                        AtlasX = 743, AtlasY = 351, LeftX = 876, LeftY = 351, AtlasW = 130, AtlasH = 141,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 580, 326, 140, 110, 580, 200),
                            LabiRegion.At(LabiBone.Ear1, 470, 150, 35, 25, 425, 130),
                            LabiRegion.At(LabiBone.Ear2, 670, 140, 30, 20, 680, 100),
                            LabiRegion.Tail(35, 30, 30, 330, 560, 260, 610, 200, 640, 155, 665),
                            LabiRegion.At(LabiBone.Foot1, 480, 680, 50, 22, 480, 705),
                            LabiRegion.At(LabiBone.Foot2, 650, 640, 45, 20, 650, 660),
                        },
                    },
                    new LabiShape
                    {
                        X = 458, Y = 316, W = 293, H = 395, Foot = new RigPoint(606, 700), Tall = 375,
                        AtlasX = 0, AtlasY = 499, LeftX = 108, LeftY = 499, AtlasW = 105, AtlasH = 141,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 606, 491, 90, 70, 606, 410),
                            LabiRegion.At(LabiBone.Ear1, 535, 350, 25, 15, 515, 340),
                            LabiRegion.At(LabiBone.Ear2, 677, 350, 25, 15, 697, 340),
                            LabiRegion.At(LabiBone.Wing1, 505, 450, 12, 16, 490, 480, 485, 600),
                            LabiRegion.At(LabiBone.Wing2, 707, 450, 12, 16, 722, 480, 727, 600),
                            LabiRegion.At(LabiBone.Foot1, 550, 675, 30, 15, 550, 687),
                            LabiRegion.At(LabiBone.Foot2, 660, 675, 30, 15, 660, 687),
                        },
                    },
                    new LabiShape
                    {
                        X = 849, Y = 317, W = 278, H = 428, Foot = new RigPoint(988, 720), Tall = 395,
                        AtlasX = 333, AtlasY = 351, LeftX = 430, LeftY = 351, AtlasW = 94, AtlasH = 145,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 988, 501, 90, 80, 988, 420),
                            LabiRegion.At(LabiBone.Ear1, 915, 350, 25, 15, 895, 340),
                            LabiRegion.At(LabiBone.Ear2, 1059, 350, 25, 15, 1079, 340),
                            LabiRegion.At(LabiBone.Wing1, 890, 470, 12, 16, 874, 540, 885, 640),
                            LabiRegion.At(LabiBone.Wing2, 1090, 470, 12, 16, 1106, 540, 1095, 640),
                            LabiRegion.At(LabiBone.Foot1, 920, 690, 16, 12, 918, 697),
                            LabiRegion.At(LabiBone.Foot2, 1060, 690, 16, 12, 1062, 697),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "bird", GameHeight = 48f, Gait = new LabiGait { Move = LabiMove.Hop, Rate = 3.2f, Height = 0.17f, Tilt = 7f, Squash = 0.11f, Ear = 14f, Tail = 10f, Stride = 0.5f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 172, Y = 76, W = 671, H = 674, Foot = new RigPoint(560, 730), Tall = 642,
                        AtlasX = 454, AtlasY = 1015, LeftX = 557, LeftY = 1015, AtlasW = 100, AtlasH = 101,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 690, 358, 120, 120, 690, 250),
                            LabiRegion.At(LabiBone.Ear1, 650, 165, 42, 18, 655, 120),
                            LabiRegion.Tail(60, 105, 28, 390, 520, 330, 480, 270, 450, 210, 435),
                        },
                    },
                    new LabiShape
                    {
                        X = 436, Y = 314, W = 344, H = 406, Foot = new RigPoint(606, 708), Tall = 386,
                        AtlasX = 660, AtlasY = 1015, LeftX = 749, LeftY = 1015, AtlasW = 86, AtlasH = 101,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 606, 497.5f, 75, 75, 606, 430),
                            LabiRegion.At(LabiBone.Ear1, 604, 365, 24, 10, 604, 345),
                            LabiRegion.At(LabiBone.Wing1, 505, 505, 20, 14, 500, 515, 455, 615),
                            LabiRegion.At(LabiBone.Wing2, 711, 505, 20, 14, 716, 515, 761, 615),
                        },
                    },
                    new LabiShape
                    {
                        X = 813, Y = 314, W = 346, H = 399, Foot = new RigPoint(985, 700), Tall = 378,
                        AtlasX = 838, AtlasY = 1015, LeftX = 929, LeftY = 1015, AtlasW = 88, AtlasH = 101,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 985, 497.5f, 75, 75, 985, 430),
                            LabiRegion.At(LabiBone.Ear1, 983, 365, 24, 10, 983, 345),
                            LabiRegion.At(LabiBone.Wing1, 890, 505, 24, 14, 875, 525, 830, 620),
                            LabiRegion.At(LabiBone.Wing2, 1080, 505, 24, 14, 1095, 525, 1140, 620),
                            LabiRegion.Tail(45, 60, 14, 985, 610, 985, 640, 985, 665, 985, 690),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "rabbit", GameHeight = 62f, Gait = new LabiGait { Move = LabiMove.Hop, Rate = 2.3f, Height = 0.28f, Tilt = 13f, Squash = 0.13f, Ear = 13f, Tail = 0f, Stride = 0.9f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 268, Y = 87, W = 480, H = 686, Foot = new RigPoint(540, 735), Tall = 620,
                        AtlasX = 216, AtlasY = 499, LeftX = 315, LeftY = 499, AtlasW = 96, AtlasH = 137,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 610, 420, 100, 90, 610, 330),
                            LabiRegion.At(LabiBone.Ear1, 545, 285, 0, 1).Within(70, 540, 280, -0.55f, -0.835f),
                        },
                    },
                    new LabiShape
                    {
                        X = 445, Y = 36, W = 328, H = 725, Foot = new RigPoint(608, 730), Tall = 670,
                        AtlasX = 570, AtlasY = 499, LeftX = 634, LeftY = 499, AtlasW = 61, AtlasH = 134,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 608, 416.5f, 85, 90, 608, 340),
                            LabiRegion.At(LabiBone.Ear1, 570, 250, 0, 1).Within(60, 608, 265, 0, -1, 612, 0, -1, 0),
                            LabiRegion.At(LabiBone.Ear2, 648, 250, 0, 1).Within(60, 610, 265, 0, -1, 606, 0, 1, 0),
                        },
                    },
                    new LabiShape
                    {
                        X = 831, Y = 87, W = 376, H = 679, Foot = new RigPoint(1000, 735), Tall = 623,
                        AtlasX = 414, AtlasY = 499, LeftX = 492, LeftY = 499, AtlasW = 75, AtlasH = 135,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 990, 397.5f, 75, 90, 990, 330),
                            LabiRegion.At(LabiBone.Ear1, 950, 260, 0, 1).Within(50, 0, 262, 0, -1, 1002, 0, -1, 0),
                            LabiRegion.At(LabiBone.Ear2, 1034, 260, 0, 1).Within(50, 1984, 262, 0, -1, 982, 0, 1, 0),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "moth", GameHeight = 56f, Gait = new LabiGait { Move = LabiMove.Fly, Rate = 4.2f, Height = 0.24f, Squash = 0.05f, Ear = 9f, Fold = 0.6f, IdleFlap = 0.6f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 170, Y = 62, W = 680, H = 686, Foot = new RigPoint(600, 735), Tall = 660,
                        AtlasX = 812, AtlasY = 773, LeftX = 0, LeftY = 896, AtlasW = 115, AtlasH = 116,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Wing1, 530, 360, 0, 1).Within(50, 540, 340, -0.94f, -0.33f),
                            LabiRegion.At(LabiBone.Head, 690, 369, 110, 90, 690, 270),
                            LabiRegion.At(LabiBone.Ear1, 660, 205, 42, 15, 640, 190, 530, 80),
                            LabiRegion.At(LabiBone.Ear2, 708, 200, 26, 12, 710, 180, 715, 80),
                        },
                    },
                    new LabiShape
                    {
                        X = 429, Y = 284, W = 370, H = 437, Foot = new RigPoint(621, 710), Tall = 418,
                        AtlasX = 356, AtlasY = 773, LeftX = 458, LeftY = 773, AtlasW = 99, AtlasH = 117,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Wing1, 565, 480, 0, 1).Within(35, 558, 470, -0.91f, -0.41f),
                            LabiRegion.At(LabiBone.Wing2, 675, 480, 0, 1).Within(35, 682, 470, 0.91f, -0.41f),
                            LabiRegion.At(LabiBone.Head, 621, 490, 50, 35, 621, 445),
                            LabiRegion.At(LabiBone.Ear1, 598, 405, 18, 8, 595, 395, 535, 325),
                            LabiRegion.At(LabiBone.Ear2, 642, 405, 18, 8, 645, 395, 705, 325),
                        },
                    },
                    new LabiShape
                    {
                        X = 809, Y = 308, W = 396, H = 422, Foot = new RigPoint(1000, 720), Tall = 402,
                        AtlasX = 130, AtlasY = 773, LeftX = 243, LeftY = 773, AtlasW = 110, AtlasH = 118,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Wing1, 990, 500, 0, 1).Within(60, 1000, 0, -1, 0, 0, 625, 0, -1),
                            LabiRegion.At(LabiBone.Wing2, 1016, 500, 0, 1).Within(60, 1006, 0, 1, 0, 2006, 625, 0, -1),
                            LabiRegion.At(LabiBone.Head, 995, 471, 40, 30, 995, 435),
                            LabiRegion.At(LabiBone.Ear1, 970, 405, 16, 8, 968, 395, 905, 330),
                            LabiRegion.At(LabiBone.Ear2, 1020, 405, 16, 8, 1022, 395, 1085, 330),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "butterfly", GameHeight = 56f, Gait = new LabiGait { Move = LabiMove.Fly, Rate = 2.8f, Height = 0.32f, Squash = 0.05f, Ear = 10f, Fold = 0.32f, IdleFlap = 0.6f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 168, Y = 77, W = 708, H = 671, Foot = new RigPoint(600, 735), Tall = 645,
                        AtlasX = 560, AtlasY = 773, LeftX = 686, LeftY = 773, AtlasW = 123, AtlasH = 117,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Low1, 510, 560, 0, 1).Within(30, 490, 0, -1, 0, 400, 440, -0.44f, 0.9f),
                            LabiRegion.At(LabiBone.Wing1, 540, 520, 0, 1).Within(35, 550, 0, -1, 0, 400, 484, 0.44f, -0.9f),
                            LabiRegion.At(LabiBone.Low2, 730, 560, 0, 1).Within(25, 728, 0, 1, 0, 0, 440, 0, 1),
                            LabiRegion.At(LabiBone.Wing2, 715, 470, 0, 1).Within(25, 742, 0, 1, 0, 0, 470, 0, -1),
                            LabiRegion.At(LabiBone.Head, 640, 459.5f, 105, 25, 640, 365),
                            LabiRegion.At(LabiBone.Ear1, 592, 275, 40, 12, 585, 250, 545, 140),
                            LabiRegion.At(LabiBone.Ear2, 645, 265, 15, 5, 655, 240, 675, 130),
                        },
                    },
                    new LabiShape
                    {
                        X = 406, Y = 352, W = 391, H = 365, Foot = new RigPoint(606, 700), Tall = 340,
                        AtlasX = 788, AtlasY = 643, LeftX = 0, LeftY = 773, AtlasW = 127, AtlasH = 120,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Low1, 555, 590, 0, 1).Within(25, 556, 0, -1, 0, 0, 540, 0, 1),
                            LabiRegion.At(LabiBone.Low2, 661, 590, 0, 1).Within(25, 660, 0, 1, 0, 1216, 540, 0, 1),
                            LabiRegion.At(LabiBone.Wing1, 560, 565, 0, 1).Within(25, 556, 0, -1, 0, 0, 572, 0, -1),
                            LabiRegion.At(LabiBone.Wing2, 656, 565, 0, 1).Within(25, 660, 0, 1, 0, 1216, 572, 0, -1),
                            LabiRegion.At(LabiBone.Head, 606, 565.8f, 62, 12, 606, 510),
                            LabiRegion.At(LabiBone.Ear1, 582, 452, 22, 6, 580, 440, 572, 380),
                            LabiRegion.At(LabiBone.Ear2, 634, 452, 22, 6, 636, 440, 644, 380),
                        },
                    },
                    new LabiShape
                    {
                        X = 791, Y = 352, W = 411, H = 366, Foot = new RigPoint(996, 700), Tall = 340,
                        AtlasX = 512, AtlasY = 643, LeftX = 650, LeftY = 643, AtlasW = 135, AtlasH = 121,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Low1, 992, 585, 0, 1).Within(40, 998, 0, -1, 0, 0, 525, 0, 1),
                            LabiRegion.At(LabiBone.Low2, 1000, 585, 0, 1).Within(40, 994, 0, 1, 0, 1992, 525, 0, 1),
                            LabiRegion.At(LabiBone.Wing1, 992, 565, 0, 1).Within(40, 998, 0, -1, 0, 0, 572, 0, -1),
                            LabiRegion.At(LabiBone.Wing2, 1000, 565, 0, 1).Within(40, 994, 0, 1, 0, 1992, 572, 0, -1),
                            LabiRegion.At(LabiBone.Ear1, 960, 450, 20, 6, 960, 440, 952, 380),
                            LabiRegion.At(LabiBone.Ear2, 1018, 450, 20, 6, 1018, 440, 1026, 380),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "boar", GameHeight = 78f, Gait = new LabiGait { Move = LabiMove.Trot, Rate = 1.7f, Height = 0.06f, Tilt = 6f, Squash = 0.1f, Ear = 9f, Tail = 14f, Head = 7f, Stride = 0.3f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 19, Y = 19, W = 389, H = 370, Foot = new RigPoint(215, 376), Tall = 350,
                        AtlasX = 0, AtlasY = 183, LeftX = 176, LeftY = 183, AtlasW = 173, AtlasH = 165,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 255, 215, 95, 90, 320, 170),
                            LabiRegion.At(LabiBone.Ear1, 228, 128, 26, 12, 218, 100),
                            LabiRegion.Tail(14, 14, 8, 62, 205, 52, 205, 42, 203, 30, 200),
                        },
                        Legs = new[]
                        {
                            new LabiLeg { Bone = LabiBone.LegD, Near = false, Hip = new RigPoint(172, 312), Knee = new RigPoint(172, 336), Ankle = new RigPoint(178, 356), X = 131.43f, Y = 299.30f, W = 71.95f, H = 67.27f, AtlasX = 60, AtlasY = 1225, LeftX = 95, LeftY = 1225, AtlasW = 32, AtlasH = 30 },
                            new LabiLeg { Bone = LabiBone.LegB, Near = false, Hip = new RigPoint(288, 300), Knee = new RigPoint(288, 330), Ankle = new RigPoint(296, 358), X = 257.35f, Y = 294.82f, W = 60.71f, H = 78.48f, AtlasX = 0, AtlasY = 1225, LeftX = 30, LeftY = 1225, AtlasW = 27, AtlasH = 35 },
                            new LabiLeg { Bone = LabiBone.LegC, Near = true, Hip = new RigPoint(108, 304), Knee = new RigPoint(102, 336), Ankle = new RigPoint(124, 368), X = 70.72f, Y = 297.06f, W = 85.45f, H = 85.21f, AtlasX = 926, AtlasY = 1123, LeftX = 967, LeftY = 1123, AtlasW = 38, AtlasH = 38 },
                            new LabiLeg { Bone = LabiBone.LegA, Near = true, Hip = new RigPoint(242, 304), Knee = new RigPoint(242, 338), Ankle = new RigPoint(258, 374), X = 205.63f, Y = 297.06f, W = 85.45f, H = 91.94f, AtlasX = 844, AtlasY = 1123, LeftX = 885, LeftY = 1123, AtlasW = 38, AtlasH = 41 },
                        },
                    },
                    new LabiShape
                    {
                        X = 20, Y = 19, W = 239, H = 370, Foot = new RigPoint(135, 376), Tall = 350,
                        AtlasX = 352, AtlasY = 183, LeftX = 462, LeftY = 183, AtlasW = 107, AtlasH = 165,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 138, 225, 90, 70, 138, 150),
                            LabiRegion.At(LabiBone.Ear1, 82, 100, 26, 12, 60, 85),
                            LabiRegion.At(LabiBone.Ear2, 195, 100, 26, 12, 216, 85),
                            LabiRegion.At(LabiBone.LegA, 98, 295, 26, 10, 100, 330, 95, 372).Within(45, 98, 295, 0, 1),
                            LabiRegion.At(LabiBone.LegB, 180, 295, 26, 10, 180, 330, 180, 372).Within(45, 180, 295, 0, 1),
                        },
                    },
                    new LabiShape
                    {
                        X = 20, Y = 20, W = 238, H = 369, Foot = new RigPoint(140, 375), Tall = 350,
                        AtlasX = 572, AtlasY = 183, LeftX = 681, LeftY = 183, AtlasW = 106, AtlasH = 164,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 140, 180, 80, 80, 140, 100),
                            LabiRegion.At(LabiBone.Ear1, 80, 95, 26, 12, 60, 90),
                            LabiRegion.At(LabiBone.Ear2, 190, 95, 26, 12, 206, 90),
                            LabiRegion.Tail(14, 16, 10, 145, 255, 150, 275, 160, 295, 163, 310),
                            LabiRegion.At(LabiBone.LegA, 95, 310, 26, 10, 90, 340, 95, 370).Within(35, 95, 310, 0, 1),
                            LabiRegion.At(LabiBone.LegB, 182, 310, 26, 10, 180, 340, 180, 374).Within(35, 182, 310, 0, 1),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "songbird", GameHeight = 50f, Gait = new LabiGait { Move = LabiMove.Hop, Rate = 3.1f, Height = 0.17f, Tilt = 7f, Squash = 0.11f, Ear = 12f, Tail = 10f, Stride = 0.5f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 61, Y = 80, W = 541, H = 604, Foot = new RigPoint(440, 665), Tall = 575,
                        AtlasX = 0, AtlasY = 1015, LeftX = 97, LeftY = 1015, AtlasW = 94, AtlasH = 105,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 460, 343.5f, 115, 110, 460, 240),
                            LabiRegion.At(LabiBone.Ear1, 405, 150, 40, 16, 400, 100),
                            LabiRegion.Tail(55, 90, 26, 265, 525, 205, 570, 150, 610, 100, 645),
                        },
                    },
                    new LabiShape
                    {
                        X = 220, Y = 105, W = 335, H = 565, Foot = new RigPoint(398, 658), Tall = 545,
                        AtlasX = 326, AtlasY = 1015, LeftX = 390, LeftY = 1015, AtlasW = 61, AtlasH = 104,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 395, 345, 100, 80, 395, 255),
                            LabiRegion.At(LabiBone.Ear1, 392, 150, 30, 12, 392, 115),
                            LabiRegion.At(LabiBone.Wing1, 270, 340, 22, 16, 262, 360, 240, 500),
                            LabiRegion.At(LabiBone.Wing2, 520, 340, 22, 16, 528, 360, 550, 500),
                        },
                    },
                    new LabiShape
                    {
                        X = 200, Y = 80, W = 366, H = 607, Foot = new RigPoint(390, 668), Tall = 580,
                        AtlasX = 194, AtlasY = 1015, LeftX = 260, LeftY = 1015, AtlasW = 63, AtlasH = 105,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 378, 325, 100, 90, 378, 235),
                            LabiRegion.At(LabiBone.Ear1, 380, 150, 30, 12, 380, 95),
                            LabiRegion.At(LabiBone.Wing1, 265, 330, 24, 16, 250, 360, 228, 500),
                            LabiRegion.At(LabiBone.Wing2, 499, 330, 24, 16, 514, 360, 536, 500),
                            LabiRegion.Tail(45, 60, 14, 385, 545, 386, 585, 388, 625, 390, 665),
                        },
                    },
                },
            },
            new LabiRigEntry
            {
                Species = "bison", GameHeight = 86f, Gait = new LabiGait { Move = LabiMove.Trot, Rate = 1.6f, Height = 0.05f, Tilt = 5f, Squash = 0.08f, Ear = 6f, Tail = 14f, Head = 6f, Stride = 0.3f },
                Shapes = new[]
                {
                    new LabiShape
                    {
                        X = 26, Y = 47, W = 686, H = 496, Foot = new RigPoint(330, 530), Tall = 475,
                        AtlasX = 0, AtlasY = 0, LeftX = 251, LeftY = 0, AtlasW = 248, AtlasH = 180,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 520, 255, 105, 90, 610, 215),
                            LabiRegion.Tail(18, 22, 10, 160, 220, 132, 252, 118, 300, 104, 370),
                        },
                        Legs = new[]
                        {
                            new LabiLeg { Bone = LabiBone.LegC, Near = true, Hip = new RigPoint(185, 392), Knee = new RigPoint(165, 452), Ankle = new RigPoint(168, 508), X = 133.88f, Y = 380.42f, W = 91.28f, H = 159.82f, AtlasX = 370, AtlasY = 1123, LeftX = 449, LeftY = 1123, AtlasW = 33, AtlasH = 58 },
                            new LabiLeg { Bone = LabiBone.LegD, Near = false, Hip = new RigPoint(252, 392), Knee = new RigPoint(246, 452), Ankle = new RigPoint(286, 506), X = 205.80f, Y = 369.40f, W = 110.65f, H = 159.82f, AtlasX = 406, AtlasY = 1123, LeftX = 485, LeftY = 1123, AtlasW = 40, AtlasH = 58 },
                            new LabiLeg { Bone = LabiBone.LegB, Near = false, Hip = new RigPoint(482, 430), Knee = new RigPoint(486, 472), Ankle = new RigPoint(496, 515), X = 468.58f, Y = 468.60f, W = 47.02f, H = 68.89f, AtlasX = 130, AtlasY = 1225, LeftX = 150, LeftY = 1225, AtlasW = 17, AtlasH = 25 },
                            new LabiLeg { Bone = LabiBone.LegA, Near = true, Hip = new RigPoint(456, 420), Knee = new RigPoint(462, 472), Ankle = new RigPoint(476, 516), X = 407.73f, Y = 407.98f, W = 105.11f, H = 135.02f, AtlasX = 646, AtlasY = 1123, LeftX = 687, LeftY = 1123, AtlasW = 38, AtlasH = 49 },
                        },
                    },
                    new LabiShape
                    {
                        X = 195, Y = 14, W = 381, H = 722, Foot = new RigPoint(390, 722), Tall = 690,
                        AtlasX = 502, AtlasY = 0, LeftX = 600, LeftY = 0, AtlasW = 95, AtlasH = 180,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 388, 420, 135, 110, 388, 300),
                            LabiRegion.At(LabiBone.Ear1, 245, 225, 30, 12, 220, 225),
                            LabiRegion.At(LabiBone.Ear2, 530, 225, 30, 12, 555, 225),
                            LabiRegion.At(LabiBone.LegA, 290, 560, 32, 10, 290, 620, 285, 712).Within(50, 290, 560, 0, 1),
                            LabiRegion.At(LabiBone.LegB, 490, 560, 32, 10, 490, 620, 495, 712).Within(50, 490, 560, 0, 1),
                        },
                    },
                    new LabiShape
                    {
                        X = 219, Y = 30, W = 338, H = 712, Foot = new RigPoint(385, 720), Tall = 680,
                        AtlasX = 698, AtlasY = 0, LeftX = 786, LeftY = 0, AtlasW = 85, AtlasH = 180,
                        Regions = new[]
                        {
                            LabiRegion.At(LabiBone.Head, 370, 200, 110, 80, 370, 110),
                            LabiRegion.Tail(22, 26, 14, 385, 220, 385, 330, 388, 450, 390, 600),
                            LabiRegion.At(LabiBone.LegA, 300, 520, 32, 10, 300, 600, 345, 712).Within(45, 300, 520, 0, 1),
                            LabiRegion.At(LabiBone.LegB, 440, 520, 32, 10, 445, 600, 430, 712).Within(45, 440, 520, 0, 1),
                        },
                    },
                },
            },
        };

        public static LabiRigEntry Find(string species)
        {
            foreach (var e in Entries) if (e.Species == species) return e;
            return null;
        }
    }
}
