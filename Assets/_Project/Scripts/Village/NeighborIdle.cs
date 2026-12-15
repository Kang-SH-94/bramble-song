// 역할: 마을 이웃 한 명이 제자리에서 숨쉬기(대기 2장)를 하게 한다.
// 붙이는 곳: VillageScreen이 이웃마다 만드는 그림 오브젝트에 스스로 붙인다.
// 연출 Update는 이웃 자신에 둔다 (작업 규칙 2번: 꺼지지 않는 곳에 둔다). 멍하니 굳어 보이지 않게 사람마다 박자를 조금 다르게 한다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class NeighborIdle : MonoBehaviour
    {
        [SerializeField, Tooltip("숨쉬기 그림이 바뀌는 빠르기(장/초)")] private float framesPerSecond = 2f;

        private SpriteRenderer body;
        private readonly Sprite[] frames = new Sprite[2];
        private float animTime;
        private int shown = -1;

        public void Setup(NeighborId id, bool faceLeft)
        {
            body = GetComponent<SpriteRenderer>();
            string key = "neighbor." + id.ToString().ToLowerInvariant();
            for (int i = 0; i < frames.Length; i++) frames[i] = SpriteRegistry.Frame(key, "idle", i);
            body.sprite = frames[0];
            body.flipX = faceLeft;
            // 이웃마다 숨쉬기 시작 시점을 다르게(넷이 같이 들썩이면 어색하다).
            animTime = (int)id * 0.37f;
        }

        private void Update()
        {
            if (body == null) return;
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            animTime += Time.deltaTime;
            int f = (int)(animTime * framesPerSecond) % frames.Length;
            // 바뀔 때만 넣는다(같은 그림을 매 프레임 다시 넣지 않게).
            if (f != shown)
            {
                shown = f;
                body.sprite = frames[f];
            }
        }
    }
}
