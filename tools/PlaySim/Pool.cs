// 역할: 서식지·시간대·날씨마다 숨을 수 있는 라비 수 표(레벨별). 헛걸음·같은 라비 반복이 어디서 오는지 본다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Report가 부른다. 진짜 출현 조건(EncounterRules.Eligibility)을 쓴다.
using System;
using System.Linq;
using System.Text;
using BrambleSong.Logic;

static class Pool
{
    public static void Run(StringBuilder sb)
    {
        sb.AppendLine("## 서식지·시간대별 숨을 수 있는 라비 수 (1구역 맑음/비/안개, 괄호는 3구역)");
        sb.AppendLine();
        sb.AppendLine("동료·목장 조건은 채웠다고 본 수예요. 0이면 그 시간에 가면 숨은 라비가 없어요.");
        sb.AppendLine();
        foreach (int lv in new[] { 1, 3, 5, 7 })
        {
            sb.AppendLine("| Lv" + lv + " | 아침 | 낮 | 저녁 | 밤 |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (HabitatId h in Enum.GetValues(typeof(HabitatId)))
            {
                if (lv < ShepherdLevelRules.RegionLevels[(int)h]) continue;
                var row = new StringBuilder("| " + Name(h) + " |");
                for (int t = 0; t < 4; t++)
                {
                    var counts = new int[3];
                    var deep = new int[3];
                    for (int w = 0; w < 3; w++)
                    for (int z = 0; z < 3; z += 2)
                    {
                        var ctx = new VisitContext { Day = 5, Time = (TimeSlot)t, Weather = (Weather)w, Zone = z, ShepherdLevel = lv };
                        foreach (var s in MonsterCatalog.All.Values)
                        {
                            if (s.RequiredCompanionId != null) ctx.CompanionSpecies.Add(s.RequiredCompanionId);
                            if (s.RequiredArea != RanchArea.None) ctx.RanchAreas.Add(s.RequiredArea);
                        }
                        (z == 0 ? counts : deep)[w] = MonsterCatalog.All.Values.Count(s => { var why = EncounterRules.Eligibility(s, h, ctx); return why != null && why.Count == 0; });
                    }
                    row.Append(" " + counts[0] + "/" + counts[1] + "/" + counts[2] + (deep.SequenceEqual(counts) ? "" : " (3구역 " + deep[0] + "/" + deep[1] + "/" + deep[2] + ")") + " |");
                }
                sb.AppendLine(row.ToString());
            }
            sb.AppendLine();
        }
    }

    static string Name(HabitatId h) { return h == HabitatId.Glade ? "빈터" : h == HabitatId.Spring ? "샘가" : h == HabitatId.Swamp ? "늪" : "동굴"; }
}
