// 역할: 새로 시작할 때 보이는 도입 장면. 화면 전체에 수채 그림 4장을 천천히 확대·이동하며 보여 주고,
//       금빛 음표가 장면 분위기대로 흐르며(밤하늘 띠 → 내려앉음 → 흩어짐 → 피어오름) 아래에 자막 두 줄이 차례로 뜬다.
// 붙이는 곳: 없음 (메뉴 화면). StoryDirector.ShowIntro가 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인 키·클릭 = 다음 장면(마지막 장면이면 닫기), Esc = 남은 장면을 건너뛰고 닫기. 가만히 두면 장면마다 저절로 넘어간다.
// 시간·움직임·자막 밝기·음표 흐름은 엔진 없는 규칙(StoryFilmRules)이 정하고, 여기서는 그리기·입력·소리만 맡는다.
// 그림: Resources/StoryFilm/scene1~4.bytes(JPG 바이트). 그림 자산(.png + Unity .meta)으로 두지 않는 이유는
//       PortraitPngLoader와 같다(클라우드에서 만든 그림 .meta를 Unity가 다시 써서 변경 목록에 뜬다, 작업 규칙 4번).
// 영상: 시험판(에디터·개발 빌드)에서는 영상이 있는 장면을 그림 대신 영상으로 보인다(StoryFilmVideo). 출시판은 늘 그림.
// 성능: 그림 4장은 열 때 한 번 풀고 닫을 때 지운다. 음표는 정해진 크기 배열을 돌려 쓴다(매 프레임 할당 없음, 작업 규칙 1번).
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class StoryFilmScreen : MenuScreen
    {
        // 자막 칸 최대 너비(논리 픽셀). 바꾸면 tools/fonts/check_text_widths.py의 story.film 줄도 고친다.
        public const int CaptionMaxW = 860;
        // 자막 아래 끝이 화면 아래 키 안내 띠 위에 오게 비우는 높이(논리 픽셀).
        private const int CaptionBottomGap = 44;
        private const int CaptionStep = 2; // 글자 단계(1~5): 본문보다 한 단계 크게, 그림 위에서도 읽히게

        // 음표 빛깔: 시안 #ffe39a(밝은 금빛), 흩어지는 장면은 바랜 금빛 #d9c9a0.
        private static readonly Color NoteGold = new Color(1f, 0.89f, 0.60f);
        private static readonly Color NoteFaded = new Color(0.85f, 0.79f, 0.63f);

        private readonly Texture2D[] images = new Texture2D[StoryFilmRules.SceneCount];
        private readonly StoryFilmMote[] motes = new StoryFilmMote[StoryFilmRules.MaxMotes];
        private int moteCount;
        private uint rng = 0x2F6E2B1u;
        private float spawnTimer;

        private int scene;
        private float sceneTime;
        private int previousScene = -1; // 겹쳐 바뀌는 동안 아래에 깔 앞 장면
        private string line1, line2, keyConfirm, actNext, keyCancel, actSkip;
        private int measuredFor = -1, measuredW = -1;
        private float line1H, line2H; // 논리 픽셀

        private Texture2D noteSingle, noteDouble, shade;
        private StoryFilmVideo video;
        private readonly bool[] onVideo = new bool[StoryFilmRules.SceneCount]; // 장면마다 영상으로 시작했는지(도중에 그림으로 바뀌어 튀지 않게)
        private bool started; // 첫 장면이 시작됐는지(영상 준비를 잠깐 기다린다)
        private float waited;
        // 도입 동안 다른 화면(새로 시작한 마을)이 튼 곡을 기억했다가 닫을 때 돌려놓는다.
        private string musicToRestore;

        /// <summary>그림 4장을 다 읽었는지. 하나라도 없으면 StoryDirector가 예전 글 창으로 보인다.</summary>
        public bool Ready { get; private set; }

        public StoryFilmScreen()
        {
            Ready = true;
            for (int i = 0; i < images.Length; i++)
            {
                images[i] = LoadJpg(StoryFilmRules.ImagePaths[i]);
                if (images[i] == null) Ready = false;
            }
            if (!Ready) ReleaseTextures();
        }

        // 튜토리얼 설명 카드·예전 이야기 창과 같은 이유로 멈춘다(보는 동안 세계가 움직이지 않게).
        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        // 고를 칸이 없다: 확인 키·클릭은 Tick·OnMouseClickOutside가 직접 받는다.
        public override int ItemCount { get { return 0; } }
        public override UiRect ItemRect(int index) { return default(UiRect); }
        protected override void Activate(int index) { }

        public override void OnOpen()
        {
            base.OnOpen();
            noteSingle = MakeMask(SingleNoteMask);
            noteDouble = MakeMask(DoubleNoteMask);
            shade = MakeShade();
            musicToRestore = null;
            video = new StoryFilmVideo();
            HoldLullaby();
        }

        public override void OnClose()
        {
            // 도입 동안 마을이 정한 곡(없으면 그대로)으로 돌려놓는다.
            if (musicToRestore != null) AudioService.PlayMusic(musicToRestore);
            if (video != null) video.Dispose();
            video = null;
            ReleaseTextures();
            if (noteSingle != null) Object.Destroy(noteSingle);
            if (noteDouble != null) Object.Destroy(noteDouble);
            if (shade != null) Object.Destroy(shade);
            noteSingle = noteDouble = shade = null;
        }

        public override void Refresh()
        {
            line1 = Loc.Get(StoryFilmRules.CaptionKeys[scene * 2]);
            line2 = Loc.Get(StoryFilmRules.CaptionKeys[scene * 2 + 1]);
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actNext = Loc.Get("story.next");
            keyCancel = GameInput.KeyLabel(GameInput.Cancel);
            actSkip = Loc.Get("story.skip");
            measuredFor = -1; // 언어가 바뀌면 자막 높이를 다시 잰다
        }

        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime; // 게임이 멈춰 있어도(timeScale 0) 장면은 흐른다
            HoldLullaby();
            if (!started)
            {
                waited += dt;
                if (video.Loading(scene) && waited < StoryFilmRules.VideoWaitSeconds)
                {
                    if (GameInput.Cancel.WasPressedThisFrame()) Back(); // 기다리는 동안에도 건너뛸 수 있다
                    return;
                }
                started = true;
                onVideo[scene] = video.Begin(scene);
            }
            sceneTime += dt;
            // 겹쳐 바뀌기가 끝나면 앞 장면 영상은 더 안 보인다.
            if (previousScene >= 0 && StoryFilmRules.SceneAlpha(sceneTime) >= 1f) video.Release(previousScene);
            if (!OnVideo(scene)) StepMotes(dt); // 영상에는 음표가 이미 그려져 있다
            if (StoryFilmRules.SceneDone(sceneTime)) { NextScene(); return; }
            if (GameInput.Confirm.WasPressedThisFrame()) { UiAudio.Play(UiSfx.Confirm); NextScene(); }
            else if (GameInput.Cancel.WasPressedThisFrame()) Back();
        }

        // 화면 어디를 눌러도 다음 장면.
        protected override bool OnMouseClickOutside(Vector2 logical)
        {
            UiAudio.Play(UiSfx.Confirm);
            NextScene();
            return true;
        }

        // Esc: 남은 장면을 건너뛰고 닫는다(다시 뜨지 않는다).
        protected override void Back()
        {
            UiAudio.Play(UiSfx.Back);
            Root.Pop(this);
        }

        private void NextScene()
        {
            if (scene >= StoryFilmRules.SceneCount - 1) { Root.Pop(this); return; }
            started = true; // 준비를 기다리다 바로 넘겨도 다음 장면은 기다리지 않는다
            if (previousScene >= 0) video.Release(previousScene); // 빠르게 넘기면 겹치기가 끝나기 전에 온다
            previousScene = scene;
            scene++;
            onVideo[scene] = video.Begin(scene);
            sceneTime = 0f;
            moteCount = 0; // 앞 장면 음표는 새 흐름과 섞이지 않게 비운다(시안과 같음)
            spawnTimer = 0f;
            Refresh();
        }

        /// <summary>
        /// 도입 동안은 숲속 빈터 밤 곡(자장가)만 들리게 한다. 새로 시작하면 마을이 늦게 열려 자기 곡을 틀 수 있어,
        /// 매 프레임 지금 곡을 보고 자장가가 아니면 그 곡을 기억한 뒤 자장가로 바꾼다(같은 곡이면 PlayMusic은 아무것도 안 한다).
        /// </summary>
        private void HoldLullaby()
        {
            string now = AudioService.CurrentMusicKey;
            if (now == SoundKeys.MusicGladeNight) return;
            if (now != null) musicToRestore = now;
            AudioService.PlayMusic(SoundKeys.MusicGladeNight, 1.2f);
        }

        private void StepMotes(float dt)
        {
            var flow = StoryFilmRules.Flows[scene];
            spawnTimer += dt;
            float every = StoryFilmRules.SpawnInterval(flow);
            while (spawnTimer >= every)
            {
                spawnTimer -= every;
                if (moteCount < motes.Length) motes[moteCount++] = StoryFilmRules.Spawn(flow, ref rng);
            }
            // 사라진 음표는 맨 뒤 것으로 메운다(배열을 새로 만들지 않는다).
            for (int i = moteCount - 1; i >= 0; i--)
            {
                StoryFilmRules.Step(flow, ref motes[i], dt);
                if (!StoryFilmRules.Alive(motes[i])) motes[i] = motes[--moteCount];
            }
        }

        public override void Draw()
        {
            var full = new Rect(0, 0, Screen.width, Screen.height);
            MenuDraw.Backdrop(Color.black);
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            float alpha = StoryFilmRules.SceneAlpha(sceneTime);
            // 앞 장면은 끝난 자리(마지막 움직임)에 멈춘 채 아래에 깔고, 새 장면이 그 위로 짙어진다.
            if (previousScene >= 0 && alpha < 1f) DrawImage(previousScene, StoryFilmRules.SceneSeconds, aspect, 1f, full);
            DrawImage(scene, sceneTime, aspect, alpha, full);
            DrawMotes();
            // 아래쪽을 살짝 어둡게: 밝은 그림 위에서도 자막이 읽히게.
            float shadeH = Screen.height * 0.34f;
            GUI.DrawTexture(new Rect(0, Screen.height - shadeH, Screen.width, shadeH), shade);
            DrawCaptions();
            DrawProgressAndKeys();
        }

        // 영상으로 시작했고 아직 살아 있는지. 트는 중에 오류가 나면 그림으로 돌아간다.
        private bool OnVideo(int index) { return onVideo[index] && video != null && video.Has(index); }

        private void DrawImage(int index, float t, float aspect, float alpha, Rect full)
        {
            bool film = OnVideo(index);
            Texture tex = film ? video.Frame(index) : images[index];
            if (tex == null) return;
            float x, y, w, h;
            if (film) StoryFilmRules.Cover(aspect, (float)tex.width / tex.height, out x, out y, out w, out h);
            else StoryFilmRules.Crop(index, t, aspect, (float)tex.width / tex.height, out x, out y, out w, out h);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            // 그림 좌표는 아래가 0이라 위 기준 y를 뒤집는다.
            GUI.DrawTextureWithTexCoords(full, tex, new Rect(x, 1f - y - h, w, h));
            GUI.color = old;
        }

        private void DrawMotes()
        {
            var flow = StoryFilmRules.Flows[scene];
            Color baseColor = flow == StoryFilmFlow.Scatter ? NoteFaded : NoteGold;
            float unit = Screen.height / 540f; // 시안 크기(960×540 기준)를 화면에 맞춘다
            var old = GUI.color;
            for (int i = 0; i < moteCount; i++)
            {
                var m = motes[i];
                float a = StoryFilmRules.MoteAlpha(flow, m);
                if (a <= 0.01f) continue;
                var tex = m.Double ? noteDouble : noteSingle;
                float h = m.Size * 2.2f * unit;
                float w = h * tex.width / tex.height;
                float cx = m.X * Screen.width, cy = m.Y * Screen.height;
                // 은은한 빛: 같은 음표를 크게 흐리게 한 번 더(번쩍임 없이 부드럽게, 작업 규칙 10번).
                GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, a * 0.25f);
                GUI.DrawTexture(new Rect(cx - w * 0.8f, cy - h * 0.8f, w * 1.6f, h * 1.6f), tex);
                GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                GUI.DrawTexture(new Rect(cx - w / 2, cy - h / 2, w, h), tex);
            }
            GUI.color = old;
        }

        private void DrawCaptions()
        {
            int lw = MenuDraw.LogicalWidth, lh = MenuDraw.LogicalHeight;
            int capW = Mathf.Min(CaptionMaxW, lw - 40);
            var st = MenuDraw.Style(CaptionStep, TextAnchor.UpperCenter);
            st.wordWrap = true;
            if (measuredFor != scene || measuredW != capW)
            {
                // 자막 높이는 장면·화면 너비·언어가 바뀔 때만 잰다(작업 규칙 2번: 길이가 바뀌는 글은 높이를 재서 놓는다).
                float s = MenuDraw.Scale;
                line1H = Mathf.Max(16f, Hud.TextHeight(line1, st, capW * s) / s);
                line2H = Mathf.Max(16f, Hud.TextHeight(line2, st, capW * s) / s);
                measuredFor = scene;
                measuredW = capW;
            }
            int x = (lw - capW) / 2;
            int y2 = Mathf.RoundToInt(lh - CaptionBottomGap - line2H);
            int y1 = Mathf.RoundToInt(y2 - 4 - line1H);
            DrawLine(new UiRect(x, y1, capW, Mathf.CeilToInt(line1H)), line1, st, StoryFilmRules.CaptionAlpha(0, sceneTime));
            DrawLine(new UiRect(x, y2, capW, Mathf.CeilToInt(line2H)), line2, st, StoryFilmRules.CaptionAlpha(1, sceneTime));
            st.wordWrap = false; // 같이 쓰는 스타일이라 되돌린다
        }

        private static void DrawLine(UiRect r, string text, GUIStyle st, float a)
        {
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a); // 테 둘레와 글을 같이 옅게(글만 옅으면 검은 테가 먼저 보인다)
            MenuDraw.OutlinedText(r, text, st, MenuDraw.TextColor);
            GUI.color = old;
        }

        private void DrawProgressAndKeys()
        {
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            // 왼쪽 아래 장면 점(지금 장면 금빛).
            for (int i = 0; i < StoryFilmRules.SceneCount; i++)
                MenuDraw.Fill(new UiRect(bar.X + 12 + i * 10, bar.Y + bar.H / 2 - 2, 5, 5), i == scene ? MenuDraw.AccentText : MenuDraw.DimTextColor);
            // 오른쪽 아래 키 안내(지금 설정된 키 글자).
            int total = MenuDraw.KeyHintWidth(keyConfirm, actNext) + MenuDraw.KeyHintWidth(keyCancel, actSkip);
            int x = bar.Right - total - 8;
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actNext);
            MenuDraw.KeyHint(x, bar.Y, keyCancel, actSkip);
        }

        private static Texture2D LoadJpg(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            bool ok = tex.LoadImage(asset.bytes, true); // true: 다 읽은 뒤 CPU 사본을 버려 메모리를 아낀다
            Resources.UnloadAsset(asset);
            if (!ok) { Object.Destroy(tex); return null; }
            tex.name = resourcePath;
            tex.filterMode = FilterMode.Bilinear; // 매끈한 수채 그림: 확대해도 계단이 보이지 않게
            tex.wrapMode = TextureWrapMode.Clamp;  // 가장자리 반대편 색이 번져 들어오지 않게
            return tex;
        }

        private void ReleaseTextures()
        {
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null) Object.Destroy(images[i]);
                images[i] = null;
            }
        }

        // 음표 모양(#=칠함). 글꼴에 ♪가 없는 언어도 있어 코드로 그린다. 작은 그림을 부드럽게(Bilinear) 키워 수채 느낌을 맞춘다.
        private static readonly string[] SingleNoteMask =
        {
            ".....#...",
            ".....##..",
            ".....#.#.",
            ".....#..#",
            ".....#..#",
            ".....#.#.",
            ".....#...",
            ".....#...",
            ".....#...",
            "..####...",
            ".#####...",
            "######...",
            ".####....",
            "..##.....",
        };

        private static readonly string[] DoubleNoteMask =
        {
            "....########",
            "....########",
            "....#......#",
            "....#......#",
            "....#......#",
            "....#......#",
            "....#......#",
            "....#......#",
            "..###....###",
            ".####...####",
            "#####..#####",
            ".###....###.",
        };

        private static Texture2D MakeMask(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length, pad = 1; // 가장자리 여백 한 칸: 부드럽게 키울 때 잘리지 않게
            var tex = new Texture2D(w + pad * 2, h + pad * 2, TextureFormat.RGBA32, false);
            var px = new Color32[tex.width * tex.height];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (rows[y][x] == '#') px[(h - 1 - y + pad) * tex.width + x + pad] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>아래로 갈수록 어두워지는 띠(위 투명 → 아래 검정 55%).</summary>
        private static Texture2D MakeShade()
        {
            const int h = 32;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            var px = new Color32[h];
            for (int y = 0; y < h; y++)
            {
                float u = 1f - y / (float)(h - 1); // 그림 좌표는 아래가 0: 아래(y=0)가 가장 진하다
                px[y] = new Color32(0, 0, 0, (byte)(140 * u * u));
            }
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            return tex;
        }
    }
}
