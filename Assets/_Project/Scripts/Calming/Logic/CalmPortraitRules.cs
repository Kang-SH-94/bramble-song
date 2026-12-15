// 역할: 달래기 화면의 큰 라비 그림(초상)이 지금 어떤 반응을 보일지 고른다(라비의 몸짓, 대답이 맞았을 때 기쁨, 틀렸을 때 움찔).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmHud가 그릴 때 부르고, 나온 반응을 RabiPortrait에 넘긴다.
namespace BrambleSong.Logic
{
    public static class CalmPortraitRules
    {
        /// <summary>
        /// 가장 최근에 일어난 일을 반응으로 고른다. 나이(age)는 그 일이 일어난 뒤 지난 초이고, 일어나지 않았으면 큰 수(또는 음수)를 준다.
        /// cueKind: 라비가 마지막으로 한 몸짓(PhraseKind 번호, 없으면 -1). happyAge: 마디를 깨끗이 대답했거나 좋아하는 가락을 찾은 뒤.
        /// judgement·judgeAge: 마지막 판정. 틀린 판정(놓침·다른 몸짓·끼어들기·길게 누르기 끊김)이면 움찔.
        /// 같은 때 일어났으면 움찔 → 기쁨 → 몸짓 순서로 앞선다(실수가 가장 또렷이 보이게).
        /// </summary>
        public static PortraitReaction Pick(int cueKind, double cueAge, double happyAge, Judgement judgement, double judgeAge, out double age)
        {
            var best = PortraitReaction.None;
            age = 0;
            double bestAge = double.MaxValue;
            if (IsMistake(judgement)) Consider(PortraitReaction.Flinch, judgeAge, ref best, ref bestAge);
            Consider(PortraitReaction.Happy, happyAge, ref best, ref bestAge);
            Consider(PortraitMotion.FromGesture(cueKind), cueAge, ref best, ref bestAge);
            if (best != PortraitReaction.None) age = bestAge;
            return best;
        }

        public static bool IsMistake(Judgement j)
        {
            return j == Judgement.Miss || j == Judgement.WrongNote || j == Judgement.Interrupt || j == Judgement.HoldBroken;
        }

        private static void Consider(PortraitReaction r, double a, ref PortraitReaction best, ref double bestAge)
        {
            if (r == PortraitReaction.None || a < 0 || a >= PortraitMotion.ReactionLength(r)) return;
            if (a < bestAge) { best = r; bestAge = a; } // 먼저 본 것이 같은 나이면 이긴다(움찔 → 기쁨 → 몸짓)
        }
    }
}
