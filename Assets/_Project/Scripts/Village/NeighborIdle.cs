// 역할: 마을 이웃 한 명(떠돌이 상인 포함)이 제자리에서 숨쉬기를 하게 한다. 새 그림은 4장(바람개비·목도리도 움직임), 옛 그림은 2장.
// 붙이는 곳: VillageScreen이 이웃마다 만드는 그림 오브젝트에 스스로 붙인다.
// 연출 Update는 이웃 자신에 둔다 (작업 규칙 2번: 꺼지지 않는 곳에 둔다). 멍하니 굳어 보이지 않게 사람마다 박자를 조금 다르게 한다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class NeighborIdle : MonoBehaviour
    {
        private SpriteRenderer body;
        private readonly Sprite[] frames = new Sprite[NewArtRules.NeighborIdleFrames];
        private float animTime;
        private int shown = -1;

        /// <summary>name: 그림 키 이름(bori, peddler …). offset: 숨쉬기 시작 시점(초). 이웃마다 다르게 준다(다 같이 들썩이면 어색하다).</summary>
        public void Setup(string name, bool faceLeft, float offset)
        {
            body = GetComponent<SpriteRenderer>();
            string key = NewArtRules.NeighborPrefix + name;
            for (int i = 0; i < frames.Length; i++) frames[i] = SpriteRegistry.Frame(key, "idle", i);
            body.sprite = frames[0];
            body.flipX = faceLeft;
            BrambleSong.Art.GroundBlend.Attach(body, transform); // 발밑 그림자와 풀
            animTime = offset;
        }

        private void Update()
        {
            if (body == null) return;
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            animTime += Time.deltaTime;
            int f = (int)(animTime * NewArtRules.NeighborIdleFps) % frames.Length;
            // 바뀔 때만 넣는다(같은 그림을 매 프레임 다시 넣지 않게).
            if (f != shown)
            {
                shown = f;
                body.sprite = frames[f];
            }
        }
    }
}
