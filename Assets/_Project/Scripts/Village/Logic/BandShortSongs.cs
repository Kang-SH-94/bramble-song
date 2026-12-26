// 역할: 공연곡의 "짧게" 버전 표. 긴 녹음 곡을 어디까지 치고 끝낼지(마디·박)와 끝에서 소리가 잦아드는 시간을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연(BandConcert)이 끝을 자르고, 무대 창·공연 테스트가 고르는 단추에 길이를 적는다.
// 왜: 녹음 곡은 3분 안팎이라 이어 치면 피로하다는 사용자 소감. 노래를 새로 만들거나 빠르게 하지 않고, 처음부터 첫 후렴이 끝나는 자리까지만 친다.
//     늘 곡의 처음에서 시작하므로 준비 박·노트·가사 시각은 전체 곡과 같고, 노트도 같은 악보에서 끝만 자른 것이다.
// 끝 자리 고르는 법: 후렴 마지막 글자가 끝난 뒤의 마디 첫 박. 잦아드는 동안 다음 절의 첫 글자(숨소리)나 다음 가락으로 이끄는 음이 들리면 안 된다(BandShortSongsTests가 검사).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>짧은 버전이 끝나는 자리.</summary>
    public struct BandShortCut
    {
        /// <summary>노트가 끝나고 소리가 잦아들기 시작하는 곡 시각(초).</summary>
        public double EndSeconds;
        /// <summary>소리가 다 사라질 때까지(초).</summary>
        public double FadeSeconds;
        /// <summary>단추에 적는 길이(초).</summary>
        public double Length { get { return EndSeconds + FadeSeconds; } }
    }

    public static class BandShortSongs
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 고르는 단추가 사라지고 모든 곡을 끝까지 친다.</summary>
        [NoAutoStaticsCleanup] // 상수 스위치
        public static readonly bool Enabled = false; // 끝맺음 소리를 확인받는 동안 꺼 둔다. 확인되면 true

        private struct Cut
        {
            public int Bar; // 앞에서부터 이만큼의 마디를 친다
            public int Beat; // 그 뒤로 더 치는 박
            public double Fade;
        }

        // 여기 없는 곡(1분 반이 안 되는 곡)은 짧은 버전이 없다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Dictionary<BandSongId, Cut> Cuts = new Dictionary<BandSongId, Cut>
        {
            { BandSongId.Festival, new Cut { Bar = 27, Beat = 1, Fade = 0.65 } }, // 으뜸음으로 내려앉는 자리. 63.6초부터 다음 하이라이트로 이끄는 음이 나온다
            { BandSongId.FirstStage, new Cut { Bar = 35, Fade = 2.5 } },
            { BandSongId.AcornHideSeek, new Cut { Bar = 34, Beat = 1, Fade = 0.8 } }, // 다음 절이 곧바로 이어져 짧게 잦아든다
            { BandSongId.RoundSong, new Cut { Bar = 49, Fade = 1.6 } },
            { BandSongId.MarketGroove, new Cut { Bar = 37, Fade = 2.2 } }, // 벨벳 셔플
            { BandSongId.DawnRush, new Cut { Bar = 36, Fade = 2.5 } },
            { BandSongId.LouderStars, new Cut { Bar = 47, Beat = 2, Fade = 1.5 } }, // 길게 끄는 "are"가 잦아든다. 92초부터 다음 소절의 숨소리가 들린다
            { BandSongId.UnsentLetter, new Cut { Bar = 56, Fade = 1.9 } },
            { BandSongId.MorningStar, new Cut { Bar = 52, Fade = 3 } },
            { BandSongId.RainyTeahouse, new Cut { Bar = 30, Fade = 3 } },
            { BandSongId.StormChaseKorean, new Cut { Bar = 48, Fade = 3 } },
            { BandSongId.StormChaseJapanese, new Cut { Bar = 44, Fade = 3 } },
            { BandSongId.StormChaseChinese, new Cut { Bar = 58, Fade = 3 } },
            { BandSongId.StormChaseEnglish, new Cut { Bar = 42, Fade = 2.5 } },
            { BandSongId.FluteMedley, new Cut { Bar = 19, Beat = 1, Fade = 0.75 } }, // 포근한 가락의 긴 끝음. 49.5초부터 다음 가락으로 올라간다
            { BandSongId.HarpMedley, new Cut { Bar = 31, Beat = 1, Fade = 1.4 } }, // 둘째 가락 뒤 잠깐 쉬는 자리
        };

        /// <summary>짧은 버전이 있는 곡이면 true. 녹음 대신 예전 연주곡을 트는 곡(UseRecordedSongs 끔)은 마디가 달라 없는 것으로 본다.</summary>
        public static bool TryGet(BandSongId id, out BandShortCut cut)
        {
            cut = new BandShortCut();
            return Enabled && Find(id, out cut);
        }

        /// <summary>스위치와 상관없이 표에 적힌 끝 자리. 게임은 TryGet을 쓰고, 이것은 꺼 둔 동안에도 표를 검사하는 테스트가 쓴다.</summary>
        public static bool Find(BandSongId id, out BandShortCut cut)
        {
            cut = new BandShortCut();
            Cut c;
            if (!Cuts.TryGetValue(id, out c)) return false;
            var score = BandScoreBook.Get(id);
            if (score == null || !score.IsRecording) return false;
            cut.EndSeconds = BandPractice.BeatTime(BandSongBook.Get(id), score, c.Bar * 4 + c.Beat);
            cut.FadeSeconds = c.Fade;
            return true;
        }

        public static bool Has(BandSongId id)
        {
            BandShortCut cut;
            return TryGet(id, out cut);
        }

        /// <summary>지금 고른 길이로 이 곡을 치면 짧은 버전인지. 고른 길이는 곡마다가 아니라 한 값이다(곡을 바꿀 때마다 다시 고르지 않게).</summary>
        public static bool Picked(SaveData save, BandSongId id)
        {
            return !save.BandFullSongs && Has(id);
        }

        /// <summary>단추에 적는 길이(초).</summary>
        public static double SecondsOf(BandSongId id, bool shortSong)
        {
            BandShortCut cut;
            return shortSong && TryGet(id, out cut) ? cut.Length : BandPracticeRange.SecondsOf(BandSongBook.Get(id));
        }
    }
}
