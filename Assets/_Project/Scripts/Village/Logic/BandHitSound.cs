// 역할: 공연에서 플레이어가 맞힌 음을 언제, 얼마나 길게 울릴지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert.PlayHits가 부른다. EditMode 테스트 BandConcertSoundTests.
// 왜: 누른 순간에 울리면 판정 폭(±0.13초)만큼 음이 앞뒤로 흔들려 곡이 엇박처럼 들렸다(테스트 소감).
//     일찍 누르면 그 음의 박 자리까지 기다렸다 울리고, 늦게 누르면 바로 울리되 늦은 만큼 짧게 해 다음 음과 겹치지 않게 한다.
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static class BandHitSound
    {
        /// <summary>늦게 친 음이라도 이만큼(초)은 울린다(아주 짧으면 소리가 안 들린다).</summary>
        public const double MinLength = 0.05;

        /// <summary>완성곡에서 맞힘 "탁" 소리 크기(0~1). 절반으로 두면 노래에 묻혀 안 들린다.</summary>
        public const float TapVolume = 1f;

        /// <summary>울릴 시각(소리 시계). noteAt = 그 음의 박 자리, now = 지금.</summary>
        public static double When(double noteAt, double now)
        {
            return noteAt > now ? noteAt : now;
        }

        /// <summary>울릴 길이(초). 늦게 친 만큼 줄인다.</summary>
        public static double Length(double lengthSeconds, double noteAt, double now)
        {
            double late = now > noteAt ? now - noteAt : 0;
            double len = lengthSeconds - late;
            return len > MinLength ? len : MinLength;
        }

        /// <summary>
        /// 완성곡에서 노트를 맞혔을 때 낼 "탁" 소리 키. 옵션에서 껐으면 null(소리 없음).
        /// 곡의 음은 갈래가 이미 내므로 꺼도 노래에서 빠지는 음은 없다. 조합식 곡의 맞힌 음은 가락 자체라 이 옵션으로 끄지 않는다.
        /// </summary>
        public static string TapKey(BandJudge judge, bool enabled)
        {
            if (!enabled) return null;
            return judge == BandJudge.Perfect ? SoundKeys.BandHitPerfect : SoundKeys.BandHit;
        }
    }
}
