// 역할: 옵션 값을 settings.json에서 읽고 쓰고, 화면·소리·언어에 실제로 적용하는 창구.
// 붙이는 곳: 없음 (정적 도구). Play를 누르면 씬이 뜨기 전에 스스로 읽고 적용한다 (RuntimeInitializeOnLoadMethod).
// 다른 코드는 값만 읽는다: GameSettings.ScreenShake, GameSettings.AudioOffsetMs, GameSettings.MusicGain, GameSettings.SfxGain.
// 옵션 화면은 Data를 바꾼 뒤 Commit()을 부른다. 그러면 적용 + 저장 + Changed 알림이 한 번에 된다.
// 저장(save.json)과 파일을 나눈 이유: 새로 시작해서 저장을 지워도 옵션은 남아야 하기 때문이다.
using System;
using System.IO;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Settings
{
    public static class GameSettings
    {
        private const string FileName = "settings.json";

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static SettingsData data;

        /// <summary>
        /// 옵션이 바뀌어 적용된 뒤 울린다.
        /// 받는 곳: 옵션 화면(칸 글자 새로 쓰기), 소리 스레드의 음악·효과음 재생기(MusicGain·SfxGain 다시 읽기).
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action Changed;

        public static SettingsData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static bool ScreenShake { get { return Data.ScreenShake; } }
        public static bool LightningFlash { get { return Data.LightningFlash; } }
        public static bool ShowConcertFx { get { return Data.ShowConcertFx; } }
        public static bool ShowLyrics { get { return Data.ShowLyrics; } }
        public static bool ShowLyricTranslation { get { return Data.ShowLyricTranslation; } }
        public static LyricPlace LyricPlace { get { return Data.LyricPlace; } }
        public static StageBackdrop StageBackdrop { get { return Data.StageBackdrop; } }
        public static int RoadClear { get { return Data.RoadClear; } }
        public static float NoteHitGain { get { return SettingsRules.NoteHitGain(Data.NoteHitVolume); } }
        public static bool CallToggle { get { return Data.CallToggle; } }
        public static int AudioOffsetMs { get { return Data.AudioOffsetMs; } }

        /// <summary>배경음 크기(0~1). 전체 음량은 AudioListener.volume에 이미 들어가 있으니 곱하지 않는다.</summary>
        public static float MusicGain { get { return SettingsRules.VolumeToGain(Data.MusicVolume); } }
        public static float SfxGain { get { return SettingsRules.VolumeToGain(Data.SfxVolume); } }

        private static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            data = null;
            Changed = null;
            screenCheckAt = 0;
            screenApplied = false;
        }

        // 첫 화면이 뜨기 전에 언어·프레임 제한을 맞춰야 깜빡이며 바뀌지 않는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Apply(Data, true);
        }

        public static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath));
                    if (loaded != null && SettingsRules.Migrate(loaded)) data = loaded;
                    else Debug.LogWarning("[Settings] 읽을 수 없는 옵션 파일이라 기본값으로 시작해요");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] 옵션 파일을 읽다 오류가 나서 기본값으로 시작해요: " + e.Message);
            }
            if (data == null) data = new SettingsData();
            SettingsRules.Sanitize(data);
        }

        /// <summary>바꾼 값을 적용하고 저장하고 알린다. 옵션 화면에서 칸 하나를 바꿀 때마다 부른다.</summary>
        public static void Commit()
        {
            SettingsRules.Sanitize(Data);
            Apply(Data, false);
            Store();
            if (Changed != null) Changed();
        }

        /// <summary>기본값으로 되돌린다. 언어와 키 설정은 남긴다 (키는 조작 탭의 따로 된 버튼으로 되돌린다).</summary>
        public static void ResetToDefaults()
        {
            var keep = Data;
            data = new SettingsData { Language = keep.Language, KeyBindings = keep.KeyBindings };
            Commit();
        }

        private static void Store()
        {
            try
            {
                // 쓰는 도중 꺼져도 옛 파일이 남게, 임시 파일에 쓴 뒤 바꿔 끼운다 (SaveService와 같은 방식).
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); // 지우고 옮기는 사이에 꺼져도 파일이 남게
                else File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Settings] 옵션을 저장하지 못했어요: " + e.Message);
            }
        }

        private static void Apply(SettingsData d, bool firstTime)
        {
            // 수직동기화를 켜면 targetFrameRate는 무시된다. 끄면 고른 프레임 제한을 쓴다.
            RememberEditorVSync();
            QualitySettings.vSyncCount = d.VSync ? 1 : 0;
            Application.targetFrameRate = SettingsRules.TargetFrameRate(d);

            AudioListener.volume = SettingsRules.VolumeToGain(d.MasterVolume);

            Loc.SetLanguage(d.Language >= 0 ? LanguageCodes.Sanitize(d.Language) : Loc.DetectSystemLanguage());

            // 에디터 Game 창 크기는 바꾸지 않는다 (에디터에서는 해상도 적용이 무시되고 경고만 난다).
            if (!Application.isEditor) ApplyScreen(d, firstTime);
        }

        // 왜: 에디터에서 Play 중에 QualitySettings를 바꾸면 Play를 멈춰도 되돌아가지 않고
        // ProjectSettings/QualitySettings.asset에 저장되어 GitHub Desktop 변경 목록에 뜬다(작업 규칙 4번).
        // 그래서 처음 바꾸기 전 값을 기억해 두었다가 Play를 멈출 때 되돌린다. 빌드에서는 아무 일도 안 한다.
