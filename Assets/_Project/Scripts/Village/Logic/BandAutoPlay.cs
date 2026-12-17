// 역할: 공연 자동 연주(시험용). 판정선에 닿는 노트를 정확한 박에 대신 눌러 준다. 곡이 어떻게 들려야 하는지 듣고 확인하는 용도.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 AutoPlay가 켜져 있을 때 매 프레임 부른다. 공연 테스트 메뉴에서만 켠다.
// 홀드는 누른 채로 두면 BandPlaySession.Tick이 끝에서 저절로 "끝까지"로 센다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandAutoPlay
    {
        /// <summary>
        /// now(곡 판정 시각)까지 닿은 노트를 그 노트의 정확한 시각에 누른다. 누른 길(lane)과 판정을 pressed에 담는다(화면 불빛·이펙트용).
        /// 박 자리에 소리가 나게(BandHitSound) 판정 시각을 노트 시각으로 준다.
        /// </summary>
        public static void Step(BandPlaySession session, double now, List<int> pressedLanes)
        {
            pressedLanes.Clear();
            var notes = session.Notes;
            for (int i = session.FirstOpen; i < notes.Count; i++) // 끝난 앞 노트는 건너뛴다(긴 곡에서 매 프레임 전체를 훑지 않게)
            {
                if (!session.IsPending(i)) continue;
                var n = notes[i];
                double t = session.TimeOf(n);
                if (t > now) break; // 칸 순서라 뒤는 더 늦다
                if (session.Press(n.Lane, t) != BandJudge.None) pressedLanes.Add(n.Lane);
            }
        }
    }
}
