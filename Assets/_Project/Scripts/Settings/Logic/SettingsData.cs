// 역할: 옵션 값(화면, 소리, 언어, 키 설정)과 그 값을 허용 범위로 바로잡는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일 읽기·쓰기와 실제 적용은 Unity 쪽 GameSettings가 맡는다.
// 저장 파일(settings.json)에 버전을 넣고, 형식이 바뀌면 Migrate에서 옮긴다 (작업 규칙 8번).
using System;

namespace BrambleSong.Logic
{
    /// <summary>화면 모드. 옵션 파일에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum WindowMode
    {
        Fullscreen = 0, // 전체 화면 (고른 해상도로 그려 모니터에 꽉 차게 늘린다. 다른 창을 눌러도 내려가지 않는다)
        Borderless = 1, // 테두리 없는 창 (Alt+Tab이 빠르다, 기본값)
        Windowed = 2,
    }

    /// <summary>공연창에서 가사 자막이 놓이는 자리. 옵션 파일에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum LyricPlace
    {
        Bottom = 0, // 화면 맨 아래 가운데 (기본값)
        UnderPads = 1, // 누르는 자리 바로 아래
        Side = 2, // 노트 길 오른쪽 옆
        Top = 3, // 화면 맨 위
    }

    /// <summary>공연창 뒤에 깔리는 배경. 옵션 파일에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum StageBackdrop
    {
        Picture = 0, // 무대 그림 + 라비 + 관객 + 조명 (기본값)
        Dark = 1, // 어두운 바탕만
        DarkWithLabi = 2, // 어두운 바탕 + 함께 공연하는 라비
        DimPicture = 3, // 무대 그림을 아주 어둡게
    }

    [Serializable]
    public sealed class SettingsData
    {
        public const int CurrentVersion = 4;

        public int Version = CurrentVersion;

        /// <summary>Language 숫자. -1이면 아직 안 골랐다는 뜻이라 컴퓨터 언어를 따른다.</summary>
        public int Language = -1;

        public WindowMode WindowMode = WindowMode.Borderless;
        /// <summary>0이면 모니터 해상도를 그대로 쓴다.</summary>
        public int ResolutionWidth;
        public int ResolutionHeight;

        /// <summary>직접 고른 프레임 수(0 = 제한 없음). VSync가 켜져 있으면 쓰이지 않는다. 옵션 화면은 둘을 "프레임" 한 줄로 보여 준다(SettingsRules.PickFrameChoice).</summary>
        public int FrameLimit = 60;
        /// <summary>모니터 주사율에 맞춤(수직동기화).</summary>
        public bool VSync = true;

        /// <summary>음량 0~100.</summary>
        public int MasterVolume = 70;
        public int MusicVolume = 60;
        public int SfxVolume = 70;

        /// <summary>판정 때 소리 지연을 얼마나 보정할지(ms). +면 늦게 누른 것도 맞게 친다.</summary>
        public int AudioOffsetMs;

        /// <summary>화면 흔들림 (작업 규칙 10번: 끌 수 있어야 한다).</summary>
        public bool ScreenShake = true;

        /// <summary>폭풍 때 번개 빛(약하게 밝아짐). 끄면 천둥과 비바람만 남는다 (작업 규칙 10번: 끌 수 있어야 한다). 옛 옵션 파일엔 없는 값이라 기본 true로 읽힌다.</summary>
        public bool LightningFlash = true;

        /// <summary>공연창의 화려한 효과(날리는 꽃·별, 퍼지는 빛, 흔들리는 조명). 끄면 노트와 무대 그림만 남는다 (작업 규칙 10번: 끌 수 있어야 한다). 옛 옵션 파일엔 없는 값이라 기본 true로 읽힌다.</summary>
        public bool ShowConcertFx = true;

        /// <summary>튜토리얼 안내를 보일지. 끄면 남은 단계를 건너뛴다 (옛 옵션 파일엔 없는 값이라 기본 true로 읽힌다).</summary>
        public bool ShowTutorial = true;

        /// <summary>Input System의 바뀐 키 목록(SaveBindingOverridesAsJson 결과). 비어 있으면 기본 키.</summary>
        public string KeyBindings = string.Empty;

