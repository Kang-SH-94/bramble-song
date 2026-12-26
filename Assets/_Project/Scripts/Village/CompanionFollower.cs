// 역할: 동료로 고른 괴물이 마을에서 플레이어 뒤를 줄지어 따라온다(누가 동료인지 눈으로 보이게).
// 붙이는 곳: VillageScreen이 동료마다 만드는 오브젝트에 스스로 붙인다. 연출 Update는 따라오는 괴물 자신에 둔다.
// 플레이어가 지나온 자리(VillageWalker의 발자취)를 그대로 밟아서, 따로 길 찾기나 막힘 검사를 하지 않아도 벽을 뚫지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    [DefaultExecutionOrder(10)] // 목동(VillageWalker)이 걸은 뒤에 따라간다: 먼저 돌면 한 프레임 늦은 자리를 밟아 떨린다
    public sealed class CompanionFollower : MonoBehaviour
    {
        [SerializeField, Tooltip("앞사람과의 거리(타일)")] private float spacing = 1.1f;
        [SerializeField, Tooltip("걷기 애니메이션 초당 장 수")] private float walkFps = 8f;

        private SpriteRenderer body;
        private BrambleSong.Art.LabiRig rig; // 초반 라비만. 없으면(null) 그림 장 넘기기로 걷는다
        private VillageWalker leader;
        private int order;
        private readonly Sprite[] walkFrames = new Sprite[4];
        private readonly Sprite[] idleFrames = new Sprite[2];
        private float animTime;
        private Vector2 place;     // 진짜 자리. transform은 그림판 격자에 맞춘 자리라 따로 들고 있는다
        private FollowGait gait;   // 걷는 중인지와 보는 쪽
        private FollowSnap snap;

        /// <param name="order">줄 순서(0이 플레이어 바로 뒤).</param>
        public void Setup(MonsterInstance monster, VillageWalker leaderWalker, int order)
        {
            body = GetComponent<SpriteRenderer>();
            leader = leaderWalker;
            this.order = order;
            string key = "monster." + monster.SpeciesId + (monster.IsVariant ? ".variant" : "");
            for (int i = 0; i < walkFrames.Length; i++) walkFrames[i] = SpriteRegistry.Frame(key, "walk", i);
            for (int i = 0; i < idleFrames.Length; i++) idleFrames[i] = SpriteRegistry.Frame(key, "idle", i);
            body.sprite = idleFrames[0];
            // 금빛 괴물은 반짝임을 붙여 한눈에 귀한 것임을 알게 한다.
            if (monster.IsVariant) BrambleSong.Art.LumiMotes.Attach(body); // 루미 빛 알갱이
            BrambleSong.Art.StarLabiSparkle.Attach(body, monster.SpeciesId); // 별라비 큰 반짝임
            rig = BrambleSong.Art.LabiRig.Attach(body, transform, key); // 뼈대(이펙트·그림자가 찾으므로 먼저 붙인다)
            // 이름에 맞는 동작 이펙트: 걸을 때만 나온다(폭풍매 바람, 그림자 연기 등).
            BrambleSong.Art.RabiMotionFx.Attach(body, monster.SpeciesId);
            BrambleSong.Art.GroundBlend.Attach(body, transform); // 발밑 그림자와 풀
            place = leader.TrailPoint(spacing * (order + 1));
            Draw();
        }

        /// <summary>목동과 같은 격자에 맞춰 놓는다. 카메라가 목동을 따라가므로 목동에게서 떨어진 칸 수가 그대로면 화면에서 떨리지 않는다.</summary>
        private void Draw()
        {
            Vector2 lead = leader.transform.position;
            float x, y;
            snap.Place(place.x, place.y, lead.x, lead.y, Units.RenderPixelsPerUnit, out x, out y);
            transform.position = new Vector3(x, y, 0);
        }

        /// <summary>
        /// 이야기 장면이 목동을 옮겼을 때, 새 줄 자리에 바로 서서 목동 쪽을 본다.
        /// 왜 Update에 맡기지 않나: 이야기 창이 떠 있으면 게임이 멈춰 Update가 돌지 않아, 옛 자리에 남는다.
        /// </summary>
        public void StandInLine()
        {
            place = leader.TrailPoint(spacing * (order + 1));
            Draw();
            gait.Look("", leader.transform.position.x < place.x);
            body.flipX = gait.Left;
            if (rig != null) rig.Tick(StandTick, false, "", gait.Left);
            else body.sprite = idleFrames[0];
        }

        // 뼈대는 시간이 0이면 그림을 새로 그리지 않아서, 눈에 안 띄는 짧은 시간만 흘린다(초)
        private const float StandTick = 0.001f;

        private void Update()
        {
            if (body == null || leader == null) return;
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            float dt = Time.deltaTime;
            Vector2 target = leader.TrailPoint(spacing * (order + 1));
            float speed = dt > 0f ? (target - place).magnitude / dt : 0f;
            gait.Step(target.x - place.x, target.y - place.y, dt);
            place = target;
            Draw();
            animTime += dt;
            if (rig != null)
            {
                rig.Tick(dt, gait.Moving, gait.Suffix, gait.Left, speed);
                return;
            }
            body.flipX = gait.Left;
            if (gait.Moving) body.sprite = walkFrames[(int)(animTime * walkFps) % walkFrames.Length];
            else
            {
                body.sprite = idleFrames[(int)(animTime * 2f) % idleFrames.Length];
            }
        }
    }
}
