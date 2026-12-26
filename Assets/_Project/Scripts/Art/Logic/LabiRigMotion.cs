// 역할: 라비 뼈대의 움직임 — 깡충 뛰기(쥐·다람쥐·토끼·작은 새), 뒤뚱 걷기(고슴도치·올빼미), 네 발 걷기(여우·멧돼지), 날갯짓(나비·나방). 귀·꼬리·머리는 용수철로 한 박자 늦게 따라온다.
//   엔진 없는 규칙 코드.
// 붙이는 곳: 없음. LabiRig가 프레임마다 Step → Pose를 부른다. 종마다 다른 점은 LabiGait 숫자뿐이라, 새 종은 숫자만 고르면 된다.
// 성능: 새 메모리를 만들지 않는다. 뼈 26개 계산이 전부다.
using System;

namespace BrambleSong.Logic
{
    public enum LabiMove { Hop = 0, Waddle = 1, Fly = 2, Trot = 3 }

    /// <summary>한 종의 움직임 성격. 길이는 모두 "키의 몇 배"라 그림 크기가 바뀌어도 그대로 쓴다.</summary>
    public sealed class LabiGait
    {
        public LabiMove Move;
        /// <summary>1초에 몇 번(뛰기: 한 번 뛰기, 뒤뚱·네 발: 두 걸음, 날기: 날갯짓).</summary>
        public float Rate = 2.4f;
        /// <summary>뜨는 높이.</summary>
        public float Height = 0.2f;
        /// <summary>뛸 때 앞뒤로 기우는 각도, 뒤뚱거리며 좌우로 기우는 각도.</summary>
        public float Tilt = 9f;
        /// <summary>눌리고 늘어나는 정도.</summary>
        public float Squash = 0.12f;
        /// <summary>귀(더듬이)와 꼬리가 늦게 따라오는 정도(각도).</summary>
        public float Ear = 12f, Tail = 14f;
        /// <summary>머리가 몸과 반대로 버티는 정도(각도).</summary>
        public float Head = 5f;
        /// <summary>날갯짓: 가장 접었을 때 날개 폭(1 = 활짝), 가만히 떠 있을 때의 날갯짓 빠르기 비율.</summary>
        public float Fold = 0.35f, IdleFlap = 0.55f;
        /// <summary>한 번 뛸 때 앞으로 가는 거리. 땅을 딛는 동안 발이 미끄러지지 않게 몸을 그만큼 되돌린다.</summary>
        public float Stride = 0f;
    }

    public sealed class LabiRigMotion
    {
        /// <summary>덮치기에서 몸을 뒤로 당기는 예고의 몫. 나머지는 앞으로 내지르고 돌아온다.</summary>
        public const float WindupPart = 0.42f;
        /// <summary>뛰기 한 번에서 땅에 닿아 있는 몫.</summary>
        public const float GroundPart = 0.36f;
        public const float TurnSeconds = 0.07f;
        /// <summary>걷는 빠르기 1 = 그 종의 편한 걸음. 빨리 따라갈 때는 이만큼까지 잦게 디딘다.</summary>
        public const float MaxWalk = 2.2f;
        /// <summary>빨라진 몫의 절반은 잦은 걸음, 절반은 넓은 걸음이 맡는다(한쪽만 늘리면 종종거리거나 미끄러진다).</summary>
        private static float Faster(float walk) { return walk > 1f ? 1f + (walk - 1f) * 0.5f : 1f; }
        /// <summary>
        /// 편한 걸음보다 빨리 따라갈 때의 차분함(0 보통, 1 다 가라앉음). 목동은 작은 라비의 편한 걸음보다 서너 배 빨라서,
        /// 그 빠르기만큼 자주·크게 뛰면 1초에 예닐곱 번 들썩여 흐려 보였다(12-26 지적). 빨리 갈 때는 낮고 길게 뛴다.
        /// </summary>
        private float Calm { get { return RigMath.Clamp((speed - 1f) / 0.6f, 0f, 1f); } }
        /// <summary>빨리 갈 때 1초에 뛰는(뒤뚱거리는) 횟수의 끝. 눈이 한 번 한 번을 따라갈 수 있는 만큼.</summary>
        public const float RunRate = 2.8f;
        private const float MaxStep = 0.1f;

