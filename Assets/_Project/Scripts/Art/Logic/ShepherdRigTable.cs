// 역할: 목동 뼈대 그림 묶음(shepherd_rig_m·_f)의 부위 표. 줄 순서 = 그리는 순서(뒤 → 앞). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRigMesh가 읽는다. 이 파일은 그림 도구(art-authoring/shepherd-rig/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class ShepherdRigTable
    {
        /// <summary>묶음 가로 칸과, 원본 그림 1칸이 묶음에서 차지하는 칸.</summary>
        public const int Width = 512;
        public const float Scale = 0.25f;

        /// <summary>부위 하나: 방향(0 옆, 1 앞, 2 뒤), 이름, 원본 그림 속 자리(위에서부터), 묶음 속 자리(오른쪽 보기 빛 / 왼쪽 보기 빛, 위에서부터).</summary>
        public struct Part
        {
            public readonly int View, X, Y, W, H, U, V, LeftU, LeftV;
            public readonly string Name;
            public Part(int view, string name, int x, int y, int w, int h, int u, int v, int leftU, int leftV)
            { View = view; Name = name; X = x; Y = y; W = w; H = h; U = u; V = v; LeftU = leftU; LeftV = leftV; }
        }

        public const int MaleHeight = 384;
        public static readonly Part[] Male =
        {
            new Part(0, "armf", 268, 344, 104, 236, 356, 258, 384, 258),
            new Part(0, "lfl", 252, 516, 132, 240, 46, 258, 81, 258),
            new Part(0, "lnl", 252, 516, 132, 240, 116, 258, 151, 258),
            new Part(0, "body", 236, 272, 180, 316, 405, 89, 452, 89),
            new Part(0, "pack", 160, 312, 124, 228, 30, 322, 63, 322),
            new Part(0, "head", -12, -12, 584, 348, 0, 0, 148, 0),
            new Part(0, "lid", 348, 196, 64, 72, 140, 322, 158, 322),
            new Part(0, "arm", 268, 344, 104, 236, 412, 258, 440, 258),
            new Part(1, "pack", 316, 288, 80, 228, 96, 322, 118, 322),
            new Part(1, "al", 108, 324, 92, 248, 348, 177, 373, 177),
            new Part(1, "ar", 304, 324, 88, 248, 398, 177, 422, 177),
            new Part(1, "ll", 156, 516, 100, 240, 186, 258, 213, 258),
            new Part(1, "lr", 244, 516, 108, 240, 240, 258, 269, 258),
            new Part(1, "body", 136, 272, 228, 316, 0, 177, 59, 177),
            new Part(1, "head", -8, -12, 516, 344, 296, 0, 0, 89),
            new Part(1, "lid", 144, 196, 208, 72, 176, 322, 230, 322),
            new Part(2, "ll", 144, 516, 112, 236, 468, 258, 0, 322),
            new Part(2, "lr", 236, 516, 108, 240, 298, 258, 327, 258),
            new Part(2, "al", 120, 328, 80, 248, 446, 177, 468, 177),
            new Part(2, "ar", 300, 328, 84, 248, 0, 258, 23, 258),
            new Part(2, "body", 136, 272, 228, 316, 118, 177, 177, 177),
            new Part(2, "pack", 108, 280, 216, 264, 236, 177, 292, 177),
            new Part(2, "head", -12, -12, 540, 336, 131, 89, 268, 89),
        };
        public const int FemaleHeight = 460;
        public static readonly Part[] Female =
        {
            new Part(0, "armf", 176, 340, 100, 208, 380, 377, 407, 377),
            new Part(0, "lfl", 184, 524, 116, 232, 0, 377, 31, 377),
            new Part(0, "lnl", 184, 524, 116, 232, 62, 377, 93, 377),
            new Part(0, "body", 144, 272, 236, 332, 62, 291, 123, 291),
            new Part(0, "head", -12, -12, 500, 584, 0, 0, 127, 0),
            new Part(0, "lid", 272, 192, 84, 80, 110, 437, 133, 437),
            new Part(0, "arm", 176, 340, 100, 208, 434, 377, 461, 377),
            new Part(1, "al", 108, 328, 116, 220, 124, 377, 155, 377),
            new Part(1, "ar", 292, 328, 116, 220, 186, 377, 217, 377),
            new Part(1, "ll", 160, 516, 104, 240, 312, 291, 340, 291),
            new Part(1, "lr", 256, 516, 104, 240, 368, 291, 396, 291),
            new Part(1, "body", 132, 272, 248, 308, 184, 291, 248, 291),
            new Part(1, "head", -12, -12, 528, 560, 131, 148, 265, 148),
            new Part(1, "lid", 148, 188, 212, 88, 0, 437, 55, 437),
            new Part(2, "ll", 188, 516, 80, 240, 424, 291, 446, 291),
            new Part(2, "lr", 244, 516, 80, 240, 468, 291, 490, 291),
            new Part(2, "al", 116, 328, 124, 212, 248, 377, 281, 377),
            new Part(2, "ar", 272, 328, 124, 212, 314, 377, 347, 377),
            new Part(2, "body", 136, 272, 240, 336, 399, 148, 0, 291),
            new Part(2, "head", -12, -12, 516, 564, 254, 0, 0, 148),
        };
    }
}
