// 역할: 악기 버전(소리) 규칙. 공방 단계마다 버전이 열린다: 1레벨 나무, 2레벨 전자, 3레벨 신시사이저.
//       버전은 같은 악기의 소리와 드는 그림만 바꾸고, 키 수(다듬기, 목동 레벨)와 라비가 좋아하는 악기는 그대로다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공방 창(WorkshopPanel)이 고르고, GameRoot가 소리(AudioService)에, 서식지가 드는 그림에 쓴다.
// 왜: 공방 2레벨에 실제 효과가 없었다(설명엔 "하프"만 남은 버그). 사용자 결정(12-17): 공방 단계로 악기·버전을 열고,
//     예전처럼 다듬기를 하면 소리가 저절로 바뀌는 대신 키 수와 소리를 따로 고른다. 시안 https://claude.ai/artifact/WMxFCizN7vTnta9gFAmFzk
namespace BrambleSong.Logic
{
    public static class InstrumentVersionRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 버전 고르기가 숨고 모든 악기가 나무 버전 소리를 낸다.</summary>
        public const bool Enabled = true;

        public const int Wood = 1;
        public const int Electric = 2;
        public const int Synth = 3;
        public const int Count = 3;

        /// <summary>그 버전이 열리는 공방 레벨(버전 번호와 같다).</summary>
        public static int WorkshopLevelFor(int version)
        {
            return version < Wood ? Wood : version > Synth ? Synth : version;
        }

        public static bool IsOpen(SaveData save, int version)
        {
            if (version == Wood) return true;
            return Enabled && save.LevelOf(BuildingId.Workshop) >= WorkshopLevelFor(version);
        }

        /// <summary>지금 소리로 쓰는 버전. 스위치가 꺼졌거나 (옛 저장 등으로) 아직 안 열린 버전이면 나무.</summary>
        public static int Current(SaveData save, Instrument i)
        {
            if (save == null) return Wood;
            int v = save.InstrumentVersionOf(i);
            return IsOpen(save, v) ? v : Wood;
        }

        /// <summary>버전을 고른다. 가진 악기이고 열린 버전일 때만 바뀐다(값 없음).</summary>
        public static bool Select(SaveData save, Instrument i, int version)
        {
            if (version < Wood || version > Synth) return false;
            if (!save.OwnedInstruments.Contains(i) || !IsOpen(save, version)) return false;
            save.SetInstrumentVersion(i, version);
            return true;
        }
    }
}
