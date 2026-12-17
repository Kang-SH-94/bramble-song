// 역할: 타이틀 "라비 하모니" 여는 연출의 시간표와 음표가 나는 길(엔진 없는 규칙 코드).
// 붙이는 곳: 없음. UI/TitleLogo.cs가 지난 시간을 넘겨 장면 상태를 받아 그린다. EditMode 테스트 TitleIntroRulesTests.
// 연출 순서(사용자 승인 시안 3판 + 부제 "룰라비스트의 화음"):
//   ① 목동의 피리 소리가 오선 리본으로 흐름 → ② 리본 위에 부제가 노랫말처럼 얹힘 → ③ 부제 속 '라비'가 금빛으로 물듦
//   → ④ 음표가 둥글게 날아올라 로고 자리에 '라비'를 놓음 → ⑤ 라비들이 차례로 소리 내고, 그 음표가 닿은 자리에 '하모니'가 피어남(합주)
//   → ⑥ 메뉴가 나타남. 아무 키나 누르면 바로 끝 장면으로 넘어간다.
// 왜 규칙으로 뺐나: 끝 장면에서 모든 조각이 다 보이는지(마지막 음표가 늦게 닿아 글자가 덜 피는 실수), 메뉴가 연출 뒤에만 나오는지를 테스트로 지킨다.

namespace BrambleSong.Logic
{
    /// <summary>어느 순간의 연출 진행(각 0~1). Curl은 날고 있지 않으면 -1.</summary>
    public struct TitleIntroState
    {
        public float Ribbon, Subtitle, Glow, Curl, Front, Ensemble, Menu;
    }

    public static class TitleIntroRules
    {
        // 단계가 끝나는 시각(초). 시안 움직임(한 장 0.08초)과 같은 길이.
        public const float RibbonEnd = 0.8f, SubtitleEnd = 1.6f, GlowEnd = 2.08f, CurlEnd = 3.04f, EnsembleEnd = 4.8f, MenuEnd = 5.1f;
        /// <summary>연출 전체 길이(초). 이 뒤로는 끝 장면 그대로.</summary>
        public const float Total = MenuEnd;
        /// <summary>날아가는 음표 길의 마지막 몇 할에서 로고 '라비'가 내려앉는다.</summary>
        public const float FrontLandFrom = 0.72f;

        // 합주: 하모니 조각마다 라비 한 마리가 차례로(Launch 간격) 음표를 띄우고, Fly 동안 날아, 닿은 뒤 Bloom 동안 글자가 피어난다.
        public const float Launch = 0.16f, Fly = 0.52f, Bloom = 0.22f;
        /// <summary>합주에 쓰는 조각 수의 최대(한·영·일 3, 중 2). 마지막 조각이 합주 끝에 꼭 다 피도록 이 값으로 길이를 잡는다.</summary>
        public const int MaxVoices = 3;
        private const float EnsembleSpan = (MaxVoices - 1) * Launch + Fly + Bloom;

        public static TitleIntroState At(float t)
        {
            var s = new TitleIntroState();
            s.Ribbon = Phase(t, 0f, RibbonEnd);
            s.Subtitle = Phase(t, RibbonEnd, SubtitleEnd);
            s.Glow = Phase(t, SubtitleEnd, GlowEnd);
            float curl = Phase(t, GlowEnd, CurlEnd);
            s.Curl = curl > 0f && curl < 1f ? curl : -1f;
            s.Front = Clamp01((curl - FrontLandFrom) / (1f - FrontLandFrom));
            s.Ensemble = Phase(t, CurlEnd, EnsembleEnd);
            s.Menu = Phase(t, EnsembleEnd, MenuEnd);
            return s;
        }

        /// <summary>연출이 끝났는가(메뉴를 고를 수 있는가).</summary>
        public static bool Done(float t) { return t >= Total; }

        /// <summary>합주 진행 e(0~1)에서 index번째 음표가 나는 정도. 0~1 밖이면 아직 안 떠났거나 이미 닿았다.</summary>
        public static float NoteFlight(int index, float ensemble)
        {
            return (ensemble * EnsembleSpan - index * Launch) / Fly;
        }

        /// <summary>index번째 하모니 조각이 피어난 정도(0~1). 음표가 닿은 뒤부터 커진다.</summary>
        public static float BackBloom(int index, float ensemble)
        {
            if (ensemble >= 1f) return 1f;
            return Clamp01((ensemble * EnsembleSpan - index * Launch - Fly) / Bloom);
        }

        /// <summary>로고 '라비' 조각 index(전체 count개)가 내려앉은 정도(0~1). 앞 조각부터 차례로.</summary>
        public static float FrontPiece(int index, int count, float front)
        {
            return Clamp01(front * (count + 1) - index);
        }

        /// <summary>
        /// 부제 '라비'(sx,sy)에서 로고 '라비'(dx,dy)로 나는 길: 오른쪽 위로 솟았다가 둥글게 돌아 내려앉는 S자(직선이 아니게).
        /// </summary>
        public static void CurlPoint(float sx, float sy, float dx, float dy, float t, out float x, out float y)
        {
            Bezier(sx, sy, sx + 90f, sy - 120f, dx - 140f, dy + 110f, dx, dy, t, out x, out y);
        }

        /// <summary>라비 자리(sx,sy)에서 위로 솟았다가 하모니 글자 자리(dx,dy)로 둥글게 내려앉는 길.</summary>
        public static void EnsemblePoint(float sx, float sy, float dx, float dy, float t, out float x, out float y)
        {
            Bezier(sx, sy, sx + (dx - sx) * 0.1f, sy - 160f, dx, dy - 90f, dx, dy, t, out x, out y);
        }

        private static void Bezier(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, float t, out float x, out float y)
        {
            float u = 1f - t;
            float a = u * u * u, b = 3f * u * u * t, c = 3f * u * t * t, d = t * t * t;
            x = a * x0 + b * x1 + c * x2 + d * x3;
            y = a * y0 + b * y1 + c * y2 + d * y3;
        }

        private static float Phase(float t, float start, float end)
        {
            return Clamp01((t - start) / (end - start));
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : v > 1f ? 1f : v;
        }
    }
}
