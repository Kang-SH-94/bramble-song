// 역할: 튜토리얼 판에서 돌의 노래를 못 배운 채 마을로 가도 다시 배울 수 있는지(빈터에 돌이 꼭 놓임, 튜토리얼이 돌 찾기를 안내) 테스트.
// 왜: 테이밍 뒤 "마을로 돌아가요" 안내대로 돌을 안 배우고 돌아가자, 다음에 돌이 안 나와 샘가 조건을 채울 수 없었다(사용자 테스트 12-20).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StoneSongTutorialTests
    {
        [Test]
        public void GladeAlwaysHasSingingStoneWhileStoneSongPending()
        {
            var glade = HabitatCatalog.Get(HabitatId.Glade);
            var zones = new List<HabitatSpec>();
            if (glade.Map != null) for (int z = 0; z < 3; z++) zones.Add(HabitatCatalog.Zone(HabitatId.Glade, z));
            else zones.Add(glade);
            foreach (var h in zones)
                for (int day = 1; day <= 12; day++)
                    foreach (TimeSlot t in new[] { TimeSlot.Morning, TimeSlot.Day, TimeSlot.Evening, TimeSlot.Night })
                    {
                        var ctx = new VisitContext { Day = day, Time = t, Weather = Weather.Sun, Zone = h.Map != null ? h.Zone : -1, NeedStoneSong = true };
                        var plan = HabitatEventRules.Plan(h, HabitatLayout.Generate(h), ctx, null);
                        Assert.IsNotNull(plan, "구역 " + h.Zone + " " + day + "일 " + t + ": 사건이 없다");
                        Assert.AreEqual(HabitatEventKind.SingingStone, plan.Kind, "구역 " + h.Zone + " " + day + "일 " + t + ": 돌의 노래를 못 배웠는데 돌이 없다");
                    }
        }

        [Test]
        public void StoneSongPendingOnlyInTutorialRunBeforeHearingASong()
        {
            var save = new SaveData { HabitatUnlock = (int)HabitatUnlockMode.Tutorial };
            Assert.IsTrue(HabitatUnlockRules.StoneSongPending(save));
            save.HeardSongs.Add((int)SongId.Wind);
            Assert.IsFalse(HabitatUnlockRules.StoneSongPending(save), "가락을 들으면 끝");
            var skipped = new SaveData { HabitatUnlock = (int)HabitatUnlockMode.Skipped };
            Assert.IsFalse(HabitatUnlockRules.StoneSongPending(skipped), "튜토리얼을 건너뛴 판은 강제하지 않는다");
        }

        [Test]
        public void ReturnHomeAsksForStoneFirstAndStaysAfterVillageVisit()
        {
            var t = new TutorialFlow(new TutorialData { Stage = TutorialStage.Calm });
            t.OnSignal(TutorialSignal.CompanionJoined);
            t.OnSignal(TutorialSignal.CalmSucceeded);
            Assert.AreEqual(TutorialStage.ReturnHome, t.Data.Stage);
            t.StonePending = true;
            Assert.AreEqual("tutorial.find_stone", t.Current(TutorialScreen.Habitat).TextKey, "테이밍 뒤 돌부터 찾으라고 한다");
            Assert.AreEqual("Interact", t.Current(TutorialScreen.Habitat).KeyAction, "돌 앞에 뜨는 키(살피기)와 같은 키를 알려 준다");
            // 돌을 안 배우고 마을에 가도 단계가 끝나지 않아, 다음 서식지에서 다시 안내한다.
            Assert.IsFalse(t.OnScreen(TutorialScreen.Village));
            Assert.AreEqual(TutorialStage.ReturnHome, t.Data.Stage);
            Assert.AreEqual("tutorial.find_stone", t.Current(TutorialScreen.Habitat).TextKey);
            // 돌의 노래를 배우면 원래대로 마을로 돌아가기 → 마을에 오면 끝.
            t.StonePending = false;
            Assert.AreEqual("tutorial.return_home", t.Current(TutorialScreen.Habitat).TextKey);
            Assert.IsTrue(t.OnScreen(TutorialScreen.Village));
            Assert.AreEqual(TutorialStage.Done, t.Data.Stage);
        }
    }
}