        public int View { get; private set; }
        public bool FlipX { get; private set; }
        /// <summary>땅에서 뜬 높이(키의 몇 배). 그림자는 땅에 두려고 자세에 넣지 않는다.</summary>
        public float Lift { get; private set; }
        public bool Stepped { get; private set; }

        private readonly LabiGait gait;
        private float jump; // Lift 가운데 기뻐서 솟은 몫: 발도 같이 뜬다
        private float phase, flap, speed, go, time, turnLeft, cheer = -1f, lunge = -1f, look, lookTo, lookIn = 1f, flick, flickIn = 2f;
        private int wantView, seed;
        private bool wantFlip;
        private RigSpring ear = new RigSpring(210f, 9f), tail = new RigSpring(90f, 7f), tip = new RigSpring(60f, 5.5f), head = new RigSpring(150f, 14f);
        private RigSpring squash = new RigSpring(320f, 15f), turn = new RigSpring(300f, 20f, 1f), lean = new RigSpring(120f, 13f);

        public LabiRigMotion(LabiGait gait, int seed = 0)
        {
            this.gait = gait;
            this.seed = seed * 101;
            // 무리가 한 몸처럼 똑같이 움직이지 않게 시작을 어긋나게 한다.
            phase = 0f; flap = Next(); time = Next() * 7f; lookIn = 0.5f + Next() * 2f; flickIn = 1f + Next() * 3f;
        }

        /// <summary>이 종이 빠르기 1로 걸을 때 나아가는 거리(1초에 타일). tall은 세계 속 키(타일).</summary>
        public static float NaturalSpeed(LabiGait gait, float tall)
        {
            if (gait.Move == LabiMove.Fly) return 2.4f;
            if (gait.Move == LabiMove.Waddle) return 1.3f;
            return Math.Max(0.5f, gait.Rate * gait.Stride * tall);
        }

        private float Next() { return (float)FootGrassRules.Hash(++seed, 3, 11); }

        /// <summary>기뻐서 제자리에서 두 번 뛴다(친해졌을 때, 동료가 신날 때).</summary>
        public void Cheer() { cheer = 0f; }

        /// <summary>박자에 맞춰 몸을 한 번 까딱한다(목장 합주).</summary>
        public void Beat() { squash.V -= gait.Squash * 9f; }

        /// <summary>덮친다: windup초 동안 몸을 뒤로 당겨 예고하고, 바로 이어 앞으로 내지른다(피해가 들어가는 순간과 맞는다).</summary>
        public void Lunge(float windup) { lunge = 0f; lungeRate = WindupPart / Math.Max(0.1f, windup); }
        private float lungeRate = 2f;

