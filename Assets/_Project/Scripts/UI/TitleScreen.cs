// 역할: 타이틀 화면. 숲속 빈터에 목동과 라비들이 모이고 금빛 로고가 내려앉은 뒤(TitleGlade, 아무 키나 누르면 건너뜀) 오른쪽 메뉴가 나온다. 이어하기(저장 칸 고르기) / 새로 시작 / 옵션 / 만든 사람들 / 끝내기 / (시험용: 공연 테스트, 노래 테스트). 게임은 뒤에서 이미 불러와져 있고, 이 화면이 떠 있는 동안 멈춰 있다.
// 붙이는 곳: 없음 (UiRoot가 처음에 띄운다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class TitleScreen : MenuScreen
    {
#if UNITY_EDITOR || LABI_TESTER
        private const int Continue = 0, NewGame = 1, Options = 2, Credits = 3, Quit = 4, BandTest = 5, SongTest = 6, MaxCount = 7;
        // 테스터 버전을 끄면 시험용 두 줄이 빠진다(실행 중에 바뀔 수 있어 상수가 아니다).
        private static int Count { get { return TesterMode.On ? MaxCount : TextRows; } }
#else
        private const int Continue = 0, NewGame = 1, Options = 2, Credits = 3, Quit = 4, MaxCount = TextRows;
        private const int Count = MaxCount;
#endif

        /// <summary>글 줄 수. 그 뒤 칸(시험용)은 입장권 단추로 그린다.</summary>
        private const int TextRows = Quit + 1;

        private readonly string[] labels = new string[MaxCount], notes = new string[MaxCount];
        private readonly ConfirmTwice confirm = new ConfirmTwice();
        private string title, subtitle, confirmText, noSaveText;
        private string keyNav, keyConfirm, actNav, actConfirm;
        private bool hasSave;
        // 제목 그림자: 오른쪽 아래로 3픽셀(논리). 밤 숲 배경 위에서 글자가 떠 보이게 하는 짙은 초록 (검정보다 눈이 편하다).
        private const int TitleShadow = 3;
        private static readonly Color TitleShadowColor = new Color(0.04f, 0.07f, 0.05f, 0.85f);
        private UiRect[] rects = new UiRect[0];
        // 로고 연출: 연 순간부터 잰다(타이틀 중에는 게임이 멈춰 있어 실제 시간을 쓴다).
        private double introStart;
        private int skipFrame = -1;
        private int rectsForW, rectsForH;
        private UiRect plate;
        private GUIStyle rowStyle, ticketStyle;
        private Font styleFont;
        private float styleScale;
        private static readonly Color RowColor = new Color32(243, 223, 184, 255), RowOff = new Color32(150, 130, 104, 255), TicketInk = new Color32(74, 16, 22, 255), TicketNote = new Color32(112, 50, 28, 255);

        public override PauseReason PausesFor { get { return PauseReason.Title; } }
        public override int ItemCount { get { return Count; } }

        public override void OnOpen()
        {
            hasSave = SaveService.AnyExists(); // 자동 칸이든 직접 저장 칸이든 하나라도 있으면 이어하기를 켠다
            Cursor.Set(hasSave ? Continue : NewGame);
            introStart = Time.realtimeSinceStartupAsDouble;
            skipFrame = -1;
            UiAudio.RequestMusic(MusicCue.Title);
            base.OnOpen();
        }

        public override void OnClose()
        {
            TitleGlade.Release();
            UiAudio.RequestMusic(MusicCue.None); // 놀이 배경음은 화면(마을·서식지)이 정한다
        }

        public override void Refresh()
        {
            title = Loc.Get("game.title");
            // 부제는 다른 언어 제목: 한국어면 영어 이름, 그 밖이면 한국어 이름 대신 영어 이름을 작게.
            subtitle = Loc.Current == Language.English ? Loc.GetIn("game.title", Language.Korean) : Loc.GetIn("game.title", Language.English);
            labels[Continue] = Loc.Get("menu.continue");
            labels[NewGame] = Loc.Get("menu.new_game");
            labels[Options] = Loc.Get("menu.options");
            labels[Credits] = Loc.Get("menu.credits");
            labels[Quit] = Loc.Get("menu.quit");
#if UNITY_EDITOR || LABI_TESTER
            labels[SongTest] = Loc.Get("dev.songtest.menu");
            labels[BandTest] = Loc.Get("dev.bandtest.menu");
            notes[SongTest] = Loc.Get("dev.songtest.sub");
            notes[BandTest] = Loc.Get("dev.bandtest.sub");
#endif
            confirmText = Loc.Get("menu.new_game_confirm");
            noSaveText = Loc.Get("menu.no_save");
            keyNav = "↑↓";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actNav = Loc.Get("action.navigate");
            actConfirm = Loc.Get("action.confirm");
        }

        private float IntroElapsed { get { return (float)(Time.realtimeSinceStartupAsDouble - introStart); } }

        /// <summary>로고 연출이 아직 도는 중인가 (그림이 없으면 연출 없이 바로 메뉴).</summary>
        private bool IntroRunning { get { return TitleGlade.Ready() ? !TitleGladeRules.Done(IntroElapsed) : TitleLogo.Ready() && !TitleIntroRules.Done(IntroElapsed); } }

        // 연출 중에는 메뉴 입력을 막는다. 건너뛴 그 프레임도 막는다: 건너뛰려고 누른 클릭이 같은 프레임 OnGUI에서
        // 마우스 아래 메뉴 칸("새로 시작" 등)을 눌러 버리지 않게.
        protected override bool CapturesInput { get { return IntroRunning || Time.frameCount == skipFrame; } }

        public override void Tick()
        {
            if (IntroRunning)
            {
                if (UiRoot.AnyPressThisFrame())
                {
                    introStart = Time.realtimeSinceStartupAsDouble - TitleIntroRules.Total; // 끝 장면으로
                    skipFrame = Time.frameCount;
                }
                return;
            }
            if (Time.frameCount == skipFrame) return; // 건너뛴 키가 메뉴 고르기로 이어지지 않게
            base.Tick();
        }

        public override bool Selectable(int index)
        {
            return index != Continue || hasSave;
        }

        public override UiRect ItemRect(int index)
        {
            EnsureRects();
            return rects[index];
        }

        private void EnsureRects()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (rects.Length == Count && w == rectsForW && h == rectsForH) return;
            rectsForW = w;
            rectsForH = h;
            if (TitleGlade.Ready())
            {
                rects = TitleGladeRules.MenuRows(w, h, TextRows, Count - TextRows, out plate);
                return;
            }
            // 아이콘 줄 + 묶음 사이 틈(시작하기 / 설정·정보 / 끝내기). 칸이 나뉘어 보이게 (사용자 요청).
            rects = new UiRect[Count];
            int x = (w - ItemWidth) / 2, y = h / 2 - 8;
            for (int i = 0; i < Count; i++)
            {
                if (i == Options || i == Quit || i == TextRows) y += GroupGap;
                rects[i] = new UiRect(x, y, ItemWidth, RowH);
                y += RowH + 4;
            }
            // 판 아래 끝이 아래 키 안내 띠에 닿으면 판 전체를 위로 올린다(해상도에 따라 논리 높이가 달라 겹칠 수 있다).
            int barTop = MenuLayout.BottomBar(w, h).Y - 5;
            int over = rects[Count - 1].Bottom + FramePad + 6 - barTop;
            if (over > 0)
                for (int i = 0; i < Count; i++) rects[i] = new UiRect(rects[i].X, rects[i].Y - over, rects[i].W, rects[i].H);
        }

        private const int ItemWidth = 220, RowH = 26, GroupGap = 8, FramePad = 12;

        private static UiIcon IconOf(int index)
        {
            switch (index)
            {
                case Continue: return UiIcon.Play;
                case NewGame: return UiIcon.New;
                case Options: return UiIcon.Gear;
                case Credits: return UiIcon.Book;
                case Quit: return UiIcon.Door;
                default: return UiIcon.Note; // 노래 시험(개발용)
            }
        }

        private void StartNewGame(ShepherdGender gender)
        {
            if (GameRoot.Instance != null) GameRoot.Instance.NewGame(gender);
            Root.Pop(this);
            // 새로 시작하면 짧은 도입 이야기부터(첫 튜토리얼 카드는 이 창이 닫힌 뒤에 뜬다).
            BrambleSong.Story.StoryDirector.ShowIntro();
        }

        protected override void OnCursorMoved()
        {
            confirm.Cancel();
        }

        protected override void Activate(int index)
        {
            switch (index)
            {
                case Continue:
                    // 어느 저장에서 이어 할지 고른다 (맨 위 자동 저장 + 직접 저장 칸 5개). 고르면 그 화면이 타이틀까지 닫는다.
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new SaveSlotScreen(SaveSlotScreen.Mode.Load));
                    break;
                case NewGame:
                    // 자동 저장이 있으면 한 번 더 눌러야 지운다 (되돌릴 수 없는 일). 직접 저장한 칸은 지우지 않는다.
                    if (SaveService.Exists(SaveSlotRules.AutoSlot) && !confirm.Press(NewGame, Time.realtimeSinceStartupAsDouble)) { UiAudio.Play(UiSfx.Arm); return; }
                    UiAudio.Play(UiSfx.Confirm);
                    confirm.Cancel();
                    // 먼저 목동(남녀)을 고른다. 고른 뒤에야 저장을 지우고 새 판을 연다(Esc로 물러나면 아무것도 안 지운다).
                    Root.Push(new ShepherdPickScreen(StartNewGame));
                    break;
                case Options:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new OptionsScreen());
                    break;
                case Credits:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new CreditsScreen());
                    break;
