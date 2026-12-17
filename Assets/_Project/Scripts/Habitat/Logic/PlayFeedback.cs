// 역할: 서식지 연주 결과 기록(방금 분 토막 몇 개, 대상별 성공·실패 몇 줄)과 악보 곡 진행(2/3) 계산.
// 붙이는 곳: 없음(일반 클래스). HabitatController가 하나 들고, HabitatScreen이 목동 머리 위에 그린다.
// 왜: 연주해도 무엇을 불었는지, 어떤 대상·곡에 성공했는지 실패했는지 보이지 않았다는 지적(12-15).
//     매 프레임 그리므로 줄·토막 칸은 미리 만들어 두고 다시 쓴다(새 메모리 할당 없음, 작업 규칙 1번).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>결과 줄 종류. 그림 색에 쓴다.</summary>
    public enum PlayVerdict { Success = 0, Fail = 1, Info = 2 }

    public sealed class PlayResultLine
    {
        public string Text;
        public PlayVerdict Outcome;
        public float At;
        /// <summary>같은 대상의 진행 줄 묶음("stone" 등). 같은 묶음의 새 줄은 옛 줄을 바꿔 쓴다. 없으면 null.</summary>
        public string Group;
    }

    public sealed class PlayFeedbackLog
    {
        public const int MaxPhrases = 6;
        public const int MaxResults = 3;
        /// <summary>결과 줄·토막 줄이 보이는 시간(초). 끝 1초 동안 흐려진다.</summary>
        public const float ShowSeconds = 4f;

        // 오래된 것부터. 칸은 미리 만들어 둔다.
        private readonly PhraseKind[] phrases = new PhraseKind[MaxPhrases];
        private readonly PlayResultLine[] results = new PlayResultLine[MaxResults];

        public int PhraseCount { get; private set; }
        public int ResultCount { get; private set; }
        public float LastPhraseAt { get; private set; } = -100;

        public PlayFeedbackLog()
        {
            for (int i = 0; i < MaxResults; i++) results[i] = new PlayResultLine();
        }

        public PhraseKind PhraseAt(int i) { return phrases[i]; }
        public PlayResultLine ResultAt(int i) { return results[i]; }

        public void AddPhrase(PhraseKind k, float now)
        {
            // 쉰 지 오래면 새 줄로 시작한다(지난 연주와 섞여 보이지 않게).
            if (now - LastPhraseAt > ShowSeconds) PhraseCount = 0;
            if (PhraseCount == MaxPhrases)
            {
                for (int i = 1; i < MaxPhrases; i++) phrases[i - 1] = phrases[i];
                PhraseCount--;
            }
            phrases[PhraseCount++] = k;
            LastPhraseAt = now;
        }

        public void AddResult(PlayVerdict outcome, string text, float now)
        {
            AddResult(outcome, text, now, null);
        }

        /// <summary>
        /// 결과 줄을 더한다. group이 있으면 같은 묶음의 옛 줄을 지우고 새 줄만 남긴다.
        /// 왜: 노래하는 돌을 끝까지 맞히면 "노래하는 돌 2/3" 줄이 "성공!" 줄 위에 남아, 성공했는데 2/3으로 보였다(사용자 지적).
        /// </summary>
        public void AddResult(PlayVerdict outcome, string text, float now, string group)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (group != null)
            {
                for (int i = ResultCount - 1; i >= 0; i--)
                {
                    if (results[i].Group != group) continue;
                    // 지운 칸은 맨 뒤로 돌려 다시 쓴다(새 메모리 할당 없음).
                    var gone = results[i];
                    for (int j = i + 1; j < ResultCount; j++) results[j - 1] = results[j];
                    results[ResultCount - 1] = gone;
                    ResultCount--;
                }
            }
            // 같은 글이 이어지면(덤불 여러 개 등) 시간만 새로 한다.
            if (ResultCount > 0 && results[ResultCount - 1].Text == text && results[ResultCount - 1].Outcome == outcome)
            {
                results[ResultCount - 1].At = now;
                return;
            }
            if (ResultCount == MaxResults)
            {
                // 가장 오래된 줄 칸을 맨 뒤로 돌려 다시 쓴다.
                var old = results[0];
                for (int i = 1; i < MaxResults; i++) results[i - 1] = results[i];
                results[MaxResults - 1] = old;
                ResultCount--;
            }
            var r = results[ResultCount++];
            r.Text = text;
            r.Outcome = outcome;
            r.At = now;
            r.Group = group;
        }

        public void Clear()
        {
            PhraseCount = 0;
            ResultCount = 0;
        }

        /// <summary>0~1 보이는 정도: ShowSeconds 동안 1, 마지막 1초 동안 0으로.</summary>
        public static float Alpha(float at, float now)
        {
            float left = ShowSeconds - (now - at);
            return left <= 0 ? 0 : left >= 1 ? 1 : left;
        }
    }

    public static class SongProgressRules
    {
        /// <summary>
        /// 최근 토막 끝이 곡 앞부분과 몇 토막 맞는지(0~곡 길이). 예: 바람의 노래(K J K)에 최근 …K J 이면 2.
        /// </summary>
        public static int Progress(IList<PhraseKind> recent, PhraseKind[] seq)
        {
            int max = System.Math.Min(recent.Count, seq.Length);
            for (int k = max; k > 0; k--)
            {
                bool ok = true;
                for (int i = 0; i < k && ok; i++) ok = recent[recent.Count - k + i] == seq[i];
                if (ok) return k;
            }
            return 0;
        }

        /// <summary>아는 곡 가운데 가장 많이 맞은 곡(같으면 앞 곡). 하나도 안 맞으면 null.</summary>
        public static SongId? Best(IList<PhraseKind> recent, ICollection<int> known, out int progress)
        {
            progress = 0;
            SongId? best = null;
            foreach (var id in SongRules.All)
            {
                if (!known.Contains((int)id)) continue;
                int p = Progress(recent, SongRules.Sequence(id));
                if (p > progress)
                {
                    progress = p;
                    best = id;
                }
            }
            return best;
        }

        /// <summary>곡이 어긋났다고 알릴지: 두 토막 넘게 맞춰 가던 곡이 다음 토막에서 끊겼을 때만(한 토막은 우연히 자주 맞는다).</summary>
        public static bool Broke(int before, int after, int length)
        {
            return before >= 2 && before < length && after != before + 1;
        }
    }
}
