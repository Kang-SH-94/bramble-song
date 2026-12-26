// 역할: Windows 빌드 두 가지를 만든다.
//   공유용: 친구에게 테스트를 부탁할 개발 빌드. 테스터 버전 표시(LABI_TESTER)를 켜서 시험용 키, 테스트 메뉴, 플레이 일지(PlayJournal·CalmPlay·BandPlay)가 들어간다.
//   출시용: 테스터용 기능과 아래 안내 파일이 하나도 안 들어간다(TesterMode).
// 공유용 빌드 폴더에는 "로그 보내기.bat"(저장 폴더의 일지·로그·저장을 바탕화면에 zip 하나로 묶음), "읽어 주세요.txt"(친구용 안내),
//       "테스터용 추가 조작.txt"(시험용 키 표)를 같이 넣는다. 시험용 키를 바꾸면 TesterKeys 글도 고친다(TesterKeyGuideTests가 빠진 키를 잡는다).
// 붙이는 곳: 없음. 메뉴 "Bramble Song → 공유용 빌드 만들기 / 출시용 빌드 만들기", 또는 명령줄(공유용):
//   Unity.exe -batchmode -projectPath <저장소> -executeMethod BrambleSong.EditorTools.ShareBuild.BuildFromCommandLine -shareBuildOut <폴더> -logFile <파일>
//   -quit은 붙이지 않는다: 에디터가 스스로 도는 그림·소리·시작 씬 만들기(delayCall)를 먼저 끝내게 기다린 뒤 빌드하고, 끝나면 스스로 닫는다.
// 결과물은 저장소 밖(기본: 저장소 옆 Builds 폴더)에 만든다. 저장소 안에 두면 변경 목록·용량을 어지럽힌다.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrambleSong.EditorTools
{
    public static class ShareBuild
    {
        private const string ExeName = "LabiHarmony.exe";
        private const string SendLogsFile = "로그 보내기.bat";
        private const string ReadMeFile = "읽어 주세요.txt";
        private const string TesterKeysFile = "테스터용 추가 조작.txt";
        // 왜 기다리나: 명령줄로 열면 그림·소리 결과물 만들기가 delayCall(다음 에디터 차례)로 돈다. 그보다 먼저 빌드하면 옛 결과물이 들어간다.
        private const double CommandLineWaitSeconds = 10.0;

        [MenuItem("Bramble Song/공유용 빌드 만들기 (테스터용 기능 켜짐)")]
        private static void BuildFromMenu() { BuildFromMenu(true); }

        [MenuItem("Bramble Song/출시용 빌드 만들기 (테스터용 기능 없음)")]
        private static void BuildReleaseFromMenu() { BuildFromMenu(false); }

        private static void BuildFromMenu(bool tester)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[빌드] Play를 멈춘 뒤 다시 눌러 주세요.");
                return;
            }
            string outDir = DefaultOutputFolder(tester);
            if (Build(outDir, tester)) EditorUtility.RevealInFinder(Path.Combine(outDir, ExeName));
        }

        /// <summary>명령줄 입구. 결과물 만들기가 끝날 때까지 기다린 뒤 빌드하고, 성공 0·실패 1로 에디터를 닫는다.</summary>
        public static void BuildFromCommandLine()
        {
            string outDir = ArgAfter("-shareBuildOut") ?? DefaultOutputFolder(true);
            double start = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (EditorApplication.timeSinceStartup - start < CommandLineWaitSeconds) return;
                EditorApplication.update -= tick;
                int code = 1;
                try { code = Build(outDir, true) ? 0 : 1; }
                catch (Exception e) { Debug.LogError("[공유용 빌드] " + e); }
                EditorApplication.Exit(code);
            };
            EditorApplication.update += tick;
        }

        /// <summary>outDir에 Windows 64비트 빌드를 만든다. tester면 테스터용 기능을 켠 개발 빌드 + 친구용 파일, 아니면 출시용. 성공하면 true.</summary>
        public static bool Build(string outDir, bool tester)
        {
            string tag = tester ? "[공유용 빌드] " : "[출시용 빌드] ";
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = new[] { BootSceneSetup.Path }; // 갓 받은 PC: Build Settings가 비어 있어도 시작 씬으로 빌드
            if (!File.Exists(scenes[0]))
            {
                Debug.LogError(tag + "시작 씬이 없어요: " + scenes[0] + " (메뉴 Bramble Song → 시작 씬 다시 만들기)");
                return false;
            }

            // 지난 빌드 파일이 섞이지 않게 비우고 시작한다(옛 데이터 폴더가 남으면 용량·동작이 헷갈린다).
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                // 공유용은 개발 빌드(오류 내용을 자세히 남긴다). 프로파일러 연결·디버거 대기는 켜지 않는다(친구 PC에서 느려지지 않게).
                options = tester ? BuildOptions.Development : BuildOptions.None,
                // 테스터용 코드는 이 표시가 있을 때만 컴파일된다. 이 빌드에만 붙고 프로젝트 설정은 안 바뀐다.
                extraScriptingDefines = tester ? new[] { TesterSwitch.Define } : new string[0],
            };
            // 왜 되돌리나: 빌드하는 동안 URP가 셰이더 거르기 값(URP2D_Pipeline 등)과 프로젝트 설정을 고쳐 써서
            // 빌드만 했는데 GitHub Desktop 변경 목록에 설정 파일이 뜬다(작업 규칙 4번). 빌드 전 내용을 들고 있다가 끝나면 되돌린다.
            var before = SnapshotSettings();
            BuildReport report;
            Texture2D[] iconsBefore = AppIcon.Apply();
            TesterSwitch.BuildingTester = tester;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                TesterSwitch.BuildingTester = false;
                AppIcon.Restore(iconsBefore); // 메모리의 설정도 되돌려야 Unity가 나중에 저장할 때 변경 목록에 안 뜬다
                RestoreSettings(before);
            }
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError(tag + "실패: " + report.summary.result + ", 오류 " + report.summary.totalErrors + "개");
                return false;
            }

            if (tester) WriteSideFiles(outDir);
            Debug.Log(tag + "끝: " + outDir + " (" + (FolderBytes(outDir) / (1024 * 1024)) + "MB)");
            return true;
        }

        /// <summary>빌드가 고쳐 쓰는 설정 파일들(ProjectSettings 바로 아래 .asset, URP 에셋)의 지금 내용.</summary>
        private static System.Collections.Generic.Dictionary<string, byte[]> SnapshotSettings()
        {
            var files = new System.Collections.Generic.List<string>(Directory.GetFiles("ProjectSettings", "*.asset"));
            files.Add("Assets/DefaultVolumeProfile.asset");
            files.Add("Assets/UniversalRenderPipelineGlobalSettings.asset");
            files.Add("Assets/_Project/Rendering/URP2D_Pipeline.asset");
            var map = new System.Collections.Generic.Dictionary<string, byte[]>();
            foreach (var f in files)
                if (File.Exists(f)) map[f] = File.ReadAllBytes(f);
            return map;
        }

        private static void RestoreSettings(System.Collections.Generic.Dictionary<string, byte[]> before)
        {
            int restored = 0;
            foreach (var pair in before)
            {
                if (File.Exists(pair.Key) && File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)) continue;
                File.WriteAllBytes(pair.Key, pair.Value);
                restored++;
            }
            if (restored > 0)
            {
                Debug.Log("[빌드] 빌드가 고쳐 쓴 설정 파일 " + restored + "개를 빌드 전 내용으로 되돌렸어요.");
                if (!Application.isBatchMode) AssetDatabase.Refresh();
            }
        }

        private static void WriteSideFiles(string outDir)
        {
            // 일지·저장이 쌓이는 곳 = Application.persistentDataPath = %USERPROFILE%\AppData\LocalLow\<회사>\<제품>
            string dataRel = @"AppData\LocalLow\" + PlayerSettings.companyName + @"\" + PlayerSettings.productName;
            var utf8NoBom = new UTF8Encoding(false); // .bat은 BOM이 있으면 첫 줄을 못 읽는다

            File.WriteAllText(Path.Combine(outDir, SendLogsFile), SendLogsBat(dataRel).Replace("\n", "\r\n"), utf8NoBom);
            File.WriteAllText(Path.Combine(outDir, ReadMeFile), ReadMe(dataRel).Replace("\n", "\r\n"), new UTF8Encoding(true));
            // BOM을 붙인다: 옛 메모장에서도 한글이 깨지지 않는다.
            File.WriteAllText(Path.Combine(outDir, TesterKeysFile), TesterKeys.Replace("\n", "\r\n"), new UTF8Encoding(true));
        }

        // 왜 PowerShell을 부르나: Windows에 기본으로 있는 압축(Compress-Archive)과 "바탕화면" 실제 경로(OneDrive로 옮겨진 경우 포함)를 쓰려고.
        // 한국어 안내는 .bat의 echo로만 찍는다(PowerShell 5.1은 콘솔 글자 인코딩이 달라 한글이 깨질 수 있다).
        private static string SendLogsBat(string dataRel)
        {
            return
"@echo off\n" +
"chcp 65001 > nul\n" +
"setlocal\n" +
"set \"DATA=%USERPROFILE%\\" + dataRel + "\"\n" +
"tasklist /fi \"imagename eq " + ExeName + "\" | find /i \"" + ExeName + "\" > nul\n" +
"if not errorlevel 1 (\n" +
"  echo 게임이 아직 켜져 있어요. 게임을 끈 뒤 다시 눌러 주세요.\n" +
"  pause\n" +
"  exit /b 1\n" +
")\n" +
"if not exist \"%DATA%\" (\n" +
"  echo 아직 기록이 없어요. 게임을 한 번 해 본 뒤 다시 눌러 주세요.\n" +
"  pause\n" +
"  exit /b 1\n" +
")\n" +
"for /f \"usebackq delims=\" %%p in (`powershell -NoProfile -ExecutionPolicy Bypass -Command \"Join-Path ([Environment]::GetFolderPath('Desktop')) ('LabiHarmony-log-' + (Get-Date -Format 'yyyyMMdd-HHmm') + '.zip')\"`) do set \"OUT=%%p\"\n" +
"powershell -NoProfile -ExecutionPolicy Bypass -Command \"Compress-Archive -Path (Join-Path $env:DATA '*') -DestinationPath $env:OUT -Force\"\n" +
"if errorlevel 1 (\n" +
"  echo 묶다가 문제가 생겼어요. 이 창을 찍어 보내 주거나, 아래 폴더를 통째로 압축해 보내 주세요.\n" +
"  echo %DATA%\n" +
"  pause\n" +
"  exit /b 1\n" +
")\n" +
"echo.\n" +
"echo 다 됐어요! 바탕화면에 생긴 파일을 보내 주세요.\n" +
"echo %OUT%\n" +
"explorer /select,\"%OUT%\"\n" +
"pause\n";
        }

        private static string ReadMe(string dataRel)
        {
            return
"라비 하모니 테스트판 안내\n" +
"========================\n" +
"\n" +
"[시작]\n" +
"1. 받은 zip 파일을 오른쪽 클릭 → \"압축 풀기(모두 압축 풀기)\"로 폴더에 푼다. (zip 안에서 바로 실행하면 안 돼요)\n" +
"2. 푼 폴더에서 " + ExeName + "를 더블클릭한다.\n" +
"3. 파란 \"Windows의 PC 보호\" 창이 뜨면 \"추가 정보\" → \"실행\"을 누른다. (서명 안 된 테스트판이라 뜨는 창이에요)\n" +
"\n" +
"[조작]\n" +
"- 이동: WASD 또는 방향키 / 살금살금: Shift\n" +
"- 상호작용(말 걸기, 줍기, 들어가기): E / 지도: M / 이야기 수첩: N / 메뉴·일시정지: Esc\n" +
"- 라비 부르기: 흔들리는 덤불 곁에서 R로 악기를 꺼내고 Space를 누르고 있는다. 느낌표가 뜨면 손을 떼고, 사라지면 다시 누른다.\n" +
"  (부르기 전에 Q 악기 바꾸기, V 가락 바꾸기)\n" +
"- 가락 연주(반딧불, 노래하는 돌 등): R로 악기를 꺼내고 1 2 3 4. 걸으면 악기를 넣는다.\n" +
"- 테이밍·공연: D F J K (어려운 공연은 S L, A ; 추가)\n" +
"- 메뉴: 방향키로 고르고 Enter·Space로 정함, Esc로 뒤로\n" +
"- 키는 옵션에서 바꿀 수 있어요. 화면 구석의 \"Development Build\" 글자는 테스트판 표시예요.\n" +
"\n" +
"[다 하고 나서 기록 보내기]\n" +
"1. 게임을 끈다.\n" +
"2. 이 폴더의 \"" + SendLogsFile + "\"를 더블클릭한다.\n" +
"3. 바탕화면에 생긴 LabiHarmony-log-날짜.zip 파일을 보내 준다. (카톡 등)\n" +
"   - 누른 키·화면 이동·오류 기록과 저장 파일만 들어 있어요. 개인 파일은 안 들어가요.\n" +
"   - 이상했던 곳이 있으면 대략 몇 시쯤이었는지 같이 알려 주면 찾기 쉬워요.\n" +
"\n" +
"[기록이 쌓이는 곳]\n" +
"%USERPROFILE%\\" + dataRel + "\n" +
"(PlayJournal·CalmPlay·BandPlay 폴더, Player.log, 저장 파일)\n";
        }

        private const string TesterKeys =
