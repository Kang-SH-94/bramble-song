// 역할: 수노로 만든 노래(녹음 곡)를 처음부터 좋아하는 곡(하트)에 넣는다. 테스터가 새 노래를 바로 찾게 하려는 임시 설정이다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창(StagePanel)·음악 플레이어(MusicPlayerScreen)·공연 테스트(BandTestScreen)가 열릴 때 부른다. EditMode 테스트 StarterHeartsTests.
// 테스터 버전(TesterMode)에서만 넣는다. 끄는 법: 모든 곡이 새 노래로 바뀌면 Enabled를 false로 한다. 이미 켜진 하트는 플레이어의 것이라 그대로 둔다.
// 방식: 한 번 넣어 준 곡은 given에 적어 두고 다시 넣지 않는다. 그래야 테스터가 끈 하트가 되살아나지 않고, 나중에 더한 새 노래만 들어간다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class StarterHearts
    {
        // const가 아닌 까닭: const면 끈 쪽 코드가 "닿지 않는 코드" 경고를 낸다.
        public static readonly bool Enabled = true;

        /// <summary>녹음 곡인지. 언어 버전으로 나뉜 곡(폭풍 추격)은 버전 가운데 하나라도 녹음이면 그렇다.</summary>
        public static bool IsRecorded(BandSongId song)
        {
            var score = BandScoreBook.Get(song);
            if (score != null && score.IsRecording) return true;
            foreach (var v in BandSongVersions.Table)
            {
                if (v.Base != song) continue;
                var version = BandScoreBook.Get(v.Id);
                if (version != null && version.IsRecording) return true;
            }
            return false;
        }

        /// <summary>아직 넣어 준 적 없는 녹음 곡에 하트를 켠다. 바뀐 것이 있으면 true(부른 쪽이 저장한다).</summary>
        public static bool Give(List<int> favorites, List<int> given)
        {
            if (!Enabled || !TesterMode.On) return false;
            bool changed = false;
            foreach (var song in BandSongBook.Order)
            {
                int id = (int)song;
                if (given.Contains(id) || !IsRecorded(song)) continue;
                given.Add(id);
                if (!favorites.Contains(id)) favorites.Add(id);
                changed = true;
            }
            return changed;
        }
    }
}
