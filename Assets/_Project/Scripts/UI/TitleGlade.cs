// 역할: 메인 화면의 숲속 빈터를 그린다(배경, 목동과 라비들, 금빛 로고, 빛 알갱이·꽃잎). 고르는 창(공연 테스트 등)은 배경만 빌려 쓴다.
// 붙이는 곳: 없음 (정적 도구). TitleScreen.Draw가 Ready()를 확인하고 부른다. 규칙·자리는 Logic/TitleGladeRules.
// 그림: Art/Title/Resources/TitleArt/glade_*.bytes. tools/title/build_glade_art.py가 만든다.
// 성능: 그림은 배경 한 장·인물 묶음 한 장·지금 언어 로고 한 장만 풀고, 타이틀을 닫으면 내린다. 그릴 때 새 메모리를 만들지 않는다.
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class TitleGlade
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 예전 타이틀(TitleBackdrop + TitleLogo)이 나온다.</summary>
        public static readonly bool Enabled = true;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D back, cast, logo;
        [NoAutoStaticsCleanup]
        private static readonly AtlasRect[] actors = new AtlasRect[TitleGladeRules.Cast.Length];
        [NoAutoStaticsCleanup]
        private static AtlasRect petal, mote, shade, ticket, ticketOn, band;
        [NoAutoStaticsCleanup]
        private static List<GladePiece> letters;
        [NoAutoStaticsCleanup]
        private static float logoScale = 1f;
        [NoAutoStaticsCleanup]
        private static int logoFor = -1;
        [NoAutoStaticsCleanup]
        private static bool missing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // 지난 Play에서 만든 텍스처는 Play가 끝나며 이미 지워졌다: 참조만 비운다.
            back = cast = logo = null;
            letters = null;
            logoFor = -1;
            missing = false;
        }

        /// <summary>배경만 쓸 수 있는가(고르는 창). 처음 부를 때 읽는다.</summary>
        public static bool BackReady()
        {
            if (!Enabled || missing) return false;
            if (back == null) back = Load("glade_bg");
            missing = back == null;
            return !missing;
        }

        /// <summary>배경과 꽃잎·그림자만 읽는다(로고 빼고). 마을 무대 창이 열릴 때 부르고, 닫히면 Release로 내린다.</summary>
        public static bool SceneReady()
        {
            if (!BackReady()) return false;
            if (cast == null) LoadCast();
            return true;
        }

        /// <summary>배경이 이미 읽혀 있는가. 메인 화면과 무대 창 위에 뜬 창만 참이다(마을의 다른 창이 큰 그림을 새로 읽어 멈칫하지 않게).</summary>
        public static bool BackLoaded { get { return Enabled && back != null; } }

        /// <summary>메인 화면을 그릴 그림이 다 있는가. 하나라도 없으면 false(예전 타이틀로 그린다).</summary>
        public static bool Ready()
        {
            if (!BackReady()) return false;
            if (cast == null) LoadCast();
            if (logoFor != (int)Loc.Current) LoadLogo(Loc.Current);
            missing = cast == null || logo == null;
            return !missing;
        }

        /// <summary>타이틀을 닫을 때 그림을 내린다(합쳐 20MB쯤). 다시 열면 다시 읽는다.</summary>
        public static void Release()
        {
            if (back != null) Object.Destroy(back);
            if (cast != null) Object.Destroy(cast);
            if (logo != null) Object.Destroy(logo);
            back = cast = logo = null;
            letters = null;
            logoFor = -1;
        }

        private static Texture2D Load(string name)
        {
            var asset = Resources.Load<TextAsset>("TitleArt/" + name);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // 밉맵: 작은 창에서 줄여 그려도 자글거리지 않게
            bool ok = tex.LoadImage(asset.bytes, true); // true: 다 읽은 뒤 CPU 쪽 사본을 버려 메모리를 아낀다
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            tex.name = name;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static List<GladePiece> Table(string name, out float scale)
        {
            var asset = Resources.Load<TextAsset>("TitleArt/" + name);
            var list = TitleGladeRules.Parse(asset != null ? asset.text : null, out scale);
            if (asset != null) Resources.UnloadAsset(asset);
            return list;
        }

        private static void LoadCast()
        {
            float unused;
            var table = Table("glade_cast_map", out unused);
            for (int i = 0; i < actors.Length; i++) actors[i] = Find(table, TitleGladeRules.Cast[i].Name);
            petal = Find(table, "petal");
            mote = Find(table, "mote");
            shade = Find(table, "shade");
            ticket = Find(table, "ticket");
            ticketOn = Find(table, "ticket_on");
            band = Find(table, "band");
            cast = Load("glade_cast");
        }

        private static AtlasRect Find(List<GladePiece> table, string name)
        {
            foreach (var p in table) if (p.Name == name) return p.Rect;
            return default(AtlasRect);
        }

        private static void LoadLogo(Language language)
        {
            logoFor = (int)language;
            if (logo != null) Object.Destroy(logo);
            string code = language == Language.English ? "en" : language == Language.Japanese ? "ja" : language == Language.ChineseSimplified ? "zh" : "ko";
            letters = Table("glade_logo_" + code + "_map", out logoScale);
            logo = Load("glade_logo_" + code);
        }

        // 1080 기준 크기 → 화면 픽셀
        private static float K { get { return Screen.height / TitleGladeRules.SceneH; } }

        /// <summary>빈터 배경. 화면을 채우고 아래(풀밭)를 맞춘다. bright를 낮추면 앞에 뜬 창이 돋보인다.</summary>
        public static void DrawBack(float bright = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = Mathf.Max((float)Screen.width / back.width, (float)Screen.height / back.height);
            float w = back.width * k, h = back.height * k;
            var old = GUI.color;
            GUI.color = new Color(bright, bright, bright, 1f);
            GUI.DrawTexture(new Rect((Screen.width - w) / 2, Screen.height - h, w, h), back);
            GUI.color = old;
        }

        /// <summary>목동과 라비들. elapsed = 화면을 연 뒤 지난 시간(연출이 끝난 뒤에도 숨쉬기에 계속 쓴다).</summary>
        public static void DrawCast(float elapsed)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = K, cx = Screen.width / 2f + TitleGladeRules.CastShift(Screen.width / k) * k;
            var old = GUI.color;
            for (int i = 0; i < actors.Length; i++)
            {
                float shown = TitleGladeRules.Actor(i, elapsed);
                if (shown <= 0f || actors[i].W <= 0) continue;
                var a = TitleGladeRules.Cast[i];
                float sx, sy;
                TitleGladeRules.Breath(i, elapsed, out sx, out sy);
                float pop = 0.9f + 0.1f * shown;
                float h = a.Height * k * pop, w = h * actors[i].W / actors[i].H;
                float x = cx + a.X * k, y = a.FootY * k;
                // 그림자는 숨쉬기를 따라 움직이지 않는다(땅에 붙어 있다)
                GUI.color = new Color(1f, 1f, 1f, shown);
                Image(cast, new Rect(x - w * 0.46f, y - 15f * k, w * 0.92f, 28f * k), shade, false);
                w *= sx;
                h *= sy;
                Image(cast, new Rect(x - w / 2, y - h, w, h), actors[i], a.Flip);
            }
            GUI.color = old;
        }

        /// <summary>발밑 그림자(메인 화면 그림이 읽혀 있을 때만).</summary>
        public static void DrawShade(Rect r)
        {
            if (cast != null && Event.current.type == EventType.Repaint) Image(cast, r, shade, false);
        }

        public static void DrawBits(float elapsed)
        {
            if (Event.current.type != EventType.Repaint || cast == null) return;
            float k = K, sceneW = Screen.width / k;
            var old = GUI.color;
            for (int i = 0; i < TitleGladeRules.Motes + TitleGladeRules.Petals; i++)
            {
                var b = TitleGladeRules.Bit(i, elapsed, sceneW);
                bool isPetal = i >= TitleGladeRules.Motes;
                GUI.color = new Color(1f, 1f, 1f, b.Alpha);
                // 꽃잎은 돌리는 대신 폭을 줄였다 늘려 팔랑이게 한다(회전 행렬을 바꾸면 그리기 묶음이 끊긴다)
                float h = b.Size * k, w = isPetal ? h * (0.35f + 0.65f * Mathf.Abs(b.Turn)) : h;
                Image(cast, new Rect(b.X * k - w / 2, b.Y * k - h / 2, w, h), isPetal ? petal : mote, isPetal && b.Turn < 0f);
            }
            GUI.color = old;
        }

        /// <summary>로고 글자가 하나씩 내려앉고 부제가 떠오른다.</summary>
        public static void DrawLogo(float elapsed)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = K, cx = Screen.width / 2f;
            var old = GUI.color;
            int letter = 0;
            for (int i = 0; i < letters.Count; i++)
            {
                var p = letters[i];
                bool sub = p.Name == "sub";
                float shown = sub ? TitleGladeRules.Subtitle(elapsed) : TitleGladeRules.Letter(letter++, elapsed);
                if (shown <= 0f) continue;
                float w = p.Rect.W / logoScale * k, h = p.Rect.H / logoScale * k;
                float drop = sub ? 0f : (1f - shown) * -70f * k;
                GUI.color = new Color(1f, 1f, 1f, shown);
                Image(logo, new Rect(cx + p.X * k - w / 2, p.Y * k - h / 2 + drop, w, h), p.Rect, false);
            }
            GUI.color = old;
        }

        // ---------- 메뉴 부품 ----------
        private static readonly Color PlateFill = new Color32(32, 18, 12, 226), PlateEdge = new Color32(201, 152, 90, 255), PlateLine = new Color32(107, 69, 32, 255), TicketEdge = new Color32(214, 62, 70, 255);

        /// <summary>메뉴 판: 숲이 살짝 비치는 짙은 나무판에 금 테 한 줄, 안쪽 가는 줄 한 줄.</summary>
        public static void DrawPlate(UiRect r)
        {
            var sr = MenuDraw.ToScreen(r);
            HudZones.Mark(sr);
            MenuDraw.FillScreen(sr, PlateFill);
            Edge(sr, 0f, Mathf.Max(1f, 1.5f * MenuDraw.Scale), PlateEdge);
            Edge(sr, 5f * MenuDraw.Scale, Mathf.Max(1f, MenuDraw.Scale), PlateLine);
        }

        private static void Edge(Rect r, float inset, float t, Color c)
        {
            r = new Rect(r.x + inset, r.y + inset, r.width - inset * 2, r.height - inset * 2);
            MenuDraw.FillScreen(new Rect(r.x, r.y, r.width, t), c);
            MenuDraw.FillScreen(new Rect(r.x, r.yMax - t, r.width, t), c);
            MenuDraw.FillScreen(new Rect(r.x, r.y, t, r.height), c);
            MenuDraw.FillScreen(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        public static void DrawBand(UiRect r) { Part(r, band); }

        /// <summary>입장권 단추. 고른 것은 밝은 종이에 붉은 테를 둘러 옆 단추와 확실히 다르게 보인다.</summary>
        public static void DrawTicket(UiRect r, bool on)
        {
            Part(r, on ? ticketOn : ticket);
            if (!on) return;
            float s = MenuDraw.Scale;
            Edge(MenuDraw.ToScreen(r), -2f * s, 2f * s, TicketEdge);
        }

        private static void Part(UiRect r, AtlasRect part)
        {
            if (Event.current.type == EventType.Repaint) Image(cast, MenuDraw.ToScreen(r), part, false);
        }

        // 아틀라스 칸(왼쪽 위 기준 픽셀)을 화면 칸에 그린다. Unity 텍스처 좌표는 아래에서부터라 뒤집는다.
        private static void Image(Texture2D tex, Rect screen, AtlasRect r, bool flip)
        {
            float tw = tex.width, th = tex.height, u = r.X / tw, w = r.W / tw;
            GUI.DrawTextureWithTexCoords(screen, tex, new Rect(flip ? u + w : u, (th - r.Y - r.H) / th, flip ? -w : w, r.H / th));
        }
    }
}
