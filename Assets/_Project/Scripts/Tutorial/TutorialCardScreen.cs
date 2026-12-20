// 역할: 튜토리얼 설명 카드. 짧은 글(왜 하는지 → 무엇을 하는지 → 어떻게)과 키 그림 칸, [알았어요] 버튼.
//       글 위에는 그 상황을 보여 주는 작은 장면 그림(게임 안 그림으로 꾸민 장면, 표는 Logic/TutorialArt)을 둔다.
//       첫 카드(환영)에는 [튜토리얼 건너뛰기]도 있다. 떠 있는 동안 게임이 멈춘다.
//       여러 장 카드(Logic/TutorialPages): 장마다 짧은 글 + 그림, [다음]/[이전](←→, Esc는 앞 장). 창 크기는 가장 긴 장에 맞춰 장을 넘겨도 흔들리지 않는다.
// 붙이는 곳: 없음 (TutorialDirector가 띄운다).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Guide
{
    public sealed class TutorialCardScreen : MenuScreen
    {
        private readonly TutorialPrompt prompt;
        private readonly bool canSkip;
        // 다시 보기(도움말 목록에서 연 카드): 튜토리얼 진행을 건드리지 않고 닫기만 한다.
        private readonly bool review;
        private string title, body, okText, skipText, prevText, pageLabel, keyConfirm, actConfirm, keyCancel, actCancel;
        private readonly string[] pages;
        private string[] bodies;
        private int page;
        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int forW, forH, forPage = -1;
        private string forBody;
        private bool forMeasured;
        // 창 560: 440 창에 줄바꿈 없이 빽빽하다는 소감(이야기 창과 같은 소감)으로 넓혔다. 본문 높이는 글을 재서 정하고(최소 네 줄),
        // 번역표에서 문장마다 줄을 나눠 둔다. 바꾸면 tools/fonts/check_text_widths.py의 tutorial.once 줄도 고친다.
        private const int PanelMaxW = 560, BodyPad = 24, TitleH = 40, BodyGap = 14, MinBodyH = 16 * 4, PrevW = 120;
        // 장면 그림: 설계 1픽셀 = 논리 2픽셀(게임 화면과 같은 크기로 보인다). 장면 아래 글과의 틈 ArtGap.
        private const int ArtLogicalH = TutorialArt.DesignHeight * 2, ArtGap = 10;

        /// <summary>기능 스위치: 카드 장면 그림. 문제가 생기면 false로 끄면 글만 보인다 (작업 규칙 9번).</summary>
        public const bool ArtEnabled = true;

        private const string SongCardKey = "tutorial.once.song", CompanionCardKey = "tutorial.once.companion";

        /// <summary>한 장의 그림: 장면 표와, 카드를 만들 때 한 번만 찾아 둔 그림(그릴 때 문자열 합치기·찾기 없음, 작업 규칙 1번).</summary>
        private sealed class PageArt
        {
            public TutorialArtScene Scene;
            public Sprite Ground;
            public Sprite[][] LayerFrames;
            public Sprite[] LayerShadows;
        }

        private readonly PageArt[] arts;
        private bool showArt;
        private UiRect artRect;

        public TutorialCardScreen(TutorialPrompt prompt) : this(prompt, false) { }

        /// <summary>review = true: 도움말 다시 보기(HelpBookScreen)에서 연 카드. 건너뛰기 없이, 닫아도 진행이 바뀌지 않는다.</summary>
        public TutorialCardScreen(TutorialPrompt prompt, bool review)
        {
            this.prompt = prompt;
            this.review = review;
            canSkip = !review && prompt.TextKey == "tutorial.welcome";
            pages = TutorialPages.For(prompt.TextKey);
            arts = new PageArt[pages.Length];
            for (int p = 0; p < pages.Length; p++)
            {
                var scene = ArtEnabled ? TutorialArt.For(pages[p]) : null;
                if (scene == null) continue;
                var a = new PageArt { Scene = scene, Ground = SpriteRegistry.Get(scene.Ground) };
                int n = scene.Layers.Length;
                a.LayerFrames = new Sprite[n][];
                a.LayerShadows = new Sprite[n];
                for (int i = 0; i < n; i++)
                {
                    var l = scene.Layers[i];
                    a.LayerFrames[i] = new Sprite[l.FrameCount];
                    for (int f = 0; f < l.FrameCount; f++) a.LayerFrames[i][f] = SpriteRegistry.Get(l.FrameKey(f));
                    if (l.Shadow != null) a.LayerShadows[i] = SpriteRegistry.Get("shadow." + l.Shadow);
                }
                arts[p] = a;
            }
        }

        private bool IsLastPage { get { return page >= pages.Length - 1; } }
        private bool HasPrev { get { return !canSkip && page > 0; } }

        public override PauseReason PausesFor { get { return review ? PauseReason.Menu : PauseReason.Tutorial; } }
        // 0 = [알았어요]/[다음], 1 = [튜토리얼 건너뛰기](환영 카드) 또는 [이전](둘째 장부터)
        public override int ItemCount { get { return canSkip || HasPrev ? 2 : 1; } }

        public override void Refresh()
        {
            title = Loc.Get("tutorial.card_title");
            string key = TutorialDirector.KeyFor(prompt.KeyAction);
            if (bodies == null || bodies.Length != pages.Length) bodies = new string[pages.Length];
            for (int p = 0; p < pages.Length; p++) bodies[p] = PageText(pages[p], key);
            body = bodies[page];
            okText = Loc.Get(!IsLastPage ? "story.next" : canSkip ? "tutorial.start" : "tutorial.ok");
            skipText = Loc.Get("tutorial.skip");
            prevText = Loc.Get("tutorial.prev");
            pageLabel = pages.Length > 1 ? (page + 1) + " / " + pages.Length : null; // 장이 바뀔 때만 만든다(매 프레임 할당 피하기)
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actConfirm = Loc.Get("action.confirm");
            keyCancel = GameInput.KeyLabel(GameInput.Cancel);
            actCancel = Loc.Get("action.cancel");
        }

        private static string PageText(string textKey, string key)
        {
            if (textKey == SongCardKey || textKey == CompanionCardKey)
            {
                // {1}·{2} = 세부(새 가락 카드: 방금 들은 곡 이름·효과, 동료 카드: 동료 이름·능력).
                // 세부가 없으면(이론상 없음) 튜토리얼 판 첫 것(바람의 노래, 가시여우)으로 채운다.
                bool song = textKey == SongCardKey;
                string k1 = Tutorial.DetailKey1 ?? (song ? "song.wind.name" : "monster.fox.name");
                string k2 = Tutorial.DetailKey2 ?? (song ? "song.wind.effect" : "monster.fox.ability");
                return Loc.Format(textKey, key ?? "", Loc.Get(k1), Loc.Get(k2));
            }
            return key != null ? Loc.Format(textKey, key) : Loc.Get(textKey);
        }

        private void GoToPage(int next)
        {
            if (next < 0 || next >= pages.Length || next == page) return;
            page = next;
            Refresh();
            Cursor.Set(0); // 장을 넘기면 늘 [다음]/[알았어요]에 둔다(Enter 연타로 끝까지 읽어 넘길 수 있게)
        }

        public override UiRect ItemRect(int index)
        {
            Ensure();
            return rects[index];
        }

        private void Ensure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            // 글자 모양(GUIStyle)은 OnGUI 안에서만 잴 수 있다. 밖(마우스 칸 찾기)에서는 잰 값이 없을 때만 기본 높이로 놓는다.
            bool canMeasure = Event.current != null;
            if (rects.Length == ItemCount && w == forW && h == forH && ReferenceEquals(body, forBody) && page == forPage && (forMeasured || !canMeasure)) return;
            forW = w;
            forH = h;
            forBody = body;
            forPage = page;
            forMeasured = canMeasure;
            int pw = Mathf.Min(w - 24, PanelMaxW);
            int bodyH = 16 * 6;
            if (canMeasure)
            {
                var st = MenuDraw.Style(1, TextAnchor.UpperLeft);
                st.wordWrap = true; // 그릴 때(MenuDraw.Wrapped)와 같은 줄 나눔으로 잰다
                // 모든 장 가운데 가장 긴 글에 맞춘다: 장을 넘길 때 창·버튼 자리가 흔들리지 않게.
                bodyH = MinBodyH;
                for (int p = 0; bodies != null && p < bodies.Length; p++)
                    bodyH = Mathf.Max(bodyH, Mathf.CeilToInt(Hud.TextHeight(bodies[p], st, (pw - BodyPad * 2) * MenuDraw.Scale) / MenuDraw.Scale));
                st.wordWrap = false;
            }
            int ph = TitleH + bodyH + BodyGap + 34 + (canSkip ? 26 : 0);
            // 장면 그림은 창이 화면에 다 들어갈 때만 넣는다(작은 화면·긴 글에서는 글이 먼저다: 잘리면 안 된다).
            showArt = AnyArt() && ph + ArtLogicalH + ArtGap <= h - 40;
            if (showArt) ph += ArtLogicalH + ArtGap;
            ph = Mathf.Min(ph, h - 40);
            panel = new UiRect((w - pw) / 2, Mathf.Max(4, (h - 34 - ph) / 2), pw, ph);
            artRect = new UiRect(panel.X + BodyPad, panel.Y + TitleH, pw - BodyPad * 2, ArtLogicalH);
            rects = new UiRect[ItemCount];
            int y = panel.Bottom - 34 - (canSkip ? 26 : 0);
            if (HasPrev)
            {
                // [이전] [다음] 한 줄: 앞으로 가는 버튼이 오른쪽(읽는 방향)
                int x0 = panel.X + pw / 2 - (PrevW + 8 + 200) / 2;
                rects[1] = new UiRect(x0, y, PrevW, MenuLayout.RowHeight);
                rects[0] = new UiRect(x0 + PrevW + 8, y, 200, MenuLayout.RowHeight);
            }
            else
                for (int i = 0; i < ItemCount; i++) rects[i] = new UiRect(panel.X + pw / 2 - 100, y + i * 26, 200, MenuLayout.RowHeight);
        }

        private bool AnyArt()
        {
            for (int i = 0; i < arts.Length; i++) if (arts[i] != null) return true;
            return false;
        }

        protected override void Activate(int index)
        {
            if (index == 0 && !IsLastPage)
            {
                UiAudio.Play(UiSfx.Confirm);
                GoToPage(page + 1);
                return;
            }
            if (index == 1 && HasPrev)
            {
                UiAudio.Play(UiSfx.Back);
                GoToPage(page - 1);
                return;
            }
            if (index == 1)
            {
                UiAudio.Play(UiSfx.Back);
                Tutorial.SkipAll();
            }
            else
            {
                UiAudio.Play(UiSfx.Confirm);
                if (!review && Tutorial.Flow.DismissCard()) Tutorial.Store();
            }
            Root.Pop(this);
        }

        // Esc: 둘째 장부터는 앞 장으로. 첫 장에서는 닫고 읽은 것으로 친다 (카드가 다시 뜨지 않게).
        protected override void Back()
        {
            if (HasPrev)
            {
                Activate(1);
                return;
            }
            UiAudio.Play(review ? UiSfx.Back : UiSfx.Confirm);
            if (!review && Tutorial.Flow.DismissCard()) Tutorial.Store();
            Root.Pop(this);
        }

        // ←→로도 장을 넘긴다.
        protected override void Step(int index, int direction)
        {
            if (direction > 0 && !IsLastPage) { UiAudio.Play(UiSfx.Move); GoToPage(page + 1); }
            else if (direction < 0 && HasPrev) { UiAudio.Play(UiSfx.Move); GoToPage(page - 1); }
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            if (pageLabel != null)
                MenuDraw.Text(new UiRect(panel.X + panel.W - 80, panel.Y + 10, 80 - BodyPad, 20), pageLabel, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.DimTextColor);
            int bodyTop = panel.Y + TitleH;
            if (showArt)
            {
                DrawArt();
                bodyTop += ArtLogicalH + ArtGap;
            }
            MenuDraw.Wrapped(new UiRect(panel.X + BodyPad, bodyTop, panel.W - BodyPad * 2, rects[0].Y - bodyTop - BodyGap), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], okText, Selected == 0, true, TextAnchor.MiddleCenter);
            if (canSkip) MenuDraw.Item(rects[1], skipText, Selected == 1, true, TextAnchor.MiddleCenter);
            else if (HasPrev) MenuDraw.Item(rects[1], prevText, Selected == 1, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            // KeyHint·KeyHintWidth는 뒤 칸 사이 여백까지 셈한다.
            int total = MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + (HasPrev ? MenuDraw.KeyHintWidth(keyCancel, actCancel) : 0);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            if (HasPrev) MenuDraw.KeyHint(x, bar.Y, keyCancel, actCancel);
        }

        /// <summary>
        /// 장면 그림: 얇은 나무 테 안에 땅 무늬를 깔고, 표 순서(먼 것 → 가까운 것 → 덮는 표시)대로 그림을 놓는다.
        /// 게임이 멈춘 동안 보이므로 움직임은 Time.unscaledTime으로 돌린다. 테 밖으로 나간 부분(가장자리 나무)은 잘라 낸다(GUI.BeginClip).
        /// </summary>
        private void DrawArt()
        {
            var art = arts[page];
            float s = MenuDraw.Scale;
            var outer = MenuDraw.ToScreen(new UiRect(artRect.X - 2, artRect.Y - 2, artRect.W + 4, artRect.H + 4));
            UiSkin.ThinFrame(outer, s, UiSkin.SectionFill);
            if (art == null) return; // 이 장만 그림이 없으면 빈 틀(창 크기는 장마다 같게)
            if (Event.current.type == EventType.Repaint) DrawScene(art, s);
            // 게임 화면 표시(경계 막대·토막 칸)는 잘라 그리기 밖, 화면 좌표로 그린다(글 칸 검사 HudZones가 화면 좌표를 본다).
            if (art.Scene.Widget != TutorialArtWidget.None) TutorialCardWidgets.Draw(art.Scene, MenuDraw.ToScreen(artRect), s);
        }

        /// <summary>땅·그림 겹. 그리기(Repaint) 때만 부른다(배치 이벤트에서 할 일 없음).</summary>
        private void DrawScene(PageArt art, float s)
        {
            var inner = MenuDraw.ToScreen(artRect);
            float k = 2f * s;                       // 설계 1픽셀 = 화면 몇 픽셀
            int designW = artRect.W / 2;            // 표의 X 비율을 곱할 가로(설계 픽셀)
            GUI.BeginClip(inner);
            var ground = art.Ground;
            if (ground != null && ground.texture != null)
            {
                float t = k / Units.ArtScale(ground); // 텍스처 1칸 = 화면 k/res 픽셀
                float tw = ground.textureRect.width * t, th = ground.textureRect.height * t;
                for (float y = 0; y < inner.height; y += th)
                    for (float x = 0; x < inner.width; x += tw) Blit(ground, x, y, t, false);
            }
            float now = Time.unscaledTime;
            var layers = art.Scene.Layers;
            var layerShadows = art.LayerShadows;
            for (int i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                float fx = Mathf.Round(l.X * designW) * k;
                float footY = inner.height - l.Y * k;
                if (layerShadows[i] != null) BlitAtPivot(layerShadows[i], fx, footY, k, false);
                var frames = art.LayerFrames[i];
                int f = frames.Length > 1 ? (int)(now * l.Fps) % frames.Length : 0;
                BlitAtPivot(frames[f], fx, footY, k, l.Flip);
            }
            GUI.EndClip();
        }

        /// <summary>그림 기준점(발밑)을 (x, footY)에 놓는다. k = 설계 1픽셀이 화면 몇 픽셀인지.</summary>
        private static void BlitAtPivot(Sprite sp, float x, float footY, float k, bool flip)
        {
            if (sp == null || sp.texture == null) return;
            float t = k / Units.ArtScale(sp);
            var tr = sp.textureRect;
            float px = flip ? tr.width - sp.pivot.x : sp.pivot.x;
            // GUI는 위가 0이라 기준점 높이(아래에서 pivot.y)만큼 내려 놓는다
            Blit(sp, Mathf.Round(x - px * t), Mathf.Round(footY - (tr.height - sp.pivot.y) * t), t, flip);
        }

        private static void Blit(Sprite sp, float x, float y, float t, bool flip)
        {
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            var tex = sp.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            if (flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height); // 좌우 뒤집기: 텍스처 좌표를 거꾸로 읽는다
            GUI.DrawTextureWithTexCoords(new Rect(x, y, tr.width * t, tr.height * t), tex, uv);
        }
    }
}
