// 역할: 게임 전체 행동 기록(플레이 일지). 한 번 Play(또는 개발 빌드 한 번 실행)마다 글 파일 하나에
//       누른 키, 마우스로 누른 칸, 화면 바뀜, 멈춤, 멜·날짜 바뀜, 저장·불러오기, Console(콘솔) 경고·오류를 시각 순서로 적는다.
//       사용자가 "이렇게 했더니 이상했다"고 하면 Claude가 이 파일로 실제 한 일과 게임이 한 일을 나란히 맞춰 본다.
// 붙이는 곳: 없음 (정적 도구). 아무 코드에서 PlayJournal.Write("갈래", "내용")로 부른다. 키·화면은 PlayJournalRecorder가 알아서 적는다.
// 어디에: 에디터에서는 프로젝트 폴더의 Logs/PlayJournal(이미 git 제외 폴더), 공유용 빌드에서는 저장 폴더(persistentDataPath)/PlayJournal.
// 출시 빌드에는 들어가지 않는다: Write는 [Conditional]이라 부르는 줄째로 빠지고(글 만드는 비용도 없음), 몸체도 #if로 빠진다.
//       왜: 사용자 결정("악용 여지가 있으면 실제 게임에는 반영 안 해도 된다"). 기록 파일을 고쳐 무엇을 하는 길은 없지만,
//       출시본에서 디스크에 계속 쓰는 일과 개인 PC 정보가 남는 일을 아예 없앤다.
// 용량: 새 판을 시작할 때 오래된 기록을 지운다(30일, 60개, 합 100MB — PlayJournalRules). 한 판이 20MB를 넘으면 그 판은 그만 쓴다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using Debug = UnityEngine.Debug;

namespace BrambleSong
{
    public static class PlayJournal
    {
#if UNITY_EDITOR || LABI_TESTER
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static StreamWriter writer;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string currentPath;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static long bytesWritten;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool stopped; // 못 열었거나 한 판 상한을 넘었다 → 이 판은 더 쓰지 않는다
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool writing; // 쓰다가 경고를 내면 그 경고가 다시 기록으로 들어오는 되돌이를 막는다

        // 빠른 Play라 지난 Play의 열린 파일이 남을 수 있다. 닫고 새 판으로 시작한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CloseQuietly();
            currentPath = null;
            bytesWritten = 0;
            stopped = false;
            writing = false;
        }
#endif

        /// <summary>기록 폴더 경로.</summary>
        public static string Folder
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "PlayJournal"));
#else
                return Path.Combine(Application.persistentDataPath, "PlayJournal");
