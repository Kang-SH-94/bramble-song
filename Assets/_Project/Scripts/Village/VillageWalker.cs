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
        private BrambleSong.Art.ShepherdRig rig; // 뼈대 움직임. 꺼져 있으면(null 또는 Active 아님) 그림 장 넘기기로 걷는다
        private string facing = "";              // 앞("_down")·뒤("_up")·옆(""). 뼈대로 움직일 때만 쓴다
        private List<DecorItem> decor;
        private int awayNeighbor = -1; // 이야기 때문에 제자리를 떠난 이웃(빈자리를 막지 않는다)
        private float animTime;
        private int lastFrame = -1;
        private bool lastWalking;
        // 매 프레임 문자열을 만들지 않으려고 그림을 미리 받아 둔다 (작업 규칙 1번).
        private readonly Sprite[] walkFrames = new Sprite[4];
        private readonly Sprite[] idleFrames = new Sprite[2];
        // 앞(0~3)·뒤(4~7) 걷기 그림. 뼈대로 움직일 때 발밑 그림자가 이 그림의 것을 쓴다.
        private readonly Sprite[] facingFrames = new Sprite[8];

        // 발자취: 지나온 자리를 일정 간격으로 고리 모양 배열에 적어 둔다(새 메모리 할당 없음). 동료가 이 자리를 밟아 따라온다.
        private const float TrailStep = 0.1f;
        private readonly Vector2[] trail = new Vector2[64];
        private int trailHead;
        private int trailCount;

        public void Setup(List<DecorItem> decorItems)
        {
            decor = decorItems;
            body = GetComponent<SpriteRenderer>();
            rig = BrambleSong.Art.ShepherdRig.Attach(body, ShepherdArt.Base); // GroundBlend보다 먼저(그쪽이 찾는다)
            ReloadFrames();
            BrambleSong.Art.GroundBlend.Attach(body, transform); // 발밑 그림자와 풀
            ResetTrail();
        }

        /// <summary>막히는 것 목록을 바꾼다(떠돌이 상인이 오거나 떠난 날).</summary>
        public void SetDecor(List<DecorItem> decorItems, int away = -1)
        {
            decor = decorItems;
            awayNeighbor = away;
        }

        /// <summary>그림을 다시 받는다. 옷장에서 옷 색을 바꾸면 VillageScreen이 부른다(OutfitSprites.Changed).</summary>
        public void ReloadFrames()
        {
            string look = ShepherdArt.Base; // 남녀 목동 그림 (ShepherdLookRules)
            for (int i = 0; i < walkFrames.Length; i++) walkFrames[i] = SpriteRegistry.Frame(look, "walk", i);
            for (int i = 0; i < idleFrames.Length; i++) idleFrames[i] = SpriteRegistry.Frame(look, "idle", i);
            for (int i = 0; i < 4; i++)
            {
                facingFrames[i] = SpriteRegistry.Frame(look, "walk_down", i);
                facingFrames[4 + i] = SpriteRegistry.Frame(look, "walk_up", i);
            }
            if (rig != null) rig.Use(look); // 뼈대 그림판도 새 옷 색으로 갈아 끼운다
            lastFrame = -1; // 다음 Animate에서 새 그림으로 바로 바꾼다
            body.sprite = idleFrames[0];
        }

        private void ResetTrail()
        {
            trail[0] = transform.position;
            trailHead = 0;
            trailCount = 1;
        }

        private void RecordTrail()
        {
            Vector2 p = transform.position;
            if ((p - trail[trailHead]).sqrMagnitude < TrailStep * TrailStep) return;
            trailHead = (trailHead + 1) % trail.Length;
            trail[trailHead] = p;
            if (trailCount < trail.Length) trailCount++;
        }

        /// <summary>
        /// 발자취를 따라 distance(타일)만큼 뒤의 자리. 아직 그만큼 걷지 않았으면 가장 오래된 자리.
        /// 처음 들어왔을 때는 동료가 플레이어 아래쪽(길 쪽)에 줄 서 있게 한다.
        /// </summary>
        public Vector2 TrailPoint(float distance)
        {
            float left = distance;
            int idx = trailHead;
            for (int i = 1; i < trailCount; i++)
            {
                int prev = (idx - 1 + trail.Length) % trail.Length;
                float seg = Vector2.Distance(trail[idx], trail[prev]);
                if (seg >= left) return Vector2.Lerp(trail[idx], trail[prev], seg > 0 ? left / seg : 0);
                left -= seg;
                idx = prev;
            }
            return trail[idx] + new Vector2(0, -left * 0.5f);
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
                // 벽은 따라 미끄러지고, 둥근 모서리(가로등·이웃·다리 끝)에 스치면 옆으로 비켜 지나간다(VillageMove).
                VillageMove.Step(ref p.x, ref p.y, dx, dy, decor, awayNeighbor);
                transform.position = p;
                RecordTrail();
                if (Mathf.Abs(move.x) > 0.01f) body.flipX = move.x < 0;
                facing = NewArtRules.FacingSuffix(move.x, move.y);
            }
            if (rig != null && rig.Active) MoveRig(walking, paused);
            else Animate(walking, walking && PlayInput.Sneak ? sneakSpeed / walkSpeed : 1f);
        }

        private void MoveRig(bool walking, bool paused)
        {
            float pace = !walking ? 0f : PlayInput.Sneak ? sneakSpeed / walkSpeed : 1f;
            int frame = rig.Tick(paused ? 0f : Time.deltaTime, pace, facing, body.flipX);
            // 몸 그림은 그려지지 않지만 발밑 그림자가 이 그림을 보고 정해진다. 설 때는 발을 모은 장(0)을 쓴다.
            if (!walking) frame = 0;
            body.sprite = facing == "_down" ? facingFrames[frame] : facing == "_up" ? facingFrames[4 + frame] : walkFrames[frame];
            lastFrame = -1;
            if (rig.Stepped) PlayStep();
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
            if (walking && (frame == 0 || frame == 2)) PlayStep();
        }

        private void PlayStep()
        {
            var p = transform.position;
            AudioService.PlaySfx(VillageLayout.IsOnPath(p.x, p.y) ? SoundKeys.StepStone : SoundKeys.StepGrass,
                PlayInput.Sneak ? 0.35f : 1f, 0.05f);
        }

        /// <summary>
        /// 이야기 장면에서 정한 자리에 세운다. awayX(+1/-1) 쪽 바깥에 동료가 줄 서게 발자취를 새로 깔고, 목동은 그 반대쪽(상대)을 본다.
        /// </summary>
        public void Stage(float x, float y, int awayX)
        {
            transform.position = new Vector3(x, y, 0);
            trail[0] = new Vector2(x + awayX * StageTrail, y);
            trail[1] = new Vector2(x, y);
            trailHead = 1;
            trailCount = 2;
            facing = "";
            body.flipX = awayX > 0;
        }

        // 동료를 가장 많이 데려가도(1.1타일씩) 모두 옆으로 설 만큼의 발자취 길이
        private const float StageTrail = 8f;

        /// <summary>출구에서 되돌려 보낼 때(오늘은 늦었을 때) 쓴다.</summary>
        public void PlaceAt(float x, float y)
        {
            transform.position = new Vector3(x, y, 0);
            ResetTrail();
        }
    }
}
