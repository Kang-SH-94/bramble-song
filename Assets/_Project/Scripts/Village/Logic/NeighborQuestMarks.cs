// 역할: 새 퀘스트 이야기가 기다리는 이웃을 가려낸다. 모든 퀘스트가 이 한곳을 거쳐 같은 머리 위 표시(금빛 말풍선 느낌표)를 쓴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 표시를 그릴지 묻고, NeighborRules.Line이 그 이야기를 가장 먼저 말하게 한다.
// 왜(사용자 결정 12-23): 퀘스트가 생긴 이웃을 멀리서도 알아보게. 말을 걸어 보기 전에는 새 이야기가 있는지 알 길이 없었다.
// 지킬 것: "말을 걸면 들었다고 적히는" 이야기만 넣는다. 되새기는 말까지 넣으면 말을 걸어도 느낌표가 꺼지지 않는다(NeighborQuestMarkTests가 본다).
// 새 이웃 퀘스트를 만들면 NewsKey에 한 줄을 더한다.
namespace BrambleSong.Logic
{
    public static class NeighborQuestMarks
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 표시만 사라진다. 새 이야기를 먼저 말하는 순서는 그대로다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>이 이웃 머리 위에 표시를 띄울지.</summary>
        public static bool ShowOver(SaveData save, NeighborId id)
        {
            if (!Enabled || save == null) return false;
            bool first;
            if (NaraeSongRules.NeighborLineKey(save, id, out first) != null && first) return true;
            HabitatId? habitat;
            return NewsKey(save, id, out habitat) != null;
        }

        /// <summary>소소 머리 위에 띄울지: 말을 걸면 "부치지 못한 편지"가 이어지는 때(정류장·창가·우체통 앞에 서 있을 때도).</summary>
        public static bool ShowOverSoso(SaveData save, TimeSlot time)
        {
            return Enabled && UnsentLetterRules.TalkScene(save, time) != LetterScene.None;
        }

        /// <summary>나래 머리 위에 띄울지: 말을 걸면 마지막 무대 장면이 처음 열리는 저녁과 밤.</summary>
        public static bool ShowOverNarae(SaveData save, TimeSlot time)
        {
            return Enabled && NaraeSongRules.SceneReady(save, time);
        }

        /// <summary>아직 못 들은 새 이야기의 번역 키(폭풍매·별빛 숲). 없으면 null. 나래 이야기는 NeighborRules.Line이 이보다 먼저 본다.</summary>
        public static string NewsKey(SaveData save, NeighborId id, out HabitatId? habitat)
        {
            habitat = null;
            if (id == NeighborId.Soso && StormQuestRules.Stage(save) == StormStage.Rumor)
            {
                bool first;
                habitat = StormQuestRules.LineHabitat(save);
                return StormQuestRules.SosoLine(save, out first);
            }
            if (id == NeighborId.Miru)
            {
                bool first;
                string star = StarGroveRules.MiruLine(save, out first);
                if (first) return star;
            }
            return null;
        }
    }
}
