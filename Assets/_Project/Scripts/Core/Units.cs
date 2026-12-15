// 역할: 화면 단위 약속. 1 타일 = 16 설계 픽셀 = 1 유닛, 화면 설계 기준 480×270.
// 세계는 두 배 해상도(960×540, 유닛당 32 화면 픽셀)로 그린다. 두 배로 그린 그림(res 2)은 32 PPU, 아직 1배 그림은 16 PPU라 세계 속 크기는 같다.
// 붙이는 곳: 없음 (정적 도구). 규칙 코드(Logic)의 거리 값은 웹 시험판 픽셀(가로 320) 기준이라 여기서 바꿔 쓴다.
namespace BrambleSong
{
    public static class Units
    {
        /// <summary>설계 픽셀 기준 유닛당 픽셀(1배 그림의 PPU). HUD·안내 배치 계산도 이 480×270 설계 기준을 쓴다.</summary>
        public const int PixelsPerUnit = 16;
        public const int ScreenWidth = 480;
        public const int ScreenHeight = 270;

        /// <summary>세계 그림판 배율. 2 = 960×540에 그린다(두 배 해상도 그림이 제 선명도로 보인다).</summary>
        public const int RenderScale = 2;
        /// <summary>세계 그림판의 유닛당 픽셀. 카메라·캐릭터를 이 격자에 맞춘다(둘이 같은 격자여야 떨리지 않는다).</summary>
        public const int RenderPixelsPerUnit = PixelsPerUnit * RenderScale;
        public const int RenderWidth = ScreenWidth * RenderScale;
        public const int RenderHeight = ScreenHeight * RenderScale;

        /// <summary>세계 좌표를 세계 그림판 픽셀 격자에 맞춘다.</summary>
        public static float SnapToRender(float world)
        {
            return UnityEngine.Mathf.Round(world * RenderPixelsPerUnit) / RenderPixelsPerUnit;
        }

        /// <summary>그림의 해상도 배율(두 배 그림이면 2). GUI에 정해진 배율로 그릴 때 이 값으로 나눠 크기를 맞춘다.</summary>
        public static float ArtScale(UnityEngine.Sprite sprite)
        {
            return sprite != null && sprite.pixelsPerUnit > 0 ? sprite.pixelsPerUnit / PixelsPerUnit : 1f;
        }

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
