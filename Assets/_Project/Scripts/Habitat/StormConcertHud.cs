// 역할: 폭풍 공연 화면의 양옆 창을 그린다. 왼쪽: 폭풍 하늘을 뒤로 한 폭풍매 큰 그림과 "폭풍매의 마음" 막대. 오른쪽: 나란히 선 목동과 폭풍매.
// 붙이는 곳: 없음 (보통 C# 클래스). StormEncounter가 하나 들고 BandConcertHud.Overlay로 부른다.
// 왜: 비바람·번개는 이 창 안 하늘과 뒤쪽 서식지에서만 보인다. 노트 길에는 아무 효과도 겹치지 않는다(사용자 12-22 시안).
//     노트 길·판정은 마을 공연 화면(BandConcertHud, 나무 라디오 장)을 그대로 쓴다.
// 성능: 하늘·구름·비·나무 그림은 처음에 한 번 작은 텍스처로 만들고, 매 프레임은 텍스처 좌표만 밀어 그린다. 매 프레임 새 메모리를 쓰지 않는다.
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class StormConcertHud
    {
        private const float LeftWidth = 230, RightWidth = 230, MinWidth = 170, EdgeGap = 10, CabinetGap = 14, Strip = 20;
        private const int CloudWidth = 128, RainSize = 128;

        private Texture2D sky, cloudFar, cloudMid, cloudNear, trees, rain, bolt;
        private Sprite[] hawk, herder;
        private string hawkName, heartText, stageText;
        private int shownHits = -1;

        public void Dispose()
        {
            Destroy(ref sky); Destroy(ref cloudFar); Destroy(ref cloudMid); Destroy(ref cloudNear); Destroy(ref trees); Destroy(ref rain); Destroy(ref bolt);
        }

        private static void Destroy(ref Texture2D t)
        {
            if (t != null) Object.Destroy(t);
            t = null;
        }

        /// <summary>공연을 시작할 때 한 번: 그림을 찾고 글을 지금 언어로 만든다.</summary>
        public void Prepare()
        {
            if (sky == null) BuildTextures();
            hawk = new[] { SpriteRegistry.Frame("monster." + StormQuestRules.Species, "idle", 0), SpriteRegistry.Frame("monster." + StormQuestRules.Species, "idle", 1) };
            herder = new[] { SpriteRegistry.Frame(ShepherdArt.Base, "act.flute", 0), SpriteRegistry.Frame(ShepherdArt.Base, "act.flute", 1) };
            hawkName = HintText.MonsterName(StormQuestRules.Species);
            stageText = Hud.Text("storm.concert.stage", "폭풍 무대");
            shownHits = -1;
        }

        /// <param name="lightning">번개 빛 0~1(옵션에서 끄면 0).</param>
        public void Draw(BandConcert c, Rect view, float s, int hits, int need, float lightning)
        {
            if (sky == null || c.State != BandConcert.Phase.Playing) return;
            float y = view.y + (BandStageWindows.TopY + (BandSceneRules.Enabled ? 8 : BandConcertHud.LyricExtra(c))) * s, h = BandStageWindows.WindowHeight * s; // 새 화면은 위 칸이 조금 두껍다
            float left, right;
            if (BandSceneRules.Enabled) BandSceneHud.SideLimits(c, view, y + h + 50 * s, out left, out right); // 누운 길은 아래로 갈수록 넓다: 창 아래 끝에서 잰다
            else
            {
                var lanes = BandConcertHud.LanesRect(c, view, s);
                left = CalmCabinet.OuterLeft(lanes, s);
                right = CalmCabinet.OuterRight(lanes, s);
            }
            left -= CabinetGap * s;
            right += CabinetGap * s;
            double t = c.SongTime;
            double age = t - c.SeatLastSound[0];
            // 곡이 갈수록 비바람이 거세진다. 마지막에 마음을 다 얻으면 창 하늘이 개기 시작한다.
            float force = hits >= need ? 0.35f : Mathf.Lerp(0.55f, 1f, (float)c.Progress);
            float avail = left - view.x - EdgeGap * s, w = Mathf.Min(LeftWidth * s, avail);
            if (w >= MinWidth * s)
            {
                var box = new Rect(Mathf.Round(view.x + EdgeGap * s + (avail - w) / 2), y, Mathf.Round(w), h);
                DrawHawk(box, (float)t, age, force, lightning, s);
                DrawHeart(new Rect(box.x, box.yMax + 6 * s, box.width, 44 * s), hits, need, s);
            }
            avail = view.xMax - EdgeGap * s - right;
            w = Mathf.Min(RightWidth * s, avail);
            if (w >= MinWidth * s) DrawStage(new Rect(Mathf.Round(right + (avail - w) / 2), y, Mathf.Round(w), h), c, (float)t, age, force, lightning, s);
        }

        private void DrawHawk(Rect box, float t, double age, float force, float lightning, float s)
        {
            var inner = Window(box, t, force, lightning, 0.2f, s);
            var art = new Rect(inner.x + 6 * s, inner.y + 14 * s, inner.width - 12 * s, inner.height - 20 * s);
            RabiPortrait.Draw(art, StormQuestRules.Species, Time.unscaledTime, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(StormQuestRules.Species), PortraitPoseKind.Sing);
            if (age < 0 || age >= BandStageWindows.NoteSeconds) return;
            var head = RabiPortrait.LastHeadTop;
            float side = RabiPortrait.LastFacesRight ? 1f : -1f;
            BandStageWindows.NoteMark(new Vector2(Mathf.Clamp(head.x + side * 28 * s, inner.x + 10 * s, inner.xMax - 10 * s), Mathf.Max(inner.y + 22 * s, head.y + 6 * s)),
                (float)(age / BandStageWindows.NoteSeconds), UiSkin.AccentOnDark, s);
        }

        /// <summary>폭풍매의 마음: 맞힌 노트가 쌓여 다 차면 공연이 끝난 뒤 테이밍된다.</summary>
        private void DrawHeart(Rect box, int hits, int need, float s)
        {
            if (hits != shownHits)
            {
                shownHits = hits; // 맞힌 수가 바뀔 때만 글을 만든다
                heartText = hits >= need
                    ? Hud.Format("storm.concert.heart_full", "{0}가 마음을 열었어요!", hawkName)
                    : Hud.Format("storm.concert.heart", "{0}의 마음 {1}/{2}", hawkName, hits, need);
            }
            Hud.Box(box, 0.92f);
            UiSkin.Label(new Rect(box.x + 8 * s, box.y + 6 * s, box.width - 16 * s, 16 * s), heartText, Hud.Style(11, TextAnchor.MiddleCenter, true), hits >= need ? UiSkin.Good : UiSkin.Text);
            Hud.Bar(new Rect(box.x + 12 * s, box.y + 27 * s, box.width - 24 * s, 8 * s), need > 0 ? (float)hits / need : 0f, hits >= need ? UiSkin.Good : UiSkin.AccentFill);
        }

        private void DrawStage(Rect box, BandConcert c, float t, double age, float force, float lightning, float s)
        {
            var inner = Window(box, t, force, lightning, 0.7f, s);
            float feet = inner.yMax - 12 * s;
            int beat = c.BeatSeconds > 0 && t > 0 ? (int)(t / c.BeatSeconds) & 1 : 0;
            float hop = age >= 0 && age < BandStageWindows.HopSeconds ? Mathf.Round(4 * s * (float)(1 - age / BandStageWindows.HopSeconds)) : 0;
            float hx = inner.x + inner.width * 0.3f, bx = inner.x + inner.width * 0.7f;
            var shade = new Color(0, 0, 0, 0.3f);
            UiSkin.Fill(new Rect(Mathf.Round(hx - 14 * s), Mathf.Round(feet - 3 * s), 28 * s, 4 * s), shade);
            UiSkin.Fill(new Rect(Mathf.Round(bx - 20 * s), Mathf.Round(feet - 3 * s), 40 * s, 4 * s), shade);
            BandStageWindows.SpriteFeet(new Vector2(hx, feet), inner.width * 0.45f, 64 * s, herder[beat]);
            float h = BandStageWindows.SpriteFeet(new Vector2(bx, feet - hop), inner.width * 0.5f, 70 * s, hawk[beat]);
            if (age >= 0 && age < BandStageWindows.NoteSeconds)
                BandStageWindows.NoteMark(new Vector2(bx + 14 * s, feet - hop - h - 4 * s), (float)(age / BandStageWindows.NoteSeconds), UiSkin.AccentOnDark, s);
            BandStageWindows.StageTitle(box, stageText, s);
        }

        /// <summary>창 테두리 + 폭풍 하늘(번개 줄기, 구름 세 겹, 나무 그림자, 비). 안쪽 칸을 돌려준다.</summary>
        private Rect Window(Rect box, float t, float force, float lightning, float boltAt, float s)
        {
            UiSkin.Section(box, s, null, null); // 칸 자리를 HudZones에 적는다
            var r = new Rect(box.x + 6 * s, box.y + 6 * s, box.width - 12 * s, box.height - 12 * s);
            if (Event.current.type != EventType.Repaint) return r;
            var old = GUI.color;
            // 번개 빛은 하늘 색을 살짝 밝히는 것뿐이다(번쩍이는 흰 판을 덮지 않는다).
            float lit = 1f + lightning * 0.6f;
            GUI.color = new Color(0.62f * lit, 0.62f * lit, 0.62f * lit, 1f);
            GUI.DrawTexture(r, sky);
            if (lightning > 0.03f)
            {
                GUI.color = new Color(1f, 1f, 0.95f, lightning * 0.55f);
                float bw = 40 * s;
                GUI.DrawTexture(new Rect(Mathf.Round(r.x + (r.width - bw) * boltAt), r.y + 14 * s, bw, 96 * s), bolt);
            }
            GUI.color = new Color(0.62f * lit, 0.62f * lit, 0.62f * lit, 1f);
            Layer(cloudFar, new Rect(r.x, r.y, r.width, 72 * s), t * 0.10f * force, s);
            Layer(cloudMid, new Rect(r.x, r.y, r.width, 54 * s), t * 0.18f * force + 0.3f, s);
            Layer(cloudNear, new Rect(r.x, r.y, r.width, 36 * s), t * 0.30f * force + 0.6f, s);
            Layer(trees, new Rect(r.x, r.yMax - 48 * s, r.width, 48 * s), boltAt, s);
            GUI.color = new Color(1, 1, 1, 0.4f * force);
            float u = r.width / (RainSize * s), v = r.height / (RainSize * s);
            // 비 무늬를 왼쪽 아래로 민다(기울기는 서식지 비와 같은 방향).
            GUI.DrawTextureWithTexCoords(r, rain, new Rect(Mathf.Repeat(t * 1.9f, 1f), Mathf.Repeat(t * 2.6f, 1f), u, v));
            GUI.color = old;
            return r;
        }

        private static void Layer(Texture2D tex, Rect r, float shift, float s)
        {
            GUI.DrawTextureWithTexCoords(r, tex, new Rect(Mathf.Repeat(shift, 1f), 0, r.width / (CloudWidth * s), 1));
        }

        // ---------- 그림 만들기(한 번) ----------

        private static Texture2D NewTexture(int w, int h, TextureWrapMode wrap)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = wrap };
        }

        private void BuildTextures()
        {
            sky = NewTexture(1, 32, TextureWrapMode.Clamp);
            for (int y = 0; y < 32; y++) sky.SetPixel(0, y, Color.Lerp(new Color32(112, 131, 156, 255), new Color32(56, 66, 94, 255), y / 31f));
            sky.Apply();
            cloudFar = Cloud(72, new Color32(100, 113, 146, 255), 0, 9);
            cloudMid = Cloud(54, new Color32(74, 84, 116, 255), 1, 8);
            cloudNear = Cloud(36, new Color32(52, 60, 88, 255), 2, 6);
            trees = NewTexture(CloudWidth, 48, TextureWrapMode.Repeat);
            var clear = new Color32(0, 0, 0, 0);
            for (int x = 0; x < CloudWidth; x++)
            {
                float a = x / (float)CloudWidth * Mathf.PI * 2f;
                // 되풀이해도 이어지게 한 바퀴에 정수 번 물결치는 값만 쓴다.
                int back = Mathf.RoundToInt(34 + Mathf.Sin(a * 3) * 4 + Mathf.Sin(a * 8 + 1) * 3 + (x % 8 < 4 ? 2 : 0));
                int front = Mathf.RoundToInt(18 + Mathf.Sin(a * 2 + 2) * 4 + Mathf.Sin(a * 11) * 2 + (x % 16 < 8 ? 3 : 0));
                for (int y = 0; y < 48; y++) trees.SetPixel(x, y, y < front ? new Color32(38, 55, 61, 255) : y < back ? new Color32(61, 80, 93, 255) : clear);
            }
            trees.Apply();
            rain = NewTexture(RainSize, RainSize, TextureWrapMode.Repeat);
            var px = new Color32[RainSize * RainSize];
            var rng = new System.Random(7);
            for (int i = 0; i < 34; i++)
            {
                int x = rng.Next(RainSize), y = rng.Next(RainSize);
                for (int k = 0; k < 10; k++)
                    px[(y + k) % RainSize * RainSize + (x + k * 3 / 4) % RainSize] = new Color32(196, 220, 240, 255);
            }
            rain.SetPixels32(px);
            rain.Apply();
            bolt = NewTexture(20, 48, TextureWrapMode.Clamp);
            bolt.SetPixels32(new Color32[20 * 48]);
            int bx = 11;
            for (int y = 47; y >= 0; y--)
            {
                if (y % 5 == 0) bx = Mathf.Clamp(bx + rng.Next(-4, 5), 3, 16);
                bolt.SetPixel(bx, y, Color.white);
                if (y > 18) bolt.SetPixel(bx + 1, y, Color.white);
            }
            bolt.Apply();
        }

        private static Texture2D Cloud(int h, Color32 color, int seed, float bump)
        {
            var tex = NewTexture(CloudWidth, h, TextureWrapMode.Repeat);
            var clear = new Color32(0, 0, 0, 0);
            for (int x = 0; x < CloudWidth; x++)
            {
                float a = x / 2 * 2 / (float)CloudWidth * Mathf.PI * 2f;
                int edge = Mathf.RoundToInt((bump * 1.6f + Mathf.Sin(a * 3 + seed) * bump * 0.8f + Mathf.Sin(a * 7 + seed * 2) * bump * 0.5f) / 2) * 2;
                for (int y = 0; y < h; y++) tex.SetPixel(x, y, y >= edge ? color : clear);
            }
            tex.Apply();
            return tex;
        }
    }
}
