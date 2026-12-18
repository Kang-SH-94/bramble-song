// 역할: 마을 이웃 규칙 테스트(서는 자리가 길·문·건물을 막지 않음, 첫마디는 쓸모 있는 귀띔, 말 걸 때마다 돌아감, 소문 고르기).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NeighborRulesTests
    {
        [Test]
        public void NeighborsStandOffPathsAndDoors()
        {
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float x, y;
                NeighborRules.PositionOf((NeighborId)i, out x, out y);
                Assert.IsFalse(VillageLayout.IsOnPath(x, y), (NeighborId)i + " 길 위");
                for (int s = 0; s < VillageLayout.SpotCount; s++)
                {
                    Assert.IsFalse(VillageLayout.Footprint((VillageSpot)s).ContainsWithMargin(x, y, VillageLayout.BodyRadius + NeighborRules.BodyRadius), (NeighborId)i + " 건물 " + (VillageSpot)s);
                    float dx, dy;
                    VillageLayout.DoorOf((VillageSpot)s, out dx, out dy);
                    // 문 앞에서 [E]가 이웃과 헷갈리지 않게 말 거는 거리보다 멀리 선다.
                    Assert.Greater((x - dx) * (x - dx) + (y - dy) * (y - dy), VillageLayout.InteractRadius * VillageLayout.InteractRadius, (NeighborId)i + " 문 " + (VillageSpot)s);
                }
                Assert.IsFalse(VillageLayout.Pen.ContainsWithMargin(x, y, 0.5f), (NeighborId)i + " 울타리");
                Assert.IsTrue(VillageLayout.IsBlocked(x, y, VillageLayout.BodyRadius, null), "이웃 자리는 사람이 막는다");
                Assert.IsTrue(VillageLayout.IsProtected(x, y), "이웃 자리에는 장식이 없다");
            }
        }

        [Test]
        public void HarpHintNamesHerderLevel()
        {
            // 귀띔 숫자는 실제 규칙(하프 = 공방 2레벨)에서 가져온다. 규칙이 바뀌어도 대사가 따로 놀지 않게.
            var s = new SaveData { Day = 2 };
            s.SetLevel(BuildingId.Workshop, 1);
            s.OwnedInstruments.Add(Instrument.Drum);
            NeighborLine harp = default(NeighborLine);
            for (int t = 0; t < 4; t++)
            {
                var line = NeighborRules.Line(s, NeighborId.Bori, t);
                if (line.Key == "neighbor.bori.harp") harp = line;
            }
            Assert.AreEqual("neighbor.bori.harp", harp.Key);
            Assert.AreEqual(BuildingRules.WorkshopLevelFor(Instrument.Harp), harp.Number);
        }

        [Test]
        public void FirstLineIsUsefulHintThenCycles()
        {
            var s = new SaveData { Day = 2 };
            Assert.AreEqual("neighbor.bori.build_workshop", NeighborRules.Line(s, NeighborId.Bori, 0).Key);
            s.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual("neighbor.bori.drum", NeighborRules.Line(s, NeighborId.Bori, 0).Key, "공방을 지으면 북 재료를 알려 준다");
            // 귀띔 둘(북, 부화장) + 한마디 둘 = 4줄을 돌아가며 말한다.
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int t = 0; t < 4; t++) seen.Add(NeighborRules.Line(s, NeighborId.Bori, t).Key);
            Assert.AreEqual(4, seen.Count);
            Assert.AreEqual(NeighborRules.Line(s, NeighborId.Bori, 0).Key, NeighborRules.Line(s, NeighborId.Bori, 4).Key);
        }

        [Test]
        public void MiruTellsAboutUnmetGentleMonster()
        {
            var s = new SaveData { Day = 1 };
            var line = NeighborRules.Line(s, NeighborId.Miru, 0);
            var spec = MonsterCatalog.Get(line.Monster);
            Assert.IsNotNull(spec);
            Assert.IsFalse(spec.IsFierce || spec.IsRare, "드문·사나운 괴물은 소문으로 알려 주지 않는다");
            // 만난 괴물은 빼고 다른 괴물을 알려 준다.
            s.DexFor(line.Monster).Caught = true;
            Assert.AreNotEqual(line.Monster, NeighborRules.UnmetSpecies(s));
        }

        [Test]
        public void RumorKeyPrefersWeather()
        {
            Assert.AreEqual("neighbor.miru.rumor_weather", NeighborRules.RumorKey(MonsterCatalog.Get("toad")), "버섯두꺼비는 비 오는 날");
            Assert.AreEqual("neighbor.miru.rumor_time", NeighborRules.RumorKey(MonsterCatalog.Get("mouse")));
        }

        [Test]
        public void AllMetGivesAllMetLine()
        {
            var s = new SaveData { Day = 3 };
            foreach (var spec in MonsterCatalog.All.Values) s.DexFor(spec.Id).Caught = true;
            Assert.IsNull(NeighborRules.UnmetSpecies(s));
            // 별라비를 길들였으니 처음엔 별빛 숲 귀띔이 맨 앞(StarGroveRules.MiruLine), 그다음이 "다 만났어요".
            Assert.AreEqual("neighbor.miru.star.hint", NeighborRules.Line(s, NeighborId.Miru, 0).Key);
            Assert.AreEqual("neighbor.miru.all_met", NeighborRules.Line(s, NeighborId.Miru, 1).Key);
            s.StarHintHeard = true; // 귀띔을 들은 뒤에는 "다 만났어요"가 다시 맨 앞
            Assert.AreEqual("neighbor.miru.all_met", NeighborRules.Line(s, NeighborId.Miru, 0).Key);
        }

        [Test]
        public void DaonAndSosoHints()
        {
            var s = new SaveData { Day = 4 };
            Assert.AreEqual("neighbor.daon.empty", NeighborRules.Line(s, NeighborId.Daon, 0).Key);
            // 꿀곰은 특별 궁합 짝(늑대)이 있어 그 귀띔이 먼저 나오므로, 짝이 없는 솜털쥐로 "좋아하는 악기" 귀띔을 본다.
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse" });
            var d = NeighborRules.Line(s, NeighborId.Daon, 0);
            Assert.AreEqual("neighbor.daon.likes", d.Key);
            Assert.AreEqual("mouse", d.Monster);
            s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "bear" });
            var pair = NeighborRules.Line(s, NeighborId.Daon, 0);
            Assert.AreEqual("neighbor.daon.special_one", pair.Key, "특별 궁합 짝 귀띔이 첫마디");
            Assert.AreEqual("bear", pair.Monster);
            Assert.AreEqual("wolf", pair.Monster2);
            var so = NeighborRules.Line(s, NeighborId.Soso, 0);
            Assert.AreEqual("neighbor.soso.peddler_next", so.Key);
            Assert.AreEqual(PeddlerRules.NextVisit(4), so.Number);
        }

        [Test]
        public void EveryLineKeyIsTranslated()
        {
            // 규칙이 고르는 모든 키가 번역표에 있어야 한다(없으면 화면에 키 이름이 그대로 보인다).
            string path = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(path, "번역표 파일을 찾지 못함");
            string table = System.IO.File.ReadAllText(path).Replace("\r\n", "\n");
            string[] keys =
            {
                "neighbor.bori.build_workshop", "neighbor.bori.drum", "neighbor.bori.harp", "neighbor.bori.build_nursery",
                "neighbor.miru.rumor_time", "neighbor.miru.rumor_weather", "neighbor.miru.rumor_any", "neighbor.miru.all_met",
                "neighbor.daon.empty", "neighbor.daon.likes", "neighbor.daon.special_both", "neighbor.daon.special_one", "neighbor.soso.ready", "neighbor.soso.peddler_here", "neighbor.soso.peddler_next",
            };
            foreach (var k in keys) StringAssert.Contains("\n" + k + "\t", table, k);
            foreach (NeighborId id in System.Enum.GetValues(typeof(NeighborId)))
                for (int c = 0; c < 2; c++)
                    StringAssert.Contains("\nneighbor." + id.ToString().ToLowerInvariant() + ".chat." + c + "\t", table);
            for (int i = 0; i < NeighborRules.Count; i++)
                for (int part = 0; part < NeighborRules.StoryHearts.Length; part++)
                    StringAssert.Contains("\n" + NeighborRules.StoryKey((NeighborId)i, part) + "\t", table);
        }
    
        private static SaveData WithHearts(NeighborId id, int hearts)
        {
            var s = new SaveData();
            for (int i = 0; i < NeighborRules.Count; i++) s.NeighborHearts.Add(0);
            s.NeighborHearts[(int)id] = hearts;
            return s;
        }

        [Test]
        public void NoStoryBeforeFirstHeart()
        {
            var s = WithHearts(NeighborId.Miru, 0);
            Assert.AreEqual(-1, NeighborRules.NextStory(s, NeighborId.Miru));
            Assert.AreEqual(-1, NeighborRules.Line(s, NeighborId.Miru, 0).StoryPart, "첫마디는 귀띔");
        }

        [Test]
        public void StoryComesFirstOnceThenHintsResume()
        {
            var s = WithHearts(NeighborId.Bori, 1);
            var hint = NeighborRules.Line(new SaveData(), NeighborId.Bori, 0);
            var line = NeighborRules.Line(s, NeighborId.Bori, 0);
            Assert.AreEqual(0, line.StoryPart);
            Assert.AreEqual("neighbor.bori.story.0", line.Key);
            Assert.IsTrue(NeighborRules.MarkStoryHeard(s, NeighborId.Bori, line));
            Assert.IsFalse(NeighborRules.MarkStoryHeard(s, NeighborId.Bori, line), "두 번 적지 않는다");
            var after = NeighborRules.Line(s, NeighborId.Bori, 0);
            Assert.AreEqual(-1, after.StoryPart, "들은 사연은 다시 하지 않는다");
            Assert.AreEqual(hint.Key, after.Key, "사연 뒤에는 첫 귀띔이 그대로");
        }

        [Test]
        public void StoriesOpenAtOneThreeFiveInOrder()
        {
            var s = WithHearts(NeighborId.Soso, 2);
            Assert.AreEqual(0, NeighborRules.NextStory(s, NeighborId.Soso));
            NeighborRules.MarkStoryHeard(s, NeighborId.Soso, NeighborRules.Line(s, NeighborId.Soso, 0));
            Assert.AreEqual(-1, NeighborRules.NextStory(s, NeighborId.Soso), "♥2에서는 둘째 사연이 아직");
            s.NeighborHearts[(int)NeighborId.Soso] = 9;
            Assert.AreEqual(1, NeighborRules.NextStory(s, NeighborId.Soso), "♥를 건너뛰어도 순서대로");
            NeighborRules.MarkStoryHeard(s, NeighborId.Soso, NeighborRules.Line(s, NeighborId.Soso, 0));
            Assert.AreEqual(2, NeighborRules.NextStory(s, NeighborId.Soso));
            NeighborRules.MarkStoryHeard(s, NeighborId.Soso, NeighborRules.Line(s, NeighborId.Soso, 0));
            Assert.AreEqual(-1, NeighborRules.NextStory(s, NeighborId.Soso));
            Assert.AreEqual(-1, NeighborRules.NextStory(s, NeighborId.Daon), "다른 이웃 사연은 따로");
        }

        [Test]
        public void OldSaveWithoutStoryListLoads()
        {
            var s = WithHearts(NeighborId.Daon, 3);
            s.HeardNeighborStories = null;
            Assert.AreEqual(0, NeighborRules.NextStory(s, NeighborId.Daon));
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsNotNull(s.HeardNeighborStories);
        }
    }
}
