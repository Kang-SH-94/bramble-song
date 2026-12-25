// 역할: 목동이 악기를 드는 자세 표 — 악기마다 어디에 어떤 기울기로 들고, 두 손이 악기의 어디를 잡고, 박마다 손이 어떻게 움직이는지. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRigMotion.Pose가 악기를 들었을 때 읽는다. 악기 그림은 art-authoring/shepherd-rig/held.py가 그린다.
// 왜: 새 목동을 뼈대로 바꾼 뒤 연주 자세가 없어, 라비를 부르는 동안 가만히 서 있었다(12-26 사용자 지적).
using System;

namespace BrambleSong.Logic
{
    /// <summary>손에 든 악기 그림. 숫자는 ShepherdRigTable의 드는 악기 표와 같다.</summary>
    public enum HeldInstrument { None = 0, Flute = 1, Drum = 2, Harp = 3, Guitar = 4, Keyboard = 5, Synth = 6 }

    /// <summary>한 방향에서 악기를 드는 자리. 자리는 몸 기준점(피리는 입, 나머지는 배)에서 떨어진 칸, 손 자리는 악기 그림 속 칸이다.</summary>
    public struct HeldSpot
    {
        public float X, Y, Tilt, ScaleX, ScaleY;
        public RigPoint Hand1, Hand2;
        /// <summary>앞·뒷모습에서 팔꿈치를 드는 높이(칸).</summary>
        public float ElbowUp;
        /// <summary>앞·뒷모습에서 손끝을 아래로 꺾는 정도(0 팔뚝 방향 그대로, 1 곧장 아래). 건반은 위에서 짚는다.</summary>
        public float PalmDown;
    }

    public static class ShepherdPlayPose
    {
        /// <summary>악기 가짓수(HeldInstrument에서 None을 뺀 수).</summary>
        public const int InstrumentCount = 6;

        /// <summary>동작 이름("act.flute" 등, HabitatController.ActionOf)이 뜻하는 악기. 악기 동작이 아니면 None.</summary>
        public static HeldInstrument Of(string action)
        {
            switch (action)
            {
                case "act.flute": return HeldInstrument.Flute;
                case "act.drum": return HeldInstrument.Drum;
                case "act.harp": return HeldInstrument.Harp;
                case "act.guitar": return HeldInstrument.Guitar;
                case "act.keyboard": return HeldInstrument.Keyboard;
                case "act.synth": return HeldInstrument.Synth;
                default: return HeldInstrument.None;
            }
        }

        /// <summary>목에 거는 끈이 있는 악기인지(끈의 위 끝은 목에 붙어 있다).</summary>
        public static bool HasStrap(HeldInstrument i) { return i == HeldInstrument.Drum || i == HeldInstrument.Keyboard || i == HeldInstrument.Synth; }
        /// <summary>악기 그림에서 끈이 시작되는 세로 자리와 목에 닿는 끝.</summary>
        public const float StrapFrom = -48f, StrapNeck = -146f;

        /// <summary>옆모습에서 반대쪽 손을 악기 앞에 한 번 더 그려야 하는지(북). 건반은 판이 얇아 두 손이 판 위로 다 보인다.</summary>
        public static bool FarHandOnTop(HeldInstrument i) { return i == HeldInstrument.Drum; }

        public static bool IsKeys(HeldInstrument i) { return i == HeldInstrument.Keyboard || i == HeldInstrument.Synth; }

        public static HeldSpot Spot(HeldInstrument i, int view)
        {
            bool side = view == ShepherdRigView.Side;
            var s = side ? SideSpot(i) : FrontSpot(i);
            if (view != ShepherdRigView.Back) return s;
            // 등 뒤에서 보면 좌우가 바뀐다. 악기는 몸에 거의 가리고 벌린 팔꿈치와 몸짓으로 보인다.
            s.X = -s.X; s.Tilt = -s.Tilt; s.ScaleX = -s.ScaleX;
            var h = s.Hand1; s.Hand1 = s.Hand2; s.Hand2 = h;
            return s;
        }

