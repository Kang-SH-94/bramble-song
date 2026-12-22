// 역할: 개발 빌드를 만들면 저장소의 DevMedia 폴더(시험판 전용 영상)를 게임의 _Data 폴더 안에 옮겨 담는다.
// 붙이는 곳: 붙이지 않는다. 빌드가 끝나면 Unity가 스스로 부른다.
// 왜: 시험판 영상은 상업 이용이 안 되어 출시 빌드에 들어가면 안 된다. Assets나 StreamingAssets에 두면 출시 빌드에도 따라 들어가므로
//     Assets 밖에 두고, 개발 빌드일 때만 여기서 복사한다. 같은 자리에 출시 빌드를 덮어 만들면 남아 있던 옛 복사본도 지운다.
using System.IO;
using BrambleSong.Logic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace BrambleSong.EditorTools
{
    internal sealed class DevMediaBuildCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPostprocessBuild(BuildReport report)
        {
            // Windows 빌드: outputPath는 게임.exe, 자료는 옆의 게임_Data 폴더(Application.dataPath와 같은 곳).
            string exe = report.summary.outputPath;
            string data = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data");
            if (!Directory.Exists(data)) return; // 다른 플랫폼은 구조가 달라 넣지 않는다(그림으로 보인다)
            string target = Path.Combine(data, StoryFilmRules.DevVideoFolder);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            if ((report.summary.options & BuildOptions.Development) == 0) return;
            string source = Path.Combine(Directory.GetCurrentDirectory(), StoryFilmRules.DevVideoFolder);
            if (!Directory.Exists(source)) return;
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(source, "*.mp4"))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        }
    }
}
