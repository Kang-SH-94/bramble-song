// 역할: 서식지에서 부는 가락 토막(PhraseKind)의 서식지 쪽 규칙: 박자, 들리는 거리, 서식지마다 조용한 화음 흐름,
//       오늘 덤불이 좋아하는 토막, 동료가 막힌 자리 앞에서 부르는 부름, 노래하는 돌의 가락.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 HabitatPlayer가 키 입력을 받아 PhraseBook으로 소리를 낸다.
// 왜: 서식지의 행동(살피기, 흔적, 막힌 자리, 노래하는 돌, 무리 이끌기)을 모두 같은 연주 입력으로 하게 해서
//     "음악 게임인데 덤불 파밍"이 되지 않게 한다. 달래기 새 방식과 같은 4토막(D 내려옴, F 부풂, J 통통, K 떨림)을 쓴다.
//     음 높이와 리듬은 소리 엔진(Audio/Logic/PhraseBook)이 악기마다 다르게 만든다.
namespace BrambleSong.Logic
{
    public static class HabitatPhraseBook
    {
        /// <summary>서식지 연주 박자(분당 박). 토막 시작을 반 박에 맞추는 시계.</summary>
        public const double Bpm = 100;
        public const double SecondsPerBeat = 60.0 / Bpm;
        /// <summary>8분음표 한 칸(초). PhraseBook.Render의 stepSeconds.</summary>
        public const double StepSeconds = SecondsPerBeat / 2;
        /// <summary>다음 토막을 이어 불 수 있을 때까지(박). 토막 끝 음이 울리는 동안 다음 토막을 겹쳐 시작할 수 있다.</summary>
        public const double PhraseBeats = 2;
        /// <summary>토막이 퍼지는 거리(타일). 이 안의 덤불·흔적·무리가 듣는다.</summary>
        public const double HearRange = 3.6;
        /// <summary>숨은 괴물이 악기를 알아듣는 거리(타일). 덤불 바로 앞까지 다가가야 한다(살금살금의 긴장).</summary>
        public const double TargetRange = 2.8;
        /// <summary>목동 가락의 높이대(미디 번호, 가운데 도 = 60).</summary>
        public const int BaseMidi = 64;

        /// <summary>
        /// 서식지마다 조용한 화음 흐름(4박씩). 반주 소리 파일이 없어도 토막 음이 이 화음에서 골라져 서로 어울린다.
        /// 빈터는 밝은 다장조, 샘가는 맑은 라장조, 늪은 그늘진 가단조, 동굴은 낮게 울리는 마단조.
        /// </summary>
        public static string Chords(HabitatId habitat)
        {
            switch (habitat)
            {
                case HabitatId.Spring: return "D:4 Bm:4 G:4 A:4";
                case HabitatId.Swamp: return "Am:4 F:4 Dm:4 E:4";
                case HabitatId.Cave: return "Em:4 C:4 Am:4 B:4";
                default: return "C:4 Am:4 F:4 G:4";
            }
        }

        /// <summary>지금 시각(초)에서 다음 반 박 시각. 누른 순간이 아니라 박에 맞춰 시작해야 음악처럼 들린다.</summary>
        public static double NextHalfBeat(double now)
        {
            double half = SecondsPerBeat / 2;
            return System.Math.Ceiling(now / half - 1e-6) * half;
        }

        /// <summary>오늘 이 서식지 덤불들이 좋아하는 토막. 맞히면 재료가 두 배. 날마다 바뀐다(맵 씨앗).</summary>
        public static PhraseKind BushFavorite(int day, HabitatId habitat)
        {
            var rng = new SeededRandom(unchecked(day * 613 + (int)habitat * 37 + 5));
            return (PhraseKind)(int)(rng.NextDouble() * 4);
        }

        /// <summary>
        /// 막힌 자리 앞에서 동료가 부르는 두 토막. 능력마다 그 괴물다운 몸짓 가락:
        /// 코 좋은 동료는 킁킁(통통→내려옴), 날쌘 동료는 날갯짓(떨림→통통), 늪 동료는 첨벙(내려옴→부풂),
        /// 차분한 동료는 느릿한 숨(부풂→부풂), 힘센 동료는 쿵쿵(내려옴→내려옴).
        /// </summary>
        public static PhraseKind[] CompanionCall(GateKind gate)
        {
            switch (gate)
            {
                case GateKind.Burrow: return new[] { PhraseKind.Bounce, PhraseKind.Fall };
                case GateKind.HighNest: return new[] { PhraseKind.Trill, PhraseKind.Bounce };
                case GateKind.DeepMud: return new[] { PhraseKind.Fall, PhraseKind.Swell };
                case GateKind.Hive: return new[] { PhraseKind.Swell, PhraseKind.Swell };
                default: return new[] { PhraseKind.Fall, PhraseKind.Fall };
            }
        }

        /// <summary>따라 부르기: 지금까지 분 토막(answered개)에 kind를 더해도 부름과 맞는지.</summary>
        public static bool AnswerMatches(PhraseKind[] call, int answered, PhraseKind kind)
        {
            return answered >= 0 && answered < call.Length && call[answered] == kind;
        }

        /// <summary>번역 키: "phrase.fall" 등.</summary>
        public static string NameKey(PhraseKind p)
        {
            switch (p)
            {
                case PhraseKind.Swell: return "phrase.swell";
                case PhraseKind.Bounce: return "phrase.bounce";
                case PhraseKind.Trill: return "phrase.trill";
                default: return "phrase.fall";
            }
        }
    }
}
