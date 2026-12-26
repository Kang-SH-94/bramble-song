// 역할: 새끼 라비의 몸 비율 — 다 큰 라비의 그림과 뼈대를 그대로 쓰고, 점 자리만 바꿔 큰 머리·짧은 다리·작은 꼬리로 만든다. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. LabiRigView.Skin이 뼈 자세대로 옮긴 점을 이 비율로 다시 놓는다. 종마다의 비율은 아래 표뿐이다.
// 왜: 그냥 줄이면 "멀리 있는 어른"으로 보인다. 아기 동물은 머리가 크고 다리·꼬리가 짧고 걸음이 잦아서 어리게 보인다. 새 그림은 0장.
namespace BrambleSong.Logic
{
    public sealed class LabiKidShape
    {
        /// <summary>다 큰 키의 몇 배인지.</summary>
        public float Size = 0.64f;
        /// <summary>몸에 견준 부위 크기. Legs는 몸·다리의 높이, Wide는 몸 너비.</summary>
        public float Head = 1.25f, Tail = 0.75f, Legs = 0.88f, Wide = 1f;
        /// <summary>뒷모습은 머리와 등이 한 덩어리라 머리를 덜 키운다(목이 늘어나 보인다).</summary>
        public const float BackHeadPart = 0.35f;
        /// <summary>걸음: 어른보다 잦고 통통 튄다.</summary>
        public const float RateScale = 1.25f, HeightScale = 1.25f;

        public static LabiKidShape Of(string species)
        {
            switch (species)
            {
                case "fox": return new LabiKidShape { Size = 0.62f, Head = 1.38f, Tail = 0.74f, Legs = 0.82f, Wide = 0.94f };
                case "boar": return new LabiKidShape { Size = 0.58f, Head = 1.2f, Legs = 0.85f, Wide = 0.92f };
                case "rabbit": return new LabiKidShape { Size = 0.62f, Head = 1.4f, Legs = 0.86f };
                case "squirrel": return new LabiKidShape { Size = 0.62f, Head = 1.32f, Tail = 0.8f };
                case "bird": return new LabiKidShape { Size = 0.66f, Head = 1.32f, Tail = 0.65f, Legs = 0.9f };
                case "moth": return new LabiKidShape { Size = 0.66f, Head = 1.35f, Legs = 0.95f };
                case "butterfly": return new LabiKidShape { Size = 0.66f, Head = 1.18f, Legs = 0.95f };
                default: return new LabiKidShape();
            }
        }

        public static LabiGait GaitOf(LabiGait g)
        {
            return new LabiGait
            {
                Move = g.Move, Rate = g.Rate * RateScale, Height = g.Height * HeightScale, Tilt = g.Tilt, Squash = g.Squash * 1.15f,
                Ear = g.Ear, Tail = g.Tail, Head = g.Head, Fold = g.Fold, IdleFlap = g.IdleFlap, Stride = g.Stride * 0.85f,
            };
        }

        /// <summary>
        /// 점마다 머리·꼬리에 얼마나 딸리는지(0~1). 머리와 귀에 가까우면 1, 몸·꼬리·날개에 가까우면 0이고 목 둘레 좁은 띠에서만 섞인다.
        /// 왜 뼈 무게를 쓰지 않는가: 뼈 무게는 그림 바깥으로 갈수록 몸 쪽으로 옅어져서, 그대로 키우면 귀 끝과 볼이 안으로 눌려 얼굴이 찌그러진다(다람쥐 얼굴 지적).
        /// </summary>
        public static void Fields(LabiShape s, float x, float y, out float head, out float tail)
        {
            head = tail = 0f;
            LabiRegion h = null;
            foreach (var r in s.Regions) if (r.Bone == LabiBone.Head) h = r;
            if (h == null) return;
            float mx = 0f, my = 0f;
            foreach (var p in h.Line) { mx += p.X / h.Line.Length; my += p.Y / h.Line.Length; }
            float gx = h.Pivot.X - mx, gy = h.Pivot.Y - my, reach = (float)System.Math.Sqrt(gx * gx + gy * gy);
            // 몸은 목에서 조금 내려온 자리부터 발밑까지의 굵은 선으로 본다(턱이 몸에 딸리지 않게)
            float dBody = Segment(x, y, h.Pivot.X + gx * 0.6f, h.Pivot.Y + gy * 0.6f, s.Foot.X, s.Foot.Y) - h.Radius;
            float dHead = float.MaxValue, dTail = float.MaxValue;
            foreach (var r in s.Regions)
            {
                float d = Distance(r, x, y);
                switch (r.Bone)
                {
                    case LabiBone.Head: case LabiBone.Ear1: case LabiBone.Ear2: dHead = System.Math.Min(dHead, d); break;
                    case LabiBone.Tail0: dTail = System.Math.Min(dTail, d); break;
                    case LabiBone.Wing1: case LabiBone.Wing2: case LabiBone.Low1: case LabiBone.Low2: dBody = System.Math.Min(dBody, d); break;
                }
            }
            float soft = System.Math.Max(reach, h.Radius) * 0.3f;
            head = RigMath.Smooth(-soft, soft, System.Math.Min(dBody, dTail) - dHead);
            tail = dTail == float.MaxValue ? 0f : RigMath.Smooth(-soft, soft, System.Math.Min(dBody, dHead) - dTail) * (1f - head);
        }

        private static float Distance(LabiRegion r, float x, float y)
        {
            if (r.Line.Length == 0) return float.MaxValue;
            float best = float.MaxValue;
            for (int i = 0; i < System.Math.Max(1, r.Line.Length - 1); i++)
            {
                var a = r.Line[i]; var b = r.Line[System.Math.Min(i + 1, r.Line.Length - 1)];
                best = System.Math.Min(best, Segment(x, y, a.X, a.Y, b.X, b.Y));
            }
            return best - (r.EndRadius > 0f ? (r.Radius + r.EndRadius) * 0.5f : r.Radius);
        }

        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, q = dx * dx + dy * dy;
            float t = q > 0f ? RigMath.Clamp(((x - ax) * dx + (y - ay) * dy) / q, 0f, 1f) : 0f;
            float ex = x - ax - dx * t, ey = y - ay - dy * t;
            return (float)System.Math.Sqrt(ex * ex + ey * ey);
        }
    }
}
