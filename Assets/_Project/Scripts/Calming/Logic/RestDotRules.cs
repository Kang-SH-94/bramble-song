// 역할: 몸짓 달래기 박 줄의 "반 박 자리 점"을 정하는 규칙(엔진 없는 코드). 반 박 자리 8개마다 음·이어짐·쉼을 고른다.
// 붙이는 곳: 없음 (정적 도구). GestureCalmHud가 부름 줄·대답 줄을 그릴 때 부른다.
// 왜: ★5에서 쉬는 반 박을 건너뛰고 반 박 먼저 들어가 줄줄이 밀리는 실수가 많았다(달래기 로그, 사용자 시안 1번 결정).
// 반 박마다 점을 찍고, 음이 없는 자리는 속 빈 고리(쉼)로 남겨 "●○●○●●●●"처럼 셀 수 있게 한다.
namespace BrambleSong.Logic
{
    public enum HalfBeatMark : byte { Rest = 0, Note = 1, Held = 2 }

    public static class RestDotRules
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 예전처럼 흐린 반 박 눈금만 그린다.</summary>
        public const bool Enabled = true;

        /// <summary>한 마디(4박)의 반 박 자리 수.</summary>
        public const int Slots = 8;

        /// <summary>쉼 고리가 밝아져 있는 시간(박). 박 칸 번쩍임(BeatGlowRules.FlashBeats)과 같게.</summary>
        public const double LitBeats = BeatGlowRules.FlashBeats;

        /// <summary>모두 쉼으로 비운다.</summary>
        public static void Clear(HalfBeatMark[] marks)
        {
            for (int i = 0; i < marks.Length; i++) marks[i] = HalfBeatMark.Rest;
        }

        /// <summary>
        /// beat(0~3.5)에 음 하나를 적는다. 길게 하는 음(holdBeats)은 이어지는 반 박 자리를 Held로 덮는다(쉼이 아니다).
        /// 반 박 격자에서 벗어난 박은 가장 가까운 반 박 자리로 친다.
        /// </summary>
        public static void Mark(HalfBeatMark[] marks, double beat, double holdBeats)
        {
            int i = Index(beat);
            if (i < 0 || i >= marks.Length) return;
            marks[i] = HalfBeatMark.Note;
            int end = Index(beat + holdBeats);
            for (int k = i + 1; k < end && k < marks.Length; k++)
                if (marks[k] == HalfBeatMark.Rest) marks[k] = HalfBeatMark.Held;
        }

        /// <summary>박 위치 → 반 박 자리 번호(0~7).</summary>
        public static int Index(double beat)
        {
            return (int)System.Math.Floor(beat * 2 + 0.5);
        }

        /// <summary>자리 i의 박 위치(0, 0.5, … 3.5).</summary>
        public static double BeatOf(int index)
        {
            return index * 0.5;
        }

        /// <summary>
        /// 지나가는 선이 자리 i를 막 지났는가: 그 반 박 순간부터 LitBeats 동안. current는 마디 안 박 위치(0~4), 아니면 음수.
        /// 박 칸처럼 반 박 소리가 나는 바로 그 순간에 바뀐다(작업 규칙 2번: 박 표시는 소리 순간에).
        /// </summary>
        public static bool IsLit(double current, int index)
        {
            double b = BeatOf(index);
            return current >= b && current < b + LitBeats;
        }
    }
}
