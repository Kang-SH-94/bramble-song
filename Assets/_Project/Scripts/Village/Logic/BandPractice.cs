// 역할: 공연 연습실 규칙. 구간 밖 노트 거르기, 연습을 시작하는 박(준비 박 자리) 정하기, 라비 없이 연습할 때 악보를 만드는 대역.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert.BeginPractice가 이걸로 악보를 자르고, 무대 창 연습 탭(PracticeSection)이 부른다.
//       고른 구간 자체(어디부터 어디까지)는 BandPracticeRange가 맡는다. EditMode 테스트 BandPracticeTests.
// 왜: 어려운 부분만 떼어 반복해서 익힌다. 연습은 기록·보상·주간 의뢰에 들어가지 않는다.
//     노래의 빠르기는 연습에서도 바꾸지 않는다(사용자 결정). 노트 속도(BandNoteSpeed)는 공연과 같은 값을 쓴다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>연습 한 판이 곡의 어디서 시작하는지.</summary>
    public struct BandPracticeStart
    {
        /// <summary>준비 박(4·3·2·1)이 끝나는 곡 시각(초). 곡의 박 머리다. 노래도 여기서부터 들린다.</summary>
        public double Seconds;
        /// <summary>준비 박 한 박의 길이(초). 빠르기가 흔들리는 곡은 그 자리의 빠르기.</summary>
        public double BeatSeconds;
        /// <summary>소리를 틀기 시작할 곡 시각(초). 곡 처음이면 첫 박 앞의 짧은 앞머리까지 틀게 0이다.</summary>
        public double SoundFrom;
    }

    public static class BandPractice
    {
        /// <summary>곡의 마디 수(끝 맺음 화음 마디 포함).</summary>
        public static int BarCount(BandSong song)
        {
            return (BandArranger.TotalSteps(song) + BandSongBook.StepsPerBar - 1) / BandSongBook.StepsPerBar;
        }

        /// <summary>마디의 첫 칸(마디는 1부터).</summary>
        public static int FirstStep(int bar)
        {
            return (bar - 1) * BandSongBook.StepsPerBar;
        }

        /// <summary>마디의 끝 칸(다음 마디의 첫 칸).</summary>
        public static int EndStep(int bar)
        {
            return bar * BandSongBook.StepsPerBar;
        }

        /// <summary>구간 안에서 시작하는 노트만 남긴다(다시 쓰는 목록을 그 자리에서 거른다).</summary>
        public static void Trim(List<BandChartNote> chart, double firstStep, double endStep)
        {
            int w = 0;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                if (n.Step < firstStep - 1e-9 || n.Step >= endStep - 1e-9) continue; // 옮긴 자리끼리 견줄 때 소수 끝자리 차이로 첫 노트를 잃지 않게
                chart[w++] = n;
            }
            chart.RemoveRange(w, chart.Count - w);
        }

        /// <summary>끝을 줄인 긴 노트가 이보다 짧아지면(초) 한 번 누르는 노트로 바꾼다. 누르자마자 떼야 하는 긴 노트가 되지 않게.</summary>
        public const double ShortestCutHoldSeconds = 0.3;

        /// <summary>구간 끝을 넘어가는 긴 노트를 끝에 맞춰 줄인다. 소리가 끝난 뒤까지 누르고 있게 하지 않는다.</summary>
        public static void CutHolds(List<BandChartNote> chart, double endStep, double stepSec)
        {
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                if (n.HoldSteps <= 0 || n.Step + n.HoldSteps <= endStep + 1e-9) continue;
                n.HoldSteps = (endStep - n.Step) * stepSec >= ShortestCutHoldSeconds ? endStep - n.Step : 0;
                chart[i] = n;
            }
        }

        /// <summary>곡의 beat번째 박(4분음표, 0부터)이 실제로 울리는 시각(초). 스윙이나 빠르기가 흔들리는 곡도 소리와 같은 자리다.</summary>
        public static double BeatTime(BandSong song, BandScore score, long beat)
        {
            return BandSwing.Map(beat * (double)BandSongBook.StepsPerBeat, score) * song.StepSeconds;
        }

        /// <summary>
        /// fromSeconds부터 연습할 때 어느 박에서 시작할지. 고른 자리보다 노트가 내려오는 시간만큼 앞선 박을 고른다.
        /// 왜: 고른 자리에서 바로 시작하면 첫 노트들이 준비 박을 세는 동안 보이게 되어 빼야 하고, 그러면 정작 연습하려던 첫머리를 칠 수 없다.
        ///     앞의 노래를 조금 들려주고 시작하면 고른 노트를 하나도 빼지 않고, 노래를 들으며 들어갈 수 있다.
        /// 박 머리에서 시작하므로 0.1초 단위로 아무 데나 골라도 준비 박과 노래의 박이 이어진다.
        /// </summary>
        public static BandPracticeStart StartFor(BandSong song, BandScore score, double fromSeconds, double approachSeconds)
        {
            return StartAt(song, score, fromSeconds - Math.Max(BandCountIn.ApproachSeconds, approachSeconds));
        }

        /// <summary>곡 시각 latest를 넘지 않는 가장 늦은 박에서 시작한다. 곡의 첫 박보다 앞이면 첫 박.</summary>
        public static BandPracticeStart StartAt(BandSong song, BandScore score, double latest)
        {
            long beat = 0;
            long low = 0, high = BandArranger.TotalSteps(song) / BandSongBook.StepsPerBeat;
            while (low <= high)
            {
                long mid = (low + high) / 2;
                if (BeatTime(song, score, mid) <= latest + 1e-9) { beat = mid; low = mid + 1; }
                else high = mid - 1;
            }
            double at = BeatTime(song, score, beat);
            return new BandPracticeStart
            {
                Seconds = at,
                BeatSeconds = BeatTime(song, score, beat + 1) - at,
                SoundFrom = beat == 0 ? 0 : at,
            };
        }

        /// <summary>
        /// 라비 없이 연습할 때 악보를 만드는 대역: 파트마다 라비 하나(이름 순서로 첫 종, 늘 같은 악보가 나오게).
        /// 왜: 악보는 무대에 선 라비의 파트에서 노트를 뽑는다. 아무도 없으면 노트가 하나도 안 나온다.
        ///     대역은 악보에만 쓰고 화면·저장에는 넣지 않는다(아직 못 만난 라비를 보여 주지 않게).
        /// </summary>
        public static void StandIns(List<MonsterInstance> result)
        {
            result.Clear();
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                string pick = null;
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == (BandPart)p && (pick == null || string.CompareOrdinal(spec.Id, pick) < 0)) pick = spec.Id;
                if (pick != null) result.Add(new MonsterInstance { Id = -1 - p, SpeciesId = pick, Level = 1 });
            }
        }
    }
}
