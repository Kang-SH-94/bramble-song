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
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(id)) return; // 그림은 Repaint 때만(Layout 때 두 번 그리지 않게)
            Load(id);
            sx = PortraitFacing.ScaleX(time, facingSeed, PortraitFacing.StartsLeft(facingSeed));
            mirrorX = box.center.x;
            var pose = PortraitMotion.Compute(time, seed, reaction, reactionAge);
            var old = GUI.color;
            if (silhouette) GUI.color = new Color(0f, 0f, 0f, 0.85f * old.a);
            if (layered) DrawLayered(box, pose);
            else DrawFallback(box, pose, time, reaction, reactionAge);
            GUI.color = old;
        }

        private static void DrawLayered(Rect box, PortraitPose p)
        {
            var body = parts[Body];
            var tr = body.textureRect;
            // 움직임 한 칸의 크기(텍스처 픽셀). 픽셀 초상은 1, 큰 매끈한 그림은 캔버스 높이에 비례해 키운다(안 그러면 숨·뛰기가 안 보일 만큼 작다).
            u = PortraitMotion.MotionUnit(tr.height, smooth);
            float k = Mathf.Min(box.width / tr.width, box.height / (tr.height + HopRoom * u));
            if (!smooth) k = Mathf.Max(1f, Mathf.Floor(k)); // 픽셀 그림은 정수배라야 칸 크기가 고르다
            float w = tr.width * k, h = tr.height * k;
            float x0 = Mathf.Round(box.center.x - w / 2);
            float y0 = Mathf.Round(box.yMax - h);
            DrawShadow(x0 + w / 2, box.yMax, w * 0.62f, k, p.AllY);

            // 픽셀 그림은 움직임을 그림 픽셀 단위로 반올림한다(반 칸은 번져 보인다). 매끈한 그림은 그대로.
            float ax = Snap(p.AllX), ay = Snap(p.AllY), br = Snap(p.BreathY);
            DrawPart(Tail, p.TailFrame == 1, x0, y0, k, ax + Snap(p.TailX), ay + br + Snap(p.TailY));
            DrawPart(LegBack, false, x0, y0, k, ax, ay + Snap(p.LegBackY));
            DrawPart(Body, false, x0, y0, k, ax, ay + br);
            DrawPart(LegFront, false, x0, y0, k, ax, ay + Snap(p.LegFrontY));
            float hx = ax + Snap(p.HeadX), hy = ay + Snap(p.BreathY + p.HeadY);
            if (p.Blink && blinkHead != null) Blit(blinkHead, x0 + hx * k, y0 - hy * k, k);
            else DrawPart(Head, false, x0, y0, k, hx, hy);
            DrawPart(Ear, p.EarFrame == 1, x0, y0, k, hx, hy + Snap(p.EarY));
        }

        private static void DrawPart(int part, bool alt, float x0, float y0, float k, float dx, float dy)
        {
            var sp = alt && altParts[part] != null ? altParts[part] : parts[part];
            if (sp == null) return; // 없는 층(꼬리 없는 라비 등)은 건너뛴다
            Blit(sp, x0 + dx * k, y0 - dy * k, k);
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
            var tex = sp.texture;
            if (tex == null) return;
            var tr = sp.textureRect;
            float w = tr.width * k;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            // 보는 쪽(sx): 칸 가운데 세로줄을 기준으로 좌우를 접는다. 음수면 텍스처 좌표를 뒤집어 그린다(그림을 따로 두지 않는다).
            float a = mirrorX + (x - mirrorX) * sx, b = mirrorX + (x + w - mirrorX) * sx;
            if (sx < 0) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            GUI.DrawTextureWithTexCoords(new Rect(Mathf.Min(a, b), y, Mathf.Abs(b - a), tr.height * k), tex, uv);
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
