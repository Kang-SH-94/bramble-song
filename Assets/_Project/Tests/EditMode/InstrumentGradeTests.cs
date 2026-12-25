// 역할: 악기 등급(1 나무 4키 → 2 전자 6키 → 3 신시사이저 8키)과 키 수가 달래기에 주는 영향 테스트.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class InstrumentGradeTests
    {
        [Test]
        public void OldSaveReadsAsGradeOneWithFourKeys()
        {
            var save = new SaveData();
            save.InstrumentGrades = null; // 옛 저장(칸 없음)
            Assert.AreEqual(1, save.InstrumentGradeOf(Instrument.Flute));
            Assert.AreEqual(4, BuildingRules.KeyCountFor(save.InstrumentGradeOf(Instrument.Harp)));
            Assert.AreEqual(6, BuildingRules.KeyCountFor(2));
            Assert.AreEqual(8, BuildingRules.KeyCountFor(3));
        }

        [Test]
        public void UpgradeNeedsWorkshopLevelAndPaysCost()
        {
            var save = new SaveData { Coins = 500 };
            foreach (CraftMaterial m in System.Enum.GetValues(typeof(CraftMaterial))) save.AddMaterial(m, 50);
            // 12-21: 악기 단계 값에 목장 부품이 든다(목장 일).
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart))) RanchWorkRules.AddPart(save, p, 50);
            // 12-17 규칙 변경: 악기 등급은 공방 단계 대신 목동 레벨로 연다(2등급 Lv5, 3등급 Lv9). 공방은 있어야 한다.
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual(UpgradeResult.NeedsLevel, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(5);
            int coins = save.Coins;
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            Assert.AreEqual(2, save.InstrumentGradeOf(Instrument.Flute));
            Assert.Less(save.Coins, coins);
            // 3등급은 목동 Lv9.
            Assert.AreEqual(UpgradeResult.NeedsLevel, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(9);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            Assert.AreEqual(3, save.InstrumentGradeOf(Instrument.Flute));
            Assert.AreEqual(UpgradeResult.MaxLevel, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            // 다른 악기는 그대로 1등급이고, 안 가진 악기는 다듬을 수 없다.
            Assert.AreEqual(1, save.InstrumentGradeOf(Instrument.Drum));
            Assert.AreNotEqual(UpgradeResult.Done, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Drum));
        }

        [Test]
        public void NotEnoughMelKeepsGrade()
        {
            var save = new SaveData { Coins = 0, ShepherdExp = ShepherdLevelRules.TotalFor(9) };
            save.SetLevel(BuildingId.Workshop, 3);
            Assert.AreEqual(UpgradeResult.NotEnoughCoins, BuildingRules.UpgradeInstrumentGrade(save, Instrument.Flute));
            Assert.AreEqual(1, save.InstrumentGradeOf(Instrument.Flute));
        }

        private static CalmSession Session(string id, int keys)
        {
            var r = new FixedRandom(0.93, 0.12, 0.81, 0.44, 0.67, 0.29, 0.98, 0.05, 0.71, 0.36, 0.88, 0.52);
            return new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), r, CalmStyle.GestureAnswer, new CalmBoosts { KeyCount = keys });
        }

        [Test]
        public void CallsNeverUseKeysThePlayerDoesNotHave()
        {
            var four = Session("boar", 4);
            Assert.AreEqual(4, four.KeyCount);
            four.Tick(four.CycleStart(6));
            Assert.IsTrue(four.Cues.Count > 0);
            Assert.IsTrue(four.Cues.All(q => (int)q.Kind < 4), "4키 악기면 앞 네 몸짓만");

            var eight = Session("boar", 8);
            Assert.AreEqual(8, eight.KeyCount);
            eight.Tick(eight.CycleStart(6));
            Assert.IsTrue(eight.Cues.Any(q => (int)q.Kind >= 4), "8키 악기면 ★5 라비가 새 몸짓도 부른다");
            Assert.IsTrue(eight.Cues.All(q => (int)q.Kind < 8));
        }

        [Test]
        public void LowGradeLabiUsesFourGesturesEvenWithEightKeys()
        {
            // ★1·★2 라비는 몸짓 4가지까지라 8키 악기에서도 쉬운 곡은 쉽게 남는다. 남는 키는 빈 박 자유 가락으로 쓴다.
            var s = Session("mouse", 8);
            s.Tick(s.CycleStart(6));
            Assert.IsTrue(s.Cues.All(q => (int)q.Kind < 4));
        }

        [Test]
        public void EighthKeyPlaysHushNotClamped()
        {
            var s = Session("turtle", 8);
            double spb = s.SecondsPerBeat;
            // 대답 마디에서 대답 노트가 없는 반 박을 찾아 8번째 키(숨 고르기)를 분다: 자유 가락으로 받아 준다.
            double start = s.CycleStart(0) + GestureRules.AnswerStart * spb;
            double at = -1;
            for (int h = 0; h < 8 && at < 0; h++)
            {
                double t = start + h * 0.5 * spb;
                if (s.Notes.All(n => System.Math.Abs(n.Time - t) > s.GoodLimit + 0.05)) at = t;
            }
            Assume.That(at > 0);
            s.Tick(at - 0.01);
            var o = s.Play(7, at);
            Assert.AreEqual(Judgement.Free, o.Judgement);
            // 불안한 라비는 숨 고르는 긴 음을 좋아한다.
            if (MonsterCatalog.Get("turtle").StartMood == Mood.Anxious)
                Assert.IsTrue(s.LastTastes.Take(o.TasteCount).Contains(TasteCue.LikesHush));
        }
    }
}
