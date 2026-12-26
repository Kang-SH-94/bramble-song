// 역할: 소리 장치의 출력 지연(소리를 예약한 시각과 실제 귀에 들리는 시각의 차이)을 버퍼 설정으로 어림한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmSound.InputOffsetSeconds가 옵션의 소리 지연 보정에 더한다.
// 왜: 판정·화면은 소리 시계(dspTime)를 그대로 썼는데, 실제 소리는 버퍼만큼 늦게 나와(기본 1024×4 ≈ 85ms)
//     화면 몸짓·가이드음·내가 친 음이 서로 어긋나게 느껴졌다(시험 소감). 지연만큼 판정·화면 시계를 늦춰 귀에 맞춘다.
using System;

namespace BrambleSong.Logic
{
    public static class AudioLatencyRules
    {
        /// <summary>기능 스위치: 출력 지연을 자동으로 더한다. 끄면 옵션의 소리 지연 보정만 쓴다.</summary>
        public static readonly bool AutoEnabled = true;

        /// <summary>어림한 지연의 상한(초). 장치가 이상한 값을 주어도 판정이 크게 밀리지 않게.</summary>
        public const double MaxSeconds = 0.15;

        /// <summary>버퍼 길이(샘플) × 버퍼 수 ÷ 출력 샘플레이트. 값이 이상하면 0.</summary>
        public static double Estimate(int bufferLength, int numBuffers, int sampleRate)
        {
            if (bufferLength <= 0 || numBuffers <= 0 || sampleRate <= 0) return 0;
            double s = (double)bufferLength * numBuffers / sampleRate;
            return Math.Max(0, Math.Min(MaxSeconds, s));
        }

        /// <summary>소리 지연 보정 화면이 잰 전체 지연(밀리초)에서 자동 지연을 뺀 나머지 = 옵션에 저장할 값.</summary>
        public static int ResidualMs(int measuredMs, double autoSeconds)
        {
            int ms = measuredMs - (int)Math.Round(autoSeconds * 1000);
            return Math.Max(SettingsRules.AudioOffsetMin, Math.Min(SettingsRules.AudioOffsetMax, ms));
        }
    }
}
