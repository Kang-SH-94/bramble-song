// 역할: 리듬 화면(공연창·테이밍창) 테두리 옷 규칙. 가진 테두리, 여는 방법(퀘스트 보상·멜), 갈아입기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 "테두리" 칸, 공연창·테이밍창 그리기, 마을 알림이 부른다. 테스트 RhythmFrameRulesTests.
// 왜 퀘스트 보상을 저장에 따로 적지 않나: 퀘스트가 끝났는지는 이미 저장에 있다. 그 칸을 그대로 보면 이 기능이 생기기 전에
//     퀘스트를 끝낸 저장도 보상을 받고, 두 칸이 어긋날 일이 없다.
// 테두리는 겉모습만 바꾼다. 노트 색·판정·점수는 어느 테두리든 같다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>테두리 종류. 저장에 숫자로 들어가므로 끝에만 더한다(작업 규칙 9번).</summary>
    public enum RhythmFrame { Opera = 0, Moon = 1, Observatory = 2, EmeraldJazz = 3, Pearl = 4, Aurora = 5 }

    /// <summary>테두리를 여는 방법.</summary>
    public enum FrameSource { Start = 0, Quest = 1, Shop = 2 }

    public static class RhythmFrameRules
    {
        public const int Count = 6;
        public const RhythmFrame Default = RhythmFrame.Opera;

        /// <summary>멜 값. 꾸미기라 놀이 진행(건물·악기)을 막지 않게, 처음 몇 날 버는 멜(0~30)로는 못 사고 무대를 키운 뒤에 사게 잡았다.</summary>
        public const int EmeraldJazzPrice = 120;
        public const int AuroraPrice = 240;

        /// <summary>고르기 창에 늘어놓는 차례: 기본 → 퀘스트를 만나는 차례 → 멜 값 차례.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly RhythmFrame[] Order =
        {
            RhythmFrame.Opera, RhythmFrame.Pearl, RhythmFrame.Moon, RhythmFrame.Observatory, RhythmFrame.EmeraldJazz, RhythmFrame.Aurora,
        };

        public static FrameSource SourceOf(RhythmFrame f)
        {
            if (f == Default) return FrameSource.Start;
            return PriceOf(f) > 0 ? FrameSource.Shop : FrameSource.Quest;
        }

        /// <summary>멜로 사는 테두리의 값. 멜로 살 수 없으면 0.</summary>
        public static int PriceOf(RhythmFrame f)
        {
            return f == RhythmFrame.EmeraldJazz ? EmeraldJazzPrice : f == RhythmFrame.Aurora ? AuroraPrice : 0;
        }

        public static bool Valid(int frame) { return frame >= 0 && frame < Count; }

        /// <summary>이름 번역표 키.</summary>
        public static string NameKey(RhythmFrame f) { return "frame.name." + (int)f; }

        /// <summary>여는 방법 번역표 키(퀘스트 보상만).</summary>
        public static string QuestKey(RhythmFrame f) { return "frame.quest." + (int)f; }

        private static bool QuestDone(SaveData save, RhythmFrame f)
        {
            switch (f)
            {
                case RhythmFrame.Pearl: return UnsentLetterRules.SongOpen(save); // 부치지 못한 편지
                case RhythmFrame.Moon: return save.NaraeSongSeen;                // 별보다 크게(달밤에 노래하던 나래)
                case RhythmFrame.Observatory: return save.StarNoteGiven;         // 별빛 숲(천문대 할머니의 관측 노트)
                default: return false;
            }
        }

        public static bool IsOwned(SaveData save, RhythmFrame f)
        {
            if (f == Default) return true;
            if (save == null) return false;
            if (save.OwnedFrames != null && save.OwnedFrames.Contains((int)f)) return true;
            return SourceOf(f) == FrameSource.Quest && QuestDone(save, f);
        }

        /// <summary>지금 두른 테두리. 저장 값이 틀렸거나 안 가진 것이면 기본 테두리로 본다.</summary>
        public static RhythmFrame Worn(SaveData save)
        {
            if (save == null || !Valid(save.FrameWorn)) return Default;
            var f = (RhythmFrame)save.FrameWorn;
            return IsOwned(save, f) ? f : Default;
        }

        /// <summary>가진 테두리로 갈아입는다. 안 가졌으면 false.</summary>
        public static bool Wear(SaveData save, RhythmFrame f)
        {
            if (!Valid((int)f) || !IsOwned(save, f)) return false;
            save.FrameWorn = (int)f;
            return true;
        }

        public static bool CanBuy(SaveData save, RhythmFrame f)
        {
            return Valid((int)f) && SourceOf(f) == FrameSource.Shop && !IsOwned(save, f) && save.Coins >= PriceOf(f);
        }

        /// <summary>멜로 사고 바로 두른다. 못 사면 false(아무것도 바뀌지 않는다).</summary>
        public static bool Buy(SaveData save, RhythmFrame f)
        {
            if (!CanBuy(save, f)) return false;
            save.Coins -= PriceOf(f);
            save.OwnedFrames.Add((int)f);
            save.FrameWorn = (int)f;
            return true;
        }

        /// <summary>
        /// 퀘스트로 받았는데 아직 알리지 않은 테두리를 하나 꺼낸다(알린 것으로 적는다). 없으면 null.
        /// 마을에 있을 때 부른다. 퀘스트마다 끝나는 자리가 달라, 끝나는 코드마다 알림을 넣지 않고 여기 한 곳에서 본다.
        /// </summary>
        public static RhythmFrame? TakeNews(SaveData save)
        {
            for (int i = 0; i < Order.Length; i++)
            {
                var f = Order[i];
                if (SourceOf(f) != FrameSource.Quest || save.FramesTold.Contains((int)f) || !IsOwned(save, f)) continue;
                save.FramesTold.Add((int)f);
                return f;
            }
            return null;
        }

#if UNITY_EDITOR || LABI_TESTER
        /// <summary>시험용 저장(테스트 메뉴): 모든 테두리를 가진 것으로 적는다.</summary>
        public static void OpenAllForTest(SaveData save)
        {
            for (int i = 0; i < Count; i++)
                if (i != (int)Default && !save.OwnedFrames.Contains(i)) save.OwnedFrames.Add(i);
        }
#endif
    }
}
