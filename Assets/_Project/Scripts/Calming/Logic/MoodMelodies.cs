// 역할: 기분마다 정해진 박자 길이와 가락. 같은 기분이어도 괴물 종마다 가락의 시작이 다르다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
namespace BrambleSong.Logic
{
    public static class MoodMelodies
    {
        // 음 번호: 0 도, 1 레, 2 미, 3 솔 (키 1~4)
        private static readonly int[] Anxious = { 2, 0, 1, 0, 2, 1, 0, 0 }; // 낮고 느린 자장가
        private static readonly int[] Curious = { 0, 2, 3, 2, 1, 2, 3, 3 }; // 높고 통통 튀는 가락
        private static readonly int[] Angry = { 0, 3, 0, 2, 0, 3, 1, 3 };   // 세게 두드리는 가락

        /// <summary>한 박자 길이(초). 화난 괴물은 박자가 짧고 조금씩 흔들린다(CalmSession에서).</summary>
        public static double BeatSeconds(Mood mood)
        {
            switch (mood)
            {
                case Mood.Anxious: return 1.1;
                case Mood.Curious: return 0.8;
                default: return 0.7;
            }
        }

        /// <summary>낮은 음으로 연주할지(옥타브 배수). 불안한 괴물에게는 한 옥타브 낮게.</summary>
        public static double Octave(Mood mood)
        {
            return mood == Mood.Anxious ? 0.5 : 1.0;
        }

        /// <summary>
        /// 종 Id 글자 코드 합으로 가락을 2칸 단위로 돌린다.
        /// 그래서 같은 기분이어도 종마다 시작이 다르지만, 같은 종은 늘 같은 가락이다(외울 수 있게).
        /// </summary>
        public static int[] MelodyFor(string speciesId, Mood mood)
        {
            int[] baseMelody = mood == Mood.Anxious ? Anxious : mood == Mood.Curious ? Curious : Angry;
            int sum = 0;
            foreach (char c in speciesId) sum += c;
            int shift = (sum % 4) * 2;
            var result = new int[baseMelody.Length];
            for (int i = 0; i < baseMelody.Length; i++) result[i] = baseMelody[(i + shift) % baseMelody.Length];
            return result;
        }
    }
}
