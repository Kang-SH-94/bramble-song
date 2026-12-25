// 역할: 부르는 동안 숨은 라비가 다가오는 모습을 그린다: 풀이 갈라지고, 물결이 번지고, 길·동굴 바닥에서만 라비가 잠깐 보인다.
// 붙이는 곳: HabitatCall이 만들어 붙인다. 진행 판단은 CallSession이 하고 여기는 보이는 것만 맡는다.
// 성능: 풀포기와 물결은 처음에 만든 것을 돌려 쓴다(매 프레임 새로 만들지 않는다, 작업 규칙 1번).
using BrambleSong.Art;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatCallView : MonoBehaviour
    {
        private const int TuftCount = 30, RippleCount = 10, RippleSizes = 3, StopTufts = 6;

        [SerializeField, Tooltip("지나가는 라비 앞에서 풀이 돋아 보이기 시작하는 거리(타일)")] private float grassAhead = 0.7f;
        [SerializeField, Tooltip("지나간 뒤 풀이 가라앉는 거리(타일)")] private float grassBehind = 2f;
        [SerializeField, Tooltip("물결 하나가 번지는 시간(초)")] private float rippleSeconds = 0.9f;
        [SerializeField, Tooltip("물결이 생기는 간격(초)")] private float rippleEvery = 0.16f;

        private readonly SpriteRenderer[] tufts = new SpriteRenderer[TuftCount];
        private readonly SpriteRenderer[] ripples = new SpriteRenderer[RippleCount];
        private readonly float[] rippleAge = new float[RippleCount];
        private readonly Sprite[] tuftSprites = new Sprite[CallGrassArt.Variants * CallGrassArt.Leans];
        private readonly Sprite[] rippleSprites = new Sprite[RippleSizes];
        private SpriteRenderer[] mushrooms;
        private Vector2[] mushroomAt;
        private Color tint = Color.white;
        private Actor runner;
        private int used, nextRipple;
        private float rippleWait;

        public void Init(CallField field)
        {
            if (GroundBlend.Ground != null) tint = new Color(GroundBlend.Ground.TintR, GroundBlend.Ground.TintG, GroundBlend.Ground.TintB);
            for (int i = 0; i < tuftSprites.Length; i++) tuftSprites[i] = TuftSprite(i / CallGrassArt.Leans, i % CallGrassArt.Leans);
            for (int i = 0; i < RippleSizes; i++) rippleSprites[i] = RippleSprite(24 + i * 14);
            for (int i = 0; i < TuftCount; i++) tufts[i] = NewRenderer("CallTuft", 0);
            // 물결은 바닥 그림 위, 서 있는 것들 아래.
            for (int i = 0; i < RippleCount; i++) ripples[i] = NewRenderer("CallRipple", -55);
            mushrooms = new SpriteRenderer[field.Mushrooms.Count];
            mushroomAt = new Vector2[mushrooms.Length];
            for (int i = 0; i < mushrooms.Length; i++)
            {
                mushroomAt[i] = new Vector2(field.Mushrooms[i].X, field.Mushrooms[i].Y);
                mushrooms[i] = HabitatWorld.Place(transform, "habitat.cave.reed", mushroomAt[i]);
                mushrooms[i].flipX = FootGrassRules.Hash(i, 3, 5) < 0.5;
            }
        }

        private SpriteRenderer NewRenderer(string label, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.enabled = false;
            return sr;
        }

        /// <summary>풀포기 한 장. 바닥에 깔린 풀과 달라야 눈에 띄어서 따로 만든다(CallGrassArt, 시작할 때 한 번).</summary>
        private static Sprite TuftSprite(int variant, int lean)
        {
            int w = CallGrassArt.Width, h = CallGrassArt.Height;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.LoadRawTextureData(CallGrassArt.Pixels(variant, lean));
            tex.Apply(false, true);
            // 기준점을 몸 가운데 높이로 올려 목동·라비와 발밑끼리 앞뒤를 견준다(서식지 정렬 방식).
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, GrassTufts.HabitatSortRise * Units.HiResArtPixelsPerUnit / h), Units.HiResArtPixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>납작한 물결 고리 한 장. 늘려 쓰면 픽셀이 일그러져서 크기마다 따로 만든다(시작할 때 한 번).</summary>
        private static Sprite RippleSprite(int w)
        {
            int h = w / 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, r < 0.98f && r > 0.98f - 5f / w ? new Color(0.88f, 0.96f, 0.97f, 1f) : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Units.HiResArtPixelsPerUnit);
        }

        /// <summary>한 프레임 그리기. from→to로 옮기는 중이면 move01이 1보다 작다.</summary>
        public void Draw(CallRoute route, CallSession s, string speciesKey, float time, float dt)
        {
            used = 0;
            bool seen = false;
            if (s.Moving)
            {
                float t = Mathf.SmoothStep(0f, 1f, (float)s.Move01);
                if (s.FledFrom > 0) Flee(route, s.FledFrom, t);
                else seen = Travel(route.Legs[s.Stop - 1], t, speciesKey, dt);
            }
            else Rest(route.Stops[s.Stop], s, time, dt);
            HideRest(seen);
            UpdateRipples(dt);
        }

        /// <summary>숨을 때 쓰던 그림을 모두 치운다.</summary>
        public void Clear()
        {
            used = 0;
            HideRest(false);
            for (int i = 0; i < RippleCount; i++) ripples[i].enabled = false;
            for (int i = 0; i < mushrooms.Length; i++) mushrooms[i].transform.position = mushroomAt[i];
            if (runner != null) Destroy(runner.gameObject);
            runner = null;
        }

        private void HideRest(bool runnerSeen)
        {
            for (int i = used; i < TuftCount; i++) if (tufts[i].enabled) tufts[i].enabled = false;
            if (!runnerSeen && runner != null && runner.gameObject.activeSelf) runner.gameObject.SetActive(false);
        }

        /// <summary>멈춘 자리: 듣는 동안 살랑이고, 다가오려 하면 더 크게, 느낌표가 뜨면 뚝 멈춘다(떼라는 신호가 움직임으로도 보이게).</summary>
        private void Rest(CallStop stop, CallSession s, float time, float dt)
        {
            float sway = s.Looking ? 0f : s.Coming ? 0.07f : 0.025f;
            float lean = s.Looking ? 0f : s.Coming ? 1f : 0.55f;
            switch (stop.Cover)
            {
                case CallCover.Grass:
                case CallCover.Open:
                    for (int i = 0; i < StopTufts; i++)
                    {
                        float a = i * Mathf.PI * 2f / StopTufts;
                        Tuft(stop.X + Mathf.Cos(a) * 0.36f, stop.Y + Mathf.Sin(a) * 0.2f, i, Mathf.Sin(time * (s.Coming ? 11f : 3f) + i * 1.7f) * lean, 1f);
                    }
                    break;
                case CallCover.Water:
                    if (!s.Looking) Ripple(stop.X, stop.Y, s.Coming ? dt : dt * 0.35f);
                    break;
                case CallCover.Mushroom:
                    mushrooms[stop.Spot].transform.position = mushroomAt[stop.Spot] + new Vector2(Units.SnapToRender(Mathf.Sin(time * 16f) * sway), 0f);
                    break;
            }
        }

        /// <summary>한 구간을 지나간다. 라비 몸이 보였으면 true.</summary>
        private bool Travel(CallPoint[] leg, float t, string speciesKey, float dt)
        {
            float at = t * (leg.Length - 1);
            int i = Mathf.Min(leg.Length - 2, (int)at);
            var a = leg[i];
            var b = leg[i + 1];
            var p = Vector2.Lerp(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y), at - i);
            var dir = new Vector2(b.X - a.X, b.Y - a.Y);
            float gap = Mathf.Max(0.05f, dir.magnitude);
            dir /= gap;
            Grass(leg, at, gap);
            if (a.Ground == CallGround.Water) Ripple(p.x, p.y, dt);
            if (a.Ground != CallGround.Road && a.Ground != CallGround.Bare) return false;
            if (runner == null) runner = Actor.Create(transform, "CallRunner", speciesKey, p, "s");
            if (!runner.gameObject.activeSelf) runner.gameObject.SetActive(true);
            runner.transform.position = p;
            runner.Moving = true;
            runner.WalkFps = 12;
            runner.Face(dir);
            return true;
        }

        /// <summary>지나가는 자리 둘레의 풀이 양옆으로 벌어졌다가 가라앉는다.</summary>
        private void Grass(CallPoint[] leg, float at, float gap)
        {
            for (int i = 0; i < leg.Length && used < TuftCount - 1; i++)
            {
                if (leg[i].Ground != CallGround.Grass || i % 2 != 0) continue;
                float d = (at - i) * gap; // 양수면 이미 지나간 자리
                if (d < -grassAhead || d > grassBehind) continue;
                // 흐린 채로 있으면 잔디에 묻히니 빨리 또렷해지고, 끝에서만 사라진다.
                float show = 2.5f * (d < 0 ? 1f + d / grassAhead : 1f - d / grassBehind);
                float part = 0.12f + 0.2f * Mathf.Clamp01(1f - Mathf.Abs(d) / 0.7f);
                var n = i + 1 < leg.Length ? leg[i + 1] : leg[i - 1];
                float nx = -(n.Y - leg[i].Y), ny = n.X - leg[i].X, len = Mathf.Max(0.01f, Mathf.Sqrt(nx * nx + ny * ny));
                nx *= part / len;
                ny *= part * 0.6f / len;
                // 지나는 몸에 밀려 바깥으로 누웠다가, 지나간 뒤 천천히 일어선다.
                float push = Mathf.Clamp01(1f - Mathf.Abs(d) / 1.2f) * (nx < 0f ? -1f : 1f);
                Tuft(leg[i].X + nx, leg[i].Y + ny, i, push, show);
                Tuft(leg[i].X - nx, leg[i].Y - ny, i + 1, -push, show);
            }
        }

        /// <summary>놀라 달아남: 지나온 길을 거꾸로 훑는다. 몸은 보이지 않게 풀과 물만 움직인다.</summary>
        private void Flee(CallRoute route, int fromStop, float t)
        {
            float whole = (1f - t) * fromStop;
            int k = Mathf.Min(fromStop - 1, (int)whole);
            var leg = route.Legs[k];
            float at = (whole - k) * (leg.Length - 1);
            Grass(leg, at, 0.25f);
            var p = leg[Mathf.Clamp((int)at, 0, leg.Length - 1)];
            if (p.Ground == CallGround.Water) Ripple(p.X, p.Y, Time.deltaTime);
        }

        private void Tuft(float x, float y, int variant, float lean, float alpha)
        {
            if (used >= TuftCount) return;
            var sr = tufts[used++];
            sr.sprite = tuftSprites[variant % CallGrassArt.Variants * CallGrassArt.Leans + CallGrassArt.LeanStep(lean)];
            sr.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(alpha));
            sr.transform.position = new Vector3(Units.SnapToRender(x), Units.SnapToRender(y) + GrassTufts.HabitatSortRise, 0f);
            sr.enabled = true;
        }

        private void Ripple(float x, float y, float dt)
        {
            rippleWait -= dt;
            if (rippleWait > 0f) return;
            rippleWait = rippleEvery;
            var r = ripples[nextRipple];
            rippleAge[nextRipple] = 0f;
            r.transform.position = new Vector3(Units.SnapToRender(x), Units.SnapToRender(y), 0f);
            r.enabled = true;
            nextRipple = (nextRipple + 1) % RippleCount;
        }

        private void UpdateRipples(float dt)
        {
            for (int i = 0; i < RippleCount; i++)
            {
                if (!ripples[i].enabled) continue;
                rippleAge[i] += dt;
                float k = rippleAge[i] / rippleSeconds;
                if (k >= 1f) { ripples[i].enabled = false; continue; }
                ripples[i].sprite = rippleSprites[Mathf.Min(RippleSizes - 1, (int)(k * RippleSizes))];
                ripples[i].color = new Color(1f, 1f, 1f, 0.75f * (1f - k));
            }
        }

        private void OnDestroy()
        {
            // 코드로 만든 그림은 Unity가 저절로 지우지 않는다.
            Drop(rippleSprites);
            Drop(tuftSprites);
        }

        private static void Drop(Sprite[] made)
        {
            foreach (var s in made)
            {
                if (s == null) continue;
                Destroy(s.texture);
                Destroy(s);
            }
        }
    }
}