#endif
            }
        }

        /// <summary>
        /// 한 줄 적는다. 갈래는 짧은 한국어("키", "화면", "저장" 등). 매 프레임 부르지 않는다(사건이 생길 때만).
        /// 출시 빌드에서는 이 호출 줄이 통째로 빠진다([Conditional]: 두 표시 중 하나라도 켜져 있으면 남는다).
        /// </summary>
        [Conditional("UNITY_EDITOR"), Conditional("LABI_TESTER")]
        public static void Write(string category, string text)
        {
#if UNITY_EDITOR || LABI_TESTER
            if (stopped || writing || !TesterMode.On) return;
            writing = true;
            try
            {
                if (writer == null && !Open()) return;
                string line = PlayJournalRules.FormatLine(DateTime.Now, Time.unscaledTimeAsDouble, Time.frameCount, category, text);
                writer.WriteLine(line);
                // 한국어가 섞여 바이트 수가 글자 수보다 크다. 정확할 필요는 없어 글자 수 ×2로 넉넉히 센다.
                bytesWritten += (line.Length + 1) * 2L;
                if (bytesWritten > PlayJournalRules.MaxSessionBytes)
                {
                    writer.WriteLine("[기록] 이 판의 기록이 " + (PlayJournalRules.MaxSessionBytes / (1024 * 1024)) + "MB를 넘어 여기서 멈춤");
                    CloseQuietly();
                    stopped = true;
                }
            }
            catch (Exception e)
            {
                stopped = true;
                CloseQuietly();
                Debug.LogWarning("플레이 기록을 못 썼어요(게임은 계속): " + e.Message);
            }
            finally
            {
                writing = false;
            }
#endif
        }

        /// <summary>쌓아 둔 줄을 파일에 내보낸다. PlayJournalRecorder가 1초마다, 창을 떠날 때, 끝날 때 부른다.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("LABI_TESTER")]
        public static void Flush()
        {
#if UNITY_EDITOR || LABI_TESTER
            try { if (writer != null) writer.Flush(); }
            catch (Exception) { stopped = true; CloseQuietly(); }
#endif
        }

        /// <summary>판을 끝낸다(Play 멈춤·게임 종료). 이 판에서는 더 쓰지 않는다.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("LABI_TESTER")]
        public static void Close()
        {
#if UNITY_EDITOR || LABI_TESTER
            if (writer != null)
            {
                try { writer.WriteLine(PlayJournalRules.FormatLine(DateTime.Now, Time.unscaledTimeAsDouble, Time.frameCount, "끝", "기록 닫음")); }
                catch (Exception) { }
            }
            CloseQuietly();
            // 닫은 뒤에는 이 판에서 다시 열지 않는다: Play를 멈출 때 다른 오브젝트의 OnDestroy가 경고를 내면
            // 새 파일이 생기는 일을 막는다(작업 규칙 2번: 종료 중에는 서비스를 다시 만들지 않는다). 다음 Play는 ResetStatics가 푼다.
            stopped = true;
#endif
        }

#if UNITY_EDITOR || LABI_TESTER
        private static bool Open()
        {
            string dir = Folder;
            Directory.CreateDirectory(dir);
            string name = PlayJournalRules.FileName(DateTime.Now);
            string path = Path.Combine(dir, name);
            // 같은 초에 두 번 열리면(빠르게 Play 두 번) 뒤에 번호를 붙인다.
            for (int i = 2; File.Exists(path) && i < 100; i++)
                path = Path.Combine(dir, name.Substring(0, name.Length - PlayJournalRules.FileExtension.Length) + "-" + i + PlayJournalRules.FileExtension);

            // FileShare.ReadWrite: 게임이 도는 동안에도 메모장 등으로 열어 볼 수 있게.
            var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            writer = new StreamWriter(stream, new UTF8Encoding(false), 16 * 1024);
            currentPath = path;
            bytesWritten = 0;
            Prune(dir, Path.GetFileName(path));
            return true;
        }

        /// <summary>오래된 기록 지우기(용량 규칙). 지금 쓰는 파일은 남긴다. 실패해도 게임은 계속.</summary>
        private static void Prune(string dir, string keepName)
        {
            try
            {
                var list = new List<JournalFileInfo>();
                var now = DateTime.Now;
                foreach (var path in Directory.GetFiles(dir, PlayJournalRules.FilePrefix + "*" + PlayJournalRules.FileExtension))
                {
                    var info = new FileInfo(path);
                    list.Add(new JournalFileInfo(info.Name, info.Length, (now - info.LastWriteTime).TotalDays));
                }
                var delete = PlayJournalRules.FilesToDelete(list, keepName, PlayJournalRules.MaxFiles, PlayJournalRules.MaxTotalBytes, PlayJournalRules.MaxAgeDays);
                for (int i = 0; i < delete.Count; i++) File.Delete(Path.Combine(dir, delete[i]));
            }
            catch (Exception e)
            {
                Debug.LogWarning("지난 플레이 기록을 못 지웠어요(게임은 계속): " + e.Message);
            }
        }

        private static void CloseQuietly()
        {
            if (writer == null) return;
            try { writer.Flush(); writer.Dispose(); }
            catch (Exception) { }
            writer = null;
        }

        /// <summary>지금 쓰는 파일 경로(없으면 null). 시험용 메뉴가 경로를 보여 줄 때 쓴다.</summary>
        public static string CurrentPath { get { return currentPath; } }
#endif
    }
}
