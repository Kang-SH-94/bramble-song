// 역할: 퀘스트 상태(QuestStatus)를 화면 글로 바꾼다. 수첩 창과 화면 구석 칸이 같은 글을 쓰게 한곳에 둔다.
// 붙이는 곳: 없음 (정적 도구). 글자를 새로 만드니 내용이 바뀔 때만 부른다.
using BrambleSong.Localization;
using BrambleSong.Logic;

namespace BrambleSong
{
    public static class QuestText
    {
        /// <summary>지금 할 일 한 줄. 자리표시는 QuestStatus.TodoKey 설명과 같다.</summary>
        public static string Todo(QuestStatus q)
        {
            return Loc.Format(q.TodoKey, Place(q), q.Count, q.Need);
        }

        /// <summary>
        /// 할 일에 "언제 가면 되는지" 한 줄을 붙인다(저녁·밤에만 되는 일). 없으면 할 일 그대로.
        /// inHabitat이면 "자고 내일"은 붙이지 않는다: 지금이 바로 그 밤일 수 있다.
        /// </summary>
        public static string TodoWithTime(SaveData save, QuestStatus q, int nextSlot, bool inHabitat)
        {
            string todo = Todo(q);
            string dusk = DuskLine(save, q, nextSlot, inHabitat);
            if (dusk != null) return todo + "\n" + dusk;
            if (q.Id != NaraeSongRules.QuestId) return todo;
            switch (NaraeNightRules.Hint(save, nextSlot))
            {
                case NightHint.Later: return todo + "\n" + Loc.Format("quest.narae.time.later", NaraeNightRules.TripsBeforeNight(nextSlot));
                case NightHint.Next: return todo + "\n" + Loc.Get("quest.narae.time.next");
                case NightHint.Tomorrow: return inHabitat ? todo : todo + "\n" + Loc.Get("quest.narae.time.tomorrow");
                default: return todo;
            }
        }

        /// <summary>저녁에 마을에서 만나기로 한 일이면 "몇 번 더 다녀오면 저녁"이나 "지금 만날 수 있음" 한 줄. 그런 일이 아니면 null.</summary>
        private static string DuskLine(SaveData save, QuestStatus q, int nextSlot, bool inHabitat)
        {
            if (q.Done || q.Id != DuskPromiseRules.QuestIdOf(DuskPromiseRules.Pending(save))) return null;
            int trips = DuskPromiseRules.TripsBeforeDusk(nextSlot);
            if (trips > 0) return Loc.Format(!inHabitat && CabinRestRules.Enabled ? "quest.dusk.later_rest" : "quest.dusk.later", trips); // 마을에서는 오두막에서 저녁까지 쉴 수도 있다
            return Loc.Get(inHabitat ? "quest.dusk.home" : "quest.dusk.now");
        }

        /// <summary>이웃이 들려준 말. 자리표시는 이웃 말(NeighborText)과 같은 자리: {1} 서식지, {3} 숫자. 들은 말이 없으면 null.</summary>
        public static string Rumor(SaveData save, QuestStatus q)
        {
            string key = StoryJournalRules.RumorKey(save, q);
            return key == null ? null : Loc.Format(key, string.Empty, Place(q), string.Empty, q.Count);
        }

        private static string Place(QuestStatus q)
        {
            return q.Habitat.HasValue ? HintText.HabitatName(q.Habitat.Value) : string.Empty;
        }
    }
}
