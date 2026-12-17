// 역할: 도감·달래기 화면의 큰 라비 그림(초상)이 숨 쉬고, 눈 깜빡이고, 꼬리·귀를 움직이고, 반응하는 자세를 시간으로 계산한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RabiPortrait(그리는 쪽)가 매 그리기마다 Compute를 부르고, 나온 값만큼 부위 그림을 옮겨 그린다.
// 왜 규칙 코드로 따로 두나: 움직임 수치(얼마나 자주, 몇 픽셀)를 Unity 없이 테스트하고, 나중에 고퀄 그림으로 바꿔도 같은 움직임을 쓰게.
// 단위: 값은 "그림 픽셀"(초상 원본 한 칸). 위로 +. 픽셀 그림은 그리는 쪽이 정수로 반올림한다(반 칸 움직임은 흐려 보인다).
using System;

namespace BrambleSong.Logic
{
    /// <summary>초상이 보이는 반응. 몸짓 8가지는 달래기의 PhraseKind 순서(꼬리·앞발·귀·고개·발·몸·등·입)와 같다. 숫자를 직접 적는다(작업 규칙 9번).</summary>
    public enum PortraitReaction
    {
        None = 0,
        Tail = 1,
        Paw = 2,
        Ear = 3,
        Head = 4,
        Foot = 5,
        Body = 6,
        Back = 7,
        Mouth = 8,
        /// <summary>기쁨: 톡 뛰고 눈을 웃는 모양(감은 눈)으로.</summary>
        Happy = 9,
        /// <summary>움찔: 좌우로 떨고 귀를 젖힌다(틀렸을 때).</summary>
        Flinch = 10,
        /// <summary>도감에서 눌렀을 때: 짧게 뛰고 귀를 쫑긋.</summary>
        Poke = 11,
    }

    /// <summary>한 순간의 자세. 모든 값은 그림 픽셀(위로 +), 프레임은 0(기본)·1(다른 모양).</summary>
    public struct PortraitPose
    {
        /// <summary>그림 전체(다리 포함) 이동: 뛰기·떨기.</summary>
        public float AllX, AllY;
        /// <summary>숨: 몸통·머리·꼬리가 오르내린다(다리는 땅에 그대로).</summary>
        public float BreathY;
        public float HeadX, HeadY;
        public float TailX, TailY;
        public float EarY;
        public float LegFrontY, LegBackY;
        public int TailFrame, EarFrame;
        /// <summary>눈 감음(깜빡임·기쁨).</summary>
        public bool Blink;
    }

    public static class PortraitMotion
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 도감·달래기에 예전 작은 초상만 그린다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>숨 한 번 길이(초). 종마다 seed로 ±10% 달라 여러 라비가 같은 박자로 숨 쉬지 않게.</summary>
        public const double BreathSeconds = 2.6;
        /// <summary>눈 깜빡임 사이(초): 3~5초 사이에서 칸마다 정해진다.</summary>
        public const double BlinkGapMin = 3.0, BlinkGapMax = 5.0;
        public const double BlinkLength = 0.14;
        /// <summary>귀 쫑긋 사이(초).</summary>
        public const double EarGapMin = 4.0, EarGapMax = 7.0;
        public const double EarLength = 0.18;
        /// <summary>꼬리 살랑 사이(초)와 길이.</summary>
        public const double TailGap = 2.2, TailLength = 0.5;

        /// <summary>
        /// 매끈한 큰 그림(고퀄 초상)에서 움직임 한 칸 = 캔버스 높이 / 이 값(텍스처 픽셀).
        /// 왜: 움직임 수치는 높이 40칸 남짓한 픽셀 초상에 맞춰 정했다. 높이 256 그림에 1픽셀씩 움직이면 숨·뛰기가 안 보인다.
        /// 60이면 높이 256 그림에서 한 칸 ≈ 4.3픽셀: 숨 한 번이 몸 높이의 약 2%, 기쁨 뛰기가 약 7%.
        /// </summary>
        public const float SmoothUnitDivisor = 60f;

        /// <summary>
        /// 매끈한 큰 그림에서 부위(머리·귀·꼬리·다리)가 몸에서 따로 움직이는 양의 비율. 그림 전체(뛰기·떨기)와 숨은 그대로 둔다.
        /// 왜: 수채 그림은 한 장을 잘라 만든 부위라, 머리를 픽셀 초상만큼(최대 2칸 ≈ 9픽셀) 옮기면 목이 몸에 파고들거나
        /// 잘린 자리가 계단처럼 보였다(12-17 소감). 0.35면 고개 끄덕임이 약 3픽셀로, 움직임은 보이고 이음매는 안 보인다.
        /// </summary>
        public const float SmoothPartScale = 0.35f;

