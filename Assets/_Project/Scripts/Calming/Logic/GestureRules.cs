// 역할: 새 달래기 방식 "몸짓 읽고 대답하기"의 규칙 표: 난이도 단계, 괴물이 부르는 몸짓 만들기, 빈 박에 더한 가락의 기분 취향, 종마다 숨은 좋아하는 가락.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmSession이 CalmStyle.GestureAnswer일 때 쓴다.
// 왜 이렇게: 떨어지는 노트를 치는 방식이 기존 리듬게임 같다는 시험 소감. 괴물이 몸짓(꼬리·앞발·귀·고개)으로 한 마디를 부르면
//            플레이어가 다음 마디에 그 몸짓의 가락 토막(PhraseKind)으로 대답한다. 키 하나 = 가락 한 토막이라 무엇을 눌러도 곡처럼 들린다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>달래기 방식. 저장·Inspector에 들어갈 수 있어 숫자를 직접 적는다.</summary>
    public enum CalmStyle { Lanes = 0, GestureAnswer = 1 }

    /// <summary>난이도 단계. 곡의 Difficulty(1~5)에서 정한다: 1~2 쉬움, 3 보통, 4~5 어려움.</summary>
    public enum GestureTier { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>
    /// 빈 박에 더한 가락에 괴물이 보인 반응. 도감·화면에 "알아낸 취향"으로 남는다.
    /// 숫자를 직접 적고 끝에만 추가한다(나중에 저장에 들어갈 수 있다).
    /// </summary>
    public enum TasteCue
    {
        None = 0,
        LikesFall = 1,
        LikesSwell = 2,
        LikesBounce = 3,
        LikesTrill = 4,
        LikesChange = 5,
        LikesSteady = 6,
        DislikesTrill = 7,
        DislikesRushing = 8,
        DislikesRepeat = 9,
        DislikesBounce = 10,
    }

    /// <summary>능력·건물이 달래기를 돕는 값. 기본값(default)은 아무 효과 없음.</summary>
    public struct CalmBoosts
    {
        /// <summary>편안함을 이만큼(0~100) 찬 채로 시작한다.</summary>
        public double StartCalm;
        /// <summary>어울림이 시작되는 콤보를 이만큼 줄인다(최소 3).</summary>
        public int HarmonyComboCut;
        /// <summary>편안함이 차는 양에 곱한다. 0이면 1로 본다.</summary>
        public double GainMultiplier;
    }

    /// <summary>괴물이 부르는 마디 안의 몸짓 하나.</summary>
    public sealed class GestureCue
    {
        /// <summary>몸짓하는 시각(초, 판정 시계).</summary>
        public double Time;
        /// <summary>몸짓 종류 = 대답할 가락 토막. 꼬리=Fall, 앞발=Swell, 귀=Bounce, 고개=Trill.</summary>
        public PhraseKind Kind;
        /// <summary>마디 안에서 몇 박째(0~3.5).</summary>
        public double Beat;
        /// <summary>몇 번째 주고받기인지(0부터).</summary>
        public int Cycle;
    }

    /// <summary>단계마다 다른 값. 숫자는 시험판(달래기 새 방식 시험판 4·5·6)에서 맞춘 값이다.</summary>
    public sealed class GestureTierRules
    {
        public GestureTier Tier;
        public int MinGestures;
        public int MaxGestures;
        /// <summary>반 박 자리에도 몸짓이 나온다(빠른 곡은 끈다).</summary>
        public bool HalfBeats;
        /// <summary>자리와 가락이 정확히 맞아야 한다. 끄면(쉬움) 대답 마디 안에서 그 몸짓의 가락을 아무 박에나 불어도 맞다.</summary>
        public bool Exact;
        /// <summary>대답 칸에 몸짓 표시를 남기는 주고받기 수. -1이면 늘 남긴다.</summary>
        public int HintCycles;
        /// <summary>판정 폭(초). 완벽은 이 값의 절반 남짓.</summary>
        public double Window;
        public double InterruptPenalty;
        public double WrongPenalty;
        public double MissPenalty;
        public double OffBeatPenalty;
        public double DislikePenalty;

        public bool ShowHint(int cycle) { return HintCycles < 0 || cycle < HintCycles; }
    }

    public static class GestureRules
    {
        /// <summary>
        /// 기능 스위치(작업 규칙 9번): 서식지 달래기를 몸짓 방식으로 할지. 끄면 예전 세로 노트 길 방식으로 돌아간다.
        /// 출시 뒤 문제가 생기면 코드를 되돌리지 않고 이 값만 false로 바꿔 패치한다.
        /// </summary>
        public static readonly bool Enabled = true;

        /// <summary>한 주고받기 = 괴물 부름 4박 + 대답 4박.</summary>
        public const int CycleBeats = 8;
        public const int CallBeats = 4;
        /// <summary>마디를 다 맞히면 더 차는 양(음 하나가 채우는 양의 배수).</summary>
        public const double PhraseBonus = 1.5;
        /// <summary>빈 박에 더한 가락이 채우는 양(음 하나의 배수). 좋아하면 더, 싫어하면 0.</summary>
        public const double FreeGain = 0.3;
        public const double FreeLikeGain = 0.35;
        /// <summary>숨은 좋아하는 가락(세 토막)을 불면 더 차는 양(편안함 %).</summary>
        public const double MotifCalm = 12;
        public const double MotifAlertRelief = 15;
        /// <summary>좋아하는 가락 세 토막은 이 박 안에 불어야 한 덩어리로 본다.</summary>
        public const double MotifBeats = 3;
        /// <summary>이 BPM 이상인 곡은 반 박 몸짓을 쓰지 않는다(너무 촘촘하다).</summary>
        public const double HalfBeatMaxBpm = 100;

        public static GestureTier TierFor(int songDifficulty)
        {
            if (songDifficulty >= 4) return GestureTier.Hard;
            if (songDifficulty == 3) return GestureTier.Normal;
            return GestureTier.Easy;
        }

        public static GestureTierRules Rules(GestureTier tier, double bpm)
        {
            switch (tier)
            {
                case GestureTier.Hard:
                    return new GestureTierRules
                    {
                        Tier = tier, MinGestures = 3, MaxGestures = 5, HalfBeats = bpm < HalfBeatMaxBpm, Exact = true, HintCycles = 0,
                        Window = 0.11, InterruptPenalty = 5, WrongPenalty = 10, MissPenalty = 8, OffBeatPenalty = 3, DislikePenalty = 7,
                    };
                case GestureTier.Normal:
                    return new GestureTierRules
                    {
                        Tier = tier, MinGestures = 2, MaxGestures = 3, HalfBeats = false, Exact = true, HintCycles = 2,
                        Window = 0.13, InterruptPenalty = 3, WrongPenalty = 6, MissPenalty = 5, OffBeatPenalty = 2, DislikePenalty = 4,
                    };
                default:
                    // 쉬움: 틀려도 경계가 오르지 않는다. 처음 하는 사람과 약한 괴물을 위한 단계.
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Easy, MinGestures = 1, MaxGestures = 2, HalfBeats = false, Exact = false, HintCycles = -1,
                        Window = 0.16, InterruptPenalty = 0, WrongPenalty = 0, MissPenalty = 0, OffBeatPenalty = 0, DislikePenalty = 0,
                    };
            }
        }

        // 기분마다 자주 나오는 몸짓(가락) 비율. 순서: Fall, Swell, Bounce, Trill.
        private static readonly double[] AnxiousWeights = { 3, 3, 1.5, 0.5 };
        private static readonly double[] CuriousWeights = { 1, 1.5, 3, 3 };
        private static readonly double[] AngryWeights = { 2.5, 3, 0.5, 1 };

        private static double[] WeightsFor(Mood mood)
        {
            switch (mood)
            {
                case Mood.Curious: return CuriousWeights;
                case Mood.Angry: return AngryWeights;
                default: return AnxiousWeights;
            }
        }

        public static PhraseKind PickKind(Mood mood, IRandom random)
        {
            var w = WeightsFor(mood);
            double sum = 0;
            for (int i = 0; i < w.Length; i++) sum += w[i];
            double r = random.NextDouble() * sum;
            for (int i = 0; i < w.Length; i++)
            {
                r -= w[i];
                if (r < 0) return (PhraseKind)i;
            }
            return PhraseKind.Fall;
        }

        /// <summary>
        /// 부름 마디 하나의 몸짓 자리(박)와 종류를 정해 positions/kinds에 채우고 개수를 돌려준다.
        /// 첫 몸짓은 늘 마디 첫 박이다(어디서 시작하는지 읽기 쉽게). progress(0~1)가 오를수록 몸짓이 늘어난다.
        /// 배열은 부르는 쪽이 8칸 이상으로 미리 만든다(메모리 새로 안 씀).
        /// </summary>
        public static int BuildCall(GestureTierRules rules, Mood mood, double progress, IRandom random, double[] positions, PhraseKind[] kinds)
        {
            int span = rules.MaxGestures - rules.MinGestures + 1;
            int count = rules.MinGestures + (int)Math.Floor(Math.Max(0, Math.Min(0.999, progress)) * span);
            count = Math.Max(1, Math.Min(rules.MaxGestures, count));
            int slots = rules.HalfBeats ? 8 : 4;
            count = Math.Min(count, slots);
            positions[0] = 0;
            int n = 1;
            int guard = 0;
            while (n < count && guard++ < 64)
            {
                int slot = 1 + (int)(random.NextDouble() * (slots - 1));
                double beat = rules.HalfBeats ? slot * 0.5 : slot;
                bool used = false;
                for (int i = 0; i < n; i++) if (Math.Abs(positions[i] - beat) < 1e-6) used = true;
                if (used) continue;
                positions[n++] = beat;
            }
            Array.Sort(positions, 0, n);
            for (int i = 0; i < n; i++) kinds[i] = PickKind(mood, random);
            return n;
        }

        /// <summary>
        /// 빈 박에 더한 가락 하나에 대한 반응을 cues에 채우고 개수를 돌려준다(최대 3).
        /// prevKind/prev2Kind는 바로 앞·그 앞 가락(-1이면 없음), gapBeats는 앞 가락과의 거리(박).
        /// 불안: 내려오는 가락·포근한 화음을 좋아하고, 반짝이는 떨림과 쉴 틈 없이 불기를 싫어한다.
        /// 궁금: 통통 튀는 가락·떨림·바뀌는 가락을 좋아하고, 같은 가락 세 번을 싫어한다.
        /// 화남: 포근한 화음과 같은 가락을 묵직하게 이어 가기를 좋아하고, 튀는 가락과 떨림을 싫어한다.
        /// </summary>
        public static int Taste(Mood mood, PhraseKind kind, int prevKind, int prev2Kind, double gapBeats, TasteCue[] cues)
        {
            int n = 0;
            int k = (int)kind;
            switch (mood)
            {
                case Mood.Curious:
                    if (kind == PhraseKind.Bounce) cues[n++] = TasteCue.LikesBounce;
                    if (kind == PhraseKind.Trill) cues[n++] = TasteCue.LikesTrill;
                    if (prevKind >= 0 && prevKind != k && n < 3) cues[n++] = TasteCue.LikesChange;
                    if (prevKind == k && prev2Kind == k && n < 3) cues[n++] = TasteCue.DislikesRepeat;
                    break;
                case Mood.Angry:
                    if (kind == PhraseKind.Swell) cues[n++] = TasteCue.LikesSwell;
                    if (prevKind == k && gapBeats >= 0.9) cues[n++] = TasteCue.LikesSteady;
                    if (kind == PhraseKind.Bounce) cues[n++] = TasteCue.DislikesBounce;
                    if (kind == PhraseKind.Trill) cues[n++] = TasteCue.DislikesTrill;
                    break;
                default:
                    if (kind == PhraseKind.Fall) cues[n++] = TasteCue.LikesFall;
                    if (kind == PhraseKind.Swell) cues[n++] = TasteCue.LikesSwell;
                    if (kind == PhraseKind.Trill) cues[n++] = TasteCue.DislikesTrill;
                    if (prevKind >= 0 && gapBeats < 0.9 && n < 3) cues[n++] = TasteCue.DislikesRushing;
                    break;
            }
            return n;
        }

        public static bool IsLike(TasteCue cue)
        {
            return cue >= TasteCue.LikesFall && cue <= TasteCue.LikesSteady;
        }

        /// <summary>
        /// 종과 기분마다 숨은 좋아하는 가락(세 토막). 이름 글자로 정해서 같은 괴물이면 늘 같다(도감에 남길 수 있게).
        /// 그 기분이 좋아하는 가락을 섞어 만들어 "취향을 알면 찾을 수 있게" 한다.
        /// </summary>
        public static void FavoriteMotif(string speciesId, Mood mood, PhraseKind[] motif)
        {
            uint h = 2166136261;
            string id = speciesId ?? "";
            for (int i = 0; i < id.Length; i++) h = (h ^ id[i]) * 16777619;
            h = (h ^ (uint)mood) * 16777619;
            var w = WeightsFor(mood);
            for (int i = 0; i < 3; i++)
            {
                h = h * 1103515245 + 12345;
                double r = (h >> 8) / (double)(1 << 24);
                motif[i] = PickWeighted(w, r);
            }
        }

        private static PhraseKind PickWeighted(double[] w, double r01)
        {
            double sum = 0;
            for (int i = 0; i < w.Length; i++) sum += w[i];
            double r = r01 * sum;
            for (int i = 0; i < w.Length; i++)
            {
                r -= w[i];
                if (r < 0) return (PhraseKind)i;
            }
            return (PhraseKind)(w.Length - 1);
        }
    }
}
