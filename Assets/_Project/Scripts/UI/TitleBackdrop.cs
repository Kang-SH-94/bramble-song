// 역할: 타이틀 화면 뒤 그림. 밤 숲의 덤불 실루엣 겹을 코드로 그린 작은 텍스처(픽셀)를 화면에 정수배로 키워 깐다.
// 붙이는 곳: 없음 (정적 도구). 그림 스레드의 타이틀 그림(ui.title.backdrop)이 있으면 그걸 깔고, 없으면 코드로 그린 그림을 깐다.
// 텍스처는 한 번만 만들고 다시 쓴다. 저장하지 않는다 (코드로 만드는 결과물은 git에 올리지 않는다).
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class TitleBackdrop
    {
        private const int TexW = 240, TexH = 135; // 480×270 세계 화면의 절반. 1080p에서 8배라 픽셀이 큼직하게 보인다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            texture = null;
        }

        /// <summary>그림 스레드의 타이틀 그림 키 (240×135, 글자 없음).</summary>
        public const string ArtKey = "ui.title.backdrop";

        public static void Draw(int logicalW, int logicalH)
        {
            // 그림 표가 있으면(그림 만들기 메뉴를 돌렸으면) 그림 스레드의 타이틀 그림을 쓴다.
            // Provider를 직접 묻는 이유: SpriteRegistry.Get은 그림이 없을 때 임시 덩어리를 주는데, 타이틀엔 코드 배경이 낫다.
            var art = SpriteRegistry.Provider != null ? SpriteRegistry.Provider(ArtKey) : null;
            if (art != null) { DrawSprite(art); return; }
            if (texture == null) texture = Build();
            // 화면비가 달라도(21:9 등) 비율을 지키고 넘치는 쪽은 잘라서 채운다. 빈 곳은 하늘색으로.
            MenuDraw.FillScreen(new Rect(0, 0, Screen.width, Screen.height), Sky(0.5f));
            float scale = Mathf.Max((float)Screen.width / TexW, (float)Screen.height / TexH);
            float s = Mathf.Ceil(scale); // 정수배로 키워 픽셀 크기를 고르게
            float w = TexW * s, h = TexH * s;
            GUI.DrawTexture(new Rect((Screen.width - w) / 2, Screen.height - h, w, h), texture);
        }

        /// <summary>
        /// 배경 그림이 화면에 깔린 자리(화면 픽셀). 타이틀 로고(TitleLogo)가 그림 속 목동·라비 자리에 맞춰 놓이도록 같은 계산을 쓴다.
        /// 그림 스레드 그림(480×270)은 가운데 기준, 코드 그림(240×135)은 아래 기준으로 깐다(Draw와 같다).
        /// </summary>
        public static Rect ArtScreenRect()
        {
            var art = SpriteRegistry.Provider != null ? SpriteRegistry.Provider(ArtKey) : null;
            if (art != null)
            {
                var tr = art.textureRect;
                float scale = Mathf.Ceil(Mathf.Max(Screen.width / tr.width, Screen.height / tr.height));
                float w = tr.width * scale, h = tr.height * scale;
                return new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
            }
            float s = Mathf.Ceil(Mathf.Max((float)Screen.width / TexW, (float)Screen.height / TexH));
            return new Rect((Screen.width - TexW * s) / 2, Screen.height - TexH * s, TexW * s, TexH * s);
        }

        private static void DrawSprite(Sprite art)
        {
            var tr = art.textureRect;
            float scale = Mathf.Ceil(Mathf.Max(Screen.width / tr.width, Screen.height / tr.height)); // 정수배로 키워 픽셀을 고르게
            float w = tr.width * scale, h = tr.height * scale;
            MenuDraw.FillScreen(new Rect(0, 0, Screen.width, Screen.height), Sky(0.5f));
            var tex = art.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            // 넘치는 쪽은 가운데를 기준으로 잘린다 (21:9면 위아래, 16:10이면 양옆).
            GUI.DrawTextureWithTexCoords(new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h), tex, uv);
        }

        private static Color Sky(float t)
        {
            // 위는 깊은 남청, 아래는 이끼빛. 채도를 낮췄다.
            return Color.Lerp(new Color(0.09f, 0.12f, 0.17f), new Color(0.12f, 0.18f, 0.15f), t);
        }

        private static Texture2D Build()
        {
            var tex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "TitleBackdrop",
            };
            var px = new Color32[TexW * TexH];
            // 빛은 왼쪽 위 달에서 온다 (한 화면 한 방향 빛, 작업 규칙 10번).
            var rnd = new System.Random(20261213); // 같은 그림이 나오게 고정 씨앗
            for (int y = 0; y < TexH; y++)
            {
                float t = (float)y / TexH;
                Color sky = Sky(1f - t);
                for (int x = 0; x < TexW; x++) px[y * TexW + x] = sky;
            }
            // 별: 드물게, 흐리게 (깜빡이지 않는다)
            for (int i = 0; i < 70; i++)
            {
                int x = rnd.Next(TexW), y = TexH - 1 - rnd.Next(TexH / 2);
                px[y * TexW + x] = new Color(0.75f, 0.76f, 0.7f, 1f) * (0.5f + (float)rnd.NextDouble() * 0.3f);
            }
            // 달
            Disc(px, 40, TexH - 28, 9, new Color(0.86f, 0.84f, 0.72f));
            Disc(px, 44, TexH - 26, 8, Sky(0.1f)); // 초승달 모양으로 깎기
            // 덤불 실루엣 세 겹: 멀수록 밝고 흐리게, 가까울수록 진하게
            Ridge(px, rnd, 46, 10, new Color(0.13f, 0.19f, 0.17f));
            Ridge(px, rnd, 30, 14, new Color(0.09f, 0.14f, 0.11f));
            Ridge(px, rnd, 14, 9, new Color(0.05f, 0.08f, 0.06f));
            // 가까운 덤불의 가시 덩굴 끝 (픽셀 점)
            for (int x = 2; x < TexW; x += 3 + rnd.Next(5))
            {
                int top = TopOf(px, x, new Color(0.05f, 0.08f, 0.06f));
                if (top > 0 && top + 1 < TexH) px[(top + 1) * TexW + x] = new Color(0.05f, 0.08f, 0.06f);
            }
            // 반딧불 몇 개: 따뜻한 색 작은 점 (번쩍이지 않게 고정)
            for (int i = 0; i < 14; i++)
            {
                int x = rnd.Next(TexW), y = 10 + rnd.Next(40);
                px[y * TexW + x] = new Color(0.93f, 0.82f, 0.45f);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true); // 다 그린 뒤 CPU 쪽 사본은 버린다 (메모리 절약)
            return tex;
        }

        private static void Disc(Color32[] px, int cx, int cy, int r, Color c)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r) Set(px, cx + x, cy + y, c);
        }

        private static void Ridge(Color32[] px, System.Random rnd, int baseHeight, int bump, Color c)
        {
            // 덤불 둔덕: 높이를 조금씩 오르내리며 둥근 덩어리를 겹친다 (반듯한 선이 되지 않게).
            float h = baseHeight;
            for (int x = 0; x < TexW; x++)
            {
                h += (float)(rnd.NextDouble() - 0.5) * 2.2f;
                h = Mathf.Clamp(h, baseHeight - bump * 0.5f, baseHeight + bump);
                int top = Mathf.RoundToInt(h + Mathf.Sin(x * 0.35f) * 1.5f);
                for (int y = 0; y < top && y < TexH; y++) Set(px, x, y, c);
            }
        }

        private static int TopOf(Color32[] px, int x, Color c)
        {
            Color32 target = c;
            for (int y = TexH - 1; y >= 0; y--)
            {
                var p = px[y * TexW + x];
                if (p.r == target.r && p.g == target.g && p.b == target.b) return y;
            }
            return -1;
        }

        private static void Set(Color32[] px, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= TexW || y >= TexH) return;
            px[y * TexW + x] = c;
        }
    }
}
