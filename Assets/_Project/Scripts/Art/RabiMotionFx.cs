// 역할: 라비가 걸을 때·공격할 때만 이름에 맞는 작은 이펙트(바람 줄, 그림자 연기, 반딧불, 번개 불꽃 등)를 낸다.
//       가만히 있을 때는 아무것도 내지 않는다(사용자 요청: 상시로 두지 말고 특정 동작에서만).
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지 라비), PenMonster·CompanionFollower(마을 라비)가 Attach(body, 종)를 부른다.
//           공격은 Actor.PlayAction("attack")이 Burst()를 부른다. 걷기는 몸이 움직였는지로 스스로 안다.
// 성능: 조각 6개(자식 SpriteRenderer)를 처음에 만들어 다시 쓴다(오브젝트 풀). 매 프레임 새 메모리를 쓰지 않는다.
//       몸이 화면 밖이면(isVisible=false) 새 조각을 내지 않는다. 이펙트가 없는 종은 컴포넌트를 붙이지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class RabiMotionFx : MonoBehaviour
    {
        /// <summary>기능 스위치: 출시 뒤 문제가 생기면 false로 바꿔 동작 이펙트만 끈다.</summary>
        public const bool Enabled = true;

        [SerializeField, Tooltip("이 빠르기(타일/초)보다 빨리 움직이면 걷는 중으로 본다")] private float walkSpeedThreshold = 0.3f;
        [SerializeField, Tooltip("조각의 투명도(1이면 불투명). 은은하게 두어 눈이 피로하지 않게")] private float alpha = 0.85f;

        private struct Piece
        {
            public SpriteRenderer Renderer;
            public Vector2 Pos, Vel;
            public float Age, Life;
            public Sprite[] Frames;
            public bool Alive;
        }

        private readonly Piece[] pieces = new Piece[RabiMotionFxRules.PoolSize];
        private SpriteRenderer body;
        private Transform root;
        private MotionFxStyle walkStyle, attackStyle;
        private Sprite[] walkFrames, attackFrames;
        private Vector3 lastPos;
        private float spawnTimer;
        private uint rng = 2463534242u;

        /// <summary>종에 맞는 이펙트가 있으면 붙인다. 이미 붙어 있으면 그대로 둔다. 붙였으면 그 컴포넌트, 아니면 null.</summary>
        public static RabiMotionFx Attach(SpriteRenderer bodyRenderer, string speciesId)
        {
            if (!Enabled || bodyRenderer == null || speciesId == null) return null;
            var walk = RabiMotionFxRules.For(speciesId, RabiMotion.Walk);
            var attack = RabiMotionFxRules.For(speciesId, RabiMotion.Attack);
            if (walk.Kind == MotionFxKind.None && attack.Kind == MotionFxKind.None) return null;
            var existing = bodyRenderer.GetComponent<RabiMotionFx>();
            if (existing != null) return existing;
            var fx = bodyRenderer.gameObject.AddComponent<RabiMotionFx>();
            fx.Setup(bodyRenderer, walk, attack, (uint)speciesId.GetHashCode());
            return fx;
        }

        private void Setup(SpriteRenderer bodyRenderer, MotionFxStyle walk, MotionFxStyle attack, uint seed)
        {
            body = bodyRenderer;
            walkStyle = walk; attackStyle = attack;
            walkFrames = LoadFrames(walk.Kind);
            attackFrames = LoadFrames(attack.Kind);
            rng ^= seed | 1u;
            // 조각은 몸을 따라가지 않고 그 자리에 남아야 해서(바람 줄이 뒤로 흐르게), 몸의 자식이 아닌 전용 부모 아래 둔다.
            // 이 부모는 라비가 사라질 때 같이 지운다(OnDestroy). 남의 자식은 건드리지 않는다(작업 규칙 2번).
            var go = new GameObject("RabiMotionFx");
            go.transform.SetParent(transform.parent != null ? transform.parent.parent : null, false);
            root = go.transform;
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = new GameObject("Piece");
                p.transform.SetParent(root, false);
                pieces[i].Renderer = p.AddComponent<SpriteRenderer>();
                pieces[i].Renderer.enabled = false;
                pieces[i].Renderer.color = new Color(1f, 1f, 1f, alpha);
            }
            rig = body.GetComponent<IRigBody>();
            lastPos = transform.position;
        }

        private IRigBody rig; // 뼈대로 그리는 라비는 몸 그림의 isVisible이 늘 false라 뼈대에 묻는다
        private bool OnScreen { get { return rig != null && rig.Active ? rig.DrawnBy.isVisible : body.isVisible; } }

        private static Sprite[] LoadFrames(MotionFxKind kind)
        {
            var key = RabiMotionFxRules.SpriteKey(kind);
            if (key == null) return null;
            var f = new Sprite[3];
            for (int i = 0; i < 3; i++) f[i] = SpriteRegistry.Frame(key, "loop", i);
            return f;
        }

        /// <summary>공격(덮치기) 순간에 한 번 부른다: 앞쪽에 조각 몇 개가 튄다.</summary>
        public void Burst()
        {
            if (attackStyle.Kind == MotionFxKind.None || body == null || !OnScreen) return;
            for (int i = 0; i < attackStyle.Burst; i++) Spawn(attackStyle, attackFrames);
        }

        private void Update()
        {
            if (body == null) return;
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            float speed = dt > 0f ? (pos - lastPos).magnitude / dt : 0f;
            lastPos = pos;

            // 걷는 중이고 화면 안이면 일정한 사이로 하나씩 낸다. 가만히 있으면 내지 않는다.
            if (walkStyle.Kind != MotionFxKind.None && speed > walkSpeedThreshold && OnScreen)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    spawnTimer = walkStyle.Interval;
                    Spawn(walkStyle, walkFrames);
                }
            }
            else spawnTimer = 0f;

            for (int i = 0; i < pieces.Length; i++)
            {
                if (!pieces[i].Alive) continue;
                pieces[i].Age += dt;
                if (pieces[i].Age >= pieces[i].Life)
                {
                    pieces[i].Alive = false;
                    pieces[i].Renderer.enabled = false;
                    continue;
                }
                pieces[i].Pos += pieces[i].Vel * dt;
                // 픽셀 격자에 맞춰 놓아 떨려 보이지 않게 한다(16 PPU).
                pieces[i].Renderer.transform.position = new Vector3(Units.SnapToRender(pieces[i].Pos.x), Units.SnapToRender(pieces[i].Pos.y), 0f);
                int f = Mathf.Min(2, (int)(pieces[i].Age / pieces[i].Life * 3f));
                pieces[i].Renderer.sprite = pieces[i].Frames[f];
            }
        }

        private void Spawn(MotionFxStyle style, Sprite[] frames)
        {
            if (frames == null) return;
            int slot = -1;
            for (int i = 0; i < pieces.Length; i++) if (!pieces[i].Alive) { slot = i; break; }
            if (slot < 0) return;   // 풀이 다 찼으면 이번 조각은 건너뛴다(새로 만들지 않는다)
            float dir = body.flipX ? -1f : 1f;   // 그림은 오른쪽을 보고 그렸다
            float height = body.sprite != null ? body.sprite.bounds.size.y : 1f;
            Vector3 b = body.transform.position;
            var p = pieces[slot];
            p.Pos = new Vector2(b.x + dir * style.OffsetForward + (Rand() - 0.5f) * style.Spread,
                                b.y + height * style.OffsetUpRatio + (Rand() - 0.5f) * style.Spread);
            p.Vel = new Vector2(dir * style.VelForward * (0.7f + 0.6f * Rand()), style.VelUp * (0.7f + 0.6f * Rand()));
            if (style.Burst > 1) p.Vel += new Vector2((Rand() - 0.5f) * 1.6f, (Rand() - 0.5f) * 1.2f);
            p.Age = 0f; p.Life = style.Life; p.Frames = frames; p.Alive = true;
            p.Renderer.flipX = dir < 0f;
            p.Renderer.sortingLayerID = body.sortingLayerID;
            p.Renderer.sortingOrder = body.sortingOrder + (style.Behind ? -1 : 1);
            p.Renderer.sprite = frames[0];
            p.Renderer.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
            p.Renderer.enabled = true;
            pieces[slot] = p;
        }

        /// <summary>0~1 난수. UnityEngine.Random을 쓰지 않아 다른 무작위 흐름(맵 씨앗)을 건드리지 않는다.</summary>
        private float Rand()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }
    }
}