        /// <summary>박자 맞춰 보기를 한 번 했는지(또는 열고 닫았는지). false면 첫 공연 전에 한 번 띄운다. 끝에 덧붙인 칸이라 옛 설정 파일은 false로 읽힌다.</summary>
        public bool CalibrationDone;

        /// <summary>무대를 지은 뒤 박자 맞춰 보기를 한 번 띄웠는지(StageCalibrationRules). 끝에 덧붙인 칸이라 옛 설정 파일은 false로 읽혀, 이미 맞춰 본 사람도 무대에서 한 번 더 맞춘다.</summary>
        public bool StageCalibrationAsked;

        /// <summary>노래에 맞춰 가사 한 줄을 보일지(공연 화면·무대 창 미리 듣기). 옛 옵션 파일엔 없는 값이라 기본 true로 읽힌다.</summary>
        public bool ShowLyrics = true;
        /// <summary>노래가 게임 언어와 다를 때 번역 줄도 보일지. ShowLyrics가 꺼져 있으면 뜻이 없다.</summary>
        public bool ShowLyricTranslation = true;
        /// <summary>공연창 자막 자리. 옛 옵션 파일엔 없는 값이라 기본(맨 아래)으로 읽힌다.</summary>
        public LyricPlace LyricPlace = LyricPlace.Bottom;

        /// <summary>공연창 배경. 그림이 노트 보기를 방해한다는 사람이 있어 고를 수 있다. 옛 옵션 파일엔 없는 값이라 기본(무대 그림)으로 읽힌다.</summary>
        public StageBackdrop StageBackdrop = StageBackdrop.Picture;

        /// <summary>버전 2까지 쓰던 "노트 치는 소리" 켜짐/꺼짐. 지금은 NoteHitVolume(0 = 끔)이 대신하고, 옛 파일을 옮길 때만 읽는다.</summary>
        public bool NoteHitSound = true;

        /// <summary>공연에서 노트를 칠 때 나는 소리 크기 0~100. 0이면 꺼짐. 처음 값(NoteHitVolumeDefault)이 노래와 함께 들어 보고 정한 크기다.</summary>
        public int NoteHitVolume = SettingsRules.NoteHitVolumeDefault;

        /// <summary>라비 부르기를 한 번 눌러 켜고 끌지. 꺼져 있으면(기본) 누르고 있는 동안만 분다. 옛 옵션 파일엔 없는 값이라 기본 false로 읽힌다.</summary>
        public bool CallToggle;

        /// <summary>공연창 노트 길 바탕의 투명도 0~100. 0이면 뒤가 전혀 안 비친다. 뒤가 비쳐 노트가 안 보인다는 사람과 비치는 것이 좋다는 사람이 있어 고르게 한다. 옛 옵션 파일엔 없는 값이라 처음 값으로 읽힌다.</summary>
        public int RoadClear = SettingsRules.RoadClearDefault;

        public SettingsData Clone()
        {
            return (SettingsData)MemberwiseClone();
        }
    }

    public static class SettingsRules
    {
        /// <summary>프레임 제한 고르기 칸 (작업 규칙 1번 목표 수치).</summary>
        public static readonly int[] FrameLimitOptions = { 30, 60, 120, 144, 165, 240, UnlimitedFrames };
        /// <summary>프레임 제한 없음.</summary>
        public const int UnlimitedFrames = 0;

        public const int VolumeMin = 0;
        public const int VolumeMax = 100;
        public const int VolumeStep = 10;
        /// <summary>노트 치는 소리의 처음 크기. 이 값에서 배율이 1이고, 더 크게도 할 수 있게 100보다 낮게 둔다.</summary>
        public const int NoteHitVolumeDefault = 70;

        /// <summary>노트 길 투명도의 처음 값(%). 밝은 무대에서도 막 나타난 노트가 또렷하고, 뒤 무대는 은은하게 비치는 만큼.</summary>
        public const int RoadClearDefault = 40;

        public const int AudioOffsetMin = -150;
        public const int AudioOffsetMax = 150;
        public const int AudioOffsetStep = 1;

