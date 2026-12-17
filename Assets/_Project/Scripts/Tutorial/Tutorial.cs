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
        // 자동 저장 칸과 짝인 진행 파일(SaveSlotRules.TutorialName(AutoSlot)). 직접 저장 칸은 StoreForSlot/LoadForSlot이 따로 둔다.
        private static readonly string FileName = SaveSlotRules.TutorialName(SaveSlotRules.AutoSlot);
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static TutorialFlow flow;

        /// <summary>단계가 바뀌었을 때 울린다. 받는 곳: TutorialDirector(안내 글 새로 만들기).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action Changed;

        /// <summary>
        /// 카드 글에 끼울 세부 글 키({1}, {2} 자리). 예: 새 가락 카드 = 방금 들은 곡의 이름·효과.
        /// 왜: 가락 카드가 들어 본 적 없는 다른 곡 설명만 하고 방금 들은 곡(돌의 노래)의 효과는 없다는 지적(12-17).
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string detailKey1, detailKey2;

        public static string DetailKey1 { get { return detailKey1; } }
        public static string DetailKey2 { get { return detailKey2; } }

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
            detailKey1 = null;
            detailKey2 = null;
        }

        /// <summary>다른 화면이 알려 주는 일 (덤불 살펴보기, 악기 찾음, 친해짐, 사나운 괴물 등). 아무 때나 불러도 된다.</summary>
        public static void Report(TutorialSignal signal)
        {
            if (Flow.OnSignal(signal)) Store();
        }

        /// <summary>세부 글 키를 함께 알린다(카드 글의 {1}, {2} 자리에 들어간다). 카드가 뜰 때의 값을 쓴다.</summary>
        public static void Report(TutorialSignal signal, string detail1, string detail2)
        {
            detailKey1 = detail1;
            detailKey2 = detail2;
            Report(signal);
        }

        /// <summary>
        /// 첫 동료 카드: 데려가는 동료(없으면 목장의 첫 라비)의 이름·능력을 카드에 끼워 알린다.
        /// 부르는 곳: HabitatController(첫 동료가 생긴 뒤 테이밍 결과 창을 닫을 때), TutorialDirector(친해진 라비가 있는 채 마을에 왔을 때).
        /// 카드는 한 번만 뜨므로 두 번째부터는 아무 일도 없다.
        /// </summary>
        public static void ReportCompanion(SaveData save)
        {
            if (save == null || save.Ranch.Count == 0) return;
            MonsterInstance m = save.CompanionIds.Count > 0 ? save.FindMonster(save.CompanionIds[0]) : null;
            if (m == null) m = save.Ranch[0];
            Report(TutorialSignal.CompanionCardReady, "monster." + m.SpeciesId + ".name", "monster." + m.SpeciesId + ".ability");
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
            WriteTo(FilePath);
            if (Changed != null) Changed();
        }

        private static void WriteTo(string path)
        {
            try
            {
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Flow.Data));
                if (File.Exists(path)) File.Replace(tmp, path, null); // 지우고 옮기는 사이에 꺼져도 파일이 남게
                else File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogError("[Tutorial] 튜토리얼 진행을 저장하지 못했어요: " + e.Message);
            }
        }

        private static string SlotPath(int slot)
        {
            return Path.Combine(Application.persistentDataPath, SaveSlotRules.TutorialName(slot));
        }

        /// <summary>직접 저장 칸에 저장할 때 지금 튜토리얼 진행도 그 칸 짝 파일에 적는다(GameRoot.SaveToSlot이 부른다).</summary>
        public static void StoreForSlot(int slot)
        {
            if (!SaveSlotRules.IsManual(slot)) return;
            WriteTo(SlotPath(slot));
        }

        /// <summary>
        /// 저장 칸을 불러올 때 그 칸의 튜토리얼 진행으로 바꾼다(GameRoot.LoadSlot이 부른다). 직접 칸을 부르면 자동 칸 짝(tutorial.json)에도 쓴다
        /// (저장도 자동 칸에 옮겨 쓰므로 짝을 맞춘다). 이 고침 전에 저장한 칸은 짝 파일이 없어 지금 진행을 그대로 쓴다(옛 동작).
        /// </summary>
        public static void LoadForSlot(int slot)
        {
            if (!SaveSlotRules.IsValid(slot)) return;
            if (slot == SaveSlotRules.AutoSlot)
            {
                Load();
                if (Changed != null) Changed();
                return;
            }
            string path = SlotPath(slot);
            if (!File.Exists(path)) return;
            try
            {
                var data = JsonUtility.FromJson<TutorialData>(File.ReadAllText(path));
                if (data == null) return;
                flow = new TutorialFlow(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Tutorial] 저장 칸 " + slot + "의 튜토리얼 진행을 읽지 못해 지금 진행을 그대로 써요: " + e.Message);
                return;
            }
            Store();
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