        private static HeldSpot SideSpot(HeldInstrument i)
        {
            switch (i)
            {
                case HeldInstrument.Flute: return Make(0f, 0f, -30f, 1f, 1f, P(0f, 62f), P(2f, 112f), 0f);
                case HeldInstrument.Drum: return Make(46f, 56f, 0f, 0.86f, 0.9f, P(-26f, -58f), P(24f, -58f), 0f);
                case HeldInstrument.Harp: return Make(42f, -6f, 6f, 0.8f, 0.84f, P(-22f, 0f), P(22f, -18f), 0f);
                case HeldInstrument.Guitar: return Make(2f, 52f, 62f, 0.84f, 0.84f, P(0f, 22f), P(0f, -96f), 0f);
                default: return Make(58f, 54f, 0f, 0.92f, 0.92f, P(-26f, -38f), P(-12f, -46f), 0f); // 손바닥이 판 위에 얹힌다
            }
        }

        private static HeldSpot FrontSpot(HeldInstrument i)
        {
            switch (i)
            {
                case HeldInstrument.Flute: return Make(0f, 4f, 0f, 1f, 0.82f, P(-20f, 98f), P(20f, 132f), 34f);
                case HeldInstrument.Drum: return Make(0f, 66f, 0f, 0.95f, 0.95f, P(-40f, -56f), P(40f, -56f), 14f);
                case HeldInstrument.Harp: return Make(18f, 12f, 4f, 0.76f, 0.8f, P(-44f, 8f), P(58f, 0f), 10f);
                case HeldInstrument.Guitar: return Make(-32f, 62f, 58f, 0.84f, 0.84f, P(0f, 18f), P(0f, -148f), 6f);
                default:
                    // 손목은 판보다 위, 손끝만 건반에 닿는다: 손이 판을 덮으면 겹쳐 보인다(사용자 지적)
                    var keys = Make(0f, 70f, 0f, 0.84f, 0.88f, P(-62f, -56f), P(62f, -56f), 34f);
                    keys.PalmDown = 0.75f;
                    return keys;
            }
        }

        /// <summary>연주 중 손이 잡은 자리에서 움직이는 칸(악기 그림 기준). n은 0 가까운 손·화면 왼손, 1 반대 손. beat는 박(소수).</summary>
        public static RigPoint HandMove(HeldInstrument i, int n, float beat, int view)
        {
            float half = Swing(beat, n); // 두 손이 반 박씩 번갈아 0에서 떠올랐다가 제 박에 내려온다
            switch (i)
            {
                case HeldInstrument.Flute: return P(n == 0 ? -7f * half : 7f * half, -10f * half);
                case HeldInstrument.Drum: return P(0f, -64f * half);
                // 하프는 줄을 훑으며 뜯고, 뜯을 때 손이 조금 떨어진다
                case HeldInstrument.Harp: return P(26f * RigMath.Sin((beat * 0.5f + n * 0.5f) * RigMath.Tau), -30f * half);
                case HeldInstrument.Guitar:
                    return n == 0 ? P(34f * RigMath.Cos(beat * RigMath.Tau), 0f) : P(0f, 26f * Steps(beat * 0.5f));
                default:
                    // 옆에서 보면 건반을 옮겨 다니는 것은 깊이 방향이라 안 보인다: 눌렀다 떼는 것만 그린다
                    return view == ShepherdRigView.Side ? P(0f, -16f * half) : P(20f * Steps(beat * 0.5f + n * 0.5f), -18f * half);
            }
        }

        /// <summary>연주 중 악기가 기우는 각도.</summary>
        public static float Rock(HeldInstrument i, float beat)
        {
            return (i == HeldInstrument.Flute ? 7f : HasStrap(i) ? 1.5f : 3.5f) * RigMath.Sin(beat * 0.25f * RigMath.Tau);
        }

        private static float Swing(float beat, int n)
        {
            float p = beat + n * 0.5f;
            return RigMath.Sin((float)Math.PI * (p - (float)Math.Floor(p)));
        }

        /// <summary>-1과 1 사이를 옮겨 가 잠깐 머무는 움직임(짚는 자리 옮기기).</summary>
        private static float Steps(float t) { return RigMath.Clamp(1.8f * RigMath.Sin(t * RigMath.Tau), -1f, 1f); }

        private static RigPoint P(float x, float y) { return new RigPoint(x, y); }

        private static HeldSpot Make(float x, float y, float tilt, float sx, float sy, RigPoint hand1, RigPoint hand2, float elbowUp)
        {
            return new HeldSpot { X = x, Y = y, Tilt = tilt, ScaleX = sx, ScaleY = sy, Hand1 = hand1, Hand2 = hand2, ElbowUp = elbowUp };
        }
    }
}
