// 역할: 서식지 바닥, 소품(나무·바위·갈대·꽃), 출구 그림을 놓는다. 움직이지 않는 것만 맡는다.
// 붙이는 곳: 없음 (HabitatController.Begin이 부른다).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class HabitatWorld
    {
        /// <summary>그림 키: "habitat.glade.bush" 처럼.</summary>
        public static string Key(HabitatId h, string part)
        {
            return "habitat." + h.ToString().ToLowerInvariant() + "." + part;
        }

        public static void Build(Transform parent, HabitatSpec habitat, HabitatLayout layout)
        {
            var root = new GameObject("World").transform;
            root.SetParent(parent, false);
            // 새 화풍 서식지 구역: 미리 구운 바닥 한 장(길·숲·물·울타리·꽃까지). 그림이 없으면 옛 방식으로 칠한다.
            var bakedKey = NewArtRules.BakedHabitatZoneKey(habitat.Id, habitat.Map != null, habitat.Zone);
            bool baked = bakedKey != null && GladeBackdrop.Create(root, bakedKey);
            bool grove = habitat.Map != null && StarGroveRules.IsGroveZone(habitat.Zone);
            if (!baked)
            {
                BuildGround(root, habitat);
                // 구역: 길·물·숲 그늘을 칠한 땅 그림 한 장(HabitatTerrain).
                if (habitat.Map != null) HabitatTerrain.Create(root, habitat);
            }
            var islet = IsletRules.For(habitat);
            foreach (var p in layout.Props)
            {
                if (islet != null && (islet.OnBridge(p.At.X, p.At.Y) || islet.OnLand(p.At.X, p.At.Y))) continue; // 다리와 섬 위에 물풀이 서지 않게
                // 구운 바닥에는 벽 칸의 숲·덤불(샘가·늪·동굴은 트인 땅을 막는 무더기까지)이 이미 있다: 나머지만 따로 놓는다.
                if (baked && grove && !NewArtRules.DrawPropOverBakedGrove()) continue;
                if (baked && !NewArtRules.DrawPropOverBakedHabitat(habitat.Id, habitat.Map.At(p.At.X, p.At.Y) == ZoneTerrain.Wall, p.Blocks)) continue;
                if (baked && !p.Blocks && NewArtRules.SkipLooseProp(habitat.Id, p.Kind == PropKind.Reed,
                        NextToPath(habitat.Map, p.At.X, p.At.Y), NearSpot(habitat, p.At.X, p.At.Y))) continue;
                string part;
                switch (p.Kind)
                {
                    case PropKind.Tree: part = habitat.Id == HabitatId.Cave ? "boulder" : "tree"; break;
                    case PropKind.Rock: part = "rock"; break;
                    case PropKind.Reed: part = "reed"; break;
                    default: part = "flowers"; break;
                }
                var sr = Place(root, Key(habitat.Id, part), new Vector2(p.At.X + 0.5f, p.At.Y + 0.1f));
                if (!p.Blocks) sr.sortingOrder = -5;
            }
            // 나가는 길 표시(이정표·가로등·옛 출구 그림)는 HabitatExits가 놓는다.
        }

        // 이 칸이나 상하좌우 옆 칸이 길인지(둑길 끝에 버섯이 걸치지 않게)
        private static bool NextToPath(ZoneMap map, int x, int y)
        {
            return map.At(x, y) == ZoneTerrain.Path || map.At(x + 1, y) == ZoneTerrain.Path || map.At(x - 1, y) == ZoneTerrain.Path
                || map.At(x, y + 1) == ZoneTerrain.Path || map.At(x, y - 1) == ZoneTerrain.Path;
        }

        // 뒤지기 자리 1칸 안인지(덤불·물풀 그림과 겹치지 않게)
        private static bool NearSpot(HabitatSpec habitat, int x, int y)
        {
            foreach (var s in habitat.Spots)
                if (System.Math.Abs(s.X - x) <= 1 && System.Math.Abs(s.Y - y) <= 1) return true;
            return false;
        }

        private static void BuildGround(Transform root, HabitatSpec habitat)
        {
            // 큰 바닥 한 장(타일 반복) + 군데군데 무늬 조각. 무늬는 씨앗으로 정해서 들를 때마다 같다.
            var go = new GameObject("Ground");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteRegistry.Get(Key(habitat.Id, "ground"));
            // 새 화풍 숲속 빈터: 붓질 잔디 질감(128px, 이음새 없음)을 깐다.
            if (NewArtRules.GladeEnabled && habitat.Id == HabitatId.Glade)
            {
                var grass = NewArtSprites.TextureSprite("glade_grass");
                if (grass != null) sr.sprite = grass;
            }
            // 바닥 한 장이 (0,0)~(Width,Height)를 덮게, 그림의 피벗 위치에 맞춰 놓는다.
            var pn = new Vector2(0.5f, 0.5f);
            if (sr.sprite != null && sr.sprite.rect.width > 0)
                pn = new Vector2(sr.sprite.pivot.x / sr.sprite.rect.width, sr.sprite.pivot.y / sr.sprite.rect.height);
            go.transform.position = new Vector3(HabitatCatalog.Width * pn.x, HabitatCatalog.Height * pn.y, 0);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(HabitatCatalog.Width, HabitatCatalog.Height);
            sr.sortingOrder = -100;
            sr.color = TintOf(habitat.Id);

            var rng = new SeededRandom((int)habitat.Id * 389 + 17);
            for (int i = 0; i < 90; i++)
            {
                int x = 1 + (int)(rng.NextDouble() * (HabitatCatalog.Width - 2));
                int y = 1 + (int)(rng.NextDouble() * (HabitatCatalog.Height - 2));
                int alt = (int)(rng.NextDouble() * 3);
                // 구역에서는 트인 땅에만 무늬를 놓는다(길·물·숲 그늘 위에 풀 무늬가 뜨지 않게).
                if (habitat.Map != null && habitat.Map.At(x, y) != ZoneTerrain.Open) continue;
                // 무늬는 덩어리로: 옆 칸에도 한두 장 더.
                int n = 1 + (int)(rng.NextDouble() * 3);
                for (int k = 0; k < n; k++)
                {
                    var t = Place(root, Key(habitat.Id, "ground.alt." + alt), new Vector2(x + k + 0.5f, y));
                    t.sortingOrder = -90;
                }
            }
        }

        /// <summary>임시 그림일 때 서식지마다 바닥 색을 다르게.</summary>
        private static Color TintOf(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Spring: return new Color(0.85f, 1f, 0.95f);
                case HabitatId.Swamp: return new Color(0.8f, 0.85f, 0.7f);
                case HabitatId.Cave: return new Color(0.7f, 0.7f, 0.75f);
                default: return Color.white;
            }
        }

        /// <summary>그림이 아직 없으면(그림 스레드가 그리는 중) 비슷한 다른 그림으로 대신 놓는다. 임시 색 덩어리 대신.</summary>
        public static SpriteRenderer PlaceOr(Transform parent, string key, string fallback, Vector2 pos)
        {
            var sr = Place(parent, key, pos);
            var real = SpriteRegistry.Provider != null ? SpriteRegistry.Provider(key) : null;
            if (real == null) sr.sprite = SpriteRegistry.Get(fallback);
            return sr;
        }

        public static SpriteRenderer Place(Transform parent, string key, Vector2 pos)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteRegistry.Get(key);
            return sr;
        }
    }

    /// <summary>짧은 효과: 맞을 때 번쩍, 쓰러질 때 흩어짐, 인식 범위 점선 원.</summary>
    public static class HabitatFx
    {
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Sprite dot;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Sprite ring;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            dot = null;
            ring = null;
        }

        public static void Hit(Transform parent, Vector2 at)
        {
            Burst(parent, at, new Color(1f, 0.95f, 0.8f), 5, 0.25f);
        }

        public static void Poof(Transform parent, Vector2 at)
        {
            Burst(parent, at + new Vector2(0, 0.4f), new Color(0.81f, 0.78f, 0.69f), 12, 0.5f);
        }

        /// <summary>
        /// 길들이기에 성공한 순간 괴물 머리 위로 하트 세 개가 천천히 떠올랐다 사라진다(그림 fx.heart.loop, 7×6).
        /// 세 번뿐인 연출이라 풀 없이 만들고, FxParticle이 수명이 다하면 스스로 지운다.
        /// </summary>
        public static void Hearts(Transform parent, Vector2 at)
        {
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("FxHeart");
                go.transform.SetParent(parent, false);
                go.transform.position = at + new Vector2((i - 1) * 0.45f, 1.1f + (i % 2) * 0.2f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteRegistry.Frame("fx.heart", "loop", i % 2);
                sr.sortingOrder = 50;
                var p = go.AddComponent<FxParticle>();
                p.Velocity = new Vector2(0, 1.6f + i * 0.2f);
                p.Life = 1.1f;
            }
        }

        private static void Burst(Transform parent, Vector2 at, Color color, int count, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Fx");
                go.transform.SetParent(parent, false);
                go.transform.position = at + Random.insideUnitCircle * 0.3f + new Vector2(0, 0.4f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Dot();
                sr.color = color;
                sr.sortingOrder = 50;
                var p = go.AddComponent<FxParticle>();
                p.Velocity = Random.insideUnitCircle * 2.5f;
                p.Life = life;
            }
        }

        /// <summary>원 그림의 반지름(타일). 크기 1일 때 원이 이만큼이다.</summary>
        public const float RingSpriteRadius = 2f;

        /// <summary>점선 원(반지름은 타일). 괴물을 따라다닌다.</summary>
        public static SpriteRenderer Ring(Transform owner, float radius)
        {
            var go = new GameObject("AwareRing");
            go.transform.SetParent(owner, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RingSprite();
            // 세계 그림으로는 보이지 않게 둔다: 밤 빛에 같이 어두워져 안 보였다. 실제 점선은 HabitatScreen.DrawFierceRing이
            // HUD 층에 그리고, 이 렌더러는 크기(localScale)·켜짐(enabled)만 알려 주는 자리 표시로 쓴다.
            sr.color = Color.clear;
            sr.sortingOrder = -40;
            // 원 그림은 반지름 2타일(32픽셀)로 그렸다.
            go.transform.localScale = Vector3.one * (radius / 2f);
            return sr;
        }

        private static Sprite Dot()
        {
            if (dot != null) return dot;
            var t = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            dot = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), Units.PixelsPerUnit);
            return dot;
        }

        private static Sprite RingSprite()
        {
            if (ring != null) return ring;
            const int size = 66, r = 32;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
            // 점 48개를 둘레에 찍는다(점선).
            for (int k = 0; k < 48; k++)
            {
                if (k % 2 == 1) continue;
                float a = k / 48f * Mathf.PI * 2;
                for (int s = 0; s < 3; s++)
                {
                    float aa = a + s * 0.02f;
                    int x = Mathf.RoundToInt(size / 2f + Mathf.Cos(aa) * r);
                    int y = Mathf.RoundToInt(size / 2f + Mathf.Sin(aa) * r);
                    if (x >= 0 && y >= 0 && x < size && y < size) px[y * size + x] = Color.white;
                }
            }
            t.SetPixels(px);
            t.Apply();
            ring = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), Units.PixelsPerUnit);
            return ring;
        }
    }

    public sealed class FxParticle : MonoBehaviour
    {
        private const float KeepPerFrame = 0.9f; // 60프레임에서 한 장마다 남는 빠르기
        public Vector2 Velocity;
        public float Life = 0.4f;
        private float age;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            age += Time.deltaTime;
            // 프레임마다 곱하지 않고 시간으로 계산한다: 높은 프레임에서도 하트가 같은 높이로 떠오른다(FrameDamp)
            transform.position += (Vector3)(Velocity * BrambleSong.Logic.FrameDamp.Travel(KeepPerFrame, Time.deltaTime));
            Velocity *= BrambleSong.Logic.FrameDamp.Keep(KeepPerFrame, Time.deltaTime);
            if (sr != null)
            {
                var c = sr.color;
                c.a = 1 - age / Life;
                sr.color = c;
            }
            if (age >= Life) Destroy(gameObject);
        }
    }
}
