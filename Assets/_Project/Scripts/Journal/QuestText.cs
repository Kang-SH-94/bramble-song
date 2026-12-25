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
