// 역할: 타이틀 화면의 "라비 하모니" 로고·부제와 여는 연출을 그린다(정적 도구).
// 붙이는 곳: 없음. TitleScreen.Draw가 배경(TitleBackdrop) 다음에 Draw(지난 시간)를 부른다.
// 그림: Art/Title/Resources/TitleArt/atlas_<언어>.bytes(PNG) + layout_<언어>.txt. tools/title/build_title_art.py가 만든다.
// 시간표·음표 길은 Logic/TitleIntroRules, 자리 표 읽기는 Logic/TitleArtLayout.
// 자리: 설계 화면 960×540은 타이틀 배경 그림과 같은 칸이다. 배경이 깔린 자리(TitleBackdrop.ArtScreenRect)에 그대로 겹쳐
//       그림 속 목동의 피리·사슴·여우 라비 자리에서 리본·음표가 나온다(화면비가 달라도 배경과 함께 움직인다).
// 성능: 아틀라스는 언어가 바뀔 때만 한 장 푼다. 그릴 때는 DrawTextureWithTexCoords만 쓴다(새 메모리 없음, 작업 규칙 1번).
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class TitleLogo
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 예전처럼 글꼴 글자로 제목만 그린다.</summary>
        public static readonly bool Enabled = true;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D atlas;
        [NoAutoStaticsCleanup]
        private static TitleArtLayout layout;
        [NoAutoStaticsCleanup]
        private static int loadedFor = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play에서 만든 텍스처는 Play가 끝나며 이미 지워졌다: 참조만 비운다.
            atlas = null;
            layout = null;
            loadedFor = -1;
        }

        private static readonly Color Gold = new Color(1f, 0.84f, 0.47f);
        private static readonly Color GoldHi = new Color(1f, 0.96f, 0.78f);

        /// <summary>지금 언어의 그림을 (필요하면) 읽는다. 그림이 없거나 깨졌으면 false(타이틀은 글꼴 제목으로 그린다).</summary>
        public static bool Ready()
        {
            if (!Enabled) return false;
            int lang = (int)Loc.Current;
            if (lang != loadedFor) Load(Loc.Current);
            return atlas != null && layout != null && layout.IsValid;
        }

        private static void Load(Language language)
        {
            loadedFor = (int)language;
            if (atlas != null) Object.Destroy(atlas);
            atlas = null;
            layout = null;
            string code = Code(language);
            var text = Resources.Load<TextAsset>("TitleArt/layout_" + code);
            var png = Resources.Load<TextAsset>("TitleArt/atlas_" + code);
            if (text == null || png == null) return;
            layout = TitleArtLayout.Parse(text.text);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(png.bytes, true); // true: 다 읽은 뒤 CPU 쪽 사본을 버려 메모리를 아낀다
            Resources.UnloadAsset(text);
            Resources.UnloadAsset(png);
            if (!ok) { Object.Destroy(tex); return; }
            tex.name = "TitleArt_" + code;
            tex.filterMode = FilterMode.Bilinear; // 매끈한 손글씨 글자(픽셀 그림이 아니다)
            tex.wrapMode = TextureWrapMode.Clamp;
            atlas = tex;
        }

        private static string Code(Language language)
        {
            switch (language)
            {
                case Language.English: return "en";
                case Language.Japanese: return "ja";
                case Language.ChineseSimplified: return "zh";
                default: return "ko";
            }
        }

        /// <summary>연출 elapsed초 장면을 그린다. Ready()가 true일 때만 부른다.</summary>
        public static void Draw(float elapsed)
        {
            var st = TitleIntroRules.At(elapsed);
            var art = TitleBackdrop.ArtScreenRect();
            float k = art.width / layout.CanvasW; // 설계 1px → 화면 픽셀
            var old = GUI.color;

            // ① 오선 리본: 왼쪽(피리 끝)부터 오른쪽으로 펼쳐진다. 그림을 잘라 그린다(늘리지 않는다).
            if (st.Ribbon > 0f)
            {
                var r = layout.Ribbon;
                float shownW = r.W * st.Ribbon;
                var screen = new Rect(art.x + layout.RibbonX * k, art.y + layout.RibbonY * k, shownW / layout.ArtScale * k, r.H / layout.ArtScale * k);
                GUI.DrawTextureWithTexCoords(screen, atlas, Uv(r.X, r.Y, shownW, r.H));
            }

            // ② 부제: 앞 글자부터 차례로 얹힌다. ③ 금빛 '라비'는 흐린 그림 위에 금빛 그림을 겹쳐 물들인다.
            int count = layout.Subtitle.Count;
            int shown = Mathf.CeilToInt(count * st.Subtitle);
            for (int i = 0; i < shown; i++)
            {
                var p = layout.Subtitle[i];
                if (p.Kind == TitleSubKind.Gold && st.Glow > 0f)
                {
                    if (st.Glow < 1f) Piece(art, k, p.Rect, p.X, p.Y, 1f, 1f - st.Glow, Color.white);
                    Piece(art, k, p.Lit, p.X, p.Y, 1f, st.Glow, Color.white);
                }
                else Piece(art, k, p.Rect, p.X, p.Y, 1f, 1f, Color.white);
            }

            // ④ 금빛 음표 두 개가 S자로 날아가 로고 '라비'를 놓는다. 지나간 자리에 짧은 반짝이 꼬리.
            if (st.Curl >= 0f) DrawCurl(art, k, st.Curl);
            int frontCount = layout.Front.Count;
            for (int i = 0; i < frontCount; i++)
            {
                float t = TitleIntroRules.FrontPiece(i, frontCount, st.Front);
                if (t <= 0f) continue;
                var p = layout.Front[i];
                Piece(art, k, p.Rect, p.X, p.Y - (1f - t) * (1f - t) * 18f, 1f, t, Color.white);
            }

            // ⑤ 합주: 라비마다 자기 색 음표를 띄우고, 닿은 자리에서 하모니 조각이 살짝 커지며 피어난다.
            for (int j = 0; j < layout.Back.Count; j++)
            {
                var p = layout.Back[j];
                var v = layout.Voices.Count > 0 ? layout.Voices[j % layout.Voices.Count] : null;
                var col = v != null ? new Color(v[2] / 255f, v[3] / 255f, v[4] / 255f) : Color.white;
                if (st.Ensemble > 0f && st.Ensemble < 1f && v != null) DrawVoiceNote(art, k, j, st.Ensemble, v[0], v[1], p.X, p.Y, col);
                float b = st.Ensemble > 0f ? TitleIntroRules.BackBloom(j, st.Ensemble) : 0f;
                if (b <= 0f) continue;
                if (b < 1f) Ring(art, k, p.X, p.Y, 10f + 40f * b, col, 0.63f * (1f - b));
                Piece(art, k, p.Rect, p.X, p.Y, 0.7f + 0.3f * b, Mathf.Min(1f, b * 1.4f), Color.white);
            }
            GUI.color = old;
        }

        private static void DrawCurl(Rect art, float k, float t)
        {
            float sx = layout.CurlFromX, sy = layout.CurlFromY, dx = layout.CurlToX, dy = layout.CurlToY;
            // 꼬리: 머리에서 가까운 뒤쪽만 남긴다(지나간 자리 뒤쪽은 사라진다)
            for (int i = 0; i < 26; i++)
            {
                float tt = i / 26f * t;
                if (t - tt > 0.45f) continue;
                float x, y;
                TitleIntroRules.CurlPoint(sx, sy, dx, dy, tt, out x, out y);
                float a = 0.59f * (tt / Mathf.Max(0.01f, t));
                float size = i % 3 == 0 ? 4.8f : 3.2f;
                Image(art, k, layout.Dot, x, y, size / 6f, a, GoldHi);
            }
            for (int n = 0; n < 2; n++)
            {
                float tt = t - n * 0.12f;
                if (tt <= 0f || tt >= 1f) continue;
                float x, y;
                TitleIntroRules.CurlPoint(sx, sy, dx, dy, tt, out x, out y);
                Image(art, k, layout.Note, x, y, n == 0 ? 1f : 0.8f, 1f, Gold);
            }
        }

        private static void DrawVoiceNote(Rect art, float k, int j, float ensemble, float sx, float sy, float dx, float dy, Color col)
        {
            float f = TitleIntroRules.NoteFlight(j, ensemble);
            if (f >= 0f && f < 0.35f) Ring(art, k, sx, sy, 6f + 30f * f, col, 0.78f * (1f - f / 0.35f)); // 라비가 소리 내는 순간
            if (f <= 0f || f >= 1f) return;
            for (int n = 1; n < 9; n++)
            {
                float tt = f - n * 0.035f;
                if (tt <= 0f) break;
                float x, y;
                TitleIntroRules.EnsemblePoint(sx, sy, dx, dy, tt, out x, out y);
                Image(art, k, layout.Dot, x, y, (2.2f - n * 0.2f) * 2f / 6f, (170f - n * 18f) / 255f, col);
            }
            float nx, ny;
            TitleIntroRules.EnsemblePoint(sx, sy, dx, dy, f, out nx, out ny);
            Image(art, k, layout.Note, nx, ny, 1.5f, 1f, col);
        }

        private static void Ring(Rect art, float k, float x, float y, float radius, Color col, float alpha)
        {
            if (alpha <= 0f) return;
            Image(art, k, layout.Ring, x, y, radius / 50f, alpha, col); // 그림의 반지름이 50
        }

        /// <summary>아틀라스 조각을 설계 좌표 (x,y) 가운데에 scale배로, alpha·색을 입혀 그린다.</summary>
        private static void Piece(Rect art, float k, AtlasRect r, float x, float y, float scale, float alpha, Color tint)
        {
            Image(art, k, r, x, y, scale, alpha, tint);
        }

        private static void Image(Rect art, float k, AtlasRect r, float x, float y, float scale, float alpha, Color tint)
        {
            if (r.W <= 0 || alpha <= 0f) return;
            float w = r.W / (float)layout.ArtScale * k * scale, h = r.H / (float)layout.ArtScale * k * scale;
            tint.a = alpha;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(art.x + x * k - w / 2f, art.y + y * k - h / 2f, w, h), atlas, Uv(r.X, r.Y, r.W, r.H));
        }

        // 아틀라스 칸(왼쪽 위 기준 픽셀) → 텍스처 좌표(Unity는 아래 기준)
        private static Rect Uv(float x, float y, float w, float h)
        {
            float tw = atlas.width, th = atlas.height;
            return new Rect(x / tw, (th - y - h) / th, w / tw, h / th);
        }
    }
}
