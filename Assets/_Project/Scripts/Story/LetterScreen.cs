// 역할: "부치지 못한 편지"의 대화 장면 하나(LetterScene)를 보여 준다. 마을을 뒤에 둔 채, 또는 화면 가득한 그림 위에 대사를 한 줄씩 넘긴다.
// 붙이는 곳: 없음 (메뉴 화면). VillageLetterQuest가 UiRoot에 띄운다. 떠 있는 동안 게임이 멈춘다.
// 조작: 확인·상호작용 키나 클릭 = 다음 줄, Esc나 안내 칸을 꾹 누르기 = 이 장면 건너뛰기(이야기는 그대로 다음으로 간다).
// 열릴 때도 짧게 어둡게 했다 밝힌다: 그 사이에 목동을 소소 옆에 나란히 세운다(LetterStaging). 그동안 대사 칸은 아직 없다.
// 끝날 때 화면을 잠깐 어둡게 했다 밝힌다: 그 사이에 소소가 다음 자리로 옮겨 가서, 눈앞에서 사라져 보이지 않는다.
// 소리: 줄마다 정한 크기로 마을 음악을 줄이고(LetterScript) 닫을 때 되돌린다.
using System;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Core;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.Story
{
    public sealed class LetterScreen : MenuScreen
    {
        private const float FadeSeconds = 0.4f, OpenFadeSeconds = 0.25f, PictureFadeSeconds = 0.8f;
        private const int ButtonW = 220, ButtonH = 32;       // "봉투 건네기" 단추(논리 픽셀)
        private const int WindowH = 250, WindowBorder = 8;   // 벚꽃을 보이는 작은 창(그림 높이, 테까지 비우는 폭)
        private const float WindowAspect = 996f / 682f;

        private readonly LetterScene scene;
        private readonly LetterBeat[] beats;
        private readonly Action staged, finished;
        private readonly float dropX, dropY;
        private readonly LetterPictures pictures = new LetterPictures();
        private readonly LetterDialogBox box = new LetterDialogBox();

        private int index;
        private float pictureAt;                  // 지금 그림이 나타나기 시작한 때
        private LetterPicture previous;
        private readonly bool staging;             // 목동 자리를 옮기는 장면인지
        private bool opening, placed;             // 여는 어둠이 도는 중 / 목동을 이미 옮김
        private float openTime;
        private bool closing, handed;
        private float closeTime;
        private readonly SkipHoldKey skip = new SkipHoldKey();
        private string keyNext, actNext, actionText;

        /// <param name="staged">여는 동안 화면이 어두워진 순간 한 번 부른다(목동을 소소 옆에 세우기).</param>
        /// <param name="finished">장면이 끝나 화면이 어두워진 순간 한 번 부른다(이야기 진행, 소소 옮기기). 여기서 이 화면을 닫고 다른 화면을 띄워도 된다.</param>
        /// <param name="sosoX">소소가 선 자리(세계). 떨어진 봉투를 그 발치에 그린다.</param>
        public LetterScreen(LetterScene scene, float sosoX, float sosoY, Action staged, Action finished)
        {
            this.scene = scene;
            this.staged = staged;
            this.finished = finished;
            beats = LetterScript.Of(scene);
            int side;
            staging = LetterStaging.ShepherdSide(scene, out side);
            opening = staging;
            LetterStaging.Envelope(side, sosoX, sosoY, out dropX, out dropY);
        }

        // 튜토리얼 설명 카드·도입 장면과 같은 이유로 멈춘다(읽는 동안 세계가 움직이지 않게).
        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        // 고를 칸은 "봉투 건네기" 단추 하나뿐이다. 나머지 줄은 아무 데나 눌러 넘긴다.
        public override int ItemCount { get { return !closing && !opening && beats[index].Action ? 1 : 0; } }
        public override UiRect ItemRect(int i) { return new UiRect((MenuDraw.LogicalWidth - ButtonW) / 2, MenuDraw.LogicalHeight - 110, ButtonW, ButtonH); }
        protected override void Activate(int i) { Next(); }
        protected override void Back() { Finish(); }

        public override void OnOpen()
        {
            base.OnOpen();
            for (int i = 0; i < beats.Length; i++) pictures.Get(beats[i].Picture); // 넘기는 순간 멈칫하지 않게 미리 푼다(장면마다 많아야 두 장)
            Cursor.Set(0);
            ShowBeat();
        }

        public override void OnClose()
        {
            AudioService.SetStoryLevel(1f);
            pictures.Dispose();
        }

        public override void Refresh()
        {
            keyNext = GameInput.KeyLabel(GameInput.Interact);
            actNext = Loc.Get("letter.key.next");
            skip.Refresh();
            ShowText();
        }

        public override void Tick()
        {
            if (closing)
            {
                closeTime += Time.unscaledDeltaTime;
                if (!handed && closeTime >= FadeSeconds)
                {
                    handed = true;
                    finished();
                }
                if (closeTime >= FadeSeconds * 2 && Root.Top == this) Root.Pop(this);
                return;
            }
            if (opening)
            {
                openTime += Time.unscaledDeltaTime;
                if (!placed && openTime >= OpenFadeSeconds)
                {
                    placed = true;
                    staged();
                }
                if (openTime < OpenFadeSeconds * 2) return;
                opening = false;
                pictureAt = Time.unscaledTime; // 첫 그림은 밝아진 뒤에 떠오른다
            }
            if (skip.Tick()) Finish();
            else if (GameInput.Confirm.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame()) Next();
        }

        protected override bool OnMouseClickOutside(Vector2 logical)
        {
            if (opening) return true;
            if (!closing && skip.Press(logical)) return true;
            if (!closing && !beats[index].Action) Next();
            return true;
        }

        private void Next()
        {
            if (closing || opening) return;
            UiAudio.Play(UiSfx.Move);
            if (index + 1 >= beats.Length) { Finish(); return; }
            index++;
            ShowBeat();
        }

        private void Finish()
        {
            if (closing || opening) return;
            closing = true;
            box.Show(null, null);
        }

        private void ShowBeat()
        {
            var before = index > 0 ? beats[index - 1].Picture : LetterPicture.None;
            if (index == 0 || before != beats[index].Picture)
            {
                previous = before;
                pictureAt = Time.unscaledTime;
            }
            AudioService.SetStoryLevel(beats[index].Music);
            ShowText();
        }

        private void ShowText()
        {
            if (closing) return;
            var b = beats[index];
            actionText = b.Action ? Loc.Get(b.Key) : null;
            box.Show(b.Soso ? NeighborText.Name(NeighborId.Soso) : null, b.Action ? null : Loc.Get(b.Key));
        }

        public override void Draw()
        {
            var beat = beats[index];
            if (opening)
            {
                HudZones.NewLayer();
                float cover = openTime < OpenFadeSeconds ? openTime / OpenFadeSeconds : 2f - openTime / OpenFadeSeconds;
                MenuDraw.FillScreen(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01(cover)));
                return;
            }
            float t = Mathf.Clamp01((Time.unscaledTime - pictureAt) / PictureFadeSeconds);
            if (scene == LetterScene.Blossom) DrawWindow(beat.Picture, t);
            else
            {
                // 그림끼리는 앞 그림 위에 겹쳐 나타나고, 그림에서 마을로 돌아올 때는 앞 그림이 옅어진다.
                if (t < 1f) pictures.Fill(previous, beat.Picture == LetterPicture.None ? 1f - t : 1f);
                pictures.Fill(beat.Picture, t);
            }
            if (beat.Dropped) DrawEnvelope();
            HudZones.NewLayer(); // 뒤에 깔린 마을 칸과 겹침을 따지지 않는다
            if (!closing)
            {
                box.Draw();
                if (beat.Action) DrawAction();
                DrawKeys(beat.Action);
            }
            else
            {
                float dark = closeTime < FadeSeconds ? closeTime / FadeSeconds : 2f - closeTime / FadeSeconds;
                MenuDraw.FillScreen(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, handed ? Mathf.Clamp01(dark) : Mathf.Clamp01(closeTime / FadeSeconds)));
            }
        }

        private void DrawAction()
        {
            var r = ItemRect(0);
            UiSkin.Plank(MenuDraw.ToScreen(r), MenuDraw.Scale, UiPart.ButtonOn);
            MenuDraw.Text(r, actionText, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Text);
        }

        private void DrawKeys(bool action)
        {
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            string next = action ? actionText : actNext;
            int x = bar.Right - MenuDraw.KeyHintWidth(keyNext, next) - skip.Width - 8;
            x = MenuDraw.KeyHint(x, bar.Y, keyNext, next);
            skip.Draw(x, bar.Y);
        }

        /// <summary>떨어진 봉투: 마을 그림 위 소소 발치에 작게.</summary>
        private void DrawEnvelope()
        {
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;
            // 크기도 세계 타일로 잰다: 화면 글자 배율로 정하면 사람보다 커 보인다(사용자 지적 12-26).
            Vector2 a = root.View.WorldToGui(new Vector3(dropX - LetterStaging.EnvelopeWidth / 2, dropY + LetterStaging.EnvelopeHeight, 0));
            Vector2 b = root.View.WorldToGui(new Vector3(dropX + LetterStaging.EnvelopeWidth / 2, dropY, 0));
            UiParts.Icon(UiPart.Letter, new Rect(a.x, a.y, b.x - a.x, b.y - a.y));
        }

        /// <summary>며칠 뒤의 벚꽃: 마을이 보이는 채로 가운데 작은 창에 그림을 보인다.</summary>
        private void DrawWindow(LetterPicture p, float alpha)
        {
            var tex = pictures.Get(p);
            if (tex == null || closing && handed) return;
            int w = Mathf.RoundToInt(WindowH * WindowAspect);
            var r = new UiRect((MenuDraw.LogicalWidth - w) / 2, 40, w, WindowH);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            MenuDraw.Panel(new UiRect(r.X - WindowBorder, r.Y - WindowBorder, r.W + WindowBorder * 2, r.H + WindowBorder * 2));
            GUI.DrawTexture(MenuDraw.ToScreen(r), tex, ScaleMode.ScaleAndCrop);
            GUI.color = old;
        }
    }
}
