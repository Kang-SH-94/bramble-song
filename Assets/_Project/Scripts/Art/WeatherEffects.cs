// 역할: 비(떨어지는 줄기 + 물튀김)와 안개(천천히 흐르는 반투명 덩어리)를 화면에 그린다.
// 붙이는 곳: 서식지 화면을 만드는 코드가 AddComponent로 붙이고 Begin(날씨, 카메라)을 부른다.
// 성능: 그림 오브젝트는 Begin에서 한 번만 만들어 계속 재사용한다(오브젝트 풀). Update에서는 위치만 옮기고 새 메모리를 쓰지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class WeatherEffects : MonoBehaviour
    {
        [SerializeField, Tooltip("빗줄기 개수. 많을수록 세찬 비")] private int rainDrops = 70;
        [SerializeField, Tooltip("빗줄기 떨어지는 빠르기(유닛/초)")] private float rainSpeed = 9f;
        [SerializeField, Tooltip("안개 가닥 개수 (굵은 것과 가는 것을 반씩)")] private int fogPuffs = 10;
        [SerializeField, Tooltip("안개 흐르는 빠르기(유닛/초)")] private float fogSpeed = 0.25f;
        [SerializeField, Tooltip("효과가 그려지는 순서(다른 그림보다 위)")] private int sortingOrder = 30000;

        private Camera cam;
        private Transform[] drops = new Transform[0];
        private Transform[] splashes = new Transform[0];
        private float[] splashLife = new float[0];
        private Transform[] fogs = new Transform[0];
        private const float FogWrapMargin = 6f; // 가장 긴 안개 가닥 절반(5유닛) + 1
        private Weather weather;
        private System.Random rng;
        // 왜: 이 컴포넌트는 서식지 오브젝트("Habitat")에 바로 붙는다. 그 오브젝트의 자식에는 바닥·덤불·플레이어가 있으므로
        // 비·안개 그림은 반드시 전용 자식("Weather") 아래에만 만들고 지운다. transform의 자식을 지우면 서식지가 통째로 사라진다
        // (2026-12-14 테스트: 서식지 빈 화면 + destroyed Actor 오류).
        private Transform effectRoot;

        public void Begin(Weather todayWeather, Camera worldCamera, int seed)
        {
            weather = todayWeather;
            cam = worldCamera;
            rng = new System.Random(seed); // 같은 씨앗이면 같은 모양(버그 재현용)
            Clear();
            if (weather == Weather.Rain)
            {
                drops = MakePool("fx.rain", rainDrops, 1f);
                splashes = MakePool("fx.splash", rainDrops / 3, 1f);
                splashLife = new float[splashes.Length];
                var area = Area();
                foreach (var d in drops) d.position = RandomIn(area);
                foreach (var s in splashes) s.gameObject.SetActive(false);
            }
            else if (weather == Weather.Fog)
            {
                // 굵은 가닥과 가는 가닥을 섞어 겹겹이 흐르게 한다(둥근 덩어리 하나만 쓰면 안개로 안 보였다).
                var thick = MakePool("fx.fog", fogPuffs / 2, 1f);
                var thin = MakePool("fx.fog.thin", fogPuffs - fogPuffs / 2, 1f);
                fogs = new Transform[thick.Length + thin.Length];
                System.Array.Copy(thick, 0, fogs, 0, thick.Length);
                System.Array.Copy(thin, 0, fogs, thick.Length, thin.Length);
                var area = Area();
                for (int i = 0; i < fogs.Length; i++)
                {
                    // 가닥마다 높이 칸을 나눠 고르게 겹치게 하고, 칸 안에서만 조금 흔든다(한쪽에 몰리지 않게)
                    // 굵은 가닥은 짝수 칸, 가는 가닥은 홀수 칸에 두어 굵기가 번갈아 겹친다
                    int slot = i < thick.Length ? i * 2 : (i - thick.Length) * 2 + 1;
                    float row = (Mathf.Min(slot, fogs.Length - 1) + 0.2f + (float)rng.NextDouble() * 0.6f) / fogs.Length;
                    fogs[i].position = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, area.yMin + row * area.height, 0f);
                }
            }
        }

        private Transform[] MakePool(string key, int count, float alpha)
        {
            var sprite = PixelArtLibrary.Find(key);
            var pool = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(key);
                go.transform.SetParent(EffectRoot(), false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = sortingOrder;
                sr.color = new Color(1f, 1f, 1f, alpha);
                pool[i] = go.transform;
            }
            return pool;
        }

        /// <summary>비·안개 그림만 담는 전용 부모. 없으면 만든다.</summary>
        private Transform EffectRoot()
        {
            if (effectRoot == null)
            {
                var go = new GameObject("Weather");
                go.transform.SetParent(transform, false);
                effectRoot = go.transform;
            }
            return effectRoot;
        }

        private void Clear()
        {
            // 전용 부모 아래만 지운다(위 effectRoot 설명). 서식지의 다른 자식은 건드리지 않는다.
            if (effectRoot != null)
                for (int i = effectRoot.childCount - 1; i >= 0; i--) Destroy(effectRoot.GetChild(i).gameObject);
            drops = new Transform[0];
            splashes = new Transform[0];
            splashLife = new float[0];
            fogs = new Transform[0];
        }

        /// <summary>카메라가 보는 영역(조금 넉넉히).</summary>
        private Rect Area()
        {
            if (cam == null) return new Rect(-16, -9, 32, 18);
            float h = cam.orthographicSize * 2f + 2f, w = h * cam.aspect + 2f;
            var c = cam.transform.position;
            return new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
        }

        private Vector3 RandomIn(Rect r)
        {
            return new Vector3(r.xMin + (float)rng.NextDouble() * r.width, r.yMin + (float)rng.NextDouble() * r.height, 0f);
        }

        private void Update()
        {
            if (drops.Length == 0 && fogs.Length == 0) return;
            var area = Area();
            float dt = Time.deltaTime;
            for (int i = 0; i < drops.Length; i++)
            {
                var p = drops[i].position;
                p.y -= rainSpeed * dt;
                p.x -= rainSpeed * 0.08f * dt; // 바람에 살짝 기운 비
                // 빗줄기마다 떨어지는 바닥 높이가 달라 화면 곳곳에서 물이 튄다
                if (p.y < area.yMin + (i * 0.37f % 1f) * area.height * 0.9f && (float)rng.NextDouble() < 0.25f)
                {
                    Splash(p);
                    p = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, area.yMax, 0f);
                }
                else if (p.y < area.yMin) p = new Vector3(area.xMin + (float)rng.NextDouble() * area.width, area.yMax, 0f);
                if (p.x < area.xMin) p.x += area.width;
                drops[i].position = p;
            }
            for (int i = 0; i < splashes.Length; i++)
            {
                if (splashLife[i] <= 0f) continue;
                splashLife[i] -= dt;
                if (splashLife[i] <= 0f) splashes[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < fogs.Length; i++)
            {
                var p = fogs[i].position;
                // 가닥마다 빠르기를 달리해 겹이 서로 미끄러지듯 흐른다(앞뒤 깊이감)
                p.x += fogSpeed * (0.5f + (i % 3) * 0.25f) * dt;
                // 가닥이 10유닛(160픽셀)이라 화면 밖으로 다 나간 뒤 반대쪽에서 들어오게 여유를 둔다
                if (p.x > area.xMax + FogWrapMargin) p.x = area.xMin - FogWrapMargin;
                if (p.y < area.yMin || p.y > area.yMax) p.y = area.yMin + (float)rng.NextDouble() * area.height;
                fogs[i].position = p;
            }
        }

        private void Splash(Vector3 at)
        {
            for (int i = 0; i < splashes.Length; i++)
            {
                if (splashLife[i] > 0f) continue;
                splashes[i].position = at;
                splashes[i].gameObject.SetActive(true);
                splashLife[i] = 0.12f;
                return;
            }
        }
    }
}
