// 역할: 목장 울타리 안에서 괴물 한 마리가 돌아다니고 쉬게 한다(걷기·대기 애니메이션).
// 붙이는 곳: VillageScreen이 목장 괴물마다 만드는 오브젝트에 스스로 붙인다.
// 연출 Update는 움직이는 괴물 자신에 둔다 (작업 규칙 2번: 꺼지지 않는 곳에 둔다).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class PenMonster : MonoBehaviour
    {
        [SerializeField, Tooltip("가장 느린 괴물의 걷는 빠르기(타일/초)")] private float baseSpeed = 0.8f;
        [SerializeField, Tooltip("빠르기 능력치 1당 더하는 걷는 빠르기(타일/초)")] private float speedPerStat = 0.08f;
        [SerializeField, Tooltip("가장 빠른 괴물의 걷는 빠르기(타일/초)")] private float maxSpeed = 2.2f;
        [SerializeField, Tooltip("걷기 애니메이션 초당 장 수 (빠르기 1타일/초 기준, 빨라지면 같이 빨라진다)")] private float walkFpsPerTile = 6f;

        private SpriteRenderer body;
        private SeededRandom random;
        private readonly Sprite[] walkFrames = new Sprite[4];
        private readonly Sprite[] idleFrames = new Sprite[2];
        private float speed;
        private Vector2 target;
        private float restLeft;
        private float animTime;

        public void Setup(MonsterInstance monster)
        {
            body = GetComponent<SpriteRenderer>();
            // 괴물 번호로 씨앗을 정해 같은 괴물은 늘 같은 버릇으로 돌아다닌다.
            random = new SeededRandom(monster.Id * 2654435 + 77);
            string key = "monster." + monster.SpeciesId + (monster.IsVariant ? ".variant" : "");
            for (int i = 0; i < walkFrames.Length; i++) walkFrames[i] = SpriteRegistry.Frame(key, "walk", i);
            for (int i = 0; i < idleFrames.Length; i++) idleFrames[i] = SpriteRegistry.Frame(key, "idle", i);
            body.sprite = idleFrames[0];
            speed = Mathf.Min(maxSpeed, baseSpeed + monster.Speed * speedPerStat);
            restLeft = (float)random.NextDouble() * 2f;
            PickTarget();
        }

        private void PickTarget()
        {
            var pen = VillageLayout.Pen;
            const float inset = 0.8f;
            target = new Vector2(pen.X + inset + (float)random.NextDouble() * (pen.W - inset * 2),
                                 pen.Y + inset + (float)random.NextDouble() * (pen.H - inset * 2));
        }

        private void Update()
        {
            if (body == null) return;
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            animTime += Time.deltaTime;
            if (restLeft > 0)
            {
                restLeft -= Time.deltaTime;
                body.sprite = idleFrames[(int)(animTime * 2f) % idleFrames.Length];
                return;
            }
            Vector2 p = transform.position;
            Vector2 to = target - p;
            float dist = to.magnitude;
            float stepLen = speed * Time.deltaTime;
            if (dist <= stepLen)
            {
                transform.position = new Vector3(target.x, target.y, 0);
                // 한 번 걷고 나면 쉰다(멍하니 서 있지 않고, 쉬는 것도 행동으로 끝이 있다).
                restLeft = 1f + (float)random.NextDouble() * 3f;
                PickTarget();
                return;
            }
            p += to / dist * stepLen;
            transform.position = new Vector3(p.x, p.y, 0);
            if (Mathf.Abs(to.x) > 0.01f) body.flipX = to.x < 0;
            body.sprite = walkFrames[(int)(animTime * walkFpsPerTile * speed) % walkFrames.Length];
        }
    }
}
