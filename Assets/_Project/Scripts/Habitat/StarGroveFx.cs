// 역할: 별빛 숲 이야기의 한 번짜리 연출을 세계 위(HUD 아래)에 그린다.
//   가. 별똥별 꼬리·땅에 남은 빛·흙먼지  나. 별 조각이 떠올라 목동에게 날아옴
//   다. 반딧불사슴의 빛점이 하늘로 올라 별자리로 이어짐(가락 배움)  라. 빛 기둥 + 별자리 선 + 별빛으로 바뀌는 화면(숲 들어가기)
// 붙이는 곳: HabitatController가 서식지를 열 때 자기 게임 오브젝트에 붙인다(서식지가 끝날 때까지 꺼지지 않는 곳, 작업 규칙).
// 왜 OnGUI(HUD 층)인가: 시간대 빛이 세계 그림 전체에 밤 색을 곱해, 세계 그림으로 그린 빛은 밤에 묻힌다(작업 규칙: 밤에도 보여야 하는 표시는 HUD 층).
// 승인된 시안: /mnt/project-files/mockups/star-grove (사용자 12-18 "그 디자인대로").
// 번쩍임 없이 알파만 천천히 바꾼다(작업 규칙 10번 눈 피로). 매 프레임 새 메모리를 쓰지 않는다(배열은 처음에 한 번).
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public sealed class StarGroveFx : MonoBehaviour
    {
        [SerializeField, Tooltip("별·빛 색(흰 금빛)")] private Color gold = new Color(1f, 0.93f, 0.67f, 1f);
        [SerializeField, Tooltip("별자리 선 색(푸른 흰빛)")] private Color pale = new Color(0.89f, 0.93f, 1f, 1f);
        [SerializeField, Tooltip("별빛 숲으로 바뀔 때 화면을 덮는 색")] private Color starlight = new Color(0.77f, 0.82f, 0.94f, 1f);

        private Texture2D soft;    // 가운데가 밝고 가장자리로 흐려지는 동그라미(코드로 한 번 만든다)
        private HabitatController ctrl;

        // 가. 별똥별
        private bool meteorOn;
        private Vector3 meteorAt, fallFrom;
        private float fallStart = -1f, fallLength, landedAt = -1f;
        // 나. 별 조각
        private float fragmentStart = -1f;
        private const float FragmentSeconds = 0.8f;
        // 다. 별자리(가락 배움)
        private float constStart = -1f;
        private Vector3 constOrigin;
        private bool constWaitResult;
        // 라. 빛 기둥
        private float pillarStart = -1f;
        // 숲에 들어온 뒤 별빛이 걷힘
        private float fadeInStart = -1f;

        // 반딧불사슴 몸의 빛점(발밑 기준 타일)과 하늘에 그릴 별자리 자리(같은 기준). 시안 다 그대로.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Vector2[] Dots = { new Vector2(-0.75f, 2.1f), new Vector2(-0.25f, 2.6f), new Vector2(0.4f, 2.4f), new Vector2(0.9f, 1.9f), new Vector2(0.1f, 1.5f) };
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Vector2[] Sky = { new Vector2(-3.7f, 6f), new Vector2(-1.9f, 7f), new Vector2(0f, 6.5f), new Vector2(1.8f, 7.2f), new Vector2(3.5f, 6f) };
        // 빛 기둥 꼭대기에서 퍼지는 별자리 선(기둥 꼭대기 기준 타일).
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Vector2[] PillarSky = { new Vector2(0f, 0f), new Vector2(-3.1f, 1.3f), new Vector2(-6.9f, 0.6f), new Vector2(3.1f, 1.6f), new Vector2(6.5f, 0.4f) };
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly int[] PillarLinks = { 0, 1, 1, 2, 0, 3, 3, 4 };
        private readonly Vector2[] pts = new Vector2[5];

        /// <summary>별자리 한 줄이 이어지는 간격(초). 가락 한 토막(2박)과 비슷하게.</summary>
        public const float ConstLinkSeconds = 0.5f;
        /// <summary>빛점이 하늘로 오르는 시간.</summary>
        public const float ConstRiseSeconds = 1.2f;
        /// <summary>빛 기둥이 솟은 뒤 화면이 별빛으로 바뀌기 시작하는 때·걸리는 시간. 합이 HabitatEvents의 들어가기 대기(2.2초) 안.</summary>
        public const float PillarFadeAt = 1.5f, PillarFadeSeconds = 0.7f;

        /// <summary>
        /// 별똥별 길로 숲에 들어가는 중이다: 다음에 열리는 서식지 화면(숲 1구역)이 별빛을 걷어 내며 시작한다.
        /// 구역을 옮기면 서식지 화면을 새로 만들어 이 컴포넌트도 새로 생기므로 static에 둔다.
        /// </summary>
        [NoAutoStaticsCleanup] // 아래 ResetStatics가 Play마다 되돌린다(빠른 Play, 작업 규칙)
        public static bool FadeInNext;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { FadeInNext = false; }

        public void Init(HabitatController owner)
        {
            ctrl = owner;
            const int n = 32;
            soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f - n / 2f) / (n / 2f), dy = (y + 0.5f - n / 2f) / (n / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            soft.SetPixels32(px);
            soft.Apply();
            if (FadeInNext) { FadeInNext = false; GroveFadeIn(); }
        }

        private void OnDestroy()
        {
            if (soft != null) Destroy(soft);
        }

        // ---------- 부르는 곳 ----------

        /// <summary>가. 별똥별이 하늘에서 내려오기 시작했다(from → at, seconds 동안).</summary>
        public void MeteorFalling(Vector3 from, Vector3 at, float seconds)
        {
            fallFrom = from; meteorAt = at; fallLength = seconds; fallStart = Time.time; meteorOn = true; landedAt = -1f;
        }

        /// <summary>가. 별똥별이 땅에 박혔다: 흙먼지 + 땅에 남은 은은한 빛(별똥별이 있는 동안).</summary>
        public void MeteorLanded() { landedAt = Time.time; fallStart = -1f; }

        /// <summary>나. 별 조각을 주웠다: 별똥별 자리에서 떠올라 목동에게 날아온다.</summary>
        public void FragmentPicked() { fragmentStart = Time.time; }

        /// <summary>다. 반딧불사슴이 별자리 가락을 들려준다. 결과 창이 떠 있으면 닫힌 뒤에 시작한다.</summary>
        public void Constellation(Vector3 origin) { constOrigin = origin; constWaitResult = true; constStart = -1f; }

        /// <summary>라. 별자리 가락으로 길이 열렸다: 빛 기둥 → 별자리 선 → 별빛 화면.</summary>
        public void Pillar() { pillarStart = Time.time; FadeInNext = true; }

        /// <summary>별빛 숲에 막 들어왔다: 덮였던 별빛이 천천히 걷힌다.</summary>
        public void GroveFadeIn() { fadeInStart = Time.time; }

        private void Update()
        {
            // 결과 창이 닫힌 뒤 별자리를 시작한다(창 밑에 가려 안 보이면 연출이 헛돈다).
            if (constWaitResult && ctrl != null && ctrl.Phase == HabitatPhase.Explore)
            {
                constWaitResult = false;
                constStart = Time.time;
                if (ctrl.Player != null) constOrigin = ctrl.Player.transform.position + new Vector3(1.6f, 0f, 0f);
            }
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.WorldFx; // 세계 위, HUD 아래. return보다 먼저 정한다(GuiOrder 설명).
            if (Event.current.type != EventType.Repaint || soft == null || ctrl == null) return;
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;
            var view = root.View;
            float now = Time.time;
            // 타일 하나가 화면 몇 픽셀인지(별 크기를 세계 크기에 맞춘다).
            float tile = view.WorldToGui(Vector3.right).x - view.WorldToGui(Vector3.zero).x;

            if (meteorOn) DrawMeteor(view, now, tile);
            if (fragmentStart >= 0f) DrawFragment(view, now, tile);
            if (constStart >= 0f) DrawConstellation(view, now, tile);
            if (pillarStart >= 0f) DrawPillar(view, now, tile);
            if (fadeInStart >= 0f)
            {
                float k = (now - fadeInStart) / 0.8f;
                if (k >= 1f) fadeInStart = -1f;
                else DrawCover(view.ScreenRect, (1f - k) * 0.85f);
            }
        }

        /// <summary>별똥별 이벤트가 끝났다(서식지를 떠남 등): 땅의 빛을 끈다.</summary>
        public void MeteorGone() { meteorOn = false; }

        private void DrawMeteor(LowResView view, float now, float tile)
        {
            if (fallStart >= 0f)
            {
                float k = Mathf.Clamp01((now - fallStart) / fallLength);
                k *= k; // 떨어질수록 빨라진다
                for (int i = 13; i >= 0; i--) // 꼬리: 뒤로 갈수록 작고 흐리게
                {
                    float q = Mathf.Max(0f, k - i * 0.025f);
                    var p = view.WorldToGui(Vector3.Lerp(fallFrom, meteorAt, q));
                    Dot(p, tile * (0.35f - i * 0.018f), pale, 0.55f * (1f - i / 14f));
                }
                Dot(view.WorldToGui(Vector3.Lerp(fallFrom, meteorAt, k)), tile * 0.7f, gold, 0.9f);
                return;
            }
            if (landedAt < 0f) return;
            float t = now - landedAt;
            var c = view.WorldToGui(meteorAt + new Vector3(0f, 0.55f, 0f));
            // 땅에 남은 빛: 박힐 때 조금 밝았다가 은은하게(천천히 숨 쉬듯).
            float glow = 0.3f + 0.25f * Mathf.Clamp01(1f - t / 1.2f) + 0.05f * Mathf.Sin(now * 2f);
            Dot(c, tile * 2.2f, gold, glow);
            if (t < 0.8f) // 흙먼지: 양옆으로 퍼지며 사라진다
            {
                float k = t / 0.8f;
                for (int i = 0; i < 10; i++)
                {
                    float ang = Mathf.PI * (1.05f + 0.9f * i / 9f);
                    float d = (0.35f + 1.6f * k) * tile;
                    var p = view.WorldToGui(meteorAt + new Vector3(0f, 0.15f, 0f)) + new Vector2(Mathf.Cos(ang) * d, -Mathf.Sin(ang) * d * 0.35f);
                    Dot(p, tile * 0.3f, new Color(0.67f, 0.59f, 0.47f, 1f), 0.5f * (1f - k));
                }
            }
        }

        private void DrawFragment(LowResView view, float now, float tile)
        {
            float k = (now - fragmentStart) / FragmentSeconds;
            if (k >= 1f || ctrl.Player == null) { fragmentStart = -1f; return; }
            var to = ctrl.Player.transform.position + new Vector3(0f, 2.2f, 0f);
            var from = meteorAt + new Vector3(0f, 0.8f, 0f);
            for (int i = 3; i >= 0; i--) // 조각을 따라오는 작은 반짝임
            {
                float q = Mathf.Max(0f, k - 0.08f * i);
                var w = Vector3.Lerp(from, to, q) + new Vector3(0f, Mathf.Sin(q * Mathf.PI) * 1.6f, 0f);
                var p = view.WorldToGui(w);
                if (i == 0) { Dot(p, tile * 0.6f, gold, 0.6f); Star(p, tile * 0.35f, gold, 1f); }
                else Star(p, tile * 0.12f, pale, 0.7f - i * 0.2f);
            }
        }

        private void DrawConstellation(LowResView view, float now, float tile)
        {
            float t = now - constStart;
            float links = Mathf.Clamp((t - ConstRiseSeconds) / ConstLinkSeconds, 0f, pts.Length - 1);
            float end = ConstRiseSeconds + ConstLinkSeconds * (pts.Length - 1) + 1.5f;
            if (t > end + 1f) { constStart = -1f; return; }
            float fade = t > end ? 1f - (t - end) : 1f; // 다 이어진 뒤 잠깐 머물다 사라진다
            float rise = Mathf.Clamp01(t / ConstRiseSeconds);
            rise = rise * rise * (3f - 2f * rise);
            for (int i = 0; i < pts.Length; i++)
                pts[i] = view.WorldToGui(constOrigin + (Vector3)Vector2.Lerp(Dots[i], Sky[i], rise));
            int whole = (int)links;
            for (int i = 0; i < whole; i++) Line(pts[i], pts[i + 1], pale, 0.8f * fade, tile);
            if (whole < pts.Length - 1 && links > whole) // 지금 이어지는 줄은 끝까지 자라는 중
                Line(pts[whole], Vector2.Lerp(pts[whole], pts[whole + 1], links - whole), pale, 0.8f * fade, tile);
            float bright = Mathf.Clamp01(t / 0.4f) * fade;
            for (int i = 0; i < pts.Length; i++)
            {
                Dot(pts[i], tile * 0.7f, gold, 0.5f * bright);
                Star(pts[i], tile * (i <= whole && t > ConstRiseSeconds ? 0.32f : 0.22f), gold, bright);
            }
        }

        private void DrawPillar(LowResView view, float now, float tile)
        {
            float t = now - pillarStart;
            var foot = view.WorldToGui(meteorAt + new Vector3(0f, 0.3f, 0f));
            float grow = Mathf.Clamp01(t / 0.8f);
            float height = tile * 9.5f * grow;
            // 빛 기둥: 위로 갈수록 흐려지는 가는 띠 여러 겹(가운데가 밝다).
            for (float y = 0; y < height; y += tile * 0.25f)
            {
                float a = 0.55f * (1f - y / (tile * 9.5f));
                var col = gold; col.a = a;
                GUI.color = col;
                GUI.DrawTexture(new Rect(foot.x - tile * 0.6f, foot.y - y - tile * 0.5f, tile * 1.2f, tile * 0.5f), soft);
            }
            GUI.color = Color.white;
            if (t > 0.7f) // 기둥 꼭대기에서 별자리 선이 하늘로 퍼진다
            {
                float q = Mathf.Clamp01((t - 0.7f) / 0.5f);
                var top = meteorAt + new Vector3(0f, 9.5f, 0f);
                for (int i = 0; i < PillarLinks.Length; i += 2)
                {
                    var a = view.WorldToGui(top + (Vector3)PillarSky[PillarLinks[i]]);
                    var b = view.WorldToGui(top + (Vector3)PillarSky[PillarLinks[i + 1]]);
                    Line(a, Vector2.Lerp(a, b, q), pale, 0.85f, tile);
                }
                if (q >= 1f)
                    for (int i = 1; i < PillarSky.Length; i++) Star(view.WorldToGui(top + (Vector3)PillarSky[i]), tile * 0.3f, gold, 1f);
            }
            if (t > PillarFadeAt) DrawCover(view.ScreenRect, Mathf.Clamp01((t - PillarFadeAt) / PillarFadeSeconds) * 0.85f);
        }

        // ---------- 그리기 도구 ----------

        private void Dot(Vector2 c, float r, Color col, float a)
        {
            if (a <= 0f || r <= 0f) return;
            col.a = a;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), soft);
            GUI.color = Color.white;
        }

        /// <summary>네 갈래 별: 가로·세로로 가늘어지는 막대 + 밝은 가운데.</summary>
        private static void Star(Vector2 c, float arm, Color col, float a)
        {
            col.a = a;
            float w = Mathf.Max(1f, Mathf.Round(arm * 0.25f));
            UiSkin.Fill(new Rect(c.x - arm, c.y - w / 2f, arm * 2f, w), col);
            UiSkin.Fill(new Rect(c.x - w / 2f, c.y - arm, w, arm * 2f), col);
            UiSkin.Fill(new Rect(c.x - w, c.y - w, w * 2f, w * 2f), new Color(1f, 1f, 1f, a));
        }

        /// <summary>가는 선: 화면 1~2픽셀 점을 이어 찍는다(픽셀 글처럼 또렷하게).</summary>
        private static void Line(Vector2 a, Vector2 b, Color col, float alpha, float tile)
        {
            col.a = alpha;
            float w = Mathf.Max(1f, Mathf.Round(tile / 16f));
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, (int)(len / w));
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                UiSkin.Fill(new Rect(p.x, p.y, w, w), col);
            }
        }

        private void DrawCover(Rect area, float a)
        {
            var c = starlight; c.a = a;
            UiSkin.Fill(area, c);
        }
    }
}
