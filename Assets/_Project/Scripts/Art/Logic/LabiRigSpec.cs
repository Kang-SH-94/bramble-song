// 역할: 라비 뼈대의 모양 표와 그물 — 그림 한 장(방향마다)을 자르지 않고, 머리·귀·꼬리·날개·발 둘레만 부드럽게 휘게 점마다 뼈 무게를 정한다. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. LabiRig(게임)와 테스트가 LabiRigView를 만들어 쓴다. 움직임 식은 LabiRigMotion, 종마다의 자리 표는 LabiRigTable.
// 왜 자르지 않는가: 초반 라비는 몸이 둥글고 팔다리가 짧아 그림 한 장을 휘기만 해도 자연스럽다. 자르지 않으면 잘린 자리·빈 곳이 드러날 일이 없고,
//   새 종은 관절 자리 몇 줄만 적으면 된다(100종까지 늘릴 계획). 다만 보폭이 큰 종(여우·멧돼지)의 옆모습 다리만은 따로 오려(LabiLeg) 몸 앞뒤에 겹친다: 이웃한 두 다리를 한 장으로 휘면 사이가 당겨져 다리가 두꺼워졌다(12-25 지적).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum LabiBone { Root = 0, Body = 1, Head = 2, Ear1 = 3, Ear2 = 4, Tail0 = 5, Tail1 = 6, Tail2 = 7, Wing1 = 8, Wing2 = 9, Low1 = 10, Low2 = 11, Foot1 = 12, Foot2 = 13, LegA = 14, LegB = 15, LegC = 16, LegD = 17, ShinA = 18, PawA = 22 }

    /// <summary>부위 하나: 뼈가 도는 자리(Pivot)와, 그 뼈를 따라가는 곳(점들을 이은 굵은 선). Radius 안은 모두, Feather만큼 더 가며 옅어진다.</summary>
    public sealed class LabiRegion
    {
        public LabiBone Bone;
        public RigPoint Pivot;
        public RigPoint[] Line;
        public float Radius, Feather;
        /// <summary>선 끝에서의 굵기(다람쥐 꼬리처럼 끝이 부푼 것). 0이면 처음부터 끝까지 Radius.</summary>
        public float EndRadius;
        /// <summary>true면 Line의 마디마다 뼈가 하나씩(Bone, Bone+1, …) 이어진다(꼬리).</summary>
        public bool Chain;
        /// <summary>반쪽 자르기: (x, y, 방향 x, 방향 y)가 이어진 표. 그 자리에서 그 방향으로 PlaneFeather만큼 들어가야 온전히 따라간다. 날개·긴 귀처럼 끝까지 다 따라가야 하는 곳에 쓴다.</summary>
        public float[] Planes = new float[0];
        public float PlaneFeather = 1f;

        /// <summary>반쪽 자르기를 더한다. 선(Line)이 없으면 자르기만으로 정한다.</summary>
        public LabiRegion Within(float feather, params float[] planes) { PlaneFeather = feather; Planes = planes; return this; }

        public static LabiRegion At(LabiBone bone, float px, float py, float radius, float feather, params float[] line)
        {
            var r = new LabiRegion { Bone = bone, Pivot = new RigPoint(px, py), Radius = radius, Feather = feather, Line = new RigPoint[line.Length / 2] };
            for (int i = 0; i < r.Line.Length; i++) r.Line[i] = new RigPoint(line[i * 2], line[i * 2 + 1]);
            return r;
        }

        /// <summary>꼬리: 마디 자리 4개(뿌리 → 끝), 뼈 3개.</summary>
        public static LabiRegion Tail(float radius, float endRadius, float feather, params float[] line)
        {
            var r = At(LabiBone.Tail0, line[0], line[1], radius, feather, line);
            r.Chain = true;
            r.EndRadius = endRadius;
            return r;
        }
    }

    /// <summary>
    /// 따로 오린 다리 하나: 골반·무릎·발목에서만 돌아 굵기가 변하지 않는다. 좌표는 원본 그림의 칸.
    /// 정강이 뼈 = Bone + 4(ShinA…), 발 뼈 = Bone + 8(PawA…).
    /// </summary>
    public sealed class LabiLeg
    {
        public LabiBone Bone;
        /// <summary>보는 쪽 다리면 몸 위에, 아니면 몸 뒤에 그린다.</summary>
        public bool Near;
        public RigPoint Hip, Knee, Ankle;
        public float X, Y, W, H;
        public int AtlasX, AtlasY, LeftX, LeftY, AtlasW, AtlasH;
    }

    /// <summary>한 방향의 그림 자리와 부위들. 좌표는 그 방향 원본 그림의 칸(아래로 갈수록 큼).</summary>
    public sealed class LabiShape
    {
        /// <summary>그림이 놓인 자리(왼쪽 위, 크기).</summary>
        public float X, Y, W, H;
        /// <summary>땅에 닿는 가운데 자리.</summary>
        public RigPoint Foot;
        /// <summary>발밑에서 머리 끝까지 칸 수. 방향마다 원본 크기가 달라도 이 키로 맞춰 그린다.</summary>
        public float Tall;
        public LabiRegion[] Regions;
        /// <summary>따로 오린 다리(보폭이 큰 종의 옆모습만).</summary>
        public LabiLeg[] Legs = new LabiLeg[0];
        /// <summary>그림판(labi_rig) 속 자리, 위에서부터: 오른쪽 보기 빛, 왼쪽 보기 빛(뒤집어 그려도 햇빛이 왼쪽 위에서 오게).</summary>
        public int AtlasX, AtlasY, LeftX, LeftY, AtlasW, AtlasH;
    }

    public sealed class LabiRigView
    {
        public const int BoneCount = 26, Columns = 16, Rows = 16, LegColumns = 2, LegRows = 10;
        public readonly LabiShape Shape;
        public readonly int VertexCount;
        /// <summary>그림판 속 자리(0~1, 아래가 0). Left는 왼쪽 보기 빛.</summary>
        public readonly float[] U, V, LeftU, LeftV;
        public readonly int[] Triangles;
        private readonly float[] px, py, weight;
        private readonly int[] first, bone;
        /// <summary>새끼 비율에서 점마다 머리·꼬리에 딸리는 정도. 새끼를 처음 그릴 때 한 번만 만든다.</summary>
        private float[] kidHead, kidTail;

        public LabiRigView(LabiShape shape)
        {
            Shape = shape;
            int body = (Columns + 1) * (Rows + 1), leg = (LegColumns + 1) * (LegRows + 1);
            VertexCount = body + leg * shape.Legs.Length;
            U = new float[VertexCount]; V = new float[VertexCount]; LeftU = new float[VertexCount]; LeftV = new float[VertexCount]; px = new float[VertexCount]; py = new float[VertexCount];
            first = new int[VertexCount + 1];
            Triangles = new int[(Columns * Rows + LegColumns * LegRows * shape.Legs.Length) * 6];
            var w = new List<float>(); var b = new List<int>();
            var mix = new float[BoneCount];
            int k = 0, t = 0;
            // 그리는 순서 = 삼각형 순서: 뒤쪽 다리 → 몸 → 앞쪽 다리
            foreach (var l in shape.Legs) if (!l.Near) AddLeg(l, ref k, ref t, w, b);
            Grid(Columns, Rows, k, ref t);
            for (int iy = 0; iy <= Rows; iy++)
                for (int ix = 0; ix <= Columns; ix++, k++)
                {
                    float fx = ix / (float)Columns, fy = iy / (float)Rows;
                    px[k] = shape.X + shape.W * fx; py[k] = shape.Y + shape.H * fy;
                    Paint(k, fx, fy, shape.AtlasX, shape.AtlasY, shape.LeftX, shape.LeftY, shape.AtlasW, shape.AtlasH);
                    Weigh(shape, px[k], py[k], mix);
                    first[k] = w.Count;
                    for (int i = 0; i < BoneCount; i++) if (mix[i] > 0.002f) { b.Add(i); w.Add(mix[i]); }
                }
            foreach (var l in shape.Legs) if (l.Near) AddLeg(l, ref k, ref t, w, b);
            first[VertexCount] = w.Count;
            weight = w.ToArray(); bone = b.ToArray();
            // 아주 작은 무게는 버렸으니 합을 다시 1로 맞춘다. 안 맞추면 그 점만 조금 밀린다
            for (int i = 0; i < VertexCount; i++)
            {
                float sum = 0f;
                for (int j = first[i]; j < first[i + 1]; j++) sum += weight[j];
                for (int j = first[i]; j < first[i + 1]; j++) weight[j] /= sum;
            }
        }

        private void Paint(int k, float fx, float fy, int x, int y, int leftX, int leftY, int w, int h)
        {
            U[k] = (x + w * fx) / LabiRigTable.AtlasWidth; V[k] = 1f - (y + h * fy) / LabiRigTable.AtlasHeight;
            LeftU[k] = (leftX + w * fx) / LabiRigTable.AtlasWidth; LeftV[k] = 1f - (leftY + h * fy) / LabiRigTable.AtlasHeight;
        }

        private void Grid(int columns, int rows, int start, ref int t)
        {
            for (int iy = 0; iy < rows; iy++)
                for (int ix = 0; ix < columns; ix++)
                {
                    int a = start + iy * (columns + 1) + ix, c = a + columns + 1;
                    Triangles[t++] = a; Triangles[t++] = a + 1; Triangles[t++] = c;
                    Triangles[t++] = a + 1; Triangles[t++] = c + 1; Triangles[t++] = c;
                }
        }

        private void AddLeg(LabiLeg l, ref int k, ref int t, List<float> w, List<int> b)
        {
            Grid(LegColumns, LegRows, k, ref t);
            float soft = (l.Ankle.Y - l.Hip.Y) * 0.12f; // 관절 둘레를 둥글게 잇는 폭
            for (int iy = 0; iy <= LegRows; iy++)
                for (int ix = 0; ix <= LegColumns; ix++, k++)
                {
                    float fx = ix / (float)LegColumns, fy = iy / (float)LegRows;
                    px[k] = l.X + l.W * fx; py[k] = l.Y + l.H * fy;
                    Paint(k, fx, fy, l.AtlasX, l.AtlasY, l.LeftX, l.LeftY, l.AtlasW, l.AtlasH);
                    float shin = RigMath.Smooth(l.Knee.Y - soft, l.Knee.Y + soft, py[k]), paw = RigMath.Smooth(l.Ankle.Y - soft, l.Ankle.Y + soft * 0.3f, py[k]);
                    first[k] = w.Count;
                    Add(w, b, (int)l.Bone, 1f - shin); Add(w, b, (int)l.Bone + 4, shin * (1f - paw)); Add(w, b, (int)l.Bone + 8, shin * paw);
                }
        }

        private static void Add(List<float> w, List<int> b, int bone, float weight) { if (weight > 0.002f) { b.Add(bone); w.Add(weight); } }

        /// <summary>뒤에 적은 부위가 앞의 것을 덮는다(머리 위에 귀). 남는 무게는 몸이 가진다. 합은 늘 1.</summary>
        private static void Weigh(LabiShape s, float x, float y, float[] mix)
        {
            Array.Clear(mix, 0, mix.Length);
            mix[(int)LabiBone.Body] = 1f;
            foreach (var r in s.Regions)
            {
                float best = float.MaxValue, along = 0f;
                int last = Math.Max(1, r.Line.Length - 1);
                for (int i = 0; i < last && r.Line.Length > 0; i++)
                {
                    var a = r.Line[i]; var b = r.Line[Math.Min(i + 1, r.Line.Length - 1)];
                    float dx = b.X - a.X, dy = b.Y - a.Y, q = dx * dx + dy * dy;
                    float t = q > 0f ? RigMath.Clamp(((x - a.X) * dx + (y - a.Y) * dy) / q, 0f, 1f) : 0f;
                    float ex = x - a.X - dx * t, ey = y - a.Y - dy * t, d = (float)Math.Sqrt(ex * ex + ey * ey);
                    if (d < best) { best = d; along = i + t; }
                }
                float radius = r.EndRadius > 0f ? RigMath.Lerp(r.Radius, r.EndRadius, along / last) : r.Radius;
                float on = RigMath.Smooth(radius + r.Feather, radius, best);
                if (r.Line.Length == 0) on = 1f;
                for (int i = 0; i < r.Planes.Length; i += 4)
                    on *= RigMath.Smooth(0f, r.PlaneFeather, (x - r.Planes[i]) * r.Planes[i + 2] + (y - r.Planes[i + 1]) * r.Planes[i + 3]);
                if (r.Chain) on *= RigMath.Smooth(0f, 0.5f, along); // 뿌리는 몸에 붙어 있다
                if (on <= 0f) continue;
                for (int i = 0; i < BoneCount; i++) mix[i] *= 1f - on;
                if (!r.Chain) { mix[(int)r.Bone] += on; continue; }
                float second = RigMath.Smooth(0.7f, 1.3f, along), third = RigMath.Smooth(1.7f, 2.3f, along);
                mix[(int)r.Bone] += on * (1f - second);
                mix[(int)r.Bone + 1] += on * (second - third);
                mix[(int)r.Bone + 2] += on * third;
            }
        }

        /// <summary>뼈 자세대로 점을 옮긴다. 발밑 가운데가 (0, 0), 위가 +. height는 그릴 키. 새 메모리를 만들지 않는다.</summary>
        public void Skin(RigAffine[] bones, float height, float[] xs, float[] ys)
        {
            float scale = height / Shape.Tall;
            for (int i = 0, k = 0; i < VertexCount; i++)
            {
                float x = px[i], y = py[i], ox = 0f, oy = 0f;
                for (int end = first[i + 1]; k < end; k++)
                {
                    var m = bones[bone[k]]; float w = weight[k];
                    ox += (m.A * x + m.C * y + m.E) * w;
                    oy += (m.B * x + m.D * y + m.F) * w;
                }
                xs[i] = (ox - Shape.Foot.X) * scale;
                ys[i] = (Shape.Foot.Y - oy) * scale;
            }
        }

        /// <summary>
        /// 새끼 비율로 놓는다: 자세대로 옮긴 점을, 몸은 발밑 기준으로 낮추고 머리는 목을 기준으로 가로세로 똑같이 키운다(얼굴이 찌그러지지 않게).
        /// view는 ShepherdRigView의 방향. 처음 한 번만 표를 만들고 그 뒤로는 새 메모리를 만들지 않는다.
        /// </summary>
        public void SkinKid(RigAffine[] bones, float height, LabiKidShape kid, int view, float[] xs, float[] ys)
        {
            if (kidHead == null)
            {
                var h = new float[VertexCount]; var t = new float[VertexCount];
                // 따로 오린 다리는 몸에 딸린다(두 값 모두 0)
                int start = 0, body = (Columns + 1) * (Rows + 1);
                foreach (var l in Shape.Legs) if (!l.Near) start += (LegColumns + 1) * (LegRows + 1);
                for (int i = start; i < start + body; i++) LabiKidShape.Fields(Shape, px[i], py[i], out h[i], out t[i]);
                kidHead = h; kidTail = t;
            }
            Skin(bones, height, xs, ys);
            float scale = height / Shape.Tall, big = view == ShepherdRigView.Back ? 1f + (kid.Head - 1f) * LabiKidShape.BackHeadPart : kid.Head;
            float nx = 0f, ny = 0f, rx = 0f, ry = 0f;
            foreach (var r in Shape.Regions)
            {
                if (r.Bone == LabiBone.Head) { var n = bones[(int)LabiBone.Head].Apply(r.Pivot); nx = (n.X - Shape.Foot.X) * scale; ny = (Shape.Foot.Y - n.Y) * scale; }
                else if (r.Bone == LabiBone.Tail0) { var n = bones[(int)LabiBone.Body].Apply(r.Line[0]); rx = (n.X - Shape.Foot.X) * scale; ry = (Shape.Foot.Y - n.Y) * scale; }
            }
            for (int i = 0; i < VertexCount; i++)
            {
                float x = xs[i], y = ys[i], h = kidHead[i], t = kidTail[i], b = 1f - h - t;
                xs[i] = x * kid.Wide * b + (nx * kid.Wide + (x - nx) * big) * h + (rx * kid.Wide + (x - rx) * kid.Tail) * t;
                ys[i] = y * kid.Legs * b + (ny * kid.Legs + (y - ny) * big) * h + (ry * kid.Legs + (y - ry) * kid.Tail) * t;
            }
        }
    }
}
