// 역할: 목장 울타리 안에서 괴물 한 마리가 돌아다니고 쉬게 한다(걷기·대기 애니메이션).
// 붙이는 곳: VillageScreen이 목장 괴물마다 만드는 오브젝트에 스스로 붙인다.
// 연출 Update는 움직이는 괴물 자신에 둔다 (작업 규칙 2번: 꺼지지 않는 곳에 둔다).
// 목장 합주(RanchJam) 동안은 정해 준 자리로 걸어가 가운데를 보고 서서, 자기 음이 날 때마다 몸을 들썩인다.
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
        private BrambleSong.Art.LabiRig rig; // 초반 라비만. 없으면(null) 그림 장 넘기기로 걷는다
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

        // 목장 합주(RanchJam): 모일 자리, 자리 가운데 x(바라볼 쪽), 지금 자기 음이 울리는지.
        private bool jamming;
        private Vector2 jamSpot;
        private float jamFaceX;
        private bool jamBeat;
        private bool noteForJamOnly;
        // 작업대를 맡은 라비만 있다. 있으면 돌아다니는 대신 이것이 움직임을 정한다.
        private RanchWorker worker;

        /// <summary>작업대를 맡겼다. 이제부터 풀밭을 돌아다니지 않고 일자리에서 일한다.</summary>
        public void SetWorker(RanchWorker w) { worker = w; }

        /// <summary>to 쪽으로 한 걸음. 닿았으면 true.</summary>
        public bool StepTo(Vector2 to, float times = 1f)
        {
            Vector2 p = transform.position, d = to - p;
            float dist = d.magnitude, stepLen = speed * times * Time.deltaTime;
            if (dist <= stepLen)
            {
                transform.position = new Vector3(to.x, to.y, 0);
                return true;
            }
            p += d / dist * stepLen;
            transform.position = new Vector3(p.x, p.y, 0);
            WalkPose(d);
            return false;
        }

        /// <summary>제자리에 선다. beat면 이번 프레임에 몸을 한 번 까딱한다(일하는 몸짓).</summary>
        public void StandAt(bool faceLeft, bool beat)
        {
            if (rig != null)
            {
                if (beat) rig.Beat();
                rig.Tick(Time.deltaTime, false, "", faceLeft);
                return;
            }
            body.flipX = faceLeft;
            // 뼈대가 없는 종은 까딱한 뒤 잠깐 대기 둘째 장(숨 들이쉰 자세)으로 들썩인다.
            if (beat) nodLeft = 0.25f;
            nodLeft -= Time.deltaTime;
            body.sprite = idleFrames[nodLeft > 0f ? 1 % idleFrames.Length : 0];
        }

        private float nodLeft;

        private void WalkPose(Vector2 to)
        {
            if (rig != null) { Walk(to); return; }
            if (Mathf.Abs(to.x) > 0.01f) body.flipX = to.x < 0;
            body.sprite = walkFrames[(int)(animTime * walkFpsPerTile * speed) % walkFrames.Length];
        }

        /// <summary>목장 합주에 불렀다. spot으로 걸어가 faceX 쪽을 보고 선다.</summary>
        public void JoinJam(Vector2 spot, float faceX)
        {
            jamming = true;
            jamSpot = spot;
            jamFaceX = faceX;
            jamBeat = false;
            if (worker != null) worker.LeaveForJam();
            // 저녁 연주 음표가 없던 라비도 합주 동안은 머리 위 음표로 "연주 중"을 알린다.
            if (note == null) { MakeNote(); noteForJamOnly = true; }
            note.gameObject.SetActive(true);
        }

        /// <summary>합주가 끝났다. 다시 울타리 안을 돌아다닌다.</summary>
        public void LeaveJam()
        {
            if (!jamming) return;
            jamming = false;
            if (worker != null) worker.BackFromJam();
            if (noteForJamOnly && note != null) note.gameObject.SetActive(false);
            restLeft = 0.5f + (float)random.NextDouble();
            PickTarget();
        }

        /// <summary>자기 음이 방금 울렸는지(합주가 매 프레임 알려 준다). 울리면 들썩이는 그림으로 바꾼다.</summary>
        public void SetJamBeat(bool on)
        {
            jamBeat = on;
        }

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
            if (monster.IsVariant) BrambleSong.Art.LumiMotes.Attach(body); // 루미 빛 알갱이
            BrambleSong.Art.StarLabiSparkle.Attach(body, monster.SpeciesId); // 별라비 큰 반짝임
            // 새끼는 작게. 뼈대가 있는 종은 머리가 크고 다리가 짧은 새끼 몸으로, 없는 종은 크기만 줄여 선다.
            bool kid = LabiGrowthRules.IsKid(monster);
            float size = kid ? LabiKidShape.Of(monster.SpeciesId).Size : 1f;
            transform.localScale = new Vector3(size, size, 1f);
            rig = BrambleSong.Art.LabiRig.Attach(body, transform, key, kid ? monster.SpeciesId : null); // 뼈대(이펙트·그림자가 찾으므로 먼저 붙인다)
            // 이름에 맞는 동작 이펙트: 걸을 때만 나온다(폭풍매 바람, 그림자 연기 등).
            BrambleSong.Art.RabiMotionFx.Attach(body, monster.SpeciesId);
            BrambleSong.Art.GroundBlend.Attach(body, transform); // 발밑 그림자와 풀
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
            go.transform.localScale = new Vector3(1f / transform.localScale.x, 1f / transform.localScale.y, 1f); // 새끼 위 음표도 같은 크기로
            note = go.transform;
        }

        private void UpdateJam()
        {
            Vector2 p = transform.position;
            Vector2 to = jamSpot - p;
            float dist = to.magnitude;
            float stepLen = speed * Time.deltaTime;
            if (dist > stepLen)
            {
                // 자리까지 걸어간다(합주 시작 첫 박 전에 0.6초 쉼이 있어 가까운 라비는 거의 제때 닿는다).
                p += to / dist * stepLen;
                transform.position = new Vector3(p.x, p.y, 0);
                if (rig != null) { Walk(to); return; }
                if (Mathf.Abs(to.x) > 0.01f) body.flipX = to.x < 0;
                body.sprite = walkFrames[(int)(animTime * walkFpsPerTile * speed) % walkFrames.Length];
                return;
            }
            transform.position = new Vector3(jamSpot.x, jamSpot.y, 0);
            if (rig != null)
            {
                // 자기 음이 막 울린 순간에 까딱한다
                if (jamBeat && !nodded) rig.Beat();
                nodded = jamBeat;
                rig.Tick(Time.deltaTime, false, "", jamFaceX < jamSpot.x);
                return;
            }
            body.flipX = jamFaceX < jamSpot.x;
            // 자기 음이 날 때 대기 둘째 장(숨 들이쉰 자세)으로 들썩인다. 새 그림 없이 박에 맞는 움직임을 낸다.
            body.sprite = idleFrames[jamBeat ? 1 % idleFrames.Length : 0];
        }

        private bool nodded;
        private string facing = "";

        /// <summary>뼈대로 한 걸음. 아래·위로 걸으면 앞·뒷모습이 된다.</summary>
        private void Walk(Vector2 to)
        {
            facing = NewArtRules.FacingSuffix(to.x, to.y);
            rig.Tick(Time.deltaTime, true, facing, Mathf.Abs(to.x) > 0.01f ? to.x < 0 : body.flipX);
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
                float bob = Units.SnapToRender(Mathf.Sin(animTime * Mathf.PI * 2f / noteBobSeconds) * noteBob);
                note.localPosition = new Vector3(0, noteBaseY + bob, 0);
            }
            if (jamming)
            {
                if (worker == null || !worker.WalkingToJam()) UpdateJam();
                return;
            }
            if (worker != null)
            {
                worker.Tick();
                return;
            }
            if (restLeft > 0)
            {
                restLeft -= Time.deltaTime;
                if (rig != null) { rig.Tick(Time.deltaTime, false, facing, body.flipX); return; }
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
            if (rig != null) { Walk(to); return; }
            if (Mathf.Abs(to.x) > 0.01f) body.flipX = to.x < 0;
            body.sprite = walkFrames[(int)(animTime * walkFpsPerTile * speed) % walkFrames.Length];
        }
    }
}
