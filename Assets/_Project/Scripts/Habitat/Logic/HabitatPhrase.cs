// 역할: 서식지에서 부는 가락 토막(PhraseKind)의 서식지 쪽 규칙: 토막 길이, 들리는 거리,
//       오늘 덤불이 좋아하는 토막, 동료가 막힌 자리 앞에서 부르는 부름, 노래하는 돌의 가락.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 HabitatPlayer가 키 입력을 받아 PhraseBook으로 소리를 낸다.
// 왜: 서식지의 행동(살피기, 흔적, 막힌 자리, 노래하는 돌, 무리 이끌기)을 모두 같은 연주 입력으로 하게 해서
//     "음악 게임인데 덤불 파밍"이 되지 않게 한다. 달래기 새 방식과 같은 4토막(D 내려옴, F 부풂, J 통통, K 떨림)을 쓴다.
//     음 높이와 리듬은 소리 엔진(Audio/Logic/PhraseBook)이 악기마다 다르게 만들고, 빠르기·화음은 서식지 반주(HabitatBackingBook)를 따른다.
namespace BrambleSong.Logic
{
    public static class HabitatPhraseBook
    {
        /// <summary>토막 한 칸 길이(박). 키 하나 = 토막 하나 = 2박. 모든 음은 이 칸 안에서 끝난다(HabitatPhraseFit).</summary>
        public const double PhraseBeats = 2;
        /// <summary>토막이 퍼지는 거리(타일). 이 안의 덤불·흔적·무리가 듣는다.</summary>
        public const double HearRange = 3.6;
        /// <summary>
        /// 숨은 라비가 악기를 알아듣는 거리(타일). 연주할 때 발밑에 그리는 범위 원(HearRange)과 같게 둔다.
        /// 예전엔 2.8이라 원 안의 숨은 덤불이 반응하지 않고 악기만 저절로 넣어져 "원리를 모르겠다"는 지적이 나왔다.
        /// </summary>
        public const double TargetRange = HearRange;
        /// <summary>목동이 분 토막의 소리 크기(0~1, 음마다 세기에 곱한다). 소리 장치가 1에서 자르므로 이것이 가장 크다.</summary>
        public const float PlayerVolume = 1f;

        /// <summary>
        /// 누른 토막을 받을지. 토막(2박)은 앞 토막이 끝난 뒤 이어 울리므로, 빨리 여러 번 누르면 끝없이 줄 서서
        /// 손을 뗀 뒤에도 한참 연주가 이어졌다(사용자 지적: 한 키에 여러 음인데 연속 입력이 된다).
        /// 지금 울리는 토막 뒤에 한 토막까지만 기다리게 한다(곡을 이어 부르기에는 충분하다).
        /// </summary>
        /// <param name="secondsUntilFree">앞 토막들이 모두 끝나기까지 남은 초(없으면 0 이하)</param>
        public static bool AcceptsPhrase(double secondsUntilFree, double phraseSeconds)
        {
            return secondsUntilFree <= phraseSeconds + 0.02;
        }

        /// <summary>
        /// 누른 토막은 다음 반 박까지 기다렸다 울린다(startWait, 최대 반 박). 그 기다림은 줄 선 것으로 치지 않는다.
        /// 왜: "3 1"을 빠르게 이어 누르면 3이 아직 울리기 전이라 남은 시간이 한 토막을 넘어, 1이 아무 표시 없이 버려졌다.
        /// </summary>
        public static bool AcceptsPhrase(double secondsUntilFree, double phraseSeconds, double startWait)
        {
            return AcceptsPhrase(secondsUntilFree - startWait, phraseSeconds);
        }
        /// <summary>
        /// 노래하는 돌·동료·길 잃은 라비가 부르는 토막의 소리 크기. 한 옥타브 위 하프라 귀에 더 크게 들려서
        /// 목동 악기보다 확실히 작게 둔다. 예전 0.9 대 0.6에서는 "내 악기 소리가 돌 노래보다 너무 작다"는 지적(12-17)이 나왔다.
        /// </summary>
        public const float EchoVoiceVolume = 0.38f;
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
