// 역할: 공연창에서 노트를 맞힐 때 솟는 이펙트 규칙. 가진 이펙트, 여는 방법(퀘스트 보상·멜), 갈아 끼우기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 "이펙트" 칸(BurstSection), 공연창 그리기(BandSceneHud), 마을 알림이 부른다. 테스트 RhythmBurstRulesTests.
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

        /// <summary>멜 값. 테두리(120·240)보다 조금 싸게: 테두리 사이사이에 하나씩 살 수 있게.</summary>
        public const int LeafPrice = 60;
        public const int SnowPrice = 120;
        public const int FireflyPrice = 200;

        /// <summary>고르기 칸에 늘어놓는 차례: 기본 → 퀘스트를 만나는 차례 → 멜 값 차례.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly RhythmBurst[] Order =
        {
            RhythmBurst.Flower, RhythmBurst.Note, RhythmBurst.Drop, RhythmBurst.Star, RhythmBurst.Leaf, RhythmBurst.Snow, RhythmBurst.Firefly,
        };

        /// <summary>멜로 사는 이펙트의 값. 멜로 살 수 없으면 0.</summary>
        public static int PriceOf(RhythmBurst b)
        {
            return b == RhythmBurst.Leaf ? LeafPrice : b == RhythmBurst.Snow ? SnowPrice : b == RhythmBurst.Firefly ? FireflyPrice : 0;
        }

        public static FrameSource SourceOf(RhythmBurst b)
        {
            if (b == Default) return FrameSource.Start;
            return PriceOf(b) > 0 ? FrameSource.Shop : FrameSource.Quest;
        }

        public static bool Valid(int burst) { return burst >= 0 && burst < Count; }

        /// <summary>이름 번역표 키.</summary>
        public static string NameKey(RhythmBurst b) { return "burst.name." + (int)b; }

        /// <summary>여는 방법 번역표 키(퀘스트 보상만).</summary>
        public static string QuestKey(RhythmBurst b) { return "burst.quest." + (int)b; }

        private static bool QuestDone(SaveData save, RhythmBurst b)
        {
            switch (b)
            {
                case RhythmBurst.Note: return save.NaraeSongSeen;  // 별보다 크게(노래하는 나래)
                case RhythmBurst.Drop: return save.StormHawkTamed; // 폭풍을 쫓는 새(비바람 속 공연)
                case RhythmBurst.Star: return save.StarNoteGiven;  // 별이 떨어지는 밤
                default: return false;
            }
        }

        public static bool IsOwned(SaveData save, RhythmBurst b)
        {
            if (b == Default) return true;
            if (save == null) return false;
            if (save.OwnedBursts != null && save.OwnedBursts.Contains((int)b)) return true;
            return SourceOf(b) == FrameSource.Quest && QuestDone(save, b);
        }

        /// <summary>지금 쓰는 이펙트. 저장 값이 틀렸거나 안 가진 것이면 꽃으로 본다.</summary>
        public static RhythmBurst Worn(SaveData save)
        {
            if (save == null || !Valid(save.BurstWorn)) return Default;
            var b = (RhythmBurst)save.BurstWorn;
            return IsOwned(save, b) ? b : Default;
        }

        /// <summary>가진 이펙트로 바꾼다. 안 가졌으면 false.</summary>
        public static bool Wear(SaveData save, RhythmBurst b)
        {
            if (!Valid((int)b) || !IsOwned(save, b)) return false;
            save.BurstWorn = (int)b;
            return true;
        }

        public static bool CanBuy(SaveData save, RhythmBurst b)
        {
            return Valid((int)b) && SourceOf(b) == FrameSource.Shop && !IsOwned(save, b) && save.Coins >= PriceOf(b);
        }

        /// <summary>멜로 사고 바로 쓴다. 못 사면 false(아무것도 바뀌지 않는다).</summary>
        public static bool Buy(SaveData save, RhythmBurst b)
        {
            if (!CanBuy(save, b)) return false;
            save.Coins -= PriceOf(b);
            save.OwnedBursts.Add((int)b);
            save.BurstWorn = (int)b;
            return true;
        }

        /// <summary>퀘스트로 받았는데 아직 알리지 않은 이펙트를 하나 꺼낸다(알린 것으로 적는다). 없으면 null. 테두리와 같은 자리에서 부른다.</summary>
        public static RhythmBurst? TakeNews(SaveData save)
        {
            for (int i = 0; i < Order.Length; i++)
            {
                var b = Order[i];
                if (SourceOf(b) != FrameSource.Quest || save.BurstsTold.Contains((int)b) || !IsOwned(save, b)) continue;
                save.BurstsTold.Add((int)b);
                return b;
            }
            return null;
        }

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험용 저장(테스트 메뉴): 모든 이펙트를 가진 것으로 적는다.</summary>
        public static void OpenAllForTest(SaveData save)
        {
            for (int i = 0; i < Count; i++)
                if (i != (int)Default && !save.OwnedBursts.Contains(i)) save.OwnedBursts.Add(i);
        }
#endif
    }
}
