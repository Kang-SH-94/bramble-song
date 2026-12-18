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
        /// <summary>걷기 프레임 속도(초당). 걸음 빠르기와 맞춘다 (작업 규칙 10번).</summary>
        public float WalkFps = 8;

        private SpriteRenderer body;
        private BrambleSong.Art.RabiMotionFx motionFx;
        private SpriteRenderer shadow;
        private float animTime;
        private int lastFrame = -1;
        private bool lastMoving;

        public SpriteRenderer Body { get { return body; } }

        // 프레임 그림은 한 번만 찾아 둔다(작업 규칙 1번: 매 프레임 새 메모리 금지).
        private Sprite[] idleFrames;
        private Sprite[] walkFrames;
        private string cachedKey;

        // 동작 그림: 목동의 연주·줍기·응원("act.flute" → "player.act.flute.0~1"), 괴물의 공격("attack" → "monster.boar.attack.0~1").
        private string actionAnim;
        private float actionUntil;
        private Sprite[] actionFrames;
        private readonly System.Collections.Generic.Dictionary<string, Sprite[]> actionCache = new System.Collections.Generic.Dictionary<string, Sprite[]>();

        /// <summary>동작을 계속 보여 준다(연주하는 동안). StopAction으로 끝낸다.</summary>
        public void HoldAction(string anim)
        {
            SetAction(anim, float.MaxValue);
        }

        /// <summary>동작을 잠깐 보여 준다(줍기, 응원).</summary>
        public void PlayAction(string anim, float seconds)
        {
            SetAction(anim, animTime + seconds);
            // 덮치기 순간에 이름에 맞는 이펙트를 한 번 튀긴다(폭풍매 번개 불꽃 등).
            if (anim == "attack" && motionFx != null) motionFx.Burst();
        }

        /// <summary>
        /// 그림만 이만큼(픽셀) 위로 띄운다. 그림자는 땅에 그대로 두어 "뛰어올랐다"로 읽히게 한다(달래기 몸짓 등).
        /// 0이면 제자리. 픽셀 격자에 맞춰 반올림한다.
        /// </summary>
        public void Hop(float pixels)
        {
            hopPixels = Mathf.Max(0, Mathf.Round(pixels));
        }

        private float hopPixels;

        public void StopAction()
        {
            actionAnim = null;
            lastFrame = -1;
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
            cachedKey = SpriteKey;
            idleFrames = new Sprite[2];
            walkFrames = new Sprite[4];
            for (int i = 0; i < 2; i++) idleFrames[i] = SpriteRegistry.Frame(SpriteKey, "idle", i);
            for (int i = 0; i < 4; i++) walkFrames[i] = SpriteRegistry.Frame(SpriteKey, "walk", i);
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
            a.motionFx = BrambleSong.Art.RabiMotionFx.Attach(a.body, BrambleSong.Logic.RabiMotionFxRules.SpeciesOf(spriteKey));
            return a;
        }

        private void Update()
        {
            // 일시정지 중에는 애니메이션도 멈춘다.
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            animTime += Time.deltaTime;
            if (actionAnim != null)
            {
                if (animTime >= actionUntil) StopAction();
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
            if (frame != lastFrame || Moving != lastMoving)
            {
                if (idleFrames == null || cachedKey != SpriteKey) CacheFrames();
                body.sprite = Moving ? walkFrames[frame] : idleFrames[frame];
                lastFrame = frame;
                lastMoving = Moving;
            }
            body.flipX = FacingX < 0;
        }

        /// <summary>
        /// 그림만 픽셀 격자(1/16 타일)에 맞춘다. 실제 위치(transform)는 그대로 두고 그림(몸·그림자) 자식만 옮긴다.
        /// 왜: 카메라는 픽셀 격자에 맞춰 움직이는데 캐릭터는 소수 위치라, 480×270 그림판에 그릴 때 둘이 따로 반올림되어
        /// 캐릭터가 배경에 대해 1픽셀씩 앞뒤로 떨렸다("움직임이 끊긴다", 2026-12-14 테스트). 그림을 격자에 맞추면 함께 움직인다.
        /// LateUpdate: 이번 프레임 이동(HabitatController.Update)이 끝난 뒤에 맞춘다.
        /// </summary>
        private void LateUpdate()
        {
            Vector3 w = transform.position;
            // 세계 그림판(두 배 해상도) 격자에 맞춘다. 카메라(HabitatController.SnapCamera)와 같은 격자라야 떨리지 않는다.
            var offset = new Vector3(Units.SnapToRender(w.x) - w.x, Units.SnapToRender(w.y) - w.y, 0f);
            // 뛰기 높이(hopPixels)는 설계 픽셀(16 PPU) 단위다.
            if (body != null) body.transform.localPosition = offset + new Vector3(0f, hopPixels / Units.PixelsPerUnit, 0f);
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
