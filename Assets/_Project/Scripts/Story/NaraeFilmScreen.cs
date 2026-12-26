// 역할: "별보다 크게" 퀘스트의 마지막 장면. 노래 전체를 들려주며 미리 만든 영상을 틀고, 그 위에 노래 제목과 가사를 지금 언어로 그린다.
// 붙이는 곳: 없음 (메뉴 화면). StoryDirector.ShowNaraeFilm이 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 보기만 하는 장면이다. Esc나 안내 칸을 꾹 누르기 = 건너뛰기(곡은 이미 열려 있다. 처음 볼 때는 노래 영상이 있다고 알리고 한 번 더 묻는다). 다른 키·클릭은 받지 않는다(실수로 넘어가지 않게).
// 시계: 노래의 실제 위치가 기준이고 영상·글자가 따라간다. 영상을 못 틀면 구간마다 그림 한 장으로 보인다.
// 소리: 장면 동안 이 노래만 들린다(BeginCalmFocus). 게임이 멈춰 있어 소리 시계를 따로 흐르게 한다(SetCalmPlaysWhilePaused).
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Core;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class NaraeFilmScreen : MenuScreen
    {
        private const string TitleKey = "band.song.louderstars";
        private const double StartDelay = 0.2;   // 노래를 조금 뒤에 예약해 첫 박이 잘리지 않게
        private const float KeyShowSeconds = 6f, KeyFadeSeconds = 0.8f; // 건너뛰기 안내는 처음과 마우스를 움직였을 때만
        private const int LyricStep = 3, LyricBigStep = 4; // 글자 단계(1~5)
        private const float LyricCenter = 0.08f; // 가사 첫 줄 가운데(화면 높이에서). 인물이 모두 아래쪽에 있어 하늘 자리에 둔다(사용자가 고른 영상과 같은 자리)
        private const float LyricShrink = 0.89f; // 메뉴 글자 단계보다 조금 작게(고른 영상의 글자 크기)
        private const int TitleSize = 52, SubtitleSize = 18, TitleGap = 5;
        private static readonly Color Glow = new Color(1f, 0.82f, 0.5f);
        private static readonly Color LyricShade = new Color(0.05f, 0.05f, 0.16f); // 큰 가사는 밝은 빛기둥 위에 놓인다: 어두운 번짐이라야 읽힌다

        private readonly Texture2D[] stills = new Texture2D[NaraeFilmRules.SceneCount];
        private NaraeFilmVideo video;
        private BandScore score;
        private SongLyrics lyrics;
        private bool started, heard;
        private float waited, keyLeft = KeyShowSeconds;
        private double startDsp, song;
        private Vector2 lastMouse;

        private readonly SkipHoldKey skip = new SkipHoldKey();
        private bool asking; // 건너뛸지 묻는 창이 위에 떠 있는지
        private readonly bool firstTime;
        private string title, subtitle;
        private string[] titleLetters;
        private float[] titleX;
        private float titleScale = -1;
        private Font subtitleFont;
        private GUIStyle subtitleStyle;
        private readonly GUIStyle[] lyricStyles = new GUIStyle[2], translationStyles = new GUIStyle[2];
        private float lyricScale = -1;

        /// <param name="firstTime">이야기에서 처음 보는 것인지. 그때만 건너뛰기 전에 노래 영상이 있다고 알린다.</param>
        public NaraeFilmScreen(bool firstTime) { this.firstTime = firstTime; }

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return 0; } }
        public override UiRect ItemRect(int index) { return default(UiRect); }
        protected override void Activate(int index) { }

        public override void OnOpen()
        {
            base.OnOpen();
            score = BandScoreBook.Get(BandSongId.LouderStars);
            lyrics = SongLyricSource.For(score);
            AudioService.BeginCalmFocus(null);
            AudioService.SetCalmPlaysWhilePaused(true);
            AudioService.PreloadBandStems(score.StemKeys); // 뒤에서 푼다. 다 풀리면 Tick이 시작 시각을 정한다(공연과 같다)
            video = new NaraeFilmVideo();
        }

        public override void OnClose()
        {
            AudioService.StopBandStems();
            if (!asking) AudioService.SetCalmPlaysWhilePaused(false); // 묻는 동안 이미 놓았다(짝을 맞춘다)
            AudioService.EndCalmFocus();
            video.Dispose();
            for (int i = 0; i < stills.Length; i++)
            {
                if (stills[i] != null) Object.Destroy(stills[i]);
                stills[i] = null;
            }
        }

        public override void Refresh()
        {
            title = Loc.Get(TitleKey);
            // 아래 작은 글: 영어로 하는 사람에게는 노래의 원래 제목(한국어), 나머지는 영어 제목.
            var other = Loc.Current == Language.English ? Language.Korean : Language.English;
            subtitle = Loc.GetIn(TitleKey, other);
            subtitleFont = LocFonts.RoundFor(other);
            titleLetters = new string[title.Length];
            for (int i = 0; i < title.Length; i++) titleLetters[i] = title.Substring(i, 1);
            titleScale = lyricScale = -1; // 언어가 바뀌면 글자 자리와 글꼴을 다시 정한다
            skip.Refresh();
        }

        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            if (asking) // 이 화면이 다시 맨 위로 왔다 = "이어서 보기"
            {
                asking = false;
                AudioService.SetCalmPlaysWhilePaused(true);
                video.Hold(false);
            }
            if (keyLeft > 0) keyLeft -= dt;
            if (skip.Tick())
            {
                if (firstTime) AskSkip();
                else Back(); // 수첩에서 다시 보는 중이면 영상인 것을 아니 바로 닫는다
                return;
            }
            if (skip.Holding) keyLeft = Mathf.Max(keyLeft, KeyShowSeconds / 2); // 짧게 눌러도 "꾹 눌러" 안내가 보이게
            if (!started)
            {
                waited += dt;
                if (!AudioService.BandStemsReady) return; // 노래는 뒤에서 푼다: 다 풀리기 전에 예약하면 늦게 울려 가사가 어긋난다
                if (video.Loading && waited < NaraeFilmRules.VideoWaitSeconds) return;
                started = true;
                startDsp = AudioSettings.dspTime + StartDelay;
                AudioService.ScheduleBandStems(score.StemKeys, startDsp, 1f, 0, 1f);
                return;
            }
            double now;
            if (AudioService.TryGetBandStemTime(out now) && now > 0)
            {
                heard = true;
                song = now;
            }
            // 노래를 못 읽었거나 끝난 뒤에는 화면 시계로 이어 간다(장면이 멈춰 서지 않게).
            else if (heard || AudioSettings.dspTime > startDsp + 1) song += dt;
            if (!video.Active && !video.Loading && song > 0 && song < 1) video.Play();
            video.Follow(song);
            if (song >= NaraeFilmRules.SongSeconds) Root.Pop(this);
        }

        /// <summary>노래와 영상를 멈춰 두고 정말 건너뛸지 묻는다. 묻는 동안 놓치는 장면이 없게 한다.</summary>
        private void AskSkip()
        {
            asking = true;
            AudioService.SetCalmPlaysWhilePaused(false); // 게임이 멈춰 있어 노래와 소리 시계가 그 자리에 선다
            video.Hold(true);
            UiAudio.Play(UiSfx.Open);
            Root.Push(LeaveConfirmScreen.ForSongFilm(false, () => Root.Pop(this)));
        }

        protected override bool OnMouseClickOutside(Vector2 logical) { return skip.Press(logical); }

        public override void Draw()
        {
            MenuDraw.Backdrop(Color.black);
            var mouse = Event.current.mousePosition;
            if ((mouse - lastMouse).sqrMagnitude > 16f)
            {
                if (lastMouse != Vector2.zero) keyLeft = Mathf.Max(keyLeft, KeyShowSeconds / 2);
                lastMouse = mouse;
            }
            DrawPicture();
            if (started)
            {
                DrawTitle();
                DrawLyric();
            }
            DrawKey();
        }

        // ---------- 그림 ----------

        private void DrawPicture()
        {
            if (!started) return;
            if (video.Active)
            {
                var frame = video.Frame;
                if (frame != null) Fit(frame, 1f);
                return;
            }
            int scene = NaraeFilmRules.SceneAt(song);
            float alpha = (float)NaraeFilmRules.SceneAlpha(song);
            if (scene > 0 && alpha < 1f) Fit(Still(scene - 1), 1f);
            Fit(Still(scene), alpha);
        }

        /// <summary>16:9 그림을 자르지 않고 화면에 맞춘다. 남는 자리는 검게(넓은 화면에서 머리나 빛이 잘리지 않게).</summary>
        private static void Fit(Texture tex, float alpha)
        {
            if (tex == null) return;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tex, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        private Texture2D Still(int scene)
        {
            if (stills[scene] != null) return stills[scene];
            var asset = Resources.Load<TextAsset>(NaraeFilmRules.StillPath(scene));
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "NaraeStill" + scene, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.LoadImage(asset.bytes, true);
            Resources.UnloadAsset(asset);
            stills[scene] = tex;
            return tex;
        }

        // ---------- 글자 ----------

        private void DrawTitle()
        {
            int n = titleLetters.Length;
            if (NaraeFilmRules.TitleAlpha(song, 0, n) <= 0.01) return;
            float s = MenuDraw.Scale;
            var st = ResultFx.RoundStyle(TitleSize, TextAnchor.MiddleLeft, ResultFx.CanRound(title));
            if (titleScale != s)
            {
                // 글자마다 따로 나타나므로 자리를 한 번 재 둔다(매 프레임 재지 않게).
                titleScale = s;
                titleX = new float[n];
                float x = 0;
                for (int i = 0; i < n; i++)
                {
                    titleX[i] = x;
                    x += (titleLetters[i] == " " ? st.fontSize * 0.3f : Hud.TextWidth(titleLetters[i], st)) + TitleGap * s;
                }
                float shift = (Screen.width - (x - TitleGap * s)) / 2;
                for (int i = 0; i < n; i++) titleX[i] += shift;
                subtitleStyle = new GUIStyle(ResultFx.RoundStyle(SubtitleSize, TextAnchor.MiddleCenter, true)) { font = subtitleFont };
            }
            float h = st.fontSize * 1.4f, y = Screen.height * 0.46f - h / 2;
            for (int i = 0; i < n; i++)
            {
                float a = (float)NaraeFilmRules.TitleAlpha(song, i, n);
                if (a > 0.01f && titleLetters[i] != " ") Shine(new Rect(titleX[i], y, st.fontSize * 1.5f, h), titleLetters[i], st, a, s, Glow);
            }
            float sub = (float)NaraeFilmRules.SubtitleAlpha(song);
            if (sub > 0.01f) Faded(new Rect(0, Screen.height * 0.585f - 16 * s, Screen.width, 32 * s), subtitle, subtitleStyle, sub, s);
        }

        private void DrawLyric()
        {
            if (lyrics == null || !GameSettings.ShowLyrics) return;
            int line = lyrics.IndexAt(song);
            if (line < 0) return;
            float s = MenuDraw.Scale;
            if (lyricScale != s)
            {
                lyricScale = s;
                for (int i = 0; i < 2; i++)
                {
                    int step = i == 0 ? LyricStep : LyricBigStep;
                    // 노래 말의 글꼴로 그린다(게임 언어 글꼴에는 한글이 없을 수 있다, SongLyricLine과 같은 이유).
                    lyricStyles[i] = new GUIStyle(MenuDraw.Style(step, TextAnchor.MiddleCenter)) { font = LocFonts.For(lyrics.Language), wordWrap = false };
                    lyricStyles[i].fontSize = Mathf.RoundToInt(lyricStyles[i].fontSize * LyricShrink);
                    translationStyles[i] = new GUIStyle(MenuDraw.Style(step - 1, TextAnchor.MiddleCenter)) { wordWrap = false };
                    translationStyles[i].fontSize = Mathf.RoundToInt(translationStyles[i].fontSize * LyricShrink);
                }
            }
            bool big = NaraeFilmRules.BigLyric(song);
            int k = big ? 1 : 0;
            float a = Mathf.Clamp01((float)(song - lyrics.Start(line) + SongLyrics.LeadSeconds) / 0.35f);
            float lineH = lyricStyles[k].fontSize * 1.5f, top = Screen.height * LyricCenter - lineH / 2;
            if (SongLyricLine.TwoLines(lyrics))
            {
                float th = translationStyles[k].fontSize * 1.5f;
                Faded(new Rect(0, top + lineH, Screen.width, th), lyrics.TextIn(line, Loc.Current), translationStyles[k], a * 0.85f, s);
            }
            var r = new Rect(0, top, Screen.width, lineH);
            if (big) Shine(r, lyrics.Text(line), lyricStyles[k], a, s, LyricShade);
            else Faded(r, lyrics.Text(line), lyricStyles[k], a, s);
        }

        /// <summary>글 둘레에 색을 옅게 번지게 한 뒤 글을 그린다(깜빡이지 않는다).</summary>
        private static void Shine(Rect r, string text, GUIStyle st, float alpha, float s, Color glow)
        {
            glow.a = 0.10f * alpha;
            for (int ring = 2; ring <= 4; ring += 2)
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    UiSkin.Label(new Rect(r.x + Mathf.Cos(angle) * ring * 1.5f * s, r.y + Mathf.Sin(angle) * ring * 1.5f * s, r.width, r.height), text, st, glow);
                }
            Faded(r, text, st, alpha, s);
        }

        private static void Faded(Rect r, string text, GUIStyle st, float alpha, float s)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha); // 테와 글을 같이 옅게(글만 옅으면 검은 테가 먼저 보인다)
            UiSkin.OutlinedLabel(r, text, st, UiSkin.TextOnDark, s * 0.6f);
            GUI.color = old;
        }

        private void DrawKey()
        {
            float a = Mathf.Clamp01(keyLeft / KeyFadeSeconds);
            if (a <= 0.01f) return;
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            skip.Draw(bar.Right - skip.Width - 8, bar.Y);
            GUI.color = old;
        }
    }
}