        /// <summary>
        /// 옛 설정(버전 1)에서 이 값 이하면 잘못 밀린 값으로 본다(ms). 음수는 "소리가 예약보다 먼저 들린다"는 뜻이라 실제 장치에서는 나올 수 없고,
        /// 박보다 조금 일찍 누르는 버릇(보통 20~50ms)만큼만 생긴다. 12-17에 추천을 따라 -66, -126, -150으로 밀린 뒤 그대로 남아,
        /// 노트가 노래보다 0.13초 먼저 내려왔다("부치지 못한 편지" 타이밍이 안 맞는다는 소감).
        /// </summary>
        public const int MistakenOffsetMs = -60;

        /// <summary>
        /// 버전 2·3 설정에서 이 값 이하면 "박자 맞춰 보기"에서 박을 따라 계속 누르다 모르게 적용된 값으로 본다(ms).
        /// 제대로 맞춰도 일찍 누르는 버릇에 자동 지연(약 21ms)을 빼면 -70쯤까지는 나올 수 있어 -60보다 넉넉히 둔다.
        /// </summary>
        public const int AccidentalOffsetMs = -100;

        /// <summary>창 모드에서 너무 작은 창은 글자가 잘려서 막는다.</summary>
        public const int MinWidth = 960;
        public const int MinHeight = 540;

        /// <summary>읽은 값이 망가졌거나 범위를 벗어났어도 게임이 켜지게 바로잡는다.</summary>
        public static void Sanitize(SettingsData data)
        {
            if (data.Language < -1 || data.Language >= LanguageCodes.All.Length) data.Language = -1;
            if (!Enum.IsDefined(typeof(WindowMode), data.WindowMode)) data.WindowMode = WindowMode.Borderless;
            if (!Enum.IsDefined(typeof(LyricPlace), data.LyricPlace)) data.LyricPlace = LyricPlace.Bottom;
            if (!Enum.IsDefined(typeof(StageBackdrop), data.StageBackdrop)) data.StageBackdrop = StageBackdrop.Picture;
            if (data.ResolutionWidth < MinWidth || data.ResolutionHeight < MinHeight)
            {
                data.ResolutionWidth = 0;
                data.ResolutionHeight = 0;
            }
            data.FrameLimit = NearestFrameLimit(data.FrameLimit);
            data.MasterVolume = Clamp(data.MasterVolume, VolumeMin, VolumeMax);
            data.MusicVolume = Clamp(data.MusicVolume, VolumeMin, VolumeMax);
            data.SfxVolume = Clamp(data.SfxVolume, VolumeMin, VolumeMax);
            data.NoteHitVolume = Clamp(data.NoteHitVolume, VolumeMin, VolumeMax);
            data.RoadClear = Clamp(data.RoadClear, VolumeMin, VolumeMax);
            data.AudioOffsetMs = Clamp(data.AudioOffsetMs, AudioOffsetMin, AudioOffsetMax);
            if (data.KeyBindings == null) data.KeyBindings = string.Empty;
        }

        /// <summary>옛 버전 옵션을 지금 형식으로 옮긴다. 지금보다 새 버전이면 false(기본값으로 시작).</summary>
        public static bool Migrate(SettingsData data)
        {
            if (data.Version > SettingsData.CurrentVersion) return false;
            // 버전 1 → 2: 옛 공연 결과창의 잘못된 추천을 따라 끝까지 밀린 소리 지연 보정을 0으로 되돌린다(MistakenOffsetMs).
            if (data.Version < 2 && data.AudioOffsetMs <= MistakenOffsetMs) data.AudioOffsetMs = 0;
            // 버전 2 → 3: 노트 치는 소리가 켜짐/꺼짐에서 크기로 바뀌었다. 꺼 둔 사람은 그대로 꺼져 있게 한다.
            if (data.Version < 3 && !data.NoteHitSound) data.NoteHitVolume = VolumeMin;
            // 버전 3 → 4: 박자 맞춰 보기가 다 누른 뒤의 다음 누름을 "적용"으로 받아, 고르지 않은 값이 저장됐다. 실제로 나올 수 없는 값만 되돌린다.
            // 버전 4부터는 사람이 직접 고른 값이라 끝값이어도 그대로 둔다.
            if (data.Version < 4 && data.AudioOffsetMs <= AccidentalOffsetMs) data.AudioOffsetMs = 0;
            data.Version = SettingsData.CurrentVersion;
            Sanitize(data);
            return true;
        }

