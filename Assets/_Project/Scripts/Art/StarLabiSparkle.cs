// 역할: 별라비(별 속성 라비) 몸 둘레에 큰 네 갈래 별 7개를 천천히 돌리며 엇갈려 반짝이게 한다(별라비 표시).
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지 라비·동료), PenMonster·CompanionFollower(마을)가 Attach(body, 종 Id)를 부른다.
//           연출 Update는 라비 자신(이 컴포넌트)에 있어 끝까지 돈다(작업 규칙: 연출은 꺼지지 않는 곳에).
// 왜: 사용자 12-18 "반짝임은 별라비 쪽, 훨씬 크게". 루미(색 다른 변종)는 반짝임을 쓰지 않는다.
// 매 프레임 새 메모리를 쓰지 않는다: 별 그림 3장·자식 SpriteRenderer 7개를 처음에 한 번 만들고 다시 쓴다.
// 자식은 자기가 만든 전용 부모("StarSparkle") 아래에만 둔다(작업 규칙: 남의 자식을 건드리지 않게).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class StarLabiSparkle : MonoBehaviour
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 별라비도 반짝이지 않는다.</summary>
        public static readonly bool Enabled = true;

        [SerializeField, Tooltip("별 색(흰 금빛). 알파는 반짝임 밝기로 바뀐다")] private Color starColor = new Color(1f, 0.97f, 0.85f, 1f);

        private readonly Sprite[] frames = new Sprite[StarSparkleRules.Sizes];
        private readonly SpriteRenderer[] stars = new SpriteRenderer[StarSparkleRules.Count];
        private SpriteRenderer body;
        private Transform holder;
        private float clock;

        /// <summary>별라비면 몸 그림에 반짝임을 붙인다. 이미 붙어 있거나 별라비가 아니면 그대로 둔다.</summary>
        public static void Attach(SpriteRenderer bodyRenderer, string speciesId)
        {
            if (!Enabled || bodyRenderer == null || speciesId == null) return;
            if (ElementRules.ElementOf(speciesId) != LabiElement.Star) return;
            var host = bodyRenderer.gameObject;
            if (host.GetComponent<StarLabiSparkle>() != null) return;
            host.AddComponent<StarLabiSparkle>().Setup(bodyRenderer);
        }

        private void Setup(SpriteRenderer bodyRenderer)
        {
            body = bodyRenderer;
            for (int i = 0; i < frames.Length; i++) frames[i] = SpriteRegistry.Frame("fx.star4", "loop", i);
            holder = new GameObject("StarSparkle").transform;
            holder.SetParent(transform, false);
            for (int i = 0; i < stars.Length; i++)
            {
                var go = new GameObject("Star");
                go.transform.SetParent(holder, false);
                stars[i] = go.AddComponent<SpriteRenderer>();
            }
            // 라비마다 시작 시각을 달리해 여러 마리가 한꺼번에 같이 반짝이지 않게 한다.
            clock = Random.Range(0f, (float)StarSparkleRules.OrbitSeconds);
        }

        private void LateUpdate()
        {
            if (holder == null) return;
            // 일시정지 중에는 멈춘다(Actor와 같은 규칙).
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            clock += Time.deltaTime;
            bool show = body != null && body.enabled && body.sprite != null;
            Vector3 size = show ? body.sprite.bounds.size : Vector3.one;
            // 몸 그림의 가운데(피벗이 발밑이라 높이의 절반).
            float cx = 0f, cy = size.y * 0.5f;
            for (int i = 0; i < stars.Length; i++)
            {
                var s = stars[i];
                s.enabled = show;
                if (!show) continue;
                double ox, oy;
                StarSparkleRules.Offset(i, clock, out ox, out oy);
                double tw = StarSparkleRules.Twinkle(i, clock);
                s.transform.localPosition = new Vector3(cx + (float)ox * size.x, cy + (float)oy * size.y, 0f);
                s.sprite = frames[StarSparkleRules.SizeOf(tw)];
                var c = starColor;
                c.a = StarSparkleRules.AlphaOf(tw);
                s.color = c;
                s.sortingLayerID = body.sortingLayerID;
                // 몸 뒤쪽(위 절반)을 도는 별은 몸 뒤에, 앞쪽(아래 절반)은 앞에 그려 몸을 감싸 도는 것처럼 보이게 한다.
                s.sortingOrder = body.sortingOrder + (oy < 0.1 ? 1 : -1);
            }
        }
    }
}
