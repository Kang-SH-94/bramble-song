// 역할: 폭풍을 화면에 그린다: 기운 빗줄기와 물튀김, 바람 줄기, 날리는 잎, 번개 빛(주변 빛을 잠깐 밝힘)과 천둥, 땅을 스치는 폭풍매 날개 그림자.
// 붙이는 곳: StormEncounter가 서식지 오브젝트에 AddComponent로 붙이고 Setup을 부른다. 폭풍이 없는 날에는 날개 그림자만 쓴다(깃털 찾기).
// 왜: 어둠은 검은 판이 아니라 주변 빛을 낮춰 만든다(AmbientLightController.SetStorm, 작업 규칙 10번).
//     비·바람은 세계 그림 층이라 공연 화면의 노트 길·창을 절대 가리지 않는다(HUD 아래).
// 성능: 그림 오브젝트는 폭풍이 시작될 때 한 번만 만들어 재사용한다(오브젝트 풀). Update에서는 위치·색만 바꾸고 새 메모리를 쓰지 않는다.
// 승인된 시안: https://claude.ai/artifact/39vDWp6ms15VGMWx6hyauV (사용자 12-22, 번개 빛은 약하게 + 끄는 옵션)
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class StormEffects : MonoBehaviour
    {
        [SerializeField, Tooltip("빗줄기 최대 개수")] private int rainDrops = 150;
        [SerializeField, Tooltip("바람 줄기 최대 개수")] private int windLines = 9;
        [SerializeField, Tooltip("날리는 잎 최대 개수")] private int leafCount = 24;
        [SerializeField, Tooltip("빗줄기 떨어지는 빠르기(유닛/초)")] private float rainSpeed = 19f;
        [SerializeField, Tooltip("빗줄기가 바람에 눕는 정도(가로/세로). 그림(fx.storm.rain) 기울기와 같아야 한다")] private float rainSlant = 0.75f;
        [SerializeField, Tooltip("바람 줄기 빠르기(유닛/초)")] private float windSpeed = 19f;
        [SerializeField, Tooltip("잎 날리는 빠르기(유닛/초)")] private float leafSpeed = 11f;
        [SerializeField, Tooltip("빗줄기 진하기")] private float rainAlpha = 0.85f;
        [SerializeField, Tooltip("바람 줄기 진하기")] private float windAlpha = 0.4f;
        [SerializeField, Tooltip("날개 그림자 진하기")] private float wingAlpha = 0.62f;
        [SerializeField, Tooltip("비·바람이 그려지는 순서(다른 그림보다 위, WeatherEffects와 같은 값)")] private int sortingOrder = 30000;

        private Camera cam;
        private AmbientLightController ambient;
        private System.Random rng;
        // 왜 전용 부모: 이 컴포넌트가 붙은 오브젝트의 자식은 서식지 땅·라비다. 우리 그림은 "Storm" 아래에만 둔다(작업 규칙 2번).
        private Transform effectRoot;
        private SpriteRenderer[] drops = new SpriteRenderer[0], splashes = new SpriteRenderer[0], winds = new SpriteRenderer[0], leaves = new SpriteRenderer[0];
        private float[] splashLife = new float[0], leafPhase = new float[0];
        private Sprite[] leafFrames = new Sprite[0], wingFrames = new Sprite[0];
        private SpriteRenderer wing;

        private bool storming, clearing;
        private double clock, clearClock;
        private double nextBolt, boltAge = 100;
        private bool thunderPending;
        // 걷히기 시작할 때의 세기(차오르는 중에 걷혀도 튀지 않게).
        private double clearWind, clearDark, clearRain;
        private double wind, dark, rain;

        // 날개 그림자: from에서 to로 seconds 동안 지나간다.
        private Vector2 wingFrom, wingTo;
        private float wingAge = -1, wingSeconds;

        /// <summary>폭풍이 불고 있는지(걷히는 중 포함).</summary>
        public bool Active { get { return storming || clearing; } }
        /// <summary>번개 빛 0~1(옵션에서 끄면 늘 0). 공연 창의 하늘도 이 값을 쓴다.</summary>
        public float Lightning { get { return BrambleSong.Settings.GameSettings.LightningFlash ? (float)StormSkyRules.Pulse(boltAge) : 0f; } }
        /// <summary>천둥을 낼지. 공연 중에는 그 곡만 들리게 끈다(작업 규칙: 미니게임 동안 그 곡만).</summary>
        public bool ThunderMuted { get; set; }
        public bool WingFlying { get { return wingAge >= 0; } }

        public void Setup(Camera worldCamera, AmbientLightController light, int seed)
        {
            cam = worldCamera;
            ambient = light;
            rng = new System.Random(seed); // 같은 씨앗이면 같은 모양(버그 재현용)
        }

        /// <summary>폭풍을 시작한다. already면 이미 몰아치는 중으로 시작한다(같은 날 다른 구역에서 이어 왔을 때).</summary>
        public void BeginStorm(bool already)
        {
            if (drops.Length == 0) BuildPools();
            storming = true;
            clearing = false;
            clock = already ? StormSkyRules.BuildSeconds : 0;
            nextBolt = clock + (already ? 2.5 : StormSkyRules.BuildSeconds);
            boltAge = 100;
        }

        /// <summary>폭풍이 걷힌다.</summary>
        public void Clear()
        {
            if (!storming) return;
            storming = false;
            clearing = true;
            clearClock = 0;
            clearWind = wind; clearDark = dark; clearRain = rain;
            thunderPending = false;
        }

        /// <summary>날개 그림자가 땅 위를 지나가기 시작한다. 폭풍 중이면 번개 빛도 같이 쳐서 눈에 띄게 한다.</summary>
        public void FlyWing(Vector2 from, Vector2 to, float seconds)
        {
            if (wing == null)
            {
                wingFrames = PixelArtLibrary.FramesOf("fx.storm.wing.fly");
                wing = Make("fx.storm.wing", wingFrames.Length > 0 ? wingFrames[0] : null, -1); // 발밑 그림자와 같은 순서: 땅 위, 라비·나무 아래
            }
            wingFrom = from; wingTo = to; wingSeconds = seconds; wingAge = 0;
            wing.enabled = true;
            if (storming && boltAge > StormSkyRules.MinGapSeconds) Strike();
            AudioService.PlaySfx(SoundKeys.StormWing, 0.8f);
        }

        private void Strike()
        {
            boltAge = 0;
            thunderPending = true;
            nextBolt = clock + StormSkyRules.MinGapSeconds + rng.NextDouble() * (StormSkyRules.MaxGapSeconds - StormSkyRules.MinGapSeconds);
        }

        private void BuildPools()
        {
            var area = Area();
            drops = Pool("fx.storm.rain", rainDrops);
            for (int i = 0; i < drops.Length; i++) drops[i].transform.position = RandomIn(area);
            splashes = Pool("fx.splash", rainDrops / 4);
            splashLife = new float[splashes.Length];
            winds = new SpriteRenderer[windLines];
            for (int i = 0; i < winds.Length; i++)
            {
                winds[i] = Make("fx.storm.wind", PixelArtLibrary.Find(i % 2 == 0 ? "fx.storm.winda" : "fx.storm.windb"), sortingOrder);
                winds[i].transform.position = RandomIn(area);
            }
            leafFrames = PixelArtLibrary.FramesOf("fx.leaf.fall");
            leaves = Pool("fx.leaf.fall.0", leafCount);
            leafPhase = new float[leaves.Length];
            for (int i = 0; i < leaves.Length; i++)
            {
                leaves[i].transform.position = RandomIn(area);
                leafPhase[i] = (float)rng.NextDouble() * 6f;
            }
        }

        private SpriteRenderer[] Pool(string key, int count)
        {
            var sprite = PixelArtLibrary.Find(key);
            var pool = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) pool[i] = Make(key, sprite, sortingOrder);
            return pool;
        }

        private SpriteRenderer Make(string label, Sprite sprite, int order)
        {
            if (effectRoot == null)
            {
                var root = new GameObject("Storm");
                root.transform.SetParent(transform, false);
                effectRoot = root.transform;
            }
            var go = new GameObject(label);
            go.transform.SetParent(effectRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        private Rect Area()
        {
            if (cam == null) return new Rect(-17, -10, 34, 20);
            float h = cam.orthographicSize * 2f + 3f, w = h * cam.aspect + 4f;
            var c = cam.transform.position;
            return new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
        }

        private Vector3 RandomIn(Rect r)
        {
            return new Vector3(r.xMin + (float)rng.NextDouble() * r.width, r.yMin + (float)rng.NextDouble() * r.height, 0f);
        }

        private void Update()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.FocusPaused) return;
            float dt = Time.deltaTime;
            UpdateWing(dt);
            if (!Active) return;
            clock += dt;
            boltAge += dt;
            if (storming)
            {
                wind = StormSkyRules.Wind(clock); dark = StormSkyRules.Dark(clock); rain = StormSkyRules.Rain(clock);
                if (clock >= nextBolt) Strike();
            }
            else
            {
                clearClock += dt;
                double left = 1 - clearClock / StormSkyRules.ClearSeconds;
                if (left <= 0) { left = 0; clearing = false; }
                wind = clearWind * left; dark = clearDark * left; rain = clearRain * left;
            }
            if (thunderPending && boltAge >= StormSkyRules.ThunderDelay)
            {
                thunderPending = false;
                if (!ThunderMuted && !AudioService.InCalmFocus) AudioService.PlaySfx(SoundKeys.StormThunder, 0.8f, 0.08f);
            }
            if (ambient != null) ambient.SetStorm((float)dark, Lightning);
            var area = Area();
            MoveRain(area, dt);
            MoveWind(area, dt);
            MoveLeaves(area, dt);
        }

        private void MoveRain(Rect area, float dt)
        {
            int on = (int)(drops.Length * rain);
            var color = new Color(1, 1, 1, rainAlpha);
            for (int i = 0; i < drops.Length; i++)
            {
                var d = drops[i];
                if (d.enabled != i < on) { d.enabled = i < on; d.color = color; }
                if (i >= on) continue;
                // 줄기마다 빠르기를 조금 다르게(한 장처럼 같이 움직이지 않게).
                float v = rainSpeed * (0.85f + i % 7 * 0.05f) * dt;
                var p = d.transform.position;
                p.y -= v;
                p.x -= v * rainSlant;
                if (p.y < area.yMin)
                {
                    Splash(new Vector3(area.xMin + (float)rng.NextDouble() * area.width, area.yMin + (float)rng.NextDouble() * area.height, 0));
                    p.y += area.height;
                    p.x = area.xMin + (float)rng.NextDouble() * area.width;
                }
                if (p.x < area.xMin) p.x += area.width;
                else if (p.x > area.xMax) p.x -= area.width;
                if (p.y > area.yMax) p.y -= area.height; // 카메라가 크게 내려가도 빈 띠가 생기지 않게
                d.transform.position = p;
            }
            for (int i = 0; i < splashes.Length; i++)
            {
                if (splashLife[i] <= 0) continue;
                splashLife[i] -= dt;
                if (splashLife[i] <= 0) splashes[i].enabled = false;
            }
        }

        private void Splash(Vector3 at)
        {
            for (int i = 0; i < splashes.Length; i++)
            {
                if (splashLife[i] > 0) continue;
                splashLife[i] = 0.12f;
                splashes[i].transform.position = at;
                splashes[i].enabled = true;
                return;
            }
        }

        private void MoveWind(Rect area, float dt)
        {
            // 줄기 하나가 화면을 다 지나간 뒤 잠깐 비었다가 다시 온다(화면 밖 여유 폭이 쉬는 시간).
            float span = area.width + 26f;
            for (int i = 0; i < winds.Length; i++)
            {
                var w = winds[i];
                var p = w.transform.position;
                p.x -= windSpeed * (0.85f + i % 4 * 0.12f) * dt;
                if (p.x < area.xMin - 4f)
                {
                    p.x += span;
                    p.y = area.yMin + (float)rng.NextDouble() * area.height;
                }
                w.transform.position = p;
                float a = windAlpha * (float)wind;
                w.enabled = a > 0.02f;
                w.color = new Color(1, 1, 1, a);
            }
        }

        private void MoveLeaves(Rect area, float dt)
        {
            int on = (int)(leaves.Length * wind);
            for (int i = 0; i < leaves.Length; i++)
            {
                var l = leaves[i];
                if (l.enabled != i < on) l.enabled = i < on;
                if (i >= on) continue;
                leafPhase[i] += dt;
                var p = l.transform.position;
                p.x -= leafSpeed * (0.7f + i % 5 * 0.12f) * dt;
                p.y -= (1.2f + Mathf.Sin(leafPhase[i] * 4f) * 1.6f) * dt;
                if (p.x < area.xMin) { p.x += area.width; p.y = area.yMin + (float)rng.NextDouble() * area.height; }
                if (p.y < area.yMin) p.y += area.height;
                else if (p.y > area.yMax) p.y -= area.height;
                l.transform.position = p;
                if (leafFrames.Length > 0) l.sprite = leafFrames[(int)(leafPhase[i] * 10f) % leafFrames.Length];
            }
        }

        private void UpdateWing(float dt)
        {
            if (wingAge < 0) return;
            wingAge += dt;
            float k = wingAge / wingSeconds;
            if (k >= 1f)
            {
                wingAge = -1;
                wing.enabled = false;
                return;
            }
            Vector2 p = Vector2.Lerp(wingFrom, wingTo, k);
            wing.transform.position = new Vector3(Units.SnapToRender(p.x), Units.SnapToRender(p.y), 0);
            if (wingFrames.Length > 0) wing.sprite = wingFrames[(int)(wingAge * 7f) % wingFrames.Length];
            // 처음과 끝은 옅게: 화면 가운데에서 툭 나타나거나 사라지지 않게.
            float a = Mathf.Clamp01(Mathf.Min(k, 1f - k) * 8f);
            wing.color = new Color(1, 1, 1, wingAlpha * a);
            wing.flipX = wingTo.x > wingFrom.x; // 그림은 왼쪽을 보고 난다
        }
    }
}
