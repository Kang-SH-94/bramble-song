// 역할: 짝짓기 뒤 짧은 장면을 화면 전체에 그린다. 두 라비가 다가와 노래를 주고받으면 둥지에 알이 놓인다. 꾹 누르면 건너뛴다.
// 붙이는 곳: 없음 (일반 C# 클래스). NurseryPanel이 짝짓기가 된 뒤 Play를 부르고, 끝날 때까지 선반 화면 대신 Draw를 부른다. 시간표는 PairSceneRules.
// 왜: 단추를 누르면 알이 바로 생겨 짝을 지었다는 느낌이 없었다. 알은 장면 전에 이미 저장되므로 중간에 꺼도 잃지 않는다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Story;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class PairSceneView
    {
        private const float BackBright = 0.5f;
        private const string NotePicture = "Ranch/icon_note";
        private static readonly Color EggGlow = new Color(1f, 0.89f, 0.6f);
        private static readonly Color Night = new Color(0.09f, 0.06f, 0.05f);
        private static readonly Color[] NoteColors = { new Color(0.62f, 0.8f, 1f), new Color(1f, 0.72f, 0.8f) };

        private readonly SkipHoldKey skip = new SkipHoldKey();
        private readonly string[] front = new string[2], sing = new string[2], happy = new string[2];
        private string egg, laidText, whenText;
        private float time;
        private int notesPlayed, lastFrame;
        private bool landed;

        public bool Playing { get; private set; }

        public void Play(MonsterInstance father, MonsterInstance mother)
        {
            Prepare(0, father);
            Prepare(1, mother);
            egg = "Nursery/egg_" + father.SpeciesId;
            laidText = VillageText.Format("nursery.egg_laid", "{0} 알을 품었어요", VillageText.MonsterName(father.SpeciesId));
            whenText = VillageText.Get("nursery.egg_when", "내일 아침에 깨요");
            skip.Refresh();
            time = 0f;
            notesPlayed = 0;
            landed = false;
            lastFrame = Time.frameCount;
            Playing = true;
        }

        public void Stop() { Playing = false; }

        private void Prepare(int side, MonsterInstance m)
        {
            string end = PictureCache.Cut + (m.IsVariant ? PictureCache.Lumi : "");
            front[side] = LabiPickerScreen.FrontPath(m.SpeciesId) + end;
            sing[side] = LabiPickerScreen.SingPath(m.SpeciesId) + end;
            happy[side] = LabiPickerScreen.HappyPath(m.SpeciesId) + end;
        }

        /// <summary>paused면 시간이 멈춘다(일시정지 메뉴가 위에 떠 있을 때).</summary>
        public void Draw(bool paused)
        {
            // OnGUI는 한 프레임에 여러 번 불리므로 시간은 프레임마다 한 번만 보낸다.
            if (lastFrame != Time.frameCount)
            {
                lastFrame = Time.frameCount;
                if (!paused) Step();
            }
            if (!paused && Event.current.type == EventType.MouseDown && skip.Press(MenuDraw.ToLogical(Event.current.mousePosition))) Event.current.Use();
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            NurseryShelfView.DrawBack(BackBright);
            if (Event.current.type == EventType.Repaint) DrawStage(w / 2, h / 2 + 186);
            if (time > PairSceneRules.TextAt) DrawText(w / 2, h / 2 - 150);
            // 선반 화면과 오갈 때 짧게 어두워졌다 밝아져 그림이 뚝 바뀌지 않게 한다.
            float dark = Mathf.Max(1f - PairSceneRules.Ramp(time, 0f, 0.35f), PairSceneRules.Ramp(time, PairSceneRules.End - 0.3f, 0.3f));
            if (dark > 0f) MenuDraw.Fill(new UiRect(0, 0, w + 1, h + 1), new Color(Night.r, Night.g, Night.b, dark));
            skip.Draw(w - skip.Width - 14, h - MenuLayout.FooterHeight - 10);
        }

        private void Step()
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // 그림을 읽느라 멈칫한 프레임에 장면이 건너뛰지 않게
            while (notesPlayed < PairSceneRules.NoteCount && time >= PairSceneRules.NoteTime(notesPlayed))
            {
                AudioService.PlayNote(PairSceneRules.NoteSide(notesPlayed) == 0 ? Instrument.Flute : Instrument.Harp, PairSceneRules.NotePitch(notesPlayed), 0.6f);
                notesPlayed++;
            }
            if (!landed && time >= PairSceneRules.EggLanded)
            {
                landed = true;
                AudioService.PlaySfx(SoundKeys.Feed);
            }
            if (skip.Tick() || time >= PairSceneRules.End) Playing = false;
        }

        private void DrawStage(int cx, int floor)
        {
            float s = MenuDraw.Scale;
            var nest = MenuDraw.ToScreen(new UiRect(cx - PairSceneRules.NestW / 2, floor - PairSceneRules.NestH + 6, PairSceneRules.NestW, PairSceneRules.NestH));
            var feet = MenuDraw.ToScreen(new UiRect(cx, floor, 1, 1));
            float glow = PairSceneRules.Ramp(time, PairSceneRules.GlowAt, 0.8f);
            if (glow > 0f) ResultFx.Glow(new Rect(nest.center.x - 150 * s, nest.y - 130 * s, 300 * s, 240 * s), EggGlow, 1.7f * glow);
            UiSkin.FootShadow(new Vector2(nest.center.x, nest.yMax - 3 * s), nest.width * 0.8f);
            PictureCache.DrawStretch(new Rect(nest.x + nest.width * 0.045f, nest.y + nest.height * 0.13f, nest.width * 0.88f, nest.height * 0.44f), PictureCache.Get("Nursery/nest_back"), Color.white);
            float show = PairSceneRules.Ramp(time, PairSceneRules.EggAt, 0.35f);
            var eggPicture = PictureCache.Get(egg); // 장면 처음부터 읽어 두어 알이 나올 때 멈칫하지 않게
            if (show > 0f)
            {
                float e = PairSceneRules.EggSize * s, bottom = nest.y + nest.height * 0.78f - PairSceneRules.EggLift(time) * s;
                PictureCache.DrawFit(new Rect(nest.center.x - e / 2, bottom - e, e, e), eggPicture, new Color(1f, 1f, 1f, show));
            }
            PictureCache.DrawStretch(nest, PictureCache.Get("Nursery/nest_front"), Color.white);
            for (int side = 0; side < 2; side++) DrawLabi(side, feet.x, feet.y, s);
            DrawNotes(feet.x, feet.y, s);
            DrawHeart(feet.x, feet.y, s);
        }

        private void DrawLabi(int side, float cx, float floor, float s)
        {
            float x = cx + (side == 0 ? -1 : 1) * PairSceneRules.Distance(time) * s, size = PairSceneRules.LabiSize * s, hop = PairSceneRules.Hop(time) * s;
            var rest = PictureCache.Get(front[side]);
            var singing = PictureCache.Get(sing[side]);
            var glad = PictureCache.Get(happy[side]);
            // 자세는 두 번만 바뀐다(앉음 → 노래 → 기쁨). 차례인 쪽은 그림을 바꾸지 않고 몸만 들썩여 끊겨 보이지 않는다.
            if (rest == null) rest = singing;
            if (singing == null) singing = rest;
            if (glad == null) glad = singing;
            float toSing = PairSceneRules.Ramp(time, PairSceneRules.SingStart - 0.25f, 0.25f), toGlad = PairSceneRules.Ramp(time, PairSceneRules.EggLanded, 0.3f);
            float turn = PairSceneRules.Singer(time) == side ? 1f : 0.25f;
            float sway = time > PairSceneRules.WalkEnd ? Mathf.Sin(time * 5f + side * 1.5f) * 0.014f * turn : 0f;
            UiSkin.FootShadow(new Vector2(x, floor - 2 * s), size * 0.55f * (1f - hop / (60f * s)));
            float tall = size * (1f + sway), wide = size * (1f - sway * 0.5f);
            var at = new Rect(x - wide / 2, floor - hop - tall, wide, tall);
            if (toGlad > 0f) Blend(at, singing, glad, toGlad, side == 1);
            else Blend(at, rest, singing, toSing, side == 1);
        }

        // 두 자세가 스며든다. 앞 그림을 먼저 다 보이게 둔 채 새 그림을 올려, 바뀌는 동안 몸이 비치지 않게 한다.
        private static void Blend(Rect at, Texture2D from, Texture2D to, float k, bool flip)
        {
            if (k < 1f) PictureCache.DrawFit(at, from, new Color(1f, 1f, 1f, Mathf.Min(1f, 2f - 2f * k)), flip);
            if (k > 0f) PictureCache.DrawFit(at, to, new Color(1f, 1f, 1f, Mathf.Min(1f, 2f * k)), flip);
        }

        // 노래하는 쪽 머리께에서 상대에게로 둥글게 넘어간다.
        private void DrawNotes(float cx, float floor, float s)
        {
            var tex = PictureCache.Get(NotePicture);
            for (int i = 0; i < PairSceneRules.NoteCount; i++)
            {
                float k = PairSceneRules.NoteFlying(i, time);
                if (k < 0f) continue;
                int side = PairSceneRules.NoteSide(i);
                float dir = side == 0 ? 1f : -1f, x = cx + dir * Mathf.Lerp(-120f, 105f, k) * s, y = floor - (150f + Mathf.Sin(k * Mathf.PI) * (62f + i % 2 * 24f)) * s;
                var c = NoteColors[side];
                c.a = Mathf.Min(1f, Mathf.Min(k * 6f, (1f - k) * 4f));
                float size = 30f * s;
                PictureCache.DrawFit(new Rect(x - size / 2, y - size / 2, size, size), tex, c);
            }
        }

        private void DrawHeart(float cx, float floor, float s)
        {
            var tex = PictureCache.Get("Nursery/heart");
            float k = PairSceneRules.Ramp(time, PairSceneRules.HeartAt, 1.3f);
            if (k <= 0f || k >= 1f) return;
            float size = Mathf.Lerp(26f, 46f, Mathf.Min(1f, k * 3f)) * s, y = floor - (190f + 40f * k) * s;
            PictureCache.DrawFit(new Rect(cx - size / 2, y - size / 2, size, size), tex, new Color(1f, 1f, 1f, Mathf.Min(1f, (1f - k) * 3f)));
        }

        private void DrawText(int cx, int y)
        {
            var r = new UiRect(cx - 150, y, 300, 62);
            HudZones.Mark(MenuDraw.ToScreen(r));
            GladeGui.Paper(r, false);
            GladeGui.Big(new UiRect(r.X + 16, r.Y + 7, r.W - 32, 26), laidText, 19, UiSkin.Accent, TextAnchor.MiddleCenter);
            GladeGui.Fit(new UiRect(r.X + 16, r.Y + 34, r.W - 32, 20), whenText, UiSkin.Text);
        }
    }
}
