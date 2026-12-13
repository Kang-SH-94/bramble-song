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
        /// 차이들의 가운데 값(중앙값)을 보정 단위(5ms)로 맞추고 허용 범위로 자른다.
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
