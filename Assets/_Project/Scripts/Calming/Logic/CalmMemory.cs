// 역할: 달래기에서 알아낸 것(빈 박 취향, 숨은 좋아하는 가락)을 도감(DexEntry)에 남기고, 다음 달래기에 다시 꺼낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatController가 달래기가 끝날 때 Record, 시작할 때 Recall을 부른다.
// 왜: 취향과 좋아하는 가락을 찾아내는 것이 도감 수집의 한 갈래가 되어야 오래 할 동기가 생긴다(기획서 "오래 하게 만드는 것").
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class CalmMemory
    {
        /// <summary>이번 달래기에서 알아낸 것을 도감에 더한다(이미 있는 것은 그대로). 새로 알게 된 수를 돌려준다.</summary>
        public static int Record(DexEntry dex, CalmSession session, Mood mood)
        {
            if (dex == null || session == null || session.Style != CalmStyle.GestureAnswer) return 0;
            if (dex.CalmTastes == null) dex.CalmTastes = new List<int>();
            if (dex.FoundMotifs == null) dex.FoundMotifs = new List<int>();
            int added = 0;
            var learned = session.LearnedTastes;
            for (int i = 0; i < learned.Count; i++)
            {
                int v = (int)learned[i];
                if (dex.CalmTastes.Contains(v)) continue;
                dex.CalmTastes.Add(v);
                added++;
            }
            if (session.MotifFound && !dex.FoundMotifs.Contains((int)mood))
            {
                dex.FoundMotifs.Add((int)mood);
                added++;
            }
            return added;
        }

        /// <summary>도감에 있는 취향을 새 달래기에 미리 넣는다(화면의 "알아낸 취향" 칸이 처음부터 차 있게).</summary>
        public static void Recall(DexEntry dex, CalmSession session)
        {
            if (dex == null || session == null || dex.CalmTastes == null) return;
            for (int i = 0; i < dex.CalmTastes.Count; i++) 
                if (TamingStarRules.TasteShown((TasteCue)dex.CalmTastes[i])) session.RememberTaste((TasteCue)dex.CalmTastes[i]);
        }

        public static bool KnowsMotif(DexEntry dex, Mood mood)
        {
            return dex != null && dex.FoundMotifs != null && dex.FoundMotifs.Contains((int)mood);
        }
    }
}
