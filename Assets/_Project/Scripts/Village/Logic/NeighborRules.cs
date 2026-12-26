// 역할: 마을 이웃 넷(목수 보리, 약초꾼 미루, 꼬마 다온, 우체부 소소)이 서 있는 자리와, 말을 걸면 할 말을 고르는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 이웃 그림을 놓고, E로 말을 걸면 Line을 불러 말풍선을 띄운다.
// 왜: 마을이 건물만 있어 조용했다. 의뢰를 내는 이웃이 실제로 서 있고, 말을 걸면 지금 할 만한 일
//     (못 만난 괴물이 나오는 곳, 목장 괴물이 좋아하는 악기, 상인이 오는 날, 지을 건물)을 알려 줘서 다음 목표를 찾게 돕는다.
// 참고: Stardew Valley·Animal Crossing 주민(날마다 바뀌는 한마디 + 쓸모 있는 귀띔), Ooblets 마을 사람.
//       사연: Stardew Valley 하트 이벤트처럼 친해질수록(♥1·3·5) 마을이 쇠락한 사연이 하나씩 열린다(docs/story.md).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>이웃. 의뢰를 내는 사람 번호(request.giver.N)와 같다. 끝에만 추가한다.</summary>
    public enum NeighborId { Bori = 0, Miru = 1, Daon = 2, Soso = 3 }

    /// <summary>
    /// 이웃의 한마디. Key는 번역표 키, 나머지는 글 안 자리표시 값:
    /// {0} 괴물 이름(Monster), {1} 그 괴물이 사는 서식지, {2} 그 괴물이 좋아하는 악기, {3} 숫자(Number), {4} 그 괴물이 나오는 때, {5} 두 번째 괴물 이름(Monster2).
    /// </summary>
    public struct NeighborLine
    {
        public string Key;
        public string Monster;
        /// <summary>두 번째 괴물(특별 궁합 짝 귀띔). 없으면 null.</summary>
        public string Monster2;
        public int Number;
        /// <summary>괴물 없이 서식지만 말할 때 {1}에 넣을 서식지(폭풍 소식). 없으면 null.</summary>
        public HabitatId? Habitat;
        /// <summary>사연이면 몇 번째 사연(0~2), 아니면 -1. 화면이 말한 뒤 MarkStoryHeard로 "들었음"을 적는다.</summary>
        public int StoryPart;
    }

    public static class NeighborRules
    {
        public const int Count = 4;

        /// <summary>
        /// 서 있는 자리(타일, 발밑). 길·문 앞을 막지 않고, 각자 일과 이어진 곳 옆에 선다:
        /// 목수 보리는 자기 집안이 지은 무대 옆, 약초꾼 미루는 약초밭 옆, 꼬마 다온은 윗마을 큰 나무 아래 놀이터, 우체부 소소는 광장 게시판 옆.
        /// </summary>
        public static void PositionOf(NeighborId id, out float x, out float y)
        {
            switch (id)
            {
                // 12-22 사용자: 이웃을 알맞은 자리에. 건물 뒤나 나무에 가리지 않고, 문 앞·길 한가운데를 막지 않게 고른 자리.
                case NeighborId.Bori: x = 0.1f; y = -1.9f; return;
                case NeighborId.Miru: x = -20.6f; y = 3.3f; return;
                case NeighborId.Daon: x = -13.4f; y = 5.7f; return;
                default: x = -10.3f; y = -3.5f; return;
            }
        }

        /// <summary>몸이 막는 반지름(타일). 사람은 지나갈 수 없지만 좁은 길을 막지 않게 작게.</summary>
        public const float BodyRadius = 0.3f;

        /// <summary>
        /// 말을 걸 때 할 말. 먼저 지금 쓸모 있는 귀띔들을 모으고, 뒤에 그 이웃만의 한마디 둘을 붙인다.
        /// talk(오늘 이 이웃에게 말 건 횟수)로 차례로 돌아가며 말한다: 첫마디는 늘 가장 쓸모 있는 귀띔.
        /// </summary>
        public static NeighborLine Line(SaveData save, NeighborId id, int talk)
        {
            var lines = new List<NeighborLine>(4);
            // 새로 열린 사연이 있으면 귀띔보다 먼저 한 번 말한다(듣고 나면 다시 하지 않는다).
            int story = NextStory(save, id);
            if (story >= 0) return new NeighborLine { Key = StoryKey(id, story), StoryPart = story };
            // 나래 이야기(NaraeSongRules)의 새 소식(소문·관객이 되겠다는 말)은 오늘 몇 번째 말이든 바로 한 번 한다: 차례를 기다리다 못 듣는 일이 없게.
            // 되새기는 말은 다른 귀띔 뒤에 둔다.
            bool naraeFirst;
            string narae = NaraeSongRules.NeighborLineKey(save, id, out naraeFirst);
            var naraeLine = new NeighborLine { Key = narae, Habitat = NaraeSongRules.HillHabitat, StoryPart = -1 };
            if (naraeFirst) return naraeLine;
            // 머리 위 느낌표(NeighborQuestMarks)를 보고 온 사람에게는 오늘 몇 번째 말이든 그 이야기부터 한다: 딴말이 먼저 나오면 느낌표가 왜 떴는지 알 수 없다.
            HabitatId? newsHabitat;
            string news = NeighborQuestMarks.NewsKey(save, id, out newsHabitat);
            if (news != null) return new NeighborLine { Key = news, Habitat = newsHabitat, StoryPart = -1 };
            switch (id)
            {
                case NeighborId.Bori: BoriHints(save, lines); break;
                case NeighborId.Miru: MiruHints(save, lines); break;
                case NeighborId.Daon: DaonHints(save, lines); break;
                default: SosoHints(save, lines); break;
            }
            if (narae != null) lines.Add(naraeLine);
            // 이웃만의 한마디 둘(날마다 앞뒤가 바뀐다).
            string name = id.ToString().ToLowerInvariant();
            int a = save.Day % 2;
            lines.Add(new NeighborLine { Key = "neighbor." + name + ".chat." + a, StoryPart = -1 });
            lines.Add(new NeighborLine { Key = "neighbor." + name + ".chat." + (1 - a), StoryPart = -1 });
            if (talk < 0) talk = 0;
            return lines[talk % lines.Count];
        }

        // 목수: 지을 건물, 북·하프 재료.
        private static void BoriHints(SaveData save, List<NeighborLine> lines)
        {
            if (save.LevelOf(BuildingId.Workshop) <= 0)
                lines.Add(new NeighborLine { Key = "neighbor.bori.build_workshop", StoryPart = -1 });
            // 하프가 먼저(공방 1), 북이 나중(공방 2) — BuildingRules.WorkshopLevelFor.
            else if (!save.OwnedInstruments.Contains(Instrument.Harp))
                lines.Add(new NeighborLine { Key = "neighbor.bori.harp", StoryPart = -1 });
            else if (!save.OwnedInstruments.Contains(Instrument.Drum))
                lines.Add(new NeighborLine { Key = "neighbor.bori.drum", Number = BuildingRules.WorkshopLevelFor(Instrument.Drum), StoryPart = -1 });
            if (save.LevelOf(BuildingId.Nursery) <= 0)
                lines.Add(new NeighborLine { Key = "neighbor.bori.build_nursery", StoryPart = -1 });
        }

        // 약초꾼: 아직 못 만난 괴물이 어디, 언제 나오는지.
        private static void MiruHints(SaveData save, List<NeighborLine> lines)
        {
            string id = UnmetSpecies(save);
            if (id != null) lines.Add(new NeighborLine { Key = RumorKey(MonsterCatalog.Get(id)), Monster = id, StoryPart = -1 });
            else lines.Add(new NeighborLine { Key = FriendshipRules.MiruTellsRare(save) ? "neighbor.miru.all_met_rare" : "neighbor.miru.all_met", StoryPart = -1 });
            // 별빛 숲 서브 이야기(할머니 기록): 새 소식(처음 하는 귀띔, 별 조각을 본 뒤의 전설)이면 맨 앞, 아니면 뒤에.
            bool first;
            string star = StarGroveRules.MiruLine(save, out first);
            if (star != null)
            {
                var line = new NeighborLine { Key = star, StoryPart = -1 };
                if (first) lines.Insert(0, line);
                else lines.Add(line);
            }
        }

        // 꼬마: 목장 괴물 하나가 좋아하는 악기(저녁 연주를 고르는 데 쓴다).
        private static void DaonHints(SaveData save, List<NeighborLine> lines)
        {
            if (save.Ranch.Count == 0)
            {
                lines.Add(new NeighborLine { Key = "neighbor.daon.empty", StoryPart = -1 });
                return;
            }
            // 특별 궁합 짝 귀띔(다온은 목장 앞에 서 있어 라비들끼리 흥얼거리는 걸 듣는다). 가장 쓸모 있는 귀띔이라 먼저.
            string owned, missing;
            var special = BandSongUnlocks.ClueForRanch(save, out owned, out missing);
            if (special != null)
            {
                if (missing == null)
                    lines.Add(new NeighborLine { Key = "neighbor.daon.special_both", Monster = owned, Monster2 = BandSongUnlocks.PartnerOf(special, owned), StoryPart = -1 });
                else
                    lines.Add(new NeighborLine { Key = "neighbor.daon.special_one", Monster = owned, Monster2 = missing, StoryPart = -1 });
            }
            // 저녁 연주를 권하는 말이라 오늘 이미 연주해 줬으면 하지 않는다.
            if (SerenadeRules.PlayedToday(save)) return;
            var m = save.Ranch[save.Day % save.Ranch.Count];
            lines.Add(new NeighborLine { Key = "neighbor.daon.likes", Monster = m.SpeciesId, StoryPart = -1 });
        }

        // 우체부: 상인이 오는 날, 끝낼 수 있는 의뢰.
        private static void SosoHints(SaveData save, List<NeighborLine> lines)
        {
            int ready = 0;
            foreach (var r in save.Requests) if (RequestRules.CanComplete(save, r)) ready++;
            // 폭풍매 퀘스트(StormQuestRules): 새 소식이면 맨 앞, 되새김이면 다른 귀띔 뒤.
            bool stormFirst;
            string storm = StormQuestRules.SosoLine(save, out stormFirst);
            var stormLine = new NeighborLine { Key = storm, Habitat = StormQuestRules.LineHabitat(save), Number = System.Math.Max(0, StormQuestRules.DaysToStorm(save)), StoryPart = -1 };
            if (storm != null && stormFirst) lines.Add(stormLine);
            if (ready > 0) lines.Add(new NeighborLine { Key = "neighbor.soso.ready", Number = ready, StoryPart = -1 });
            if (PeddlerRules.ShouldAnnounce(save)) lines.Add(new NeighborLine { Key = "neighbor.soso.peddler_here", StoryPart = -1 });
            // 오늘 이미 만났으면 그다음에 오는 날을 알려 준다.
            else lines.Add(new NeighborLine { Key = "neighbor.soso.peddler_next", Number = PeddlerRules.NextVisit(PeddlerRules.VisitedToday(save) ? save.Day + 1 : save.Day), StoryPart = -1 });
            if (storm != null && !stormFirst) lines.Add(stormLine);
        }

        /// <summary>사연이 열리는 마음(♥) 수. 사연 0·1·2가 차례로 ♥1·3·5에 열린다(선물 ♥3·6·9와 엇갈려 친해지는 내내 무언가가 생긴다).</summary>
        public static readonly int[] StoryHearts = { 1, 3, 5 };

        public static string StoryKey(NeighborId id, int part)
        {
            return "neighbor." + id.ToString().ToLowerInvariant() + ".story." + part;
        }

        /// <summary>저장 번호: 이웃 번호 × 사연 수 + 사연 번호.</summary>
        private static int StoryIndex(NeighborId id, int part)
        {
            return (int)id * StoryHearts.Length + part;
        }

        public static bool StoryHeard(SaveData save, NeighborId id, int part)
        {
            return save.HeardNeighborStories != null && save.HeardNeighborStories.Contains(StoryIndex(id, part));
        }

        /// <summary>열렸지만 아직 안 들은 사연 중 가장 앞 번호. 없으면 -1. 사연은 순서대로 듣는다(앞을 안 들었으면 뒤는 기다린다).</summary>
        public static int NextStory(SaveData save, NeighborId id)
        {
            int hearts = FriendshipRules.Hearts(save, id);
            for (int part = 0; part < StoryHearts.Length; part++)
            {
                if (hearts < StoryHearts[part]) return -1;
                if (!StoryHeard(save, id, part)) return part;
            }
            return -1;
        }

        /// <summary>다음 사연이 열릴 때까지 더 끝낼 의뢰 수. 들을 사연이 이미 있거나 모두 열렸으면 0.</summary>
        public static int LeftToStory(SaveData save, NeighborId id)
        {
            int hearts = FriendshipRules.Hearts(save, id);
            foreach (int need in StoryHearts) if (hearts < need) return NextStory(save, id) >= 0 ? 0 : need - hearts;
            return 0;
        }

        /// <summary>사연을 말했으면 "들었음"을 적는다. 사연이 아니면 아무것도 안 한다. 적었으면 true(저장할 때).</summary>
        public static bool MarkStoryHeard(SaveData save, NeighborId id, NeighborLine line)
        {
            if (line.StoryPart < 0 || StoryHeard(save, id, line.StoryPart)) return false;
            if (save.HeardNeighborStories == null) save.HeardNeighborStories = new List<int>();
            save.HeardNeighborStories.Add(StoryIndex(id, line.StoryPart));
            return true;
        }

        /// <summary>
        /// 소문 글 키: 날씨 조건이 있으면 날씨(더 드문 조건), 아니면 시간대, 둘 다 없으면 "언제든".
        /// 화면은 {4} 자리에 rumor_weather면 날씨 이름, rumor_time이면 시간대 이름을 넣는다.
        /// </summary>
        public static string RumorKey(MonsterSpec spec)
        {
            if (spec.Weathers.Length > 0) return "neighbor.miru.rumor_weather";
            if (spec.Times.Length > 0) return "neighbor.miru.rumor_time";
            return "neighbor.miru.rumor_any";
        }

        /// <summary>
        /// 아직 친해지지 않은 괴물 하나(날마다 바뀐다). 사나운 괴물은 빼고, 드문 괴물은 미루와 친해진 뒤에만(쉬운 목표부터).
        /// Dictionary 순서에 기대지 않게 이름순으로 정렬한다. 모두 만났으면 null.
        /// </summary>
        public static string UnmetSpecies(SaveData save)
        {
            bool rare = FriendshipRules.MiruTellsRare(save);
            var pool = new List<string>();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                // 사나운 괴물은 늘 빼고, 드문 괴물(전설 포함)은 미루와 친해진 뒤에만 알려 준다(FriendshipRules).
                if (spec.IsFierce || spec.Habitats.Length == 0) continue;
                if (spec.IsRare && !rare) continue;
                bool met = false;
                foreach (var d in save.Dex) if (d.SpeciesId == spec.Id && d.Caught) { met = true; break; }
                if (!met) pool.Add(spec.Id);
            }
            if (pool.Count == 0) return null;
            pool.Sort(string.CompareOrdinal);
            return pool[save.Day % pool.Count];
        }
    }
}
