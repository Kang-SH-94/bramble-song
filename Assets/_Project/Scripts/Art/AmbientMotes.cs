// 역할: 서식지에 떠다니는 작은 것을 그린다. 밤의 반딧불(천천히 떠돌며 빛이 숨 쉬듯 밝아졌다 어두워짐),
//       낮의 떨어지는 잎·꽃잎(팔랑이며 비스듬히 내려옴), 동굴 포자(천천히 떠오름). 무엇을 몇 개 띄울지는 AmbientMoteRules가 정한다.
// 붙이는 곳: 코드가 붙인다. HabitatController가 서식지를 만들 때 AddComponent로 붙이고 Begin을 부른다.
// 성능: 그림 오브젝트는 Begin에서 한 번만 만들어 계속 재사용한다(오브젝트 풀, 최대 AmbientMoteRules.MaxCount개).
//       Update에서는 위치·그림·색만 바꾸고 새 메모리를 쓰지 않는다. 그림 장은 처음에 한 번만 찾아 둔다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class AmbientMotes : MonoBehaviour
    {
        /// <summary>기능 스위치: 출시 뒤 문제가 생기면 false로 바꿔 떠다니는 것만 끈다.</summary>
        public const bool Enabled = true;

        [SerializeField, Tooltip("반딧불 떠도는 빠르기(유닛/초)")] private float fireflySpeed = 0.35f;
        [SerializeField, Tooltip("반딧불 빛이 한 번 밝아졌다 어두워지는 시간(초)")] private float fireflyPulseSeconds = 2.4f;
        [SerializeField, Tooltip("잎·꽃잎 떨어지는 빠르기(유닛/초)")] private float fallSpeed = 0.6f;
        [SerializeField, Tooltip("잎·꽃잎이 좌우로 흔들리는 폭(유닛)")] private float swayWidth = 0.5f;
        [SerializeField, Tooltip("포자 떠오르는 빠르기(유닛/초)")] private float sporeSpeed = 0.18f;
        [SerializeField, Tooltip("팔랑임 그림 한 장의 길이(초)")] private float flutterFrameTime = 0.16f;
        [SerializeField, Tooltip("그려지는 순서. 세계 그림 위, 날씨 효과(30000) 아래")] private int sortingOrder = 29000;

        private Camera cam;
        private MotePlan plan;
        private Transform root;
        private Transform[] items = new Transform[0];
        private SpriteRenderer[] renderers = new SpriteRenderer[0];
        private float[] phase = new float[0];       // 하나마다 다른 시작점(모두 같이 움직이지 않게)
        private float[] baseX = new float[0];       // 흔들림 가운데 x
        private Sprite[] frames = new Sprite[0];
        private System.Random rng;
        private float clock;

        /// <summary>서식지에 들어올 때 한 번 부른다. 같은 씨앗이면 같은 자리에서 시작한다(버그 재현용).</summary>
        public void Begin(HabitatId habitat, TimeSlot time, Weather weather, Camera worldCamera, int seed)
        {
            cam = worldCamera;
            rng = new System.Random(seed);
            plan = Enabled ? AmbientMoteRules.For(habitat, time, weather) : new MotePlan();
            if (plan.Count <= 0 || plan.SpriteKey == null) return;
            bool flutter = plan.Kind == MoteKind.Leaf || plan.Kind == MoteKind.Petal;
            frames = new Sprite[flutter ? 4 : 1];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = flutter ? SpriteRegistry.Frame(plan.SpriteKey, "fall", i) : SpriteRegistry.Get(plan.SpriteKey);

            // 왜 전용 부모: 이 컴포넌트는 서식지 오브젝트에 바로 붙는다. 그 자식은 바닥·괴물이라, 우리 그림은 "Motes" 아래에만 둔다.
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            root = go.transform;
            items = new Transform[plan.Count];
            renderers = new SpriteRenderer[plan.Count];
            phase = new float[plan.Count];
            baseX = new float[plan.Count];
            var area = Area();
            for (int i = 0; i < plan.Count; i++)
            {
                var m = new GameObject(plan.SpriteKey);
                m.transform.SetParent(root, false);
                var sr = m.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sortingOrder = sortingOrder;
                items[i] = m.transform;
                renderers[i] = sr;
                phase[i] = (float)rng.NextDouble() * 10f;
                var p = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, area.yMin + (float)rng.NextDouble() * area.height, 0f);
                baseX[i] = p.x;
                items[i].position = p;
            }
        }

        private Rect Area()
        {
            if (cam == null) return new Rect(-16, -9, 32, 18);
            float h = cam.orthographicSize * 2f + 1f, w = h * cam.aspect + 1f;
            var c = cam.transform.position;
            return new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
        }

        private void Update()
        {
            if (items.Length == 0) return;
            // 일시정지 중에는 멈춘다(다른 연출과 같은 규칙).
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            float dt = Time.deltaTime;
            clock += dt;
            var area = Area();
            for (int i = 0; i < items.Length; i++)
            {
                var p = items[i].position;
                float t = clock + phase[i];
                switch (plan.Kind)
                {
                    case MoteKind.Firefly:
                        // 원을 그리듯 느리게 떠돈다. 하나마다 방향 주기가 달라 무리 지어 움직이지 않는다.
                        p.x += Mathf.Cos(t * 0.7f + i) * fireflySpeed * dt;
                        p.y += Mathf.Sin(t * 0.9f + i * 1.7f) * fireflySpeed * 0.7f * dt;
                        // 빛이 숨 쉬듯 밝아졌다 어두워진다. 완전히 꺼지지는 않는다(깜빡임 금지, 작업 규칙 10번).
                        float glow = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f / fireflyPulseSeconds);
                        renderers[i].color = new Color(1f, 1f, 1f, glow);
                        break;
                    case MoteKind.Spore:
                        p.y += sporeSpeed * dt;
                        p.x += Mathf.Sin(t * 0.8f) * 0.1f * dt;
                        renderers[i].color = new Color(1f, 1f, 1f, 0.6f + 0.3f * Mathf.Sin(t * 1.3f));
                        if (p.y > area.yMax) { p.y = area.yMin; p.x = area.xMin + (float)rng.NextDouble() * area.width; }
                        break;
                    default:
                        // 잎·꽃잎: 비스듬히 떨어지며 좌우로 흔들리고, 흔들림에 맞춰 팔랑이는 그림을 바꾼다.
                        p.y -= fallSpeed * dt;
                        baseX[i] += fallSpeed * 0.35f * dt;      // 바람에 오른쪽으로 조금 밀린다
                        p.x = baseX[i] + Mathf.Sin(t * 1.6f) * swayWidth;
                        renderers[i].sprite = frames[(int)(t / flutterFrameTime) % frames.Length];
                        if (p.y < area.yMin)
                        {
                            p.y = area.yMax;
                            baseX[i] = area.xMin + (float)rng.NextDouble() * area.width;
                            p.x = baseX[i];
                        }
                        break;
                }
                // 화면 밖으로 나가면 반대쪽에서 들어온다(카메라가 움직여도 늘 화면 안에 있게).
                if (p.x < area.xMin) { p.x += area.width; baseX[i] += area.width; }
                else if (p.x > area.xMax) { p.x -= area.width; baseX[i] -= area.width; }
                if (p.y < area.yMin) p.y += area.height;
                else if (p.y > area.yMax) p.y -= area.height;
                items[i].position = p;
            }
        }
    }
}
