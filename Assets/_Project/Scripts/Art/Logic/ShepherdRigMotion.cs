// 역할: 목동 뼈대의 움직임 — 걸음(발이 땅을 딛고 무릎은 따라옴), 팔 흔들기(다리와 반대), 숨쉬기·눈 깜빡임, 머리카락·배낭·옷자락이 한 박자 늦게 따라오는 용수철.
//   엔진 없는 규칙 코드.
// 붙이는 곳: 없음. ShepherdRig가 프레임마다 Step → Pose를 부른다. 관절 자리는 ShepherdRigSpec, 사용자가 확정한 시안은 "움직임 비교" 화면(12-25).
// 성능: 새 메모리를 만들지 않는다. 뼈 16개 계산이 전부다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>목표를 따라가다 조금 지나쳐 되돌아오는 용수철.</summary>
    public struct RigSpring
    {
        public float Stiff, Damp, X, V;
        public RigSpring(float stiff, float damp, float x = 0f) { Stiff = stiff; Damp = damp; X = x; V = 0f; }

        public void Step(float target, float dt)
        {
            // 한 번에 크게 넘기면 튕겨 나가므로 0.008초씩 나눠 계산한다(느린 PC에서도 같은 움직임).
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.008f));
            float h = dt / n;
            for (int i = 0; i < n; i++) { V += ((target - X) * Stiff - V * Damp) * h; X += V * h; }
        }
    }

    public sealed class ShepherdRigMotion
    {
        /// <summary>보통 걷기에서 걸음 한 바퀴(두 발) 횟수(초당)와 아주 천천히 걸을 때 횟수.</summary>
        public const float FastCycles = 2.5f, SlowCycles = 1.3f;
        /// <summary>옆 ↔ 반대 옆으로 돌 때 앞모습을 잠깐 거치는 초.</summary>
        public const float TurnSeconds = 0.075f;
        /// <summary>응원하며 뛰어오르는 동작: 웅크림, 뜬 시간, 높이(원본 칸), 착지까지 전체.</summary>
        public const float CheerCrouch = 0.13f, CheerAir = 0.34f, CheerHeight = 80f, CheerSeconds = 0.62f;
        private const float MaxStep = 0.1f, BlinkSeconds = 0.13f;

        /// <summary>지금 그릴 방향(ShepherdRigView.Side·Front·Back)과 왼쪽 보기.</summary>
        public int View { get; private set; }
        public bool FlipX { get; private set; }
        public bool EyesShut { get { return blink < 0f; } }
        /// <summary>땅에서 뜬 높이(원본 칸). 그림자를 땅에 두려고 자세에 넣지 않고 따로 알린다.</summary>
        public float Lift { get; private set; }
        /// <summary>방금 Step에서 발이 땅에 닿았는지(발소리).</summary>
        public bool Stepped { get; private set; }
        /// <summary>
        /// 옛 걷기 그림 네 장 가운데 지금 걸음과 가장 비슷한 장(0·2 모은 발, 1·3 벌린 발). 발밑 그림자가 이 장의 그림자를 쓴다.
        /// </summary>
        public int WalkFrame { get { return (int)(phase * 4f + 1.5f) & 3; } }

        private float phase, speed, go, time, turnLeft, blink = 2f, cheerAt = -1f, lastTarget;
        private int wantView, blinkCount;
        private bool wantFlip;
        private RigSpring lean = new RigSpring(140f, 13f), bounce = new RigSpring(260f, 14f), hair = new RigSpring(70f, 6.5f);
        private RigSpring cloth = new RigSpring(230f, 12f), head = new RigSpring(120f, 14f), turn = new RigSpring(300f, 20f, 1f);

        public void Cheer() { cheerAt = 0f; }

        /// <summary>
        /// 줍기: 굽혀서 손이 닿는 데까지와 일어서기까지의 초. 물건은 누른 순간 바로 들어오고 걸으면 바로 일어서므로, 플레이어를 기다리게 하지 않는다.
        /// </summary>
        public const float PickDown = 0.2f, PickSeconds = 0.5f;
        private const float PickRate = 19f, PickCancelRate = 30f;
        private float pickAt = -1f, pick, pickLow = 1f; // 줍기 시작 뒤 지난 초, 굽힌 정도(0~1), 손이 가는 높이(1 땅바닥, 0 덤불)

        /// <summary>몸을 굽혀 줍는다. low면 땅바닥, 아니면 덤불 높이. 굽힌 채 또 부르면 그 자리에서 다시 굽힌다(튀지 않게).</summary>
        public void Pick(bool low) { pickAt = 0f; pickLow = low ? 1f : 0f; }

        /// <summary>굽힌 정도(0 서 있음, 1 손이 닿음).</summary>
        public float Picking { get { return pick; } }
        /// <summary>팔뚝을 몸 앞에 그린 그물이 필요한지(앞·뒷모습 줍기. 원래 팔은 몸 뒤에 있어 앞으로 뻗은 손이 가린다).</summary>
        public bool ReachesInFront { get { return pick > 0.1f && Held == HeldInstrument.None && View != ShepherdRigView.Side; } }

        /// <summary>지금 손에 든 악기. None이면 맨손.</summary>
        public HeldInstrument Held { get; private set; }
        private float take, play, beatNow; // 꺼내 든 정도(0~1), 연주하는 정도(0~1), 지금 박
        private const float TakeRate = 9f, PlayRate = 7f;

        /// <summary>
        /// 악기를 든다. sounding이면 beat(노래의 박, 소수)에 맞춰 연주하고, 아니면 들고 쉰다. 매 프레임 Step보다 먼저 부른다.
        /// 박은 소리 쪽 시계에서 받는다: 따로 세면 노래와 몸이 어긋난다.
        /// </summary>
        public void Hold(HeldInstrument held, bool sounding, float beat)
        {
            if (Held != held) { Held = held; take = 0f; play = 0f; }
            wantPlay = held != HeldInstrument.None && sounding;
            if (wantPlay) beatNow = beat;
        }
        private bool wantPlay;

        /// <summary>한 프레임 나아간다. walk는 걷는 빠르기(0 서 있음, 1 보통 걷기, 살금살금은 약 0.45).</summary>
        public void Step(float dt, float walk, int view, bool flipX)
        {
            if (dt <= 0f) { Stepped = false; return; }
            dt = Math.Min(dt, MaxStep);
            walk = RigMath.Clamp(walk, 0f, 1.2f);
            Face(view, flipX);
            time += dt;
            float before = speed;
            speed = RigMath.Lerp(speed, walk, Math.Min(1f, dt * 16f));
            if (walk <= 0f && speed < 0.02f) speed = 0f;
            float accel = (speed - before) / dt;

            Stepped = false;
            if (speed > 0.02f && walk > 0f)
            {
                int half = (int)(phase * 2f);
                phase += dt * RigMath.Lerp(SlowCycles, FastCycles, speed);
                Stepped = (int)(phase * 2f) != half; // 반 바퀴마다 한 발이 앞에서 땅을 딛는다
                if (phase >= 1f) phase -= 1f;
            }
            else
            {
                // 멈추면 가까운 반 바퀴로 모아, 다음에 걸을 때 어색한 자리에서 시작하지 않게 한다
                float near = (float)Math.Round(phase * 2f) / 2f;
                phase += (near - phase) * Math.Min(1f, dt * 12f);
                if (phase >= 1f) phase -= 1f;
            }
            go += (RigMath.Smooth(0f, 0.18f, speed) - go) * Math.Min(1f, dt * 14f);

            lean.Step(speed * 3.5f + RigMath.Clamp(accel * 0.7f, -9f, 9f), dt);
            if (lastTarget > 0.3f && walk < 0.05f) bounce.V -= 2.2f; // 멈추는 순간 몸이 살짝 눌린다
            lastTarget = walk;
            bounce.Step(0f, dt);
            float beat = RigMath.Sin(phase * RigMath.Tau * 2f) * go;
            hair.Step(-speed * 7f + beat * 3f, dt);
            cloth.Step(-speed * 9f - beat * 6f - bounce.X * 30f, dt);
            head.Step(-lean.X * 0.5f + beat * 1.4f, dt);
            turn.Step(1f, dt);

            take += (1f - take) * Math.Min(1f, dt * TakeRate);
            play += ((wantPlay ? 1f : 0f) - play) * Math.Min(1f, dt * PlayRate);

            if (pickAt >= 0f) { pickAt += dt; if (pickAt >= PickDown || walk > 0.05f) pickAt = -1f; } // 걸으면 바로 일어선다
            pick += ((pickAt >= 0f ? 1f : 0f) - pick) * Math.Min(1f, dt * (walk > 0.05f ? PickCancelRate : PickRate * (pickAt >= 0f ? 1f : 0.75f)));
            if (pickAt < 0f && pick < 0.004f) pick = 0f;

            blink -= dt;
            if (blink < -BlinkSeconds) blink = 1.6f + 3f * (float)FootGrassRules.Hash(++blinkCount, 0, 7);
            if (cheerAt >= 0f) { cheerAt += dt; if (cheerAt >= CheerSeconds) cheerAt = -1f; }
            float air = cheerAt < 0f ? 0f : RigMath.Clamp((cheerAt - CheerCrouch) / CheerAir, 0f, 1f);
            Lift = 4f * air * (1f - air) * CheerHeight;

            if (turnLeft > 0f) turnLeft -= dt;
            View = turnLeft > 0f ? ShepherdRigView.Front : wantView;
            if (turnLeft <= 0f) FlipX = wantFlip;
        }

        private void Face(int view, bool flipX)
        {
            if (view == wantView && flipX == wantFlip) return;
            if (view == ShepherdRigView.Side && wantView == ShepherdRigView.Side) turnLeft = TurnSeconds;
            wantView = view;
            wantFlip = flipX;
            turn.X = 0.86f; turn.V = 0f;
            hair.V += flipX ? 260f : -260f;
        }

        /// <summary>발 자리: 땅을 딛고 뒤로 밀리다가(디딤) 들어서 앞으로 나간다(내딛기).</summary>
        private static void Foot(float p, float duty, float reach, float height, out float x, out float up)
        {
            p -= (float)Math.Floor(p);
            if (p < duty) { x = reach * (1f - 2f * p / duty); up = 0f; return; }
            float q = (p - duty) / (1f - duty);
            x = reach * (2f * q * q * (3f - 2f * q) - 1f);
            up = height * RigMath.Sin((float)Math.PI * (float)Math.Pow(q, 0.8));
        }

        /// <summary>골반과 발목 자리에서 무릎 자리를 구한다. 무릎은 앞으로 굽는다.</summary>
        private static RigPoint Knee(RigPoint hip, RigPoint foot, float thigh, float shin)
        {
            float dx = foot.X - hip.X, dy = foot.Y - hip.Y, d = Math.Max(0.001f, (float)Math.Sqrt(dx * dx + dy * dy)), max = (thigh + shin) * 0.999f;
            float reach = Math.Min(d, max), a = (thigh * thigh - shin * shin + reach * reach) / (2f * reach);
            float h = (float)Math.Sqrt(Math.Max(0f, thigh * thigh - a * a)), r = d > max ? a * d / max : a;
            return new RigPoint(hip.X + dx / d * r + dy / d * h, hip.Y + dy / d * r - dx / d * h);
        }

        private static float Distance(RigPoint a, RigPoint b) { float x = a.X - b.X, y = a.Y - b.Y; return (float)Math.Sqrt(x * x + y * y); }

        /// <summary>지금 자세의 뼈 변환을 bones(16칸, RigBone 순서)에 적는다.</summary>
        public void Pose(RigJoints j, RigAffine[] bones)
        {
            bool side = View == ShepherdRigView.Side, front = View == ShepherdRigView.Front;
            float g = go, still = 1f - g, a = phase * RigMath.Tau, breath = RigMath.Sin(time * 2.6f), wave = RigMath.Sin(a);
            float crouch = 0f, tuck = 0f;
            if (cheerAt >= 0f)
            {
                if (cheerAt < CheerCrouch) crouch = RigMath.Sin(cheerAt / CheerCrouch * (float)Math.PI * 0.5f);
                else if (cheerAt < CheerCrouch + CheerAir) tuck = RigMath.Sin((float)Math.PI * (cheerAt - CheerCrouch) / CheerAir);
                else crouch = 0.8f * (1f - (cheerAt - CheerCrouch - CheerAir) / (CheerSeconds - CheerCrouch - CheerAir));
            }
            // 연주: 박마다 무릎을 살짝 굽히고, 두 박에 한 번씩 좌우로 흔든다
            float dip = play * (0.5f + 0.5f * RigMath.Cos(beatNow * RigMath.Tau)), rock = play * RigMath.Sin(beatNow * 0.5f * RigMath.Tau);
            // 몸 전체: 한 걸음마다 한 번 떠오르고, 옆모습은 앞으로 기울고, 앞·뒷모습은 좌우로 흔들린다
            float bob = (1f - RigMath.Cos(a * 2f + 0.9f)) * 0.5f * g;
            float sy = 1f - crouch * 0.13f - bounce.X * 0.072f + breath * 0.008f * still + (bob - 0.5f) * 0.03f * g;
            float roll = side ? 0f : wave * 3f * g;
            var root = RigAffine.Around(j.Foot, (side ? lean.X : 0f) + roll + rock * (side ? 2.4f : 3f), 0f, -bob * RigMath.Lerp(7f, 16f, speed) + dip * 11f, (2f - sy) * turn.X, sy);
            var ground = RigAffine.Around(j.Foot, 0f, 0f, 0f, turn.X, 1f);

            // 줍기: 엉덩이를 낮추고(hips), 옆모습은 허리를 앞으로 굽힌다. 다리는 hips를, 윗몸은 root를 따른다
            float bow = pick * (Held == HeldInstrument.None ? 1f : 0.3f), low = RigMath.Lerp(0.45f, 1f, pickLow), bend = side ? j.Bow * low * bow : 0f;
            var hips = RigAffine.Around(j.Foot, 0f, side ? -40f * low * bow : 0f, (side ? 58f : 62f) * low * bow) * root;
            root = hips * RigAffine.Around(j.Torso, bend, 0f, 0f, 1f, side ? 1f : 1f - 0.08f * low * bow);
            bones[(int)RigBone.Torso] = root;
            float nod = side ? head.X * 0.7f + RigMath.Sin(a * 2f - 1f) * 1.6f * g + breath * 0.5f * still : -roll * 0.7f + RigMath.Sin(time * 0.8f) * 0.9f * still;
            nod += side ? dip * 4.5f - play * 2f : -rock * 5f;
            nod -= bend * 0.55f; // 굽혀도 고개는 줍는 것을 볼 만큼만 숙인다
            var headBone = root * RigAffine.Around(j.Head, nod, 0f, RigMath.Sin(a * 2f - 1.3f) * 5f * g + breath * 1.6f * still + crouch * 10f + (side ? 0f : 22f * low * bow));
            bones[(int)RigBone.Head] = headBone;
            if (j.Braid != null)
            {
                float swing = side ? -hair.X * 0.9f : 0f, fly = Lift * (front ? 1f : -1f);
                var b0 = headBone * RigAffine.Around(j.Braid[0], swing + Sway(side, a, 0.6f, g, still) + fly * 0.03f);
                var b1 = b0 * RigAffine.Around(j.Braid[1], swing * 0.6f + Sway(side, a, 1.4f, g, still) * 1.2f + fly * 0.05f);
                bones[(int)RigBone.Braid0] = b0;
                bones[(int)RigBone.Braid1] = b1;
                bones[(int)RigBone.Braid2] = b1 * RigAffine.Around(j.Braid[2], swing * 0.6f + Sway(side, a, 2.2f, g, still) * 1.6f);
            }
            else bones[(int)RigBone.Braid0] = bones[(int)RigBone.Braid1] = bones[(int)RigBone.Braid2] = headBone;
            bones[(int)RigBone.Skirt] = root * RigAffine.Around(j.Skirt, side ? -bend * 0.6f + hair.X * 0.45f + RigMath.Sin(a * 2f - 1f) * 2f * g : RigMath.Sin(a - 0.7f) * 3f * g, 0f, 0f, 1f + 0.03f * g * RigMath.Sin(a * 2f), 1f);
            if (pick > 0f && j.Hem != null) bones[(int)RigBone.Skirt] = KeepHemAboveGround(j, bones[(int)RigBone.Skirt]);
            bones[(int)RigBone.Scarf] = root * RigAffine.Around(j.Scarf, -cloth.X * 1.1f + RigMath.Sin(time * 2f) * 2f);
            // 배낭은 무거워서 몸보다 조금 늦게, 작게 들썩인다
            bones[(int)RigBone.Pack] = root * RigAffine.Around(j.Pack, side ? RigMath.Sin(a * 2f - 1.5f) * 2.4f * g - hair.X * 0.2f : RigMath.Sin(a - 1f) * 2f * g, 0f, RigMath.Sin(a * 2f - 1.6f) * 4f * g);

            if (Held != HeldInstrument.None) Playing(j, bones, root, headBone, side);
            else
            {
                Arm(j, bones, root, 0, side, front, a, breath, g, still);
                Arm(j, bones, root, 1, side, front, a, breath, g, still);
                bones[(int)RigBone.Held] = bones[(int)RigBone.Strap] = root;
                if (bow > 0f) Reach(j, bones, root, side, front, bow);
            }
            if (side || (Held == HeldInstrument.None && !ReachesInFront)) for (int b = (int)RigBone.Front1; b <= (int)RigBone.Palm2; b++) bones[b] = root;
            Leg(j, bones, hips, ground, 0, side, front, g, still, tuck);
            Leg(j, bones, hips, ground, 1, side, front, g, still, tuck);
        }

        // 몸을 낮추면 긴 치마·코트 자락이 신발을 덮고 땅 밑으로 내려간다. 서 있을 때의 옷자락 높이보다 내려간 만큼 위아래로 접어 땅 위에 둔다
        private RigAffine KeepHemAboveGround(RigJoints j, RigAffine skirt)
        {
            float rest = float.MinValue, lowest = float.MinValue, waist = skirt.Apply(j.Skirt).Y;
            foreach (var p in j.Hem) { rest = Math.Max(rest, p.Y); lowest = Math.Max(lowest, skirt.Apply(p).Y); }
            if (lowest <= rest) return skirt;
            float fold = RigMath.Lerp(1f, (rest - waist) / (lowest - waist), Math.Min(1f, pick * 4f)); // 처음 굽힐 때 옷자락이 튀지 않게 조금씩
            skirt.B *= fold; skirt.D *= fold;
            skirt.F = waist + (skirt.F - waist) * fold;
            return skirt;
        }

        /// <summary>줍는 손: 옆모습은 가까운 손을 뻗고 반대 손은 무릎에 짚는다. 앞·뒷모습은 두 손을 앞으로 모은다.</summary>
        private void Reach(RigJoints j, RigAffine[] bones, RigAffine root, bool side, bool front, float bow)
        {
            // 닿은 뒤 손을 살짝 끌어당겨 집는 느낌을 준다
            float scoop = pickAt >= 0f ? 0f : 1f - bow;
            for (int n = 0; n < 2; n++)
            {
                RigPoint shoulder = n == 0 ? j.Shoulder1 : j.Shoulder2, elbow = n == 0 ? j.Elbow1 : j.Elbow2, hand = n == 0 ? j.Hand1 : j.Hand2, want;
                float outward = n == 0 ? -1f : 1f;
                if (side) want = n == 0 ? new RigPoint(j.Foot.X + 132f - 40f * scoop, j.Foot.Y - RigMath.Lerp(220f, 62f, pickLow)) : new RigPoint(j.Foot.X + 62f, j.Foot.Y - RigMath.Lerp(250f, 150f, pickLow));
                else want = new RigPoint(j.Foot.X + outward * 30f, j.Foot.Y - (front ? RigMath.Lerp(210f, 82f, pickLow) : 230f));
                var top = root.Apply(shoulder);
                int b = (int)RigBone.Arm1 + n * 2;
                var rest = bones[b + 1].Apply(hand);
                var to = new RigPoint(RigMath.Lerp(rest.X, want.X, bow), RigMath.Lerp(rest.Y, want.Y, bow));
                RigPoint at;
                if (side) at = Elbow(top, ref to, Distance(shoulder, elbow), Distance(elbow, hand));
                else { at = bones[b].Apply(elbow); at.X += outward * 8f * bow; at.Y += 10f * bow; }
                bones[b] = LabiRigMotion.Along(shoulder, elbow, top, at);
                bones[b + 1] = LabiRigMotion.Along(elbow, hand, at, to);
                if (!side) Forearm(bones, n, at, to, 0.6f * bow);
            }
        }

        /// <summary>박마다 발끝을 들었다가 제 박에 딛는다.</summary>
        private float Tap()
        {
            float p = beatNow - (float)Math.Floor(beatNow);
            return p < 0.5f ? 0f : 18f * play * RigMath.Sin((float)Math.PI * (p - 0.5f) * 2f);
        }

        private float Sway(bool side, float a, float late, float g, float still)
        {
            return (side ? RigMath.Sin(a * 2f - late) * 3.4f : RigMath.Sin(a - late) * 4.5f) * g + RigMath.Sin(time * 1.7f - late) * 1.6f * still;
        }

        private void Arm(RigJoints j, RigAffine[] bones, RigAffine root, int n, bool side, bool front, float a, float breath, float g, float still)
        {
            float s = n == 0 ? 1f : -1f, upper, fore, length = 1f;
            RigPoint shoulder = n == 0 ? j.Shoulder1 : j.Shoulder2, elbow = n == 0 ? j.Elbow1 : j.Elbow2;
            float c = RigMath.Cos(a) * s; // 같은 쪽 다리가 앞에 있으면 1
            if (side)
            {
                // 같은 쪽 다리와 반대로 흔들고, 팔이 앞으로 나올 때 팔꿈치가 조금 늦게 접힌다
                upper = (c * RigMath.Lerp(15f, 25f, speed) - 2f) * g + breath * 1.2f * still - Lift * 0.9f * (n == 0 ? 1f : 0.8f);
                fore = -(RigMath.Lerp(6f, 13f, speed) + RigMath.Lerp(8f, 20f, speed) * (1f - RigMath.Cos(a - 0.45f) * s) * 0.5f) * g;
            }
            else
            {
                float ahead = -c * g; // 앞으로 나온 팔은 짧아 보이고 안쪽으로 온다
                upper = s * (3f + 3f * g * speed + breath * 0.8f * still - ahead * 3f + Lift * 1.1f);
                fore = -s * Math.Max(0f, ahead) * (front ? 15f : 7f);
                length = 1f - (ahead > 0f ? 0.13f : 0.03f) * ahead;
            }
            int at = (int)RigBone.Arm1 + n * 2;
            bones[at] = root * RigAffine.Around(shoulder, upper, 0f, 0f, 1f, length);
            bones[at + 1] = bones[at] * RigAffine.Around(elbow, fore);
        }

        /// <summary>악기를 제자리에 두고, 두 손이 악기를 잡게 팔을 맞춘다. 연주 중에는 손이 박에 맞춰 움직인다.</summary>
        private void Playing(RigJoints j, RigAffine[] bones, RigAffine root, RigAffine headBone, bool side)
        {
            var spot = ShepherdPlayPose.Spot(Held, View);
            bool flute = Held == HeldInstrument.Flute;
            RigPoint at = root.Apply(new RigPoint((flute ? j.Mouth.X : j.Belly.X) + spot.X, (flute ? j.Mouth.Y : j.Belly.Y) + spot.Y));
            float tilt = spot.Tilt + play * ShepherdPlayPose.Rock(Held, beatNow);
            if (flute)
            {
                // 불 때는 입에 물고, 쉴 때는 가슴 앞으로 내린다
                var mouth = headBone.Apply(new RigPoint(j.Mouth.X + spot.X, j.Mouth.Y + spot.Y));
                at = new RigPoint(RigMath.Lerp(at.X - (side ? 26f : 0f), mouth.X, play), RigMath.Lerp(at.Y + 46f, mouth.Y, play));
            }
            else at.Y -= 5f * play * (0.5f - 0.5f * RigMath.Cos(beatNow * RigMath.Tau));
            float grow = RigMath.Lerp(0.55f, 1f, take), r = tilt * RigMath.Deg, c = RigMath.Cos(r), s = RigMath.Sin(r);
            var held = new RigAffine { A = c * spot.ScaleX * grow, B = s * spot.ScaleX * grow, C = -s * spot.ScaleY * grow, D = c * spot.ScaleY * grow, E = at.X, F = at.Y };
            bones[(int)RigBone.Held] = held;
            var strap = held;
            if (ShepherdPlayPose.HasStrap(Held))
            {
                // 끈의 위 끝을 목(머리가 도는 자리)에 붙인다
                var neck = root.Apply(new RigPoint(j.Head.X, j.Head.Y + 16f));
                var end = held.Apply(new RigPoint(0f, ShepherdPlayPose.StrapNeck));
                strap.E += neck.X - end.X; strap.F += neck.Y - end.Y;
            }
            bones[(int)RigBone.Strap] = strap;
            for (int n = 0; n < 2; n++)
            {
                RigPoint shoulder = n == 0 ? j.Shoulder1 : j.Shoulder2, elbow = n == 0 ? j.Elbow1 : j.Elbow2, hand = n == 0 ? j.Hand1 : j.Hand2;
                var grip = n == 0 ? spot.Hand1 : spot.Hand2;
                var move = ShepherdPlayPose.HandMove(Held, n, beatNow, View);
                var want = held.Apply(new RigPoint(grip.X + move.X * play, grip.Y + move.Y * play));
                var rest = root.Apply(hand);
                var to = new RigPoint(RigMath.Lerp(rest.X, want.X, take), RigMath.Lerp(rest.Y, want.Y, take));
                var top = root.Apply(shoulder);
                RigPoint bend;
                if (side) bend = Elbow(top, ref to, Distance(shoulder, elbow), Distance(elbow, hand));
                else
                {
                    // 앞·뒷모습: 팔꿈치는 옆구리에 두고 팔뚝만 안으로 접는다(팔이 앞으로 나와 짧아 보이는 것은 길이로 나타낸다)
                    float outward = n == 0 ? -1f : 1f, up = spot.ElbowUp * take;
                    bend = root.Apply(new RigPoint(elbow.X + outward * up * 0.15f, elbow.Y - up));
                    bend.Y += (to.Y - want.Y) * 0.2f;
                }
                int b = (int)RigBone.Arm1 + n * 2;
                bones[b] = LabiRigMotion.Along(shoulder, elbow, top, bend);
                bones[b + 1] = LabiRigMotion.Along(elbow, hand, bend, to);
                if (side) continue;
                Forearm(bones, n, bend, to, spot.PalmDown * take);
            }
        }

        /// <summary>앞·뒷모습의 팔뚝 그림을 팔꿈치 bend에서 손 to까지 놓는다. 그림은 (0, 0)이 팔꿈치, (0, ForeLength)가 손바닥이고, palmDown만큼 손끝이 아래로 꺾인다.</summary>
        private static void Forearm(RigAffine[] bones, int n, RigPoint bend, RigPoint to, float palmDown)
        {
            int f = (int)RigBone.Front1 + n * 2;
            float fx = to.X - bend.X, fy = to.Y - bend.Y, len = Math.Max(1f, (float)Math.Sqrt(fx * fx + fy * fy));
            fx /= len; fy /= len;
            float stretch = len / ForeLength;
            bones[f] = new RigAffine { A = fy, B = -fx, C = fx * stretch, D = fy * stretch, E = bend.X, F = bend.Y };
            fx *= 1f - palmDown;
            fy = RigMath.Lerp(fy, 1f, palmDown);
            len = Math.Max(0.01f, (float)Math.Sqrt(fx * fx + fy * fy));
            fx /= len; fy /= len;
            bones[f + 1] = new RigAffine { A = fy, B = -fx, C = fx, D = fy, E = to.X - fx * ForeLength, F = to.Y - fy * ForeLength };
        }

        private const float ForeLength = 100f;

        /// <summary>어깨에서 손까지 팔꿈치 자리. 팔꿈치는 아래로 처진다. 닿지 않으면 팔을 조금(최대 MaxReach배)만 늘리고 손을 닿는 데까지 둔다.</summary>
        private static RigPoint Elbow(RigPoint top, ref RigPoint hand, float upper, float fore)
        {
            float dx = hand.X - top.X, dy = hand.Y - top.Y, far = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
            float longer = RigMath.Clamp(far / ((upper + fore) * 0.985f), 1f, MaxReach);
            upper *= longer; fore *= longer;
            float d = RigMath.Clamp(far, Math.Abs(upper - fore) + 1f, (upper + fore) * 0.985f);
            dx /= far; dy /= far;
            hand = new RigPoint(top.X + dx * d, top.Y + dy * d);
            float along = (d * d + upper * upper - fore * fore) / (2f * d), off = (float)Math.Sqrt(Math.Max(0f, upper * upper - along * along));
            return new RigPoint(top.X + dx * along - dy * off, top.Y + dy * along + dx * off);
        }
        /// <summary>연주할 때 팔을 늘려도 되는 배수. 더 늘리면 고무팔처럼 보인다.</summary>
        public const float MaxReach = 1.22f;

        private void Leg(RigJoints j, RigAffine[] bones, RigAffine root, RigAffine ground, int n, bool side, bool front, float g, float still, float tuck)
        {
            RigPoint hip = n == 0 ? j.Hip1 : j.Hip2, knee = n == 0 ? j.Knee1 : j.Knee2, ankle = n == 0 ? j.Ankle1 : j.Ankle2;
            int at = (int)RigBone.Leg1 + n * 2;
            float duty = RigMath.Lerp(0.6f, 0.5f, speed), p = phase + n * 0.5f, x, up;
            var h = root.Apply(hip);
            if (side)
            {
                // 허리를 굽히면 웃옷 뒷자락이 들려 바지 윗부분이 엉덩이 뒤로 삐져나온다. 골반을 옷 안쪽(앞)으로 당긴다
                h.X += HipTuck * RigMath.Lerp(0.45f, 1f, pickLow) * pick * (Held == HeldInstrument.None ? 1f : 0.3f);
                Foot(p, duty, RigMath.Lerp(34f, 66f, speed) * g, RigMath.Lerp(24f, 46f, speed) * g, out x, out up);
                if (n == 1) x -= 10f * still; // 서 있을 때 뒤쪽 발이 살짝 보이게
                if (Held != HeldInstrument.None)
                {
                    // 연주 중에는 무릎을 접지 않고 다리 길이만 바꾼다: 몸을 조금 낮춰도 무릎을 접으면 신발이 기울어 까치발로 보인다
                    if (n == 1) up += Tap(); // 뒤쪽 발로 박을 맞춘다
                    StraightLeg(bones, at, hip, ankle, h, ground.Apply(new RigPoint(ankle.X + x, ankle.Y - up - tuck * 24f)));
                    return;
                }
                var f = ground.Apply(new RigPoint(ankle.X + x, ankle.Y - up - tuck * 34f));
                f.X += tuck * (n == 0 ? 22f : -26f);
                var k = Knee(h, f, Distance(hip, knee), Distance(knee, ankle));
                bones[at] = RigAffine.Segment(hip, knee, h, k);
                bones[at + 1] = RigAffine.Segment(knee, ankle, k, f);
                if (pick > 0f)
                {
                    // 굽힐 때 무릎을 접으면 신발이 까치발로 선다. 굽힌 만큼 곧은 다리(신발 바닥이 늘 평평함)로 바꾼다
                    RigAffine upper = bones[at], shin = bones[at + 1];
                    StraightLeg(bones, at, hip, ankle, h, f);
                    float flat = RigMath.Smooth(0f, 0.25f, pick);
                    bones[at + 1] = Blend(shin, bones[at], flat);
                    bones[at] = Blend(upper, bones[at], flat);
                }
                return;
            }
            // 앞·뒷모습: 발이 위아래로 오가고, 다리는 골반에서 발까지 길이만 바뀐다
            Foot(p, duty, 12f * g * RigMath.Lerp(0.6f, 1f, speed), RigMath.Lerp(22f, 40f, speed) * g, out x, out up);
            if (n == 1) up += Tap();
            var to = ground.Apply(new RigPoint(ankle.X, ankle.Y + x * (front ? 1f : -1f) - up - tuck * 24f));
            StraightLeg(bones, at, hip, ankle, h, to);
        }

        private const float HipTuck = 34f;

        private static RigAffine Blend(RigAffine a, RigAffine b, float t)
        {
            return new RigAffine
            {
                A = RigMath.Lerp(a.A, b.A, t), B = RigMath.Lerp(a.B, b.B, t), C = RigMath.Lerp(a.C, b.C, t),
                D = RigMath.Lerp(a.D, b.D, t), E = RigMath.Lerp(a.E, b.E, t), F = RigMath.Lerp(a.F, b.F, t),
            };
        }

        // 다리를 골반에서 발까지 곧게 둔다(세로 길이와 비스듬함만 바뀌고 굵기는 그대로)
        private static void StraightLeg(RigAffine[] bones, int at, RigPoint hip, RigPoint ankle, RigPoint toHip, RigPoint toAnkle)
        {
            float len = ankle.Y - hip.Y, stretch = (toAnkle.Y - toHip.Y) / len, shear = (toAnkle.X - toHip.X - (ankle.X - hip.X)) / len;
            bones[at] = bones[at + 1] = new RigAffine { A = 1f, C = shear, D = stretch, E = toHip.X - hip.X - shear * hip.Y, F = toHip.Y - stretch * hip.Y };
        }
    }
}
