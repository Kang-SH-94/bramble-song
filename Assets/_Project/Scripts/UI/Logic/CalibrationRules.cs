// 역할: "박자 맞춰 보기"에서 누른 시각과 박자 시각의 차이로 소리 지연 보정 값을 추천한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 CalibrationScreen이 박자를 울리고 누른 시각을 넘긴다.
// 부호: 늦게 누르면 +. 판정은 (누른 시각 - 보정 값)을 박자와 비교하므로, 늘 늦게 누르는 사람은 +값이 필요하다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class CalibrationRules
    {
        /// <summary>추천에 필요한 누름 수.</summary>
        public const int PressesNeeded = 8;

        /// <summary>
        /// 박자 맞춰 보기에서 받는 누름 수. 다른 리듬 게임(박에 맞춰 여러 번 누르고 가운데 값을 쓰는 방식)처럼 넉넉히 받는다.
        /// 앞 WarmUpTaps번은 손이 박에 익는 동안이라 뺀다.
        /// </summary>
        public const int TapsNeeded = 16;
        public const int WarmUpTaps = 2;
        /// <summary>흔들림(가운데 절대 편차)이 이보다 크면 값을 믿지 않고 다시 하자고 한다(음감·손이 흔들린 판).</summary>
        public const double MaxSpreadMs = 45;

        /// <summary>
        /// 다 누른 뒤 손을 이만큼(초) 멈춰야 확인 키를 "적용"으로 받는다. 박 간격(0.6초)보다 넉넉히 길게.
        /// 왜: 박을 누르는 키와 적용 키가 같아, 박을 따라 한 번만 더 눌러도 모르는 사이에 적용되고 창이 닫혔다.
        /// 그대로 다시 재면 안 받아들인 값이 쌓이는 것처럼 보였다(테스터 지적).
        /// </summary>
        public const double RestBeforeAnswerSeconds = 1.0;

        /// <summary>마지막 누름 뒤 손을 충분히 멈췄는지. 멈추기 전의 누름은 박을 따라 누른 것으로 보고 버린다.</summary>
        public static bool HandsRested(double now, double lastPressAt)
        {
            return now - lastPressAt >= RestBeforeAnswerSeconds;
        }

        /// <summary>앞 WarmUpTaps번을 뺀 누름들(ms). 결과는 새 목록.</summary>
        public static List<double> AfterWarmUp(IList<double> deltasMs)
        {
            var kept = new List<double>(deltasMs.Count);
            for (int i = WarmUpTaps; i < deltasMs.Count; i++) kept.Add(deltasMs[i]);
            return kept;
        }

        /// <summary>흔들림(ms): 크게 빗나간 누름을 뺀 뒤 가운데 값에서 얼마나 떨어져 있는지의 가운데 값. 누름이 없으면 0.</summary>
        public static double SpreadMs(IList<double> deltasMs)
        {
            var kept = new List<double>(deltasMs.Count);
            for (int i = 0; i < deltasMs.Count; i++)
                if (Math.Abs(deltasMs[i]) <= OutlierMs) kept.Add(deltasMs[i]);
            if (kept.Count == 0) return 0;
            double med = Median(kept);
            var dev = new List<double>(kept.Count);
            foreach (var x in kept) dev.Add(Math.Abs(x - med));
            return Median(dev);
        }

        private static double Median(List<double> v)
        {
            v.Sort();
            int n = v.Count;
            return n % 2 == 1 ? v[n / 2] : (v[n / 2 - 1] + v[n / 2]) / 2.0;
        }

        /// <summary>이보다 크게 빗나간 누름은 실수로 보고 뺀다(박자 간격의 절반 근처).</summary>
        public const double OutlierMs = 250;

        /// <summary>누른 시각을 가장 가까운 박자와 비교한 차이(ms). 박자는 firstBeat부터 interval마다 온다.</summary>
        public static double DeltaToNearestBeat(double pressSeconds, double firstBeatSeconds, double intervalSeconds)
        {
            double beats = Math.Round((pressSeconds - firstBeatSeconds) / intervalSeconds);
            if (beats < 0) beats = 0;
            return (pressSeconds - (firstBeatSeconds + beats * intervalSeconds)) * 1000.0;
        }

        /// <summary>
        /// 차이들의 가운데 값(중앙값)을 보정 단위(1ms)로 맞추고 허용 범위로 자른다.
        /// 평균 대신 중앙값을 쓰는 이유: 한두 번 크게 빗나가도 추천 값이 끌려가지 않는다.
        /// 쓸 만한 누름이 모자라면 null.
        /// </summary>
        public static int? Suggest(IList<double> deltasMs)
        {
            var kept = new List<double>(deltasMs.Count);
            for (int i = 0; i < deltasMs.Count; i++)
                if (Math.Abs(deltasMs[i]) <= OutlierMs) kept.Add(deltasMs[i]);
            if (kept.Count < PressesNeeded / 2) return null;
            kept.Sort();
            double median = kept.Count % 2 == 1
                ? kept[kept.Count / 2]
                : (kept[kept.Count / 2 - 1] + kept[kept.Count / 2]) / 2.0;
            int step = SettingsRules.AudioOffsetStep;
            int rounded = (int)Math.Round(median / step, MidpointRounding.AwayFromZero) * step;
            if (rounded < SettingsRules.AudioOffsetMin) rounded = SettingsRules.AudioOffsetMin;
            if (rounded > SettingsRules.AudioOffsetMax) rounded = SettingsRules.AudioOffsetMax;
            return rounded;
        }
    }
}
