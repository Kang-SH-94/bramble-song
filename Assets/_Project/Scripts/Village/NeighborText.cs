// 역할: 이웃 이름과 이웃의 한마디(NeighborLine)를 번역표 글로 바꾼다.
// 붙이는 곳: 없음 (정적 도구). VillageScreen이 말을 걸 때 한 번 부른다(매 프레임 부르지 않는다).
// 자리표시 약속(NeighborLine 설명과 같다): {0} 괴물 이름, {1} 사는 서식지, {2} 좋아하는 악기, {3} 숫자, {4} 나오는 때(날씨 또는 시간대), {5} 두 번째 괴물 이름.
using BrambleSong.Logic;

namespace BrambleSong.Village
{
    public static class NeighborText
    {
        /// <summary>"목수 보리"처럼 일과 이름. 의뢰 카드의 의뢰인 이름과 같은 키를 쓴다.</summary>
        public static string Name(NeighborId id)
        {
            string ko = id == NeighborId.Bori ? "목수 보리" : id == NeighborId.Miru ? "약초꾼 미루" : id == NeighborId.Daon ? "꼬마 다온" : "우체부 소소";
            return VillageText.Get("request.giver." + (int)id, ko);
        }

        public static string Format(NeighborLine line)
        {
            string monster = "", habitats = "", instrument = "", when = "";
            var spec = string.IsNullOrEmpty(line.Monster) ? null : MonsterCatalog.Get(line.Monster);
            if (spec != null)
            {
                monster = VillageText.MonsterName(spec.Id);
                var places = new string[spec.Habitats.Length];
                for (int i = 0; i < places.Length; i++) places[i] = HintText.HabitatName(spec.Habitats[i]);
                habitats = HintText.JoinOr(places);
                instrument = VillageText.InstrumentName(spec.LikedInstrument);
                when = spec.Weathers.Length > 0 ? HintText.Weathers(spec.Weathers) : HintText.Times(spec.Times);
            }
            if (line.Habitat.HasValue) habitats = HintText.HabitatName(line.Habitat.Value);
            string monster2 = string.IsNullOrEmpty(line.Monster2) ? "" : VillageText.MonsterName(line.Monster2);
            return VillageText.Format(line.Key, line.Key, monster, habitats, instrument, line.Number, when, monster2);
        }
    }
}
