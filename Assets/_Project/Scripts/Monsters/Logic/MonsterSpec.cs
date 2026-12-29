// 역할: 괴물 한 종의 정해진 값(사는 곳, 나오는 때, 좋아하는 악기, 기분, 능력치 기본값).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 MonsterDefinition(ScriptableObject)이 이 값을 만들어 넘긴다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public sealed class MonsterSpec
    {
        /// <summary>저장 파일과 번역표 키에 쓰는 고정 이름. 한 번 정하면 바꾸지 않는다.</summary>
        public string Id;
        public HabitatId[] Habitats = new HabitatId[0];
        /// <summary>비어 있으면 아무 때나 나온다.</summary>
        public TimeSlot[] Times = new TimeSlot[0];
        /// <summary>비어 있으면 아무 날씨에나 나온다.</summary>
        public Weather[] Weathers = new Weather[0];
        public Instrument LikedInstrument;
        public Mood StartMood;
        /// <summary>달래기에 필요한 맞는 음 개수.</summary>
        public int CalmNeed;
        public int BaseHp;
        public int BaseAttack;
        public int BaseSpeed;
        /// <summary>라비 값의 기본값(멜). 판매 값·상인 알 값에 쓴다. 목장 하루 산물은 RanchProduceRules가 정한다.</summary>
        public int RanchValue;
        public bool IsRare;
        /// <summary>사나운 괴물: 서식지에 끼어들어 싸우고, 지치게 한 뒤에만 달랠 수 있다.</summary>
        public bool IsFierce;
        /// <summary>목장에 이 구역이 있어야 따라온다(예: 이끼거북은 물). None이면 조건 없음.</summary>
        public RanchArea RequiredArea;
        /// <summary>목장에서 좋아하는 구역. 열려 있으면 기분이 좋아져 수입이 는다.</summary>
        public RanchArea FavoriteArea;
        /// <summary>함께 있어야 따라오는 동료 종 Id. 없으면 null.</summary>
        public string RequiredCompanionId;
        public CompanionAbility Ability;
        /// <summary>전설 괴물: 전설이 아닌 길들일 수 있는 괴물을 모두 길들인 뒤에만 나온다.</summary>
        public bool IsLegend;
        /// <summary>
        /// 흔적 우두머리: 흔적 길 끝(우두머리 출현 조건을 채웠을 때)에서만 나온다. 서식지 덤불·사건·상인·의뢰에는 안 나온다.
        /// Habitats는 사는 서식지(도감·지도 표시용)이고, 실제 출현은 TrailBossRules.SpeciesFor가 정한다.
        /// </summary>
        public bool IsTrailBoss;
        /// <summary>
        /// 별빛 숲 전용(12-20 새 지역 추가): 서식지(Habitats)에는 살지 않고 별빛 숲(StarGroveRules.Pool)에서만 나온다.
        /// 덤불·흔적·상인·의뢰 후보는 Habitats가 비어 있어 저절로 빠진다.
        /// </summary>
        public bool GroveOnly;
        /// <summary>
        /// 라비 등급 ★1~6. 달래기 난이도(부름 길이·엇박·판정 폭, GestureRules.ForGrade)와 곡 난이도(CalmSongBook.Difficulty)가 이 값을 따른다.
        /// ★1 흔한, ★2 보통, ★3 귀한, ★4 드문, ★5 사나운·전설, ★6 주인(흔적 우두머리 등).
        /// </summary>
        public int Grade = 1;

        /// <summary>속성(풀·물·이끼·흙·바람·전기·바다·별). 표는 ElementRules 한 곳에 있다.</summary>
        public LabiElement Element { get { return ElementRules.ElementOf(Id); } }

        // 키 글자는 OnGUI에서 매 프레임 쓰이므로 처음 한 번만 만들어 둔다 (매 프레임 문자열 합치기 금지).
        private string nameKey, descriptionKey, abilityKey;
        public string NameKey { get { return nameKey ?? (nameKey = "monster." + Id + ".name"); } }
        public string DescriptionKey { get { return descriptionKey ?? (descriptionKey = "monster." + Id + ".desc"); } }
        public string AbilityKey { get { return abilityKey ?? (abilityKey = "monster." + Id + ".ability"); } }

        /// <summary>지금 서식지·시간대·날씨에 나올 수 있는지.</summary>
        public bool CanAppear(HabitatId habitat, TimeSlot time, Weather weather)
        {
            if (IsFierce || IsTrailBoss) return false;
            if (System.Array.IndexOf(Habitats, habitat) < 0) return false;
            if (Times.Length > 0 && System.Array.IndexOf(Times, time) < 0) return false;
            if (Weathers.Length > 0 && System.Array.IndexOf(Weathers, weather) < 0) return false;
            return true;
        }
    }

    /// <summary>괴물 목록. 앞 11종은 웹 시험판 3의 값, 뒤 20종은 31종으로 늘리며 더했다.</summary>
    public static class MonsterCatalog
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<string, MonsterSpec> all;

        public static IReadOnlyDictionary<string, MonsterSpec> All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        public static MonsterSpec Get(string id)
        {
            MonsterSpec spec;
            return All.TryGetValue(id, out spec) ? spec : null;
        }

        private static Dictionary<string, MonsterSpec> Build()
        {
            var list = new[]
            {
                Spec("mouse", new[] { HabitatId.Glade }, new[] { TimeSlot.Morning, TimeSlot.Day }, null, Instrument.Flute, Mood.Anxious, 5, 8, 1, 4, 2),
                Spec("fox", new[] { HabitatId.Glade }, new[] { TimeSlot.Evening }, null, Instrument.Flute, Mood.Curious, 7, 10, 3, 5, 5, CompanionAbility.Clue),
                Spec("bird", new[] { HabitatId.Glade, HabitatId.Spring }, new[] { TimeSlot.Morning }, new[] { Weather.Sun }, Instrument.Flute, Mood.Curious, 7, 7, 2, 6, 4, CompanionAbility.Reach),
                Spec("bear", new[] { HabitatId.Spring }, new[] { TimeSlot.Day }, null, Instrument.Drum, Mood.Anxious, 8, 16, 4, 2, 6),
                Spec("toad", new[] { HabitatId.Swamp }, null, new[] { Weather.Rain }, Instrument.Drum, Mood.Curious, 7, 11, 3, 3, 5, CompanionAbility.Swamp),
                Spec("bat", new[] { HabitatId.Cave }, new[] { TimeSlot.Night }, null, Instrument.Flute, Mood.Anxious, 7, 8, 2, 5, 4, CompanionAbility.Clue),
                Spec("turtle", new[] { HabitatId.Swamp }, new[] { TimeSlot.Morning }, new[] { Weather.Fog }, Instrument.Harp, Mood.Anxious, 9, 18, 2, 1, 9, CompanionAbility.Calm),
                Spec("deer", new[] { HabitatId.Spring }, new[] { TimeSlot.Night }, new[] { Weather.Sun }, Instrument.Harp, Mood.Curious, 10, 12, 3, 6, 14, CompanionAbility.Glow),
                Spec("wolf", new[] { HabitatId.Cave }, new[] { TimeSlot.Evening, TimeSlot.Night }, new[] { Weather.Fog }, Instrument.Drum, Mood.Anxious, 10, 16, 6, 5, 16),
                Spec("boar", null, null, null, Instrument.Drum, Mood.Angry, 8, 20, 5, 3, 7),
                Spec("snake", null, null, null, Instrument.Flute, Mood.Angry, 8, 13, 5, 5, 7),

                // ---- 31종으로 늘린 괴물 (등급 1~5는 CalmSongBook 난이도와 같다) ----
                // 1등급
                Spec("squirrel", new[] { HabitatId.Glade }, new[] { TimeSlot.Morning, TimeSlot.Day }, null, Instrument.Flute, Mood.Curious, 5, 7, 1, 6, 2, CompanionAbility.Forage),
                Spec("snail", new[] { HabitatId.Spring }, new[] { TimeSlot.Morning }, new[] { Weather.Rain }, Instrument.Harp, Mood.Anxious, 5, 9, 1, 1, 3, CompanionAbility.Moss),
                // 불나방은 빈터에도 산다(가상 플레이테스트 12-21): 빈터 밤에 나올 라비가 0종, 저녁 1종이라
                // 첫 서식지에서 저녁·밤 시간대가 헛걸음이었고 같은 라비만 다시 잡았다. 저녁·밤 불빛을 따라오는 나방이라 어울린다.
                Spec("moth", new[] { HabitatId.Swamp, HabitatId.Glade }, new[] { TimeSlot.Evening, TimeSlot.Night }, null, Instrument.Flute, Mood.Curious, 5, 6, 1, 5, 3, CompanionAbility.Glow),
                Spec("mole", new[] { HabitatId.Cave }, null, null, Instrument.Drum, Mood.Anxious, 5, 9, 2, 3, 3, CompanionAbility.Dig),
                Spec("butterfly", new[] { HabitatId.Glade }, new[] { TimeSlot.Morning, TimeSlot.Day }, new[] { Weather.Sun }, Instrument.Harp, Mood.Curious, 6, 6, 1, 6, 3, CompanionAbility.Bloom),
                // 2등급
                Spec("otter", new[] { HabitatId.Swamp, HabitatId.Spring }, new[] { TimeSlot.Day }, null, Instrument.Harp, Mood.Curious, 7, 11, 3, 5, 5, CompanionAbility.Wade),
                Spec("hedgehog", new[] { HabitatId.Glade }, new[] { TimeSlot.Evening }, new[] { Weather.Fog }, Instrument.Drum, Mood.Anxious, 7, 12, 2, 3, 5, CompanionAbility.Shield),
                Spec("newt", new[] { HabitatId.Swamp }, null, new[] { Weather.Rain }, Instrument.Drum, Mood.Anxious, 7, 10, 2, 4, 5, CompanionAbility.RainCalm),
                Spec("carp", new[] { HabitatId.Spring }, new[] { TimeSlot.Day }, null, Instrument.Harp, Mood.Anxious, 7, 10, 2, 4, 6, CompanionAbility.Retry),
                // 3등급
                Spec("owl", new[] { HabitatId.Glade }, new[] { TimeSlot.Night }, new[] { Weather.Fog }, Instrument.Flute, Mood.Curious, 8, 11, 3, 5, 8, CompanionAbility.Scout),
                Spec("sheep", new[] { HabitatId.Spring }, new[] { TimeSlot.Morning, TimeSlot.Day }, new[] { Weather.Sun }, Instrument.Harp, Mood.Curious, 8, 14, 2, 3, 8, CompanionAbility.Warmth),
                Spec("crab", new[] { HabitatId.Cave, HabitatId.Swamp }, new[] { TimeSlot.Day, TimeSlot.Evening }, null, Instrument.Drum, Mood.Anxious, 8, 15, 4, 2, 7, CompanionAbility.Push),
                Spec("raccoon", new[] { HabitatId.Cave }, new[] { TimeSlot.Evening, TimeSlot.Night }, null, Instrument.Flute, Mood.Curious, 8, 12, 3, 5, 8, CompanionAbility.Coins),
                // 4등급 (드묾, 함께 가야 할 동료)
                Spec("rabbit", new[] { HabitatId.Glade }, new[] { TimeSlot.Night }, new[] { Weather.Sun }, Instrument.Harp, Mood.Curious, 10, 12, 3, 7, 14, CompanionAbility.Harmony),
                Spec("lizard", new[] { HabitatId.Cave }, new[] { TimeSlot.Morning, TimeSlot.Day }, null, Instrument.Drum, Mood.Anxious, 10, 15, 5, 5, 15, CompanionAbility.Tire),
                Spec("wisp", new[] { HabitatId.Swamp }, new[] { TimeSlot.Night }, new[] { Weather.Fog }, Instrument.Harp, Mood.Anxious, 10, 10, 4, 6, 15, CompanionAbility.Ward),
                // 5등급 사나운 괴물
                Spec("hawk", null, null, null, Instrument.Flute, Mood.Angry, 8, 14, 6, 7, 8),
                // 돌개바람들소: 폭풍매가 퀘스트로만 나오게 되면서 빈터·샘가의 사나운 바람 라비 자리를 이어받았다(사용자 12-22). 피리·나르기도 이어받고, 대신 느리고 튼튼하다.
                Spec("bison", null, null, null, Instrument.Flute, Mood.Angry, 8, 19, 6, 4, 8),
                Spec("panther", null, null, null, Instrument.Drum, Mood.Angry, 9, 18, 6, 6, 9),
                Spec("croc", null, null, null, Instrument.Drum, Mood.Angry, 9, 22, 6, 2, 9),
                // 5등급 전설: 다른 괴물을 모두 길들인 뒤에만 나온다 (EncounterRules.NeedsAllFriends)
                Spec("songbird", new[] { HabitatId.Glade }, new[] { TimeSlot.Morning }, null, Instrument.Harp, Mood.Curious, 11, 16, 4, 7, 25, CompanionAbility.Chorus),
                // 흔적 우두머리(서식지마다 한 종, 그 서식지보다 한 등급 위, 흔적 길 끝에서만): 사용자 12-18 승인.
                // 동료 능력은 한 종만 갖는 새 능력(5번 이상)을 빼앗지 않게 여럿이 함께 쓰는 처음 네 능력(1~4) 중에서 준다.
                Spec("flowerbadger", new[] { HabitatId.Glade }, null, null, Instrument.Drum, Mood.Curious, 9, 17, 4, 3, 12, CompanionAbility.Calm),
                Spec("mistheron", new[] { HabitatId.Spring }, null, null, Instrument.Flute, Mood.Anxious, 10, 13, 4, 6, 16, CompanionAbility.Clue),
                Spec("mooncatfish", new[] { HabitatId.Swamp }, null, null, Instrument.Harp, Mood.Curious, 11, 20, 4, 3, 20, CompanionAbility.Swamp),
                Spec("crystalpangolin", new[] { HabitatId.Cave }, null, null, Instrument.Harp, Mood.Anxious, 12, 22, 5, 4, 28, CompanionAbility.Shield),

                // 별빛 숲 라비 13종(별라비 + 손님, 12-20): 서식지에 살지 않고 별빛 숲에서만, 늘 밤에 나온다(GroveOnly).
                // 맑은 밤에만 나오는 종은 Weathers에 해를 적는다(도감 안내용, 숲은 늘 맑은 밤하늘이라 실제로는 늘 나온다).
                // 동료 능력은 한 종만 갖는 새 능력(5번 이상)을 빼앗지 않게 여럿이 함께 쓰는 처음 네 능력(1~4) 중에서 준다.
                Spec("ladybug", null, Night, null, Instrument.Harp, Mood.Curious, 7, 10, 2, 4, 5, CompanionAbility.Clue),
                Spec("starcat", null, Night, null, Instrument.Flute, Mood.Anxious, 7, 10, 2, 5, 5, CompanionAbility.Calm),
                Spec("kiwi", null, Night, null, Instrument.Flute, Mood.Anxious, 8, 12, 3, 4, 8, CompanionAbility.Clue),
                Spec("chameleon", null, Night, null, Instrument.Drum, Mood.Curious, 8, 12, 3, 3, 8, CompanionAbility.Clue),
                Spec("sloth", null, Night, null, Instrument.Harp, Mood.Anxious, 8, 13, 2, 1, 8, CompanionAbility.Swamp),
                Spec("cometbird", null, Night, Clear, Instrument.Flute, Mood.Curious, 10, 12, 4, 7, 15, CompanionAbility.Clue),
                Spec("tapir", null, Night, null, Instrument.Harp, Mood.Anxious, 10, 14, 3, 3, 15, CompanionAbility.Calm),
                Spec("rhino", null, null, null, Instrument.Drum, Mood.Angry, 9, 22, 6, 3, 10),
                Spec("scorpion", null, null, null, Instrument.Drum, Mood.Angry, 9, 18, 6, 5, 10),
                Spec("elk", null, Night, null, Instrument.Harp, Mood.Curious, 12, 22, 5, 5, 30, CompanionAbility.Calm),
                Spec("skymanta", null, Night, Clear, Instrument.Harp, Mood.Curious, 12, 20, 4, 6, 30, CompanionAbility.Clue),
                Spec("ursa", null, Night, Clear, Instrument.Drum, Mood.Anxious, 12, 24, 5, 3, 30, CompanionAbility.Calm),
                Spec("galaxyturtle", null, Night, Clear, Instrument.Harp, Mood.Anxious, 12, 24, 4, 1, 30, CompanionAbility.Calm),

                // 동물이 아닌 라비 6종(12-28 사용자가 고름): 첫 자장가 조각이 홀씨·꽃눈·버섯·메아리·수정·사탕에 스며든 라비.
                // 동료 능력은 위와 같이 여럿이 함께 쓰는 처음 네 능력에서만 준다. 흔한 두 종은 솜털쥐처럼 능력이 없다.
                Spec("dandelion", new[] { HabitatId.Glade }, new[] { TimeSlot.Day }, null, Instrument.Flute, Mood.Curious, 5, 6, 1, 5, 2),
                Spec("catkin", new[] { HabitatId.Spring }, new[] { TimeSlot.Morning }, null, Instrument.Flute, Mood.Anxious, 5, 8, 1, 3, 3),
                Spec("mushtrio", new[] { HabitatId.Swamp }, null, new[] { Weather.Rain }, Instrument.Harp, Mood.Curious, 8, 14, 2, 2, 8, CompanionAbility.Swamp),
                Spec("echoling", new[] { HabitatId.Cave }, null, null, Instrument.Flute, Mood.Curious, 10, 11, 3, 6, 15, CompanionAbility.Clue),
                Spec("geode", new[] { HabitatId.Cave }, new[] { TimeSlot.Morning, TimeSlot.Day }, null, Instrument.Harp, Mood.Anxious, 8, 16, 2, 1, 8, CompanionAbility.Calm),
                Spec("konpeito", null, Night, null, Instrument.Harp, Mood.Curious, 7, 9, 2, 5, 5, CompanionAbility.Clue),
                // 지지직(12-29): 늪에 버려진 라디오에 스며든 라비. 라디오가 잘 잡히는 저녁에 나온다. 늪의 첫 전기 속성 손님.
                Spec("crackle", new[] { HabitatId.Swamp }, new[] { TimeSlot.Evening }, null, Instrument.Drum, Mood.Curious, 8, 13, 3, 2, 8, CompanionAbility.Clue),
            };
            var map = new Dictionary<string, MonsterSpec>();
            foreach (var s in list) map[s.Id] = s;
            map["turtle"].RequiredArea = RanchArea.Water;
            map["mouse"].FavoriteArea = RanchArea.Hay;
            map["fox"].FavoriteArea = RanchArea.Shade;
            map["bird"].FavoriteArea = RanchArea.Flowers;
            map["bear"].FavoriteArea = RanchArea.Flowers;
            map["toad"].FavoriteArea = RanchArea.Water;
            map["bat"].FavoriteArea = RanchArea.Rocks;
            map["turtle"].FavoriteArea = RanchArea.Water;
            map["deer"].FavoriteArea = RanchArea.Light;
            map["wolf"].FavoriteArea = RanchArea.Rocks;
            map["boar"].FavoriteArea = RanchArea.Hay;
            map["snake"].FavoriteArea = RanchArea.Shade;
            map["deer"].IsRare = true;
            map["wolf"].IsRare = true;
            map["wolf"].RequiredCompanionId = "bear";
            map["boar"].IsFierce = true;
            map["snake"].IsFierce = true;

            map["squirrel"].FavoriteArea = RanchArea.Hay;
            map["snail"].FavoriteArea = RanchArea.Water;
            map["moth"].FavoriteArea = RanchArea.Light;
            map["mole"].FavoriteArea = RanchArea.Rocks;
            map["butterfly"].FavoriteArea = RanchArea.Flowers;
            map["otter"].FavoriteArea = RanchArea.Water;
            map["hedgehog"].FavoriteArea = RanchArea.Shade;
            map["newt"].FavoriteArea = RanchArea.Water;
            map["carp"].FavoriteArea = RanchArea.Water;
            map["carp"].RequiredArea = RanchArea.Water;
            map["owl"].FavoriteArea = RanchArea.Shade;
            map["sheep"].FavoriteArea = RanchArea.Hay;
            map["crab"].FavoriteArea = RanchArea.Rocks;
            map["raccoon"].FavoriteArea = RanchArea.Rocks;
            map["rabbit"].FavoriteArea = RanchArea.Light;
            map["lizard"].FavoriteArea = RanchArea.Rocks;
            map["wisp"].FavoriteArea = RanchArea.Light;
            map["hawk"].FavoriteArea = RanchArea.Light;
            map["bison"].FavoriteArea = RanchArea.Hay;
            map["panther"].FavoriteArea = RanchArea.Shade;
            map["croc"].FavoriteArea = RanchArea.Water;
            map["songbird"].FavoriteArea = RanchArea.Flowers;
            foreach (var id in new[] { "rabbit", "lizard", "wisp", "songbird" }) map[id].IsRare = true;
            map["rabbit"].RequiredCompanionId = "squirrel";
            map["lizard"].RequiredCompanionId = "mole";
            map["wisp"].RequiredCompanionId = "moth";
            foreach (var id in new[] { "hawk", "bison", "panther", "croc" }) map[id].IsFierce = true;
            map["songbird"].IsLegend = true;
            map["flowerbadger"].FavoriteArea = RanchArea.Flowers;
            map["mistheron"].FavoriteArea = RanchArea.Water;
            map["mooncatfish"].FavoriteArea = RanchArea.Water;
            map["mooncatfish"].RequiredArea = RanchArea.Water;
            map["crystalpangolin"].FavoriteArea = RanchArea.Rocks;
            foreach (var id in new[] { "flowerbadger", "mistheron", "mooncatfish", "crystalpangolin" }) { map[id].IsTrailBoss = true; map[id].IsRare = true; }
            map["ladybug"].FavoriteArea = RanchArea.Flowers;
            map["starcat"].FavoriteArea = RanchArea.Light;
            map["kiwi"].FavoriteArea = RanchArea.Hay;
            map["chameleon"].FavoriteArea = RanchArea.Light;
            map["sloth"].FavoriteArea = RanchArea.Shade;
            map["cometbird"].FavoriteArea = RanchArea.Light;
            map["tapir"].FavoriteArea = RanchArea.Shade;
            map["rhino"].FavoriteArea = RanchArea.Rocks;
            map["scorpion"].FavoriteArea = RanchArea.Rocks;
            map["elk"].FavoriteArea = RanchArea.Light;
            map["skymanta"].FavoriteArea = RanchArea.Light;
            map["ursa"].FavoriteArea = RanchArea.Light;
            map["galaxyturtle"].FavoriteArea = RanchArea.Water;
            map["dandelion"].FavoriteArea = RanchArea.Flowers;
            map["catkin"].FavoriteArea = RanchArea.Water;
            map["mushtrio"].FavoriteArea = RanchArea.Shade;
            map["echoling"].FavoriteArea = RanchArea.Rocks;
            map["geode"].FavoriteArea = RanchArea.Rocks;
            map["konpeito"].FavoriteArea = RanchArea.Light;
            map["crackle"].FavoriteArea = RanchArea.Light;
            map["echoling"].IsRare = true;
            foreach (var id in StarGroveSpecies) map[id].GroveOnly = true;
            foreach (var id in new[] { "rhino", "scorpion" }) map[id].IsFierce = true;
            foreach (var id in new[] { "cometbird", "tapir", "elk", "skymanta", "ursa", "galaxyturtle" }) map[id].IsRare = true;
            // 등급표. 곡 표(CalmSongBook)의 난이도와 같아야 한다(테스트 GradeMatchesSongDifficulty).
            SetGrade(map, 1, "mouse", "squirrel", "snail", "moth", "mole", "butterfly");
            SetGrade(map, 2, "fox", "bird", "bat", "toad", "otter", "hedgehog", "newt", "carp");
            SetGrade(map, 3, "bear", "turtle", "owl", "sheep", "crab", "raccoon");
            SetGrade(map, 4, "deer", "wolf", "rabbit", "lizard", "wisp");
            SetGrade(map, 5, "boar", "snake", "hawk", "bison", "panther", "croc", "songbird", "mooncatfish");
            SetGrade(map, 3, "flowerbadger");
            SetGrade(map, 4, "mistheron");
            SetGrade(map, 6, "crystalpangolin");
            SetGrade(map, 2, "ladybug", "starcat");
            SetGrade(map, 3, "kiwi", "chameleon", "sloth");
            SetGrade(map, 4, "cometbird", "tapir");
            SetGrade(map, 5, "rhino", "scorpion");
            SetGrade(map, 6, "elk", "skymanta", "ursa", "galaxyturtle");
            SetGrade(map, 1, "dandelion", "catkin");
            SetGrade(map, 2, "konpeito");
            SetGrade(map, 3, "mushtrio", "geode", "crackle");
            SetGrade(map, 4, "echoling");
            return map;
        }

        /// <summary>별빛 숲에서만 나오는 14종(12-20의 13종 + 12-28 별사탕). 사나운 종(운석코뿔소·전갈자리전갈)도 들어 있다.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly string[] StarGroveSpecies =
        {
            "ladybug", "starcat", "kiwi", "chameleon", "sloth", "cometbird", "tapir",
            "rhino", "scorpion", "elk", "skymanta", "ursa", "galaxyturtle", "konpeito",
        };

        // 별빛 숲 라비의 나오는 때(늘 밤)와 맑은 날씨. Build에서 한 번만 쓰는 표.
        [NoAutoStaticsCleanup] private static readonly TimeSlot[] Night = { TimeSlot.Night };
        [NoAutoStaticsCleanup] private static readonly Weather[] Clear = { Weather.Sun };

        private static void SetGrade(Dictionary<string, MonsterSpec> map, int grade, params string[] ids)
        {
            foreach (var id in ids) map[id].Grade = grade;
        }

        private static MonsterSpec Spec(string id, HabitatId[] habitats, TimeSlot[] times, Weather[] weathers,
            Instrument instrument, Mood mood, int need, int hp, int atk, int spd, int value,
            CompanionAbility ability = CompanionAbility.None)
        {
            return new MonsterSpec
            {
                Id = id,
                Habitats = habitats ?? new HabitatId[0],
                Times = times ?? new TimeSlot[0],
                Weathers = weathers ?? new Weather[0],
                LikedInstrument = instrument,
                StartMood = mood,
                CalmNeed = need,
                BaseHp = hp,
                BaseAttack = atk,
                BaseSpeed = spd,
                RanchValue = value,
                Ability = ability,
            };
        }
    }
}
