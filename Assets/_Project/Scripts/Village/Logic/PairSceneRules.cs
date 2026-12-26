// 역할: 짝짓기 뒤 짧은 장면(두 라비가 다가와 노래를 주고받고 둥지에 알이 놓임)의 시간표와 자리.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). PairSceneView가 그릴 때 묻고, PairSceneTests가 차례와 겹침을 검사한다.
using System;

namespace BrambleSong.Logic
{
    public static class PairSceneRules
    {
        /// <summary>장면 순서(초): 다가오기 → 네 소절 주고받기 → 하트 → 빛이 모이고 알이 놓임 → 알림 글 → 끝.</summary>
        public const float WalkEnd = 1.1f, SingStart = 1.3f, PhraseSeconds = 0.62f, HeartAt = 3.8f, GlowAt = 4f, EggAt = 4.5f, EggLanded = 5f, TextAt = 5.1f, End = 7f;
        public const int Phrases = 4, NotesPerPhrase = 2;
        public const int LabiSize = 190, NestW = 220, NestH = 89, EggSize = 118;
        private const float Hops = 3f, HopHeight = 16f, WalkFrom = 330f, StandAt = 192f, NoteFlight = 0.9f;

        // 두 라비가 같은 음계(솔 장조 다섯 음)로 묻고 답한다. 0·2번째 소절 = 수컷, 1·3번째 = 암컷.
        private static readonly int[] Pitches = { 62, 67, 67, 71, 69, 74, 71, 67 };

        /// <summary>둥지 가운데에서 떨어진 거리(칸). 통통 뛰어 다가와 제자리에 선다.</summary>
        public static float Distance(float t)
        {
            float k = Clamp(t / WalkEnd);
            return StandAt + (WalkFrom - StandAt) * (1f - k) * (1f - k);
        }

        /// <summary>뛰어오른 높이(칸). 걸음이 끝나면 0이다.</summary>
        public static float Hop(float t)
        {
            float k = t / WalkEnd;
            return k <= 0f || k >= 1f ? 0f : (float)Math.Abs(Math.Sin(k * Math.PI * Hops)) * HopHeight * (1f - 0.4f * k);
        }

        /// <summary>지금 노래하는 쪽: 0 = 수컷, 1 = 암컷, 아무도 아니면 -1.</summary>
        public static int Singer(float t)
        {
            int phrase = (int)Math.Floor((t - SingStart) / PhraseSeconds);
            return t < SingStart || phrase >= Phrases ? -1 : phrase % 2;
        }

        public static int NoteCount { get { return Phrases * NotesPerPhrase; } }
        public static float NoteTime(int i) { return SingStart + i * PhraseSeconds / NotesPerPhrase; }
        public static int NoteSide(int i) { return i / NotesPerPhrase % 2; }
        public static int NotePitch(int i) { return Pitches[i]; }

        /// <summary>날아가는 음표의 진행(0~1). 아직이거나 다 갔으면 -1.</summary>
        public static float NoteFlying(int i, float t)
        {
            float k = (t - NoteTime(i)) / NoteFlight;
            return k < 0f || k > 1f ? -1f : k;
        }

        /// <summary>알이 둥지 위로 남은 높이(칸). 천천히 내려앉는다.</summary>
        public static float EggLift(float t)
        {
            float k = 1f - Clamp((t - EggAt) / (EggLanded - EggAt));
            return 46f * k * k;
        }

        /// <summary>from에 시작해 seconds 동안 0에서 1로.</summary>
        public static float Ramp(float t, float from, float seconds) { return Clamp((t - from) / seconds); }

        private static float Clamp(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
