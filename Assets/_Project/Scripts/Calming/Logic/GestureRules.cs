// 역할: 새 달래기 방식 "몸짓 읽고 대답하기"의 규칙 표: 난이도 단계, 괴물이 부르는 몸짓 만들기, 빈 박에 더한 가락의 기분 취향, 종마다 숨은 좋아하는 가락.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmSession이 CalmStyle.GestureAnswer일 때 쓴다.
// 왜 이렇게: 떨어지는 노트를 치는 방식이 기존 리듬게임 같다는 시험 소감. 괴물이 몸짓(꼬리·앞발·귀·고개)으로 한 마디를 부르면
//            플레이어가 다음 마디에 그 몸짓의 가락 토막(PhraseKind)으로 대답한다. 키 하나 = 가락 한 토막이라 무엇을 눌러도 곡처럼 들린다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>달래기 방식. 저장·Inspector에 들어갈 수 있어 숫자를 직접 적는다.</summary>
    public enum CalmStyle { Lanes = 0, GestureAnswer = 1 }

    /// <summary>
    /// 난이도 이름표(쉬움·보통·어려움). 실제 값은 라비 등급(★1~5, MonsterSpec.Grade)마다 따로 정한다(GestureRules.ForGrade).
    /// ★1 쉬움, ★2~3 보통, ★4~5 어려움.
    /// </summary>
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
        // 악기 2·3단계 가락(6키·8키)에 대한 취향.
        LikesLeap = 11,
        LikesTurn = 12,
        LikesClimb = 13,
        LikesHush = 14,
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
        /// <summary>
        /// 플레이어 악기의 키 수(악기 등급: 1단계 4, 2단계 6, 3단계 8). 0이면 4로 본다.
        /// 라비 부름의 몸짓 종류는 이 수를 넘지 않는다(누를 수 없는 몸짓을 부르지 않게).
        /// </summary>
        public int KeyCount;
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
        /// <summary>길게 하는 몸짓이면 이어지는 박 수(0이면 짧은 몸짓). 대답도 그만큼 길게 누른다.</summary>
        public double HoldBeats;
    }

    /// <summary>단계마다 다른 값. 숫자는 시험판(달래기 새 방식 시험판 4·5·6)에서 맞춘 값이다.</summary>
    public sealed class GestureTierRules
    {
        public GestureTier Tier;
        /// <summary>라비 등급 ★1~5. 등급마다 값이 모두 달라 체감 차이가 나게 한다(시험 소감: 다 1단계 같음).</summary>
        public int Grade;
        /// <summary>부름에 쓰는 몸짓 종류 수(2~4). 적을수록 외우기 쉽다. 그 기분이 자주 쓰는 몸짓부터 고른다.</summary>
        public int KindCount = 4;
        /// <summary>첫 몸짓 뒤 몸짓 하나가 반 박(엇박) 자리에 놓일 확률. HalfBeats가 꺼져 있으면 쓰지 않는다.</summary>
        public double OffBeatChance;
        /// <summary>몸짓 하나가 길게 하는 몸짓(홀드)일 확률. 뒤 몸짓까지 1박 넘게 비어 있을 때만.</summary>
        public double HoldChance;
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

        /// <summary>기능 스위치(작업 규칙 9번): 길게 누르는 몸짓(홀드). 끄면 모든 몸짓이 짧게 누르기로 돌아간다.</summary>
        public static readonly bool HoldsEnabled = true;

        /// <summary>기능 스위치(작업 규칙 9번): 부름과 대답 사이 세기 마디(4·3·2·1). 끄면 부름 바로 뒤에 대답이 온다.
        /// 왜: 부름이 끝나자마자 대답이 시작돼 첫 박을 잡기 어려웠다(시험 소감).</summary>
        public static readonly bool AnswerCountInEnabled = true;

        /// <summary>
        /// 이웃 몸짓 키를 늦게·일찍 눌렀다고 보는 거리(초). 이 안에 같은 키 몸짓이 있으면 지금 몸짓을 "틀림"으로 먹지 않는다.
        /// 판정 폭(±0.13)은 그대로 두고, 실수가 다음 몸짓으로 번지는 것만 막는다.
        /// </summary>
        public const double NeighborGrace = 0.4;

        /// <summary>기능 스위치: 모든 박(세기 마디 포함)에 끊김 없이 은은한 박 소리(메트로놈)를 깐다.</summary>
        public static readonly bool GuideBeatsEnabled = true;

        /// <summary>
        /// 기능 스위치: 박 방식 3번(미리듣기에서 사용자가 고름). 마디 첫 박은 낮은 테 북(강), 나머지 박은 나무 블록(약),
        /// 박 사이(반 박)에 작은 셰이커, 세기는 솔·미·레 뒤 높은 도. 끄면 모든 박이 같은 나무 블록, 세기는 같은 음 셋 뒤 높은 음.
        /// </summary>
        public static readonly bool AccentedGuide = true;

        /// <summary>한 주고받기 안의 박(0부터)이 마디 첫 박(강)인지. 부름·세기·대답이 4박씩이라 4박마다.</summary>
        public static bool IsBarStart(int beatInCycle) { return beatInCycle % 4 == 0; }

        /// <summary>세기 박 소리 높이 차례(0~3): 솔·미·레·높은 도. 마지막(높은 도)이 "이제 대답" 신호다.</summary>
        public static int CountToneIndex(int countIndex, int countBeats)
        {
            if (countIndex >= countBeats - 1) return 3;
            return AccentedGuide ? Math.Min(countIndex, 2) : 0;
        }

        /// <summary>기능 스위치: 몸짓 방식에서 반주(곡)를 깔지. 끄면 가이드 박·라비 울음·내 가락만 들린다.</summary>
        public static readonly bool BackingEnabled = false;

        /// <summary>
        /// 준비 박(시작 세기)을 곡 첫 화음으로 셀지. 반주를 끈 몸짓 방식은 화음 대신 가이드 박·세기 소리로 센다.
        /// 왜: 반주를 꺼도 준비 박만 길게 울리는 화음이 남아, 들어갈 때 거슬리고 오래 남았다(연습 소감).
        /// </summary>
        public static bool UsesChordIntro(CalmStyle style)
        {
            return style != CalmStyle.GestureAnswer || BackingEnabled;
        }

        /// <summary>기능 스위치: 편안함이 다 차도 지금 주고받기(대답 마디) 끝까지 치고 끝낸다. 끄면 다 찬 순간 끝난다.</summary>
        public static readonly bool FinishAtCycleEnd = true;
        /// <summary>괴물 부름 마디 박 수.</summary>
        public const int CallBeats = 4;
        /// <summary>내 대답 마디 박 수.</summary>
        public const int AnswerBeats = 4;
        /// <summary>세기 마디 박 수. 한 마디(4박)라 곡의 마디 흐름(4박자)이 어긋나지 않는다.</summary>
        public const int AnswerCountInBeats = 4;
        /// <summary>부름과 대답 사이 박 수(스위치가 꺼지면 0).</summary>
        public static int GapBeats { get { return AnswerCountInEnabled ? AnswerCountInBeats : 0; } }
        /// <summary>주고받기 안에서 대답 마디가 시작하는 박.</summary>
        public static int AnswerStart { get { return CallBeats + GapBeats; } }
        /// <summary>한 주고받기 = 괴물 부름 4박 + 세기 4박 + 대답 4박.</summary>
        public static int CycleBeats { get { return CallBeats + GapBeats + AnswerBeats; } }
        /// <summary>마디를 다 맞히면 더 차는 양(음 하나가 채우는 양의 배수).</summary>
        public const double PhraseBonus = 1.5;
        /// <summary>빈 박에 더한 가락이 채우는 양(음 하나의 배수). 좋아하면 더, 싫어하면 0.</summary>
        public const double FreeGain = 0.3;
        public const double FreeLikeGain = 0.35;
        /// <summary>숨은 좋아하는 가락(세 토막)을 불면 더 차는 양(편안함 %).</summary>
        public const double MotifCalm = 12;
        public const double MotifAlertRelief = 15;
        /// <summary>길게 누르는 몸짓을 끝까지 이으면 더 차는 양(음 하나가 채우는 양의 배수).</summary>
        public const double HoldBonus = 0.6;
        /// <summary>끝나기 이 박 전부터는 떼도 끝까지 이은 것으로 본다(손을 떼는 순간이 조금 빨라도 괜찮게).</summary>
        public const double HoldReleaseGrace = 0.25;
        /// <summary>길게 누르는 몸짓의 가장 긴 길이(박).</summary>
        public const double MaxHoldBeats = 2;
        /// <summary>좋아하는 가락 세 토막은 이 박 안에 불어야 한 덩어리로 본다.</summary>
        public const double MotifBeats = 3;

        public static GestureTier TierFor(int songDifficulty)
        {
            if (songDifficulty >= 4) return GestureTier.Hard;
            if (songDifficulty == 3) return GestureTier.Normal;
            return GestureTier.Easy;
        }

        /// <summary>판정 폭(초). 등급과 상관없이 같다(사용자 결정: 판정 폭으로 어렵게 하지 않는다). CalmSession.GoodWindow와 같은 값.</summary>
        public const double SharedWindow = 0.13;

        /// <summary>
        /// 라비 등급(★1~6)마다의 값. 기준(사용자 결정): 예전 가시여우 곡 느낌이 ★1, 예전 폭풍매 곡 느낌이 ★2.
        /// 그 위로 부름 몸짓 수, 엇박(반 박) 비율, 몸짓 종류, 틀렸을 때 경계가 한 단계씩 오른다.
        /// 판정 폭은 모든 등급이 같다. 곡 빠르기는 곡 표(CalmSongBook)에서 이미 등급을 따라 오른다.
        /// 몸짓 종류(KindCount)는 플레이어 악기의 키 수를 넘지 않게 CalmSession이 다시 줄인다.
        /// bpm은 지금 쓰지 않지만 곡이 아주 빠를 때 몸짓 수를 줄이는 자리로 남겨 둔다.
        /// </summary>
        public static GestureTierRules ForGrade(int grade, double bpm)
        {
            switch (Math.Max(1, Math.Min(6, grade)))
            {
                case 6:
                    // ★6 주인(흔적 우두머리 등, 사용자 12-18 승인): 부름 7~8개로 대답 마디의 반 박 자리를 거의 다 채우고 엇박 85%.
                    // 판정 폭은 그대로, 몸짓 종류는 8(키 수가 적으면 CalmSession이 줄인다), 벌점은 ★5보다 한 칸씩 높다.
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Hard, Grade = 6, MinGestures = 7, MaxGestures = 8, HalfBeats = true, OffBeatChance = 0.85, HoldChance = 0.25, KindCount = 8,
                        Exact = true, HintCycles = 0, Window = SharedWindow,
                        InterruptPenalty = 8, WrongPenalty = 14, MissPenalty = 12, OffBeatPenalty = 5, DislikePenalty = 10,
                    };
                case 5:
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Hard, Grade = 5, MinGestures = 6, MaxGestures = 7, HalfBeats = true, OffBeatChance = 0.7, HoldChance = 0.3, KindCount = 8,
                        Exact = true, HintCycles = 0, Window = SharedWindow,
                        InterruptPenalty = 7, WrongPenalty = 13, MissPenalty = 11, OffBeatPenalty = 4, DislikePenalty = 9,
                    };
                case 4:
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Hard, Grade = 4, MinGestures = 5, MaxGestures = 6, HalfBeats = true, OffBeatChance = 0.5, HoldChance = 0.35, KindCount = 8,
                        Exact = true, HintCycles = 0, Window = SharedWindow,
                        InterruptPenalty = 6, WrongPenalty = 12, MissPenalty = 10, OffBeatPenalty = 4, DislikePenalty = 8,
                    };
                case 3:
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Hard, Grade = 3, MinGestures = 4, MaxGestures = 5, HalfBeats = true, OffBeatChance = 0.3, HoldChance = 0.4, KindCount = 6,
                        Exact = true, HintCycles = 0, Window = SharedWindow,
                        InterruptPenalty = 6, WrongPenalty = 11, MissPenalty = 9, OffBeatPenalty = 3, DislikePenalty = 7,
                    };
                case 2:
                    // 예전 "어려움"을 빠른 곡(폭풍매 128 BPM)에서 할 때의 느낌: 정박 3~4개, 표시 없음, 틀리면 경계가 크게 오른다.
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Normal, Grade = 2, MinGestures = 3, MaxGestures = 4, HalfBeats = false, OffBeatChance = 0, HoldChance = 0.4, KindCount = 4,
                        Exact = true, HintCycles = 0, Window = SharedWindow,
                        InterruptPenalty = 5, WrongPenalty = 10, MissPenalty = 8, OffBeatPenalty = 3, DislikePenalty = 7,
                    };
                default:
                    // ★1 = 예전 "쉬움"(가시여우 곡 느낌): 틀려도 경계가 오르지 않고, 대답 마디 아무 박에 불어도 맞다.
                    return new GestureTierRules
                    {
                        Tier = GestureTier.Easy, Grade = 1, MinGestures = 1, MaxGestures = 2, HalfBeats = false, OffBeatChance = 0, HoldChance = 0.5, KindCount = 4,
                        Exact = false, HintCycles = -1, Window = SharedWindow,
                        InterruptPenalty = 0, WrongPenalty = 0, MissPenalty = 0, OffBeatPenalty = 0, DislikePenalty = 0,
                    };
            }
        }

        // 기분마다 자주 나오는 몸짓(가락) 비율. 순서: Fall, Swell, Bounce, Trill, Leap, Turn, Climb, Hush.
        // 앞 넷은 예전 값 그대로라 4키 악기에서 부름이 예전과 같다.
        private static readonly double[] AnxiousWeights = { 3, 3, 1.5, 0.5, 0.5, 1, 1.5, 2.5 };
        private static readonly double[] CuriousWeights = { 1, 1.5, 3, 3, 2.5, 2.5, 1.5, 0.5 };
        private static readonly double[] AngryWeights = { 2.5, 3, 0.5, 1, 1.5, 0.5, 2.5, 2 };
        /// <summary>몸짓 종류 수(PhraseKind 개수).</summary>
        public const int KindTotal = 8;
        /// <summary>숨은 좋아하는 가락은 4키 악기로도 불 수 있게 앞 네 몸짓에서만 고른다.</summary>
        private const int MotifKinds = 4;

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
            return PickKind(mood, random, MotifKinds);
        }

        /// <summary>
        /// 앞에서부터 kindCount가지 몸짓(키 kindCount개로 누를 수 있는 가락) 안에서 기분 비율대로 고른다. 메모리 새로 안 씀.
        /// </summary>
        public static PhraseKind PickKind(Mood mood, IRandom random, int kindCount)
        {
            var w = WeightsFor(mood);
            kindCount = Math.Max(1, Math.Min(w.Length, kindCount));
            double sum = 0;
            for (int i = 0; i < kindCount; i++) sum += w[i];
            double r = random.NextDouble() * sum;
            for (int i = 0; i < kindCount; i++)
            {
                r -= w[i];
                if (r < 0) return (PhraseKind)i;
            }
            return (PhraseKind)(kindCount - 1);
        }

        /// <summary>그 몸짓 종류 수로 부를 수 있는 몸짓인지(화면 안내·테스트용).</summary>
        public static bool KindInUse(PhraseKind kind, int kindCount)
        {
            return (int)kind >= 0 && (int)kind < kindCount;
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
            // 정박 자리 1·2·3박, 엇박 자리 0.5·1.5·2.5·3.5박. 첫 몸짓은 늘 0박.
            int onSlots = 3;
            int offSlots = rules.HalfBeats ? 4 : 0;
            count = Math.Min(count, 1 + onSlots + offSlots);
            positions[0] = 0;
            int n = 1;
            int guard = 0;
            while (n < count && guard++ < 128)
            {
                bool off = offSlots > 0 && random.NextDouble() < rules.OffBeatChance;
                double beat = off ? 0.5 + (int)(random.NextDouble() * offSlots) : 1 + (int)(random.NextDouble() * onSlots);
                bool used = false;
                for (int i = 0; i < n; i++) if (Math.Abs(positions[i] - beat) < 1e-6) used = true;
                if (used) continue;
                positions[n++] = beat;
            }
            // 난수가 계속 같은 자리를 고르면(고정 난수 테스트 등) 빈 자리를 앞에서부터 채워 개수를 맞춘다.
            for (int h = 1; h < 8 && n < count; h++)
            {
                double beat = h * 0.5;
                bool isOff = (h % 2) == 1;
                if (isOff && offSlots == 0) continue;
                bool used = false;
                for (int i = 0; i < n; i++) if (Math.Abs(positions[i] - beat) < 1e-6) used = true;
                if (!used) positions[n++] = beat;
            }
            Array.Sort(positions, 0, n);
            for (int i = 0; i < n; i++) kinds[i] = PickKind(mood, random, rules.KindCount);
            return n;
        }

        /// <summary>
        /// 부름의 몸짓마다 길게 할지 정해 holds에 박 수를 채운다(0 = 짧게).
        /// 뒤 몸짓까지(마지막이면 마디 끝까지) 1.5박 이상 비어 있을 때만 홀드가 되고, 길이는 빈 박에서 반 박을 뺀 만큼(최대 2박).
        /// 그래야 홀드를 떼고 다음 몸짓을 누를 틈이 있다. 음이 이어져야 할 긴 자리를 홀드로 채워 곡이 툭 끊기지 않게 한다.
        /// </summary>
        public static void AssignHolds(GestureTierRules rules, double[] positions, int count, IRandom random, double[] holds)
        {
            for (int i = 0; i < count; i++)
            {
                holds[i] = 0;
                if (!HoldsEnabled) continue;
                double next = i + 1 < count ? positions[i + 1] : CallBeats;
                double gap = next - positions[i];
                if (gap < 1.5 || random.NextDouble() >= rules.HoldChance) continue;
                holds[i] = Math.Min(MaxHoldBeats, Math.Floor((gap - 0.5) * 2) / 2);
            }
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
                    if (kind == PhraseKind.Leap) cues[n++] = TasteCue.LikesLeap;
                    if (kind == PhraseKind.Turn) cues[n++] = TasteCue.LikesTurn;
                    if (kind == PhraseKind.Bounce) cues[n++] = TasteCue.LikesBounce;
                    if (kind == PhraseKind.Trill) cues[n++] = TasteCue.LikesTrill;
                    if (prevKind >= 0 && prevKind != k && n < 3) cues[n++] = TasteCue.LikesChange;
                    if (prevKind == k && prev2Kind == k && n < 3) cues[n++] = TasteCue.DislikesRepeat;
                    break;
                case Mood.Angry:
                    if (kind == PhraseKind.Climb) cues[n++] = TasteCue.LikesClimb;
                    if (kind == PhraseKind.Swell) cues[n++] = TasteCue.LikesSwell;
                    if (prevKind == k && gapBeats >= 0.9) cues[n++] = TasteCue.LikesSteady;
                    if (kind == PhraseKind.Bounce) cues[n++] = TasteCue.DislikesBounce;
                    if (kind == PhraseKind.Trill) cues[n++] = TasteCue.DislikesTrill;
                    break;
                default:
                    if (kind == PhraseKind.Hush) cues[n++] = TasteCue.LikesHush;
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
            return (cue >= TasteCue.LikesFall && cue <= TasteCue.LikesSteady) || (cue >= TasteCue.LikesLeap && cue <= TasteCue.LikesHush);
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
            var w = mood == Mood.Curious ? CuriousMotif : mood == Mood.Angry ? AngryMotif : AnxiousMotif;
            for (int i = 0; i < 3; i++)
            {
                h = h * 1103515245 + 12345;
                double r = (h >> 8) / (double)(1 << 24);
                motif[i] = PickWeighted(w, r);
            }
        }

        // 좋아하는 가락용: 앞 네 몸짓의 비율만(4키 악기로도 찾을 수 있게). 위 표의 앞 넷과 같다.
        private static readonly double[] AnxiousMotif = { 3, 3, 1.5, 0.5 };
        private static readonly double[] CuriousMotif = { 1, 1.5, 3, 3 };
        private static readonly double[] AngryMotif = { 2.5, 3, 0.5, 1 };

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