        public void Step(float dt, float walk, int view, bool flipX)
        {
            Stepped = false;
            if (dt <= 0f) return;
            dt = Math.Min(dt, MaxStep);
            walk = RigMath.Clamp(walk, 0f, MaxWalk);
            if (lunge >= 0f && (lunge += dt * lungeRate) >= 1f) lunge = -1f;
            Face(view, flipX);
            time += dt;
            speed = RigMath.Lerp(speed, walk, Math.Min(1f, dt * 12f));
            if (walk <= 0f && speed < 0.02f) speed = 0f;
            float before = Lift;
            bool fly = gait.Move == LabiMove.Fly;
            float rate = gait.Rate * RigMath.Lerp(0.72f, 1f, Math.Min(1f, speed)) * Faster(speed), calm = Calm;
            // 네 발은 발이 미끄러지지 않게 잦은 걸음을 그대로 두고 몸만 덜 흔든다
            if (gait.Move == LabiMove.Hop || gait.Move == LabiMove.Waddle) rate = RigMath.Lerp(rate, Math.Min(RunRate, gait.Rate * 1.25f), calm);
            if (fly)
            {
                // 날개는 쉬지 않는다: 떠 있으려면 가만히 있을 때도 천천히 젓는다
                flap += dt * gait.Rate * (cheer >= 0f ? 1.5f : RigMath.Lerp(gait.IdleFlap, 1f, Math.Min(1f, speed)));
                flap -= (float)Math.Floor(flap);
                go += (Math.Min(1f, speed) - go) * Math.Min(1f, dt * 6f);
                // 날개를 내려칠 때 몸이 솟고, 큰 물결로 천천히 오르내린다
                Lift = gait.Height * (1f + 0.22f * RigMath.Sin(time * 2.1f)) + 0.03f * RigMath.Sin(flap * RigMath.Tau + 0.6f);
            }
            else
            {
                bool wantsCheer = cheer >= 0f && gait.Move == LabiMove.Hop;
                if (walk > 0f || wantsCheer || (phase > 0f && phase < 1f && (gait.Move == LabiMove.Hop || go > 0.05f)))
                {
                    // 공중에서 멈추지 않는다: 멈추라고 해도 시작한 뛰기(걸음)는 끝까지 하고 선다
                    float was = phase;
                    phase += dt * rate;
                    if (gait.Move == LabiMove.Hop) Stepped = phase >= 1f;
                    else Stepped = (int)(phase * 2f) != (int)(was * 2f);
                    if (phase >= 1f)
                    {
                        if (gait.Move == LabiMove.Hop) squash.V -= gait.Squash * 5f * (1f - 0.65f * calm); // 내려앉는 순간 눌렸다 되돌아온다
                        if (wantsCheer && ++cheer >= 2f) cheer = -1f;
                        phase = walk > 0f || (wantsCheer && cheer >= 0f) ? phase - 1f : 0f;
                    }
                }
                go += ((walk > 0f || phase > 0f ? 1f : 0f) - go) * Math.Min(1f, dt * 14f);
                float q = RigMath.Clamp((phase - GroundPart) / (1f - GroundPart), 0f, 1f);
                if (gait.Move == LabiMove.Hop) Lift = 4f * q * (1f - q) * gait.Height * (wantsCheer ? 1.35f : RigMath.Lerp(0.7f, 1f, Math.Min(1f, speed)) * (1f - 0.4f * calm));
                else Lift = Math.Abs(RigMath.Sin(phase * RigMath.Tau)) * go * (gait.Move == LabiMove.Trot ? 0.02f : gait.Height);
            }
            jump = 0f;
            if (cheer >= 0f && gait.Move != LabiMove.Hop)
            {
                // 뛰어다니지 않는 종은 기쁠 때만 온몸으로 두 번 솟는다(나는 종은 날갯짓도 빨라진다)
                jump = 0.16f * RigMath.Sin((float)Math.PI * (cheer - (float)Math.Floor(cheer)));
                Lift += jump;
                if ((cheer += dt * 2.4f) >= 2f) cheer = -1f;
            }
            float rise = RigMath.Clamp((Lift - before) / dt, -1.6f, 1.6f);

            squash.Step(0f, dt);
            lean.Step(speed * (fly ? 9f : 3f), dt);
            // 귀·꼬리: 몸이 솟으면 뒤로 눕고 떨어지면 들린다
            ear.Step(-rise * gait.Ear - speed * gait.Ear * 0.4f + flick, dt);
            tail.Step(rise * gait.Tail * 0.8f - speed * gait.Tail * 0.3f + RigMath.Sin(time * 1.9f) * gait.Tail * 0.28f, dt);
            tip.Step(tail.X * 1.1f + RigMath.Sin(time * 1.9f - 1f) * gait.Tail * 0.3f, dt);
            head.Step(rise * gait.Head + look * (1f - go), dt);
            turn.Step(1f, dt);

            // 가만히 있을 때: 가끔 고개를 갸웃하고 귀를 턴다
            lookIn -= dt;
            if (lookIn <= 0f) { lookTo = lookTo != 0f ? 0f : (Next() < 0.5f ? -1f : 1f) * (4f + 4f * Next()); lookIn = 0.9f + 2.2f * Next(); }
            look += (lookTo - look) * Math.Min(1f, dt * 7f);
            flickIn -= dt;
            flick = flickIn < 0.16f && flickIn > 0f ? gait.Ear * 1.6f : 0f;
            if (flickIn <= 0f) flickIn = 1.5f + 3.5f * Next();

            if (turnLeft > 0f) turnLeft -= dt;
            View = turnLeft > 0f ? ShepherdRigView.Front : wantView;
            if (turnLeft <= 0f) FlipX = wantFlip;
        }

