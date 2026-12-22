// 역할: 같은 경고가 짧은 사이에 되풀이되는지 세고, 세 번째부터는 짧은 글(첫 문장)로 짧게 띄우게 한다. 엔진 없는 계산.
// 붙이는 곳: 없음(일반 클래스). HabitatController가 하나 들고 Warn에서 부른다.
// 왜: 12-20 친구 테스트에서 "가진 악기로는 반응이 없어요…" 같은 같은 경고가 9번씩 두세 줄로 다시 떠 화면을 가렸다.
//   처음 두 번은 이유까지 다 보여 주고, 그 뒤로는 무엇이 막혔는지만 짧게 알린다.
// 성능: 칸은 미리 만들어 다시 쓴다. 경고가 뜰 때만 돌고 매 프레임 돌지 않는다.
namespace BrambleSong.Logic
{
    public sealed class RepeatNoticeTracker
    {
        /// <summary>이 번째부터 짧게 띄운다(처음 두 번은 다 보여 준다).</summary>
        public const int ShortFrom = 3;
        /// <summary>이 시간(초) 동안 다시 안 뜨면 처음부터 다시 센다.</summary>
        public const float ForgetSeconds = 90f;
        /// <summary>짧게 띄울 때 또렷하게 보이는 시간(초). 보통은 WorldNoticeLog.ShowSeconds.</summary>
        public const float ShortShowSeconds = 2.5f;
        /// <summary>기억하는 서로 다른 경고 수.</summary>
        public const int Slots = 8;

        private readonly string[] texts = new string[Slots];
        private readonly int[] counts = new int[Slots];
        private readonly float[] last = new float[Slots];

        /// <summary>이 경고가 몇 번째인지 센다(1부터). now는 서식지 시계.</summary>
        public int Count(string text, float now)
        {
            if (string.IsNullOrEmpty(text)) return 1;
            int free = -1, oldest = 0;
            for (int i = 0; i < Slots; i++)
            {
                if (texts[i] == text)
                {
                    float age = now - last[i];
                    // 시계가 되돌아갔거나(새 판) 오래 지났으면 처음부터
                    counts[i] = age < 0 || age > ForgetSeconds ? 1 : counts[i] + 1;
                    last[i] = now;
                    return counts[i];
                }
                if (texts[i] == null) { if (free < 0) free = i; }
                else if (last[i] < last[oldest] || texts[oldest] == null) oldest = i;
            }
            // 빈 칸이 있으면 거기, 없으면 가장 오래전에 뜬 경고 자리를 쓴다.
            int slot = free >= 0 ? free : oldest;
            texts[slot] = text;
            counts[slot] = 1;
            last[slot] = now;
            return 1;
        }

        public void Clear()
        {
            for (int i = 0; i < Slots; i++) { texts[i] = null; counts[i] = 0; last[i] = 0f; }
        }

        /// <summary>몇 번째인지로 짧게 띄울지.</summary>
        public static bool IsShort(int count)
        {
            return count >= ShortFrom;
        }

        /// <summary>
        /// 짧은 글: 첫 줄의 첫 문장까지. 문장 끝은 . ! ? 。 ！ ？ 뒤에 띄어쓰기·줄 끝이 오는 자리(일·중은 。！？ 바로 뒤).
        /// 첫 문장이 곧 전체면 그대로 돌려준다.
        /// </summary>
        public static string ShortForm(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int end = text.IndexOf('\n');
            if (end < 0) end = text.Length;
            for (int i = 0; i < end; i++)
            {
                char c = text[i];
                bool cjkEnd = c == '。' || c == '！' || c == '？';
                bool latinEnd = (c == '.' || c == '!' || c == '?') && (i + 1 >= end || text[i + 1] == ' ');
                if (cjkEnd || latinEnd) { end = i + 1; break; }
            }
            return end >= text.Length ? text : text.Substring(0, end);
        }
    }
}
