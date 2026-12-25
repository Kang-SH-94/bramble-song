// 역할: 도감 목록 규칙. 라비를 얼마나 아는지(모름·힌트 있음·테이밍함), 힌트가 몇 개인지, 어떤 차례로 보일지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 그리기와 입력은 DexPanel이 맡는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>도감에서 한 라비를 얼마나 아는지. 숫자가 작을수록 "모은 순"에서 위에 온다.</summary>
    public enum DexKnowledge
    {
        Caught = 0,
        Hinted = 1,
        Unknown = 2,
    }

    /// <summary>도감 목록 차례. 저장(SaveData.DexSort)에 숫자로 들어가니 끝에만 더한다.</summary>
    public enum DexSort
    {
        /// <summary>테이밍한 라비 → 힌트를 얻은 라비 → 나머지. 같은 묶음 안에서는 번호순.</summary>
        Collected = 0,
        /// <summary>도감 번호순.</summary>
        Number = 1,
    }

    public static class DexOrderRules
    {
        private const string TimeHint = "hint.wrong_time", WeatherHint = "hint.wrong_weather";

        /// <summary>
        /// 도감에 보여 줄 단서 키만 into에 담는다(담기 전에 비운다).
        /// "오늘은 놀라서 숨었어요"는 그날만 맞는 말이라 뺀다. 시간과 날씨를 모두 따지는 라비는 두 단서의 글이
        /// 같아서(HintText.Describe가 조건을 한 번에 알려 준다) 하나만 담는다: 같은 줄이 두 번 보이고 개수도 부풀려진다.
        /// </summary>
        public static void VisibleHints(DexEntry entry, MonsterSpec spec, List<string> into)
        {
            into.Clear();
            if (entry == null || entry.HintKeys == null) return;
            bool sameText = spec != null && spec.Times.Length > 0 && spec.Weathers.Length > 0;
            foreach (var key in entry.HintKeys)
            {
                if (key == "hint.fled_today" || into.Contains(key)) continue;
                if (sameText && key == TimeHint && into.Contains(WeatherHint)) continue;
                if (sameText && key == WeatherHint && into.Contains(TimeHint)) continue;
                into.Add(key);
            }
        }

        /// <summary>
        /// 아직 테이밍하지 않은 라비에 대해 알아낸 것의 수: 흔적 단서 + 좋아하는 악기 + 취향 + 좋아하는 가락.
        /// 도감 오른쪽 칸에 보이는 줄 수와 같다(취향은 한 줄에 모아 보여 주므로 하나로 센다).
        /// </summary>
        public static int HintCount(DexEntry entry, MonsterSpec spec, List<string> scratch)
        {
            if (entry == null) return 0;
            VisibleHints(entry, spec, scratch);
            int n = scratch.Count;
            if (entry.KnowsInstrument) n++;
            if (entry.CalmTastes != null && entry.CalmTastes.Count > 0) n++;
            if (entry.FoundMotifs != null) n += entry.FoundMotifs.Count;
            return n;
        }

        public static DexKnowledge KnowledgeOf(DexEntry entry, int hintCount)
        {
            if (entry != null && entry.Caught) return DexKnowledge.Caught;
            return hintCount > 0 ? DexKnowledge.Hinted : DexKnowledge.Unknown;
        }

        /// <summary>도감에서 아직 펼쳐 보지 않은 새 힌트가 있는지. 테이밍한 라비는 이미 다 알려 주므로 표시하지 않는다.</summary>
        public static bool HasNewHint(DexEntry entry, int hintCount)
        {
            return entry != null && !entry.Caught && hintCount > entry.SeenHints;
        }

        /// <summary>도감에서 그 라비를 펼쳐 봤다: 지금까지의 힌트는 본 것으로 적는다.</summary>
        public static void MarkSeen(DexEntry entry, int hintCount)
        {
            if (entry != null) entry.SeenHints = hintCount;
        }

        /// <summary>저장된 숫자를 차례로 읽는다. 모르는 숫자(더 새 버전의 저장)면 기본 차례.</summary>
        public static DexSort Read(int saved)
        {
            return saved == (int)DexSort.Number ? DexSort.Number : DexSort.Collected;
        }

        public static DexSort Next(DexSort now)
        {
            return now == DexSort.Collected ? DexSort.Number : DexSort.Collected;
        }

        /// <summary>모든 라비 Id를 고른 차례로 into에 담는다(담기 전에 비운다). 도감을 열거나 차례를 바꿀 때만 부른다.</summary>
        public static void Build(SaveData save, DexSort sort, List<string> into)
        {
            into.Clear();
            into.AddRange(MonsterCatalog.All.Keys);
            var rank = new Dictionary<string, int>();
            var scratch = new List<string>();
            foreach (var id in into)
            {
                var entry = save.DexFor(id);
                rank[id] = sort == DexSort.Number ? 0 : (int)KnowledgeOf(entry, HintCount(entry, MonsterCatalog.Get(id), scratch));
            }
            into.Sort((a, b) =>
            {
                int byRank = rank[a].CompareTo(rank[b]);
                if (byRank != 0) return byRank;
                int byNumber = DexNumbers.Of(a).CompareTo(DexNumbers.Of(b));
                // 번호를 빠뜨린 라비(0)끼리도 늘 같은 차례가 되게 Id로 마저 정한다(List.Sort는 같은 값의 순서를 지키지 않는다).
                return byNumber != 0 ? byNumber : string.CompareOrdinal(a, b);
            });
        }
    }
}