        public static int NearestFrameLimit(int fps)
        {
            if (fps == UnlimitedFrames) return UnlimitedFrames;
            int best = FrameLimitOptions[0];
            for (int i = 1; i < FrameLimitOptions.Length; i++)
            {
                if (FrameLimitOptions[i] == UnlimitedFrames) continue; // 망가진 값이 "제한 없음"으로 바뀌어 컴퓨터를 뜨겁게 하지 않게
                if (Math.Abs(FrameLimitOptions[i] - fps) < Math.Abs(best - fps)) best = FrameLimitOptions[i];
            }
            return best;
        }

        /// <summary>고르기 칸에서 왼쪽(-1)·오른쪽(+1)으로 옮긴 값. 끝에서는 반대쪽으로 돈다.</summary>
        public static int StepOption(int[] options, int current, int direction)
        {
            int index = Array.IndexOf(options, current);
            if (index < 0) index = 0;
            int n = options.Length;
            return options[((index + direction) % n + n) % n];
        }

        /// <summary>자막 자리 고르기: 옆 자리로 옮기고 끝에서는 반대쪽으로 돈다.</summary>
        public static LyricPlace StepLyricPlace(LyricPlace place, int direction)
        {
            const int count = (int)LyricPlace.Top + 1;
            return (LyricPlace)((((int)place + direction) % count + count) % count);
        }

        /// <summary>공연 배경 고르기: 옆 배경으로 옮기고 끝에서는 반대쪽으로 돈다.</summary>
        public static StageBackdrop StepStageBackdrop(StageBackdrop backdrop, int direction)
        {
            const int count = (int)StageBackdrop.DimPicture + 1;
            return (StageBackdrop)((((int)backdrop + direction) % count + count) % count);
        }

        public static int StepClamped(int value, int step, int min, int max, int direction)
        {
            return Clamp(value + step * direction, min, max);
        }

        /// <summary>
        /// 음량 칸(0~100)을 실제 소리 크기(0~1)로 바꾼다. 사람 귀는 소리 크기를 로그로 느껴서,
        /// 그대로 나누면 위쪽 칸은 차이가 거의 없다. 제곱 곡선으로 칸마다 비슷하게 커지게 한다.
        /// </summary>
        public static float VolumeToGain(int volume)
        {
            float v = Clamp(volume, VolumeMin, VolumeMax) / 100f;
            return v * v;
        }

        /// <summary>노트 치는 소리 크기 칸을 배율로 바꾼다. 처음 값이면 1, 0이면 0(꺼짐), 100이면 약 2배.</summary>
        public static float NoteHitGain(int volume)
        {
            return VolumeToGain(volume) / VolumeToGain(NoteHitVolumeDefault);
        }

        /// <summary>"프레임" 목록의 줄 수: 맨 앞 "모니터에 맞춤" + 프레임 수들.</summary>
        public static int FrameChoiceCount { get { return FrameLimitOptions.Length + 1; } }

        /// <summary>지금 고른 "프레임" 줄. 0 = 모니터에 맞춤.</summary>
        public static int FrameChoice(SettingsData data)
        {
            return data.VSync ? 0 : Array.IndexOf(FrameLimitOptions, NearestFrameLimit(data.FrameLimit)) + 1;
        }

        /// <summary>
        /// "프레임" 줄을 고른다. 프레임 수를 고르면 수직동기화를 같이 끈다.
        /// 왜: 수직동기화가 켜져 있으면 Unity가 고른 수를 무시해, 따로 두면 골라도 안 바뀐다.
        /// </summary>
        public static void PickFrameChoice(SettingsData data, int choice)
        {
            data.VSync = choice <= 0;
            if (choice > 0) data.FrameLimit = FrameLimitOptions[Math.Min(choice, FrameLimitOptions.Length) - 1];
        }

        /// <summary>Unity(Application.targetFrameRate)에 넘길 값. -1 = 제한 없음(수직동기화가 켜져 있으면 모니터가 정한다).</summary>
        public static int TargetFrameRate(SettingsData data)
        {
            return data.VSync || data.FrameLimit == UnlimitedFrames ? -1 : data.FrameLimit;
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : v > max ? max : v;
        }
    }
}
