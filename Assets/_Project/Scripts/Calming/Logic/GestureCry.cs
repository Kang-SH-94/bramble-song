// 역할: 달래기에서 라비가 몸짓으로 부를 때 내는 울음의 규칙(몸짓마다 음 높이, 기능 스위치).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmVoice.VoiceCues가 부른다.
// 왜 이렇게: 라비 부름을 악기 가락으로 불렀더니 "라비가 내는 소리 같지 않고, 높고 이어져 박이 안 느껴진다"는 시험 소감.
//            달래기는 꼭 음악처럼 들릴 필요는 없다고 해서, 몸짓 하나 = 그 라비 울음 한 번으로 부른다.
//            몸짓마다 울음 높이를 조금 달리해 귀로도 어느 몸짓인지 구분되게 한다. 높은 쪽은 작게만 올린다(날카로운 고음 금지).
using System;

namespace BrambleSong.Logic
{
    public static class GestureCry
    {
        /// <summary>기능 스위치. 끄면 예전처럼 라비가 좋아하는 악기 가락으로 부른다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>몸짓(PhraseKind 0~7)마다 울음 높이(반음). 내려가는 꼬리는 낮게, 귀·고개는 조금 높게.</summary>
        private static readonly int[] Semitones = { -4, 0, 3, 5, -2, 2, 7, -7 };

        /// <summary>길게 하는 몸짓은 박마다 한 번 더 울되, 이만큼 작게(첫 울음 대비).</summary>
        public const float HoldRepeatVolume = 0.6f;

        public static int SemitonesFor(PhraseKind kind)
        {
            int i = (int)kind;
            return i >= 0 && i < Semitones.Length ? Semitones[i] : 0;
        }

        /// <summary>AudioSource.pitch에 줄 배율(1 = 그대로).</summary>
        public static float PitchFor(PhraseKind kind)
        {
            return (float)Math.Pow(2.0, SemitonesFor(kind) / 12.0);
        }
    }
}
