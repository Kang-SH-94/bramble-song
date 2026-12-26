// 역할: 공연창에서 노트를 맞힐 때 솟는 이펙트 옷 규칙. 가진 이펙트, 여는 방법(퀘스트 보상·멜), 갈아 끼우기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 "이펙트" 칸, 공연창 그리기, 마을 알림이 부른다. 테스트 RhythmBurstRulesTests.
// 왜 테두리(RhythmFrameRules)와 같은 모양인가: 사용자가 테두리처럼 고르고 얻게 하자고 했다. 퀘스트로 받는 것은 퀘스트 칸을 그대로 봐서, 이미 끝낸 저장도 바로 받는다.
// 이펙트는 겉모습만 바꾼다. 솟는 때와 세기, 판정·점수는 모두 같다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>이펙트 종류. 저장에 숫자로 들어가므로 끝에만 더한다(작업 규칙 9번).</summary>
    public enum RhythmBurst { Flower = 0, Star = 1, Note = 2, Snow = 3, Leaf = 4, Firefly = 5, Drop = 6 }

    public static class RhythmBurstRules
    {
        public const int Count = 7;
        public const RhythmBurst Default = RhythmBurst.Flower;
    }
}