#if UNITY_EDITOR
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int editorVSyncBeforePlay = -1;

        private static void RememberEditorVSync()
        {
            if (editorVSyncBeforePlay >= 0) return;
            editorVSyncBeforePlay = QualitySettings.vSyncCount;
            UnityEditor.EditorApplication.playModeStateChanged += RestoreEditorVSync;
        }

        private static void RestoreEditorVSync(UnityEditor.PlayModeStateChange change)
        {
            if (change != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= RestoreEditorVSync;
            QualitySettings.vSyncCount = editorVSyncBeforePlay;
            editorVSyncBeforePlay = -1;
        }
#else
        private static void RememberEditorVSync() { }
#endif

        private static void ApplyScreen(SettingsData d, bool firstTime)
        {
            var mode = ToUnityMode(d.WindowMode);
            var size = CurrentSize(d);
            int width = size.Width;
            int height = size.Height;
            // 화면 칸이 그대로면 건드리지 않는다. 왜: 음량·키 같은 다른 칸을 바꿀 때마다 창을 다시 맞춰, 옮겨 둔 창이 움직이거나 화면이 끊길 수 있었다.
            if (screenApplied && appliedSize.Width == width && appliedSize.Height == height && appliedMode == d.WindowMode) return;
            screenApplied = true;
            appliedSize = size;
            appliedMode = d.WindowMode;
            // 처음 켤 때 이미 같은 상태면 다시 설정하지 않는다 (창이 한 번 깜빡이는 것을 막는다).
            if (firstTime && Screen.width == width && Screen.height == height && Screen.fullScreenMode == mode) return;
            Screen.SetResolution(width, height, mode);
            screenCheckAt = Time.realtimeSinceStartupAsDouble + ScreenCheckDelay;
        }

        // 마지막으로 맞춘 화면 칸 (빠른 Play에서는 ResetStatics가 screenApplied를 되돌려 나머지도 안 쓰인다)
        [NoAutoStaticsCleanup]
        private static bool screenApplied;
        [NoAutoStaticsCleanup]
        private static ScreenSize appliedSize;
        [NoAutoStaticsCleanup]
        private static WindowMode appliedMode;

        private const double ScreenCheckDelay = 0.5; // 창이 새 크기로 바뀌는 데 몇 프레임이 걸린다
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static double screenCheckAt; // 0 = 확인할 것 없음

        /// <summary>
        /// 화면 크기를 바꾼 뒤 정말 바뀌었는지 한 번 확인하고, 아니면 한 번만 다시 바꾼다. UiRoot가 매 프레임 부른다(평소엔 숫자 하나만 본다).
        /// 왜: 화면 모드와 크기를 한꺼번에 바꾸면 Unity가 크기를 무시하고 전 크기로 남는 일이 있다(Unity 오류 UUM-114407).
        /// </summary>
        public static void TickScreenCheck()
        {
            if (screenCheckAt <= 0 || Time.realtimeSinceStartupAsDouble < screenCheckAt) return;
            screenCheckAt = 0;
            var size = CurrentSize(Data);
            var mode = ToUnityMode(Data.WindowMode);
            if (Screen.width == size.Width && Screen.height == size.Height && Screen.fullScreenMode == mode) return;
            Screen.SetResolution(size.Width, size.Height, mode);
        }

        /// <summary>지금 모니터 크기.</summary>
        public static ScreenSize MonitorSize { get { return new ScreenSize(Display.main.systemWidth, Display.main.systemHeight); } }

        /// <summary>지금 옵션으로 실제 쓰는 화면 크기(옵션 화면 글자도 이 값을 쓴다).</summary>
        public static ScreenSize CurrentSize(SettingsData d)
        {
            return ResolutionRules.Effective(d.WindowMode, d.ResolutionWidth, d.ResolutionHeight, MonitorSize);
        }

        private static FullScreenMode ToUnityMode(WindowMode mode)
        {
            switch (mode)
            {
                case WindowMode.Windowed: return FullScreenMode.Windowed;
                // 전체 화면도 ExclusiveFullScreen(모니터 독점)을 쓰지 않는다. 독점 방식은 다른 창·모니터를 누르거나 알림이 뜨면
                // Windows가 게임을 최소화한다(12-26 테스터 "전체 화면이 내려감"). 이 방식도 고른 해상도로 그려 화면에 꽉 채운다.
                default: return FullScreenMode.FullScreenWindow;
            }
        }
    }
}
