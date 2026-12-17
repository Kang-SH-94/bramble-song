// 역할: 튜토리얼 창구. 다른 화면 코드는 일이 일어나면 Tutorial.Report(TutorialSignal.X)만 부른다.
//       진행은 tutorial.json에 저장한다 (저장 파일 save.json과 나눠, 여러 스레드가 함께 고치는 SaveData를 건드리지 않으려고).
// 붙이는 곳: 없음 (정적 도구). 화면 그리기와 단계 확인은 TutorialDirector가 맡는다.
// 받는 쪽 확인 (작업 규칙 2번): Report는 TutorialDirector가 읽는 Flow로 바로 들어간다. 이벤트가 아니라 함수라 받는 쪽이 없어 사라질 일이 없다.
using System;
using System.IO;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Guide
{
    public static class Tutorial
    {
        private const string FileName = "tutorial.json";
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static TutorialFlow flow;

        /// <summary>단계가 바뀌었을 때 울린다. 받는 곳: TutorialDirector(안내 글 새로 만들기).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action Changed;

        private static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static TutorialFlow Flow
        {
            get
            {
                if (flow == null) Load();
                return flow;
            }
        }

        /// <summary>옵션에서 튜토리얼을 끈 상태면 안내를 보이지 않는다 (기능 스위치 겸용).</summary>
        public static bool Enabled { get { return GameSettings.Data.ShowTutorial; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            flow = null;
            Changed = null;
        }

        /// <summary>다른 화면이 알려 주는 일 (덤불 살펴보기, 악기 찾음, 친해짐, 사나운 괴물 등). 아무 때나 불러도 된다.</summary>
        public static void Report(TutorialSignal signal)
        {
            if (Flow.OnSignal(signal)) Store();
        }

        /// <summary>새로 시작할 때 처음부터 다시 가르친다 (GameRoot.NewGame이 부른다).</summary>
        public static void ResetForNewGame()
        {
            flow = new TutorialFlow(new TutorialData());
            Store();
        }

        public static void SkipAll()
        {
            Flow.Skip();
            Store();
            // 튜토리얼을 건너뛴 사람(2회차 이상)은 배우는 조건 없이 빈터·샘가부터 연다 (HabitatUnlockRules).
            var root = GameRoot.Instance;
            if (root != null && root.Save != null && root.Save.HabitatUnlock == (int)HabitatUnlockMode.Tutorial)
            {
                root.Save.HabitatUnlock = (int)HabitatUnlockMode.Skipped;
                root.StoreSave();
            }
        }

        internal static void Store()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Flow.Data));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); // 지우고 옮기는 사이에 꺼져도 파일이 남게
                else File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Tutorial] 튜토리얼 진행을 저장하지 못했어요: " + e.Message);
            }
            if (Changed != null) Changed();
        }

        private static void Load()
        {
            TutorialData data = null;
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<TutorialData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Tutorial] 튜토리얼 진행 파일을 읽지 못해 처음부터 해요: " + e.Message);
            }
            flow = new TutorialFlow(data);
        }
    }
}
