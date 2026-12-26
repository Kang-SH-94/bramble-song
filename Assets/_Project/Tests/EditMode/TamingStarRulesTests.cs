// 역할: 별마다의 테이밍 빠르기·엇박·키 수 표(TamingStarRules) 테스트. 별이 많을수록 확실히 어려운지 지킨다.
// 왜: 별 6개 은하거북이 별 5개 폭풍매보다 훨씬 쉬웠다(사용자 12-26).
using System;
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TamingStarRulesTests
    {
        private static CalmSession Open(MonsterSpec spec, int seed = 7)
        {
            return new CalmSession(spec, 0, 5, 0, new AlertModifiers(), new SeededRandom(seed), CalmStyle.GestureAnswer,
                new CalmBoosts { KeyCount = TamingStarRules.KeysFor(spec.Grade, 8) });
        }

        /// <summary>그 라비가 부르는 마디를 잇달아 만든다. 판을 실제로 돌리면 안 친 몸짓 때문에 금방 실패해 부름이 끊긴다.</summary>
        private static List<(double Beat, PhraseKind Kind)[]> Calls(MonsterSpec spec, int count)
        {
            var tier = Open(spec).Tier;
            var random = new SeededRandom(11);
            var positions = new double[8];
            var kinds = new PhraseKind[8];
            int previous = -1;
            var list = new List<(double, PhraseKind)[]>();
            for (int c = 0; c < count; c++)
            {
                int n = TamingStarRules.BuildCall(tier, spec.StartMood, (double)c / count, random, positions, kinds, ref previous);
                list.Add(Enumerable.Range(0, n).Select(i => (positions[i], kinds[i])).ToArray());
            }
            return list;
        }

        [Test]
        public void MoreStarsAreAlwaysFasterForEveryLabi()
        {
            for (int star = 2; star <= TamingStarRules.MaxStar; star++)
                Assert.Greater(TamingStarRules.SlowestBpm(star), TamingStarRules.QuickestBpm(star - 1), "별 " + star);
            foreach (var spec in MonsterCatalog.All.Values)
            {
                double bpm = 60.0 / Open(spec).SecondsPerBeat;
                Assert.That(bpm, Is.InRange(TamingStarRules.SlowestBpm(spec.Grade) - 0.01, TamingStarRules.QuickestBpm(spec.Grade) + 0.01), spec.Id);
                Assert.LessOrEqual(bpm, TamingStarRules.FastestBpm + 0.01, spec.Id);
            }
            Assert.AreEqual(134, 60.0 / Open(MonsterCatalog.Get("galaxyturtle")).SecondsPerBeat, 0.01);
            Assert.AreEqual(128, 60.0 / Open(MonsterCatalog.Get("hawk")).SecondsPerBeat, 0.01);
        }

        [Test]
        public void SlowLabiStaySlowerWithinTheSameStar()
        {
            foreach (var group in MonsterCatalog.All.Values.GroupBy(m => m.Grade))
            {
                var sorted = group.OrderBy(m => CalmSongBook.Get(m.Id, m.StartMood).Bpm).ToArray();
                for (int i = 1; i < sorted.Length; i++)
                    Assert.LessOrEqual(Open(sorted[i]).SecondsPerBeat, Open(sorted[i - 1]).SecondsPerBeat + 1e-9, sorted[i].Id);
            }
        }

        [Test]
        public void ThemeSongTempoIsNotTouched()
        {
            Open(MonsterCatalog.Get("galaxyturtle"));
            Assert.AreEqual(88, MoodMelodies.ForSpecies("galaxyturtle", MonsterCatalog.Get("galaxyturtle").StartMood).Bpm, 0.01);
        }

        [Test]
        public void OnlyFourStarsAndUpLeaveTheBeatEmpty()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                int empty = 0;
                foreach (var call in Calls(spec, 12).Select(c => c.Select(q => q.Beat).ToArray()))
                    foreach (double b in call)
                    {
                        if (b % 1 < 0.25) continue;
                        // 엇박 = 박 사이를 쳤는데 앞이나 뒤 정박이 비어 있다.
                        if (!call.Contains(b - 0.5) || !call.Contains(b + 0.5)) empty++;
                    }
                if (TamingStarRules.Syncopated(spec.Grade)) Assert.Greater(empty, 6, spec.Id + " 엇박이 있어야 한다");
                else Assert.AreEqual(0, empty, spec.Id + " 엇박이 없어야 한다");
            }
        }

        [Test]
        public void PressesPerSecondRiseWithStarsAndStayPlayable()
        {
            double before = 0;
            for (int star = 2; star <= TamingStarRules.MaxStar; star++)
            {
                double sum = 0;
                int n = 0;
                foreach (var spec in MonsterCatalog.All.Values.Where(m => m.Grade == star))
                {
                    sum += Calls(spec, 24).Average(c => c.Length) / (GestureRules.AnswerBeats * Open(spec).SecondsPerBeat);
                    n++;
                }
                Assert.Greater(sum / n, before + 0.2, "별 " + star);
                before = sum / n;
                TestContext.WriteLine("별 " + star + ": 1초에 " + before.ToString("0.00") + "번");
            }
            Assert.Less(before, 4.0, "별 6개도 한 손가락씩 따라갈 수 있어야 한다");
        }

        [Test]
        public void HalfBeatNeighborsUseDifferentKeysAndCallsDoNotRepeat()
        {
            foreach (var spec in MonsterCatalog.All.Values.Where(m => m.Grade >= 3))
            {
                string last = null;
                foreach (var call in Calls(spec, 24))
                {
                    if (last == null) Assert.AreEqual(0, call[0].Beat, 1e-9, spec.Id + " 첫 부름은 첫 박에서");
                    for (int i = 1; i < call.Length; i++)
                        if (call[i].Beat - call[i - 1].Beat < 0.75) Assert.AreNotEqual(call[i - 1].Kind, call[i].Kind, spec.Id);
                    string shape = string.Join(" ", call.Select(q => q.Beat.ToString("0.0")));
                    if (spec.Grade >= 4) Assert.AreNotEqual(last, shape, spec.Id);
                    last = shape;
                }
            }
        }

        [Test]
        public void TamingUsesFourKeysWhateverTheInstrument()
        {
            for (int star = 1; star <= TamingStarRules.MaxStar; star++)
                foreach (int keys in new[] { 4, 6, 8 }) Assert.AreEqual(4, TamingStarRules.KeysFor(star, keys));
            Assert.IsFalse(TamingStarRules.TasteShown(TasteCue.LikesLeap));
            Assert.IsFalse(TamingStarRules.TasteShown(TasteCue.LikesHush));
            Assert.IsTrue(TamingStarRules.TasteShown(TasteCue.LikesFall));
        }

        [Test]
        public void RefiningMakesTheCallReachFartherButKeepsFourKeys()
        {
            // 테이밍을 4키로 고정한 뒤 다듬기는 값만 받고 주는 것이 없었다. 지금은 단계마다 부르는 거리가 늘어야 한다(사용자 결정 12-26).
            Assert.AreEqual(CallRules.Range, CallRules.RangeFor(1), "다듬지 않은 악기는 그대로");
            for (int g = 2; g <= BuildingRules.MaxInstrumentGrade; g++) Assert.GreaterOrEqual(CallRules.RangeFor(g), CallRules.RangeFor(g - 1) + 2, g + "단계: 늘어난 것이 눈에 보여야 한다");
            double widest = AbilityRules.HearRange(CallRules.RangeFor(BuildingRules.MaxInstrumentGrade), true);
            Assert.Less(widest, 14.5, "범위 원의 양옆이 화면(가운데서 15칸쯤) 안에 보여야 한다");
            var save = new SaveData { ShepherdVersion = 1, Coins = 999, ShepherdExp = ShepherdLevelRules.TotalFor(ShepherdLevelRules.MaxLevel) };
            save.SetLevel(BuildingId.Workshop, 3);
            for (int i = 0; i < CraftMaterials.Count; i++) save.AddMaterial((CraftMaterial)i, 99);
            foreach (RanchPart p in Enum.GetValues(typeof(RanchPart))) RanchWorkRules.AddPart(save, p, 99);
            for (int g = 2; g <= BuildingRules.MaxInstrumentGrade; g++)
            {
                Assert.AreEqual(UpgradeResult.Done, BuildingRules.RefineInstrument(save, Instrument.Flute));
                Assert.AreEqual(g, save.InstrumentGradeOf(Instrument.Flute));
                Assert.AreEqual(4, TamingStarRules.KeysFor(6, BuildingRules.KeyCountFor(g)), "테이밍은 그대로 4키");
            }
            Assert.Less(save.Coins, 999);
            Assert.AreEqual(1, save.InstrumentGradeOf(Instrument.Harp), "다른 악기는 따로 다듬는다");
            var list = new List<LevelUnlock>();
            ShepherdLevelRules.UnlocksBetween(0, ShepherdLevelRules.MaxLevel, list);
            CollectionAssert.Contains(list, LevelUnlock.Grade2);
            CollectionAssert.Contains(list, LevelUnlock.Grade3);
        }

        [Test]
        public void LateRightKeyHitsItsOwnNoteWhenHalfBeatWindowsOverlap()
        {
            var s = Open(MonsterCatalog.Get("galaxyturtle"));
            double half = s.SecondsPerBeat * 0.5;
            Assert.Less(half, s.GoodLimit * 2, "별 6개는 반 박 이웃의 판정 폭이 겹친다");
            NoteEvent a = null, b = null;
            for (int i = 1; i < s.Notes.Count && a == null; i++)
                if (s.Notes[i].Time - s.Notes[i - 1].Time < half * 1.1) { a = s.Notes[i - 1]; b = s.Notes[i]; }
            double at = a.Time + s.GoodLimit - 0.005; // 늦었지만 아직 폭 안. b가 더 가깝다.
            Assert.Less(b.Time - at, at - a.Time);
            var o = s.Play(a.Note, at);
            Assert.AreEqual(Judgement.Good, o.Judgement);
            Assert.IsTrue(a.Judged);
            Assert.IsFalse(b.Judged, "다음 몸짓은 아직 남아 있어야 한다");
        }

        [Test]
        public void AnswerToneEndsBeforeTheNextHalfBeat()
        {
            double spb = 60.0 / TamingStarRules.FastestBpm;
            Assert.Less(GestureCry.AnswerSecondsAt(spb), spb * 0.5);
            Assert.AreEqual(GestureCry.AnswerSeconds, GestureCry.AnswerSecondsAt(60.0 / 100), 1e-9);
        }
    }
}
