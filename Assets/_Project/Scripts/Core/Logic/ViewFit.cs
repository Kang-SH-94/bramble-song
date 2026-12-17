// 역할: 세계 그림판(960×540)을 실제 창에 얼마나 키워 놓을지 정한다. 엔진 없는 규칙 코드라 자동 검사에서 테스트한다.
// 붙이는 곳: 없음 (LowResView가 매 화면 그릴 때 부른다).
namespace BrambleSong.Logic
{
    public static class ViewFit
    {
        /// <summary>설계 화면(그림판) 크기. HUD·메뉴는 이 크기를 기준으로 배치한다.</summary>
        public const int DesignWidth = 960, DesignHeight = 540;

        /// <summary>
        /// 화면 글·칸 배율(소수 가능): 세계 그림판과 같은 배율이라 어느 해상도에서도 HUD·메뉴가 세계 그림과 같은 비율로 보인다.
        /// 왜: 예전엔 높이/540의 정수배라 1440p(2.67배 세계)에서 글·칸만 2배로 작아지고, 720p에선 1배로 더 작아졌다(사용자 "해상도마다 비율을 맞춰야 해").
        /// 4:3처럼 좁은 화면은 가로에 맞춘다(칸이 화면 밖으로 안 나가게).
        /// </summary>
        public static float UiScale(int screenW, int screenH)
        {
            if (screenW <= 0 || screenH <= 0) return 1f;
            float fit = System.Math.Min((float)screenW / DesignWidth, (float)screenH / DesignHeight);
            return fit < 0.5f ? 0.5f : fit;
        }

        /// <summary>
        /// 글자 배율(정수): 칸 배율 이하의 가장 큰 정수. 픽셀 글꼴은 12px의 정수배에서만 또렷하다(소수배면 획 굵기가 들쭉날쭉 깨진다).
        /// 칸 배율보다 크게 잡지 않아 글이 칸을 넘지 않는다(1440p: 칸 2.67배, 글 2배).
        /// </summary>
        public static int FontScale(int screenW, int screenH)
        {
            int k = (int)System.Math.Floor(UiScale(screenW, screenH) + 0.001f);
            return k < 1 ? 1 : k;
        }

        /// <summary>화면 픽셀 칸을 정수 픽셀에 맞춘다(소수 배율에서 테·선이 번지지 않게). 끝점을 반올림해 이웃 칸과 틈이 안 생긴다.</summary>
        public static void Snap(ref float x, ref float y, ref float w, ref float h)
        {
            float x0 = (float)System.Math.Round(x), y0 = (float)System.Math.Round(y);
            float x1 = (float)System.Math.Round(x + w), y1 = (float)System.Math.Round(y + h);
            x = x0; y = y0; w = x1 - x0; h = y1 - y0;
        }

        /// <summary>
        /// 창 크기(screenW×screenH)에 그림판(viewW×viewH)을 비율을 지켜 최대한 크게 놓는 배율.
        /// smooth: 정수배로 딱 맞으면 false(점 필터, 가장 선명), 아니면 true(부드럽게 늘린다).
        /// 왜: 정수배로만 키우면 1440p 같은 창에서 테두리가 크게 남는다. 두 배 해상도 그림은 픽셀 느낌보다 화면을 채우는 게 낫다(사용자 결정).
        /// </summary>
        public static float Scale(int screenW, int screenH, int viewW, int viewH, out bool smooth)
        {
            if (screenW <= 0 || screenH <= 0 || viewW <= 0 || viewH <= 0) { smooth = false; return 1f; }
            float fit = System.Math.Min((float)screenW / viewW, (float)screenH / viewH);
            // 정수배와 아주 가까우면(반올림 오차) 정수배로 본다.
            float whole = (float)System.Math.Round(fit);
            if (whole >= 1f && System.Math.Abs(fit - whole) < 0.001f)
            {
                smooth = false;
                return whole;
            }
            smooth = true;
            return fit;
        }
    
        /// <summary>
        /// 칸(boxW×boxH, 화면 픽셀)에 그림(texW×texH 텍스처 칸, 해상도 배율 art)을 설계 픽셀 기준 정수배로 가장 크게 넣는
        /// 텍스처 1칸당 화면 픽셀. 1배 그림(16칸, art 1)과 두 배 그림(32칸, art 2)이 같은 크기가 된다. extraH는 위 여유(설계 픽셀).
        /// </summary>
        public static float ArtFit(float texW, float texH, float art, float boxW, float boxH, float extraH = 0f, float maxDesignScale = float.MaxValue)
        {
            if (art <= 0f) art = 1f;
            float kd = (float)System.Math.Floor(System.Math.Min(boxW / (texW / art), boxH / (texH / art + extraH)));
            if (kd < 1f) kd = 1f;
            if (kd > maxDesignScale) kd = maxDesignScale;
            return kd / art;
        }
    }
}
