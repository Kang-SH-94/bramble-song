// 역할: 캐릭터(목동·이웃·라비)를 땅과 이어 준다 — 발 닿는 그림자, 발을 살짝 가리는 풀, 걸을 때 풀잎·먼지, 뒤집어도 왼쪽 위에서 오는 햇빛.
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지)와 PenMonster·CompanionFollower·VillageWalker·NeighborIdle(마을)이 Attach를 부른다.
// 왜: 맵과 캐릭터를 합치면 스티커를 붙인 것 같다는 지적(12-25)과 그 뒤 확정한 시안. 스위치는 NewArtRules.BlendEnabled.
// 성능: 그림 조각은 모두 캐릭터와 같은 묶음 한 장이고, 풀·먼지 칸은 처음에 한 번 만들어 다시 쓴다. 풀 자리는 발이 움직였을 때만 다시 정한다.
// 풀과 먼지는 땅에 붙어 있어야 해서 캐릭터의 자식이 아니라 따로 만든 부모("GroundBlend") 아래에 두고, 캐릭터가 없어지면 같이 지운다.
using System.Collections.Generic;
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong.Art
{
    // Actor가 LateUpdate에서 몸 그림을 픽셀 격자에 맞춘 다음에 따라가야 한 프레임 늦지 않는다.
    [DefaultExecutionOrder(100)]
    public sealed class GroundBlend : MonoBehaviour
    {
        // 정렬 순서: 그림자 < 발 뒤 풀 < 서 있는 것(0). 발 앞 풀은 0에서 정렬 자리만 몸 바로 앞으로 둔다.
        private const int ShadowOrder = -2, BackOrder = -1, PuffOrder = 1;
        private const int PuffCount = 6;

        [SerializeField, Tooltip("이만큼(타일) 걸을 때마다 풀잎이나 먼지가 한 번 난다")] private float stepLength = 0.75f;
        [SerializeField, Tooltip("풀잎·먼지가 사라지기까지 걸리는 초")] private float puffSeconds = 0.6f;
        [SerializeField, Tooltip("1칸 떠오를 때 그림자가 옅어지는 정도")] private float liftFade = 1.6f;

        /// <summary>그림 한 장에 딸린 것: 왼쪽 보기용 그림, 발밑 그림자.</summary>
        private sealed class Look
        {
            public Sprite Left, Shadow;
            public float ShadowScale;
        }

        private struct Puff
        {
            public SpriteRenderer Renderer;
            public Vector2 Pos, Speed;
            public float Age, Spin;
            public bool Leaf;
        }

        /// <summary>지금 화면(서식지·마을)의 발밑 땅. 캐릭터를 만들기 전에 화면이 넣는다. null이면 그림자만 그린다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static FootGroundMap Ground { get; set; }
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<Sprite, Look> looks = new Dictionary<Sprite, Look>();
        // 발 앞 풀 그림: 몸 가운데 높이(1/8칸 단위)마다 기준점만 다른 그림을 한 번씩 만든다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<int, Sprite[]> blades = new Dictionary<int, Sprite[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Ground = null;
            looks.Clear();
            blades.Clear();
        }

        private SpriteRenderer body;
        private Transform foot;
        private IRigBody rig; // 목동·라비는 뼈대가 대신 그린다(몸 그림은 그리기가 꺼져 isVisible이 늘 false)
        private FootGroundMap ground;
        private Transform holder;
        private SpriteRenderer shadow;
        private readonly SpriteRenderer[] front = new SpriteRenderer[FootGrassRules.MaxBlades];
        private readonly SpriteRenderer[] back = new SpriteRenderer[FootGrassRules.MaxBlades];
        private readonly GrassBlade[] buffer = new GrassBlade[FootGrassRules.MaxBlades];
        private readonly Puff[] puffs = new Puff[PuffCount];
        private readonly Sprite[] leaves = new Sprite[2], dusts = new Sprite[3];
        private int nextPuff, livePuffs, puffSeed;

        private Sprite baseSprite, leftShown;  // 주인이 넣은 그림과, 우리가 대신 넣은 왼쪽 보기 그림
        private Look look;
        private Vector2 grassAt = new Vector2(float.NaN, 0);
        private float grassAlpha = -1f, walked;
        private int grassBucket = -1;
        private Vector2 lastFoot;

        /// <summary>
        /// 몸 그림에 붙인다. foot은 땅에 닿은 자리(뛰어도 그대로인 오브젝트). 이미 붙었거나 스위치가 꺼졌거나 그림 묶음이 없으면 아무것도 하지 않는다.
        /// 돌려주는 값: 발밑 그림자를 이 컴포넌트가 맡았으면 true(옛 타원 그림자를 끈다).
        /// </summary>
        public static bool Attach(SpriteRenderer body, Transform foot)
        {
            if (!NewArtRules.BlendEnabled || body == null) return false;
            if (body.GetComponent<GroundBlend>() != null) return true;
            if (NewArtSprites.Find(NewArtRules.BlendShadowPrefix + "any") == null) return false;
            body.gameObject.AddComponent<GroundBlend>().Setup(body, foot);
            return true;
        }

        private void Setup(SpriteRenderer bodyRenderer, Transform footTransform)
        {
            body = bodyRenderer;
            foot = footTransform;
            rig = body.GetComponent<IRigBody>(); // 뼈대를 먼저 붙인다(Actor.Create·VillageWalker·PenMonster·CompanionFollower)
            ground = Ground;
            holder = new GameObject("GroundBlend").transform;
            holder.SetParent(foot.parent, false);
            shadow = Make("Shadow", ShadowOrder);
            lastFoot = foot.position;
            if (ground == null) return;
            var tint = new Color(ground.TintR, ground.TintG, ground.TintB);
            for (int i = 0; i < front.Length; i++)
            {
                front[i] = Make("Front", 0);
                back[i] = Make("Back", BackOrder);
                front[i].color = back[i].color = tint;
            }
            for (int i = 0; i < puffs.Length; i++) puffs[i].Renderer = Make("Puff", PuffOrder);
            for (int i = 0; i < leaves.Length; i++) leaves[i] = NewArtSprites.Find("blend.leaf." + i);
            for (int i = 0; i < dusts.Length; i++) dusts[i] = NewArtSprites.Find("blend.dust." + i);
        }

        private SpriteRenderer Make(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.enabled = false;
            return sr;
        }

        // 캐릭터를 잠시 끄면 그림자·풀도 숨긴다. 부모(화면)가 꺼지는 도중일 수 있어 오브젝트를 끄지 않고 그림만 끈다. 다시 켜지면 LateUpdate가 새로 놓는다.
        private void OnDisable()
        {
            if (shadow != null) shadow.enabled = false;
            for (int i = 0; i < front.Length; i++)
            {
                if (front[i] != null) front[i].enabled = false;
                if (back[i] != null) back[i].enabled = false;
            }
            for (int i = 0; i < puffs.Length; i++) if (puffs[i].Renderer != null) puffs[i].Renderer.enabled = false;
            livePuffs = 0;
            grassAlpha = -1f;
        }

        private void OnDestroy() { if (holder != null) Destroy(holder.gameObject); }

        private void LateUpdate()
        {
            if (body == null || holder == null) return;
            FixLight();
            Vector2 at = foot.position;
            Vector3 drawn = body.transform.position;
            // 서식지 몸 그림은 픽셀 격자에 맞춰 움직이고 뛰면 떠오른다. 그림자는 몸과 같은 가로 자리, 땅 높이에 둔다.
            bool separate = body.transform != foot;
            float groundY = separate ? Units.SnapToRender(at.y) : at.y;
            float lift = Mathf.Max(0f, drawn.y - groundY) + (rig != null && rig.Active ? rig.FloatHeight : 0f);
            bool show = body.enabled && baseSprite != null && body.color.a > 0.01f;

            shadow.enabled = show;
            if (show)
            {
                float size = foot.localScale.x; // 새끼는 오브젝트 배율로 작아진다: 그림자도 같이 줄인다
                shadow.sprite = look.Shadow;
                shadow.flipX = body.flipX;
                // 햇빛이 왼쪽 위에서 오니 그림자는 오른쪽 아래로 조금 비킨다. 그림자 그림은 발 줄이 가운데다.
                float half = look.Shadow.bounds.size.y * 0.5f * size;
                shadow.transform.position = new Vector3(drawn.x + 3f / Units.HiResArtPixelsPerUnit, groundY - half - 1f / Units.HiResArtPixelsPerUnit, 0f);
                float shrink = size * (1f - Mathf.Min(0.3f, lift * 0.5f));
                shadow.transform.localScale = new Vector3(look.ShadowScale * shrink, shrink, 1f);
                shadow.color = new Color(1f, 1f, 1f, body.color.a * Mathf.Clamp01(1f - lift * liftFade));
            }
            if (ground == null) return;
            UpdateGrass(show, new Vector2(drawn.x, groundY));
            UpdatePuffs(show, at);
        }

        /// <summary>왼쪽을 볼 때(뒤집힘)는 빛을 반대로 그려 둔 그림으로 바꿔, 뒤집힌 뒤에도 빛이 왼쪽 위에서 오게 한다.</summary>
        private void FixLight()
        {
            var now = body.sprite;
            if (now != leftShown || leftShown == null)
            {
                if (now != baseSprite) look = now != null ? LookOf(now) : null;
                baseSprite = now;
            }
            if (look == null) return;
            leftShown = body.flipX ? look.Left : null;
            var want = leftShown != null ? leftShown : baseSprite;
            if (now != want) body.sprite = want;
        }

        private static Look LookOf(Sprite s)
        {
            Look l;
            if (looks.TryGetValue(s, out l)) return l;
            // 그림마다 처음 한 번만: 이름으로 딸린 그림을 찾는다.
            l = new Look { Left = NewArtSprites.Find(s.name + NewArtRules.LeftLightSuffix), Shadow = NewArtSprites.Find(NewArtRules.BlendShadowPrefix + s.name), ShadowScale = 1f };
            // 이웃은 숨쉬는 동안 발이 그대로라 첫 장 그림자를 같이 쓴다.
            if (l.Shadow == null && s.name.StartsWith(NewArtRules.NeighborPrefix))
                l.Shadow = NewArtSprites.Find(NewArtRules.BlendShadowPrefix + s.name.Substring(0, s.name.Length - 1) + "0");
            if (l.Shadow == null)
            {
                // 아직 옛 그림인 라비: 둥근 그림자를 몸 폭에 맞춘다(그림자 그림 안의 타원은 전체 폭의 3/4쯤).
                l.Shadow = NewArtSprites.Find(NewArtRules.BlendShadowPrefix + "any");
                l.ShadowScale = Mathf.Clamp(s.bounds.size.x / l.Shadow.bounds.size.x, 0.5f, 3f);
            }
            looks[s] = l;
            return l;
        }

        private void UpdateGrass(bool show, Vector2 at)
        {
            float alpha = show ? body.color.a : 0f;
            // 발 앞 풀은 몸과 같은 방식(발밑 또는 그림 가운데)으로 견줬을 때 바로 앞에 오도록 기준점을 올린다.
            int bucket = 0;
            if (show && body.spriteSortPoint == SpriteSortPoint.Center) bucket = Mathf.Max(0, Mathf.FloorToInt(baseSprite.bounds.size.y * 0.5f * 8f * foot.localScale.y));
            if (at == grassAt && alpha == grassAlpha && bucket == grassBucket) return;
            grassAt = at; grassAlpha = alpha; grassBucket = bucket;
            float half = show ? FootGrassRules.HalfWidth(baseSprite.bounds.size.x * foot.localScale.x) : 0f;
            Place(front, show ? FootGrassRules.Fill(ground, at.x, at.y, half, true, buffer) : 0, alpha, bucket);
            Place(back, show ? FootGrassRules.Fill(ground, at.x, at.y, half, false, buffer) : 0, alpha, 0);
        }

        private void Place(SpriteRenderer[] pool, int count, float alpha, int bucket)
        {
            var sprites = BladesFor(bucket);
            for (int i = 0; i < pool.Length; i++)
            {
                var sr = pool[i];
                if (sr.enabled != i < count) sr.enabled = i < count;
                if (i >= count) continue;
                var b = buffer[i];
                sr.sprite = sprites[b.Variant * FootGrassRules.Sizes + b.Size];
                sr.transform.position = new Vector3(Units.SnapToRender(b.X), Units.SnapToRender(b.Y) + bucket / 8f, 0f);
                var c = sr.color;
                c.a = b.Alpha * alpha;
                sr.color = c;
            }
        }

        private static Sprite[] BladesFor(int bucket)
        {
            Sprite[] set;
            if (blades.TryGetValue(bucket, out set)) return set;
            set = new Sprite[FootGrassRules.Variants * FootGrassRules.Sizes];
            for (int v = 0; v < FootGrassRules.Variants; v++)
                for (int s = 0; s < FootGrassRules.Sizes; s++)
                    set[v * FootGrassRules.Sizes + s] = Raised(NewArtSprites.Find("blend.blade." + v + "." + s), bucket / 8f);
            blades[bucket] = set;
            return set;
        }

        /// <summary>기준점을 밑동에서 up(타일)만큼 위로 올린 같은 그림. 가운데 높이로 견주는 서식지에서 앞뒤 순서를 맞출 때 쓴다.</summary>
        public static Sprite Raised(Sprite s, float up)
        {
            if (s == null || up == 0f) return s;
            var r = s.rect;
            return Sprite.Create(s.texture, r, new Vector2(0.5f, up * s.pixelsPerUnit / r.height), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void UpdatePuffs(bool show, Vector2 at)
        {
            float moved = (at - lastFoot).magnitude;
            Vector2 dir = moved > 0f ? (at - lastFoot) / moved : Vector2.zero;
            lastFoot = at;
            // 한 프레임에 한 칸 넘게 옮겨졌으면 걸은 게 아니라 자리를 바꾼 것이다.
            walked = show && moved < 1f ? walked + moved : 0f;
            if (walked >= stepLength)
            {
                walked = 0f;
                var g = ground.At(at.x, at.y);
                if (g != FootGround.None && (rig != null && rig.Active ? rig.DrawnBy.isVisible : body.isVisible)) for (int i = 0; i < 2; i++) Spawn(at, dir, g == FootGround.Grass);
            }
            if (livePuffs == 0 || (GameRoot.Instance != null && GameRoot.Instance.FocusPaused)) return;
            float dt = Time.deltaTime;
            livePuffs = 0;
            for (int i = 0; i < puffs.Length; i++)
            {
                if (!puffs[i].Renderer.enabled) continue;
                puffs[i].Age += dt;
                float k = puffs[i].Age / puffSeconds;
                if (k >= 1f) { puffs[i].Renderer.enabled = false; continue; }
                livePuffs++;
                puffs[i].Pos += puffs[i].Speed * dt;
                if (puffs[i].Leaf) puffs[i].Speed.y -= 1.7f * dt; // 풀잎은 떠올랐다가 내려앉는다
                else puffs[i].Renderer.sprite = dusts[Mathf.Min(dusts.Length - 1, (int)(k * dusts.Length))]; // 먼지는 퍼지며 옅어진다
                var t = puffs[i].Renderer.transform;
                t.position = new Vector3(Units.SnapToRender(puffs[i].Pos.x), Units.SnapToRender(puffs[i].Pos.y), 0f);
                if (puffs[i].Leaf) t.localRotation = Quaternion.Euler(0f, 0f, puffs[i].Spin + puffs[i].Age * 170f);
                var c = puffs[i].Renderer.color;
                c.a = 1f - k;
                puffs[i].Renderer.color = c;
            }
        }

        private void Spawn(Vector2 at, Vector2 dir, bool leaf)
        {
            int n = puffSeed++;
            float a = (float)FootGrassRules.Hash(n, 0, 31), b = (float)FootGrassRules.Hash(n, 0, 32);
            var sr = puffs[nextPuff].Renderer;
            puffs[nextPuff].Leaf = leaf;
            puffs[nextPuff].Age = 0f;
            puffs[nextPuff].Spin = a * 360f;
            puffs[nextPuff].Pos = at + new Vector2(-dir.x * 0.12f + (a - 0.5f) * 0.25f, 0.02f);
            puffs[nextPuff].Speed = new Vector2(-dir.x * 0.2f + (b - 0.5f) * 0.4f, leaf ? 0.55f + a * 0.4f : 0.14f);
            sr.sprite = leaf ? leaves[n % leaves.Length] : dusts[0];
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.position = puffs[nextPuff].Pos;
            sr.color = leaf ? new Color(ground.TintR, ground.TintG, ground.TintB) : Color.white;
            sr.enabled = true;
            livePuffs++;
            nextPuff = (nextPuff + 1) % puffs.Length;
        }
    }
}