        private void Face(int view, bool flipX)
        {
            if (view == wantView && flipX == wantFlip) return;
            if (view == ShepherdRigView.Side && wantView == ShepherdRigView.Side) turnLeft = TurnSeconds;
            wantView = view; wantFlip = flipX;
            turn.X = 0.86f; turn.V = 0f;
            tail.V += (flipX ? 14f : -14f) * gait.Tail;
        }

        /// <summary>지금 자세의 뼈 변환을 bones(LabiBone 순서)에 적는다.</summary>
        public void Pose(LabiShape s, RigAffine[] bones)
        {
            bool side = View == ShepherdRigView.Side;
            float tall = s.Tall, a = phase * RigMath.Tau, still = 1f - go, soft = 1f - 0.55f * Calm;
            float stretch = squash.X + RigMath.Sin(time * 2.7f) * 0.012f * (gait.Move == LabiMove.Fly ? 0.5f : still);
            float roll = 0f, dx = 0f;
            switch (gait.Move)
            {
                case LabiMove.Hop:
                    if (phase > 0f && phase < GroundPart)
                        stretch -= gait.Squash * 0.7f * soft * RigMath.Sin((float)Math.PI * phase / GroundPart); // 뛰기 전에 웅크린다
                    else if (phase >= GroundPart)
                    {
                        float q = (phase - GroundPart) / (1f - GroundPart), c = RigMath.Cos((float)Math.PI * q);
                        stretch += gait.Squash * 0.7f * soft * c * c;
                        if (side) roll = -gait.Tilt * soft * c; // 솟을 때 코가 들리고 내려올 때 숙인다
                    }
                    if (side && gait.Stride > 0f && cheer < 0f)
                    {
                        float half = gait.Stride * GroundPart * 0.5f * Math.Min(1f, speed), g = phase / GroundPart;
                        dx = g < 1f ? half * (1f - 2f * g) : half * (2f * RigMath.Smooth(0f, 1f, (phase - GroundPart) / (1f - GroundPart)) - 1f);
                        dx *= go * (1f - Calm); // 발을 땅에 붙이려 몸을 되돌리는 몫: 빨리 갈 때는 앞뒤로 덜컥거려 보여 뺀다
                    }
                    break;
                case LabiMove.Waddle:
                    float sway = RigMath.Sin(a);
                    roll = sway * gait.Tilt * soft * go * (side ? 0.55f : 1f);
                    stretch += (Math.Abs(sway) - 0.5f) * gait.Squash * 0.6f * soft * go;
                    dx = side ? 0f : sway * 0.02f * go;
                    break;
                case LabiMove.Trot:
                    // 두 발짝마다 몸이 한 번씩 뜨고, 앞뒤로 살짝 끄덕인다
                    roll = side ? RigMath.Sin(a * 2f + 0.6f) * gait.Tilt * 0.35f * soft * go : RigMath.Sin(a) * gait.Tilt * 0.5f * soft * go;
                    stretch += RigMath.Sin(a * 2f - 0.5f) * gait.Squash * 0.3f * soft * go;
                    break;
                default:
                    if (side) roll = lean.X;
                    else roll = RigMath.Sin(time * 1.6f) * 3f;
                    dx = RigMath.Sin(time * 1.3f) * 0.02f;
                    break;
            }
            if (lunge >= 0f)
            {
                float back = RigMath.Smooth(0f, 0.35f, lunge) * (1f - RigMath.Smooth(0.4f, 0.55f, lunge)), hit = RigMath.Smooth(0.42f, 0.58f, lunge) * (1f - RigMath.Smooth(0.65f, 1f, lunge));
                stretch += hit * 0.05f - back * 0.09f;
                if (side) { roll += hit * 13f - back * 8f; dx += hit * 0.16f - back * 0.07f; }
            }
            if (side && gait.Move != LabiMove.Fly) roll += lean.X * 0.6f;

            var root = RigAffine.Around(s.Foot, roll, dx * tall, 0f, (1f - stretch * 0.8f) * turn.X, 1f + stretch);
            bones[(int)LabiBone.Root] = root;
            bones[(int)LabiBone.Body] = root;
            for (int i = (int)LabiBone.Head; i < bones.Length; i++) bones[i] = root;
            // 머리 뼈를 먼저: 귀·더듬이는 머리를 따라간다(표에서 머리가 귀보다 앞에 있다)
            var headBone = root;
            foreach (var r in s.Regions)
            {
                int at = (int)r.Bone;
                switch (r.Bone)
                {
                    case LabiBone.Head:
                        headBone = root * RigAffine.Around(r.Pivot, head.X - roll * 0.45f, 0f, -head.X * (side ? 0f : 0.001f) * tall);
                        bones[at] = headBone;
                        break;
                    case LabiBone.Ear1: bones[at] = headBone * RigAffine.Around(r.Pivot, side ? ear.X : ear.X * 0.45f); break;
                    case LabiBone.Ear2: bones[at] = headBone * RigAffine.Around(r.Pivot, side ? ear.X * 0.75f : -ear.X * 0.45f); break;
                    case LabiBone.Tail0:
                        // 꼬리는 마디마다 조금씩 더 늦게, 더 크게 휜다. 앞·뒷모습에서는 좌우로 흔든다.
                        bones[at] = root * RigAffine.Around(r.Line[0], tail.X * 0.5f);
                        bones[at + 1] = bones[at] * RigAffine.Around(r.Line[1], (tail.X + tip.X) * 0.35f);
                        bones[at + 2] = bones[at + 1] * RigAffine.Around(r.Line[2], tip.X * 0.7f);
                        break;
                    case LabiBone.Wing1: bones[at] = root * Wing(r.Pivot, side, 1f, 0f); break;
                    case LabiBone.Wing2: bones[at] = root * Wing(r.Pivot, side, -1f, 0f); break;
                    case LabiBone.Low1: bones[at] = root * Wing(r.Pivot, side, 1f, 0.09f); break;
                    case LabiBone.Low2: bones[at] = root * Wing(r.Pivot, side, -1f, 0.09f); break;
                    case LabiBone.LegA: bones[at] = Leg(s, root, r, LegOffset(r.Bone)); break;
                    case LabiBone.LegB: bones[at] = Leg(s, root, r, LegOffset(r.Bone)); break;
                    case LabiBone.LegC: bones[at] = Leg(s, root, r, LegOffset(r.Bone)); break;
                    case LabiBone.LegD: bones[at] = Leg(s, root, r, LegOffset(r.Bone)); break;
                    case LabiBone.Foot1: bones[at] = Foot(s, root, r.Pivot, RigMath.Sin(a)); break;
                    case LabiBone.Foot2: bones[at] = Foot(s, root, r.Pivot, -RigMath.Sin(a)); break;
                }
            }
            foreach (var l in s.Legs) Limb(s, root, l, bones);
        }