"라비 하모니 테스터용 추가 조작\n" +
"==============================\n" +
"빨리 확인해 보고 싶을 때만 쓰는 키예요. 평소처럼 해 보고 싶으면 누르지 마세요.\n" +
"누른 결과가 저장에 남으니, 새 저장 칸을 하나 만들어 쓰는 것이 좋아요.\n" +
"노트북은 Fn 키를 같이 눌러야 할 수 있어요.\n" +
"\n" +
"[주의] 누르면 바로 되고 되돌릴 수 없어요. 게임을 하다가 잘못 누르지 않게 조심해 주세요.\n" +
"- 마을 F8, F9, F10은 이야기 진행이 바뀌어요. 이야기를 직접 보고 싶으면 누르지 마세요.\n" +
"- 마을 F6은 마지막 장면이 미리 나와요. (저장은 안 바뀌어요)\n" +
"- 마을 F9와 F11, 지도 F9, 서식지 F7은 레벨이나 잠긴 것이 한꺼번에 열려요.\n" +
"\n" +
"[마을에서]\n" +
"F5   멜 300, 모든 재료, 옷장 실타래, 목장 부품 받기 (여러 번 눌러도 돼요)\n" +
"F6   엔딩 장면 미리 보기\n" +
"F7   목장 합주 바로 보기 (목장에 라비 두 마리 이상)\n" +
"F8   \"부치지 못한 편지\" 이야기를 한 장면씩 앞으로\n" +
"F9   폭풍매 이야기 처음부터 (목동 레벨도 올라가요. 악기 공방이 있어야 해요)\n" +
"F10  \"별보다 크게\" 이야기를 한 단계씩 앞으로\n" +
"F11  공연곡 모두 열기\n" +
"F12  하루 한 번 하는 일(공연, 저녁 연주, 상인 등) 다시 하기\n" +
"\n" +
"[지도에서]\n" +
"F8   오늘의 노래 다시 부르기 (하루 한 번 풀기)\n" +
"F9   서식지 네 곳 모두 열기\n" +
"\n" +
"[서식지에서]\n" +
"F1   숨은 라비 덤불 앞으로 이동\n" +
"F2   멜과 재료 조금 받기\n" +
"F3   하고 있는 테이밍 바로 성공\n" +
"F4   사나운 라비 바로 나오기\n" +
"F5   나와 있는 사나운 라비 지치게 하기\n" +
"F6   다음 흔적 앞으로 이동\n" +
"F7   악보 곡 모두 알기\n" +
"F8   다음 구역으로 가는 길 앞으로 이동\n" +
"F9   폭풍 부르기 (폭풍매가 내려앉아요)\n" +
"F10  흔적 우두머리가 조건 없이 나오게 켜기/끄기\n" +
"F11  별똥별이 꼭 떨어지게 켜기/끄기 (다음에 들어가는 구역부터)\n" +
"F12  테이밍한 라비가 늘 색이 다른 루미가 되게 켜기/끄기\n" +
"\n" +
"[첫 화면에서] (처음부터 메뉴에 있어요)\n" +
"\"노래 테스트\"  라비마다 테이밍 노래를 골라 쳐 보기\n" +
"\"공연 테스트\"  모든 공연곡을 골라 쳐 보기 (저장에 안 남아요)\n";

        private static string DefaultOutputFolder(bool tester)
        {
            // 저장소 옆 Builds\LabiHarmony-날짜 (저장소 밖이라 git에 안 잡힌다)
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string parent = Path.GetDirectoryName(repo) ?? repo;
            return Path.Combine(parent, "Builds", (tester ? "LabiHarmony-" : "LabiHarmony-release-") + DateTime.Now.ToString("yyyyMMdd-HHmm"));
        }

        private static string ArgAfter(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        private static long FolderBytes(string dir)
        {
            long total = 0;
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) total += new FileInfo(f).Length;
            return total;
        }
    }
}
