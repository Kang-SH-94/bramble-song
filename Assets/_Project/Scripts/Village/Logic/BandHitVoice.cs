// 역할: 노래마다 노트를 칠 때 낼 소리(타격음)·크기·높이와 긴 노트를 누르는 동안의 소리 방식을 정한다. 표가 없는 곡은 원래 "탁" 소리를 낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 노트를 맞혔을 때와 긴 노트를 굴릴 때 묻는다. 테스트 BandHitVoiceTests.
// 왜: 모든 노래에 같은 음이 있는 "탁"을 쓰면 노래와 부딪혀 이상하게 들렸다. 노래마다 그 노래에 어울리는 소리를 쓴다.
//     북이 있는 노래는 그 순간 노래의 북(큰북·작은북)과 같은 북을 치고, 가락 노래는 그 순간의 음을 전기 피아노·통기타·종으로 낸다.
//     노래가 여린 곳에서는 타격음도 여리게 낸다. 곡마다 잰 표는 BandHitTables에 있다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>노트 하나를 쳤을 때 낼 소리.</summary>
    public struct BandHit
    {
        public string Key;
        /// <summary>옵션 크기를 곱하기 전 크기(1 = 보통).</summary>
        public float Volume;
        /// <summary>음 높이 배율(1 = 그대로).</summary>
        public float Pitch;
        /// <summary>울리는 악기면 true: 긴 노트에서 다시 치지 않고 누르는 동안 울리며, 다음 노트까지 이어진다.</summary>
        public bool Rings;
    }

    /// <summary>긴 노트를 누르고 있는 동안 북을 어떻게 칠지.</summary>
    public enum BandHoldStyle { Slow = 0, Dense = 1, Once = 2 }

    /// <summary>한 곡의 타격음 표.</summary>
    public sealed class BandHitTable
    {
        public string Kick, Snare;
        public float KickLevel = 1f, SnareLevel = 1f, ToneLevel = 1f;
        public BandHitTone Tone;
        public BandHoldStyle Hold;
        /// <summary>표 글자 a·A의 크기와 한 글자마다 커지는 크기.</summary>
        public float Softest = 0.3f, Step = 0.15f;
        /// <summary>마디마다 16글자(16분음표). 소문자 = 큰북, 대문자 = 작은북, 뒤쪽 글자일수록 세다. 음이 있는 칸은 크기로만 쓴다.</summary>
        public string[] Levels;
        /// <summary>칸마다 낼 음(A = BandHitClips.LowestNote, 한 글자에 반음). '.'이면 북. 음을 쓰지 않는 곡은 null.</summary>
        public string[] Notes;
    }

    public static class BandHitVoice
    {
        /// <summary>기능 스위치. 끄면 모든 곡이 원래 "탁" 소리로 돌아간다.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 스위치
        public static readonly bool Enabled = true;

        /// <summary>"좋아요"로 맞혔을 때 크기 배율. 완벽보다 살짝 여리게.</summary>
        public const float GoodVolume = 0.85f;
        /// <summary>울리는 악기가 손을 뗀 뒤 사라지는 빠르기(초, 이 시간마다 약 1/3로).</summary>
        public const float RingFadeSeconds = 0.6f;
        /// <summary>긴 노트를 일찍 놓쳤을 때 사라지는 빠르기(초).</summary>
        public const float RingCutSeconds = 0.05f;
        private const double MinRingSeconds = 0.25;
        private const double MaxRingToNextSeconds = 2.0; // 노래가 오래 쉬는 곳에서 끝없이 울리지 않게

        private const int CellsPerBar = 16;
        private const int CellsPerStep = 2; // 악보 한 칸은 8분음표, 표 한 글자는 16분음표

        /// <summary>곡 song의 step 자리 노트를 맞혔을 때 낼 소리.</summary>
        public static BandHit At(BandSongId song, double step, BandJudge judge)
        {
            var hit = new BandHit { Pitch = 1f };
            var table = TableOf(song);
            if (table == null)
            {
                hit.Volume = BandHitSound.TapVolume;
                hit.Key = BandHitSound.TapKey(judge, true);
                return hit;
            }
            int cell = Math.Max(0, (int)Math.Round(step * CellsPerStep));
            int bar = Math.Min(cell / CellsPerBar, table.Levels.Length - 1);
            int at = cell % CellsPerBar;
            char c = table.Levels[bar][at];
            bool snare = c < 'a';
            float level = table.Softest + table.Step * (c - (snare ? 'A' : 'a'));
            if (judge == BandJudge.Good) level *= GoodVolume;
            char note = table.Notes != null ? table.Notes[bar][at] : '.';
            if (note != '.')
            {
                hit.Key = BandHitClips.ToneKey(table.Tone, note - 'A', out hit.Pitch);
                hit.Volume = level * table.ToneLevel;
                hit.Rings = true;
                return hit;
            }
            hit.Key = snare ? table.Snare : table.Kick;
            hit.Volume = level * (snare ? table.SnareLevel : table.KickLevel);
            return hit;
        }

        /// <summary>긴 노트를 누르는 동안의 방식. 표가 없는 곡은 천천히 여리게 굴린다.</summary>
        public static BandHoldStyle HoldStyleOf(BandSongId song)
        {
            var table = TableOf(song);
            return table != null ? table.Hold : BandHoldStyle.Slow;
        }

        /// <summary>
        /// 울리는 악기를 몇 초 뒤에 사라지게 할지: 긴 노트면 그 길이, 아니면 다음 노트가 나올 때까지.
        /// 왜: 치고 바로 사라지면 음과 음 사이가 비어 툭툭 끊겨 들렸다(소감). holds는 그 자리에 긴 노트가 있는지.
        /// </summary>
        /// <param name="notes">칠 노트(시각 순서)</param>
        public static double RingSeconds(IList<BandChartNote> notes, double step, double stepSeconds, out bool holds)
        {
            int lo = 0, hi = notes.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (notes[mid].Step < step - 1e-6) lo = mid + 1; else hi = mid;
            }
            double hold = 0, next = MaxRingToNextSeconds;
            for (int i = lo; i < notes.Count; i++)
            {
                if (notes[i].Step > step + 1e-6) { next = (notes[i].Step - step) * stepSeconds; break; }
                hold = Math.Max(hold, notes[i].HoldSteps * stepSeconds);
            }
            holds = hold > 0;
            return Math.Max(MinRingSeconds, Math.Max(hold, Math.Min(MaxRingToNextSeconds, next)));
        }

        /// <summary>그 곡에서 쓸 소리 키를 모은다(시작 전에 미리 읽어 첫 노트에서 멈칫하지 않게).</summary>
        public static void CollectKeys(BandSongId song, ICollection<string> keys)
        {
            var table = TableOf(song);
            if (table == null) return;
            if (table.Kick != null) { keys.Add(table.Kick); keys.Add(table.Snare); }
            if (table.Notes != null) BandHitClips.CollectToneKeys(table.Tone, keys);
        }

        private static BandHitTable TableOf(BandSongId song)
        {
            if (!Enabled || !BandScoreBook.UseRecordedSongs) return null; // 녹음 대신 옛 연주곡을 틀면 마디가 달라 표를 못 쓴다
            return song == BandSongId.DawnRush ? DawnRushTable : BandHitTables.Of(song);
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

        [NoAutoStaticsCleanup] // 바뀌지 않는 표(DawnRush보다 아래에 있어야 채워진 표를 받는다)
        private static readonly BandHitTable DawnRushTable = new BandHitTable
        {
            Kick = SoundKeys.BandHitKick, Snare = SoundKeys.BandHitSnare, Softest = 0.5f, Step = 0.2125f, Levels = DawnRush,
        };
    }
}
