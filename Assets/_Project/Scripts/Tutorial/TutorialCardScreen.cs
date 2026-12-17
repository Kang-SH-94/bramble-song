// 역할: 튜토리얼 설명 카드. 짧은 글(왜 하는지 → 무엇을 하는지 → 어떻게)과 키 그림 칸, [알았어요] 버튼.
//       글 위에는 그 상황을 보여 주는 작은 장면 그림(게임 안 그림으로 꾸민 장면, 표는 Logic/TutorialArt)을 둔다.
//       첫 카드(환영)에는 [튜토리얼 건너뛰기]도 있다. 떠 있는 동안 게임이 멈춘다.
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
        private string title, body, okText, skipText, keyConfirm, actConfirm;
        private UiRect panel;
        private UiRect[] rects = new UiRect[0];
        private int forW, forH;
        private string forBody;
        private bool forMeasured;
        // 창 560: 440 창에 줄바꿈 없이 빽빽하다는 소감(이야기 창과 같은 소감)으로 넓혔다. 본문 높이는 글을 재서 정하고(최소 네 줄),
        // 번역표에서 문장마다 줄을 나눠 둔다. 바꾸면 tools/fonts/check_text_widths.py의 tutorial.once 줄도 고친다.
        private const int PanelMaxW = 560, BodyPad = 24, TitleH = 40, BodyGap = 14, MinBodyH = 16 * 4;
        // 장면 그림: 설계 1픽셀 = 논리 2픽셀(게임 화면과 같은 크기로 보인다). 장면 아래 글과의 틈 ArtGap.
        private const int ArtLogicalH = TutorialArt.DesignHeight * 2, ArtGap = 10;

        /// <summary>기능 스위치: 카드 장면 그림. 문제가 생기면 false로 끄면 글만 보인다 (작업 규칙 9번).</summary>
        public const bool ArtEnabled = true;

        private const string SongCardKey = "tutorial.once.song", CompanionCardKey = "tutorial.once.companion";

        private readonly TutorialArtScene artScene;
        // 장면에 쓰는 그림을 카드를 만들 때 한 번만 찾아 둔다(그릴 때 문자열 합치기·찾기 없음, 작업 규칙 1번).
        private readonly Sprite ground;
        private readonly Sprite[][] layerFrames;
        private readonly Sprite[] layerShadows;
        private bool showArt;
        private UiRect artRect;

        public TutorialCardScreen(TutorialPrompt prompt)
        {
            this.prompt = prompt;
            canSkip = prompt.TextKey == "tutorial.welcome";
            artScene = ArtEnabled ? TutorialArt.For(prompt.TextKey) : null;
            if (artScene == null) return;
            ground = SpriteRegistry.Get(artScene.Ground);
            int n = artScene.Layers.Length;
            layerFrames = new Sprite[n][];
            layerShadows = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                var l = artScene.Layers[i];
                layerFrames[i] = new Sprite[l.FrameCount];
                for (int f = 0; f < l.FrameCount; f++) layerFrames[i][f] = SpriteRegistry.Get(l.FrameKey(f));
                if (l.Shadow != null) layerShadows[i] = SpriteRegistry.Get("shadow." + l.Shadow);
            }
        }

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return canSkip ? 2 : 1; } }

        public override void Refresh()
        {
            title = Loc.Get("tutorial.card_title");
            string key = TutorialDirector.KeyFor(prompt.KeyAction);
            if (prompt.TextKey == SongCardKey || prompt.TextKey == CompanionCardKey)
            {
                // {1}·{2} = 세부(새 가락 카드: 방금 들은 곡 이름·효과, 동료 카드: 동료 이름·능력).
                // 세부가 없으면(이론상 없음) 튜토리얼 판 첫 것(바람의 노래, 가시여우)으로 채운다.
                bool song = prompt.TextKey == SongCardKey;
                string k1 = Tutorial.DetailKey1 ?? (song ? "song.wind.name" : "monster.fox.name");
                string k2 = Tutorial.DetailKey2 ?? (song ? "song.wind.effect" : "monster.fox.ability");
                body = Loc.Format(prompt.TextKey, key ?? "", Loc.Get(k1), Loc.Get(k2));
            }
            else body = key != null ? Loc.Format(prompt.TextKey, key) : Loc.Get(prompt.TextKey);
            okText = Loc.Get(canSkip ? "tutorial.start" : "tutorial.ok");
            skipText = Loc.Get("tutorial.skip");
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            actConfirm = Loc.Get("action.confirm");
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
            if (rects.Length == ItemCount && w == forW && h == forH && ReferenceEquals(body, forBody) && (forMeasured || !canMeasure)) return;
            forW = w;
            forH = h;
            forBody = body;
            forMeasured = canMeasure;
            int pw = Mathf.Min(w - 24, PanelMaxW);
            int bodyH = 16 * 6;
            if (canMeasure)
            {
                var st = MenuDraw.Style(1, TextAnchor.UpperLeft);
                st.wordWrap = true; // 그릴 때(MenuDraw.Wrapped)와 같은 줄 나눔으로 잰다
                bodyH = Mathf.Max(MinBodyH, Mathf.CeilToInt(Hud.TextHeight(body, st, (pw - BodyPad * 2) * MenuDraw.Scale) / MenuDraw.Scale));
                st.wordWrap = false;
            }
            int ph = TitleH + bodyH + BodyGap + 34 + (canSkip ? 26 : 0);
            // 장면 그림은 창이 화면에 다 들어갈 때만 넣는다(작은 화면·긴 글에서는 글이 먼저다: 잘리면 안 된다).
            showArt = artScene != null && ph + ArtLogicalH + ArtGap <= h - 40;
            if (showArt) ph += ArtLogicalH + ArtGap;
            ph = Mathf.Min(ph, h - 40);
            panel = new UiRect((w - pw) / 2, Mathf.Max(4, (h - 34 - ph) / 2), pw, ph);
            artRect = new UiRect(panel.X + BodyPad, panel.Y + TitleH, pw - BodyPad * 2, ArtLogicalH);
            rects = new UiRect[ItemCount];
            int y = panel.Bottom - 34 - (canSkip ? 26 : 0);
            for (int i = 0; i < ItemCount; i++) rects[i] = new UiRect(panel.X + pw / 2 - 100, y + i * 26, 200, MenuLayout.RowHeight);
        }

        protected override void Activate(int index)
        {
            if (index == 1)
            {
                UiAudio.Play(UiSfx.Back);
                Tutorial.SkipAll();
            }
            else
            {
                UiAudio.Play(UiSfx.Confirm);
                if (Tutorial.Flow.DismissCard()) Tutorial.Store();
            }
            Root.Pop(this);
        }

        // Esc로 닫아도 읽은 것으로 친다 (카드가 다시 뜨지 않게).
        protected override void Back()
        {
            Activate(0);
        }

        public override void Draw()
        {
            Ensure();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(panel);
            MenuDraw.Text(new UiRect(panel.X, panel.Y + 10, panel.W, 20), title, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.AccentText);
            int bodyTop = panel.Y + TitleH;
            if (showArt)
            {
                DrawArt();
                bodyTop += ArtLogicalH + ArtGap;
            }
            MenuDraw.Wrapped(new UiRect(panel.X + BodyPad, bodyTop, panel.W - BodyPad * 2, rects[0].Y - bodyTop - BodyGap), body, MenuDraw.TextColor);
            MenuDraw.Item(rects[0], okText, Selected == 0, true, TextAnchor.MiddleCenter);
            if (canSkip) MenuDraw.Item(rects[1], skipText, Selected == 1, true, TextAnchor.MiddleCenter);
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int x = bar.X + (bar.W - MenuDraw.KeyHintWidth(keyConfirm, actConfirm)) / 2;
            MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
        }

        /// <summary>
        /// 장면 그림: 얇은 나무 테 안에 땅 무늬를 깔고, 표 순서(먼 것 → 가까운 것 → 덮는 표시)대로 그림을 놓는다.
        /// 게임이 멈춘 동안 보이므로 움직임은 Time.unscaledTime으로 돌린다. 테 밖으로 나간 부분(가장자리 나무)은 잘라 낸다(GUI.BeginClip).
        /// </summary>
        private void DrawArt()
        {
            float s = MenuDraw.Scale;
            var outer = MenuDraw.ToScreen(new UiRect(artRect.X - 2, artRect.Y - 2, artRect.W + 4, artRect.H + 4));
            UiSkin.ThinFrame(outer, s, UiSkin.SectionFill);
            if (Event.current.type != EventType.Repaint) return; // 그림은 그리기 때만(배치 이벤트에서 할 일 없음)
            var inner = MenuDraw.ToScreen(artRect);
            float k = 2f * s;                       // 설계 1픽셀 = 화면 몇 픽셀
            int designW = artRect.W / 2;            // 표의 X 비율을 곱할 가로(설계 픽셀)
            GUI.BeginClip(inner);
            if (ground != null && ground.texture != null)
            {
                float t = k / Units.ArtScale(ground); // 텍스처 1칸 = 화면 k/res 픽셀
                float tw = ground.textureRect.width * t, th = ground.textureRect.height * t;
                for (float y = 0; y < inner.height; y += th)
                    for (float x = 0; x < inner.width; x += tw) Blit(ground, x, y, t, false);
            }
            float now = Time.unscaledTime;
            var layers = artScene.Layers;
            for (int i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                float fx = Mathf.Round(l.X * designW) * k;
                float footY = inner.height - l.Y * k;
                if (layerShadows[i] != null) BlitAtPivot(layerShadows[i], fx, footY, k, false);
                var frames = layerFrames[i];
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
