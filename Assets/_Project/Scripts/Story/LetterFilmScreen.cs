// 역할: "부치지 못한 편지"의 마지막 장면. 소소의 고백 여덟 줄 아래로 노래가 작게 흐르다가, 말이 끝나면 커지고 노래에 맞춰 그림이 바뀐다.
// 붙이는 곳: 없음 (메뉴 화면). VillageLetterQuest(봉투를 건넨 뒤)와 StoryDirector.Replay(이야기 수첩)가 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인·상호작용 키나 클릭 = 고백을 빨리 넘김(가만히 두면 저절로), Esc나 안내 칸을 꾹 누르기 = 건너뛰기(곡은 이미 열려 있다. 처음 볼 때는 노래 영상이 있다고 알리고 한 번 더 묻는다).
// 시계: 노래의 실제 위치 하나로 대사·그림·가사를 정한다(LetterFilmRules). 멈춘 그림만 쓴다(사용자 결정 12-23).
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
    public sealed class LetterFilmScreen : MenuScreen
    {
        private const double StartDelay = 0.2;   // 노래를 조금 뒤에 예약해 첫 박이 잘리지 않게
        private const float KeyShowSeconds = 6f, KeyFadeSeconds = 0.8f, EndFadeSeconds = 1.5f;
        private const int LyricStep = 3;
        private const float LyricBottom = 0.94f; // 가사 아래 끝(화면 높이에서). 인물이 위쪽에 있어 아래에 둔다

        private readonly LetterPictures pictures = new LetterPictures();
        private readonly LetterDialogBox box = new LetterDialogBox();
        private BandScore score;
        private SongLyrics lyrics;
        private LetterConfession confession = LetterConfession.Begin();
        private bool started, heard;
        private int shownLine = -1;
        private double startDsp, song = LetterFilmRules.SongStart;
        private LetterPicture current, previous;
        private float pictureAt, keyLeft = KeyShowSeconds;
        private Vector2 lastMouse;

        private readonly SkipHoldKey skip = new SkipHoldKey();
        private bool asking; // 건너뛸지 묻는 창이 위에 떠 있는지
        private readonly bool firstTime;
        private string keyNext, actNext;
        private GUIStyle lyricStyle, translationStyle;
        private float lyricScale = -1;

        /// <param name="firstTime">이야기에서 처음 보는 것인지. 그때만 건너뛰기 전에 노래 영상이 있다고 알린다.</param>
        public LetterFilmScreen(bool firstTime) { this.firstTime = firstTime; }

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return 0; } }
        public override UiRect ItemRect(int index) { return default(UiRect); }
        protected override void Activate(int index) { }

        /// <summary>노래를 미리 풀기 시작한다. 봉투를 건네는 대화 때 불러 두면 고백이 기다림 없이 시작된다.</summary>
        public static void PreloadSong() { AudioService.PreloadBandStems(BandScoreBook.Get(BandSongId.UnsentLetter).StemKeys); }

        public override void OnOpen()
        {
            base.OnOpen();
            score = BandScoreBook.Get(BandSongId.UnsentLetter);
            lyrics = SongLyricSource.For(score);
            AudioService.BeginCalmFocus(null);
            AudioService.SetCalmPlaysWhilePaused(true);
            AudioService.SetStoryLevel(0f); // 앞 대화에서 줄인 마을 음악이 사라지는 동안 다시 커지지 않게
            PreloadSong();
            ShowPicture(LetterFilmRules.PictureAt(song, 0));
        }

        public override void OnClose()
        {
            AudioService.StopBandStems();
            if (!asking) AudioService.SetCalmPlaysWhilePaused(false); // 묻는 동안 이미 놓았다(짝을 맞춘다)
            AudioService.EndCalmFocus();
            AudioService.SetStoryLevel(1f);
            pictures.Dispose();
        }

        public override void Refresh()
        {
            keyNext = GameInput.KeyLabel(GameInput.Interact);
            actNext = Loc.Get("letter.key.next");
            skip.Refresh();
            lyricScale = -1; // 언어가 바뀌면 글꼴을 다시 정한다
            shownLine = -1;
        }

        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            if (asking) // 이 화면이 다시 맨 위로 왔다 = "이어서 보기"
            {
                asking = false;
                AudioService.SetCalmPlaysWhilePaused(true);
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
                if (!AudioService.BandStemsReady) return; // 다 풀리기 전에 예약하면 늦게 울려 그림이 어긋난다
                started = true;
                startDsp = AudioSettings.dspTime + StartDelay;
                AudioService.ScheduleBandStems(score.StemKeys, startDsp, LetterFilmRules.QuietVolume, LetterFilmRules.SongStart, 1f);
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
            if (GameInput.Confirm.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame()) Press();
            confession.Update(song);
            if (!confession.Done && shownLine != confession.Line)
            {
                shownLine = confession.Line;
                box.Show(NeighborText.Name(NeighborId.Soso), Loc.Get(LetterFilmRules.LineKey(shownLine)));
            }
            float volume = LetterFilmRules.VolumeAt(song, confession.EndedAt);
            for (int i = 0; i < score.StemKeys.Length; i++) AudioService.SetBandStemVolume(i, volume);
            var next = LetterFilmRules.PictureAt(song, confession.Line);
            if (next != current) ShowPicture(next);
            if (song >= LetterFilmRules.SongEnd) Root.Pop(this);
        }

        protected override bool OnMouseClickOutside(Vector2 logical)
        {
            if (skip.Press(logical)) return true;
            Press();
            return true;
        }

        /// <summary>노래를 멈춰 두고 정말 건너뛸지 묻는다. 묻는 동안 놓치는 장면이 없게 한다.</summary>
        private void AskSkip()
        {
            asking = true;
            AudioService.SetCalmPlaysWhilePaused(false); // 게임이 멈춰 있어 노래와 소리 시계가 그 자리에 선다
            UiAudio.Play(UiSfx.Open);
            Root.Push(LeaveConfirmScreen.ForSongFilm(!confession.Done, () => Root.Pop(this)));
        }

        private void Press()
        {
            if (!started || confession.Done) return;
            UiAudio.Play(UiSfx.Move);
            confession.Press(song);
        }

        private void ShowPicture(LetterPicture p)
        {
            previous = current;
            current = p;
            pictureAt = Time.unscaledTime;
            pictures.Get(p);
        }

        public override void Draw()
        {
            MenuDraw.Backdrop(Color.black);
            var mouse = Event.current.mousePosition;
            if ((mouse - lastMouse).sqrMagnitude > 16f)
            {
                if (lastMouse != Vector2.zero) keyLeft = Mathf.Max(keyLeft, KeyShowSeconds / 2);
                lastMouse = mouse;
            }
            float t = Mathf.Clamp01((Time.unscaledTime - pictureAt) / (float)LetterFilmRules.CrossFadeSeconds);
            if (t < 1f) pictures.Fill(previous, 1f);
            pictures.Fill(current, t);
            if (!confession.Done) box.Draw();
            else DrawLyric();
            DrawKeys();
            float end = 1f - (float)(LetterFilmRules.SongEnd - song) / EndFadeSeconds;
            if (end > 0f) MenuDraw.FillScreen(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01(end)));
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
                // 노래 말의 글꼴로 그린다(게임 언어 글꼴에는 한글이 없을 수 있다, SongLyricLine과 같은 이유).
                lyricStyle = new GUIStyle(MenuDraw.Style(LyricStep, TextAnchor.MiddleCenter)) { font = LocFonts.For(lyrics.Language), wordWrap = false };
                translationStyle = new GUIStyle(MenuDraw.Style(LyricStep - 1, TextAnchor.MiddleCenter)) { wordWrap = false };
            }
            float a = Mathf.Clamp01((float)(song - lyrics.Start(line) + SongLyrics.LeadSeconds) / 0.35f);
            float bottom = Screen.height * LyricBottom, h = lyricStyle.fontSize * 1.5f;
            if (SongLyricLine.TwoLines(lyrics))
            {
                float th = translationStyle.fontSize * 1.5f;
                Faded(new Rect(0, bottom - th, Screen.width, th), lyrics.TextIn(line, Loc.Current), translationStyle, a * 0.85f, s);
                bottom -= th;
            }
            Faded(new Rect(0, bottom - h, Screen.width, h), lyrics.Text(line), lyricStyle, a, s);
        }

        private static void Faded(Rect r, string text, GUIStyle st, float alpha, float s)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha); // 테와 글을 같이 옅게(글만 옅으면 검은 테가 먼저 보인다)
            UiSkin.OutlinedLabel(r, text, st, UiSkin.TextOnDark, s * 0.6f);
            GUI.color = old;
        }

        private void DrawKeys()
        {
            // 고백 동안에는 넘기는 키를 늘 보이고, 노래 동안에는 처음과 마우스를 움직였을 때만 건너뛰기를 보인다(그림을 가리지 않게 오른쪽 위).
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int skipW = skip.Width;
            if (!confession.Done)
            {
                int x = MenuDraw.KeyHint(bar.Right - MenuDraw.KeyHintWidth(keyNext, actNext) - skipW - 8, bar.Y, keyNext, actNext);
                skip.Draw(x, bar.Y);
                return;
            }
            float a = Mathf.Clamp01(keyLeft / KeyFadeSeconds);
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            skip.Draw(bar.Right - skipW - 8, 10);
            GUI.color = old;
        }
    }
}
