// 역할: "도움말 다시 보기" 목록. 지금까지 본 설명 카드(환영 카드 + 한 번 카드)를 뜬 차례(표 순서)대로 돌려준다.
// 붙이는 곳: 없음 (엔진 없는 규칙). HelpBookScreen이 읽어 목록을 그리고, 고르면 그 카드를 다시 띄운다. 검사: TutorialHelpBookTests.
// 왜: 카드를 Enter로 실수로 넘기면 다시 볼 길이 없어 무엇을 해야 하는지 몰랐다(사용자 테스트 12-20 "어디서든 튜토리얼을 다시 볼 수 있어야").
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class TutorialHelpBook
    {
        public struct Entry
        {
            public string TextKey;   // 카드 글 키(첫 장). 여러 장 카드는 TutorialPages가 나머지 장을 찾는다.
            public string KeyAction; // 카드 글 {0}에 넣을 키 행동
            public string NameKey;   // 목록에 보일 이름 글 키(help.name.<카드 끝 이름>)
        }

        /// <summary>카드 글 키 → 목록 이름 글 키. "tutorial.once.herd" → "help.name.herd".</summary>
        public static string NameKey(string textKey)
        {
            if (string.IsNullOrEmpty(textKey)) return null;
            int dot = textKey.LastIndexOf('.');
            return "help.name." + (dot >= 0 ? textKey.Substring(dot + 1) : textKey);
        }

        /// <summary>본 카드 목록. 환영 카드는 그 단계를 지났으면(건너뛰기 포함) 본 것으로 친다. 목록을 열 때 한 번만 부른다.</summary>
        public static List<Entry> Seen(TutorialData data)
        {
            var list = new List<Entry>();
            if (data == null) return list;
            if (data.Stage > TutorialStage.Welcome) Add(list, TutorialFlow.StageCardFor(TutorialStage.Welcome));
            var flow = new TutorialFlow(data);
            foreach (TutorialOnce once in Enum.GetValues(typeof(TutorialOnce)))
            {
                if (once == TutorialOnce.None || !flow.HasSeen(once)) continue;
                Add(list, TutorialFlow.CardFor(once));
            }
            return list;
        }

        /// <summary>모든 카드(목록 이름이 번역표에 다 있는지 테스트가 본다).</summary>
        public static List<string> AllNameKeys()
        {
            var list = new List<string>();
            foreach (var k in TutorialFlow.CardTextKeys()) list.Add(NameKey(k));
            return list;
        }

        private static void Add(List<Entry> list, TutorialPrompt p)
        {
            if (p.Kind != PromptKind.Card || p.TextKey == null) return;
            list.Add(new Entry { TextKey = p.TextKey, KeyAction = p.KeyAction, NameKey = NameKey(p.TextKey) });
        }
    }
}
