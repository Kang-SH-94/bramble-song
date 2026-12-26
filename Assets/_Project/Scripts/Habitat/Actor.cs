// 역할: 서식지에서 움직이는 것(플레이어, 동료, 사나운 괴물)의 그림과 걷기 애니메이션, 발밑 그림자.
// 붙이는 곳: HabitatScreen이 코드로 만들어 붙인다. 움직임 판단은 HabitatController가 하고, 이 컴포넌트는 보이는 것만 맡는다.
using UnityEngine;

namespace BrambleSong
{
    public sealed class Actor : MonoBehaviour
    {
        /// <summary>그림 키 앞부분(예: "monster.fox", "player").</summary>
        public string SpriteKey;
        public bool Moving;
        public float FacingX = 1;
        /// <summary>
        /// 세로로 걸을 때 앞모습("_down")·뒷모습("_up") 그림을 쓴다(NewArtRules.FacingSuffix). 그 그림이 없는 것(라비·옛 목동)은
        /// 옆모습 그대로다. 친구 테스트 지적: 아래로 내려가는데 목동이 옆만 봤다.
        /// </summary>
        public string FacingSuffix = "";
        /// <summary>걷기 프레임 속도(초당). 걸음 빠르기와 맞춘다 (작업 규칙 10번).</summary>
        public float WalkFps = 8;

        private SpriteRenderer body;
        private BrambleSong.Art.RabiMotionFx motionFx;
        private SpriteRenderer shadow;
        private BrambleSong.Art.ShepherdRig rig; // 목동만. 없으면(null) 그림 장 넘기기로 걷는다
        private BrambleSong.Art.LabiRig labi; // 초반 라비만. 없으면(null) 그림 한 장 튀기기로 걷는다
        private float animTime;
        private int lastFrame = -1;
        private bool lastMoving;

        public SpriteRenderer Body { get { return body; } }

        // 프레임 그림은 한 번만 찾아 둔다(작업 규칙 1번: 매 프레임 새 메모리 금지).
        private Sprite[] idleFrames;
        private Sprite[] walkFrames;
        private string cachedKey;
        private string cachedSuffix = "";
        // 방향별 그림(옆 / 앞 / 뒤)을 한 번씩만 찾아 둔다.
        private readonly Sprite[][] dirIdle = new Sprite[3][];
        private readonly Sprite[][] dirWalk = new Sprite[3][];
        private static readonly string[] Suffixes = { "", "_down", "_up" };
        private static readonly string[] IdleAnims = { "idle", "idle_down", "idle_up" };
        private static readonly string[] WalkAnims = { "walk", "walk_down", "walk_up" };

        // 동작 그림: 목동의 연주·줍기·응원("act.flute" → "player.act.flute.0~1"), 괴물의 공격("attack" → "monster.boar.attack.0~1").
        private string actionAnim;
        private float actionUntil;
        private Sprite[] actionFrames;
        private readonly System.Collections.Generic.Dictionary<string, Sprite[]> actionCache = new System.Collections.Generic.Dictionary<string, Sprite[]>();

        // 계속 하는 동작(연주 자세). 그 사이 잠깐 하는 동작(응원)이 끝나면 여기로 돌아온다: 안 그러면 악기를 든 채 응원한 뒤 악기가 사라진다.
        private string heldAnim;
        private BrambleSong.Logic.HeldInstrument heldInstrument;

        /// <summary>든 악기가 지금 울리는지와, 그 노래의 박(소수). 뼈대 목동이 이 박에 맞춰 연주한다. HabitatController가 매 프레임 넣는다.</summary>
        public bool Sounding;
        public float SongBeat;

        /// <summary>동작을 계속 보여 준다(연주하는 동안). StopAction으로 끝낸다.</summary>
        public void HoldAction(string anim)
        {
            heldAnim = anim;
            heldInstrument = BrambleSong.Logic.ShepherdPlayPose.Of(anim);
            SetAction(anim, float.MaxValue);
        }

        /// <summary>동작을 잠깐 보여 준다(줍기, 응원).</summary>
        public void PlayAction(string anim, float seconds)
        {
            SetAction(anim, animTime + seconds);
            if (anim == "act.cheer" && rig != null) rig.Cheer(); // 응원하며 한 번 뛴다
            // 덮치기 순간에 이름에 맞는 이펙트를 한 번 튀긴다(폭풍매 번개 불꽃 등).
            if (anim == "attack" && motionFx != null) motionFx.Burst();
            if (anim == "attack" && labi != null) labi.Lunge(seconds); // 동작 시간 동안 몸을 당기고, 끝나는 순간(피해가 들어갈 때) 내지른다
        }

