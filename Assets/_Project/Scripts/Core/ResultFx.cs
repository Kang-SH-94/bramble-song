// 역할: 결과 창(다녀왔어요·길들였어요 등)이 같이 쓰는 작은 그리기 도구 — 반짝이, 뒤 둥근 빛, 발밑 맞춘 그림, 둥근 글꼴 글 모양.
// 붙이는 곳: 없음 (VisitResultWindow·TameResultWindow 같은 결과 창이 부른다).
// 왜: 결과 창마다 같은 연출을 따로 그리면 모양이 조금씩 달라진다. 한곳에 두어 모든 결과 창이 같은 느낌으로 보이게 한다.
//     번쩍임은 넣지 않는다(작업 규칙 10번): 반짝이는 천천히 은은하게 밝아졌다 흐려진다.
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public static class ResultFx
    {
        /// <summary>받침 풀밭 색(라비가 서 있는 자리).</summary>
        public static readonly Color Ground = new Color32(63, 110, 74, 255);

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D glow;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D disk;
        // 둥근 글꼴 글 모양(크기·정렬별로 한 번 만든다)
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<int, GUIStyle> roundStyles = new Dictionary<int, GUIStyle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            glow = disk = null; // DontSave 그림은 Unity null 검사로 다시 만든다
            roundStyles.Clear(); // 지난 Play의 GUI.skin에서 만든 글 모양을 쥐지 않게
        }

        /// <summary>네 갈래 작은 반짝이. strength가 0 이상이면 그 밝기로, 아니면 1.6초에 한 번 천천히 밝아졌다 흐려진다.</summary>
        public static void Sparkle(float x, float y, float s, float t, float phase, float strength = -1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            float a = strength >= 0 ? strength : 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin((t + phase) * 3.9f));
            var c = new Color(1f, 0.95f, 0.78f, a);
            float r = 3 * s;
            x = Mathf.Round(x); y = Mathf.Round(y);
            UiSkin.Fill(new Rect(x - r, y, 2 * r + s, s), c);
            UiSkin.Fill(new Rect(x, y - r, s, 2 * r + s), c);
        }

        /// <summary>가운데가 밝고 가장자리로 흐려지는 둥근 빛(라비 뒤).</summary>
        public static void Glow(Rect r, Color col, float a)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (glow == null) glow = MakeGlow();
            var old = GUI.color;
            GUI.color = new Color(col.r, col.g, col.b, 0.32f * a);
            GUI.DrawTexture(r, glow);
            GUI.color = old;
        }

        /// <summary>꽉 찬 둥근 판(등급 도장 등). 가장자리는 한 겹만 부드럽게.</summary>
        public static void Disk(Rect r, Color col)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0) return;
            if (disk == null) disk = MakeDisk();
            var old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, disk);
            GUI.color = old;
        }

        private static Texture2D MakeDisk()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(N / 2f - d)));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeGlow()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte al = (byte)(255 * Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d));
                    px[y * N + x] = new Color32(255, 255, 255, al);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>그림을 칸 안에 비율대로 넣고 발밑을 칸 바닥에 맞춘다(아이콘은 가운데).</summary>
        public static void SpriteBottom(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            float k = Mathf.Min(box.width / tr.width, box.height / tr.height);
            float design = Units.FitScale(sp, box.width, box.height);
            if (design > 0 && design <= k) k = design; // 정수배로 맞출 수 있으면 픽셀이 고르게
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.yMax - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        /// <summary>둥근 글꼴에 그 글의 모든 글자가 있는지(없으면 본문 글꼴로 그린다: 중국어 鸮처럼 원래 글꼴에 없는 글자).</summary>
        public static bool CanRound(string text)
        {
            return LocFonts.CanRound(text);
        }

        /// <summary>둥근 글꼴 글 모양. roundOk가 거짓이면(글자가 없으면) 굵은 본문 글꼴.</summary>
        public static GUIStyle RoundStyle(int designSize, TextAnchor anchor, bool roundOk)
        {
            var font = LocFonts.RoundCurrent;
            if (!roundOk || font == null) return Hud.Style(designSize <= 20 ? 16 : 20, anchor, true);
            int px = Mathf.RoundToInt(designSize * Hud.UiScale);
            int id = px * 100 + (int)anchor;
            GUIStyle st;
            if (!roundStyles.TryGetValue(id, out st))
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = px, alignment = anchor, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
                roundStyles[id] = st;
            }
            st.font = font;
            return st;
        }

        /// <summary>둥근 도장 한가운데의 등급 글자. 글꼴마다 대문자 높이가 달라 가운데에 오게 옮겨 그린다(RankStampRules).</summary>
        public static void StampLetter(Vector2 center, float r, string text, Color color, float s)
        {
            int size = RankStampRules.SizeFor(text.Length);
            float down = RankStampRules.DownPerSize(Loc.Current, text == "-") * size * s;
            UiSkin.OutlinedLabel(new Rect(center.x - r, center.y - r + down, 2 * r, 2 * r), text, RoundStyle(size, TextAnchor.MiddleCenter, true), color, s * 0.5f);
        }

        /// <summary>창 위 테에 걸친 나무 판 리본 + 둥근 글꼴 큰 제목. 열린 뒤 0.25초 동안 위에서 살짝 내려온다.</summary>
        public static Rect TitleRibbon(Rect window, string title, bool roundOk, float s, float t, float openSeconds)
        {
            var st = RoundStyle(roundOk ? 24 : 20, TextAnchor.MiddleCenter, roundOk);
            float tw = Hud.TextWidth(title, st);
            float rw = Mathf.Max(260 * s, tw + 64 * s);
            var band = new Rect(Mathf.Round(window.center.x - rw / 2), window.y - 14 * s, rw, 44 * s);
            // 리본은 일부러 창 위 테에 걸친다: 칸넘침 검사에서 뺀다(작업 규칙 2번, "길들였어요!"가 칸넘침으로 적혔다).
            HudZones.BeginAllowEdge();
            if (!UiParts.Draw(UiPart.Banner, new Rect(band.x - 34 * s, band.y - 10 * s, band.width + 68 * s, band.height + 16 * s), s, 1.4f)) UiSkin.Frame(band, s, UiSkin.WoodDark);
            float drop = (1f - Mathf.Clamp01((t - openSeconds) / 0.25f)) * 8 * s;
            UiSkin.OutlinedLabel(new Rect(band.x, band.y + 1 * s - drop, band.width, band.height), title, st, UiSkin.TextOnDark, s * 0.5f);
            Sparkle(band.x - 10 * s, band.y + 8 * s, s, t, 0f);
            Sparkle(band.xMax + 10 * s, band.y + 30 * s, s, t, 1.3f);
            Sparkle(band.xMax - 8 * s, band.y - 6 * s, s, t, 2.1f);
            HudZones.EndAllowEdge();
            return band;
        }
    }
}
