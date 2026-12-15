// 역할: 목장 울타리 안에서 괴물 한 마리가 돌아다니고 쉬게 한다(걷기·대기 애니메이션).
// 붙이는 곳: VillageScreen이 목장 괴물마다 만드는 오브젝트에 스스로 붙인다.
// 연출 Update는 움직이는 괴물 자신에 둔다 (작업 규칙 2번: 꺼지지 않는 곳에 둔다).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class PenMonster : MonoBehaviour
    {
        [SerializeField, Tooltip("가장 느린 라비의 걷는 빠르기(타일/초)")] private float baseSpeed = 0.8f;
        [SerializeField, Tooltip("빠르기 능력치 1당 더하는 걷는 빠르기(타일/초)")] private float speedPerStat = 0.08f;
        [SerializeField, Tooltip("가장 빠른 라비의 걷는 빠르기(타일/초)")] private float maxSpeed = 2.2f;
        [SerializeField, Tooltip("걷기 애니메이션 초당 장 수 (빠르기 1타일/초 기준, 빨라지면 같이 빨라진다)")] private float walkFpsPerTile = 6f;
        [SerializeField, Tooltip("저녁 연주를 들은 라비 머리 위 음표가 오르내리는 높이(유닛)")] private float noteBob = 0.12f;
        [SerializeField, Tooltip("음표가 한 번 오르내리는 데 걸리는 초")] private float noteBobSeconds = 1.6f;

        private SpriteRenderer body;
        private SeededRandom random;
        private readonly Sprite[] walkFrames = new Sprite[4];
        private readonly Sprite[] idleFrames = new Sprite[2];
        private float speed;
        private Vector2 target;
        private float restLeft;
        private float animTime;
        private Transform note;
        private float noteBaseY;
        // 음표는 세계 그림 위에 늘 보이게 서 있는 물체들보다 위에 그린다(작은 효과라 가려지면 안 보인다).
        private const int NoteOrder = 50;

        /// <param name="heardSerenade">오늘 저녁 연주를 들었으면 머리 위에 음표를 띄운다(SerenadeRules.Heard).</param>
        public void Setup(MonsterInstance monster, bool heardSerenade = false)
        {
            body = GetComponent<SpriteRenderer>();
            // 괴물 번호로 씨앗을 정해 같은 괴물은 늘 같은 버릇으로 돌아다닌다.
            random = new SeededRandom(monster.Id * 2654435 + 77);
            string key = "monster." + monster.SpeciesId + (monster.IsVariant ? ".variant" : "");
            for (int i = 0; i < walkFrames.Length; i++) walkFrames[i] = SpriteRegistry.Frame(key, "walk", i);
            for (int i = 0; i < idleFrames.Length; i++) idleFrames[i] = SpriteRegistry.Frame(key, "idle", i);
            body.sprite = idleFrames[0];
            // 금빛 괴물은 반짝임을 붙여 한눈에 귀한 것임을 알게 한다.
            if (monster.IsVariant) BrambleSong.Art.VariantSparkle.Attach(body);
            // 이름에 맞는 동작 이펙트: 걸을 때만 나온다(폭풍매 바람, 그림자 연기 등).
            BrambleSong.Art.RabiMotionFx.Attach(body, monster.SpeciesId);
            speed = Mathf.Min(maxSpeed, baseSpeed + monster.Speed * speedPerStat);
            restLeft = (float)random.NextDouble() * 2f;
            PickTarget();
            if (heardSerenade) MakeNote();
        }

        private void MakeNote()
        {
            var go = new GameObject("SerenadeNote");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VillageArt.Get("fx.note");
            sr.sortingOrder = NoteOrder;
            // 괴물 키에 맞춰 머리 바로 위(그림 높이 + 2픽셀)에 둔다. 피벗이 발밑이라 높이 = 머리 위치.
            float h = body.sprite != null ? body.sprite.bounds.size.y : 1f;
            noteBaseY = h + 2f / 16f;
            go.transform.localPosition = new Vector3(0, noteBaseY, 0);
            note = go.transform;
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
            if (note != null)
            {
                // 음표는 픽셀 격자(1/16)에 맞춰 오르내린다: 소수 위치면 번져 보인다.
                float bob = Mathf.Round(Mathf.Sin(animTime * Mathf.PI * 2f / noteBobSeconds) * noteBob * 16f) / 16f;
                note.localPosition = new Vector3(0, noteBaseY + bob, 0);
            }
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