        /// <summary>
        /// 물건 쪽을 보고 줍는다. low면 땅바닥, 아니면 덤불 높이. 뼈대 목동은 굽히는 동안에도 걸으면 바로 일어서 걷는다(기다리게 하지 않는다).
        /// </summary>
        public void PickUp(Vector2 target, bool low)
        {
            Vector2 to = target - (Vector2)transform.position;
            if (to.sqrMagnitude > 0.01f) Face(to);
            if (rig == null || !rig.Pick(low)) PlayAction("act.pickup", PickSeconds);
        }
        private const float PickSeconds = BrambleSong.Logic.ShepherdRigMotion.PickSeconds;

        /// <summary>
        /// 그림만 이만큼(픽셀) 위로 띄운다. 그림자는 땅에 그대로 두어 "뛰어올랐다"로 읽히게 한다(달래기 몸짓 등).
        /// 0이면 제자리. 픽셀 격자에 맞춰 반올림한다.
        /// </summary>
        public void Hop(float pixels)
        {
            hopPixels = Mathf.Max(0, Mathf.Round(pixels));
        }

        private float hopPixels;

        /// <summary>
        /// 걷는 방향을 본다: 가로로 움직이면 좌우, 세로로 더 많이 움직이면 앞·뒷모습(그 그림이 있을 때만 바뀐다).
        /// 라비가 아래로 걸어오는데 옆만 보던 것을 막는다.
        /// </summary>
        public void Face(Vector2 dir)
        {
            if (Mathf.Abs(dir.x) > 0.001f) FacingX = Mathf.Sign(dir.x);
            FacingSuffix = BrambleSong.Logic.NewArtRules.FacingSuffix(dir.x, dir.y);
        }

        /// <summary>몸 전체 튀기로 걷는지(새 그림 라비). 큰 라비면 Heavy로 묵직하게.</summary>
        public bool BounceWalk;
        public bool BounceHeavy;

        /// <summary>같이 걷는 목동(동료 라비만). 그림을 목동에게서 떨어진 칸 수로 맞춰, 따라오는 동안 화면에서 떨리지 않게 한다.</summary>
        public Transform Lead;
        private BrambleSong.Logic.FollowSnap followSnap;

        public void StopAction()
        {
            heldAnim = null;
            heldInstrument = BrambleSong.Logic.HeldInstrument.None;
            actionAnim = null;
            lastFrame = -1;
        }

        /// <summary>잠깐 하는 동작이 끝났다: 계속 하던 동작이 있으면 돌아간다.</summary>
        private void EndTimedAction()
        {
            if (heldAnim != null) SetAction(heldAnim, float.MaxValue);
            else StopAction();
        }

        private void SetAction(string anim, float until)
        {
            Sprite[] frames;
            if (!actionCache.TryGetValue(anim, out frames))
            {
                frames = new Sprite[2];
                for (int i = 0; i < 2; i++) frames[i] = SpriteRegistry.Frame(SpriteKey, anim, i);
                actionCache[anim] = frames;
            }
            actionAnim = anim;
            actionFrames = frames;
            actionUntil = until;
            lastFrame = -1;
        }

        private void CacheFrames()
        {
            if (cachedKey != SpriteKey)
            {
                cachedKey = SpriteKey;
                // 새 그림 라비는 그림 한 장 + 코드 튀기로 걷는다(BounceWalkRules, 12-22 사용자 결정).
                BounceWalk = BrambleSong.Logic.NewArtRules.NewLabiSpecies(SpriteKey) != null;
                for (int d = 0; d < 3; d++) { dirIdle[d] = null; dirWalk[d] = null; }
            }
            int dir = 0;
            for (int d = 1; d < 3; d++) if (FacingSuffix == Suffixes[d]) dir = d;
            // 앞·뒷모습 그림이 없으면 옆모습을 쓴다.
            if (dir != 0 && !SpriteRegistry.HasFrame(SpriteKey, WalkAnims[dir])) dir = 0;
            if (dirIdle[dir] == null)
            {
                var idle = new Sprite[2];
                var walk = new Sprite[4];
                for (int i = 0; i < 2; i++) idle[i] = SpriteRegistry.Frame(SpriteKey, IdleAnims[dir], i);
                for (int i = 0; i < 4; i++) walk[i] = SpriteRegistry.Frame(SpriteKey, WalkAnims[dir], i);
                dirIdle[dir] = idle;
                dirWalk[dir] = walk;
            }
            idleFrames = dirIdle[dir];
            walkFrames = dirWalk[dir];
            cachedSuffix = FacingSuffix;
        }

