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

        /// <summary>
        /// 세계 그림판 배율. 2 = 960×540, 4 = 1920×1080(새 화풍 두 배 촘촘 그림, NewArtRules.HiResEnabled).
        /// 12-23 사용자 결정: 라비·목동·맵 물건을 두 배 촘촘하게. 옛 그림(16·32 PPU)은 점 필터로 그대로 커져 지금 모습과 같다.
        /// </summary>
        public static int RenderScale { get { return BrambleSong.Logic.NewArtRules.HiResEnabled ? 4 : 2; } }
        /// <summary>세계 그림판의 유닛당 픽셀. 카메라·캐릭터를 이 격자에 맞춘다(둘이 같은 격자여야 떨리지 않는다).</summary>
        public static int RenderPixelsPerUnit { get { return PixelsPerUnit * RenderScale; } }
        public static int RenderWidth { get { return ScreenWidth * RenderScale; } }
        public static int RenderHeight { get { return ScreenHeight * RenderScale; } }

        /// <summary>
        /// 새 화풍 그림(묶음·구운 바닥·칸 칠하기)을 그린 격자: 1칸 32px. 그림판 배율과 따로 둔다(그림판을 키워도 옛 1배 새 그림은 크기가 그대로).
        /// 두 배 그림(이름 끝 _2x)은 HiResArtPixelsPerUnit.
        /// </summary>
        public const int ArtPixelsPerUnit = 32;
        public const int HiResArtPixelsPerUnit = 64;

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

        /// <summary>
        /// 칸(boxW×boxH, 화면 픽셀)에 그림을 정수배(설계 픽셀 기준)로 가장 크게 넣는 배율을 돌려준다: 텍스처 1칸당 화면 픽셀.
        /// 왜: 두 배 그림(res 2)을 텍스처 칸으로 정수배하면 1배 그림보다 작게 그려졌다. 설계 픽셀로 정수배하면 1배·2배 그림이 같은 크기다.
        /// extraH: 위에 남길 여유(설계 픽셀, 뛰기 등).
        /// </summary>
        public static float FitScale(UnityEngine.Sprite sprite, float boxW, float boxH, float extraH = 0f, float maxDesignScale = float.MaxValue)
        {
            var tr = sprite.textureRect;
            return BrambleSong.Logic.ViewFit.ArtFit(tr.width, tr.height, ArtScale(sprite), boxW, boxH, extraH, maxDesignScale);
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
