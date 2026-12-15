// 역할: 카운트다운(4·3·2·1) 동안 노트가 화면에 하나도 보이지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 카운트 중에 노트가 내려왔다(여러 번 지적, 12-16 마을 축제에서 다시).
// 노트는 판정선까지 BandCountIn.ApproachSeconds 동안 내려오므로, 곡 시각 t의 노트는 t - ApproachSeconds부터 보인다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandCountInNotesTests
    {
        [Test]
        public void NoNoteVisibleDuringCountIn()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == part) { members.Add(new MonsterInstance { SpeciesId = spec.Id }); break; }
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var diff = (BandDifficulty)d;
                    var chart = new List<BandChartNote>();
                    var notes = new List<BandNote>();
                    // 공연과 같은 길로 악보를 만든다(곡 처음부터, 연습 구간 3마디부터 두 경우).
                    foreach (int fromBar in new[] { 1, 3 })
                    {
                        double stepSec = song.StepSeconds;
                        double start = BandPractice.FirstStep(fromBar) * stepSec;
                        BandConcertChart.Build(song, members, diff, 0, stepSec, start, fromBar == 1 ? -1 : BandPractice.FirstStep(fromBar), -1, notes, chart);
                        Assert.Greater(chart.Count, 0, id + " " + diff);
                        double beat = stepSec * 2;
                        // 카운트 시작부터 끝(곡 시작) 직전까지 촘촘히 본다.
                        for (double now = start - BandCountIn.Beats * beat; now < start; now += 0.01)
                            foreach (var n in chart)
                                Assert.IsFalse(BandCountIn.IsOnScreen(n.Step * stepSec, now),
                                    id + " " + diff + " 연습 " + fromBar + "마디: 카운트 중(" + now.ToString("0.00") + "초) 노트가 보인다(" + (n.Step * stepSec).ToString("0.00") + "초)");
                    }
                }
            }
        }
    }
}
