// 역할: 가상 플레이테스트 실행기. 맵 끼임 검사 + 성향별 여러 판 시뮬레이션 → 보고서(마크다운).
// 쓰는 법: dotnet run -c Release --project tools/PlaySim -- [--days 30] [--runs 40] [--weight 2] [--ranchwork real|model] [--no-ranchwork] [--skip-tutorial] [--skill(손 솜씨별 테이밍·공연 점수만)] [--out 파일]
using System;
using System.IO;
using System.Text;

static class Program
{
    static int Main(string[] args)
    {
        int days = 30, runs = 40, weight = 2; bool ranchWork = true, tutorial = true; string outPath = null; bool daily = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--days": days = int.Parse(args[++i]); break;
                case "--runs": runs = int.Parse(args[++i]); break;
                case "--weight": weight = int.Parse(args[++i]); break;
                case "--ranchwork": ranchWork = true; if (i + 1 < args.Length && (args[i + 1] == "real" || args[i + 1] == "model")) { Report.RealRanch = args[i + 1] == "real"; i++; } break;
                case "--no-ranchwork": ranchWork = false; break;
                case "--no-news": Report.UseNews = false; break;
                case "--no-welcome": Report.UseWelcome = false; break;
                case "--no-outing": Report.UseOuting = false; break;
                case "--no-meeting": Report.UseMeeting = false; break;
                case "--skip-tutorial": tutorial = false; break;
                case "--skill": { var t = new StringBuilder(); Skill.Table(t); Console.Write(t); return 0; }
                case "--daily": daily = true; break;
                case "--out": outPath = args[++i]; break;
                case "--harp1": Report.HarpAtWorkshop1 = true; break;
                case "--farm-fix": RanchWorkModel.UseOverride = true; break;
                case "--parts-per-level": RanchWorkModel.PartsPerLevel = int.Parse(args[++i]); break;
                case "--cap": RanchWorkModel.CapBase = int.Parse(args[++i]); RanchWorkModel.CapPerLevel = int.Parse(args[++i]); break;
                case "--share": RanchWorkModel.PartShare2 = int.Parse(args[++i]); RanchWorkModel.PartShare3 = int.Parse(args[++i]); break;
                case "--farm-any": RanchWorkModel.FarmAnyone = true; break;
                case "--bush": RanchWorkModel.BushFactor = double.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
                case "--harp-coins": Report.HarpPathCoinScale = double.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
                case "--release": Report.ReleaseWhenFull = true; break;
            }
        }
        var sb = new StringBuilder();
        sb.AppendLine("# 가상 플레이테스트 보고");
        sb.AppendLine();
        sb.AppendLine("설정: " + days + "일 × 성향마다 " + runs + "판, 못 잡은 라비 무게 " + weight + "배" + (ranchWork ? ", 목장 일 모형 켬" : "") + (tutorial ? ", 튜토리얼 판" : ", 건너뛰기 판") + (Report.HarpAtWorkshop1 ? ", 조정안: 하프 공방1" : "") + (Report.ReleaseWhenFull ? ", 조정안: 가득 차면 풀어 주기" : ""));
        sb.AppendLine();
        var problems = MapCheck.Run(sb);
        Pool.Run(sb);
        Report.Run(sb, days, runs, weight, ranchWork, tutorial, daily);
        string text = sb.ToString();
        if (outPath != null) File.WriteAllText(outPath, text);
        Console.Write(text);
        return problems.Count == 0 ? 0 : 1;
    }
}
