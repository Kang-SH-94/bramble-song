// 역할: 몸짓 방식 테이밍에서 다음에 울릴 박(시작 세기 4·3·2·1, 라비 부름, 대답 세기, 내 대답)을 차례로 하나씩 알려 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmVoice가 하나씩 가지고 매 프레임 물어 소리를 예약한다.
// 왜: 예전에는 시작 세기 소리를 한꺼번에(박마다 셋씩 18~24개) 예약했다. 예약 소리 자리는 12개라, 모자라면 가장 먼저 울릴 소리부터
//     자리를 빼앗겨 숫자만 지나가고 소리가 안 났다(사용자 12-26). 그래서 시작 세기도 다른 박처럼 바로 앞 것만 예약한다.
namespace BrambleSong.Logic
{
    public struct GuideBeat
    {
        /// <summary>울릴 시각(판정 시계).</summary>
        public double Time;
        /// <summary>마디 첫 박(낮은 테 북).</summary>
        public bool BarStart;
        /// <summary>세기 숫자의 차례(0 = "4", 3 = "1"). 세는 박이 아니면 -1.</summary>
        public int CountIndex;
        /// <summary>CountIndex가 속한 세기의 박 수.</summary>
        public int CountBeats;
    }

    public sealed class GuideBeatPlan
    {
        /// <summary>이만큼 앞(초)에 올 박만 예약한다.</summary>
        public const double AheadSeconds = 0.25;
        /// <summary>화면이 멈춰 이보다 많이 지난 박은 건너뛴다(뒤늦게 울리면 엇박으로 들린다).</summary>
        public const double LateSeconds = 0.05;

        private int next;

        public void Reset() { next = 0; }

        /// <summary>지금 예약할 박이 있으면 채우고 true. false가 나올 때까지 부른다. 메모리 새로 안 씀.</summary>
        public bool Next(CalmSession session, double now, out GuideBeat beat)
        {
            beat = default(GuideBeat);
            if (session.IsCompleted || session.IsFailed) return false;
            double spb = session.SecondsPerBeat;
            int intro = session.Loops[0].Chart.LoopBeats;
            // 반주를 깔 때는 시작 세기를 곡의 화음이 맡는다.
            if (next < intro && GestureRules.UsesChordIntro(session.Style)) next = intro;
            while (true)
            {
                bool counting = next < intro;
                int inCycle = (next - intro) % GestureRules.CycleBeats;
                double t = counting ? session.CountInStart + next * spb
                    : session.CycleStart((next - intro) / GestureRules.CycleBeats) + inCycle * spb;
                if (t > now + AheadSeconds) return false;
                int count = counting ? next : inCycle - GestureRules.CallBeats;
                int countBeats = counting ? MoodMelodies.CountInBeats : GestureRules.GapBeats;
                beat.Time = t;
                beat.BarStart = GestureRules.IsBarStart(counting ? next : inCycle);
                beat.CountIndex = count >= 0 && count < countBeats ? count : -1;
                beat.CountBeats = countBeats;
                next++;
                if (t >= now - LateSeconds) return true;
            }
        }
    }
}