        /// <summary>
        /// 매끈한 큰 그림에서 귀는 머리와 한 몸으로만 움직인다(다른 모양 ear_alt로 바꾸지 않고, 따로 올리지 않는다).
        /// 왜: 수채 그림의 귀 다른 모양은 귀 밑동이 잘린 듯 보였다(12-17 테이밍 반응 시안 소감). 픽셀 초상은 그대로 쫑긋한다.
        /// </summary>
        public static readonly bool SmoothEarFollowsHead = true;

        /// <summary>부위 움직임 배율: 매끈한 그림이면 SmoothPartScale, 픽셀 그림은 1(칸 단위라 이음매가 없다).</summary>
        public static float PartScale(bool smooth)
        {
            return smooth ? SmoothPartScale : 1f;
        }

        /// <summary>움직임 한 칸의 크기(텍스처 픽셀). 픽셀 그림(smooth=false)은 늘 1.</summary>
        public static float MotionUnit(float canvasHeight, bool smooth)
        {
            if (!smooth || canvasHeight <= 0) return 1f;
            return Math.Max(1f, canvasHeight / SmoothUnitDivisor);
        }

        /// <summary>반응이 이어지는 시간(초). 이보다 오래되면 반응 없음과 같다.</summary>
        public static double ReactionLength(PortraitReaction r)
        {
            switch (r)
            {
                case PortraitReaction.None: return 0;
                case PortraitReaction.Happy: return 0.55;
                case PortraitReaction.Flinch: return 0.4;
                case PortraitReaction.Poke: return 0.45;
                default: return 0.5; // 몸짓 8가지: 반 박~한 박 사이에 끝나게
            }
        }

        /// <summary>
        /// t초(연출 시계)의 자세를 계산한다. seed는 종마다 다른 수(이름 해시), reaction과 reactionAge(반응이 시작된 뒤 지난 초)로 반응을 더한다.
        /// 같은 입력이면 늘 같은 자세(난수 없이 칸 번호 해시로 정한다): 테스트와 되감기에 안전.
        /// </summary>
        public static PortraitPose Compute(double t, int seed, PortraitReaction reaction, double reactionAge)
        {
            var p = new PortraitPose();
            if (t < 0) t = 0;

            // ---- 숨: 사인 곡선을 0~1로. 머리는 숨보다 조금 늦게 따라온다(몸이 먼저, 머리가 나중: 무게가 느껴지게). ----
            double breathLen = BreathSeconds * (0.9 + 0.2 * Unit(seed, 1));
            double phase = t / breathLen + Unit(seed, 2);
            double breath = 0.5 - 0.5 * Math.Cos(phase * 2 * Math.PI);
            double headLag = 0.5 - 0.5 * Math.Cos((phase - 0.18) * 2 * Math.PI);
            p.BreathY = (float)breath;           // 0~1칸
            p.HeadY = (float)(headLag * 0.6);    // 머리는 숨 위에 조금 더(합쳐 최대 1.6칸)

            // ---- 깜빡임: 칸마다 사이를 해시로 정해 규칙적으로 보이지 않게 ----
            p.Blink = InPulse(t, seed, 3, BlinkGapMin, BlinkGapMax, BlinkLength);
            // ---- 귀 쫑긋 ----
            if (InPulse(t, seed, 4, EarGapMin, EarGapMax, EarLength)) p.EarFrame = 1;
            // ---- 꼬리 살랑: TailGap마다 TailLength 동안 두 번 흔든다 ----
            double tailT = (t + Unit(seed, 5) * TailGap) % TailGap;
            if (tailT < TailLength)
            {
                p.TailFrame = tailT < TailLength / 2 ? 1 : 0;
                p.TailX = tailT < TailLength / 2 ? 1f : 0f;
            }

            AddReaction(ref p, reaction, reactionAge);
            return p;
        }

