// 역할: 31종으로 늘린 괴물 표·능력·모으기 보상·전설 조건 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MonsterRosterTests
    {
        [Test]
        public void FirstHabitatHasLabiInEveryTimeAndWeather()
        {
            // 가상 플레이테스트(12-21): 빈터 밤에 나올 라비가 0종이라 첫 서식지 저녁·밤이 헛걸음이었다.
            // 처음 열리는 서식지는 Lv1 1구역에서 어느 시간대·날씨에도 숨을 라비가 하나 이상 있어야 한다.
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                {
                    var ctx = new VisitContext { Day = 5, Time = t, Weather = w, Zone = 0, ShepherdLevel = 1 };
                    int n = 0;
                    foreach (var s in MonsterCatalog.All.Values)
                    {
                        var why = EncounterRules.Eligibility(s, HabitatId.Glade, ctx);
                        if (why != null && why.Count == 0) n++;
                    }
                    Assert.Greater(n, 0, "빈터 " + t + " " + w);
                }
        }

        [Test]
        public void RosterHasThirtyOneSpeciesSpreadOverEveryHabitat()
        {
            Assert.AreEqual(56, MonsterCatalog.All.Count); // 31종 + 흔적 우두머리 4종(12-18) + 별빛 숲 13종(12-20) + 돌개바람들소(12-22) + 동물이 아닌 라비 6종(12-28) + 지지직(12-29)
            // 서식지마다 숨는 괴물이 5종 넘게 있어야 모으는 재미가 남는다.
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                Assert.GreaterOrEqual(CollectionRules.SetOf(h).Count, 5, h + " 서식지 괴물이 너무 적어요");
        }

        [Test]
        public void CompanionAbilitiesDoNotRepeatAmongNewSpecies()
        {
            // 새로 더한 능력(5 이상)은 한 종만 가진다: 어떤 괴물을 데려갈지 고르는 이유가 된다.
            var seen = new Dictionary<CompanionAbility, string>();
            foreach (var s in MonsterCatalog.All.Values)
            {
                if ((int)s.Ability < (int)CompanionAbility.Forage) continue;
                // 판정 능력을 뺀 두 종은 사용자가 고른 대로 기존 능력을 나눠 쓴다(12-19): 반딧불사슴=나방(Glow), 수정비늘천산갑=고슴도치(Shield).
                if (s.Id == "deer" || s.Id == "crystalpangolin") continue;
                string other;
                Assert.IsFalse(seen.TryGetValue(s.Ability, out other), s.Id + "와 " + other + "의 능력이 같아요");
                seen[s.Ability] = s.Id;
            }
        }

        [Test]
        public void CompanionNeedsPointAtRealNonFierceSpecies()
        {
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.RequiredCompanionId == null) continue;
                var need = MonsterCatalog.Get(s.RequiredCompanionId);
                Assert.IsNotNull(need, s.Id);
                Assert.IsFalse(need.IsFierce, s.Id);
                Assert.IsFalse(need.IsRare, s.Id + "의 짝이 드문 괴물이면 너무 어려워요");
            }
        }

        [Test]
        public void EveryFierceSpeciesIsListedInSomeHabitat()
        {
            var listed = new HashSet<string>();
            foreach (var h in HabitatCatalog.All.Values) foreach (var f in h.FierceIds) listed.Add(f);
            foreach (var f in StarGroveRules.FierceIds) listed.Add(f); // 별빛 숲에만 나오는 사나운 라비(12-20)
            Assert.IsFalse(listed.Contains(StormQuestRules.Species), "폭풍매는 퀘스트로만 만난다(사용자 결정 12-22)");
            listed.Add(StormQuestRules.Species);
            foreach (var s in MonsterCatalog.All.Values)
                if (s.IsFierce) Assert.IsTrue(listed.Contains(s.Id), s.Id + "이(가) 어느 서식지에도 안 나와요");
            foreach (var f in listed) Assert.IsTrue(MonsterCatalog.Get(f).IsFierce, f);
        }

        [Test]
        public void LegendWaitsUntilEveryOtherMonsterIsCaught()
        {
            var legend = MonsterCatalog.Get("songbird");
            Assert.IsTrue(legend.IsLegend);
            var ctx = new VisitContext { Day = 1, Time = TimeSlot.Morning, Weather = Weather.Sun };
            CollectionAssert.Contains(EncounterRules.Eligibility(legend, HabitatId.Glade, ctx), AbsenceReason.NeedsAllFriends);

            var caught = new List<string>();
            foreach (var s in MonsterCatalog.All.Values) if (!s.IsLegend) caught.Add(s.Id);
            caught.Remove("croc");
            ctx.CaughtSpecies = caught;
            CollectionAssert.Contains(EncounterRules.Eligibility(legend, HabitatId.Glade, ctx), AbsenceReason.NeedsAllFriends);
            caught.Add("croc");
            CollectionAssert.IsEmpty(EncounterRules.Eligibility(legend, HabitatId.Glade, ctx));
        }

        [Test]
        public void WardHalvesFierceVisits()
        {
            int without = 0, with = 0;
            var none = new List<string>();
            var ward = new List<string> { "wisp" };
            for (int d = 1; d <= 60; d++)
                foreach (var h in HabitatCatalog.All.Values)
                {
                    if (EncounterRules.Plan(h, new VisitContext { Day = d, Time = TimeSlot.Night, Weather = Weather.Fog, CompanionSpecies = none }).FierceId != null) without++;
                    if (EncounterRules.Plan(h, new VisitContext { Day = d, Time = TimeSlot.Night, Weather = Weather.Fog, CompanionSpecies = ward }).FierceId != null) with++;
                }
            Assert.Greater(without, 0);
            Assert.Less(with, without * 0.75, "늪불 정령이 있어도 사나운 괴물이 거의 그대로 나와요");
        }

        [Test]
        public void GlowAndRainHelpersLowerAlert()
        {
            var plain = new AlertModifiers();
            var glow = new AlertModifiers { GlowHelper = true };
            var rain = new AlertModifiers { RainHelper = true };
            Assert.Less(glow.Multiplier, plain.Multiplier);
            Assert.Less(rain.Multiplier, plain.Multiplier);
            Assert.IsTrue(AbilityRules.GlowActive(TimeSlot.Night));
            Assert.IsFalse(AbilityRules.GlowActive(TimeSlot.Day));
        }

        [Test]
        public void ShieldHalvesFierceDamageAndGiftsAreMossAndStone()
        {
            Assert.AreEqual(3f, AbilityRules.FierceDamage(6, true));
            Assert.AreEqual(6f, AbilityRules.FierceDamage(6, false));
            CraftMaterial kind;
            Assert.IsTrue(AbilityRules.LeaveGift(CompanionAbility.Moss, out kind));
            Assert.AreEqual(CraftMaterial.Moss, kind);
            Assert.IsTrue(AbilityRules.LeaveGift(CompanionAbility.Dig, out kind));
            Assert.AreEqual(CraftMaterial.Stone, kind);
            Assert.IsFalse(AbilityRules.LeaveGift(CompanionAbility.Clue, out kind));
        }

        [Test]
        public void CalmHelpersFillBoosts()
        {
            var none = AbilityRules.Boosts(false, false, false);
            Assert.AreEqual(0, none.StartCalm);
            Assert.AreEqual(0, none.HarmonyComboCut);
            Assert.AreEqual(1, none.GainMultiplier);
            var all = AbilityRules.Boosts(true, true, true);
            Assert.Greater(all.StartCalm, 0);
            Assert.Greater(all.HarmonyComboCut, 0);
            Assert.Greater(all.GainMultiplier, 1);
        }

        [Test]
        public void EveryFierceStyleGivesTimeToReact()
        {
            // 공격 전에는 눈에 보이는 예고가 있어야 한다(작업 규칙 10번). 모든 사나운 괴물의 예고는 0.35초 이상.
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (!s.IsFierce) continue;
                var style = FierceRules.StyleOf(s.Id);
                Assert.GreaterOrEqual(style.Windup, 0.35, s.Id);
                Assert.Greater(style.AwareMultiplier, 0, s.Id);
                Assert.Greater(style.SpeedMultiplier, 0, s.Id);
            }
            Assert.IsFalse(FierceRules.StyleOf("croc").Wanders, "늪악어는 제자리에서 기다린다");
            Assert.Greater(FierceRules.StyleOf("hawk").AwareMultiplier, 1.0, "폭풍매는 멀리서 알아챈다");
        }

        [Test]
        public void HabitatSetRewardsOnlyOnce()
        {
            var save = new SaveData();
            CollectionAssert.IsEmpty(CollectionRules.NewlyCompleted(save));
            foreach (var id in CollectionRules.SetOf(HabitatId.Cave)) save.DexFor(id).Caught = true;
            CollectionAssert.AreEqual(new[] { HabitatId.Cave }, CollectionRules.NewlyCompleted(save));
            CollectionAssert.IsEmpty(CollectionRules.NewlyCompleted(save), "같은 서식지 보상을 두 번 줬어요");
        }

        [Test]
        public void OldSaveWithoutCompletedSetsLoadsAsEmpty()
        {
            var save = new SaveData { CompletedSets = null };
            Assert.IsTrue(SaveMigrator.Migrate(save));
            Assert.IsNotNull(save.CompletedSets);
        }

        [Test]
        public void SongTestGridFitsAllSpeciesOnScreen()
        {
            var rects = MenuLayout.GridList(960, 540, MonsterCatalog.All.Count, 70);
            var screen = new UiRect(0, 0, 960, 540);
            for (int i = 0; i < rects.Length; i++)
            {
                Assert.IsTrue(rects[i].Inside(screen), "칸 " + i + "이 화면 밖이에요");
                for (int j = i + 1; j < rects.Length; j++) Assert.IsFalse(rects[i].Overlaps(rects[j]), i + "와 " + j + "가 겹쳐요");
            }
        }
    }
}
