// 역할: 도감·달래기 화면의 "큰 라비 그림(초상)"을 그린다(OnGUI). 숨쉬기·깜빡임·꼬리·귀 움직임과 반응 동작(몸짓, 기쁨, 움찔)을 보여 준다.
// 붙이는 곳: 없음 (정적 도구). DexPanel.Draw와 CalmHud.DrawCalm이 칸(Rect)을 주고 부른다. 게임 속 라비 그림(서식지·마을)은 건드리지 않는다.
//
// 그림을 찾는 순서 (먼저 있는 것을 쓴다):
//   1) 고퀄 그림(외주·구매): Resources/RabiPortraits/<종 id>/ 폴더의 body, head, tail, ear, leg_front, leg_back
//      (+ 다른 모양 head_blink, tail_alt, ear_alt). 모두 같은 캔버스 크기 PNG, Texture Type(텍스처 종류) = Sprite.
//      Filter Mode(필터)가 Point가 아니면 매끈한 그림으로 보고 칸에 꼭 맞게(소수 배율) 키우고, 움직임도 캔버스 크기에 맞춰 키운다.
//      같은 이름의 .bytes(PNG 바이트)도 찾는다: 지금 31종은 이 방식으로 Art/Portraits/Resources/RabiPortraits/ 에 있다(CREDITS.md, PortraitPngLoader).
//   2) 픽셀 초상(임시본): 그림 원본 Art/Source/Portraits/<id>.txt 의 portrait.<id>.<부위> 층.
//   3) 둘 다 없으면 게임 속 라비 그림(monster.<id>)을 정수배로 키워 쓴다. 대기 2장 + 달래기 몸짓 그림 + 뛰기·떨기.
// 자세 그림(정면·경계·편안함·기쁨·노래): Resources/RabiPoses/<id>/<자세>.bytes 한 장짜리 그림(같은 320×256 캔버스).
//   부르는 쪽이 PortraitPoseRules로 자세를 고르면 그 그림을 통째로 숨 쉬고 뛰게 그린다. 그림이 없는 종·자세는 옆모습(부위 층)으로 돌아간다.
//   자세가 바뀔 때는 짧게 겹쳐 바꾼다(앞 그림이 사라지며 새 그림이 나타난다).
// 그래서 31종 모두 언제나 무언가 보이고, 그림이 생기면 파일만 넣으면 바뀐다(코드 수정 없음). 자세한 법은 README "라비 초상" 절.
//
// 성능: 종이 바뀔 때만 그림을 찾아 배열에 담아 두고(문자열 합치기·Resources.Load는 그때만), 그릴 때는 계산과 DrawTexture뿐이다(작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class RabiPortrait
    {
        // 층 순서 = 그리는 순서(뒤 → 앞). 번호는 아래 배열 자리.
        private const int Tail = 0, LegBack = 1, Body = 2, LegFront = 3, Head = 4, Ear = 5, PartCount = 6;
        private static readonly string[] PartNames = { "tail", "leg_back", "body", "leg_front", "head", "ear" };
        private static readonly string[] GestureAnims = { "gesture_tail", "gesture_paw", "gesture_ear", "gesture_head" };
        /// <summary>뛰어오를 자리(그림 픽셀). 칸 위쪽에 남겨 반응 때 머리가 칸 밖으로 나가지 않게.</summary>
        private const float HopRoom = 6f;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string cachedId;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool layered, smooth;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int seed;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] parts = new Sprite[PartCount];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] altParts = new Sprite[PartCount];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] idleFrames = new Sprite[2];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] gestureFrames = new Sprite[4];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Sprite blinkHead, shadow;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float u = 1f;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float sx = 1f, mirrorX;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Sprite[] poseSprites = new Sprite[PoseCount];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static PortraitPoseKind shownPose, prevPose;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float poseChangedAt;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static RectInt headBounds;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool hasHeadBounds;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float squash;
        /// <summary>마지막으로 그린 그림의 머리 위 가운데(화면 좌표). 반응 표시(PortraitMarks)를 여기에 띄운다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Vector2 LastHeadTop { get; private set; }
        /// <summary>마지막으로 그린 머리의 폭(화면 픽셀). 땀방울을 머리 옆에 두는 데 쓴다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static float LastHeadWidth { get; private set; }
        /// <summary>마지막으로 그린 그림이 오른쪽을 보는지(머리가 오른쪽). 땀방울은 머리 뒤쪽에 둔다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static bool LastFacesRight { get; private set; }

        // 루미(색 다른 변종) 털빛: 테이밍 결과 창이 기쁨 자세를 아래에서 위로 루미 색으로 바꿔 보여 준다(LumiPortraitRules).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Sprite lumiHappy;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool lumiTried;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float lumiWipe = -1f;
        /// <summary>마지막으로 그린 자세 그림 한 장의 화면 칸(루미 빛줄을 그 위에 그린다). 없으면 너비 0.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Rect LastWholeRect { get; private set; }

        /// <summary>
        /// 다음 Draw 한 번에 기쁨 자세를 루미 털빛으로 아래에서 wipe(0~1)만큼 바꿔 그린다. 음수면 끈다.
        /// 결과 창이 Draw 바로 앞에서 부르고, 바로 뒤에 -1로 되돌린다(다른 화면 그림에 남지 않게).
        /// </summary>
        public static void SetLumiWipe(float wipe) { lumiWipe = wipe; }

        /// <summary>
        /// 보는 쪽을 정해 둔다: 1 오른쪽, -1 왼쪽, 0이면 평소처럼 가끔 돌아선다.
        /// 상대와 마주 서는 장면(우두머리전)이 Draw 바로 앞에서 부르고, 바로 뒤에 0으로 되돌린다.
        /// </summary>
        public static void SetFacing(int side) { fixedFacing = side; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int fixedFacing;

        /// <summary>PortraitPoseKind 개수(Side 포함).</summary>
        private const int PoseCount = 6;
        /// <summary>숨 쉴 때 자세 그림이 위로 늘어나는 비율(부위가 없어 몸통만 따로 못 움직이니 통째로 아주 조금).</summary>
        private const float PoseBreathStretch = 0.012f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play의 그림(다시 만들어졌을 수 있다)을 쥐지 않게 모두 비운다.
            cachedId = null;
            layered = smooth = false;
            seed = 0;
            System.Array.Clear(parts, 0, parts.Length);
            System.Array.Clear(altParts, 0, altParts.Length);
            System.Array.Clear(idleFrames, 0, idleFrames.Length);
            System.Array.Clear(gestureFrames, 0, gestureFrames.Length);
            blinkHead = shadow = null;
            u = 1f;
            sx = 1f;
            mirrorX = 0f;
            System.Array.Clear(poseSprites, 0, poseSprites.Length);
            shownPose = prevPose = PortraitPoseKind.Side;
            poseChangedAt = -999f;
            headBounds = default;
            hasHeadBounds = false;
            squash = 0f;
            lumiHappy = null; // 그림 자체는 PortraitPngLoader.ReleaseAll이 지운다
            lumiTried = false;
            lumiWipe = -1f;
            fixedFacing = 0;
            LastWholeRect = default;
            LastHeadTop = Vector2.zero;
            LastHeadWidth = 0f;
            LastFacesRight = true;
        }

        /// <summary>이 종에 따로 그린 초상(고퀄 또는 픽셀 층)이 있는지. 없으면 게임 그림을 키워 쓴다.</summary>
        public static bool HasLayeredArt(string id)
        {
            Load(id);
            return layered;
        }

        /// <summary>
        /// 칸 box 안에 라비 초상을 그린다. time은 연출 시계(초), reaction·reactionAge는 반응과 그 뒤 지난 초.
        /// silhouette이면 검은 그림자로(도감의 못 만난 라비).
        /// </summary>
        public static void Draw(Rect box, string id, float time, PortraitReaction reaction, float reactionAge, bool silhouette)
        {
            // 보는 쪽은 종마다 다르게 시작한다(도감을 넘기면 왼쪽·오른쪽이 섞인다).
            Draw(box, id, time, reaction, reactionAge, silhouette, PortraitMotion.SeedOf(id));
        }

        /// <summary>
        /// facingSeed로 처음 보는 쪽과 돌아서는 때를 정한다(PortraitFacing). 달래기는 판마다 다른 수를 주어 판마다 다르게 시작한다.
        /// </summary>
        public static void Draw(Rect box, string id, float time, PortraitReaction reaction, float reactionAge, bool silhouette, int facingSeed)
        {
            Draw(box, id, time, reaction, reactionAge, silhouette, facingSeed, PortraitPoseKind.Side);
        }

        /// <summary>
        /// poseKind: 보일 자세 그림(PortraitPoseRules가 고른다). 이 종에 그 그림이 없으면 옆모습으로 그린다.
        /// </summary>
        public static void Draw(Rect box, string id, float time, PortraitReaction reaction, float reactionAge, bool silhouette, int facingSeed, PortraitPoseKind poseKind)
        {
            Draw(box, id, time, reaction, reactionAge, silhouette, facingSeed, poseKind, 0f);
        }

        /// <summary>
        /// hitSquash: 몸 전체를 위아래로 누르는 비율(음수 = 눌림, PortraitMarkRules.Squash). 테이밍에서 내가 맞힐 때마다 쓴다.
        /// 부위를 따로 옮기지 않고 그림 전체를 발밑 기준으로 누르므로 잘린 이음매가 드러나지 않는다.
        /// </summary>
        public static void Draw(Rect box, string id, float time, PortraitReaction reaction, float reactionAge, bool silhouette, int facingSeed, PortraitPoseKind poseKind, float hitSquash)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(id)) return; // 그림은 Repaint 때만(Layout 때 두 번 그리지 않게)
            float wantLumi = lumiWipe; // 종이 바뀌면 Load가 값을 되돌리므로 잠깐 쥐었다가 다시 넣는다
            Load(id);
            lumiWipe = wantLumi;
            squash = hitSquash;
            float facing = fixedFacing != 0 ? fixedFacing : PortraitFacing.ScaleX(time, facingSeed, PortraitFacing.StartsLeft(facingSeed));
            mirrorX = box.center.x;
            var pose = PortraitMotion.Compute(time, seed, reaction, reactionAge);
            var old = GUI.color;
            var baseColor = silhouette ? new Color(0f, 0f, 0f, 0.85f * old.a) : old;

            // 자세가 바뀌면 바뀐 때를 적는다. 시계가 뒤로 갔으면(새 판) 겹침 없이 바로 보인다.
            var want = poseSprites[(int)poseKind] != null ? poseKind : PortraitPoseKind.Side;
            if (want != shownPose)
            {
                prevPose = shownPose;
                shownPose = want;
                poseChangedAt = time;
            }
            if (time < poseChangedAt) poseChangedAt = time - (float)PortraitPoseRules.FadeSeconds;
            // 그림자는 겹쳐 바꾸지 않는다: 반투명한 검정이 겹친 자리(부위 이음매, 앞뒤 자세)가 더 짙게 비쳐 얼룩져 보였다(도감에서 넘길 때마다).
            float fade = silhouette ? 1f : PortraitPoseRules.FadeIn(time - poseChangedAt);

            if (fade < 1f) DrawPose(box, prevPose, pose, time, reaction, reactionAge, facing, baseColor, 1f - fade);
            DrawPose(box, shownPose, pose, time, reaction, reactionAge, facing, baseColor, fade);
            GUI.color = old;
        }

        /// <summary>한 자세를 불투명도 alpha로 그린다. 옆모습은 부위 층, 나머지는 자세 그림 한 장.</summary>
        private static void DrawPose(Rect box, PortraitPoseKind kind, PortraitPose p, float time, PortraitReaction reaction, float age, float facing, Color baseColor, float alpha)
        {
            if (alpha <= 0f) return;
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            // 정면 그림은 좌우로 뒤집으면 어색하다(눈·무늬 자리가 바뀐다): 늘 그대로.
            sx = kind == PortraitPoseKind.Front ? 1f : facing;
            var sp = poseSprites[(int)kind];
            if (kind != PortraitPoseKind.Side && sp != null) DrawWhole(box, sp, p, kind == PortraitPoseKind.Happy ? LumiSprite() : null);
            else if (layered) DrawLayered(box, p);
            else DrawFallback(box, p, time, reaction, age);
        }

        /// <summary>자세 그림 한 장: 숨은 위로 아주 조금 늘이고, 뛰기·떨기는 그림 전체를 옮긴다. 발밑은 칸 바닥에 붙인다.</summary>
        private static void DrawWhole(Rect box, Sprite sp, PortraitPose p, Sprite lumi)
        {
            var tr = sp.textureRect;
            u = PortraitMotion.MotionUnit(tr.height, true);
            float k = Mathf.Min(box.width / tr.width, box.height / (tr.height + HopRoom * u));
            float w = tr.width * k, h = tr.height * k;
            float stretch = 1f + PoseBreathStretch * p.BreathY + squash;
            float ww = w * (1f - squash * 0.5f); // 눌리면 조금 넓어진다(부피가 그대로인 느낌)
            float x0 = Mathf.Round(box.center.x - w / 2);
            DrawShadow(x0 + w / 2, box.yMax, w * 0.62f, k, p.AllY);
            float hh = h * stretch;
            float x = x0 + (w - ww) / 2 + p.AllX * u * k;
            float y = box.yMax - hh - p.AllY * u * k;
            BlitRect(sp, x, y, ww, hh);
            // 루미: 같은 자리에 털빛을 바꾼 그림을 아래에서 wipe만큼 덮는다(같은 크기 그림이라 꼭 겹친다).
            if (lumi != null && lumiWipe > 0f) BlitRect(lumi, x, y, ww, hh, Mathf.Min(1f, lumiWipe));
            LastWholeRect = new Rect(x, y, ww, hh);
            NoteHead(x, y, ww / tr.width, hh / tr.height);
        }

        private static void DrawLayered(Rect box, PortraitPose p)
        {
            var body = parts[Body];
            var tr = body.textureRect;
            // 움직임 한 칸의 크기(텍스처 픽셀). 픽셀 초상은 1, 큰 매끈한 그림은 캔버스 높이에 비례해 키운다(안 그러면 숨·뛰기가 안 보일 만큼 작다).
            u = PortraitMotion.MotionUnit(tr.height, smooth);
            float k = Mathf.Min(box.width / tr.width, box.height / (tr.height + HopRoom * u));
            if (!smooth) k = Mathf.Max(1f, Mathf.Floor(k)); // 픽셀 그림은 정수배라야 칸 크기가 고르다
            // 맞힘 눌림(squash)은 매끈한 그림만: 픽셀 그림을 소수 배율로 누르면 픽셀이 일그러진다(작업 규칙 10번).
            float sq = smooth ? squash : 0f;
            float ky = k * (1f + sq), kx = k * (1f - sq * 0.5f);
            float w = tr.width * kx, h = tr.height * ky;
            float x0 = Mathf.Round(box.center.x - w / 2);
            float y0 = Mathf.Round(box.yMax - h);
            DrawShadow(x0 + w / 2, box.yMax, tr.width * k * 0.62f, k, p.AllY);

            // 픽셀 그림은 움직임을 그림 픽셀 단위로 반올림한다(반 칸은 번져 보인다). 매끈한 그림은 그대로.
            float ax = Snap(p.AllX), ay = Snap(p.AllY), br = Snap(p.BreathY);
            // 부위가 몸에서 따로 움직이는 양은 매끈한 그림에서 줄인다(목이 파고들지 않게, PortraitMotion.SmoothPartScale).
            float ps = PortraitMotion.PartScale(smooth);
            DrawPart(Tail, p.TailFrame == 1, x0, y0, kx, ky, ax + Snap(p.TailX * ps), ay + br + Snap(p.TailY * ps));
            DrawPart(LegBack, false, x0, y0, kx, ky, ax, ay + Snap(p.LegBackY * ps));
            DrawPart(Body, false, x0, y0, kx, ky, ax, ay + br);
            DrawPart(LegFront, false, x0, y0, kx, ky, ax, ay + Snap(p.LegFrontY * ps));
            float hx = ax + Snap(p.HeadX * ps), hy = ay + Snap(p.BreathY + p.HeadY * ps);
            if (p.Blink && blinkHead != null) Blit(blinkHead, x0 + hx * kx, y0 - hy * ky, kx, ky);
            else DrawPart(Head, false, x0, y0, kx, ky, hx, hy);
            // 귀: 매끈한 그림은 머리와 한 몸으로 움직이고 다른 모양(ear_alt)으로 바꾸지 않는다.
            // 왜: 수채 그림의 귀 다른 모양·따로 올리기는 귀 밑동이 잘려 보였다(12-17 소감, PortraitMotion.SmoothEarFollowsHead).
            bool earAlt = p.EarFrame == 1 && !(smooth && PortraitMotion.SmoothEarFollowsHead);
            float earY = smooth && PortraitMotion.SmoothEarFollowsHead ? 0f : Snap(p.EarY * ps);
            DrawPart(Ear, earAlt, x0, y0, kx, ky, hx, hy + earY);
            NoteHead(x0 + hx * kx, y0 - hy * ky, kx, ky);
        }

        private static void DrawPart(int part, bool alt, float x0, float y0, float kx, float ky, float dx, float dy)
        {
            var sp = alt && altParts[part] != null ? altParts[part] : parts[part];
            if (sp == null) return; // 없는 층(꼬리 없는 라비 등)은 건너뛴다
            Blit(sp, x0 + dx * kx, y0 - dy * ky, kx, ky);
        }

        /// <summary>
        /// 그린 그림(캔버스 왼쪽 위가 x,y, 배율 kx·ky)의 머리 위 가운데를 화면 좌표로 적어 둔다(PortraitMarks가 읽는다).
        /// 머리 층이 없으면 캔버스 위쪽, 보는 쪽 30% 자리.
        /// </summary>
        private static void NoteHead(float x, float y, float kx, float ky)
        {
            float cw = parts[Body] != null ? parts[Body].textureRect.width : 320f;
            float hx, hy, hw;
            if (hasHeadBounds)
            {
                hx = x + (headBounds.x + headBounds.width * 0.5f) * kx;
                hy = y + headBounds.y * ky;
                hw = headBounds.width * kx;
            }
            else
            {
                hx = x + cw * 0.7f * kx;
                hy = y + 20f * ky;
                hw = cw * 0.3f * kx;
            }
            // 보는 쪽(sx)이 음수면 칸 가운데 세로줄로 접는다(BlitRect와 같은 규칙).
            LastHeadTop = new Vector2(mirrorX + (hx - mirrorX) * sx, hy);
            LastHeadWidth = hw;
            // 그림 원본은 오른쪽을 본다: 뒤집지 않았으면 오른쪽.
            LastFacesRight = sx > 0;
        }

        private static void DrawFallback(Rect box, PortraitPose p, float time, PortraitReaction reaction, float age)
        {
            // 게임 그림을 키워 쓴다: 대기 2장(초당 2장), 달래기 몸짓 반응 동안은 그 몸짓 그림.
            Sprite sp = idleFrames[((int)(time * 2f)) & 1] ?? idleFrames[0];
            int g = (int)reaction - 1;
            if (g >= 0 && g < 4 && gestureFrames[g] != null && age < PortraitMotion.ReactionLength(reaction)) sp = gestureFrames[g];
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            // 게임 그림은 두 배 해상도(res 2)일 수 있다: 설계 픽셀 기준 정수배(kd)로 맞추고, 텍스처 배율 k는 kd / 해상도.
            float k = Units.FitScale(sp, box.width, box.height, HopRoom);
            float kd = k * Units.ArtScale(sp);
            float w = tr.width * k, h = tr.height * k;
            float x0 = Mathf.Round(box.center.x - w / 2), y0 = Mathf.Round(box.yMax - h);
            DrawShadow(x0 + w / 2, box.yMax, w * 0.7f, kd, p.AllY);
            // 게임 그림은 한 장이라 숨은 대기 2장이 맡고, 여기서는 뛰기·떨기만 더한다(다리가 땅에서 뜨지 않게). 움직임은 설계 픽셀 단위.
            Blit(sp, x0 + Mathf.Round(p.AllX) * kd, y0 - Mathf.Round(p.AllY) * kd, k);
            // 게임 그림은 머리 층이 없다: 그림 위 가운데를 머리 자리로 적는다(반응 표시용).
            LastHeadTop = new Vector2(x0 + w * 0.5f, y0);
            LastHeadWidth = w * 0.4f;
            LastFacesRight = true;
        }

        /// <summary>발밑 그림자: 뛰면 조금 작아진다(땅에 붙어 있다가 떠오른 게 보이게, 작업 규칙 10번 접지).</summary>
        private static void DrawShadow(float cx, float groundY, float width, float k, float hop)
        {
            if (shadow == null || shadow.texture == null) return;
            var tr = shadow.textureRect;
            float shrink = 1f - Mathf.Clamp01(hop / 10f) * 0.3f;
            // 그림자 그림이 두 배 해상도(res 2)여도 같은 크기가 되게 설계 픽셀(tw, th)로 계산한다. k는 설계 픽셀 배율.
            float art = Units.ArtScale(shadow);
            float tw = tr.width / art, th = tr.height / art;
            float sk = Mathf.Max(1f, Mathf.Round(width * shrink / tw));
            float w = tw * sk, h = th * Mathf.Max(1f, Mathf.Round(k * 0.75f));
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * 0.8f);
            var tex = shadow.texture;
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(cx - w / 2), Mathf.Round(groundY - h * 0.6f), w, h), tex,
                new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            GUI.color = old;
        }

        private static void Blit(Sprite sp, float x, float y, float k)
        {
            BlitRect(sp, x, y, sp.textureRect.width * k, sp.textureRect.height * k);
        }

        private static void Blit(Sprite sp, float x, float y, float kx, float ky)
        {
            BlitRect(sp, x, y, sp.textureRect.width * kx, sp.textureRect.height * ky);
        }

        private static void BlitRect(Sprite sp, float x, float y, float w, float h)
        {
            BlitRect(sp, x, y, w, h, 1f);
        }

        /// <summary>그림의 아래쪽 bottomPart(0~1)만 그린다. 텍스처 좌표는 아래가 0이라 아래 줄부터 자른다.</summary>
        private static void BlitRect(Sprite sp, float x, float y, float w, float h, float bottomPart)
        {
            var tex = sp.texture;
            if (tex == null || bottomPart <= 0f) return;
            var tr = sp.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height * bottomPart);
            y += h * (1f - bottomPart);
            h *= bottomPart;
            // 보는 쪽(sx): 칸 가운데 세로줄을 기준으로 좌우를 접는다. 음수면 텍스처 좌표를 뒤집어 그린다(그림을 따로 두지 않는다).
            float a = mirrorX + (x - mirrorX) * sx, b = mirrorX + (x + w - mirrorX) * sx;
            if (sx < 0) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Min(a, b), y, Mathf.Abs(b - a), h), tex, uv);
        }

        /// <summary>움직임 값(칸)을 텍스처 픽셀로. 픽셀 그림은 칸 단위로 반올림(반 칸은 번져 보인다), 매끈한 그림은 그대로 키운다.</summary>
        private static float Snap(float v)
        {
            return smooth ? v * u : Mathf.Round(v);
        }

        /// <summary>종이 바뀔 때만 그림을 찾는다(그릴 때마다 찾지 않게).</summary>
        private static void Load(string id)
        {
            if (id == cachedId) return;
            PortraitPngLoader.ReleaseAll(); // 앞 종을 위해 만든 그림을 지운다
            ResetStatics();
            cachedId = id;
            seed = PortraitMotion.SeedOf(id);
            shadow = SpriteRegistry.Provider != null ? SpriteRegistry.Provider("shadow.l") : null;
            if (!PortraitMotion.Enabled) { LoadFallback(id); return; }

            // 1) 고퀄 그림(Resources 폴더)
            string folder = "RabiPortraits/" + id + "/";
            var hq = Resources.Load<Sprite>(folder + "body");
            if (hq != null)
            {
                layered = true;
                smooth = hq.texture != null && hq.texture.filterMode != FilterMode.Point;
                for (int i = 0; i < PartCount; i++)
                {
                    parts[i] = i == Body ? hq : Resources.Load<Sprite>(folder + PartNames[i]);
                    altParts[i] = Resources.Load<Sprite>(folder + PartNames[i] + "_alt");
                }
                blinkHead = Resources.Load<Sprite>(folder + "head_blink");
                return;
            }

            // 1-2) 고퀄 그림을 PNG 바이트(.bytes)로 둔 것: Unity가 .meta를 다시 쓰지 않게 이렇게 둔다(PortraitPngLoader 맨 위 설명)
            var hqBytes = PortraitPngLoader.Load(folder + "body");
            if (hqBytes != null)
            {
                layered = true;
                smooth = true;
                for (int i = 0; i < PartCount; i++)
                {
                    parts[i] = i == Body ? hqBytes : PortraitPngLoader.Load(folder + PartNames[i]);
                    altParts[i] = PortraitPngLoader.Load(folder + PartNames[i] + "_alt");
                }
                blinkHead = PortraitPngLoader.Load(folder + "head_blink");
                hasHeadBounds = PortraitPngLoader.OpaqueBounds(folder + "head", out headBounds);
                LoadPoses(id);
                return;
            }

            // 2) 픽셀 초상 층(그림 원본 Portraits/<id>.txt)
            string baseKey = "portrait." + id + ".";
            if (SpriteRegistry.HasFrame(baseKey + "body", "idle"))
            {
                layered = true;
                for (int i = 0; i < PartCount; i++)
                {
                    string key = baseKey + PartNames[i];
                    if (!SpriteRegistry.HasFrame(key, "idle")) continue;
                    parts[i] = SpriteRegistry.Frame(key, "idle", 0);
                    var alt = SpriteRegistry.Provider(key + ".idle.1");
                    altParts[i] = alt;
                }
                blinkHead = SpriteRegistry.HasFrame(baseKey + "head", "blink") ? SpriteRegistry.Frame(baseKey + "head", "blink", 0) : null;
                return;
            }

            // 3) 게임 그림 키우기
            LoadFallback(id);
        }

        /// <summary>자세 그림(RabiPoses/&lt;id&gt;/&lt;자세&gt;.bytes)을 찾는다. 없는 자세는 null로 두어 옆모습으로 그린다.</summary>
        private static void LoadPoses(string id)
        {
            if (!PortraitPoseRules.Enabled) return;
            string folder = "RabiPoses/" + id + "/";
            for (int i = 1; i < PoseCount; i++)
                poseSprites[i] = PortraitPngLoader.Load(folder + PortraitPoseRules.FileName((PortraitPoseKind)i));
        }

        /// <summary>루미 털빛 기쁨 자세(켜져 있을 때 처음 한 번 만든다). 없거나 끈 경우 null.</summary>
        private static Sprite LumiSprite()
        {
            if (lumiWipe <= 0f || !LumiPortraitRules.Enabled || cachedId == null) return null;
            if (!lumiTried)
            {
                lumiTried = true;
                lumiHappy = PortraitPngLoader.LoadLumi("RabiPoses/" + cachedId + "/" + PortraitPoseRules.FileName(PortraitPoseKind.Happy), cachedId);
            }
            return lumiHappy;
        }

        private static void LoadFallback(string id)
        {
            layered = false;
            string key = "monster." + id;
            idleFrames[0] = SpriteRegistry.Frame(key, "idle", 0);
            idleFrames[1] = SpriteRegistry.Frame(key, "idle", 1);
            for (int i = 0; i < GestureAnims.Length; i++)
                gestureFrames[i] = SpriteRegistry.HasFrame(key, GestureAnims[i]) ? SpriteRegistry.Frame(key, GestureAnims[i], 0) : null;
        }
    }
}
