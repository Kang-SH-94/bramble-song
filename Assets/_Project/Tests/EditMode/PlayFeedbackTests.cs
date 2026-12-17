// 역할: 서식지 연주 결과 표시 규칙 테스트 (토막 칸 6개까지·쉬면 새 줄, 결과 줄 3개까지·같은 글 합치기, 곡 진행·끊김).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlayFeedbackTests
    {
        [Test]
        public void PhraseRowKeepsLatestSixAndRestartsAfterPause()
        {
            var log = new PlayFeedbackLog();
            for (int i = 0; i < 8; i++) log.AddPhrase((PhraseKind)(i % 4), i * 0.5f);
            Assert.AreEqual(PlayFeedbackLog.MaxPhrases, log.PhraseCount);
            Assert.AreEqual((PhraseKind)(7 % 4), log.PhraseAt(log.PhraseCount - 1), "가장 새 토막이 맨 끝");
            Assert.AreEqual((PhraseKind)(2 % 4), log.PhraseAt(0));
            log.AddPhrase(PhraseKind.Fall, 100f);
            Assert.AreEqual(1, log.PhraseCount, "오래 쉬면 새 줄로 시작");
        }

        [Test]
        public void ResultLinesKeepLatestThreeAndMergeRepeats()
        {
            var log = new PlayFeedbackLog();
            log.AddResult(PlayVerdict.Success, "a", 0);
            log.AddResult(PlayVerdict.Success, "a", 1);
            Assert.AreEqual(1, log.ResultCount, "같은 글은 한 줄");
            Assert.AreEqual(1f, log.ResultAt(0).At);
            log.AddResult(PlayVerdict.Fail, "b", 2);
            log.AddResult(PlayVerdict.Info, "c", 3);
            log.AddResult(PlayVerdict.Success, "d", 4);
            Assert.AreEqual(PlayFeedbackLog.MaxResults, log.ResultCount);
            Assert.AreEqual("b", log.ResultAt(0).Text);
            Assert.AreEqual("d", log.ResultAt(2).Text);
            Assert.AreEqual(PlayVerdict.Success, log.ResultAt(2).Outcome);
        }

        [Test]
        public void ResultFadesOutAfterShowSeconds()
        {
            Assert.AreEqual(1f, PlayFeedbackLog.Alpha(0, 1));
            Assert.AreEqual(0.5f, PlayFeedbackLog.Alpha(0, PlayFeedbackLog.ShowSeconds - 0.5f), 1e-5);
            Assert.AreEqual(0f, PlayFeedbackLog.Alpha(0, PlayFeedbackLog.ShowSeconds + 1));
        }

        [Test]
        public void SongProgressFollowsKnownSongPrefix()
        {
            var wind = SongRules.Sequence(SongId.Wind);
            var known = new List<int> { (int)SongId.Wind };
            var recent = new List<PhraseKind> { PhraseKind.Fall, wind[0] };
            int p;
            Assert.AreEqual(SongId.Wind, SongProgressRules.Best(recent, known, out p));
            Assert.AreEqual(1, p);
            recent.Add(wind[1]);
            Assert.AreEqual(2, SongProgressRules.Progress(recent, wind));
            recent.Add(wind[2]);
            Assert.AreEqual(3, SongProgressRules.Progress(recent, wind), "다 맞으면 곡 길이");
            // 모르는 곡은 진행을 보이지 않는다.
            Assert.IsNull(SongProgressRules.Best(recent, new List<int>(), out p));
        }

        [Test]
        public void SongBreaksOnlyAfterTwoMatchedPhrases()
        {
            Assert.IsTrue(SongProgressRules.Broke(2, 0, 3), "두 토막 맞춘 뒤 틀리면 실패");
            Assert.IsFalse(SongProgressRules.Broke(2, 3, 3), "이어 맞으면 실패 아님");
            Assert.IsFalse(SongProgressRules.Broke(1, 0, 3), "한 토막은 우연히 자주 맞아서 알리지 않는다");
            Assert.IsFalse(SongProgressRules.Broke(3, 0, 3), "이미 끝난 곡은 실패 아님");
        }
    
        [Test]
        public void GroupedStepLineIsReplacedBySuccess()
        {
            // 노래하는 돌 성공 때 "2/3" 줄이 "성공!" 위에 남던 버그: 같은 묶음 줄은 새 줄만 남는다.
            var log = new PlayFeedbackLog();
            log.AddResult(PlayVerdict.Success, "돌 1/3", 0f, "stone");
            log.AddResult(PlayVerdict.Success, "돌 2/3", 1f, "stone");
            log.AddResult(PlayVerdict.Success, "돌: 성공!", 2f, "stone");
            Assert.AreEqual(1, log.ResultCount);
            Assert.AreEqual("돌: 성공!", log.ResultAt(0).Text);
        }

        [Test]
        public void GroupedLineKeepsOtherLines()
        {
            var log = new PlayFeedbackLog();
            log.AddResult(PlayVerdict.Info, "덤불", 0f);
            log.AddResult(PlayVerdict.Success, "돌 1/3", 1f, "stone");
            log.AddResult(PlayVerdict.Success, "합주 1/2", 1.5f, "duet");
            log.AddResult(PlayVerdict.Success, "돌 2/3", 2f, "stone");
            Assert.AreEqual(3, log.ResultCount);
            Assert.AreEqual("덤불", log.ResultAt(0).Text);
            Assert.AreEqual("합주 1/2", log.ResultAt(1).Text);
            Assert.AreEqual("돌 2/3", log.ResultAt(2).Text, "새 줄은 맨 아래(가장 새것)");
            // 묶음 없는 줄은 예전처럼 쌓인다.
            log.AddResult(PlayVerdict.Info, "알림", 3f);
            Assert.AreEqual(3, log.ResultCount);
            Assert.AreEqual("알림", log.ResultAt(2).Text);
        }
    }
}
