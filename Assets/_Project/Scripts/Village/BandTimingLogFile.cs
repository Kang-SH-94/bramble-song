// 역할: 공연 누른 기록(BandTimingLog)을 CSV 파일로 쓴다.
// 붙이는 곳: 없음 (정적 함수). BandConcert가 한 판이 끝날 때 부른다.
// 어디에: 에디터에서는 프로젝트 폴더의 Logs/BandPlay(이미 git 제외 폴더), 빌드에서는 저장 폴더(persistentDataPath)/BandPlay.
//         사용자가 GitHub Desktop 옆 프로젝트 폴더에서 바로 찾아 보낼 수 있게 에디터는 프로젝트 안에 둔다.
// 오래된 파일은 최근 MaxFiles개만 남긴다(용량 규칙).
using System;
using System.IO;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class BandTimingLogFile
    {
        private const int MaxFiles = 40;

        /// <summary>기록 폴더 경로.</summary>
        public static string Folder
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "BandPlay"));
#else
                return Path.Combine(Application.persistentDataPath, "BandPlay");
#endif
            }
        }

        /// <summary>파일로 쓰고 경로를 돌려준다. 못 쓰면 경고 한 번과 null(게임은 계속). 테스터 버전이 아니면 쓰지 않고 null.</summary>
        public static string Write(BandTimingLog log)
        {
#if UNITY_EDITOR || LABI_TESTER // 출시 빌드는 디스크에 기록을 남기지 않는다(플레이 일지와 같은 까닭)
            if (!TesterMode.On) return null;
            try
            {
                string dir = Folder;
                Directory.CreateDirectory(dir);
                string name = "band-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture)
                    + "-" + log.SongName + "-" + log.Difficulty + ".csv";
                string path = Path.Combine(dir, name);
                File.WriteAllText(path, log.ToCsv());
                PlayJournal.Write("기록 파일", "공연 판정 기록 " + name); // 플레이 일지에서 이 CSV를 찾아 맞춰 보게
                Prune(dir);
                return path;
            }
            catch (Exception e)
            {
                Debug.LogWarning("공연 기록 파일을 못 썼어요: " + e.Message);
                return null;
            }
#else
            return null;
#endif
        }

#if UNITY_EDITOR || LABI_TESTER
        private static void Prune(string dir)
        {
            var files = Directory.GetFiles(dir, "band-*.csv");
            if (files.Length <= MaxFiles) return;
            Array.Sort(files, StringComparer.Ordinal); // 이름이 날짜 순
            for (int i = 0; i < files.Length - MaxFiles; i++) File.Delete(files[i]);
        }
#endif
    }
}
