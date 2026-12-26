// 역할: 튜토리얼 순서, 해 보면 끝나는 단계, 건너뛰어 먼저 한 경우, 한 번 카드, 망가진 저장 값 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialTests
    {
        private static TutorialFlow Fresh()
        {
            return new TutorialFlow(new TutorialData());
        }

        [Test]
        public void WelcomeCardThenGoToMapInVillage()
        {
            var t = Fresh();
            Assert.AreEqual(PromptKind.Card, t.Current(TutorialScreen.Village).Kind);
            Assert.IsTrue(t.DismissCard());
            Assert.AreEqual(TutorialStage.GoToMap, t.Data.Stage);
            Assert.AreEqual("tutorial.go_to_map", t.Current(TutorialScreen.Village).TextKey);
            Assert.AreEqual(PromptKind.None, t.Current(TutorialScreen.Habitat).Kind); // 다른 화면에서는 안 보인다
        }

        [Test]
        public void HelpCardWaitsUntilOtherScreensClose()
        {
            // 새로 시작하면 환영 카드가 도입 그림 장면을 덮어, 이야기가 카드 뒤에 나오던 버그.
            var t = Fresh();
            var card = t.Current(TutorialScreen.Village);
            Assert.IsFalse(TutorialFlow.CardMayOpen(card, true));
            Assert.IsTrue(TutorialFlow.CardMayOpen(card, false));
            t.DismissCard();
            Assert.IsFalse(TutorialFlow.CardMayOpen(t.Current(TutorialScreen.Village), false)); // 짧은 안내 줄은 카드로 열지 않는다
        }

        [Test]
        public void FullHappyPath()
        {
            var t = Fresh();
            t.DismissCard();
            Assert.IsTrue(t.OnScreen(TutorialScreen.Map));
            Assert.IsTrue(t.OnScreen(TutorialScreen.Habitat));
            Assert.AreEqual(TutorialStage.Move, t.Data.Stage);
            Assert.IsFalse(t.Tick(1f, false, false)); // 가만히 있으면 안 끝난다
            t.Tick(1.5f, true, false);
            Assert.IsTrue(t.Tick(1.1f, true, false));
            Assert.AreEqual(TutorialStage.Sneak, t.Data.Stage);
            Assert.IsFalse(t.Tick(5f, true, false)); // 그멜 걸으면 살금살금이 아니다
            Assert.IsTrue(t.Tick(2.1f, true, true));
            Assert.AreEqual(TutorialStage.FindBush, t.Data.Stage);
            Assert.IsTrue(t.OnSignal(TutorialSignal.BushInspected));
            Assert.IsTrue(t.OnSignal(TutorialSignal.InstrumentFound));
            Assert.IsTrue(t.OnSignal(TutorialSignal.CalmSucceeded));
            Assert.AreEqual(TutorialStage.ReturnHome, t.Data.Stage);
            Assert.IsTrue(t.OnScreen(TutorialScreen.Village));
            Assert.AreEqual(TutorialStage.Companion, t.Data.Stage);
            Assert.IsTrue(t.OnSignal(TutorialSignal.CompanionPicked));
            Assert.IsTrue(t.IsDone);
            Assert.AreEqual(PromptKind.None, t.Current(TutorialScreen.Village).Kind);
        }

        [Test]
        public void ReturnHomeHintOnlyInHabitat()
        {
            // "아래쪽 출구로 나가 마을로 돌아가요"는 서식지 안내다. 지도(다녀온 결과 창 뒤)에 남아 있던 버그.
            var t = Fresh();
            t.DismissCard();
            t.OnScreen(TutorialScreen.Habitat);
            t.OnSignal(TutorialSignal.CalmSucceeded);
            Assert.AreEqual(TutorialStage.ReturnHome, t.Data.Stage);
            Assert.AreEqual("tutorial.return_home", t.Current(TutorialScreen.Habitat).TextKey);
            Assert.AreEqual(PromptKind.None, t.Current(TutorialScreen.Map).Kind);
        }

        [Test]
        public void DoingLaterThingFirstSkipsEarlierSteps()
        {
            var t = Fresh();
            t.DismissCard();
            Assert.IsTrue(t.OnScreen(TutorialScreen.Habitat)); // 지도 단계 없이 바로 서식지
            Assert.AreEqual(TutorialStage.Move, t.Data.Stage);
            Assert.IsTrue(t.OnSignal(TutorialSignal.BushInspected)); // 걷기·살금살금 다 안 했어도
            Assert.AreEqual(TutorialStage.Probe, t.Data.Stage);
            Assert.IsFalse(t.OnSignal(TutorialSignal.BushInspected)); // 뒤로 돌아가지 않는다
        }

        [Test]
        public void SignalsBeforeHabitatDoNothing()
        {
            var t = Fresh();
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.CalmSucceeded));
            Assert.AreEqual(TutorialStage.GoToMap, t.Data.Stage);
        }

        [Test]
        public void OnceCardShowsOnlyOnceAndBlocksTicks()
        {
            var t = Fresh();
            t.DismissCard();
            t.OnScreen(TutorialScreen.Habitat);
            Assert.IsTrue(t.OnSignal(TutorialSignal.FierceNoticed));
            var p = t.Current(TutorialScreen.Habitat);
            Assert.AreEqual(PromptKind.Card, p.Kind);
            Assert.AreEqual("tutorial.once.fierce", p.TextKey);
            Assert.IsFalse(t.Tick(10f, true, false)); // 카드가 떠 있는 동안은 단계가 안 넘어간다
            Assert.IsTrue(t.DismissCard());
            Assert.AreEqual(TutorialStage.Move, t.Data.Stage);
            Assert.IsFalse(t.OnSignal(TutorialSignal.FierceNoticed));
        }

        [Test]
        public void OnceCardsStillShowAfterDone()
        {
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.IsDone);
            Assert.IsTrue(t.OnSignal(TutorialSignal.CalmFailed));
            Assert.AreEqual(PromptKind.Card, t.Current(TutorialScreen.Habitat).Kind);
        }

        [Test]
        public void CalmHintGoesAwayWhenCalmEndsWithoutSuccess()
        {
            // 달래기에 실패한 뒤에도 "DFJK 몸짓으로 대답해요" 안내가 서식지에 남던 버그.
            var t = Fresh();
            t.Data.Stage = TutorialStage.Move;
            t.OnSignal(TutorialSignal.BushInspected);
            t.OnSignal(TutorialSignal.InstrumentFound);
            Assert.AreEqual(TutorialStage.Calm, t.Data.Stage);
            t.OnSignal(TutorialSignal.CalmFailed);
            Assert.IsTrue(t.OnSignal(TutorialSignal.ProbeEnded));
            Assert.AreEqual(TutorialStage.FindBush, t.Data.Stage, "다음 숨은 라비를 찾는 단계로");
            // 성공했으면 되돌리지 않는다.
            t.OnSignal(TutorialSignal.BushInspected);
            t.OnSignal(TutorialSignal.CalmSucceeded);
            Assert.IsFalse(t.OnSignal(TutorialSignal.ProbeEnded));
            Assert.AreEqual(TutorialStage.ReturnHome, t.Data.Stage);
        }

        // 옛 우두머리 카드를 이미 본 저장에서도, 평소 테이밍과 다른 점을 적은 새 카드가 한 번 나와야 한다(사용자 12-26 "설명이 부족해").
        [Test]
        public void NewBossGuideShowsEvenIfOldBossCardWasSeen()
        {
            var data = new TutorialData { Stage = TutorialStage.Done, Seen = (TutorialOnce)TutorialFlow.BitOf(TutorialOnce.BossDuel) };
            var t = new TutorialFlow(data);
            Assert.IsTrue(t.OnSignal(TutorialSignal.BossMet));
            Assert.AreEqual("tutorial.once.boss", t.Current(TutorialScreen.Habitat).TextKey);
            t.DismissCard();
            Assert.IsFalse(new TutorialFlow(data).OnSignal(TutorialSignal.BossMet), "한 번만");
        }

        [Test]
        public void BossCardsShowOnceAtEachStage()
        {
            // 사용자 12-18 "보스전의 튜토리얼은 넣어놨어?" → 1단계 시작과 2단계 공연 앞에 한 번씩, 여러 장으로.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.BossMet));
            var p = t.Current(TutorialScreen.Habitat);
            Assert.AreEqual("tutorial.once.boss", p.TextKey);
            Assert.AreEqual("Cheer", p.KeyAction, "동료 스킬 키(응원)를 글에 끼운다");
            Assert.Greater(TutorialPages.For(p.TextKey).Length, 1, "한 창에 몰지 않고 여러 장");
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.BossMet), "두 번째 보스전엔 안 뜬다");
            Assert.IsTrue(t.OnSignal(TutorialSignal.BossConcertReady));
            Assert.AreEqual("tutorial.once.boss_concert", t.Current(TutorialScreen.Habitat).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.BossConcertReady));
        }

        [Test]
        public void HerdIntroCardShowsOnceWhenHerdSeen()
        {
            // 지나가는 무리가 무엇인지 알 수 없다는 지적: 처음 보일 때 한 번만 카드로 알린다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.HerdSeen));
            Assert.AreEqual("tutorial.once.herd", t.Current(TutorialScreen.Habitat).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.HerdSeen), "두 번째는 안 뜬다");
        }

        [Test]
        public void SongUseCardShowsOnceWhenFirstSongHeard()
        {
            // 돌이 가르쳐 준 가락을 어디에 쓰는지 모른다는 지적: 처음 새 가락을 들으면 쓰임을 카드로 한 번 알린다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.SongHeard));
            Assert.AreEqual("tutorial.once.song", t.Current(TutorialScreen.Habitat).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.SongHeard), "두 번째 가락부터는 안 뜬다");
        }

        [Test]
        public void CompanionCardShowsOnceAfterFirstCompanion()
        {
            // 첫 테이밍 뒤 동료로 데리고 다닐 수 있다는 것·동료로 할 수 있는 것을 한 번 알린다(사용자 12-17).
            // 결과 창을 닫을 때와 마을에 올 때 둘 다 알려도 카드는 한 번만 뜬다. 다른 카드(새 가락)와 봤음 비트가 겹치지 않는다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.CompanionCardReady));
            var p = t.Current(TutorialScreen.Habitat);
            Assert.AreEqual("tutorial.once.companion", p.TextKey);
            Assert.AreEqual("Cheer", p.KeyAction, "응원 연주 키를 글에 넣는다");
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.CompanionCardReady), "마을에 와도 다시 안 뜬다");
            Assert.IsTrue(t.OnSignal(TutorialSignal.SongHeard), "새 가락 카드는 따로 뜬다");
        }

        [Test]
        public void CompanionJoinedStillSkipsCompanionStage()
        {
            // 동료 카드 신호(CompanionCardReady)와 동료 합류 신호(CompanionJoined)는 따로다: 합류는 계속 마을 동료 고르기 단계를 건너뛴다.
            var t = Fresh();
            t.DismissCard();
            t.OnScreen(TutorialScreen.Map);
            t.OnSignal(TutorialSignal.CalmSucceeded);
            t.OnSignal(TutorialSignal.CompanionJoined);
            Assert.IsTrue(t.Data.CompanionJoined);
            Assert.AreNotEqual(PromptKind.Card, t.Current(TutorialScreen.Habitat).Kind, "합류만으로 카드가 뜨지 않는다");
        }

        [Test]
        public void EachBuildingHelpCardShowsOnce()
        {
            // 공방을 지었는데 도움말이 없다는 지적(12-17): 건물 창마다 처음 열 때 그 건물 도움말을 한 번 띄운다. 서로 봤음 비트가 겹치지 않는다.
            var t = Fresh();
            t.Skip();
            var pairs = new[]
            {
                new[] { TutorialSignal.WorkshopOpened }, new[] { TutorialSignal.RanchOpened }, new[] { TutorialSignal.NurseryOpened },
                new[] { TutorialSignal.StageOpened }, new[] { TutorialSignal.CabinOpened }, new[] { TutorialSignal.BoardOpened }, new[] { TutorialSignal.PeddlerOpened },
            };
            var keys = new[] { "b_workshop", "b_ranch", "b_nursery", "b_stage", "b_cabin", "b_board", "b_peddler" };
            for (int i = 0; i < pairs.Length; i++)
            {
                Assert.IsTrue(t.OnSignal(pairs[i][0]), keys[i] + " 처음엔 뜬다");
                Assert.AreEqual("tutorial.once." + keys[i], t.Current(TutorialScreen.Village).TextKey);
                t.DismissCard();
                Assert.IsFalse(t.OnSignal(pairs[i][0]), keys[i] + " 두 번째는 안 뜬다");
            }
            Assert.IsTrue(t.OnSignal(TutorialSignal.PanelOpened), "마을 첫 카드(짓기 안내)는 따로 뜬다");
        }

        [Test]
        public void BandTimingCardShowsOnce()
        {
            // "흔들림은 뭐야"(12-17): 공연 결과에 누른 때 줄이 처음 보이면 뜻을 한 번 알려 준다. 건물 카드와 봤음 비트가 겹치지 않는다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.StageOpened));
            t.DismissCard();
            Assert.IsTrue(t.OnSignal(TutorialSignal.BandTimingShown));
            Assert.AreEqual("tutorial.once.band_timing", t.Current(TutorialScreen.Village).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.BandTimingShown));
            Assert.IsFalse(t.OnSignal(TutorialSignal.StageOpened));
        }

        [Test]
        public void TodaySongCardShowsOnce()
        {
            // 악보를 처음 만들면(또는 이미 가진 저장으로 마을에 오면) 오늘의 노래를 한 번 알린다(사용자 요청).
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.ScoreReady));
            Assert.AreEqual("tutorial.once.today_song", t.Current(TutorialScreen.Village).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.ScoreReady));
        }

        [Test]
        public void SeeingHerdCardDoesNotHideLaterCards()
        {
            // 예전엔 SongUse(9)·PoleIntro(10)이 HerdIntro(8) 비트와 겹쳐, 무리 카드를 본 뒤 두 카드가 안 떴다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.HerdSeen));
            t.DismissCard();
            Assert.IsTrue(t.OnSignal(TutorialSignal.SongHeard), "새 가락 카드는 따로 뜬다");
            t.DismissCard();
            Assert.IsTrue(t.OnSignal(TutorialSignal.ScoreReady), "오늘의 노래 카드도 따로 뜬다");
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.HerdSeen));
            Assert.IsFalse(t.OnSignal(TutorialSignal.SongHeard));
        }

        [Test]
        public void HiddenBushCardShowsOnce()
        {
            // 숨은 덤불 곁에 처음 오면 부르는 법(좋아하는 악기, 누르고 있기)을 한 번 알려 준다(사용자 요청).
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.HiddenBushSeen));
            Assert.AreEqual(CallRules.Enabled ? "tutorial.once.call" : "tutorial.once.hidden", t.Current(TutorialScreen.Habitat).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.HiddenBushSeen));
        }

        [Test]
        public void BrokenSaveValueMeansDone()
        {
            var d = new TutorialData { Stage = (TutorialStage)77 };
            Assert.IsTrue(new TutorialFlow(d).IsDone);
            var newer = new TutorialData { Version = TutorialData.CurrentVersion + 1, Stage = TutorialStage.Move };
            Assert.IsTrue(new TutorialFlow(newer).IsDone);
        }

        [Test]
        public void ProgressReportedForTimedSteps()
        {
            var t = Fresh();
            t.DismissCard();
            t.OnScreen(TutorialScreen.Habitat);
            t.Tick(TutorialFlow.MoveSeconds / 2, true, false);
            Assert.AreEqual(0.5f, t.Current(TutorialScreen.Habitat).Progress, 0.001f);
            Assert.AreEqual(-1f, Fresh().Current(TutorialScreen.Village).Progress);
        }
    
        [Test]
        public void TurnedOffHidesWelcomeCardButKeepsOnceCards()
        {
            // 옵션에서 튜토리얼을 끈 사람에게 첫 환영 카드가 뜨던 버그
            var flow = new TutorialFlow(new TutorialData());
            Assert.AreEqual(PromptKind.None, flow.Current(TutorialScreen.Village, false).Kind);
            Assert.AreEqual(PromptKind.Card, flow.Current(TutorialScreen.Village, true).Kind);
            flow.OnSignal(TutorialSignal.FierceNoticed);
            var p = flow.Current(TutorialScreen.Habitat, false);
            Assert.AreEqual(PromptKind.Card, p.Kind);
            Assert.AreEqual("tutorial.once.fierce", p.TextKey);
        }

        [Test]
        public void RanchZonesCardOnceAfterRanchIntro()
        {
            // 사용자 12-17 "목장을 업글했을 때 구역이 열린다는 게 뭐야" → 처음 2레벨로 올렸을 때 구역 도움말을 한 번 띄운다.
            var t = Fresh();
            t.Skip();
            Assert.IsTrue(t.OnSignal(TutorialSignal.RanchOpened));
            t.DismissCard();
            Assert.IsFalse(t.HasSeen(TutorialOnce.RanchZones));
            Assert.IsTrue(t.HasSeen(TutorialOnce.RanchIntro));
            Assert.IsTrue(t.OnSignal(TutorialSignal.RanchZonesOpened));
            Assert.AreEqual("tutorial.once.ranch_zones", t.Current(TutorialScreen.Village).TextKey);
            t.DismissCard();
            Assert.IsFalse(t.OnSignal(TutorialSignal.RanchZonesOpened), "두 번째는 안 뜬다");
            Assert.IsFalse(t.HasSeen(TutorialOnce.PeddlerIntro), "다른 카드 비트와 겹치지 않는다");
        }
}
}