        /// <summary>날개: 나는 종은 몸 쪽으로 접었다 편다(아래 날개는 조금 늦게). 새는 뛸 때만 살짝 들썩인다.</summary>
        private RigAffine Wing(RigPoint pivot, bool side, float dir, float late)
        {
            if (gait.Move != LabiMove.Fly)
                return RigAffine.Around(pivot, dir * (RigMath.Clamp(-ear.X * 0.5f, -3f, 9f) + Math.Max(0f, Lift) * (cheer >= 0f ? 45f : 22f)));
            float w = 0.5f - 0.5f * RigMath.Cos((flap - late) * RigMath.Tau); // 0 활짝, 1 접음
            float open = RigMath.Lerp(1f, gait.Fold, w), swing = (0.5f - w) * 16f * dir;
            return RigAffine.Around(pivot, swing, 0f, 0f, open, 1f + 0.06f * w);
        }

        /// <summary>발 하나의 지금 자리(원본 칸): x는 앞으로 나간 거리, up은 든 높이. 딛는 발은 땅에 붙어 뒤로 밀리고, 나가는 발은 들려 앞으로 간다.</summary>
        private void Tread(LabiShape s, float offset, out float x, out float up)
        {
            float p = phase + offset, reach = gait.Stride * 0.25f * s.Tall * go * Math.Min(1f, speed) * Faster(speed);
            p -= (float)Math.Floor(p);
            if (p < 0.55f) { x = reach * (1f - 2f * p / 0.55f); up = 0f; }
            else { float q = (p - 0.55f) / 0.45f; x = reach * (2f * q * q * (3f - 2f * q) - 1f); up = RigMath.Sin((float)Math.PI * q) * gait.Height * s.Tall * go; }
        }

