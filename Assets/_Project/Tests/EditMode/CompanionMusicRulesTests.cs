// 역할: 동료 라비가 연주에 답하는 규칙(춤 높이·이어 불기·하루 한 번 신남) 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CompanionMusicRulesTests
    {
        [Test]
        public void Hop_HighestOnTheBeat_ThenFalls()
        {
            float onBeat = CompanionMusicRules.HopHeight(3.0, 5);
            float half = CompanionMusicRules.HopHeight(3.5, 5);
            float late = CompanionMusicRules.HopHeight(3.95, 5);
            Assert.AreEqual(5f, onBeat, 1e-4, "박 소리 순간 가장 높다");
            Assert.Less(half, onBeat);
            Assert.Less(late, half, "다음 박 직전에는 거의 땅");
            Assert.AreEqual(0f, CompanionMusicRules.HopHeight(-1, 5), "악기를 안 들면 0");
        }

        [Test]
        public void Hears_OnlyNearAndStanding()
        {
            Assert.IsTrue(CompanionMusicRules.Hears(2.0, false));
            Assert.IsFalse(CompanionMusicRules.Hears(CompanionMusicRules.ReactRange + 0.1, false), "멀면 못 듣는다");
            Assert.IsFalse(CompanionMusicRules.Hears(1.0, true), "쓰러진 동료는 안 듣는다");
        }

        [Test]
        public void CompanionStaysQuietWhileSomethingElseListens()
        {
            // 반딧불에게 들려주는데 동료 글이 섞여 헷갈렸다(사용자 지적 12-26).
            foreach (PlayTarget t in System.Enum.GetValues(typeof(PlayTarget)))
                Assert.AreEqual(t == PlayTarget.None, CompanionMusicRules.Reacts(t, false), t.ToString());
            Assert.IsFalse(CompanionMusicRules.Reacts(PlayTarget.None, true), "합주·돌·부르기 중에도 가만히");
        }

        [Test]
        public void EchoRange_IsWiderThanAlone()
        {
            Assert.Greater(CompanionMusicRules.EchoHearRange, HabitatPhraseBook.HearRange);
        }

        [Test]
        public void Streak_CountsLikedPhrasesInARow()
        {
            var s = new ExciteStreak();
            Assert.AreEqual(1, s.Hear(true, 0, 1.4));
            Assert.AreEqual(2, s.Hear(true, 1.5, 1.4));
            Assert.AreEqual(3, s.Hear(true, 3.0, 1.4));
        }

        [Test]
        public void Streak_BreaksOnOtherInstrumentOrLongPause()
        {
            var s = new ExciteStreak();
            s.Hear(true, 0, 1.4);
            s.Hear(true, 1.4, 1.4);
            Assert.AreEqual(0, s.Hear(false, 2.8, 1.4), "다른 악기는 끊는다");
            s.Hear(true, 4.2, 1.4);
            Assert.AreEqual(1, s.Hear(true, 4.2 + 1.4 * CompanionMusicRules.StreakGapPhrases + 0.1, 1.4), "오래 쉬면 처음부터");
        }

        [Test]
        public void Excite_OncePerDayPerCompanion_SurvivesReload()
        {
            var ids = new List<int>();
            int day = 0;
            Assert.IsTrue(CompanionMusicRules.CanExcite(day, ids, 5, 7));
            day = CompanionMusicRules.MarkExcited(day, ids, 5, 7);
            Assert.IsFalse(CompanionMusicRules.CanExcite(day, ids, 5, 7), "같은 날 두 번은 안 된다(저장 값으로 막음)");
            Assert.IsTrue(CompanionMusicRules.CanExcite(day, ids, 5, 8), "다른 동료는 따로");
            Assert.IsTrue(CompanionMusicRules.CanExcite(day, ids, 6, 7), "다음 날은 다시");
            day = CompanionMusicRules.MarkExcited(day, ids, 6, 9);
            Assert.AreEqual(6, day);
            CollectionAssert.AreEqual(new[] { 9 }, ids, "날이 바뀌면 지난 날 목록을 비운다");
        }

        [Test]
        public void Excite_NullListFromOldSave_IsAllowed()
        {
            Assert.IsTrue(CompanionMusicRules.CanExcite(3, null, 3, 1));
        }
    }
}
