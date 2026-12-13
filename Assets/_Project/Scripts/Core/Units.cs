// 역할: 화면 단위 약속. 1 타일 = 16 픽셀 = 1 유닛, 화면 기준 해상도 480×270.
// 붙이는 곳: 없음 (정적 도구). 규칙 코드(Logic)의 거리 값은 웹 시험판 픽셀(가로 320) 기준이라 여기서 바꿔 쓴다.
namespace BrambleSong
{
    public static class Units
    {
        public const int PixelsPerUnit = 16;
        public const int ScreenWidth = 480;
        public const int ScreenHeight = 270;

        /// <summary>시험판 화면(가로 320픽셀)은 서식지 가로 30타일이었다.</summary>
        private const float ProtoPixelsPerTile = 320f / 30f;

        public static float FromProto(double protoPixels)
        {
            return (float)(protoPixels / ProtoPixelsPerTile);
        }

        public static double ToProto(float tiles)
        {
            return tiles * ProtoPixelsPerTile;
        }
    }
}