        private static void AddReaction(ref PortraitPose p, PortraitReaction r, double age)
        {
            double len = ReactionLength(r);
            if (r == PortraitReaction.None || age < 0 || age >= len) return;
            double u = age / len;                       // 0→1
            float arc = (float)Math.Sin(u * Math.PI);  // 0→1→0: 올라갔다 내려오는 모양
            switch (r)
            {
                case PortraitReaction.Tail:
                    // 빠르게 네 번 흔든다(프레임 번갈아 + 한 칸 옆으로).
                    int wag = (int)(u * 8) & 1;
                    p.TailFrame = wag;
                    p.TailX = wag == 1 ? 1f : -1f;
                    p.TailY = arc;
                    break;
                case PortraitReaction.Paw:
                    p.LegFrontY = 3f * arc;               // 앞발을 들었다 내린다
                    p.HeadY += arc;
                    break;
                case PortraitReaction.Ear:
                    p.EarFrame = 1;
                    p.EarY = 1f + arc;
                    break;
                case PortraitReaction.Head:
                    // 고개를 두 번 끄덕인다(앞으로 한 칸, 아래로 두 칸).
                    float nod = (float)Math.Abs(Math.Sin(u * 2 * Math.PI));
                    p.HeadX += nod;
                    p.HeadY -= 2f * nod;
                    break;
                case PortraitReaction.Foot:
                    p.LegBackY = 2f * arc;                // 뒷발 콩
                    p.AllY += u > 0.5 ? 0f : -0.5f * arc;
                    break;
                case PortraitReaction.Body:
                    p.AllY += 2f * arc;                   // 몸을 부풀려 작게 뜀
                    p.BreathY += arc;
                    break;
                case PortraitReaction.Back:
                    p.AllX -= arc;                        // 등을 쭉 펴며 뒤로
                    p.TailY += 2f * arc;
                    break;
                case PortraitReaction.Mouth:
                    p.HeadY += 2f * arc;                  // 고개를 들어 노래하듯
                    p.HeadX += arc;
                    break;
                case PortraitReaction.Happy:
                    p.AllY += 4f * arc;                   // 숨·고개를 더해도 칸 위 여유(6칸) 안
                    p.Blink = true;                       // 웃는 눈
                    p.EarFrame = 1;
                    p.TailFrame = (int)(u * 6) & 1;
                    break;
                case PortraitReaction.Flinch:
                    p.AllX += ((int)(u * 10) & 1) == 0 ? 1f : -1f; // 좌우로 떨기
                    p.AllY -= arc;
                    p.EarFrame = 1;
                    p.EarY -= 1f;
                    p.Blink = u < 0.3;
                    break;
                case PortraitReaction.Poke:
                    p.AllY += 3f * arc;
                    p.EarFrame = 1;
                    p.EarY += arc;
                    break;
            }
        }

        /// <summary>달래기 몸짓 번호(PhraseKind 0~7)를 반응으로. 범위 밖이면 None.</summary>
        public static PortraitReaction FromGesture(int kind)
        {
            if (kind < 0 || kind > 7) return PortraitReaction.None;
            return (PortraitReaction)(kind + 1);
        }

        /// <summary>종 이름에서 seed를 만든다(string.GetHashCode는 실행마다 다를 수 있어 직접 계산).</summary>
        public static int SeedOf(string id)
        {
            unchecked
            {
                int h = 17;
                if (id != null) for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
                return h;
            }
        }

        /// <summary>t가 "사이 gapMin~gapMax초마다 length초" 켜지는 박동 안인지. 칸마다 사이를 해시로 정한다.</summary>
        private static bool InPulse(double t, int seed, int salt, double gapMin, double gapMax, double length)
        {
            // 평균 사이로 칸을 나누고, 칸 안에서 켜지는 자리를 해시로 옮긴다(칸 사이가 gapMin~gapMax처럼 보인다).
            double avg = (gapMin + gapMax) / 2;
            long cell = (long)Math.Floor(t / avg);
            double start = cell * avg + Unit(seed ^ (int)cell, salt) * (avg - length) * ((gapMax - gapMin) / gapMax);
            return t >= start && t < start + length;
        }

        /// <summary>seed와 salt로 정해지는 0~1 수(같은 입력이면 같은 값).</summary>
        private static double Unit(int seed, int salt)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B1u + (uint)salt * 0x85EBCA6Bu;
                x ^= x >> 15; x *= 0x2C1B3C6Du; x ^= x >> 12; x *= 0x297A2D39u; x ^= x >> 15;
                return (x & 0xFFFFFF) / (double)0x1000000;
            }
        }
    }
}