        public static Actor Create(Transform parent, string name, string spriteKey, Vector2 position, string shadowSize = "m")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var a = go.AddComponent<Actor>();
            a.SpriteKey = spriteKey;
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(go.transform, false);
            a.shadow = sh.AddComponent<SpriteRenderer>();
            a.shadow.sprite = SpriteRegistry.Get("shadow." + shadowSize);
            a.shadow.color = new Color(0, 0, 0, 0.3f);
            a.shadow.sortingOrder = -1;
            // 임시 그림자일 때는 납작하게 눌러 보이게 한다(진짜 그림자 그림은 그대로).
            if (a.shadow.sprite != null && a.shadow.sprite.name.StartsWith("placeholder:")) sh.transform.localScale = new Vector3(1f, 0.35f, 1f);
            var b = new GameObject("Body");
            b.transform.SetParent(go.transform, false);
            a.body = b.AddComponent<SpriteRenderer>();
            a.body.sprite = SpriteRegistry.Frame(spriteKey, "idle", 0);
            // 금빛 괴물은 반짝임을 붙여 한눈에 귀한 것임을 알게 한다.
            if (spriteKey.EndsWith(".variant")) BrambleSong.Art.LumiMotes.Attach(a.body); // 루미 빛 알갱이
            // 별라비(별 속성)는 몸 둘레를 도는 큰 별 반짝임(사용자 12-18 "반짝임은 별라비 쪽으로").
            BrambleSong.Art.StarLabiSparkle.Attach(a.body, BrambleSong.Logic.RabiMotionFxRules.SpeciesOf(spriteKey));
            // 이름에 맞는 동작 이펙트(걷기·공격 때만). 이펙트가 없는 종이나 목동이면 null.
            // 초반 라비는 뼈대로 움직인다(스위치 NewArtRules.LabiRigEnabled). 표에 없는 종이면 null. 아래 둘이 찾으므로 먼저 붙인다.
            a.labi = BrambleSong.Art.LabiRig.Attach(a.body, go.transform, spriteKey);
            a.motionFx = BrambleSong.Art.RabiMotionFx.Attach(a.body, BrambleSong.Logic.RabiMotionFxRules.SpeciesOf(spriteKey));
            // 목동은 뼈대로 움직인다(스위치 NewArtRules.ShepherdRigEnabled). 목동이 아니면 null. GroundBlend가 찾으므로 그보다 먼저 붙인다.
            a.rig = BrambleSong.Art.ShepherdRig.Attach(a.body, spriteKey);
            // 발 닿는 그림자와 발을 가리는 풀. 이쪽이 그림자를 맡으면 옛 타원 그림자는 끈다.
            if (BrambleSong.Art.GroundBlend.Attach(a.body, go.transform)) a.shadow.enabled = false;
            return a;
        }

        private void Update()
        {
            // 일시정지 중에는 애니메이션도 멈춘다.
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            animTime += Time.deltaTime;
            if (rig != null && rig.Active)
            {
                UpdateRig();
                return;
            }
            if (labi != null)
            {
                // 동작 그림은 따로 없다: 덮치기는 Lunge가, 나머지는 걸음이 보여 준다
                if (actionAnim != null && animTime >= actionUntil) EndTimedAction();
                labi.Tick(Time.deltaTime, Moving, FacingSuffix, FacingX < 0);
                return;
            }
            if (actionAnim != null)
            {
                if (animTime >= actionUntil) EndTimedAction();
                else
                {
                    int af = (int)(animTime * 4) % 2;
                    if (af != lastFrame)
                    {
                        body.sprite = actionFrames[af];
                        lastFrame = af;
                    }
                    body.flipX = FacingX < 0;
                    return;
                }
            }
            int frame = Moving ? (int)(animTime * WalkFps) % 4 : (int)(animTime * 2) % 2;
            // 방향이 바뀌면(옆 ↔ 앞 ↔ 뒤) 그 방향 그림으로 바꾼다.
            bool dirChanged = FacingSuffix != cachedSuffix; // 내용 비교(새 메모리 없음)
            if (frame != lastFrame || Moving != lastMoving || dirChanged)
            {
                if (idleFrames == null || cachedKey != SpriteKey || dirChanged) CacheFrames();
                body.sprite = Moving ? walkFrames[frame] : idleFrames[frame];
                lastFrame = frame;
                lastMoving = Moving;
            }
            body.flipX = FacingX < 0;
        }

