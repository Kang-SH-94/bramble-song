// 역할: 노래마다 노트를 칠 때 낼 소리(타격음)와 크기를 정한다. 표가 없는 곡은 원래 "탁" 소리를 낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 노트를 맞혔을 때와 긴 노트를 굴릴 때 묻는다. 테스트 BandHitVoiceTests.
// 왜: 모든 노래에 같은 음이 있는 "탁"을 쓰면 노래와 부딪혀 이상하게 들렸다. 노래마다 그 노래에 어울리는 소리를 쓴다.
//     새벽 질주는 그 순간 노래의 북(큰북·작은북)과 같은 북을 치고, 노래가 여린 곳에서는 타격음도 여리게 낸다.
using System;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class BandHitVoice
    {
        /// <summary>기능 스위치. 끄면 모든 곡이 원래 "탁" 소리로 돌아간다.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 스위치
        public static readonly bool Enabled = true;

        /// <summary>"좋아요"로 맞혔을 때 북 크기 배율. 완벽보다 살짝 여리게.</summary>
        public const float GoodVolume = 0.85f;

        // 표 글자의 뜻: 소문자 = 큰북, 대문자 = 작은북. a~e = 그 자리 노래 크기에 맞춘 여림~셈.
        private const float SoftestVolume = 0.5f;
        private const float VolumeStep = 0.2125f; // e = 1.35배
        private const int CellsPerBar = 16;
        private const int CellsPerStep = 2; // 악보 한 칸은 8분음표, 표 한 글자는 16분음표

        /// <summary>
        /// 곡 song의 step 자리 노트를 맞혔을 때 낼 소리 키와 크기(옵션 크기를 곱하기 전, 1 = 보통).
        /// </summary>
        public static string KeyAt(BandSongId song, double step, BandJudge judge, out float volume)
        {
            string[] table = Enabled ? TableOf(song) : null;
            if (table == null)
            {
                volume = BandHitSound.TapVolume;
                return BandHitSound.TapKey(judge, true);
            }
            int cell = Math.Max(0, (int)Math.Round(step * CellsPerStep));
            int bar = Math.Min(cell / CellsPerBar, table.Length - 1);
            char c = table[bar][cell % CellsPerBar];
            bool snare = c <= 'E';
            volume = SoftestVolume + VolumeStep * (c - (snare ? 'A' : 'a'));
            if (judge == BandJudge.Good) volume *= GoodVolume;
            return snare ? SoundKeys.BandHitSnare : SoundKeys.BandHitKick;
        }

        private static string[] TableOf(BandSongId song)
        {
            return song == BandSongId.DawnRush && BandScoreBook.UseRecordedSongs ? DawnRush : null;
        }

        // "새벽 질주" 녹음에서 잰 표(한 줄에 네 마디, 마디마다 16글자). 이상한 소리가 나는 자리는 그 글자만 고치면 된다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly string[] DawnRush =
        {
            "AAAAAAAAAAAAAAAA", "AAAAAAABCCccCccc", "cccCccCccccccccc", "cccCccCccccccccc",
            "cccCccCCcccCcccc", "cccCccCcccCcccCC", "ccCCccCCccCCccCC", "ccCCccCCccccCCCC",
            "CCccccCCccccCCcc", "ccCCccCCCCccCCCC", "ccCCccCccccccccc", "cccccccccccccccc",
            "ccCccccccccccccb", "bcbbbccccccccccc", "ccccccccccccccbb", "bcbbbccccccccccc",
            "ccccccccccbbbcbb", "bbbcccCCcccccccC", "ccCCCCCCccccCCcc", "ccccCCCCccccCCCC",
            "ccCCccccccCCccCC", "ccCCccCCccCCccCC", "CCCcCcCCCccCCCcc", "CCCCCCCCCCCCCCCC",
            "ccCCccCCccCCccCC", "ccCCccCCccCCccCC", "ccCCccCCccCCccCC", "ccCCccCCccCCccCC",
            "ccCCccCCccCCccCC", "cdCCccCCccCCccCC", "ccCCcDCCcdCCcCCC", "ccCCcCCCcdCDcDCC",
            "ccCCccCCccCCccCC", "ccCCCcCCccCCccCC", "ccCCccCCccCCccCC", "ccCCccCDcccdCCcc",
            "ccCcCCccCCccCCCC", "ccCcCCccCCccCCCC", "ccCcCCccCCccCCcc", "ccccCCcccdcdCDdc",
            "cdCCccCCccCCccCC", "ccCCccCCccCCCCCC", "ccCCccCCccCcccCC", "ccCCccCCcdCcCdCc",
            "ccCcccCcccCcCcCc", "ccCCccCcccCcCCCC", "ccCCCCCCccCcCcCC", "ccCCCCCDddddCCcc",
            "dcCccCccCCBCCCcc", "dcCccCccCCccCCcc", "cdCCccCDddDDddCC", "ccCCcdCCcdCCccCD",
            "dDDDdDDDdDDDdDDD", "dDDDdDCCCBBBBCCC", "cCCCccCCccCCCcCC", "cdCCCCCCccCCCCCC",
            "ccCCccCCccCCccCC", "cdCCDdCCcdCCccCC", "ddCCCCCCddCCCCCD", "ddDDDDDDddDDDDDD",
            "ddDDDdDDddDDDdDD", "ddCDDdCDddDDdDDD", "ddCCCCCCccCCCDCC", "cdCCCCCCcdCDDDDD",
            "ddDCCCCCccCCDdDD", "cdCCCDCDddddDDdd", "ddDdDCccCCccCCCC", "ddDdDCccCCccCDCC",
            "DDCDddCDddDDCdCD", "DdDDDDDDDDDDddDD", "ccCCccCCccCCccCC", "ccCCccccccCCccCC",
            "ccCCccCCccCCccCC", "ccCCccCcccCCcccc", "ccCBbcBBccCCccCC", "ccCCccCCccCCccCC",
            "cdDDccCCccCCccCC", "ccCCcdCCccCCccCC", "dDDDdDDDdDDDdDDD", "dDDDdDDDdDDDdDDD",
            "ccCcccCcCCCCCCCC", "dDDDDDDDdDDDDDDD", "dDDDDdDDdDDDdDDD", "dDDDDDDDdDDDDDDD",
            "ddDDDDDDddDDDdDD", "ddDDdDDDddDDDDDD", "ddDDDDDDddDDDDDD", "dDDDDDDDdDDDDDDD",
            "ddDDDDDDddDDDDDD", "dDDDdDDDddDDDDDD", "ddDDDDDDddDDDDDD", "eeDDDDDDddDDDDDD",
            "ddDDDDDDeedeEDdd", "ddCCccCCccCCcccc", "cccccccCddDDddDD", "ddDdddcCccCCcccC",
            "cdcCcdCCcdCCccCC", "CBBBBBBBBBBBBBBB", "BBBAAAAAAAAAACCC", "ddDDDDDDdDDDDDDD",
            "dDDDDDDDdDDDDDDD", "dEDDEDDDdEDEEDDD", "dEDDEDDDdDDDEEDD", "eEDDEDDDdDDDEEDD",
            "dEDDEDDEeedeEEdd", "dcCCCCCCCCCCCCCC", "CCCCCCCCCCCCCCBB",
        };
    }
}
