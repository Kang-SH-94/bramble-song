// 역할: 흔적 우두머리의 안개 장막이 부름 방울의 키를 언제, 얼마나 가리는지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). TamingPanelHud·GestureCalmHud가 방울을 그릴 때 읽는다.
// 왜: 예전 장막은 부를 때부터 모든 키를 "?"로 가려 음높이로 맞혀야 했다. 어느 키가 무슨 소리인지 알 길이 없어
//     절대음감이 없으면 풀 수 없었다(사용자 12-26). 부를 때는 키를 다 보여 주고 칠 때만 가려서, 듣는 놀이가 아니라 외우는 놀이로 한다.
using System;

namespace BrambleSong.Logic
{
    public static class FogVeilRules
    {
        /// <summary>안개가 다 덮이는 데 걸리는 박. 대답 첫 박에 맞춰 다 덮이도록 세기 마디의 마지막 박에만 흘러든다(외울 틈을 길게).</summary>
        public const double RollInBeats = 1;

        /// <summary>한 마디를 틀릴 때마다 칠 때도 보이는 방울이 하나씩 는다(가장 많이 이만큼). 계속 막혀 못 나가는 일이 없게 한다.</summary>
        public const int MaxGaps = 3;

        /// <summary>주고받기의 그 박에 안개가 덮인 정도(0 = 다 보임, 1 = 다 가림). 부르는 동안은 늘 0.</summary>
        public static double CoverAt(double cycleBeat)
        {
            return Math.Max(0, Math.Min(1, (cycleBeat - (GestureRules.AnswerStart - RollInBeats)) / RollInBeats));
        }

        /// <summary>옅어진 틈으로 칠 때도 보이는 방울인지. 틈은 가락에 고르게 놓고, 절반을 넘기지 않는다(외울 것이 남게).</summary>
        public static bool IsGap(int index, int count, int gaps)
        {
            gaps = Math.Min(gaps, count / 2);
            for (int k = 0; k < gaps; k++)
                if (index == (2 * k + 1) * count / (2 * gaps)) return true;
            return false;
        }

        /// <summary>부름 방울 하나가 지금 가려진 정도(0~1). 이미 친 자리는 걷혀서 맞는 키를 알려 준다. 메모리 새로 안 씀.</summary>
        /// <param name="boss">보스전이 아니면 null</param>
        public static float CoverOf(BossDuelState boss, CalmSession session, int cueIndex, double cycleBeat)
        {
            if (boss == null || !boss.FogActive) return 0;
            double cover = CoverAt(cycleBeat);
            if (cover <= 0) return 0;
            var cues = session.Cues;
            var cue = cues[cueIndex];
            var notes = session.Notes;
            for (int i = 0; i < notes.Count; i++)
                if (notes[i].Cycle == cue.Cycle && notes[i].Judged && Math.Abs(notes[i].Beat - cue.Beat) < 0.01) return 0;
            int index = 0, count = 0;
            for (int i = 0; i < cues.Count; i++)
            {
                if (cues[i].Cycle != cue.Cycle) continue;
                if (i < cueIndex) index++;
                count++;
            }
            return IsGap(index, count, boss.FogGaps) ? 0 : (float)cover;
        }
    }
}
