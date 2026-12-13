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
        }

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

        public void SetAlpha(float a)
        {
            var c = body.color;
            c.a = a;
            body.color = c;
        }
    }
}