        /// <summary>
        /// 뼈대로 움직이는 목동. 몸 그림(SpriteRenderer)은 그려지지 않지만, 발밑 그림자·머리 높이를 보는 코드가 있어 가장 비슷한 장으로 맞춰 둔다.
        /// 악기를 들면 보던 방향 그대로 연주하고, 다른 동작(줍기·응원) 중에는 옆모습으로 서 있는다.
        /// </summary>
        private void UpdateRig()
        {
            if (actionAnim != null && animTime >= actionUntil) EndTimedAction();
            bool playing = rig.Hold(heldInstrument, Sounding, SongBeat);
            bool acting = actionAnim != null && !playing, still = acting || playing, left = FacingX < 0;
            if (idleFrames == null || cachedKey != SpriteKey || FacingSuffix != cachedSuffix) CacheFrames();
            // 걷는 빠르기 1 = 보통 걷기(초당 8장). 살금살금은 4장이라 0.5가 된다.
            int frame = rig.Tick(Time.deltaTime, Moving && !still ? WalkFps / NormalWalkFps : 0f, acting ? "" : FacingSuffix, left);
            body.sprite = acting ? actionFrames[0] : Moving && !still ? walkFrames[frame] : idleFrames[0];
            body.flipX = left;
            lastFrame = -1; // 뼈대가 꺼지면 옛 걷기가 그림을 바로 다시 넣게 한다
        }

        /// <summary>기뻐서 두 번 뛴다(뼈대로 움직이는 라비만).</summary>
        public void Cheer() { if (labi != null) labi.Cheer(); }

        /// <summary>땅에서 떠 있는 높이(타일). 나는 라비의 머리 위 표시를 이만큼 올린다.</summary>
        public float FloatHeight { get { return labi != null ? labi.FloatHeight : 0f; } }

        private const float NormalWalkFps = 8f;

        /// <summary>
        /// 그림만 픽셀 격자(1/16 타일)에 맞춘다. 실제 위치(transform)는 그대로 두고 그림(몸·그림자) 자식만 옮긴다.
        /// 왜: 카메라는 픽셀 격자에 맞춰 움직이는데 캐릭터는 소수 위치라, 480×270 그림판에 그릴 때 둘이 따로 반올림되어
        /// 캐릭터가 배경에 대해 1픽셀씩 앞뒤로 떨렸다("움직임이 끊긴다", 2026-12-14 테스트). 그림을 격자에 맞추면 함께 움직인다.
        /// LateUpdate: 이번 프레임 이동(HabitatController.Update)이 끝난 뒤에 맞춘다.
        /// </summary>
        private void LateUpdate()
        {
            Vector3 w = transform.position;
            float drawX = Units.SnapToRender(w.x), drawY = Units.SnapToRender(w.y);
            if (Lead != null)
            {
                Vector3 lead = Lead.position;
                followSnap.Place(w.x, w.y, lead.x, lead.y, Units.RenderPixelsPerUnit, out drawX, out drawY);
            }
            // 세계 그림판(두 배 해상도) 격자에 맞춘다. 카메라(HabitatController.SnapCamera)와 같은 격자라야 떨리지 않는다.
            var offset = new Vector3(drawX - w.x, drawY - w.y, 0f);
            // 뛰기 높이(hopPixels)는 설계 픽셀(16 PPU) 단위다.
            float up = hopPixels;
            if (body != null && BounceWalk && labi == null)
            {
                // 몸 전체 튀기: 걷는 동안 장마다 높이·크기·기울기를 바꾼다. 피벗이 발밑이라 늘려도 발은 땅에 붙어 있다.
                var pose = BrambleSong.Logic.BounceWalkRules.At(Moving && actionAnim == null ? Mathf.Max(0, lastFrame) : 0, BounceHeavy);
                up += pose.Up;
                body.transform.localScale = new Vector3(pose.ScaleX, pose.ScaleY, 1f);
                // 옆모습에서만 걷는 쪽으로 살짝 기울인다(앞·뒷모습은 기울이면 쓰러지는 것처럼 보인다).
                float lean = FacingSuffix.Length == 0 ? -pose.Lean * Mathf.Sign(FacingX) : 0f;
                body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
            }
            if (rig != null) up += rig.Lift * Units.PixelsPerUnit; // 응원 뛰기: 그림자는 땅에 남는다
            if (body != null) body.transform.localPosition = offset + new Vector3(0f, Units.SnapToRender(up / Units.PixelsPerUnit), 0f);
            if (shadow != null) shadow.transform.localPosition = offset;
        }

        public void SetAlpha(float a)
        {
            var c = body.color;
            c.a = a;
            body.color = c;
        }
    }
}
