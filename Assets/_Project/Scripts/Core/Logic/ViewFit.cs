// 역할: 세계 그림판(960×540)을 실제 창에 얼마나 키워 놓을지 정한다. 엔진 없는 규칙 코드라 자동 검사에서 테스트한다.
// 붙이는 곳: 없음 (LowResView가 매 화면 그릴 때 부른다).
namespace BrambleSong.Logic
{
    public static class ViewFit
    {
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
