// 역할: "부치지 못한 편지"의 마지막 장면. 소소의 고백 여덟 줄 아래로 노래가 작게 흐르다가, 말이 끝나면 커지고 노래에 맞춰 그림이 바뀐다.
// 붙이는 곳: 없음 (메뉴 화면). VillageLetterQuest(봉투를 건넨 뒤)와 StoryDirector.Replay(이야기 수첩)가 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인·상호작용 키나 클릭 = 고백을 빨리 넘김(가만히 두면 저절로), Esc = 건너뛰기(곡은 이미 열려 있다).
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

        private string keyNext, actNext, keySkip, actSkip;
        private GUIStyle lyricStyle, translationStyle;
        private float lyricScale = -1;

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
            AudioService.SetCalmPlaysWhilePaused(false);
            AudioService.EndCalmFocus();
            AudioService.SetStoryLevel(1f);
            pictures.Dispose();
        }

        public override void Refresh()
        {
            keyNext = GameInput.KeyLabel(GameInput.Interact);
            actNext = Loc.Get("letter.key.next");
            keySkip = GameInput.KeyLabel(GameInput.Cancel);
            actSkip = Loc.Get("story.skip");
            lyricScale = -1; // 언어가 바뀌면 글꼴을 다시 정한다
            shownLine = -1;
        }

        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            if (keyLeft > 0) keyLeft -= dt;
            if (GameInput.Cancel.WasPressedThisFrame()) { Back(); return; }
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
            Press();
            return true;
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
            int skipW = MenuDraw.KeyHintWidth(keySkip, actSkip);
            if (!confession.Done)
            {
                int x = MenuDraw.KeyHint(bar.Right - MenuDraw.KeyHintWidth(keyNext, actNext) - skipW - 8, bar.Y, keyNext, actNext);
                MenuDraw.KeyHint(x, bar.Y, keySkip, actSkip);
                return;
            }
            float a = Mathf.Clamp01(keyLeft / KeyFadeSeconds);
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            MenuDraw.KeyHint(bar.Right - skipW - 8, 10, keySkip, actSkip);
            GUI.color = old;
        }
    }
}
