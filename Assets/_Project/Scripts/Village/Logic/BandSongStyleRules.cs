// 역할: 열린 완성곡 꾸미기 규칙 — 라비가 없는 파트(무대 반주) 켜고 끄기, 파트 음색. 곡마다 저장(SaveData.BandSongStyles).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창 "꾸미기" 탭(StagePanel)·공연(BandConcert)·미리 듣기(BandConcertPlayer)가 부른다.
//       EditMode 테스트 BandSongStyleTests.
// 왜: 사용자 결정 — 열린 곡은 꾸밀 수 있게. 라비가 선 파트는 플레이어가 치는 노트라 늘 울리고(끄면 칠 노트가 사라진다),
//     비어 있는 파트만 무대 반주로 채울지 고른다. 라비를 세우면 끈 것과 상관없이 그 파트가 돌아온다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>곡 하나의 꾸미기. 저장 칸(SaveData.BandSongStyles).</summary>
    [Serializable]
    public sealed class BandSongStyle
    {
        /// <summary>BandSongId 숫자.</summary>
        public int Song;
        /// <summary>끈 무대 반주 파트(BandPart 비트: 1 &lt;&lt; 파트 번호).</summary>
        public int MutedParts;
        /// <summary>파트마다 고른 음색 번호(BandTones, 0 = 곡 그대로). BandPart 번호 순, 짧으면 나머지는 0.</summary>
        public List<int> Tones = new List<int>();
    }

    public static class BandSongStyleRules
    {
        /// <summary>
        /// 기능 스위치(작업 규칙 9번)의 기본값. 지금은 꺼 둔다(사용자 결정): 곡이 통째로 녹음된 노래로 바뀌어 꾸밀 수 있는 곡이 거의 없다.
        /// 끄면 꾸미기 탭이 사라지고, 전에 꺼 둔 반주도 모두 다시 울린다. 저장(SaveData.BandSongStyles)은 지우지 않아 켜면 그대로 돌아온다.
        /// </summary>
        public const bool EnabledByDefault = false;

        /// <summary>지금 값. 게임은 바꾸지 않고, 꾸미기 규칙 테스트만 잠깐 켠다.</summary>
        [NoAutoStaticsCleanup] // 게임 중에는 바뀌지 않는 스위치라 되돌릴 것이 없다
        public static bool Enabled = EnabledByDefault;

        /// <summary>꾸밀 수 있는 곡인지: 완성곡(파트 갈래가 있는 곡)이고 열려 있어야 한다.</summary>
        public static bool CanCustomize(SaveData save, BandSongId song)
        {
            return Enabled && BandScoreBook.Get(song) != null && !IsFixed(song) && BandSongBook.IsUnlocked(save, song);
        }

        /// <summary>꾸밀 수 없는 곡(녹음 곡: 소리가 한 파일이라 파트를 끄거나 음색을 바꿀 수 없다). 예전에 저장한 꾸밈도 쓰지 않는다.</summary>
        public static bool IsFixed(BandSongId song)
        {
            var score = BandScoreBook.Get(song);
            return score != null && score.IsRecording;
        }

        public static BandSongStyle Find(SaveData save, BandSongId song)
        {
            if (save.BandSongStyles == null) return null;
            for (int i = 0; i < save.BandSongStyles.Count; i++)
                if (save.BandSongStyles[i] != null && save.BandSongStyles[i].Song == (int)song) return save.BandSongStyles[i];
            return null;
        }

        /// <summary>무대 반주 파트를 끈 상태로 골랐는지(라비가 섰는지와 상관없이 고른 값).</summary>
        public static bool IsMuted(SaveData save, BandSongId song, BandPart part)
        {
            if (!Enabled || IsFixed(song)) return false;
            var st = Find(save, song);
            return st != null && (st.MutedParts & (1 << (int)part)) != 0;
        }

        /// <summary>무대 반주 파트를 켜고 끈다. 바꾼 뒤 끈 상태면 true.</summary>
        public static bool ToggleMute(SaveData save, BandSongId song, BandPart part)
        {
            var st = GetOrAdd(save, song);
            st.MutedParts ^= 1 << (int)part;
            return (st.MutedParts & (1 << (int)part)) != 0;
        }

        /// <summary>
        /// 그 파트 갈래의 소리 크기 배율. 라비가 선 파트(seated)는 늘 1, 빈 파트는 끄면 0, 켜면 emptyLevel
        /// (공연은 1 = 무대 반주가 다 채움, 무대 창 미리 듣기는 0.3 = 라비 소리가 잘 들리게).
        /// </summary>
        public static float StemLevel(SaveData save, BandSongId song, BandPart part, bool seated, float emptyLevel)
        {
            if (seated) return 1f;
            return IsMuted(save, song, part) ? 0f : emptyLevel;
        }

        private static BandSongStyle GetOrAdd(SaveData save, BandSongId song)
        {
            if (save.BandSongStyles == null) save.BandSongStyles = new List<BandSongStyle>();
            var st = Find(save, song);
            if (st == null) { st = new BandSongStyle { Song = (int)song }; save.BandSongStyles.Add(st); }
            if (st.Tones == null) st.Tones = new List<int>();
            return st;
        }

        /// <summary>파트의 음색 번호(0 = 곡 그대로).</summary>
        public static int Tone(SaveData save, BandSongId song, BandPart part)
        {
            if (!Enabled || IsFixed(song)) return 0;
            var st = Find(save, song);
            int p = (int)part;
            if (st == null || st.Tones == null || p >= st.Tones.Count) return 0;
            int t = st.Tones[p];
            return t >= 0 && t < BandTones.CountFor(part) ? t : 0;
        }

        /// <summary>파트 음색을 다음 것으로 돌린다(끝이면 곡 그대로로). 새 번호를 돌려준다.</summary>
        public static int CycleTone(SaveData save, BandSongId song, BandPart part)
        {
            int n = BandTones.CountFor(part);
            if (n <= 1) return 0;
            var st = GetOrAdd(save, song);
            while (st.Tones.Count < BandRules.PartCount) st.Tones.Add(0);
            int next = (Tone(save, song, part) + 1) % n;
            st.Tones[(int)part] = next;
            return next;
        }

        /// <summary>파트 다섯의 음색 번호(다시 쓰는 목록에 담는다).</summary>
        public static void Tones(SaveData save, BandSongId song, List<int> result)
        {
            result.Clear();
            for (int p = 0; p < BandRules.PartCount; p++) result.Add(Tone(save, song, (BandPart)p));
        }

        /// <summary>끈 파트 비트(꾸미기 없는 곡이면 0). 미리 듣기처럼 저장을 모르는 곳에 넘길 때 쓴다.</summary>
        public static int MutedMask(SaveData save, BandSongId song)
        {
            if (!Enabled || IsFixed(song)) return 0;
            var st = Find(save, song);
            return st != null ? st.MutedParts : 0;
        }
    }
}
