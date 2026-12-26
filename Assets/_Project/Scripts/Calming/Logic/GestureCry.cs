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

        /// <summary>
        /// 기능 스위치: 라비 부름에서 울음과 함께 내 악기로 내가 대답할 음을 그대로 불러 준다(대답 소리 시안 1번).
        /// 끄면 예전처럼 울음만 낸다.
        /// </summary>
        public static readonly bool CallSingsAnswer = true;

        /// <summary>부름에서 악기 음과 같이 낼 때 울음 음량 비율(울음은 라비 표시로만 작게).</summary>
        public const float CryUnderNoteRatio = 0.55f;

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
        /// <summary>기능 스위치: 몸짓 달래기에서 내 대답도 라비 울음처럼 몸짓 하나 = 짧은 악기 음 하나로 낸다(끄면 예전 가락 토막).
        /// 왜: 라비 부름(짧은 울음)은 깔끔한데 내 대답은 가락 토막이라 음이 길고 다음 박까지 이어져 맞지 않게 들렸다(시험 소감).</summary>
        public static readonly bool AnswerSingleNote = true;

        /// <summary>내 대답 음 길이(초). 가장 빠른 곡(128 BPM)의 반 박보다 짧게 끊어 다음 박과 안 겹친다. 길게 하는 몸짓만 끝까지 늘린다.</summary>
        public const double AnswerSeconds = 0.22;

        /// <summary>그 빠르기에서의 대답 음 길이. 128 BPM보다 빠르면(별 6개) 반 박보다 짧게 줄여 다음 음과 안 겹치게 한다.</summary>
        public static double AnswerSecondsAt(double secondsPerBeat) { return System.Math.Min(AnswerSeconds, secondsPerBeat * 0.5 * 0.94); }

        /// <summary>대답 음 높이 범위(MIDI). 날카로운 고음(작업 규칙 10번)과 너무 낮아 뭉개지는 음을 피한다.</summary>
        public const int AnswerMidiLow = 60, AnswerMidiHigh = 85;

        /// <summary>기준음을 접어 넣는 한 옥타브 칸(67~78, 도5 언저리). 미리듣기에서 고른 대답 높이다. 폭이 12여야 어떤 기준음도 한 자리로 접힌다.</summary>
        public const int AnswerBaseLow = 67, AnswerBaseHigh = 78;

        /// <summary>
        /// 내 대답 음 높이: 그 기분의 기준음을 먼저 67~78로 접고, 몸짓별 반음(라비 울음과 같은 높낮이 차이)을 더한다.
        /// 왜: 예전엔 더한 뒤에 범위로 접어서, 몸짓마다 옥타브가 따로 옮겨져 높낮이 순서가 뒤섞였다(높은 몸짓이 더 낮게 나는 경우).
        /// </summary>
        [Obsolete("곡의 조 밖 음(반음 더하기)이 나온다. 대신 AnswerMidiInKey를 쓴다.")]
        public static int AnswerMidi(int baseMidi, PhraseKind kind)
        {
            int b = baseMidi;
            while (b > AnswerBaseHigh) b -= 12;
            while (b < AnswerBaseLow) b += 12;
            return b + SemitonesFor(kind);
        }

        public static float PitchFor(PhraseKind kind)
        {
            return (float)Math.Pow(2.0, SemitonesFor(kind) / 12.0);
        }

        /// <summary>몸짓(PhraseKind 0~7)마다 대답 음의 음계 걸음(조 안의 몇 칸 위·아래). 높낮이 순서는 Semitones와 같다.</summary>
        private static readonly int[] ScaleSteps = { -2, 0, 2, 3, -1, 1, 4, -4 };
        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };

        public static int ScaleStepsFor(PhraseKind kind)
        {
            int i = (int)kind;
            return i >= 0 && i < ScaleSteps.Length ? ScaleSteps[i] : 0;
        }

        /// <summary>
        /// 내 대답 음 높이: 곡의 으뜸음(tonicPitchClass, C=0)을 67~78로 접고, 몸짓별로 그 조의 음계 안에서 몇 칸 옮긴다.
        /// 왜: 예전엔 첫 가락 음에 반음(-4, +3 등)을 더해 조 밖 음이 났다. 바장조 곡에서 레♭·라♭이 울려 "음이 이상하다"는 소감(12-17).
        /// </summary>
        public static int AnswerMidiInKey(int tonicPitchClass, bool minor, PhraseKind kind)
        {
            return InKey(AnswerBaseLow, tonicPitchClass, minor, kind);
        }

        /// <summary>북 대답의 으뜸음을 접어 넣는 칸(47~58). 몸짓 ±4칸(±7반음)이 손북 음 범위(40~68) 안에 들어온다.</summary>
        public const int DrumBaseLow = 47;

        /// <summary>
        /// 북으로 대답할 때 손북 한 번의 높이. 피리·하프와 같은 조·같은 몸짓 높낮이로, 낮은 칸에서 고른다.
        /// 왜: 예전엔 북만 가락 토막(4~8번 두드림)을 그대로 쳐서, 빠른 곡(그림자표범 ★5)에서 누를 때마다 연타가 겹쳐 들렸다(12-17 소감).
        /// </summary>
        public static int DrumAnswerMidi(int tonicPitchClass, bool minor, PhraseKind kind)
        {
            return InKey(DrumBaseLow, tonicPitchClass, minor, kind);
        }

        private static int InKey(int baseLow, int tonicPitchClass, bool minor, PhraseKind kind)
        {
            int tonic = baseLow + (((tonicPitchClass - baseLow) % 12) + 12) % 12;
            var scale = minor ? MinorScale : MajorScale;
            int step = ScaleStepsFor(kind);
            int octave = step >= 0 ? step / 7 : -((-step + 6) / 7);
            int degree = step - octave * 7;
            return tonic + octave * 12 + scale[degree];
        }
    }
}