        /// <summary>대각선 다리끼리 같이 나간다. 뒷다리는 아주 조금 먼저 디뎌 로봇처럼 딱 맞지 않게 한다.</summary>
        private static float LegOffset(LabiBone leg) { return leg == LabiBone.LegA ? 0f : leg == LabiBone.LegB ? 0.5f : leg == LabiBone.LegC ? 0.56f : 0.06f; }

        /// <summary>
        /// 옆모습의 오린 다리: 발 자리를 먼저 정하고 무릎을 계산한다. 뼈는 돌기만 해서 다리 굵기가 늘 같다.
        /// 다리가 모자라면 길이로만 조금(최대 9%) 늘린다.
        /// </summary>
        private void Limb(LabiShape s, RigAffine root, LabiLeg l, RigAffine[] bones)
        {
            float x, up;
            Tread(s, LegOffset(l.Bone), out x, out up);
            RigPoint hip = root.Apply(l.Hip);
            float tx = s.Foot.X + (l.Ankle.X + x - s.Foot.X) * turn.X, ty = l.Ankle.Y - up + (Lift - jump) * s.Tall;
            float thigh = Length(l.Hip, l.Knee), shin = Length(l.Knee, l.Ankle), dx = tx - hip.X, dy = ty - hip.Y, far = (float)Math.Sqrt(dx * dx + dy * dy);
            float longer = RigMath.Clamp(far / (thigh + shin), 1f, 1.09f);
            thigh *= longer; shin *= longer;
            float d = RigMath.Clamp(far, Math.Abs(thigh - shin) + 0.5f, thigh + shin - 0.01f), nx = dx / far, ny = dy / far;
            float along = (d * d + thigh * thigh - shin * shin) / (2f * d), off = (float)Math.Sqrt(Math.Max(0f, thigh * thigh - along * along));
            // 그림에서 무릎이 나온 쪽(뒷다리는 뒤, 앞다리는 앞)으로 굽힌다
            float bend = (l.Ankle.X - l.Hip.X) * (l.Knee.Y - l.Hip.Y) - (l.Ankle.Y - l.Hip.Y) * (l.Knee.X - l.Hip.X) > 0f ? 1f : -1f;
            var knee = new RigPoint(hip.X + nx * along - ny * off * bend, hip.Y + ny * along + nx * off * bend);
            var ankle = new RigPoint(hip.X + nx * d, hip.Y + ny * d);
            int at = (int)l.Bone;
            bones[at] = Along(l.Hip, l.Knee, hip, knee);
            bones[at + 4] = Along(l.Knee, l.Ankle, knee, ankle);
            // 딛는 발은 땅과 나란하고, 든 발은 발끝이 처진다
            float lifted = up / Math.Max(1f, gait.Height * s.Tall);
            var paw = RigAffine.Around(l.Ankle, lifted * 24f);
            paw.E += ankle.X - l.Ankle.X; paw.F += ankle.Y - l.Ankle.Y;
            bones[at + 8] = paw;
        }

