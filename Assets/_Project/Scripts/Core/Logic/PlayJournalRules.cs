// 역할: 게임 전체 행동 기록(플레이 일지)의 엔진 없는 규칙. 한 줄 모양 만들기, 이동 방향 이름, 오래된 기록 고르기(용량 규칙).
// 붙이는 곳: 없음 (정적 함수). 파일 쓰기는 Core/PlayJournal.cs, 입력 지켜보기는 Core/PlayJournalRecorder.cs.
// 왜 Logic에 두나: 지울 파일 고르기를 잘못 짜면 기록이 끝없이 쌓이거나 방금 기록까지 지운다. Unity 없이 자동 검사로 지키려고(작업 규칙 9번).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrambleSong.Logic
{
    /// <summary>기록 폴더에 있는 파일 하나의 정보(이름, 크기, 만든 지 며칠).</summary>
    public struct JournalFileInfo
    {
        public string Name;
        public long Bytes;
        public double AgeDays;

        public JournalFileInfo(string name, long bytes, double ageDays)
        {
            Name = name;
            Bytes = bytes;
            AgeDays = ageDays;
        }
    }

    public static class PlayJournalRules
    {
        /// <summary>기록 파일 이름 앞머리. 이 이름으로 시작하는 파일만 지운다(다른 파일은 건드리지 않는다).</summary>
        public const string FilePrefix = "play-";
        public const string FileExtension = ".log";

        /// <summary>남길 기록 파일 수(판 수). 하루 여러 번 테스트해도 2~3주치는 남는다.</summary>
        public const int MaxFiles = 60;
        /// <summary>기록 폴더 전체 상한(바이트). 넘으면 오래된 것부터 지운다.</summary>
        public const long MaxTotalBytes = 100L * 1024 * 1024;
        /// <summary>이보다 오래된 기록은 지운다(일).</summary>
        public const double MaxAgeDays = 30;
        /// <summary>한 판(한 파일)의 상한(바이트). 오류가 매 프레임 찍히는 등으로 넘으면 그 판은 더 쓰지 않는다.</summary>
        public const long MaxSessionBytes = 20L * 1024 * 1024;

        /// <summary>파일 이름. 이름이 날짜 순이 되게 해서 이름 순 = 오래된 순이 된다.</summary>
        public static string FileName(DateTime localTime)
        {
            return FilePrefix + localTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + FileExtension;
        }

        /// <summary>
        /// 한 줄: "[시:분:초.밀리 | 놀이 12.345초 | f1234] 갈래 | 내용".
        /// 실제 시각(사용자가 "몇 시쯤 이상했다"로 찾게)과 Play 뒤 초·프레임(다른 기록 CSV와 맞춰 보게)을 같이 적는다.
        /// 내용의 줄바꿈은 " / "로 바꿔 한 줄 = 한 사건을 지킨다.
        /// </summary>
        public static string FormatLine(DateTime localTime, double playSeconds, int frame, string category, string text)
        {
            var sb = new StringBuilder(64 + (text != null ? text.Length : 0));
            sb.Append('[');
            sb.Append(localTime.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture));
            sb.Append(" | ");
            sb.Append(playSeconds.ToString("0.000", CultureInfo.InvariantCulture));
            sb.Append("s | f");
            sb.Append(frame.ToString(CultureInfo.InvariantCulture));
            sb.Append("] ");
            sb.Append(OneLine(category));
            sb.Append(" | ");
            sb.Append(OneLine(text));
            return sb.ToString();
        }

        /// <summary>끝 공백·줄바꿈을 지우고 남은 줄바꿈을 " / "로 바꾼다.</summary>
        public static string OneLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.TrimEnd().Replace("\r\n", " / ").Replace('\r', ' ').Replace("\n", " / ");
        }

        /// <summary>
        /// 이동 입력(-1~1)을 8방향 이름으로. 작게 기울인 것은 "멈춤". 방향이 바뀔 때만 기록해서 매 프레임 줄이 생기지 않게 한다.
        /// 돌려주는 글은 고정 글(새로 만들지 않음)이라 매 프레임 불러도 할당이 없다(작업 규칙 1번).
        /// </summary>
        public static string Direction(float x, float y)
        {
            const float dead = 0.3f;
            int dx = x > dead ? 1 : (x < -dead ? -1 : 0);
            int dy = y > dead ? 1 : (y < -dead ? -1 : 0);
            if (dx == 0 && dy == 0) return "멈춤";
            if (dy > 0) return dx > 0 ? "오른쪽 위" : (dx < 0 ? "왼쪽 위" : "위");
            if (dy < 0) return dx > 0 ? "오른쪽 아래" : (dx < 0 ? "왼쪽 아래" : "아래");
            return dx > 0 ? "오른쪽" : "왼쪽";
        }

        /// <summary>
        /// 지울 파일 이름들. 규칙(작은 수부터 지킴): 오래된 것(MaxAgeDays 넘음) 지움 → 남은 수가 maxFiles 넘으면 오래된 것부터 →
        /// 남은 합이 maxTotalBytes 넘으면 오래된 것부터. 단 keepName(지금 쓰는 파일)은 절대 지우지 않는다.
        /// FilePrefix로 시작하지 않는 파일은 무시한다(사용자가 둔 다른 파일 보호).
        /// </summary>
        public static List<string> FilesToDelete(IList<JournalFileInfo> files, string keepName, int maxFiles, long maxTotalBytes, double maxAgeDays)
        {
            var mine = new List<JournalFileInfo>();
            for (int i = 0; i < files.Count; i++)
            {
                var f = files[i];
                if (f.Name == null || !f.Name.StartsWith(FilePrefix, StringComparison.Ordinal) || !f.Name.EndsWith(FileExtension, StringComparison.Ordinal)) continue;
                mine.Add(f);
            }
            // 이름이 날짜라 이름 순 = 오래된 순.
            mine.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

            var delete = new List<string>();
            var kept = new List<JournalFileInfo>();
            for (int i = 0; i < mine.Count; i++)
            {
                if (mine[i].Name != keepName && mine[i].AgeDays > maxAgeDays) delete.Add(mine[i].Name);
                else kept.Add(mine[i]);
            }

            long total = 0;
            for (int i = 0; i < kept.Count; i++) total += kept[i].Bytes;
            int count = kept.Count;
            for (int i = 0; i < kept.Count && (count > maxFiles || total > maxTotalBytes); i++)
            {
                if (kept[i].Name == keepName) continue;
                delete.Add(kept[i].Name);
                count--;
                total -= kept[i].Bytes;
            }
            return delete;
        }
    }
}
