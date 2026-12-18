// 역할: 금빛 변종 괴물 둘레에 가끔 작은 반짝임(fx.sparkle.loop.0~2)을 띄워, 귀한 괴물이 한눈에 보이고 모으고 싶게 한다.
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지의 변종 동료), PenMonster·CompanionFollower(마을의 변종 괴물)가
//           변종일 때 Attach(body)를 부른다. 연출 Update는 괴물 자신(이 컴포넌트)에 있어 끝까지 돈다.
// 매 프레임 새 메모리를 쓰지 않는다: 반짝임 그림 3장은 처음에 한 번만 찾아 두고, 자식 SpriteRenderer 하나를 다시 쓴다.
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class VariantSparkle : MonoBehaviour
    {
        /// <summary>
        /// 기능 스위치. 사용자 12-18: 숨은(색 다른) 라비는 반짝임 없이 몸 색으로만 구분한다 → 꺼 둔다.
        /// 반짝임 연출은 나중에 별 속성 라비 쪽에 다시 쓸 예정이라 코드는 남긴다.
        /// const가 아니라 readonly: const false면 아래 코드가 "닿지 않는 코드" 경고가 된다.
        /// </summary>
        public static readonly bool Enabled = false;

        [SerializeField, Tooltip("반짝임 사이 쉬는 시간 최소(초)")] private float restMin = 0.7f;
        [SerializeField, Tooltip("반짝임 사이 쉬는 시간 최대(초)")] private float restMax = 1.6f;
        [SerializeField, Tooltip("반짝임 한 장의 길이(초). 3장이 한 번 반짝임")] private float frameTime = 0.11f;

        private readonly Sprite[] frames = new Sprite[3];
        private SpriteRenderer body;
        private SpriteRenderer spark;
        private float timer;
        private int frame = -1;   // -1: 쉬는 중

        /// <summary>변종 괴물의 몸 그림에 반짝임을 붙인다. 이미 붙어 있으면 그대로 둔다.</summary>
        public static void Attach(SpriteRenderer bodyRenderer)
        {
            if (!Enabled || bodyRenderer == null) return;
            var host = bodyRenderer.gameObject;
            if (host.GetComponent<VariantSparkle>() != null) return;
            host.AddComponent<VariantSparkle>().Setup(bodyRenderer);
        }

        private void Setup(SpriteRenderer bodyRenderer)
        {
            body = bodyRenderer;
            for (int i = 0; i < frames.Length; i++) frames[i] = SpriteRegistry.Frame("fx.sparkle", "loop", i);
            var go = new GameObject("VariantSparkle");
            go.transform.SetParent(transform, false);
            spark = go.AddComponent<SpriteRenderer>();
            spark.enabled = false;
            timer = Random.Range(0f, restMax);
        }

        private void Update()
        {
            if (spark == null) return;
            // 일시정지 중에는 반짝임도 멈춘다(Actor와 같은 규칙).
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            if (frame < 0)
            {
                // 새 반짝임: 몸 그림 안쪽 위의 아무 자리. 피벗이 발밑이라 높이는 0~그림 높이.
                Vector3 size = body != null && body.sprite != null ? body.sprite.bounds.size : new Vector3(1f, 1f, 0f);
                spark.transform.localPosition = new Vector3(Random.Range(-0.45f, 0.45f) * size.x, Random.Range(0.35f, 1f) * size.y, 0f);
                spark.sortingLayerID = body != null ? body.sortingLayerID : 0;
                spark.sortingOrder = (body != null ? body.sortingOrder : 0) + 1;
                spark.enabled = true;
                frame = 0;
            }
            else frame++;
            if (frame >= frames.Length)
            {
                spark.enabled = false;
                frame = -1;
                timer = Random.Range(restMin, restMax);
                return;
            }
            spark.sprite = frames[frame];
            timer = frameTime;
        }
    }
}
