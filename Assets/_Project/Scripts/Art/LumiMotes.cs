// 역할: 루미(색 다른 변종 라비) 몸에서 오로라 색 빛 알갱이 9개가 천천히 피어올라 사라지게 한다(루미 표시).
// 붙이는 곳: 코드가 붙인다. Actor.Create(서식지의 변종), PenMonster·CompanionFollower(마을의 변종)가
//           변종일 때 Attach(body)를 부른다. 연출은 라비 자신(이 컴포넌트)에 있어 끝까지 돈다.
// 왜: 사용자 12-19 승인 시안(lumi-particles 1안). 별라비의 네 갈래 별과 다른 동그란 알갱이라 헷갈리지 않는다.
// 매 프레임 새 메모리를 쓰지 않는다: 그림 2장·자식 SpriteRenderer 9개를 처음에 한 번 만들고 다시 쓴다.
// 자식은 자기가 만든 전용 부모("LumiMotes") 아래에만 둔다(작업 규칙: 남의 자식을 건드리지 않게).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class LumiMotes : MonoBehaviour
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 루미는 몸 색으로만 구분된다.</summary>
        public static readonly bool Enabled = true;

        [SerializeField, Tooltip("오로라 색 세 가지(민트·하늘·연보라). 알파는 알갱이 밝기로 바뀐다")]
        private Color[] auroraColors =
        {
            new Color(150f / 255f, 245f / 255f, 215f / 255f, 1f),
            new Color(170f / 255f, 210f / 255f, 255f / 255f, 1f),
            new Color(215f / 255f, 185f / 255f, 255f / 255f, 1f),
        };

        private readonly Sprite[] frames = new Sprite[2];
        private readonly SpriteRenderer[] motes = new SpriteRenderer[LumiMoteRules.Count];
        private SpriteRenderer body;
        private Transform holder;
        private float clock;

        /// <summary>변종 라비의 몸 그림에 빛 알갱이를 붙인다. 이미 붙어 있으면 그대로 둔다.</summary>
        public static void Attach(SpriteRenderer bodyRenderer)
        {
            if (!Enabled || bodyRenderer == null) return;
            var host = bodyRenderer.gameObject;
            if (host.GetComponent<LumiMotes>() != null) return;
            host.AddComponent<LumiMotes>().Setup(bodyRenderer);
        }

        private void Setup(SpriteRenderer bodyRenderer)
        {
            body = bodyRenderer;
            for (int i = 0; i < frames.Length; i++) frames[i] = SpriteRegistry.Frame("fx.lumi.mote", "loop", i);
            holder = new GameObject("LumiMotes").transform;
            holder.SetParent(transform, false);
            for (int i = 0; i < motes.Length; i++)
            {
                var go = new GameObject("Mote");
                go.transform.SetParent(holder, false);
                motes[i] = go.AddComponent<SpriteRenderer>();
            }
            // 라비마다 시작 시각을 달리해 여러 마리가 같은 박자로 피어오르지 않게 한다.
            clock = Random.Range(0f, (float)LumiMoteRules.LifeSeconds);
        }

        private void LateUpdate()
        {
            if (holder == null) return;
            // 일시정지 중에는 멈춘다(Actor와 같은 규칙).
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            clock += Time.deltaTime;
            bool show = body != null && body.enabled && body.sprite != null;
            Vector3 size = show ? body.sprite.bounds.size : Vector3.one;
            for (int i = 0; i < motes.Length; i++)
            {
                var m = motes[i];
                m.enabled = show;
                if (!show) continue;
                long cycle;
                double age = LumiMoteRules.Age(i, clock, out cycle);
                double ox, oy;
                LumiMoteRules.Offset(i, clock, out ox, out oy);
                m.transform.localPosition = new Vector3((float)ox * size.x, (float)oy * size.y, 0f);
                m.sprite = frames[LumiMoteRules.SizeOf(age)];
                var c = auroraColors[LumiMoteRules.ColorOf(i, clock) % auroraColors.Length];
                c.a = LumiMoteRules.AlphaOf(age);
                m.color = c;
                m.sortingLayerID = body.sortingLayerID;
                m.sortingOrder = body.sortingOrder + 1; // 몸 위로 피어오른다
            }
        }
    }
}