#if UNITY_EDITOR || LABI_TESTER
                case SongTest:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new SongTestScreen());
                    break;
                case BandTest:
                    UiAudio.Play(UiSfx.Confirm);
                    Root.Push(new BandTestScreen());
                    break;
#endif
                case Quit:
                    UiAudio.Play(UiSfx.Back);
                    Application.Quit();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                    break;
            }
        }

        // 타이틀에서 Esc는 아무것도 하지 않는다 (실수로 끝내지 않게).
        protected override void Back() { }

        private void DrawTextTitle(int w, int h)
        {
            // 로고 그림이 없을 때(기능 스위치를 껐거나 그림을 못 읽었을 때)의 글꼴 제목.
            // 게임 이름은 배경에 비해 작아 보이지 않게 가장 큰 글자(60px)로, 메뉴 칸과 헷갈리지 않게 그림자를 깔아 로고처럼 그린다.
            var titleStyle = MenuDraw.Style(MenuDraw.MaxSizeStep, TextAnchor.MiddleCenter);
            MenuDraw.Text(new UiRect(TitleShadow, h / 2 - 176 + TitleShadow, w, 64), title, titleStyle, TitleShadowColor);
            MenuDraw.OutlinedText(new UiRect(0, h / 2 - 176, w, 64), title, titleStyle, MenuDraw.AccentText);
            // 부제는 작은 어두운 띠 위에 (배경 하늘에 묻히지 않게)
            var subStyle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            int subW = Mathf.CeilToInt(subStyle.CalcSize(Hud.Content(subtitle)).x / MenuDraw.Scale) + 32;
            MenuDraw.Fill(new UiRect((w - subW) / 2, h / 2 - 108, subW, 18), new Color(0.1f, 0.08f, 0.06f, 0.8f));
            MenuDraw.Text(new UiRect(0, h / 2 - 108, w, 18), subtitle, subStyle, MenuDraw.TextColor);
        }

        /// <summary>숲속 빈터 메인 화면: 배경 → 인물 → 빛·꽃잎 → 로고 → 오른쪽 메뉴 판.</summary>
        private void DrawGlade()
        {
            float t = IntroElapsed;
            TitleGlade.DrawBack();
            TitleGlade.DrawCast(t);
            TitleGlade.DrawBits(t);
            TitleGlade.DrawLogo(t);
            float shown = TitleGladeRules.Menu(t);
            if (shown <= 0f) return;
            EnsureStyles();
            // 판은 아래에서 조금 올라오며 나타난다. 누르는 칸(rects)은 연출이 끝난 자리 그대로다(연출 중에는 입력을 막는다).
            int drop = Mathf.RoundToInt((1f - shown) * 20f);
            TitleGlade.DrawPlate(Moved(plate, drop));
            for (int i = 0; i < Count; i++)
            {
                var r = Moved(rects[i], drop);
                bool on = i == Selected;
                if (i < TextRows)
                {
                    if (on) TitleGlade.DrawBand(r);
                    MenuDraw.Text(new UiRect(r.X + 16, r.Y, r.W - 16, r.H), labels[i], rowStyle, !Selectable(i) ? RowOff : on ? UiSkin.TextOnDark : RowColor);
                    continue;
                }
                TitleGlade.DrawTicket(r, on);
                MenuDraw.Text(new UiRect(r.X, r.Y + 4, r.W, 20), labels[i], ticketStyle, TicketInk);
                MenuDraw.Text(new UiRect(r.X, r.Y + 21, r.W, 16), notes[i], MenuDraw.Style(1, TextAnchor.MiddleCenter), TicketNote);
            }
            DrawConfirm(plate);
        }

        private static UiRect Moved(UiRect r, int dy) { return new UiRect(r.X, r.Y + dy, r.W, r.H); }

        private void EnsureStyles()
        {
            var font = LocFonts.TitleCurrent;
            if (rowStyle != null && styleFont == font && styleScale == MenuDraw.Scale) return;
            styleFont = font;
            styleScale = MenuDraw.Scale;
            rowStyle = new GUIStyle(MenuDraw.Style(1, TextAnchor.MiddleLeft)) { font = font, fontSize = Mathf.RoundToInt(18 * styleScale) };
            ticketStyle = new GUIStyle(MenuDraw.Style(1, TextAnchor.MiddleCenter)) { font = font, fontSize = Mathf.RoundToInt(16 * styleScale) };
        }

        /// <summary>"새로 시작" 줄 옆 칸 안내. 판 아래에 두면 아래 키 안내 띠에 가렸다(사용자 지적).</summary>
        private void DrawConfirm(UiRect framed)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (confirm.IsArmed(NewGame, now)) MenuDraw.SideNote(framed, rects[NewGame], confirmText, MenuDraw.AccentText);
            else if (!hasSave && Selected == NewGame) MenuDraw.SideNote(framed, rects[NewGame], noSaveText, MenuDraw.TextColor);
        }

        public override void Draw()
        {
            EnsureRects();
            if (TitleGlade.Ready()) { DrawGlade(); return; }
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            TitleBackdrop.Draw(w, h);
            if (TitleLogo.Ready())
            {
                // 둥근 손글씨 로고 + 오선 리본 부제 + 여는 연출. 메뉴는 연출이 끝나 갈 때(합주 뒤) 나온다.
                float elapsed = IntroElapsed;
                TitleLogo.Draw(elapsed);
                if (TitleIntroRules.At(elapsed).Menu <= 0f) return;
            }
            else DrawTextTitle(w, h);
            var first = rects[0];
            var last = rects[Count - 1];
            MenuDraw.Panel(new UiRect(first.X - FramePad, first.Y - FramePad, first.W + FramePad * 2, last.Bottom - first.Y + FramePad * 2));
            for (int i = 0; i < Count; i++)
            {
                if (i == Options || i == Quit || i == TextRows) MenuDraw.Divider(rects[i].X + 8, rects[i].Y - GroupGap / 2 - 2, rects[i].W - 16);
                MenuDraw.IconItem(rects[i], IconOf(i), labels[i], i == Selected, Selectable(i));
            }

            DrawConfirm(new UiRect(first.X - FramePad, first.Y - FramePad, first.W + FramePad * 2, last.Bottom - first.Y + FramePad * 2));

            var bar = MenuLayout.BottomBar(w, h);
            MenuDraw.KeyStrip(bar);
            int total = MenuDraw.KeyHintWidth(keyNav, actNav) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyNav, actNav);
            MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
        }
    }
}
