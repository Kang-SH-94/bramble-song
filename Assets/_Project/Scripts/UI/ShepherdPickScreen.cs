// 역할: 새로 시작할 때 목동(남자·여자)을 고르는 창. 숲속 빈터 배경 위에 나무 액자 두 장으로 목동 그림을 보여 준다. Esc = 타이틀로 돌아가기.
// 붙이는 곳: 없음 (TitleScreen이 "새로 시작"에서 띄운다). 자리 계산은 ShepherdPickLayout.
// 왜: 12-21 사용자 "처음에 남녀를 정할 수 있게". 고른 값은 저장(SaveData.ShepherdGender)에 남고 겉모습만 바뀐다.
//   새로 시작하면 처음 보는 화면인데 글만 있어서, 확정된 목동 큰 그림과 게임 속 작은 모습을 함께 보여 준다.
// 배경은 테이밍 화면의 숲속 빈터 그림을 같이 쓴다: 메인 화면과 같은 곳이라 이어져 보이고 설치 용량도 늘지 않는다.
// 성능: 그림 세 장은 열 때 한 번 읽고 닫을 때 지운다. 그리는 동안 새 메모리를 만들지 않는다.
using System;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class ShepherdPickScreen : MenuScreen
    {
        private const int Male = 0, Female = 1, Count = ShepherdPickLayout.Count;
        private const string ScenePath = "TamingScene/glade";
        private const int WalkFrames = 4;
        private const float WalkFps = 6f;
        /// <summary>고르지 않은 액자를 덮는 그늘, 창 뒤 숲을 어둡게 하는 그늘.</summary>
        private static readonly Color RestShade = new Color(0.10f, 0.09f, 0.12f, 0.26f), SceneShade = new Color(0.05f, 0.07f, 0.05f, 0.52f);
        private static readonly Color RestTint = new Color(0.80f, 0.79f, 0.82f, 1f);

        private readonly Action<ShepherdGender> onPick;
        private readonly string[] names = new string[Count];
        private readonly Texture2D[] figures = new Texture2D[Count];
        private readonly Sprite[,] walk = new Sprite[Count, WalkFrames];
        private Texture2D scene;
        private string title, note, keyMove, keyConfirm, keyCancel, actMove, actConfirm, actCancel;
        private ShepherdPickLayout layout;
        private int forW = -1, forH = -1;

        public ShepherdPickScreen(Action<ShepherdGender> onPick)
        {
            this.onPick = onPick;
        }

        public override int ItemCount { get { return Count; } }
        // 배경 그림을 못 읽었을 때만 뒤의 타이틀을 그린다.
        public override bool DrawsOverPrevious { get { return scene == null; } }

        public override void OnOpen()
        {
            scene = HelpArt.Load(ScenePath);
            figures[Male] = HelpArt.Load("ShepherdArt/shepherd_m");
            figures[Female] = HelpArt.Load("ShepherdArt/shepherd_f");
            for (int g = 0; g < Count; g++)
                for (int f = 0; f < WalkFrames; f++)
                    walk[g, f] = SpriteRegistry.Get((g == Female ? ShepherdLookRules.FemaleBase : ShepherdLookRules.MaleBase) + ".walk_down." + f);
            base.OnOpen();
        }

        public override void OnClose()
        {
            Drop(ref scene);
            for (int i = 0; i < Count; i++) Drop(ref figures[i]);
        }

        public override void Refresh()
        {
            title = Loc.Get("shepherd.pick.title");
            note = Loc.Get("shepherd.pick.note");
            names[Male] = Loc.Get("shepherd.pick.male");
            names[Female] = Loc.Get("shepherd.pick.female");
            keyMove = "←→";
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            keyCancel = GameInput.KeyLabel(GameInput.Cancel);
            actMove = Loc.Get("action.navigate");
            actConfirm = Loc.Get("action.confirm");
            actCancel = Loc.Get("action.cancel");
        }

        public override UiRect ItemRect(int index)
        {
            Ensure();
            var c = layout.Card(index);
            return new UiRect(c.X, c.Y, c.W, layout.Plate(index).Bottom - c.Y); // 이름표를 눌러도 고른다
        }

        private void Ensure()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (w == forW && h == forH) return;
            forW = w;
            forH = h;
            layout = ShepherdPickLayout.For(w, h);
        }

        protected override void Step(int index, int direction)
        {
            // ←→로 두 액자를 오간다
            int next = Mathf.Clamp(index + direction, 0, Count - 1);
            if (next != index) { UiAudio.Play(UiSfx.Move); Cursor.Set(next); }
        }

        protected override void Activate(int index)
        {
            UiAudio.Play(UiSfx.Confirm);
            Root.Pop(this);
            if (onPick != null) onPick(index == Female ? ShepherdGender.Female : ShepherdGender.Male);
        }

        public override void Draw()
        {
            Ensure();
            float s = MenuDraw.Scale;
            var full = new Rect(0, 0, Screen.width, Screen.height);
            if (TitleGlade.BackReady()) TitleGlade.DrawBack(); // 방금 본 메인 화면과 같은 숲이라 화면이 이어진다
            else if (scene != null) DrawScene(full, 0.5f, Color.white);
            MenuDraw.Backdrop(SceneShade);
            for (int i = 0; i < Count; i++) DrawCard(i, s);

            var tr = MenuDraw.ToScreen(layout.Title);
            HudZones.Mark(tr);
            if (!UiParts.Draw(UiPart.Banner, tr, s)) UiSkin.Frame(tr, s);
            tr.y += 3 * s; // 양 끝 말뚝이 위로 솟아 있어 천의 가운데는 그림 가운데보다 조금 아래다(이야기 수첩 제목과 같다)
            UiSkin.OutlinedLabel(tr, title, ResultFx.RoundStyle(18, TextAnchor.MiddleCenter, false), UiSkin.TextOnDark, s * 0.5f);
            MenuDraw.Text(layout.Note, note, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.TextOnDark);

            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            int total = MenuDraw.KeyHintWidth(keyMove, actMove) + MenuDraw.KeyHintWidth(keyConfirm, actConfirm) + MenuDraw.KeyHintWidth(keyCancel, actCancel);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, keyMove, actMove);
            x = MenuDraw.KeyHint(x, bar.Y, keyConfirm, actConfirm);
            MenuDraw.KeyHint(x, bar.Y, keyCancel, actCancel);
        }

        private void DrawCard(int i, float s)
        {
            bool on = i == Selected;
            var r = MenuDraw.ToScreen(layout.Card(i));
            HudZones.Mark(r);
            var tint = on ? Color.white : RestTint;
            r = UiSkin.PictureFrame(r, s);
            if (Event.current.type == EventType.Repaint)
            {
                if (scene != null) DrawScene(r, 0.5f, tint);
                DrawFigure(i, r, tint);
                if (!on) UiSkin.Fill(r, RestShade);
            }

            // 이름표: 고른 쪽은 금빛 나무판, 나머지는 보통 나무판. 게임 속 작은 모습이 이름 왼쪽에서 걷는다.
            var plate = layout.Plate(i);
            var pr = MenuDraw.ToScreen(plate);
            if (!UiSkin.Plank(pr, s, on ? UiPart.ButtonOn : UiPart.Button)) UiSkin.Frame(pr, s, on ? UiSkin.Selected : UiSkin.PanelFill);
            HudZones.BeginAllowEdge(); // 이름표는 일부러 액자 아래 테에 걸친다
            MenuDraw.Text(plate, names[i], MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.RoleGoldInk);
            HudZones.EndAllowEdge();
            DrawSmall(i, r, s, on);
        }

        private void DrawScene(Rect r, float centerX, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            float u, v, uw, vh;
            ShepherdPickLayout.Cover(scene.width, scene.height, r.width, r.height, centerX, out u, out v, out uw, out vh);
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, scene, new Rect(u, v, uw, vh));
            GUI.color = old;
        }

        private void DrawFigure(int i, Rect r, Color tint)
        {
            var tex = figures[i];
            if (tex == null) return;
            float h = r.height * ShepherdPickLayout.FigureHeight, w = h * tex.width / tex.height;
            float foot = r.y + r.height * ShepherdPickLayout.FootLine;
            UiSkin.FootShadow(new Vector2(r.center.x, foot - h * 0.012f), w * 0.62f);
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(UiSkin.Snapped(new Rect(r.center.x - w / 2f, foot - h, w, h)), tex);
            GUI.color = old;
        }

        /// <summary>게임 속 작은 모습(앞을 보고 걷기). 고른 쪽만 걷고, 나머지는 서 있다. 고르기 전에 게임에서 보일 모습을 알 수 있게.</summary>
        private void DrawSmall(int i, Rect card, float s, bool on)
        {
            if (Event.current.type != EventType.Repaint) return;
            var sp = walk[i, on ? (int)(Time.unscaledTime * WalkFps) % WalkFrames : 0];
            if (sp == null || sp.texture == null) return;
            var box = UiSkin.Snapped(new Rect(card.xMax - 62 * s, card.yMax - 84 * s, 52 * s, 60 * s));
            UiSkin.PictureNote(box, s);
            var tr = sp.textureRect;
            float k = Mathf.Min((box.width - 8 * s) / tr.width, (box.height - 10 * s) / tr.height);
            if (k >= 1f) k = Mathf.Floor(k); // 점 필터 그림이라 키울 때는 정수배만(칸 크기가 들쭉날쭉해지지 않게)
            float w = tr.width * k, h = tr.height * k;
            var old = GUI.color;
            GUI.color = on ? Color.white : RestTint;
            GUI.DrawTextureWithTexCoords(UiSkin.Snapped(new Rect(box.center.x - w / 2, box.yMax - 6 * s - h, w, h)), sp.texture,
                new Rect(tr.x / sp.texture.width, tr.y / sp.texture.height, tr.width / sp.texture.width, tr.height / sp.texture.height));
            GUI.color = old;
        }

        private static void Drop(ref Texture2D tex)
        {
            if (tex != null) UnityEngine.Object.Destroy(tex);
            tex = null;
        }
    }
}
