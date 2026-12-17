// 역할: 게임 이름(제품·회사 이름)을 바꿔 저장 폴더가 새 곳으로 바뀌었을 때, 옛 폴더의 저장·설정 파일을 새 폴더로 한 번 복사한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Save/DataFolderMoveHook이 게임 시작 맨 처음에 부른다. EditMode 테스트 DataFolderMoveTests.
// 왜: Unity의 저장 폴더(Application.persistentDataPath)는 회사·제품 이름으로 정해진다
//     (Windows: AppData\LocalLow\<회사>\<제품>). 이름을 "DefaultCompany/bramble-song" → "ACCENT/Labi Harmony"로 바꾸면
//     지금까지의 저장·옵션·튜토리얼 진행이 안 보이게 된다(작업 규칙 8번: 옛 저장이 깨지면 안 된다).
// 규칙:
//   - 새 폴더에 표시 파일(MarkerName)이 있으면 이미 옮긴 것: 아무것도 안 한다. 안 그러면 "새로 시작"으로 지운 자동 저장이 다음 실행에 되살아난다.
//   - 옛 폴더 맨 위의 파일만 복사한다. 새 폴더에 같은 이름이 있으면 덮어쓰지 않는다(새 쪽이 더 최근).
//   - 기록 폴더(플레이 일지 등, 수십 MB까지)와 Unity 로그(*.log)는 옮기지 않는다. 시작을 느리게 하고 다시 만들어진다.
//   - 옛 폴더는 지우지 않는다(혹시 모를 때를 위한 사본).
using System;
using System.Collections.Generic;
using System.IO;

namespace BrambleSong.Logic
{
    public static class DataFolderMove
    {
        public const string OldCompany = "DefaultCompany";
        public const string OldProduct = "bramble-song";
        /// <summary>옮김을 마쳤다는 표시 파일(새 폴더 안).</summary>
        public const string MarkerName = "moved-from-bramble-song.txt";

        /// <summary>
        /// 새 저장 폴더 경로에서 옛 이름 때의 폴더 후보를 만든다.
        /// Windows·Linux는 ".../<회사>/<제품>", macOS는 ".../<번들 ID>"(com.회사.제품) 꼴이다.
        /// </summary>
        public static List<string> OldFolderCandidates(string newFolder)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(newFolder)) return list;
            string trimmed = newFolder.TrimEnd('/', '\\');
            string parent = Path.GetDirectoryName(trimmed);
            if (string.IsNullOrEmpty(parent)) return list;
            string grand = Path.GetDirectoryName(parent);
            if (!string.IsNullOrEmpty(grand)) list.Add(Path.Combine(grand, OldCompany, OldProduct));
            list.Add(Path.Combine(parent, "com." + OldCompany + "." + OldProduct));
            return list;
        }

        /// <summary>복사할 파일인가 (맨 위 파일 중 Unity 로그는 뺀다).</summary>
        public static bool ShouldCopy(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            if (fileName.EndsWith(".log", StringComparison.OrdinalIgnoreCase)) return false;
            if (fileName == MarkerName) return false;
            return true;
        }

        /// <summary>
        /// 옛 폴더가 있으면 새 폴더로 복사하고 표시 파일을 남긴다. 복사한 파일 수(이미 옮겼거나 옛 폴더가 없으면 0).
        /// 파일 하나가 실패해도 나머지는 계속한다(저장 하나 때문에 게임이 안 켜지면 안 된다).
        /// </summary>
        public static int Run(string newFolder)
        {
            if (string.IsNullOrEmpty(newFolder)) return 0;
            if (File.Exists(Path.Combine(newFolder, MarkerName))) return 0;
            string old = null;
            foreach (var c in OldFolderCandidates(newFolder))
            {
                if (Directory.Exists(c) && !SamePath(c, newFolder)) { old = c; break; }
            }
            if (old == null) return 0;
            Directory.CreateDirectory(newFolder);
            int copied = 0;
            foreach (var file in Directory.GetFiles(old))
            {
                string name = Path.GetFileName(file);
                if (!ShouldCopy(name)) continue;
                string target = Path.Combine(newFolder, name);
                if (File.Exists(target)) continue;
                try { File.Copy(file, target); copied++; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            try { File.WriteAllText(Path.Combine(newFolder, MarkerName), "copied " + copied + " files from " + old + "\n"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return copied;
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a).TrimEnd('/', '\\'), Path.GetFullPath(b).TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase);
        }
    }
}
