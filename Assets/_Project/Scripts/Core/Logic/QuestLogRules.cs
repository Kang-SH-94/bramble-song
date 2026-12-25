// 역할: 여러 날 이어지는 퀘스트의 진행(단계, 지금 할 일, 모은 개수, 끝남)을 화면과 떼어 한곳에서 읽게 한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 저장 값에서 그때그때 계산하고 아무것도 바꾸지 않는다. 퀘스트를 보여 줄 화면이 List를 부른다.
// 왜: 퀘스트마다 진행을 아는 곳이 달라(이웃 말, 공방 카드, 서식지) 화면이 규칙을 베끼면 서로 어긋난다.
//     새 퀘스트는 자기 규칙 파일에 Status 함수를 만들고 아래 List에 한 줄 더한다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>퀘스트 하나의 지금 상태.</summary>
    public struct QuestStatus
    {
        /// <summary>퀘스트 번호 글자("storm"). 저장에 쓰지 않는다.</summary>
        public string Id;
        public string TitleKey;
        /// <summary>지금 할 일의 번역 키. 글의 {0} = 서식지 이름(Habitat), {1} = Count, {2} = Need.</summary>
        public string TodoKey;
        /// <summary>지금 단계(1부터)와 전체 단계 수.</summary>
        public int Step, StepCount;
        /// <summary>지금 가야 할 서식지. 정해지지 않았으면 null.</summary>
        public HabitatId? Habitat;
        /// <summary>모은 수와 필요한 수. 모으는 단계가 아니면 Need가 0. 기다리는 단계면 Count가 남은 날.</summary>
        public int Count, Need;
        public bool Done;
    }

    public static class QuestLogRules
    {
        /// <summary>시작했거나 끝낸 퀘스트를 담는다. 아직 모르는 퀘스트는 넣지 않는다(미리 알려 주지 않게).</summary>
        public static void List(SaveData save, List<QuestStatus> result)
        {
            result.Clear();
            QuestStatus q;
            if (StormQuestRules.Status(save, out q)) result.Add(q);
            if (StarGroveRules.Status(save, out q)) result.Add(q);
            if (NaraeSongRules.Status(save, out q)) result.Add(q);
            if (UnsentLetterRules.Status(save, out q)) result.Add(q);
        }
    }
}
