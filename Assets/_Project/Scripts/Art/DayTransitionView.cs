// 역할: 시간대가 바뀌어 화면에 들어올 때(낮 → 저녁 → 밤 → 다음 날 아침) 화면 위쪽에 작은 "하늘 띠"를 잠깐 보여 준다.
// 해가 지평선으로 내려가고 달이 떠오르는 모습을 3초 동안 움직이고, 끝나면 스르르 사라진 뒤 스스로 꺼진다.
// 붙이는 곳: AmbientLightController.EnterTime이 같은 오브젝트에 붙인다. 직접 붙이지 않는다.
// 값 계산(해·달 자리, 하늘 색)은 SkyArcRules(엔진 없는 규칙)에 맡기고 여기서는 그리기만 한다.
// 성능: 그림 2장과 단색 사각형 몇 개라 가볍다. 매 프레임 새 메모리를 만들지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Art
{
    public sealed class DayTransitionView : MonoBehaviour
    {
        /// <summary>해·달이 움직이는 시간(초). 빛 바뀜도 같은 길이로 맞춘다.</summary>
        public const float DurationSeconds = 3f;

        // 하늘 띠 크기(세계 그림판 픽셀). 480×270 화면에서 눈에 띄되 놀이를 가리지 않는 크기.
        private const int BandWidth = 88, BandHeight = 30;
        private const int TopMargin = 34; // 맨 위 안내 글 줄 아래에 둔다
        private const float FadeInSeconds = 0.3f, HoldSeconds = 0.6f, FadeOutSeconds = 0.6f;

        private float startAngle, endAngle, elapsed;
        private Sprite sun, moon;

        public void Begin(TimeSlot from, TimeSlot to)
        {
            SkyArcRules.Span(from, to, out startAngle, out endAngle);
            sun = SpriteRegistry.Provider != null ? SpriteRegistry.Provider("icon.sun") : null;
            moon = SpriteRegistry.Provider != null ? SpriteRegistry.Provider("icon.moon") : null;
            elapsed = 0f;
        }

        private void Update()
        {
            // 일시정지(메뉴)와 상관없이 흐르게 unscaled 시간을 쓴다: 연출이 멈춘 채 화면에 남지 않게.
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= DurationSeconds + HoldSeconds + FadeOutSeconds) enabled = false;
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // 작업 규칙 2번: 어떤 return보다 먼저
            if (!enabled || Event.current.type != EventType.Repaint) return;
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;

            float alpha = Mathf.Clamp01(elapsed / FadeInSeconds);
            float fadeStart = DurationSeconds + HoldSeconds;
            if (elapsed > fadeStart) alpha = 1f - Mathf.Clamp01((elapsed - fadeStart) / FadeOutSeconds);
            if (alpha <= 0f) return;

            float angle = Mathf.Lerp(startAngle, endAngle, SkyArcRules.Ease(elapsed / DurationSeconds));
            var screen = root.View.ScreenRect;
            float px = screen.width / Units.ScreenWidth; // 그림판 1픽셀이 화면에서 차지하는 크기
            float w = BandWidth * px, h = BandHeight * px;
            var band = new Rect(Mathf.Round(screen.x + (screen.width - w) / 2f), Mathf.Round(screen.y + TopMargin * px), w, h);

            var keep = GUI.color;
            // 테두리(먹색) → 하늘 → 지평선 땅 순서로 칠한다
            Fill(new Rect(band.x - px, band.y - px, band.width + 2 * px, band.height + 2 * px), new Color(0.16f, 0.12f, 0.17f, alpha));
            float r, g, b;
            SkyArcRules.SkyColor(angle, out r, out g, out b);
            Fill(band, new Color(r, g, b, alpha));
            float groundH = 5 * px;
            float horizonY = band.yMax - groundH;
            DrawBody(sun, true, SkyArcRules.Sun(angle), band, horizonY, px, alpha);
            DrawBody(moon, false, SkyArcRules.Moon(angle), band, horizonY, px, alpha);
            // 땅은 해·달 위에 칠해 지평선 아래로 내려가는 모습이 가려지게 한다
            Fill(new Rect(band.x, horizonY, band.width, groundH), new Color(0.17f, 0.32f, 0.25f, alpha));
            Fill(new Rect(band.x, horizonY, band.width, px), new Color(0.25f, 0.43f, 0.29f, alpha));
            GUI.color = keep;
        }

        private static void DrawBody(Sprite sprite, bool isSun, SkyBody body, Rect band, float horizonY, float px, float alpha)
        {
            if (!body.Visible) return;
            const int size = 12, sidePad = 8, arcHeight = 17;
            float cx = band.x + (sidePad + body.X * (BandWidth - 2 * sidePad)) * px;
            // 높이 0이면 해·달의 가운데가 지평선에 걸린다 (반쯤 가려진 해 질 녘 모습)
            float cy = horizonY - body.Height * arcHeight * px;
            var rect = new Rect(Mathf.Round(cx - size * px / 2f), Mathf.Round(cy - size * px / 2f), size * px, size * px);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (sprite != null && sprite.texture != null)
            {
                var tex = sprite.texture;
                var tr = sprite.textureRect;
                GUI.DrawTextureWithTexCoords(rect, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            }
            else
            {
                // 그림 표가 없을 때: 해는 노랑, 달은 흰 사각형으로라도 보여 준다
                GUI.color = isSun ? new Color(0.95f, 0.85f, 0.5f, alpha) : new Color(0.95f, 0.93f, 0.85f, alpha);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
            }
        }

        private static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }
    }
}
