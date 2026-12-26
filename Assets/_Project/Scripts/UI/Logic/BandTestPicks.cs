// 역할: 공연 테스트에서 마지막에 고른 값(노트 속도·난이도·키 수·곡·곡 길이)을 숫자 목록으로 바꾸고 되읽는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandTestScreen이 TestMarks로 이 PC에 적어 두고 다음에 열 때 읽는다. EditMode 테스트 BandTestPicksTests.
// 왜: 나갔다 올 때마다 노트 속도가 100%로 돌아가 매번 다시 맞춰야 했다(사용자 지적).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public struct BandTestPicks
    {
        public int NoteSpeed, Difficulty;
        /// <summary>BandChart.KeyPicks 번호.</summary>
        public int KeyPick;
        public BandSongId Song;
        /// <summary>긴 곡을 끝까지 치기로 골랐는지.</summary>
        public bool FullSongs;

        public static BandTestPicks Default
        {
            get { return new BandTestPicks { NoteSpeed = BandNoteSpeed.Normal, Difficulty = (int)BandDifficulty.Normal, KeyPick = 0, Song = BandSongId.Village, FullSongs = true }; }
        }

        public void Write(List<int> to)
        {
            to.Clear();
            to.Add(NoteSpeed);
            to.Add(Difficulty);
            to.Add(BandChart.KeyPicks[KeyPick]); // 번호가 아니라 키 수로 적어, 표 차례가 바뀌어도 뜻이 그대로다
            to.Add((int)Song);
            to.Add(FullSongs ? 1 : 2); // 예전에 적힌 0은 처음 값이던 "짧게"라 고른 것으로 치지 않는다
        }

        /// <summary>적어 둔 것이 없거나 지금은 없는 값이면 그 항목만 처음 값으로 둔다.</summary>
        public static BandTestPicks Read(List<int> from)
        {
            var p = Default;
            if (from.Count > 0) p.NoteSpeed = BandNoteSpeed.Clamp(from[0]);
            if (from.Count > 1 && from[1] >= 0 && from[1] < BandChart.DifficultyCount) p.Difficulty = from[1];
            if (from.Count > 2) p.KeyPick = Math.Max(0, Array.IndexOf(BandChart.KeyPicks, from[2]));
            if (from.Count > 3 && Array.IndexOf(BandSongBook.Order, BandSongVersions.BaseOf((BandSongId)from[3])) >= 0) p.Song = (BandSongId)from[3];
            if (from.Count > 4) p.FullSongs = from[4] != 2;
            return p;
        }
    }
}
