// 역할: 공연 한 판의 악보(치는 노트 목록)를 만드는 길 한 곳. 편곡 → 난이도별 악보 → 도전 → 연습 구간 → 카운트 중 노트 빼기 → 한계 다듬기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert.StartRun이 부르고, EditMode 테스트 BandCountInNotesTests가 같은 길을 검사한다.
// 왜: 카운트다운(4·3·2·1) 중에 노트가 내려온다는 지적이 여러 번 반복됐다. 첫 노트가 곡 시작 박에 있으면
//     판정선까지 내려오는 동안(ApproachSeconds) 카운트와 겹칠 수밖에 없다. 그래서 곡 시작 뒤 ApproachSeconds 안의 노트는
//     치는 노트에서 빼고 반주(무대 라비·갈래 소리)로 울린다. 화면과 테스트가 같은 함수를 써서 다시 어긋나지 않게 한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandConcertChart
    {
        /// <summary>
        /// 악보를 만든다. notes(편곡 음 목록)와 chart(치는 노트)는 다시 쓰는 목록이라 비우고 채운다.
        /// startTime = 치기 시작하는 곡 시각(초, 연습이면 구간 첫 칸). firstStep이 0 이상이면 연습 구간 [firstStep, endStep)만 남긴다(endStep −1 = 곡 끝).
        /// </summary>
        public static void Build(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int modifiers,
            double stepSec, double startTime, int firstStep, int endStep, List<BandNote> notes, List<BandChartNote> chart)
        {
            Build(song, members, difficulty, 0, modifiers, stepSec, startTime, BandCountIn.ApproachSeconds, firstStep, endStep, notes, chart);
        }

        /// <summary>키 수만 따로 고른 판(보통 노트 속도).</summary>
        public static void Build(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int keyPick, int modifiers,
            double stepSec, double startTime, int firstStep, int endStep, List<BandNote> notes, List<BandChartNote> chart)
        {
            Build(song, members, difficulty, keyPick, modifiers, stepSec, startTime, BandCountIn.ApproachSeconds, firstStep, endStep, notes, chart);
        }

        /// <summary>
        /// 키 수와 노트 속도를 따로 고른 판. keyPick = SaveData.BandKeyPick(0 = 난이도대로, 4·6·8).
        /// approachSeconds = 노트가 내려오는 시간(BandNoteSpeed.ApproachSeconds). 카운트 중에 보일 노트를 빼는 데만 쓴다.
        /// </summary>
        public static void Build(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int keyPick, int modifiers,
            double stepSec, double startTime, double approachSeconds, int firstStep, int endStep, List<BandNote> notes, List<BandChartNote> chart)
        {
            var score = BandScoreBook.Get(song.Id);
            double firstAt = firstStep >= 0 ? BandSwing.Map(firstStep, score) : -1;
            double endAt = BandSwing.Map(endStep >= 0 ? endStep : BandArranger.TotalSteps(song), score);
            BuildAt(song, members, difficulty, keyPick, modifiers, stepSec, startTime, approachSeconds, firstAt, endAt, notes, chart);
        }

        /// <summary>
        /// 연습 판: 곡 시각 [fromSeconds, toSeconds) 안의 노트만. startTime은 준비 박이 끝나는 시각(BandPractice.StartFor)이라 고른 구간보다 앞이다.
        /// </summary>
        public static void BuildPractice(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int keyPick, int modifiers,
            double startTime, double approachSeconds, double fromSeconds, double toSeconds, List<BandNote> notes, List<BandChartNote> chart)
        {
            BuildAt(song, members, difficulty, keyPick, modifiers, song.StepSeconds, startTime, approachSeconds,
                fromSeconds / song.StepSeconds, toSeconds / song.StepSeconds, notes, chart);
        }

        /// <summary>
        /// 짧은 버전(BandShortSongs): 전체 곡과 같은 악보에서 endSeconds 뒤의 노트만 뺀다. 끝에 걸친 긴 노트는 끝에 맞춰 줄인다.
        /// </summary>
        public static void BuildShort(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int keyPick, int modifiers,
            double startTime, double approachSeconds, double endSeconds, List<BandNote> notes, List<BandChartNote> chart)
        {
            BuildAt(song, members, difficulty, keyPick, modifiers, song.StepSeconds, startTime, approachSeconds, 0, endSeconds / song.StepSeconds, notes, chart);
        }

        // firstAt·endAt = 실제로 울리는 자리(BandSwing.Map을 지난 칸). firstAt이 음수면 자르지 않는다.
        private static void BuildAt(BandSong song, List<MonsterInstance> members, BandDifficulty difficulty, int keyPick, int modifiers,
            double stepSec, double startTime, double approachSeconds, double firstAt, double endAt, List<BandNote> notes, List<BandChartNote> chart)
        {
            int keys = BandChart.KeyCount(difficulty, keyPick);
            notes.Clear();
            var score = BandScoreBook.Get(song.Id);
            if (score != null)
            {
                // 완성곡: 손으로 쓴 악보가 이미 꽉 차 있어 꾸밈음을 더하지 않는다. 난이도는 고르는 노트 양으로 나뉜다.
                BandScoreBook.ToNotes(score, members, notes);
            }
            else
            {
                BandArranger.Arrange(song, members, notes);
                BandEmbellisher.Embellish(song, members, difficulty, notes); // 높은 난이도일수록 꾸밈음을 더해 칠 거리를 늘린다
            }
            if (score != null && score.Guide == null) BandPhraseChart.Build(song, notes, members, difficulty, keys, chart); // 완성곡은 가락의 음을 먼저 싣는다
            else BandChart.Build(song, notes, members, difficulty, keys, chart);
            BandSwing.Apply(score, chart); // 고른 칸으로 고른 뒤에 시각만 옮긴다(스윙 곡만)
            BandSwing.Apply(score, notes);
            BandModifiers.Apply(modifiers, keys, chart);
            if (firstAt >= 0)
            {
                BandPractice.Trim(chart, firstAt, endAt);
                BandPractice.CutHolds(chart, endAt, stepSec);
            }
            DropDuringCountIn(chart, stepSec, startTime, approachSeconds);
            // 마지막 관문: 노트 수·빽빽함·동시 노트·같은 길 간격 한계(BandChartLimits). 어떤 악보든 이걸 지나야 공연이 시작된다.
            BandChartLimits.Sanitize(chart, keys, BandChart.MaxChord(difficulty, keys), stepSec);
        }

        /// <summary>
        /// 곡 시작(startTime) 뒤 노트가 내려오는 시간 안에 오는 노트를 뺀다. 이 노트들은 카운트 중에 화면에 보이기 때문이다.
        /// 노트 속도를 올려도 보통 속도만큼은 뺀다: 속도마다 노트 수가 달라지면 같은 기록으로 겨룰 수 없다.
        /// </summary>
        public static void DropDuringCountIn(List<BandChartNote> chart, double stepSec, double startTime, double approachSeconds)
        {
            double firstAllowed = startTime + System.Math.Max(BandCountIn.ApproachSeconds, approachSeconds);
            int w = 0;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                if (n.Step * stepSec < firstAllowed - 1e-9) continue;
                chart[w++] = n;
            }
            chart.RemoveRange(w, chart.Count - w);
        }
    }
}
