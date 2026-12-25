// 역할: 플레이 일지(PlayJournal)에 "저절로 보이는 것"을 적는다: 누른 키(행동 이름 + 지금 키), 이동 방향 바뀜, 화면 바뀜,
//       멈춤/이어서, 창 포커스, 멜·날짜 바뀜, 재료·건물 단계·악기·악기 등급·동료 칸 바뀜(재화 개편 때 무엇을 사고 지었는지 몰랐다), Console(콘솔)의 경고·오류, 판 시작 정보(버전·해상도·언어·저장 상태).
// 붙이는 곳: 없음. Play를 누르면 스스로 만들어진다(DontDestroyOnLoad). 테스터 버전(TesterMode)에서만 있다(출시 빌드에는 이 클래스가 없다).
// 성능: Update는 행동 목록(미리 만든 배열)을 훑으며 눌림만 본다. 새 메모리는 실제로 무언가 바뀐 프레임에만 쓴다(작업 규칙 1번).
#if UNITY_EDITOR || LABI_TESTER
using System;
using BrambleSong.Controls;
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public sealed class PlayJournalRecorder : MonoBehaviour
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static PlayJournalRecorder instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null || !TesterMode.On) return;
            var go = new GameObject("PlayJournalRecorder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PlayJournalRecorder>();
        }

        [Tooltip("쌓아 둔 기록을 파일로 내보내는 간격(초). 짧으면 디스크를 자주 쓰고, 길면 멈춤(강제 종료) 때 끝부분을 잃는다.")]
        [SerializeField] private float flushInterval = 1f;
        [Tooltip("오류 줄에 함께 적을 호출 위치(스택) 줄 수. 어디서 났는지 찾는 데 쓴다.")]
        [SerializeField] private int stackLines = 3;

        // 눌림을 볼 행동들. GameInput이 행동을 새로 만들면(Play마다) Move가 바뀌므로 그때 다시 모은다.
        private InputAction cachedMove;
        private InputAction[] buttons = new InputAction[0];
        private bool[] logRelease = new bool[0]; // 떼기도 적을 행동(리듬 키·살금살금: 길게 누르기를 보려고)

        private string lastMoveDir = "멈춤";
        private bool screenKnown;
        private GameScreen lastScreen;
        private bool lastPaused;
        private int lastCoins = int.MinValue;
        private int lastDay = int.MinValue;
        // 재화 쓴 곳·얻은 곳: 멜만 적으면 무엇을 지었는지 짐작해야 했다(12-17 재화 개편 분석). 바뀐 값만 적는다.
        private SaveData lastSave;
        private readonly int[] lastMaterials = new int[CraftMaterials.Count];
        private readonly int[] lastBuildings = new int[BuildingCount];
        private readonly int[] lastGrades = new int[InstrumentCount];
        private readonly bool[] lastOwned = new bool[InstrumentCount];
        private int lastSlots;
        private const int BuildingCount = (int)BuildingId.Stage + 1;
        private const int InstrumentCount = (int)Instrument.Harp + 1;
        private float nextFlush;

        private void OnEnable()
        {
            Application.logMessageReceived += OnLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= OnLog;
        }

        private void Start()
        {
            PlayJournal.Write("시작", "게임 " + Application.version + " · Unity " + Application.unityVersion
                + " · " + SystemInfo.operatingSystem + " · 화면 " + Screen.width + "x" + Screen.height
                + " · 언어 " + BrambleSong.Localization.Loc.Current);
#if UNITY_EDITOR
            PlayJournal.Write("시작", "에디터 Play");
#else
            PlayJournal.Write("시작", "공유용 빌드");
#endif
        }

        private void Update()
        {
            WatchInput();
            WatchGame();
            if (Time.unscaledTime >= nextFlush)
            {
                nextFlush = Time.unscaledTime + flushInterval;
                PlayJournal.Flush();
            }
        }

        private void WatchInput()
        {
            if (GameInput.Move == null) return; // 아직 행동이 만들어지기 전
            if (GameInput.Move != cachedMove) CacheActions();

            for (int i = 0; i < buttons.Length; i++)
            {
                var a = buttons[i];
                if (a == null) continue;
                if (a.WasPressedThisFrame()) PlayJournal.Write("키", a.name + " [" + GameInput.KeyLabel(a) + "] 누름");
                else if (logRelease[i] && a.WasReleasedThisFrame()) PlayJournal.Write("키", a.name + " 뗌");
            }

            var move = GameInput.Move.ReadValue<Vector2>();
            string dir = PlayJournalRules.Direction(move.x, move.y); // 고정 글이라 할당 없음
            if (!ReferenceEquals(dir, lastMoveDir))
            {
                lastMoveDir = dir;
                PlayJournal.Write("이동", dir);
            }
        }

        /// <summary>눌림을 볼 버튼 행동을 한 번 모은다(매 프레임 찾지 않으려고). Move·Navigate(방향 값)는 따로 본다.</summary>
        private void CacheActions()
        {
            cachedMove = GameInput.Move;
            var list = new System.Collections.Generic.List<InputAction>();
            var release = new System.Collections.Generic.List<bool>();
            Action<InputAction, bool> add = (a, r) => { if (a != null) { list.Add(a); release.Add(r); } };
            add(GameInput.Sneak, true);
            if (GameInput.Play != null) foreach (var a in GameInput.Play) add(a, false);
            if (GameInput.Rhythm != null) foreach (var a in GameInput.Rhythm) add(a, true);
            add(GameInput.SwitchInstrument, false);
            add(GameInput.Interact, false);
            add(GameInput.Cheer, false);
            add(GameInput.Instrument, false);
            add(GameInput.Dex, false);
            add(GameInput.Pause, false);
            add(GameInput.Confirm, false);
            add(GameInput.Cancel, false);
            add(GameInput.TabPrev, false);
            add(GameInput.TabNext, false);
            buttons = list.ToArray();
            logRelease = release.ToArray();
        }

        private void WatchGame()
        {
            var root = GameRoot.Instance;
            if (root != null)
            {
                if (!screenKnown || root.Current != lastScreen)
                {
                    screenKnown = true;
                    lastScreen = root.Current;
                    PlayJournal.Write("화면", root.Current.ToString());
                }
                var save = root.Save;
                if (save != null)
                {
                    if (save.Coins != lastCoins)
                    {
                        PlayJournal.Write("멜", lastCoins == int.MinValue ? save.Coins.ToString() : lastCoins + " → " + save.Coins);
                        lastCoins = save.Coins;
                    }
                    if (save.Day != lastDay)
                    {
                        PlayJournal.Write("날짜", save.Day + "일째");
                        lastDay = save.Day;
                    }
                    WatchEconomy(save);
                }
            }

            bool paused = BrambleSong.UI.PauseService.IsPaused;
            if (paused != lastPaused)
            {
                lastPaused = paused;
                PlayJournal.Write("멈춤", paused ? "멈춤" : "이어서");
            }
        }

        /// <summary>
        /// 재료·건물·악기·동료 칸이 바뀌면 적는다. 저장이 바뀌면(새로 시작·불러오기) 지금 값을 한 줄로 적고 기준을 새로 잡는다.
        /// 숫자 비교만 매 프레임 하고, 글은 바뀐 프레임에만 만든다.
        /// </summary>
        private void WatchEconomy(SaveData save)
        {
            bool fresh = !ReferenceEquals(save, lastSave);
            if (fresh)
            {
                lastSave = save;
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < CraftMaterials.Count; i++)
                {
                    lastMaterials[i] = save.MaterialCount((CraftMaterial)i);
                    if (lastMaterials[i] != 0) sb.Append((CraftMaterial)i).Append(' ').Append(lastMaterials[i]).Append(' ');
                }
                for (int i = 0; i < BuildingCount; i++)
                {
                    lastBuildings[i] = save.LevelOf((BuildingId)i);
                    if (lastBuildings[i] != 0) sb.Append((BuildingId)i).Append(" Lv").Append(lastBuildings[i]).Append(' ');
                }
                for (int i = 0; i < InstrumentCount; i++)
                {
                    lastOwned[i] = save.OwnedInstruments.Contains((Instrument)i);
                    lastGrades[i] = save.InstrumentGradeOf((Instrument)i);
                    if (lastOwned[i]) sb.Append((Instrument)i).Append(" 등급").Append(lastGrades[i]).Append(' ');
                }
                lastSlots = save.CompanionSlots;
                sb.Append("동료칸 ").Append(lastSlots);
                PlayJournal.Write("가진 것", sb.ToString());
                return;
            }
            for (int i = 0; i < CraftMaterials.Count; i++)
            {
                int n = save.MaterialCount((CraftMaterial)i);
                if (n == lastMaterials[i]) continue;
                PlayJournal.Write("재료", (CraftMaterial)i + " " + lastMaterials[i] + " → " + n);
                lastMaterials[i] = n;
            }
            for (int i = 0; i < BuildingCount; i++)
            {
                int lv = save.LevelOf((BuildingId)i);
                if (lv == lastBuildings[i]) continue;
                PlayJournal.Write("건물", (BuildingId)i + " Lv" + lastBuildings[i] + " → Lv" + lv);
                lastBuildings[i] = lv;
            }
            for (int i = 0; i < InstrumentCount; i++)
            {
                bool owned = save.OwnedInstruments.Contains((Instrument)i);
                if (owned != lastOwned[i])
                {
                    PlayJournal.Write("악기", (Instrument)i + (owned ? " 만듦" : " 없어짐"));
                    lastOwned[i] = owned;
                }
                int g = save.InstrumentGradeOf((Instrument)i);
                if (g != lastGrades[i])
                {
                    PlayJournal.Write("악기", (Instrument)i + " 등급 " + lastGrades[i] + " → " + g);
                    lastGrades[i] = g;
                }
            }
            if (save.CompanionSlots != lastSlots)
            {
                PlayJournal.Write("동료칸", lastSlots + " → " + save.CompanionSlots);
                lastSlots = save.CompanionSlots;
            }
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            string kind;
            switch (type)
            {
                case LogType.Error: kind = "오류"; break;
                case LogType.Exception: kind = "예외"; break;
                case LogType.Assert: kind = "단정"; break;
                case LogType.Warning: kind = "경고"; break;
                default: kind = "알림"; break;
            }
            string text = message != null && message.Length > 600 ? message.Substring(0, 600) + "…" : message;
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !string.IsNullOrEmpty(stackTrace))
                text += "  @ " + FirstLines(stackTrace, stackLines);
            PlayJournal.Write(kind, text);
        }

        private static string FirstLines(string s, int count)
        {
            int idx = -1;
            for (int i = 0; i < count; i++)
            {
                int next = s.IndexOf('\n', idx + 1);
                if (next < 0) return s.Trim();
                idx = next;
            }
            return s.Substring(0, idx).Trim();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            PlayJournal.Write("창", hasFocus ? "돌아옴" : "떠남(다른 창)");
            if (!hasFocus) PlayJournal.Flush();
        }

        private void OnApplicationQuit()
        {
            PlayJournal.Close();
        }

        private void OnDestroy()
        {
            // Play 멈춤 때 OnApplicationQuit 뒤에 온다. 이미 닫혔으면 아무 일도 안 한다.
            PlayJournal.Close();
            if (instance == this) instance = null;
        }
    }
}
#endif
