// 역할: 곡 막대에 그릴 소리 모양을 찾아 준다. 미리 재 둔 표(Art/Songs/Resources/SongWaves.txt)에 있으면 그것을, 없으면 음 목록으로 어림한다.
// 붙이는 곳: 없음 (정적 도구). 무대 창 연습 탭(PracticeSection)이 곡을 바꿀 때 한 번 부른다.
// 새 곡을 넣거나 곡을 바꾸면: dotnet run --project tools/AudioPreview -- . waves 로 표를 다시 만든다(테스트 SongWaveTests가 빠진 곡을 잡는다).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class SongWaveSource
    {
        private const string FileName = "SongWaves";

        /// <summary>칸마다 0~1. notes는 표에 없는 곡에서만 쓴다.</summary>
        public static float[] For(BandSong song, BandScore score, List<BandNote> notes)
        {
            float[] found = null;
            if (score != null)
            {
                // 표를 들고 있지 않는다: 곡을 바꿀 때만 읽고, 고른 곡 한 줄만 부르는 쪽이 갖고 있으면 된다.
                var asset = Resources.Load<TextAsset>(FileName);
                if (asset != null)
                {
                    found = SongWave.Find(asset.text, score.Id);
                    Resources.UnloadAsset(asset);
                }
            }
            return found ?? SongWave.FromNotes(notes, BandArranger.TotalSteps(song));
        }
    }
}
