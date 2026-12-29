// 역할: 라비 속성(풀·물·이끼·흙·바람·전기·바다·별)의 표와 규칙. 종마다 속성, 지역마다 속성, 보스전 "풀어 주기 고리", 속성이 좋아하는 가락 토막.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 기획서 docs/game-design.md "속성과 지역"이 원본이다.
// 속성은 싸움 상성표가 아니다: 소리·재료·동료 일·보스 장막 풀기에만 쓴다(포켓몬처럼 보이지 않게).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>라비 속성. 저장·표에 들어가므로 숫자를 직접 적고 끝에만 더한다(작업 규칙 9번).</summary>
    public enum LabiElement { Leaf = 0, Water = 1, Moss = 2, Earth = 3, Wind = 4, Electric = 5, Sea = 6, Star = 7 }

    /// <summary>우두머리가 두르는 속성 장막. 속성마다 하나(ElementRules.VeilOf).</summary>
    public enum ElementVeil { Pollen = 0, Spray = 1, Fog = 2, Thorns = 3, Gust = 4, Static = 5, Waves = 6, Dark = 7 }

    public static class ElementRules
    {
        /// <summary>
        /// 기능 스위치: 속성을 게임 화면·규칙에 쓸지. 아직 쓰는 곳을 붙이는 중이라 꺼 둔다.
        /// 꺼져 있어도 표(ElementOf 등)는 읽을 수 있다.
        /// </summary>
        public const bool Enabled = false;

        /// <summary>속성 수(배열 크기).</summary>
        public const int Count = (int)LabiElement.Star + 1;

        /// <summary>
        /// 종 Id → 속성. 지금 31종은 이름과 사는 곳에 맞췄다(기획서 표와 같아야 한다, 테스트 ElementTests).
        /// 표에 없는 종은 사는 첫 지역의 속성을 따른다(ElementOf).
        /// </summary>
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static Dictionary<string, LabiElement> table;

        private static Dictionary<string, LabiElement> Table
        {
            get
            {
                if (table != null) return table;
                var t = new Dictionary<string, LabiElement>();
                Put(t, LabiElement.Leaf, "mouse", "fox", "squirrel", "butterfly", "bear", "snake", "songbird");
                Put(t, LabiElement.Water, "snail", "otter", "carp", "croc");
                Put(t, LabiElement.Moss, "toad", "turtle", "moth", "sheep", "hedgehog", "owl");
                Put(t, LabiElement.Earth, "bat", "mole", "wolf", "crab", "raccoon", "lizard", "newt", "boar");
                Put(t, LabiElement.Wind, "bird", "hawk", "bison");
                Put(t, LabiElement.Star, "deer", "rabbit", "panther");
                Put(t, LabiElement.Electric, "wisp");
                // 흔적 우두머리: 사는 서식지 속성(빈터 풀, 샘가 물, 늪 이끼, 동굴 흙)
                Put(t, LabiElement.Leaf, "flowerbadger");
                Put(t, LabiElement.Water, "mistheron");
                Put(t, LabiElement.Moss, "mooncatfish");
                Put(t, LabiElement.Earth, "crystalpangolin");
                // 별빛 숲 라비(12-20): 별라비 10종 + 손님 3종(망원경카멜레온 전기, 꿈나무늘보 이끼, 운석코뿔소 흙)
                Put(t, LabiElement.Star, "ladybug", "starcat", "kiwi", "cometbird", "tapir", "scorpion", "elk", "skymanta", "ursa", "galaxyturtle");
                Put(t, LabiElement.Electric, "chameleon");
                Put(t, LabiElement.Moss, "sloth");
                Put(t, LabiElement.Earth, "rhino");
                // 동물이 아닌 라비(12-28): 바람에 실려 다니는 홀씨와 메아리는 바람, 물가 버들은 물
                Put(t, LabiElement.Wind, "dandelion", "echoling");
                Put(t, LabiElement.Water, "catkin");
                Put(t, LabiElement.Moss, "mushtrio");
                Put(t, LabiElement.Earth, "geode");
                Put(t, LabiElement.Star, "konpeito");
                Put(t, LabiElement.Electric, "crackle");
                table = t;
                return table;
            }
        }

        private static void Put(Dictionary<string, LabiElement> t, LabiElement e, params string[] ids)
        {
            foreach (var id in ids) t[id] = e;
        }

        /// <summary>종 Id의 속성. 표에 없으면 사는 첫 지역의 속성, 지역도 없으면 풀.</summary>
        public static LabiElement ElementOf(string speciesId)
        {
            LabiElement e;
            if (speciesId != null && Table.TryGetValue(speciesId, out e)) return e;
            var spec = speciesId == null ? null : MonsterCatalog.Get(speciesId);
            if (spec != null && spec.Habitats.Length > 0) return OfHabitat(spec.Habitats[0]);
            return LabiElement.Leaf;
        }

        /// <summary>표에 직접 적힌 종인지(테스트·도구용).</summary>
        public static bool IsListed(string speciesId)
        {
            return speciesId != null && Table.ContainsKey(speciesId);
        }

        /// <summary>지역(서식지)이 맡은 속성. 새 지역 넷(바람·전기·바다·별)은 HabitatId가 생기면 여기에 더한다.</summary>
        public static LabiElement OfHabitat(HabitatId habitat)
        {
            switch (habitat)
            {
                case HabitatId.Spring: return LabiElement.Water;
                case HabitatId.Swamp: return LabiElement.Moss;
                case HabitatId.Cave: return LabiElement.Earth;
                default: return LabiElement.Leaf;
            }
        }

        /// <summary>
        /// 이 속성의 우두머리 장막을 풀어 주는 속성. 고리: 바람→이끼→물→흙→전기→별→바다→풀→바람
        /// (바람은 안개를 걷고, 이끼는 물보라를 머금고, 물은 가시를 무르게 하고, 흙은 전기를 땅으로 흘리고,
        /// 전기는 어둠을 밝히고, 달(별)은 물결을 잠재우고, 바다는 꽃가루를 씻고, 나무(풀)는 돌풍을 막는다).
        /// </summary>
        public static LabiElement ClearedBy(LabiElement veilOwner)
        {
            switch (veilOwner)
            {
                case LabiElement.Moss: return LabiElement.Wind;
                case LabiElement.Water: return LabiElement.Moss;
                case LabiElement.Earth: return LabiElement.Water;
                case LabiElement.Electric: return LabiElement.Earth;
                case LabiElement.Star: return LabiElement.Electric;
                case LabiElement.Sea: return LabiElement.Star;
                case LabiElement.Leaf: return LabiElement.Sea;
                default: return LabiElement.Leaf; // Wind
            }
        }

        /// <summary>동료 속성이 우두머리 속성의 장막을 풀 수 있는지.</summary>
        public static bool Clears(LabiElement companion, LabiElement bossElement)
        {
            return ClearedBy(bossElement) == companion;
        }

        /// <summary>속성마다 우두머리가 두르는 장막. 지금 네 지역은 빈터 꽃가루·샘가 물보라·늪 안개·동굴 가시.</summary>
        public static ElementVeil VeilOf(LabiElement e)
        {
            return (ElementVeil)(int)e; // 두 enum의 숫자 순서를 같게 두었다(테스트 VeilOrderMatchesElements)
        }

        /// <summary>
        /// 속성이 좋아하는 가락 토막(악기 1등급 네 토막 안에서). 테이밍 대답에 섞으면 편안함이 조금 더 오른다.
        /// 풀·전기 = 통통 튀는 가락, 물·바다 = 포근한 화음, 이끼·흙 = 내려오는 가락, 바람·별 = 반짝이는 떨림.
        /// </summary>
        public static PhraseKind FavoritePhrase(LabiElement e)
        {
            switch (e)
            {
                case LabiElement.Water:
                case LabiElement.Sea: return PhraseKind.Swell;
                case LabiElement.Moss:
                case LabiElement.Earth: return PhraseKind.Fall;
                case LabiElement.Wind:
                case LabiElement.Star: return PhraseKind.Trill;
                default: return PhraseKind.Bounce;
            }
        }

        /// <summary>테이밍 빈 박에 그 라비 속성이 좋아하는 가락을 불면 더하는 "좋아함" 무게(기분 취향 좋아함 하나의 절반).</summary>
        public const double FavoriteLikeWeight = 0.5;

        /// <summary>
        /// 테이밍 빈 박 가락이 라비 속성의 좋아하는 가락이면 더할 "좋아함" 무게, 아니면 0.
        /// 기능 스위치와 상관없는 계산이라 테스트할 수 있다. 부르는 쪽(CalmSession)이 Enabled를 본다.
        /// </summary>
        public static double FavoriteBonus(LabiElement e, PhraseKind kind)
        {
            return FavoritePhrase(e) == kind ? FavoriteLikeWeight : 0;
        }

        /// <summary>동료가 우두머리(그 서식지 속성)의 장막을 풀 수 있는지. 동료가 없으면 false.</summary>
        public static bool CompanionClearsHabitat(string companionId, HabitatId habitat)
        {
            return !string.IsNullOrEmpty(companionId) && Clears(ElementOf(companionId), OfHabitat(habitat));
        }

        /// <summary>동료가 자기 속성 지역에 가면 능력이 한 단계 세지는지(고향 효과).</summary>
        public static bool IsHome(string companionId, HabitatId habitat)
        {
            return ElementOf(companionId) == OfHabitat(habitat);
        }

        // 번역표 키는 OnGUI에서 쓰이므로 미리 만들어 둔다(매 프레임 문자열 합치기 금지).
        [NoAutoStaticsCleanup] // 바뀌지 않는 키 표
        private static readonly string[] NameKeys =
        {
            "element.leaf.name", "element.water.name", "element.moss.name", "element.earth.name",
            "element.wind.name", "element.electric.name", "element.sea.name", "element.star.name",
        };

        /// <summary>속성 이름 번역 키.</summary>
        public static string NameKey(LabiElement e)
        {
            int i = (int)e;
            return i >= 0 && i < NameKeys.Length ? NameKeys[i] : NameKeys[0];
        }
    }
}
