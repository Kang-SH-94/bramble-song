// 역할: 목동 뼈대 그림 묶음(shepherd_rig_m·_f)의 부위 표. 줄 순서 = 그리는 순서(뒤 → 앞). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRigMesh가 읽는다. 이 파일은 그림 도구(art-authoring/shepherd-rig/build.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class ShepherdRigTable
    {
        /// <summary>묶음 가로 칸과, 원본 그림 1칸이 묶음에서 차지하는 칸.</summary>
        public const int Width = 512;
        public const float Scale = 0.25f;

        /// <summary>부위 하나: 방향(0 옆, 1 앞, 2 뒤. 드는 악기 표에서는 악기 번호 HeldInstrument), 이름, 원본 그림 속 자리(위에서부터), 묶음 속 자리(오른쪽 보기 빛 / 왼쪽 보기 빛, 위에서부터).</summary>
        public struct Part
        {
            public readonly int View, X, Y, W, H, U, V, LeftU, LeftV;
            public readonly string Name;
            public Part(int view, string name, int x, int y, int w, int h, int u, int v, int leftU, int leftV)
            { View = view; Name = name; X = x; Y = y; W = w; H = h; U = u; V = v; LeftU = leftU; LeftV = leftV; }
        }

        public const int MaleHeight = 524;
        public static readonly Part[] Male =
        {
            new Part(0, "armf", 268, 344, 104, 236, 356, 342, 384, 342),
            new Part(0, "lfl", 252, 516, 132, 240, 46, 342, 81, 342),
            new Part(0, "lnl", 252, 516, 132, 240, 116, 342, 151, 342),
            new Part(0, "body", 236, 272, 180, 316, 137, 177, 184, 177),
            new Part(0, "pack", 160, 312, 124, 228, 30, 406, 63, 406),
            new Part(0, "head", -12, -12, 584, 348, 0, 0, 148, 0),
            new Part(0, "lid", 348, 196, 64, 72, 284, 467, 302, 467),
            new Part(0, "arm", 268, 344, 104, 236, 412, 342, 440, 342),
            new Part(1, "pack", 316, 288, 80, 228, 96, 406, 118, 406),
            new Part(1, "al", 108, 324, 92, 248, 348, 263, 373, 263),
            new Part(1, "ar", 304, 324, 88, 248, 398, 263, 422, 263),
            new Part(1, "ll", 156, 516, 100, 240, 186, 342, 213, 342),
            new Part(1, "lr", 244, 516, 108, 240, 240, 342, 269, 342),
            new Part(1, "body", 136, 272, 228, 316, 231, 177, 290, 177),
            new Part(1, "head", -8, -12, 516, 344, 0, 89, 131, 89),
            new Part(1, "lid", 144, 196, 208, 72, 320, 467, 374, 467),
            new Part(2, "ll", 144, 516, 112, 236, 468, 342, 0, 406),
            new Part(2, "lr", 236, 516, 108, 240, 298, 342, 327, 342),
            new Part(2, "al", 120, 328, 80, 248, 446, 263, 468, 263),
            new Part(2, "ar", 300, 328, 84, 248, 0, 342, 23, 342),
            new Part(2, "body", 136, 272, 228, 316, 349, 177, 408, 177),
            new Part(2, "pack", 108, 280, 216, 264, 236, 263, 292, 263),
            new Part(2, "head", -12, -12, 540, 336, 262, 89, 0, 177),
        };
        public static readonly Part[] MaleHeld =
        {
            new Part(1, "held", -36, -20, 72, 220, 492, 406, 0, 467),
            new Part(2, "held", -100, -180, 200, 280, 132, 263, 184, 263),
            new Part(3, "held", -128, -154, 256, 308, 0, 263, 66, 263),
            new Part(4, "held", -96, -240, 192, 348, 296, 0, 346, 0),
            new Part(5, "held", -172, -154, 344, 228, 140, 406, 228, 406),
            new Part(6, "held", -172, -154, 344, 228, 316, 406, 404, 406),
            new Part(5, "heldside", -76, -154, 152, 208, 20, 467, 60, 467),
            new Part(6, "heldside", -76, -154, 152, 208, 100, 467, 140, 467),
            new Part(7, "fore1", -48, -48, 96, 204, 180, 467, 206, 467),
            new Part(8, "fore2", -48, -48, 96, 204, 232, 467, 258, 467),
        };
        public const int FemaleHeight = 616;
        public static readonly Part[] Female =
        {
            new Part(0, "armf", 176, 340, 100, 208, 152, 508, 179, 508),
            new Part(0, "lfl", 184, 524, 116, 232, 304, 377, 335, 377),
            new Part(0, "lnl", 184, 524, 116, 232, 366, 377, 397, 377),
            new Part(0, "body", 144, 272, 236, 332, 124, 291, 185, 291),
            new Part(0, "head", -12, -12, 500, 584, 0, 0, 127, 0),
            new Part(0, "lid", 272, 192, 84, 80, 136, 565, 159, 565),
            new Part(0, "arm", 176, 340, 100, 208, 206, 508, 233, 508),
            new Part(1, "al", 108, 328, 116, 220, 352, 449, 383, 449),
            new Part(1, "ar", 292, 328, 116, 220, 414, 449, 445, 449),
            new Part(1, "ll", 160, 516, 104, 240, 104, 377, 132, 377),
            new Part(1, "lr", 256, 516, 104, 240, 160, 377, 188, 377),
            new Part(1, "body", 132, 272, 248, 308, 246, 291, 310, 291),
            new Part(1, "head", -12, -12, 528, 560, 131, 148, 265, 148),
            new Part(1, "lid", 148, 188, 212, 88, 26, 565, 81, 565),
            new Part(2, "ll", 188, 516, 80, 240, 216, 377, 238, 377),
            new Part(2, "lr", 244, 516, 80, 240, 260, 377, 282, 377),
            new Part(2, "al", 116, 328, 124, 212, 20, 508, 53, 508),
            new Part(2, "ar", 272, 328, 124, 212, 86, 508, 119, 508),
            new Part(2, "body", 136, 272, 240, 336, 0, 291, 62, 291),
            new Part(2, "head", -12, -12, 516, 564, 254, 0, 0, 148),
        };
        public static readonly Part[] FemaleHeld =
        {
            new Part(1, "held", -36, -20, 72, 220, 476, 449, 0, 508),
            new Part(2, "held", -100, -180, 200, 280, 0, 377, 52, 377),
            new Part(3, "held", -128, -154, 256, 308, 374, 291, 440, 291),
            new Part(4, "held", -96, -240, 192, 348, 399, 148, 449, 148),
            new Part(5, "held", -172, -154, 344, 228, 0, 449, 88, 449),
            new Part(6, "held", -172, -154, 344, 228, 176, 449, 264, 449),
            new Part(5, "heldside", -76, -154, 152, 208, 260, 508, 300, 508),
            new Part(6, "heldside", -76, -154, 152, 208, 340, 508, 380, 508),
            new Part(7, "fore1", -48, -48, 96, 204, 420, 508, 446, 508),
            new Part(8, "fore2", -48, -48, 96, 204, 472, 508, 0, 565),
        };
    }
}
