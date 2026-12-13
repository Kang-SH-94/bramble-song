// 역할: 반주를 짜는 도구(화음 깔기, 펼침화음, 베이스, 북 패턴). 같은 짜임을 여러 곡에서 되풀이해 쓰려고 모았다.
// 붙이는 곳: 없음 (엔진 없는 코드). MusicBook과 CalmSongBook이 쓴다.
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    public static class Arrange
    {
        /// <summary>화음마다 구성음을 길게 깐다.</summary>
        public static void Pad(Part part, List<ChordSpan> chords, int baseMidi, float velocity = 0.6f)
        {
            foreach (var c in chords)
            {
                foreach (int m in c.Voicing(baseMidi)) part.Add(c.Beat, c.Length * 0.98, m, velocity);
            }
        }

        /// <summary>
        /// 펼침화음. pattern은 화음 구성음 번호(0=근음, 1, 2…, 구성음 수를 넘으면 한 옥타브 위), -1은 쉼.
        /// stepBeats마다 패턴을 하나씩 친다.
        /// </summary>
        public static void Arpeggio(Part part, List<ChordSpan> chords, int baseMidi, double stepBeats, int[] pattern, float velocity = 0.6f, double noteBeats = 0)
        {
            if (noteBeats <= 0) noteBeats = stepBeats;
            foreach (var c in chords)
            {
                int[] v = c.Voicing(baseMidi);
                int steps = (int)System.Math.Round(c.Length / stepBeats);
                for (int s = 0; s < steps; s++)
                {
                    int idx = pattern[s % pattern.Length];
                    if (idx < 0) continue;
                    int note = v[idx % v.Length] + 12 * (idx / v.Length);
                    // 마디 첫 박을 살짝 세게 쳐서 박자가 느껴지게 한다.
                    float vel = s == 0 ? velocity * 1.1f : velocity;
                    part.Add(c.Beat + s * stepBeats, noteBeats, note, vel);
                }
            }
        }

        /// <summary>
        /// 베이스. pattern 글자: R 근음, 5 오도, 3 삼도, O 한 옥타브 위 근음, L 아래 오도, - 쉼. 글자 하나가 stepBeats.
        /// 다음 글자가 '-'이면 그만큼 음을 늘린다.
        /// </summary>
        public static void Bass(Part part, List<ChordSpan> chords, int baseMidi, double stepBeats, string pattern, float velocity = 0.75f)
        {
            foreach (var c in chords)
            {
                int root = c.RootNear(baseMidi);
                int third = root + c.Intervals[1];
                int steps = (int)System.Math.Round(c.Length / stepBeats);
                for (int s = 0; s < steps; s++)
                {
                    char ch = pattern[s % pattern.Length];
                    if (ch == '-') continue;
                    int note;
                    switch (ch)
                    {
                        case '5': note = root + 7; break;
                        case '3': note = third; break;
                        case 'O': note = root + 12; break;
                        case 'L': note = root - 5; break;
                        default: note = root; break;
                    }
                    int len = 1;
                    while (s + len < steps && pattern[(s + len) % pattern.Length] == '-') len++;
                    part.Add(c.Beat + s * stepBeats, len * stepBeats * 0.9, note, s == 0 ? velocity * 1.08f : velocity);
                }
            }
        }

        /// <summary>
        /// 북 패턴을 곡 길이만큼 되풀이한다. 글자: x 보통, X 세게, o 약하게, - 쉼. 글자 하나가 stepBeats.
        /// </summary>
        public static void Drum(Part part, double startBeat, double lengthBeats, double stepBeats, string pattern, double midi = 60, float velocity = 0.7f)
        {
            int steps = (int)System.Math.Round(lengthBeats / stepBeats);
            for (int s = 0; s < steps; s++)
            {
                char ch = pattern[s % pattern.Length];
                if (ch == '-') continue;
                float v = ch == 'X' ? velocity * 1.3f : ch == 'o' ? velocity * 0.55f : velocity;
                part.Add(startBeat + s * stepBeats, stepBeats, midi, System.Math.Min(1f, v));
            }
        }
    }
}
