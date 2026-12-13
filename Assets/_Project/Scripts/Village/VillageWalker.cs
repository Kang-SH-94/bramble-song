// 역할: 마을에서 플레이어를 걷게 한다(이동, 막힘, 걷기·대기 애니메이션).
// 붙이는 곳: VillageScreen이 만드는 Player 오브젝트에 스스로 붙인다.
// 물리(Rigidbody2D)를 쓰지 않고 VillageLayout.IsBlocked 표로 막는다(보이는 건물 밑동과 막히는 곳이 같은 표).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class VillageWalker : MonoBehaviour
    {
        [SerializeField, Tooltip("걷는 빠르기(타일/초)")] private float walkSpeed = 4.5f;
        [SerializeField, Tooltip("Shift를 누른 채 걸을 때 빠르기(타일/초)")] private float sneakSpeed = 2f;
        [SerializeField, Tooltip("걷기 애니메이션 초당 장 수 (걷는 빠르기 4.5에 맞춤)")] private float walkFps = 8f;
        [SerializeField, Tooltip("대기 애니메이션 초당 장 수")] private float idleFps = 2f;

        /// <summary>창이 열려 있거나 화면이 바뀌는 중이면 VillageScreen이 true로 둔다.</summary>
        public bool InputLocked;

        private SpriteRenderer body;
        private List<DecorItem> decor;
        private float animTime;
        private int lastFrame = -1;
        private bool lastWalking;
        // 매 프레임 문자열을 만들지 않으려고 그림을 미리 받아 둔다 (작업 규칙 1번).
        private readonly Sprite[] walkFrames = new Sprite[4];
        private readonly Sprite[] idleFrames = new Sprite[2];

        public void Setup(List<DecorItem> decorItems)
        {
            decor = decorItems;
            body = GetComponent<SpriteRenderer>();
            for (int i = 0; i < walkFrames.Length; i++) walkFrames[i] = SpriteRegistry.Frame("player", "walk", i);
            for (int i = 0; i < idleFrames.Length; i++) idleFrames[i] = SpriteRegistry.Frame("player", "idle", i);
            body.sprite = idleFrames[0];
        }

        private void Update()
        {
            if (body == null) return;
            Vector2 move = Vector2.zero;
            bool paused = GameRoot.Instance != null && GameRoot.Instance.FocusPaused;
            if (!InputLocked && !paused) move = PlayInput.Move;

            bool walking = move.sqrMagnitude > 0.01f;
            if (walking)
            {
                float speed = PlayInput.Sneak ? sneakSpeed : walkSpeed;
                var p = transform.position;
                float dx = move.x * speed * Time.deltaTime, dy = move.y * speed * Time.deltaTime;
                // 가로·세로를 따로 막아서 벽을 따라 미끄러지듯 걸을 수 있게 한다.
                if (!VillageLayout.IsBlocked(p.x + dx, p.y, VillageLayout.BodyRadius, decor)) p.x += dx;
                if (!VillageLayout.IsBlocked(p.x, p.y + dy, VillageLayout.BodyRadius, decor)) p.y += dy;
                transform.position = p;
                if (Mathf.Abs(move.x) > 0.01f) body.flipX = move.x < 0;
            }
            Animate(walking, walking && PlayInput.Sneak ? sneakSpeed / walkSpeed : 1f);
        }

        private void Animate(bool walking, float rate)
        {
            if (walking != lastWalking) { animTime = 0; lastWalking = walking; }
            animTime += Time.deltaTime * rate;
            var frames = walking ? walkFrames : idleFrames;
            int frame = (int)(animTime * (walking ? walkFps : idleFps)) % frames.Length;
            if (frame == lastFrame) return;
            lastFrame = frame;
            body.sprite = frames[frame];
            // 발이 땅에 닿는 장(0, 2)마다 발소리. 길은 자갈, 나머지는 풀. 천천히 걸으면 작게.
            if (walking && (frame == 0 || frame == 2))
            {
                var p = transform.position;
                AudioService.PlaySfx(VillageLayout.IsOnPath(p.x, p.y) ? SoundKeys.StepStone : SoundKeys.StepGrass,
                    PlayInput.Sneak ? 0.35f : 1f, 0.05f);
            }
        }

        /// <summary>출구에서 되돌려 보낼 때(오늘은 늦었을 때) 쓴다.</summary>
        public void PlaceAt(float x, float y)
        {
            transform.position = new Vector3(x, y, 0);
        }
    }
}
