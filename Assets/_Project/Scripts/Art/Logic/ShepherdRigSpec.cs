// 역할: 목동(남·여) 뼈대의 관절 자리 표와 그물 만들기 — 부위 그림마다 격자 그물을 깔고, 점마다 어느 뼈를 얼마나 따라갈지 정한다. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRig(게임)와 테스트가 ShepherdRigView.Build를 한 번 부른다. 움직임은 ShepherdRigMotion이 맡는다.
// 자리는 모두 원본 그림 좌표(가로 약 500, 세로 745칸, 아래로 갈수록 큼)다. 그림을 다시 만들면(art-authoring/shepherd-rig) 여기 자리도 같이 본다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>2차원 변환: x' = A·x + C·y + E, y' = B·x + D·y + F.</summary>
    public struct RigAffine
    {
        public float A, B, C, D, E, F;
        public static readonly RigAffine Identity = new RigAffine { A = 1f, D = 1f };

        /// <summary>점 p를 중심으로 deg만큼 돌리고(화면에서 시계 방향이 +) 늘린 뒤 옮긴다.</summary>
        public static RigAffine Around(RigPoint p, float deg, float dx = 0f, float dy = 0f, float sx = 1f, float sy = 1f)
        {
            float r = deg * RigMath.Deg, c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            var m = new RigAffine { A = c * sx, B = s * sx, C = -s * sy, D = c * sy };
            m.E = p.X + dx - m.A * p.X - m.C * p.Y;
            m.F = p.Y + dy - m.B * p.X - m.D * p.Y;
            return m;
        }

        /// <summary>뼈 a→b를 새 자리 to1→to2에 맞춘다(돌리고 길이도 맞춘다).</summary>
        public static RigAffine Segment(RigPoint a, RigPoint b, RigPoint to1, RigPoint to2)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, vx = to2.X - to1.X, vy = to2.Y - to1.Y, q = ux * ux + uy * uy;
            float c = (ux * vx + uy * vy) / q, s = (ux * vy - uy * vx) / q;
            return new RigAffine { A = c, B = s, C = -s, D = c, E = to1.X - c * a.X + s * a.Y, F = to1.Y - s * a.X - c * a.Y };
        }

        /// <summary>부모 변환 뒤에 자식 변환을 잇는다(부모 × 자식).</summary>
        public static RigAffine operator *(RigAffine m, RigAffine n)
        {
            return new RigAffine
            {
                A = m.A * n.A + m.C * n.B, B = m.B * n.A + m.D * n.B,
                C = m.A * n.C + m.C * n.D, D = m.B * n.C + m.D * n.D,
                E = m.A * n.E + m.C * n.F + m.E, F = m.B * n.E + m.D * n.F + m.F,
            };
        }

        public RigPoint Apply(RigPoint p) { return new RigPoint(A * p.X + C * p.Y + E, B * p.X + D * p.Y + F); }
    }

    public struct RigPoint
    {
        public float X, Y;
        public RigPoint(float x, float y) { X = x; Y = y; }
    }

    public static class RigMath
    {
        public const float Deg = (float)(Math.PI / 180.0), Tau = (float)(Math.PI * 2.0);
        public static float Sin(float v) { return (float)Math.Sin(v); }
        public static float Cos(float v) { return (float)Math.Cos(v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
        /// <summary>a에서 0, b에서 1이 되는 부드러운 경사. a가 b보다 커도 된다.</summary>
        public static float Smooth(float a, float b, float v) { v = Clamp((v - a) / (b - a), 0f, 1f); return v * v * (3f - 2f * v); }
    }

    /// <summary>뼈 번호. 팔·다리의 1은 가까운 쪽(옆모습) 또는 화면 왼쪽(앞·뒷모습), 2는 반대쪽.</summary>
    public enum RigBone { Torso = 0, Skirt = 1, Scarf = 2, Head = 3, Braid0 = 4, Braid1 = 5, Braid2 = 6, Pack = 7, Arm1 = 8, Fore1 = 9, Arm2 = 10, Fore2 = 11, Leg1 = 12, Shin1 = 13, Leg2 = 14, Shin2 = 15, Held = 16, Strap = 17, Front1 = 18, Palm1 = 19, Front2 = 20, Palm2 = 21 }

    /// <summary>한 방향(옆·앞·뒤)의 관절 자리.</summary>
    public sealed class RigJoints
    {
        public RigPoint Foot, Torso, Head, Skirt, Scarf, Pack;
        /// <summary>땋은 머리 마디 셋. 없으면 null.</summary>
        public RigPoint[] Braid;
        /// <summary>땋은 머리가 시작되는 가로 자리: From에서 0, To에서 1.</summary>
        public float BraidFrom, BraidTo;
        public RigPoint Shoulder1, Elbow1, Shoulder2, Elbow2;
        /// <summary>손바닥, 입(피리를 무는 자리), 배(다른 악기를 드는 기준).</summary>
        public RigPoint Hand1, Hand2, Mouth, Belly;
        public RigPoint Hip1, Knee1, Ankle1, Hip2, Knee2, Ankle2;
        /// <summary>치맛자락(웃옷 자락)이 따로 흔들리는 세로 구간.</summary>
        public float SkirtFrom = 425f, SkirtTo = 560f;
        /// <summary>목도리 끝이 시작되는 가로 자리. 0이면 따로 흔들지 않는다.</summary>
        public float ScarfFrom;
        /// <summary>땅 가까이까지 내려오는 긴 옷자락의 아래 끝 점들. 굽혀 주울 때 땅 밑으로 뚫고 내려가지 않게 재는 데 쓴다. 짧은 옷은 null.</summary>
        public RigPoint[] Hem;
        /// <summary>옆모습에서 주울 때 허리를 굽히는 각도. 긴 옷은 많이 굽히면 앞자락이 접혀 찢어져 보여서 덜 굽힌다.</summary>
        public float Bow = 50f;
    }

    /// <summary>방향 하나의 그물: 점 자리·그림 자리·세모·뼈 무게. 한 번 만들고 움직일 때는 Skin만 부른다.</summary>
    public sealed class ShepherdRigView
    {
        public const int Side = 0, Front = 1, Back = 2, Count = 3, BoneCount = 22;
        /// <summary>원본 그림 키(칸)와, 그 키가 두 배 그림판에서 차지하는 칸(지금 목동 그림과 같다).</summary>
        public const float SourceHeight = 745f, GameHeight = 92f;
        private const float Step = 30f;

        public RigJoints Joints;
        public int VertexCount;
        /// <summary>그림 자리(0~1, 아래가 0). LeftUv는 왼쪽을 볼 때 쓰는, 빛이 반대인 그림.</summary>
        public float[] U, V, LeftU, LeftV;
        public int[] Triangles;
        /// <summary>눈꺼풀 점의 처음과 개수(눈을 뜨고 있으면 한 점으로 접는다). 없으면 0개.</summary>
        public int LidStart, LidCount;
        private float[] px, py, weight;
        private int[] first, bone;

        public static ShepherdRigView[] Build(bool female, OutfitSet set = OutfitSet.None)
        {
            var parts = PartsOf(female, set);
            int height = HeightOf(female, set);
            var views = new ShepherdRigView[Count];
            for (int v = 0; v < Count; v++)
            {
                var own = new List<ShepherdRigTable.Part>();
                foreach (var p in parts) if (p.View == v) own.Add(p);
                views[v] = BuildView(JointsOf(female, v, set), v, own, height);
            }
            return views;
        }

        /// <summary>
        /// 악기를 든 그물 셋(옆·앞·뒤). held가 None이면 악기 없이 팔뚝만 몸 앞에 둔 그물이다(앞·뒷모습으로 물건을 주울 때). 몸 부위는 같고 악기가 끼어들며, 앞모습에서는 팔뚝을 몸 앞에 한 번 더 그린다(팔은 원래 몸 뒤에 있다).
        /// </summary>
        public static ShepherdRigView[] BuildHeld(bool female, HeldInstrument held, OutfitSet set = OutfitSet.None)
        {
            var parts = PartsOf(female, set);
            int height = HeightOf(female, set);
            ShepherdRigTable.Part thing = default(ShepherdRigTable.Part), fore1 = thing, fore2 = thing, sideThing = thing;
            foreach (var p in HeldOf(female, set))
            {
                if (p.Name == "held" && p.View == (int)held) thing = p;
                if (p.Name == "heldside" && p.View == (int)held) sideThing = p;
                if (p.Name == "fore1") fore1 = p;
                if (p.Name == "fore2") fore2 = p;
            }
            var frontThing = thing;
            var views = new ShepherdRigView[Count];
            for (int v = 0; v < Count; v++)
            {
                thing = v == Side && sideThing.Name != null ? sideThing : frontThing; // 건반은 옆에서 본 그림이 따로 있다
                var j = JointsOf(female, v, set);
                var own = new List<ShepherdRigTable.Part>();
                bool any = thing.Name != null;
                float keep = v == Back && !any ? PickElbowKeep : ElbowKeep;
                if (v == Back && any) own.Add(thing); // 등 뒤에서 보면 악기가 가장 멀다
                foreach (var p in parts)
                {
                    if (p.View != v) continue;
                    // 앞·뒷모습: 원본 팔은 팔꿈치까지만 쓰고, 그 아래는 악기를 잡는 팔뚝 그림으로 바꾼다
                    if (p.Name == "al") { AddArm(own, v, Above(p, j.Elbow1.Y + keep), fore1); continue; }
                    if (p.Name == "ar") { AddArm(own, v, Above(p, j.Elbow2.Y + keep), fore2); continue; }
                    // 피리는 입에 물어 얼굴 앞, 나머지는 턱 아래라 얼굴 뒤
                    if (any && v != Back && p.Name == (held == HeldInstrument.Flute ? "arm" : "head")) { own.Add(thing); AddFarHand(held, v, j, parts, own); }
                    own.Add(p);
                }
                if (v == Front)
                {
                    if (held == HeldInstrument.Flute) own.Add(thing);
                    own.Add(fore2); own.Add(fore1);
                }
                views[v] = BuildView(j, v, own, height);
            }
            return views;
        }
        /// <summary>의상·남녀마다 그림판 하나: 부위 표, 드는 악기 표, 그림판 높이.</summary>
        public static ShepherdRigTable.Part[] PartsOf(bool female, OutfitSet set)
        {
            if (set == OutfitSet.StarStage) return female ? ShepherdRigTable.StarFemale : ShepherdRigTable.StarMale;
            if (set == OutfitSet.VelvetNight) return female ? ShepherdRigTable.VelvetFemale : ShepherdRigTable.VelvetMale;
            return female ? ShepherdRigTable.Female : ShepherdRigTable.Male;
        }

        public static ShepherdRigTable.Part[] HeldOf(bool female, OutfitSet set)
        {
            if (set == OutfitSet.StarStage) return female ? ShepherdRigTable.StarFemaleHeld : ShepherdRigTable.StarMaleHeld;
            if (set == OutfitSet.VelvetNight) return female ? ShepherdRigTable.VelvetFemaleHeld : ShepherdRigTable.VelvetMaleHeld;
            return female ? ShepherdRigTable.FemaleHeld : ShepherdRigTable.MaleHeld;
        }

        public static int HeightOf(bool female, OutfitSet set)
        {
            if (set == OutfitSet.StarStage) return female ? ShepherdRigTable.StarFemaleHeight : ShepherdRigTable.StarMaleHeight;
            if (set == OutfitSet.VelvetNight) return female ? ShepherdRigTable.VelvetFemaleHeight : ShepherdRigTable.VelvetMaleHeight;
            return female ? ShepherdRigTable.FemaleHeight : ShepherdRigTable.MaleHeight;
        }

        /// <summary>팔꿈치 아래로 남겨 두는 원본 팔(칸). 팔뚝 그림의 둥근 팔꿈치가 잘린 자리를 덮는다.</summary>
        private const float ElbowKeep = 4f;
        /// <summary>주울 때 뒷모습은 팔뚝이 안쪽으로 많이 꺾여 4칸만 남기면 팔꿈치에 틈이 보인다. 팔뚝을 위에 그리니 더 남겨도 가려진다.</summary>
        private const float PickElbowKeep = 18f;

        // 뒷모습에서는 앞으로 접은 팔이 몸에 가린다. 팔을 몸 위에 그리는 의상(벨벳 밤무대 여자)도 이때는 몸 아래로 넣는다: 안 그러면 손이 등에 붙어 보인다
        private static void AddArm(List<ShepherdRigTable.Part> own, int view, ShepherdRigTable.Part upper, ShepherdRigTable.Part fore)
        {
            if (view != Back) { own.Add(upper); return; }
            int at = own.FindIndex(p => p.Name == "body");
            if (at < 0) at = own.Count;
            own.Insert(at, fore);
            own.Insert(at, upper);
        }

        // 옆모습에서 위에서 치는 악기(북·건반)는 반대쪽 손이 악기 위로 올라온다
        private static void AddFarHand(HeldInstrument held, int view, RigJoints j, ShepherdRigTable.Part[] parts, List<ShepherdRigTable.Part> to)
        {
            if (view != Side || !ShepherdPlayPose.FarHandOnTop(held)) return;
            // 그늘진 뒤쪽 팔 대신 앞쪽 팔 그림의 손을 쓴다: 악기 위 손은 빛을 받는 자리다
            ShepherdRigTable.Part far = default(ShepherdRigTable.Part), near = far;
            foreach (var p in parts) { if (p.View == Side && p.Name == "armf") far = p; if (p.View == Side && p.Name == "arm") near = p; }
            to.Add(Below(new ShepherdRigTable.Part(Side, "armf", far.X, far.Y, far.W, far.H, near.U, near.V, near.LeftU, near.LeftV), RigMath.Lerp(j.Elbow2.Y, j.Hand2.Y, 0.62f)));
        }

        /// <summary>부위 그림에서 이 높이 아래만(팔뚝·손).</summary>
        private static ShepherdRigTable.Part Below(ShepherdRigTable.Part p, float y)
        {
            int cut = (int)((y - p.Y) * ShepherdRigTable.Scale), skip = (int)(cut / ShepherdRigTable.Scale);
            return new ShepherdRigTable.Part(p.View, p.Name, p.X, p.Y + skip, p.W, p.H - skip, p.U, p.V + cut, p.LeftU, p.LeftV + cut);
        }

        /// <summary>부위 그림에서 이 높이 위만(위팔).</summary>
        private static ShepherdRigTable.Part Above(ShepherdRigTable.Part p, float y)
        {
            int h = (int)((y - p.Y) * ShepherdRigTable.Scale);
            return new ShepherdRigTable.Part(p.View, p.Name, p.X, p.Y, p.W, (int)(h / ShepherdRigTable.Scale), p.U, p.V, p.LeftU, p.LeftV);
        }

        private static ShepherdRigView BuildView(RigJoints j, int view, List<ShepherdRigTable.Part> parts, int height)
        {
            var x = new List<float>(); var y = new List<float>(); var w = new List<float>();
            var u = new List<float>(); var v = new List<float>(); var lu = new List<float>(); var lv = new List<float>();
            var start = new List<int>(); var bones = new List<int>(); var tris = new List<int>();
            var r = new ShepherdRigView { Joints = j };
            var mix = new float[BoneCount];
            foreach (var p in parts)
            {
                int nx = Math.Max(2, (int)Math.Ceiling(p.W / Step)), ny = Math.Max(2, (int)Math.Ceiling(p.H / Step)), at = x.Count;
                if (p.Name == "lid") { r.LidStart = at; r.LidCount = (nx + 1) * (ny + 1); }
                for (int iy = 0; iy <= ny; iy++)
                    for (int ix = 0; ix <= nx; ix++)
                    {
                        float fx = ix / (float)nx, fy = iy / (float)ny, sx = p.X + p.W * fx, sy = p.Y + p.H * fy;
                        x.Add(sx); y.Add(sy);
                        float tw = p.W * ShepherdRigTable.Scale * fx, th = p.H * ShepherdRigTable.Scale * fy;
                        u.Add((p.U + tw) / ShepherdRigTable.Width); v.Add(1f - (p.V + th) / height);
                        lu.Add((p.LeftU + tw) / ShepherdRigTable.Width); lv.Add(1f - (p.LeftV + th) / height);
                        Array.Clear(mix, 0, BoneCount);
                        Weigh(p.Name, j, view, sx, sy, mix);
                        start.Add(bones.Count);
                        float sum = 0f;
                        for (int b = 0; b < BoneCount; b++) if (mix[b] > 0.003f) sum += mix[b];
                        for (int b = 0; b < BoneCount; b++) if (mix[b] > 0.003f) { bones.Add(b); w.Add(mix[b] / sum); }
                    }
                for (int iy = 0; iy < ny; iy++)
                    for (int ix = 0; ix < nx; ix++)
                    {
                        int a = at + iy * (nx + 1) + ix, c = a + nx + 1;
                        tris.Add(a); tris.Add(a + 1); tris.Add(c); tris.Add(a + 1); tris.Add(c + 1); tris.Add(c);
                    }
            }
            start.Add(bones.Count);
            r.VertexCount = x.Count;
            r.px = x.ToArray(); r.py = y.ToArray(); r.weight = w.ToArray(); r.first = start.ToArray(); r.bone = bones.ToArray();
            r.U = u.ToArray(); r.V = v.ToArray(); r.LeftU = lu.ToArray(); r.LeftV = lv.ToArray(); r.Triangles = tris.ToArray();
            return r;
        }

        private static void Weigh(string part, RigJoints j, int view, float x, float y, float[] m)
        {
            switch (part)
            {
                case "body": case "tail": // tail: 다리 뒤에 보이는 옷자락 안감. 옷과 똑같이 휘어야 틈이 안 생긴다
                    float skirt = RigMath.Smooth(j.SkirtFrom, j.SkirtTo, y);
                    float scarf = j.ScarfFrom > 0f ? RigMath.Smooth(j.ScarfFrom, j.ScarfFrom + 26f, x) * RigMath.Smooth(338f, 352f, y) * RigMath.Smooth(402f, 392f, y) : 0f;
                    m[(int)RigBone.Torso] = (1f - skirt) * (1f - scarf); m[(int)RigBone.Skirt] = skirt; m[(int)RigBone.Scarf] = scarf * (1f - skirt);
                    return;
                case "head":
                    float on = j.Braid != null ? RigMath.Smooth(j.BraidFrom, j.BraidTo, x) : 0f;
                    float a = RigMath.Smooth(300f, 345f, y) * on, b = RigMath.Smooth(365f, 410f, y) * on, c = RigMath.Smooth(455f, 490f, y) * on;
                    m[(int)RigBone.Head] = 1f - a; m[(int)RigBone.Braid0] = a - b; m[(int)RigBone.Braid1] = b - c; m[(int)RigBone.Braid2] = c;
                    return;
                case "cape": m[(int)RigBone.Torso] = 1f; return; // 팔 위를 덮는 어깨 망토
                case "lid": m[(int)RigBone.Head] = 1f; return;
                case "pack": m[(int)RigBone.Pack] = 1f; return;
                case "arm": case "al": Joint(m, RigBone.Arm1, RigMath.Smooth(j.Elbow1.Y - 30f, j.Elbow1.Y + 30f, y)); return;
                case "armf": case "ar": Joint(m, RigBone.Arm2, RigMath.Smooth(j.Elbow2.Y - 30f, j.Elbow2.Y + 30f, y)); return;
                case "lnl": Joint(m, RigBone.Leg1, RigMath.Smooth(j.Knee1.Y - 16f, j.Knee1.Y + 16f, y)); return;
                case "lfl": Joint(m, RigBone.Leg2, RigMath.Smooth(j.Knee2.Y - 16f, j.Knee2.Y + 16f, y)); return;
                case "ll": m[(int)RigBone.Leg1] = 1f; return;
                case "lr": m[(int)RigBone.Leg2] = 1f; return;
                // 팔뚝은 길이만 바뀌고, 손은 모양 그대로 따라간다(손가락이 늘어나지 않게)
                case "fore1": Joint(m, RigBone.Front1, RigMath.Smooth(50f, 80f, y)); return;
                case "fore2": Joint(m, RigBone.Front2, RigMath.Smooth(50f, 80f, y)); return;
                case "held": case "heldside":
                    // 목에 거는 끈의 위 끝은 목을 따라가고, 악기 쪽 끝은 악기를 따라간다. 끈이 없는 악기는 Strap 뼈를 Held와 같게 둔다.
                    float strap = RigMath.Clamp((ShepherdPlayPose.StrapFrom - y) / (ShepherdPlayPose.StrapFrom - ShepherdPlayPose.StrapNeck), 0f, 1f);
                    m[(int)RigBone.Held] = 1f - strap; m[(int)RigBone.Strap] = strap; return;
            }
            throw new ArgumentException("모르는 부위: " + part);
        }

        private static void Joint(float[] m, RigBone upper, float lower) { m[(int)upper] = 1f - lower; m[(int)upper + 1] = lower; }

        /// <summary>
        /// 뼈 자세대로 점을 옮겨 xs·ys에 적는다. 발밑 가운데가 (0, 0), 위가 +, scale은 원본 1칸의 크기. eyesShut이 아니면 눈꺼풀은 한 점으로 접는다.
        /// 매 프레임 부르므로 새 메모리를 만들지 않는다(작업 규칙 1번).
        /// </summary>
        public void Skin(RigAffine[] bones, float scale, bool eyesShut, float[] xs, float[] ys)
        {
            int k = 0;
            for (int i = 0; i < VertexCount; i++)
            {
                float x = px[i], y = py[i], ox = 0f, oy = 0f;
                for (int end = first[i + 1]; k < end; k++)
                {
                    var m = bones[bone[k]];
                    float w = weight[k];
                    ox += (m.A * x + m.C * y + m.E) * w;
                    oy += (m.B * x + m.D * y + m.F) * w;
                }
                xs[i] = (ox - Joints.Foot.X) * scale;
                ys[i] = (Joints.Foot.Y - oy) * scale;
            }
            if (eyesShut) return;
            for (int i = LidStart + 1; i < LidStart + LidCount; i++) { xs[i] = xs[LidStart]; ys[i] = ys[LidStart]; }
        }

        private static RigPoint P(float x, float y) { return new RigPoint(x, y); }

        public static RigJoints JointsOf(bool female, int view, OutfitSet set = OutfitSet.None)
        {
            if (set == OutfitSet.StarStage) return ShepherdRigStarSpec.JointsOf(female, view);
            if (set == OutfitSet.VelvetNight) return ShepherdRigVelvetSpec.JointsOf(female, view);
            if (female)
                switch (view)
                {
                    case Side:
                        return new RigJoints
                        {
                            Foot = P(240, 742), Torso = P(240, 548), Head = P(240, 325), Skirt = P(250, 430), Scarf = P(298, 345), ScarfFrom = 296f, Pack = P(240, 400),
                            Braid = new[] { P(140, 310), P(150, 388), P(132, 476) }, BraidFrom = 205f, BraidTo = 190f,
                            Mouth = P(347, 292), Belly = P(312, 440), Hand1 = P(213, 502), Hand2 = P(227, 502),
                            Shoulder1 = P(232, 366), Elbow1 = P(226, 440), Shoulder2 = P(246, 366), Elbow2 = P(240, 440),
                            Hip1 = P(242, 556), Knee1 = P(240, 636), Ankle1 = P(238, 706), Hip2 = P(242, 556), Knee2 = P(240, 636), Ankle2 = P(238, 706),
                        };
                    case Front:
                        return new RigJoints
                        {
                            Foot = P(257, 742), Torso = P(257, 548), Head = P(257, 322), Skirt = P(257, 430), Scarf = P(257, 350), Pack = P(257, 400),
                            Braid = new[] { P(350, 305), P(372, 395), P(388, 470) }, BraidFrom = 292f, BraidTo = 306f,
                            Mouth = P(257, 294), Belly = P(257, 440), Hand1 = P(131, 500), Hand2 = P(383, 500),
                            Shoulder1 = P(178, 352), Elbow1 = P(150, 440), Shoulder2 = P(336, 352), Elbow2 = P(364, 440),
                            Hip1 = P(212, 548), Ankle1 = P(212, 735), Hip2 = P(302, 548), Ankle2 = P(302, 735),
                        };
                    default:
                        return new RigJoints
                        {
                            Foot = P(255, 742), Torso = P(255, 548), Head = P(255, 322), Skirt = P(255, 430), Scarf = P(255, 350), Pack = P(255, 400),
                            Braid = new[] { P(150, 315), P(148, 392), P(124, 470) }, BraidFrom = 200f, BraidTo = 186f,
                            Mouth = P(255, 294), Belly = P(255, 440), Hand1 = P(132, 500), Hand2 = P(378, 500),
                            Shoulder1 = P(186, 352), Elbow1 = P(160, 440), Shoulder2 = P(324, 352), Elbow2 = P(350, 440),
                            Hip1 = P(225, 560), Ankle1 = P(228, 735), Hip2 = P(282, 560), Ankle2 = P(282, 735),
                        };
                }
            switch (view)
            {
                case Side:
                    return new RigJoints
                    {
                        Foot = P(315, 742), Torso = P(325, 560), Head = P(318, 325), Skirt = P(325, 465), SkirtFrom = 470f, SkirtTo = 572f, Scarf = P(362, 352), ScarfFrom = 356f, Pack = P(262, 365),
                        Mouth = P(420, 288), Belly = P(385, 440), Hand1 = P(332, 535), Hand2 = P(346, 535),
                        Shoulder1 = P(322, 378), Elbow1 = P(325, 470), Shoulder2 = P(336, 378), Elbow2 = P(339, 470),
                        Hip1 = P(316, 562), Knee1 = P(315, 645), Ankle1 = P(313, 712), Hip2 = P(316, 562), Knee2 = P(315, 645), Ankle2 = P(313, 712),
                    };
                case Front:
                    return new RigJoints
                    {
                        Foot = P(248, 742), Torso = P(248, 560), Head = P(250, 320), Skirt = P(250, 465), SkirtFrom = 470f, SkirtTo = 572f, Scarf = P(250, 350), Pack = P(345, 345),
                        Mouth = P(250, 292), Belly = P(250, 440), Hand1 = P(145, 535), Hand2 = P(355, 535),
                        Shoulder1 = P(162, 352), Elbow1 = P(140, 455), Shoulder2 = P(338, 352), Elbow2 = P(360, 455),
                        Hip1 = P(210, 555), Ankle1 = P(205, 735), Hip2 = P(290, 555), Ankle2 = P(298, 735),
                    };
                default:
                    return new RigJoints
                    {
                        Foot = P(243, 742), Torso = P(243, 560), Head = P(250, 322), Skirt = P(250, 465), SkirtFrom = 470f, SkirtTo = 572f, Scarf = P(250, 350), Pack = P(225, 335),
                        Mouth = P(250, 292), Belly = P(250, 440), Hand1 = P(128, 535), Hand2 = P(362, 535),
                        Shoulder1 = P(160, 352), Elbow1 = P(136, 455), Shoulder2 = P(340, 352), Elbow2 = P(364, 455),
                        Hip1 = P(205, 560), Ankle1 = P(200, 735), Hip2 = P(285, 560), Ankle2 = P(287, 735),
                    };
            }
        }
    }
}
