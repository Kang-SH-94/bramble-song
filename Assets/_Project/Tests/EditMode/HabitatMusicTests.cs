// 역할: 서식지 연주 놀이(가락 토막 규칙, 노래하는 돌·무리 사건, 악보 곡) 규칙 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatMusicTests
    {
        // ---------- 가락 토막 ----------

        [Test]
        public void HiddenLabiHearsWithinTheDrawnRangeCircle()
        {
            // 발밑 범위 원(HearRange) 안의 숨은 덤불이 반응하지 않아 원리를 알 수 없었던 지적. 두 거리는 같아야 한다.
            Assert.AreEqual(HabitatPhraseBook.HearRange, HabitatPhraseBook.TargetRange, 1e-9);
        }

        [Test]
        public void HabitatBackingsRenderPhrasesForEveryInstrument()
        {
            var buffer = new PhraseNote[PhraseBook.MaxNotes];
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                var b = HabitatBackingBook.Get(h);
                var table = PhraseBook.ChordsPerBeat(b.Chords);
                Assert.AreEqual((int)b.LoopBeats, table.Length, h + " 화음표는 반주 한 바퀴");
                foreach (Instrument inst in System.Enum.GetValues(typeof(Instrument)))
                    for (int k = 0; k < 4; k++)
                    {
                        int n = PhraseBook.Render((PhraseKind)k, inst, PhraseBook.ChordAt(table, 5), b.BaseMidi, b.StepSeconds, buffer);
                        Assert.Greater(n, 0);
                        // 다음 토막을 이어 불 수 있는 길이(2박) 안에서 음이 시작한다(박자에 맞게 이어지도록).
                        for (int i = 0; i < n; i++) Assert.Less(buffer[i].Offset, HabitatPhraseBook.PhraseBeats * 60.0 / b.Bpm + 1e-9);
                    }
            }
        }

        [Test]
        public void BushFavoriteIsSameForSameDayAndVaries()
        {
            var seen = new HashSet<PhraseKind>();
            for (int day = 1; day <= 20; day++)
            {
                Assert.AreEqual(HabitatPhraseBook.BushFavorite(day, HabitatId.Swamp), HabitatPhraseBook.BushFavorite(day, HabitatId.Swamp));
                seen.Add(HabitatPhraseBook.BushFavorite(day, HabitatId.Glade));
            }
            Assert.GreaterOrEqual(seen.Count, 3, "날마다 좋아하는 토막이 바뀐다");
        }

        [Test]
        public void CompanionCallsAreTwoPhrasesAndAnswerChecksOrder()
        {
            var calls = new HashSet<string>();
            foreach (GateKind g in System.Enum.GetValues(typeof(GateKind)))
            {
                var c = HabitatPhraseBook.CompanionCall(g);
                Assert.AreEqual(2, c.Length);
                calls.Add(c[0] + "-" + c[1]);
            }
            Assert.AreEqual(5, calls.Count, "막힌 자리마다 부름이 다르다");
            var call = HabitatPhraseBook.CompanionCall(GateKind.HighNest);
            Assert.IsTrue(HabitatPhraseBook.AnswerMatches(call, 0, call[0]));
            Assert.IsFalse(HabitatPhraseBook.AnswerMatches(call, 0, call[1]));
            Assert.IsTrue(HabitatPhraseBook.AnswerMatches(call, 1, call[1]));
            Assert.IsFalse(HabitatPhraseBook.AnswerMatches(call, 2, call[1]), "다 대답한 뒤에는 맞는 것이 없다");
        }

        // ---------- 사건 ----------

        private static VisitContext Ctx(int day, TimeSlot t)
        {
            return new VisitContext { Day = day, Time = t, Weather = Weather.Sun, RanchAreas = new List<RanchArea> { RanchArea.Water } };
        }

        [Test]
        public void EventsAreReachableAndPhrasesNeverRepeatBackToBack()
        {
            int stones = 0, herds = 0, lost = 0, fireflies = 0;
            foreach (var h in HabitatCatalog.All.Values)
                for (int day = 1; day <= 12; day++)
                    foreach (TimeSlot t in new[] { TimeSlot.Morning, TimeSlot.Day, TimeSlot.Evening, TimeSlot.Night })
                    {
                        var layout = HabitatLayout.Generate(h);
                        var plan = HabitatEventRules.Plan(h, layout, Ctx(day, t), null);
                        var again = HabitatEventRules.Plan(h, HabitatLayout.Generate(h), Ctx(day, t), null);
                        Assert.AreEqual(plan == null, again == null, "같은 씨앗이면 같은 사건");
                        if (plan == null) continue;
                        Assert.AreEqual(plan.Kind, again.Kind);
                        if (plan.Kind == HabitatEventKind.SingingStone)
                        {
                            stones++;
                            Assert.AreEqual(HabitatEventRules.PhraseLength(day), plan.Phrase.Length);
                            for (int i = 1; i < plan.Phrase.Length; i++) Assert.AreNotEqual(plan.Phrase[i - 1], plan.Phrase[i]);
                            // 돌 앞(아래 칸)에 서서 들을 수 있어야 한다
                            Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, new GridPoint(plan.At.X, plan.At.Y - 1)));
                        }
                        else if (plan.Kind == HabitatEventKind.FireflyChoir)
                        {
                            fireflies++;
                            Assert.IsTrue(t == TimeSlot.Evening || t == TimeSlot.Night, "반딧불은 저녁·밤만");
                            Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, plan.At));
                        }
                        else if (plan.Kind == HabitatEventKind.LostOne)
                        {
                            lost++;
                            Assert.AreNotEqual(TimeSlot.Night, t, "밤에는 길 잃은 괴물이 없다");
                            Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, plan.At), "길 잃은 괴물에게 갈 수 있다");
                            var home = h.Spots[plan.LostHomeSpot];
                            Assert.GreaterOrEqual(TrailRules.Dist(home.X, home.Y, plan.At.X, plan.At.Y), HabitatEventRules.LostMinTrip);
                            Assert.AreEqual(plan.LostCall, again.LostCall);
                        }
                        else
                        {
                            herds++;
                            Assert.IsNotNull(plan.HerdPath);
                            foreach (var c in plan.HerdPath) Assert.IsFalse(layout.IsBlocked(c.X, c.Y), "무리도 막힌 칸은 못 지나간다");
                            Assert.IsTrue(t == TimeSlot.Morning || t == TimeSlot.Day, "무리는 밝을 때만");
                        }
                    }
            Assert.Greater(stones, 0);
            Assert.Greater(herds, 0);
            Assert.Greater(lost, 0);
            Assert.Greater(fireflies, 0);
        }

        [Test]
        public void LostOneRewardTeachesInstrumentOnce()
        {
            var save = new SaveData();
            int coins = save.Coins;
            var r = HabitatEventRules.LostReward(save, HabitatId.Glade, "mouse", new SeededRandom(1));
            Assert.IsTrue(r.LearnedInstrument);
            Assert.AreEqual(coins + 5, save.Coins);
            Assert.AreEqual(1, r.Materials.Count);
            var again = HabitatEventRules.LostReward(save, HabitatId.Glade, "mouse", new SeededRandom(1));
            Assert.IsFalse(again.LearnedInstrument);
        }

        [Test]
        public void LuringNeedsSeveralPhrasesFavoriteCountsDouble()
        {
            var plan = new HabitatEventPlan { HerdFavorite = PhraseKind.Bounce };
            Assert.AreEqual(2, HabitatEventRules.LureGain(plan, PhraseKind.Bounce));
            Assert.AreEqual(1, HabitatEventRules.LureGain(plan, PhraseKind.Fall));
            Assert.Greater(HabitatEventRules.LureNeeded, 2, "토막 하나로는 안 끌린다");
        }

        [Test]
        public void HerdNeedsDifferentPhrasesAndFourAlwaysFillTheHearts()
        {
            for (int fav = 0; fav < 4; fav++)
            {
                var plan = new HabitatEventPlan { HerdFavorite = (PhraseKind)fav };
                int all = 0;
                for (int k = 0; k < 4; k++) all += HabitatEventRules.HerdGain(plan, (PhraseKind)k, false);
                Assert.GreaterOrEqual(all, HabitatEventRules.LureNeeded, "네 가락을 하나씩 들려주면 꼭 찬다");
                Assert.AreEqual(0, HabitatEventRules.HerdGain(plan, (PhraseKind)((fav + 1) % 4), true), "같은 가락만 되풀이해서는 안 찬다");
                Assert.AreEqual(2, HabitatEventRules.HerdGain(plan, (PhraseKind)fav, true), "좋아하는 가락은 되풀이해도 찬다");
            }
        }

        [Test]
        public void EchoMatchesOnlyInOrder()
        {
            var phrase = new[] { PhraseKind.Fall, PhraseKind.Trill, PhraseKind.Swell };
            Assert.IsTrue(HabitatEventRules.EchoMatches(phrase, 0, PhraseKind.Fall));
            Assert.IsFalse(HabitatEventRules.EchoMatches(phrase, 1, PhraseKind.Fall));
            Assert.IsFalse(HabitatEventRules.EchoMatches(phrase, 3, PhraseKind.Swell));
        }

        // ---------- 악보 곡 ----------

        [Test]
        public void CraftSongNeedsHeardWorkshopAndCost()
        {
            var save = new SaveData { Coins = 100 };
            Assert.AreEqual(CraftSongResult.NotHeard, SongRules.Check(save, SongId.Wind));
            Assert.IsTrue(SongRules.MarkHeard(save, SongId.Wind));
            Assert.IsFalse(SongRules.MarkHeard(save, SongId.Wind), "두 번 들어도 한 번");
            save.SetLevel(BuildingId.Workshop, 0);
            Assert.AreEqual(CraftSongResult.NeedsWorkshop, SongRules.Check(save, SongId.Wind));
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual(CraftSongResult.NotEnoughMaterials, SongRules.Check(save, SongId.Wind));
            save.AddMaterial(CraftMaterial.Reed, 2);
            save.AddMaterial(CraftMaterial.Wood, 1);
            Assert.AreEqual(CraftSongResult.Done, SongRules.Craft(save, SongId.Wind));
            Assert.AreEqual(92, save.Coins);
            Assert.AreEqual(0, save.MaterialCount(CraftMaterial.Reed));
            Assert.IsTrue(SongRules.Known(save, SongId.Wind));
            Assert.AreEqual(CraftSongResult.AlreadyKnown, SongRules.Craft(save, SongId.Wind));
        }

        [Test]
        public void SongMatchesOnlyKnownSongAtTheEnd()
        {
            var known = new List<int> { (int)SongId.Moon };
            var recent = new List<PhraseKind> { PhraseKind.Trill, PhraseKind.Fall, PhraseKind.Swell, PhraseKind.Fall };
            Assert.AreEqual(SongId.Moon, SongRules.Match(recent, known));
            recent.Add(PhraseKind.Bounce);
            Assert.IsNull(SongRules.Match(recent, known), "끝 토막이 곡과 달라지면 아니다");
            var wind = new List<PhraseKind>(SongRules.Sequence(SongId.Wind));
            Assert.IsNull(SongRules.Match(wind, known), "모르는 곡은 불어도 안 된다");
        }

        [Test]
        public void SongSequencesAreDistinctAndHearFromSkipsHeard()
        {
            var seqs = new HashSet<string>();
            foreach (var id in SongRules.All) seqs.Add(string.Join(",", SongRules.Sequence(id)));
            Assert.AreEqual(SongRules.All.Length, seqs.Count);
            var save = new SaveData();
            var rnd = new SeededRandom(3);
            Assert.AreEqual(SongId.Plenty, SongRules.HearFrom(HabitatEventKind.PassingHerd, save, rnd));
            SongRules.MarkHeard(save, SongId.Plenty);
            Assert.IsNull(SongRules.HearFrom(HabitatEventKind.PassingHerd, save, rnd));
            SongRules.MarkHeard(save, SongId.Wind);
            Assert.AreEqual(SongId.Echo, SongRules.HearFrom(HabitatEventKind.SingingStone, save, rnd));
        }

        [Test]
        public void MoonLullabyIsHeardOnlyWhenFierceLabiCanAppear()
        {
            // 초반에는 사나운 라비가 안 나오는데 달빛 자장가를 먼저 배워 쓸 데가 없던 지적(12-26).
            var rnd = new SeededRandom(3);
            foreach (var mode in new[] { HabitatUnlockMode.Tutorial, HabitatUnlockMode.Skipped })
            {
                var save = new SaveData { HabitatUnlock = (int)mode };
                Assert.IsTrue(SongRules.TooEarly(save, SongId.Moon));
                Assert.AreEqual(SongId.Echo, SongRules.HearFrom(HabitatEventKind.FireflyChoir, save, rnd), "그전에는 메아리 노래");
                SongRules.MarkHeard(save, SongId.Echo);
                Assert.IsNull(SongRules.HearFrom(HabitatEventKind.None, save, rnd), "메아리도 들었으면 원래 보상만");
                while (ShepherdLevelRules.Level(save) < FierceGateRules.EarlyHabitatMinLevel) save.ShepherdExp += 10;
                Assert.IsFalse(SongRules.TooEarly(save, SongId.Moon));
                Assert.AreEqual(SongId.Moon, SongRules.HearFrom(HabitatEventKind.FireflyChoir, save, rnd));
                Assert.AreEqual(SongId.Moon, SongRules.HearFrom(HabitatEventKind.None, save, rnd));
            }
            // 늪·동굴이 처음부터 열린 옛 저장은 사나운 라비를 바로 만나니 그대로 들린다.
            Assert.AreEqual(SongId.Moon, SongRules.HearFrom(HabitatEventKind.None, new SaveData { HabitatUnlock = (int)HabitatUnlockMode.None }, rnd));
        }

        [Test]
        public void OldSaveGetsEmptySongLists()
        {
            var data = new SaveData { Version = 2, HeardSongs = null, KnownSongs = null };
            SaveMigrator.Migrate(data);
            Assert.IsNotNull(data.HeardSongs);
            Assert.IsNotNull(data.KnownSongs);
            data = new SaveData { Version = SaveData.CurrentVersion, HeardSongs = null, KnownSongs = null };
            SaveMigrator.Migrate(data);
            Assert.IsNotNull(data.HeardSongs, "같은 버전이라도 빈 칸은 채운다");
        }
    
        [Test]
        public void PlayerPhraseIsClearlyLouderThanEchoVoices()
        {
            // 내 악기 소리가 돌 노래보다 작게 들리던 지적: 목동 토막이 돌·동료 목소리의 두 배 이상이어야 한다.
            Assert.LessOrEqual(HabitatPhraseBook.PlayerVolume, 1f, "소리 장치가 1에서 자른다");
            Assert.GreaterOrEqual(HabitatPhraseBook.PlayerVolume, HabitatPhraseBook.EchoVoiceVolume * 2f);
            Assert.Greater(HabitatPhraseBook.EchoVoiceVolume, 0.2f, "돌 노래가 안 들릴 만큼 작으면 안 된다");
        }
    
        [Test]
        public void OnlyOnePhraseWaitsBehindThePlayingOne()
        {
            // 빨리 연타하면 토막이 끝없이 줄 서던 버그: 울리는 토막 뒤 한 토막까지만 받는다.
            Assert.IsTrue(HabitatPhraseBook.AcceptsPhrase(0, 1.1), "조용할 때");
            Assert.IsTrue(HabitatPhraseBook.AcceptsPhrase(0.8, 1.1), "한 토막이 울리는 중 → 다음 하나는 줄 선다");
            Assert.IsFalse(HabitatPhraseBook.AcceptsPhrase(1.9, 1.1), "이미 하나가 줄 서 있으면 받지 않는다");
        }

        [Test]
        public void PendingSongCountIsHeardButNotCrafted()
        {
            // 들은 가락이 공방에서 악보가 되기 전까지 마을·다녀왔어요 창에 "새 가락 N"으로 알린다(배워도 바뀌는 게 없다는 소감).
            var save = new SaveData();
            Assert.AreEqual(0, SongRules.PendingCraftCount(save));
            SongRules.MarkHeard(save, SongId.Wind);
            SongRules.MarkHeard(save, SongId.Echo);
            Assert.AreEqual(2, SongRules.PendingCraftCount(save));
            save.KnownSongs.Add((int)SongId.Wind);
            Assert.AreEqual(1, SongRules.PendingCraftCount(save));
        }
    }
}