        private static float Length(RigPoint a, RigPoint b) { float x = b.X - a.X, y = b.Y - a.Y; return (float)Math.Sqrt(x * x + y * y); }

        /// <summary>뼈 a→b를 to a→b로 옮긴다: 돌리고, 길이가 다르면 뼈 방향으로만 늘린다(굵기는 그대로).</summary>
        public static RigAffine Along(RigPoint a, RigPoint b, RigPoint toA, RigPoint toB)
        {
            float l0 = Length(a, b), l1 = Length(toA, toB), k = l1 / l0;
            float ux = (b.X - a.X) / l0, uy = (b.Y - a.Y) / l0, vx = (toB.X - toA.X) / l1, vy = (toB.Y - toA.Y) / l1;
            var m = new RigAffine { A = vx * k * ux + vy * uy, C = vx * k * uy - vy * ux, B = vy * k * ux - vx * uy, D = vy * k * uy + vx * ux };
            m.E = toA.X - m.A * a.X - m.C * a.Y; m.F = toA.Y - m.B * a.X - m.D * a.Y;
            return m;
        }

        /// <summary>
        /// 앞·뒷모습의 다리: 발을 들고 내리는 만큼 다리 길이만 줄였다 편다(몸 그림 한 장을 휘므로 굵기는 그대로다).
        /// </summary>
        private RigAffine Leg(LabiShape s, RigAffine root, LabiRegion r, float offset)
        {
            var foot = r.Line[r.Line.Length - 1];
            var hip = root.Apply(r.Pivot);
            float x, up;
            Tread(s, offset, out x, out up);
            // 앞·뒷모습에서는 앞뒤로 내딛는 것이 위아래로 보인다
            float tx = foot.X, ty = foot.Y - up + x * 0.12f * (View == ShepherdRigView.Front ? 1f : -1f) + (Lift - jump) * s.Tall;
            tx = s.Foot.X + (tx - s.Foot.X) * turn.X;
            float len = foot.Y - r.Pivot.Y, stretch = (ty - hip.Y) / len, shear = (tx - hip.X - (foot.X - r.Pivot.X)) / len;
            return new RigAffine { A = 1f, C = shear, D = stretch, E = hip.X - r.Pivot.X - shear * r.Pivot.Y, F = hip.Y - stretch * r.Pivot.Y };
        }

        /// <summary>발: 뒤뚱 걷기에서 한 발씩 든다. 땅에 닿은 발은 몸이 기울어도 땅에 남는다.</summary>
        private RigAffine Foot(LabiShape s, RigAffine root, RigPoint pivot, float up)
        {
            if (gait.Move != LabiMove.Waddle) return root;
            float raise = Math.Max(0f, up) * go;
            return RigAffine.Around(pivot, View == ShepherdRigView.Side ? -raise * 10f : 0f, 0f, (Lift - jump - raise * 0.075f) * s.Tall, turn.X, 1f);
        }
    }
}
