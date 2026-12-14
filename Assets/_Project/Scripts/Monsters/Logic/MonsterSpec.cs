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
        /// <summary>목장 하루 수입의 기본값(냥).</summary>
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

        public string NameKey { get { return "monster." + Id + ".name"; } }
        public string DescriptionKey { get { return "monster." + Id + ".desc"; } }

        /// <summary>지금 서식지·시간대·날씨에 나올 수 있는지.</summary>
        public bool CanAppear(HabitatId habitat, TimeSlot time, Weather weather)
        {
            if (IsFierce) return false;
            if (System.Array.IndexOf(Habitats, habitat) < 0) return false;
            if (Times.Length > 0 && System.Array.IndexOf(Times, time) < 0) return false;
            if (Weathers.Length > 0 && System.Array.IndexOf(Weathers, weather) < 0) return false;
            return true;
        }
    }

    /// <summary>첫 버전 괴물 목록. 웹 시험판 3의 값을 그대로 옮겼다.</summary>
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
                Spec("bird", new[] { HabitatId.Glade, HabitatId.Spring }, new[] { TimeSlot.Morning }, new[] { Weather.Sun }, Instrument.Flute, Mood.Curious, 7, 7, 2, 6, 4, CompanionAbility.Slow),
                Spec("bear", new[] { HabitatId.Spring }, new[] { TimeSlot.Day }, null, Instrument.Drum, Mood.Anxious, 8, 16, 4, 2, 6),
                Spec("toad", new[] { HabitatId.Swamp }, null, new[] { Weather.Rain }, Instrument.Drum, Mood.Curious, 7, 11, 3, 3, 5, CompanionAbility.Swamp),
                Spec("bat", new[] { HabitatId.Cave }, new[] { TimeSlot.Night }, null, Instrument.Flute, Mood.Anxious, 7, 8, 2, 5, 4, CompanionAbility.Clue),
                Spec("turtle", new[] { HabitatId.Swamp }, new[] { TimeSlot.Morning }, new[] { Weather.Fog }, Instrument.Harp, Mood.Anxious, 9, 18, 2, 1, 9, CompanionAbility.Calm),
                Spec("deer", new[] { HabitatId.Spring }, new[] { TimeSlot.Night }, new[] { Weather.Sun }, Instrument.Harp, Mood.Curious, 10, 12, 3, 6, 14, CompanionAbility.Slow),
                Spec("wolf", new[] { HabitatId.Cave }, new[] { TimeSlot.Evening, TimeSlot.Night }, new[] { Weather.Fog }, Instrument.Drum, Mood.Anxious, 10, 16, 6, 5, 16),
                Spec("boar", null, null, null, Instrument.Drum, Mood.Angry, 8, 20, 5, 3, 7),
                Spec("snake", null, null, null, Instrument.Flute, Mood.Angry, 8, 13, 5, 5, 7),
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
            return map;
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
