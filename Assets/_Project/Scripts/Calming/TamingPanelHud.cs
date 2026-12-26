// 역할: 테이밍창 새 화면의 아래 판(라비 부름 줄, 내 대답 줄, 키 칸), 양옆 덩굴 게이지(편안함·경계), 지금 할 일·판정·콤보 큰 글, 시작 전 안내를 그린다.
// 붙이는 곳: 없음 (보통 C# 클래스). TamingSceneHud가 하나 들고, CalmHud가 풍경을 그린 뒤 Draw를 부른다.
// 박자 표시는 예전 화면(GestureCalmHud)과 같은 규칙을 쓴다: 칸 번쩍임 BeatGlowRules, 방울 자리 MarkLayoutRules.BeatX, 쉬는 박 RestDotRules.
// 판 테두리는 입고 있는 공연 테두리 옷(RhythmSkin)의 난간 그림이다.
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class TamingPanelHud
    {
        private const float RailWidth = 26, BurstSeconds = 0.5f, FollowFlashBeats = 0.45f, JudgeSeconds = 0.7f;
        private static readonly Color CallColor = new Color32(255, 214, 120, 255), AnswerColor = new Color32(150, 240, 150, 255), Cream = new Color32(247, 233, 200, 255), Ink = new Color32(58, 42, 34, 255), Bad = new Color32(255, 138, 112, 255);
        private static readonly string[] Digits = { "", "1", "2", "3", "4" };
        private static readonly string[] BudPaths = { "RhythmFx/bud0", "RhythmFx/bud1", "RhythmFx/bud2", "RhythmFx/bud3" };
        private static readonly float[] BudSizes = { 40, 52, 76, 96 };

        private readonly TamingSceneHud scene;
        private readonly HalfBeatMark[] rests = new HalfBeatMark[RestDotRules.Slots];
        // 맞힌 자리에서 퍼지는 빛 고리(정한 칸만 돌려 쓴다)
        private readonly float[] burstAt = { -10, -10, -10, -10 };
        private readonly float[] burstX = new float[4];
        private readonly int[] burstKind = new int[4];
        private int burstNext;
        // 글: 값이 바뀔 때만 다시 만든다
        private int shownCombo = -1, calmPct = -1, alertPct = -1;
        private string comboDigits, calmText, alertText;

        private float u, cx, top, s;

        public TamingPanelHud(TamingSceneHud owner) { scene = owner; }

        private static Color Fade(Color c, float a) { return TamingSceneHud.Fade(c, a); }
        private Rect Area(float x, float y, float w, float h) { return new Rect(cx + x * u, top + y * u, w * u, h * u); }
        /// <summary>박 자리(0~3.5)의 x(판 가운데에서의 거리).</summary>
        private static float BeatX(double beat) { return MarkLayoutRules.BeatX(-TamingSceneRules.RowHalf, TamingSceneRules.SlotWidth, beat); }

        /// <summary>새로 맞혔다: 지금 박에 가장 가까운 자리에서 꽃이 터진다.</summary>
        public void NoteHit(ICalmView c, float t, bool fx)
        {
            int cycle;
            double beat = c.Session.CycleBeat(c.CalmNow, out cycle) - GestureRules.AnswerStart;
            float x = BeatX(Mathf.Clamp(Mathf.Round((float)beat * 2) / 2, 0, 3.5f));
            burstAt[burstNext] = t;
            burstX[burstNext] = x;
            burstKind[burstNext] = c.LastLane;
            burstNext = (burstNext + 1) % burstAt.Length;
            if (!fx) return;
            float bx = cx / u - GameRoot.Instance.View.ScreenRect.x / u + x;
            scene.Bits.Spray(bx, TamingSceneRules.AnswerY, 5, Flower(c.LastLane), TamingSceneHud.BitStar, Color.white, 800, 0.8f, 32, 0.9f, 900);
            scene.Bits.Spray(bx, TamingSceneRules.AnswerY, 4, RhythmBits.Dot, RhythmBits.Dot, TamingSceneHud.KindColor(c.LastLane), 800, 1f, 14, 0.6f, 500);
        }

        private static int Flower(int kind)
        {
            switch (kind & 3)
            {
                case 0: return TamingSceneHud.BitBlue;
                case 1: return TamingSceneHud.BitLeaf;
                case 2: return TamingSceneHud.BitGold;
                default: return TamingSceneHud.BitPink;
            }
        }

        public void Draw(ICalmView c, float scale)
        {
            u = scene.U;
            cx = scene.Cx;
            top = scene.Top;
            s = scale;
            var ses = c.Session;
            DrawGauge(false, scene.Calm, c.Elapsed);
            DrawGauge(true, scene.Alert, c.Elapsed);
            DrawFrame();
            HudZones.BeginAllowEdge(); // 판 테에 걸친 이름표와 풍경 위에 뜨는 큰 글이라 칸넘침 검사에서 뺀다
            if (ses == null) DrawWaiting(c);
            else
            {
                DrawRows(c, ses);
                DrawTexts(c, ses);
            }
            DrawKeys(c, ses);
            HudZones.EndAllowEdge();
        }

        // ---------- 판 ----------

        private void DrawFrame()
        {
            var r = Area(-TamingSceneRules.PanelHalf, TamingSceneRules.PanelTop, TamingSceneRules.PanelHalf * 2, TamingSceneRules.PanelHeight);
            HudZones.Mark(r);
            if (Event.current.type != EventType.Repaint) return;
            var skin = scene.Skin;
            RhythmPaint.Glow(cx, r.center.y, 720 * u, scene.Calm > 0.4f ? RhythmSkin.Gold : new Color32(90, 150, 220, 255), 0.16f + 0.2f * scene.Calm, 0.5f);
            UiSkin.Round(new Rect(r.x - 4 * u, r.y + 6 * u, r.width + 8 * u, r.height + 2 * u), 14 * u, new Color(0, 0, 0, 0.35f));
            UiSkin.Round(r, 10 * u, Fade(skin.Floor, 0.93f));
            var rail = PictureCache.Get(skin.RailPath);
            if (rail != null)
            {
                float m = RailWidth * u;
                Rail(rail, skin, r.x, r.y, r.height, 0);
                Rail(rail, skin, r.xMax, r.yMax, r.height, 180);
                Rail(rail, skin, r.x, r.y + m, r.width, -90);
                Rail(rail, skin, r.xMax, r.yMax - m, r.width, 90);
            }
            float line = Mathf.Max(1, 2 * u), inset = RailWidth * u;
            UiSkin.RoundLine(r, 6 * u, line, skin.Line);
            UiSkin.RoundLine(new Rect(r.x + inset, r.y + inset, r.width - 2 * inset, r.height - 2 * inset), 4 * u, line, Fade(skin.Line, 0.7f));
            for (int i = 0; i < 4; i++) Gem((i & 1) == 0 ? r.x + inset / 2 : r.xMax - inset / 2, i < 2 ? r.y + inset / 2 : r.yMax - inset / 2, skin);
        }

        /// <summary>난간 두 줄이 만나는 모서리를 덮는 보석 못.</summary>
        private void Gem(float x, float y, RhythmSkin skin)
        {
            float r = 19 * u;
            RhythmPaint.Glow(x, y, 44 * u, skin.Gem, 0.35f + 0.3f * scene.Calm);
            UiSkin.Round(new Rect(x - r, y - r, r * 2, r * 2), r, skin.KeyFill);
            UiSkin.RoundLine(new Rect(x - r, y - r, r * 2, r * 2), r, Mathf.Max(1, 3 * u), skin.Line);
            r = 10 * u;
            UiSkin.Round(new Rect(x - r, y - r, r * 2, r * 2), r, skin.Gem);
            UiSkin.Round(new Rect(x - r * 0.6f, y - r * 0.7f, r * 0.7f, r * 0.6f), r * 0.3f, new Color(1, 1, 1, 0.75f));
        }

        /// <summary>난간 그림을 (x, y)에서 아래로 length만큼 이어 붙인다. angle로 돌려 네 변에 쓴다.</summary>
        private void Rail(Texture2D tex, RhythmSkin skin, float x, float y, float length, float angle)
        {
            var old = GUI.matrix;
            if (angle != 0) GUIUtility.RotateAroundPivot(angle, new Vector2(x, y));
            float w = RailWidth * u, tile = w * tex.height / tex.width;
            int i = 0;
            for (float at = 0; at < length - 0.5f; at += tile, i++)
            {
                float part = Mathf.Min(tile, length - at) / tile;
                bool flip = skin.Flip && (i & 1) == 1;
                GUI.DrawTextureWithTexCoords(new Rect(x, y + at, w, tile * part), tex, flip ? new Rect(0, part, 1, -part) : new Rect(0, 1 - part, 1, part));
            }
            GUI.matrix = old;
        }

        // ---------- 부름·대답 줄 ----------

        private void DrawRows(ICalmView c, CalmSession ses)
        {
            double now = c.CalmNow, spb = ses.SecondsPerBeat;
            int cycle;
            double cb = ses.CycleBeat(now, out cycle);
            bool counting = ses.IsCountingDown(now), inCall = !counting && cb < GestureRules.CallBeats;
            int countLeft = counting ? ses.CountInLeft(now) : ses.AnswerCountLeft(now);
            bool answering = !counting && !inCall && countLeft == 0;
            var boss = TamingSceneHud.BossOf(c);
            double callAt = counting ? -9 : cb >= GestureRules.CycleBeats - 0.5 ? cb - GestureRules.CycleBeats : inCall ? cb : -9;
            double answerAt = !counting && cb >= GestureRules.AnswerStart - 0.5 ? cb - GestureRules.AnswerStart : -9;
            double follow = answering ? cb - GestureRules.AnswerStart : -9; // 대답하는 동안 부름 줄에도 같은 박을 보여 준다
            const float callY = TamingSceneRules.CallY, answerY = TamingSceneRules.AnswerY;
            var cues = ses.Cues;
            var notes = ses.Notes;

            Slots(callY, callAt, inCall, CallColor);
            Slots(answerY, answerAt, answering, AnswerColor);
            RowName(callY, Hud.Text("calm.g.call", "라비 부름"), inCall, CallColor);
            RowName(answerY, Hud.Text("taming.row.answer", "내 대답"), answering || (!counting && countLeft > 0), AnswerColor);
            if (Event.current.type != EventType.Repaint) return;

            // 쉬는 박·음이 있는 박 점. 누를 키는 알려 주지 않는다(예전 화면과 같은 정보).
            RestDotRules.Clear(rests);
            for (int i = 0; i < cues.Count; i++) if (cues[i].Cycle == cycle) RestDotRules.Mark(rests, cues[i].Beat, cues[i].HoldBeats);
            Dots(callY, follow >= 0 ? follow : callAt, inCall ? cb : 4);
            RestDotRules.Clear(rests);
            for (int i = 0; i < notes.Count; i++) if (notes[i].Cycle == cycle) RestDotRules.Mark(rests, notes[i].Beat, notes[i].HoldBeats);
            Dots(answerY, answerAt, -1);
            PassLine(callY, callAt, CallColor, 1);
            PassLine(callY, follow, AnswerColor, 0.7f);
            PassLine(answerY, answerAt, AnswerColor, 1);

            if (countLeft > 0 && countLeft < Digits.Length)
            {
                double beat = counting ? (now - ses.CountInStart) / spb : cb;
                float f = (float)(beat - System.Math.Floor(beat)), x = -TamingSceneRules.RowHalf + (4 - countLeft + 0.5f) * TamingSceneRules.SlotWidth;
                RhythmPaint.Glow(cx + x * u, top + answerY * u, 110 * u, RhythmSkin.Gold, 0.6f * (1 - f));
                RhythmText.Big(Area(x - 90, answerY - 60, 180, 120), Digits[countLeft], 42, RhythmSkin.Gold, 1 + 0.35f * (1 - TamingSceneHud.Ease(Mathf.Clamp01(f * 4))), true, s);
            }

            for (int i = 0; i < cues.Count; i++) // foreach는 열거자를 새로 만든다(메모리 할당)
            {
                var q = cues[i];
                if (q.Cycle != cycle || now < q.Time - 0.02) continue;
                float age = (float)(now - q.Time), x = BeatX(q.Beat);
                int kind = (int)q.Kind;
                float cover = FogVeilRules.CoverOf(boss, ses, i, cb), clear = 1 - cover;
                if (cover > 0)
                {
                    // 안개 장막: 칠 때는 키 글자와 색 대신 흐린 "?"만. 박 자리는 그대로 보인다.
                    UiSkin.Round(Area(x - 30, callY - 30, 60, 60), 30 * u, Fade(UiSkin.FogMark, UiSkin.FogMark.a * cover));
                    RhythmText.Big(Area(x - 40, callY - 40, 80, 80), "?", 18, Fade(UiSkin.TextOnDark, cover), 1, false, s);
                    if (cover >= 1) continue;
                }
                var col = TamingSceneHud.KindColor(kind);
                if (q.HoldBeats > 0) Tail(x, callY, q.HoldBeats, col, (float)(age / (q.HoldBeats * spb)), clear);
                if (age < 0.5f) RhythmPaint.Glow(cx + x * u, top + callY * u, 130 * u, col, 1 - age / 0.5f);
                float pop = age < 0.16f ? 1 + (1 - Mathf.Clamp01(age / 0.16f)) * (MarkLayoutRules.MaxPop - 1) : 1, since = follow >= 0 ? (float)(follow - q.Beat) : -1;
                if (since >= 0 && since < FollowFlashBeats)
                {
                    float k = 1 - since / FollowFlashBeats;
                    RhythmPaint.Glow(cx + x * u, top + callY * u, 100 * u, col, 0.8f * k);
                    pop = Mathf.Max(pop, 1 + k * (MarkLayoutRules.MaxPop - 1));
                }
                Orb(x, callY, kind, pop, (follow >= 0 && since >= FollowFlashBeats ? 0.5f : 1) * clear);
            }

            bool hint = ses.Tier.ShowHint(cycle);
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (n.Cycle != cycle) continue;
                float x = BeatX(n.Beat);
                bool good = n.Judged && (n.Result == Judgement.Perfect || n.Result == Judgement.Good), shown = hint && !inCall && !(boss != null && boss.FogActive);
                var col = TamingSceneHud.KindColor(n.Note);
                if (n.IsHold && (good || n.HoldBroken || (shown && !n.Judged)))
                {
                    float fill = n.HoldDone ? 1 : ses.Holding == n ? 1 - (float)((n.HoldEndAt - now) / (n.HoldBeats * spb)) : 0;
                    Tail(x, answerY, n.HoldBeats, n.HoldBroken ? Bad : col, fill, n.Judged ? 1 : 0.4f);
                }
                if (good) Orb(x, answerY, n.Note, 1, 1);
                else if (n.Judged) RhythmText.Big(Area(x - 40, answerY - 40, 80, 80), "×", 24, Bad, 1, false, s);
                else
                {
                    if (shown) Orb(x, answerY, n.Note, 1, 0.38f);
                    float left = (float)(n.Time - now);
                    if (answering && left > -0.15f && left < 0.6f)
                    {
                        // 박에 맞춰 좁아지는 고리: 언제 누를지만 알려 준다
                        float r = 36 + 18 * Mathf.Clamp01(left / 0.6f);
                        r = Mathf.Min(r, TamingSceneRules.RowHeight / 2);
                        UiSkin.RoundLine(Area(x - r, answerY - r, r * 2, r * 2), r * u, Mathf.Max(1, 3 * u), new Color(1, 1, 1, 0.85f - 0.8f * Mathf.Clamp01(left / 0.6f)));
                    }
                }
            }
            for (int i = 0; i < burstAt.Length; i++)
            {
                float k = (c.Elapsed - burstAt[i]) / BurstSeconds;
                if (k < 0 || k >= 1) continue;
                float e = TamingSceneHud.Ease(k), f = 1 - k, px = cx + burstX[i] * u, py = top + answerY * u;
                var col = TamingSceneHud.KindColor(burstKind[i]);
                RhythmPaint.Glow(px, py, 120 * (0.6f + 0.4f * e) * u, col, f);
                RhythmPaint.Ring(px, py, (42 + 48 * e) * u, col, f);
                RhythmPaint.Ring(px, py, (36 + 70 * e) * u, RhythmSkin.Gold, f * 0.8f);
            }
        }

        private void Slots(float y, double at, bool on, Color col)
        {
            if (Event.current.type != EventType.Repaint) return;
            const float w = TamingSceneRules.SlotWidth, h = TamingSceneRules.RowHeight;
            for (int i = 0; i < 4; i++)
            {
                // 칸은 박 소리가 나는 순간에 밝아지고 그 박 동안 흐려진다(BeatGlowRules, 작업 규칙 2번)
                var r = Area(-TamingSceneRules.RowHalf + i * w + 5, y - h / 2, w - 10, h);
                bool lit = on && BeatGlowRules.IsCurrent(at, i);
                UiSkin.Round(r, 18 * u, lit ? Fade(col, 0.1f + BeatGlowRules.Glow(at, i)) : new Color(1, 1, 1, 0.07f));
                UiSkin.RoundLine(r, 18 * u, Mathf.Max(1, (lit ? 4 : 2) * u), lit ? col : new Color(1, 1, 1, 0.2f));
            }
        }

        /// <summary>박 점. shown 박까지는 방울이 떠 있으니 그 자리의 음 점은 쉰다(흐린 방울에 점이 비쳐 글자를 가린다).</summary>
        private void Dots(float y, double at, double shown)
        {
            for (int i = 0; i < rests.Length; i++)
            {
                float x = BeatX(RestDotRules.BeatOf(i));
                bool lit = i % 2 == 0 ? BeatGlowRules.IsCurrent(at, i / 2) : RestDotRules.IsLit(at, i);
                if (rests[i] == HalfBeatMark.Note && RestDotRules.BeatOf(i) <= shown) continue;
                if (rests[i] == HalfBeatMark.Note) UiSkin.Round(Area(x - 7, y - 7, 14, 14), 7 * u, new Color(1, 1, 1, lit ? 1 : 0.6f));
                else if (rests[i] == HalfBeatMark.Held) UiSkin.Round(Area(x - 9, y - 2, 18, 4), 2 * u, new Color(1, 1, 1, lit ? 0.8f : 0.35f));
                else UiSkin.RoundLine(Area(x - 6, y - 6, 12, 12), 6 * u, Mathf.Max(1, 2 * u), lit ? RhythmSkin.Gold : new Color(1, 1, 1, 0.3f));
            }
        }

        private void PassLine(float y, double at, Color col, float alpha)
        {
            if (at < -MarkLayoutRules.BeatOffset || at >= 4 - MarkLayoutRules.BeatOffset) return;
            float x = BeatX(at);
            RhythmPaint.Glow(cx + x * u, top + y * u, 70 * u, col, 0.5f * alpha);
            UiSkin.Round(Area(x - 3, y - TamingSceneRules.RowHeight / 2, 6, TamingSceneRules.RowHeight), 3 * u, Fade(col, 0.95f * alpha));
        }

        private void Orb(float x, float y, int kind, float scale, float alpha)
        {
            float r = TamingSceneRules.OrbSize / 2 * scale / TamingArt.OrbFill;
            RhythmPaint.Tex(Area(x - r, y - r, r * 2, r * 2), scene.Art.Orb(kind, TamingSceneHud.KindColor(kind)), new Color(1, 1, 1, alpha));
            // 방울 속은 지금 설정된 키 글자(몸짓 이름만 있으면 외워야 했다는 소감)
            UiSkin.Label(Area(x - 40, y - 34, 80, 68), CalmHud.RhythmKeyLabel(kind), Hud.Style(18, TextAnchor.MiddleCenter, true), Fade(UiSkin.RoleGoldInk, alpha));
        }

        /// <summary>길게 누르는 띠. 끝은 줄 안쪽까지만.</summary>
        private void Tail(float x, float y, double beats, Color col, float fill, float alpha)
        {
            float w = Mathf.Min((float)beats * TamingSceneRules.SlotWidth, TamingSceneRules.RowHalf - 10 - x);
            UiSkin.Round(Area(x, y - 19, w, 38), 19 * u, new Color(0.08f, 0.05f, 0.16f, 0.7f * alpha));
            UiSkin.Round(Area(x, y - 14, w, 28), 14 * u, Fade(col, 0.4f * alpha));
            if (fill > 0) UiSkin.Round(Area(x, y - 14, Mathf.Max(28, w * Mathf.Clamp01(fill)), 28), 14 * u, Fade(col, alpha));
        }

        private void RowName(float y, string name, bool on, Color col)
        {
            var style = Hud.Style(12, TextAnchor.MiddleCenter, true);
            float w = Mathf.Max(132 * u, Hud.TextWidth(name, style) + 16 * s);
            var r = new Rect(cx - (TamingSceneRules.PanelHalf - 36) * u - w, top + (y - 25) * u, w, 50 * u);
            if (Event.current.type == EventType.Repaint)
            {
                UiSkin.Round(r, 25 * u, on ? col : Cream);
                UiSkin.RoundLine(r, 25 * u, Mathf.Max(1, 4 * u), scene.Skin.Line);
            }
            UiSkin.Label(r, name, style, Ink);
        }

        // ---------- 키 칸 ----------

        private void DrawKeys(ICalmView c, CalmSession ses)
        {
            var columns = GestureCalmHud.ColumnsFor(ses != null ? ses.KeyCount : c.CalmKeyCount);
            float cell = TamingSceneRules.RowHalf * 2 / columns.Length, w = Mathf.Min(96, cell - 26);
            var e = Event.current;
            var keyStyle = Hud.Style(16, TextAnchor.MiddleCenter, true);
            var nameStyle = Hud.Style(11, TextAnchor.UpperCenter);
            var skin = scene.Skin;
            for (int i = 0; i < columns.Length; i++)
            {
                int kind = columns[i];
                float x = -TamingSceneRules.RowHalf + (i + 0.5f) * cell;
                var area = Area(x - cell / 2, TamingSceneRules.KeyTop, cell, TamingSceneRules.KeyNameTop + 32 - TamingSceneRules.KeyTop);
                if (ses != null && e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
                {
                    PlayInput.Click(ClickAction.Rhythm0 + kind); // 마우스로 눌러도 그 키를 누른 것으로 친다
                    e.Use();
                }
                bool down = ses != null && c.LastLane == kind && c.Elapsed - c.LastLaneAt < 0.14f;
                var col = TamingSceneHud.KindColor(kind);
                var r = Area(x - w / 2, TamingSceneRules.KeyTop + (down ? 3 : 0), w, TamingSceneRules.KeyHeight - 4);
                if (e.type == EventType.Repaint)
                {
                    if (down) RhythmPaint.Glow(r.center.x, r.center.y, 110 * u, col, 0.7f);
                    UiSkin.Round(new Rect(r.x - 2 * u, r.y + 4 * u, r.width + 4 * u, r.height + 2 * u), 10 * u, new Color(0.02f, 0.02f, 0.05f, 0.6f));
                    UiSkin.Round(r, 9 * u, down ? col : skin.KeyFill);
                    UiSkin.RoundLine(r, 9 * u, Mathf.Max(1, 3 * u), skin.Line);
                    UiSkin.Round(new Rect(r.x + r.width * 0.24f, r.yMax - 9 * u, r.width * 0.52f, 4 * u), 2 * u, col);
                }
                UiSkin.Label(new Rect(r.x, r.y - 3 * u, r.width, r.height), CalmHud.RhythmKeyLabel(kind), keyStyle, down ? UiSkin.RoleGoldInk : skin.KeyInk);
                UiSkin.Label(Area(x - cell / 2, TamingSceneRules.KeyNameTop, cell, 32), GestureCalmHud.PartName(kind), nameStyle, UiSkin.TextOnDark);
            }
        }

        // ---------- 덩굴 게이지 ----------

        private void DrawGauge(bool thorn, float value, float t)
        {
            float x = thorn ? TamingSceneRules.GaugeX : -TamingSceneRules.GaugeX, half = TamingSceneRules.GaugeHalf;
            var r = Area(x - half, TamingSceneRules.GaugeTop, half * 2, TamingSceneRules.GaugeBottom - TamingSceneRules.GaugeTop);
            HudZones.Mark(r);
            const float bottom = TamingSceneRules.GaugeBottom - 74;
            if (Event.current.type == EventType.Repaint)
            {
                UiSkin.Round(r, 40 * u, new Color(0.06f, 0.08f, 0.16f, 0.62f));
                UiSkin.RoundLine(r, 40 * u, Mathf.Max(1, 3 * u), Fade(scene.Skin.Line, 0.6f));
                var tex = scene.Art.Vine(thorn);
                float grown = Mathf.Clamp(value, 0.03f, 1f), len = TamingArt.VineHeight, left = x - TamingArt.VineWidth / 2f;
                RhythmPaint.Tex(Area(left, bottom - len, TamingArt.VineWidth, len), tex, new Color(1, 1, 1, 0.2f)); // 앞으로 자랄 자리
                GUI.DrawTextureWithTexCoords(Area(left, bottom - len * grown, TamingArt.VineWidth, len * grown), tex, new Rect(0, 0, 1, grown));
                if (!thorn)
                    for (int i = 1; i < 10 && i / 10f <= grown; i++)
                    {
                        float k = i / 10f, side = (i & 1) == 0 ? -1 : 1, px = cx + (left + TamingArt.VineX(k, false)) * u, py = top + (bottom - k * len) * u;
                        scene.Stamp(TamingSceneHud.BitLeaf, px + side * 20 * u, py, 40, side * 34, 1);
                        if (i % 3 == 0) scene.Stamp((i & 1) == 0 ? TamingSceneHud.BitWhite : TamingSceneHud.BitPink, px - side * 15 * u, py - 8 * u, 38, i * 40, 1);
                    }
                float tipX = cx + (left + TamingArt.VineX(grown, thorn)) * u, tipY = top + (bottom - grown * len) * u;
                RhythmPaint.Glow(tipX, tipY, (60 + 40 * value) * u, thorn ? new Color32(232, 92, 84, 255) : new Color32(255, 180, 210, 255), 0.45f + 0.35f * value + 0.08f * Mathf.Sin(t * 2.2f));
                int bud = Mathf.Min(3, (int)(value * 4.2f));
                if (!thorn) scene.Stamp(PictureCache.Get(BudPaths[bud]), tipX, tipY - 8 * u, BudSizes[bud] * 0.8f, 0, 1);
            }
            int pct = Mathf.RoundToInt(Mathf.Clamp01(value) * 100);
            if (thorn) { if (pct != alertPct) { alertPct = pct; alertText = pct + "%"; } }
            else if (pct != calmPct) { calmPct = pct; calmText = pct + "%"; }
            var col = thorn ? UiSkin.WarnOnDark : UiSkin.GoodOnDark;
            UiSkin.Label(Area(x - half, bottom + 4, half * 2, 32), thorn ? Hud.Text("calm.alert", "경계") : Hud.Text("calm.calm", "편안함"), Hud.Style(12, TextAnchor.MiddleCenter, true), col);
            UiSkin.Label(Area(x - half, bottom + 34, half * 2, 32), thorn ? alertText : calmText, Hud.Style(12, TextAnchor.MiddleCenter), UiSkin.TextOnDark);
        }

        // ---------- 큰 글 ----------

        private void DrawTexts(ICalmView c, CalmSession ses)
        {
            double now = c.CalmNow;
            float t = c.Elapsed;
            // 오른쪽 라비 옆 = "지금 무엇을 하는 때인지" 한 자리: 부른 몸짓 이름, 대답 준비, 대답해요
            int cycle;
            double cb = ses.CycleBeat(now, out cycle), cueAge;
            bool counting = ses.IsCountingDown(now), inCall = !counting && cb < GestureRules.CallBeats;
            int cue = GestureCalmHud.LatestCue(ses, now, out cueAge);
            if (inCall && cue >= 0 && cueAge < 0.8)
            {
                float a = Mathf.Clamp01(1.6f - (float)cueAge * 2f), pop = 1 + 0.12f * Mathf.Clamp01(1 - (float)cueAge * 4);
                Say(300, GestureCalmHud.PartName(cue), 32, TamingSceneHud.KindColor(cue), a, pop);
                Say(366, GestureCalmHud.PhraseName(cue), 14, UiSkin.TextOnDark, a, 1);
            }
            else if (!counting && !inCall) // 처음 카운트 때는 라비가 먼저 부르니 띄우지 않는다
                Say(330, ses.AnswerCountLeft(now) > 0 ? Hud.Text("calm.g.get_ready", "대답 준비") : Hud.Text("calm.g.your_turn", "대답해요!"), 20, AnswerColor, 1, 1);

            float jk = (t - c.LastJudgeAt) / JudgeSeconds;
            if (jk >= 0 && jk < 1)
            {
                string text;
                Color col;
                GestureCalmHud.JudgeText(ses, c.LastJudgement, out text, out col);
                bool brief = c.LastJudgement == Judgement.Perfect || c.LastJudgement == Judgement.Good || c.LastJudgement == Judgement.Miss;
                RhythmText.Big(JudgeArea(c, jk), text, brief ? 27 : 16, Fade(col, jk > 0.65f ? (1 - jk) / 0.35f : 1), jk < 0.2f ? Mathf.Lerp(1.25f, 1, jk / 0.2f) : 1, true, s);
            }
            if (ses.Combo > 1)
            {
                if (ses.Combo != shownCombo) { shownCombo = ses.Combo; comboDigits = shownCombo.ToString(); }
                // 우두머리전: 그 자리는 옆으로 비켜선 우두머리의 꼬리다. 하늘로 올린다.
                float up = BossSceneRules.Enabled && TamingSceneHud.BossOf(c) != null ? BossSceneRules.ComboUp : 0;
                var ink = ses.IsHarmony ? RhythmSkin.Gold : UiSkin.TextOnDark;
                if (ses.IsHarmony) RhythmText.Big(Area(-490, 478 + up, 240, 40), Hud.Text("calm.harmony", "어울림 ×1.5"), 14, ink, 1, true, s);
                RhythmText.Big(Area(-490, 514 + up, 240, 84), comboDigits, 36, ink, 1 + 0.12f * Mathf.Clamp01(1 - jk * 4), true, s);
                RhythmText.Big(Area(-490, 598 + up, 240, 36), Hud.Text("calm.combo_label", "콤보"), 12, ink, 1, true, s);
            }
            // 한 마디를 다 맞힘·좋아하는 가락: 라비 머리 위 가운데
            float motif = (float)(now - ses.LastMotifAt), clean = (float)(now - ses.LastPhraseCleanAt);
            if (motif >= 0 && motif < 1.5f) Cheer(Hud.Text("calm.g.motif", "좋아하는 가락!"), motif / 1.5f, RhythmSkin.Gold);
            else if (clean >= 0 && clean < 1.3f) Cheer(Hud.Text("calm.g.clean", "마음이 통했어요!"), clean / 1.3f, new Color32(255, 190, 212, 255));
        }

        // 판정 글: 평소에는 라비 옆 아래, 우두머리전에는 그 자리에 동료·목동이 서 있어 머리 위 하늘에.
        private Rect JudgeArea(ICalmView c, float jk)
        {
            if (BossSceneRules.Enabled && TamingSceneHud.BossOf(c) != null) return Area(140, BossSceneRules.JudgeY - jk * 12, 500, 64);
            return Area(150, 606 - jk * 12, 500, 64);
        }

        private void Say(float y, string text, int size, Color col, float alpha, float scale)
        {
            RhythmText.Big(Area(230, y - 32, 320, 64), text, size, Fade(col, alpha), scale, true, s);
        }

        private void Cheer(string text, float k, Color col)
        {
            RhythmText.Big(Area(-420, 34 - k * 14, 840, 84), text, 36, Fade(col, k > 0.75f ? (1 - k) / 0.25f : 1), RhythmText.Pop(k / 0.15f), true, s);
        }

        // ---------- 시작 전 ----------

        private void DrawWaiting(ICalmView c)
        {
            var inner = Area(-RailInside, TamingSceneRules.PanelTop + 32, RailInside * 2, TamingSceneRules.KeyTop - TamingSceneRules.PanelTop - 40);
            // 판 위쪽 어디를 눌러도 시작한다(마우스로도 할 수 있게)
            if (Hud.ClickArea(inner, ClickAction.Interact)) UiSkin.Fill(inner, new Color(1, 1, 1, 0.05f));
            GestureCalmHud.DrawReactions(c, new Rect(inner.x, inner.y + 4 * s, inner.width * 0.52f, 80 * s), s);
            float mid = inner.x + inner.width * 0.76f, half = inner.width * 0.22f;
            UiSkin.Fill(new Rect(inner.x + inner.width * 0.52f, inner.y + 8 * s, s, inner.height - 16 * s), Fade(scene.Skin.Line, 0.4f));
            string key = PlayInput.KeyName("Interact");
            Hud.KeyCap(mid - Hud.KeyCapWidth(key, "") / 2, inner.y + 14 * s, key, "", ClickAction.Interact);
            RhythmText.Big(new Rect(mid - half, inner.y + 42 * s, half * 2, 34 * s), Hud.Text("calm.press_start", "눌러서 시작"), 20, RhythmSkin.Gold, 1, true, s);
            var news = c as ICalmHeadline;
            string headline = news != null ? news.CalmHeadline : null;
            // 라비가 모습을 드러낸 소식은 라비 머리 위 가운데에 띄운다(왼쪽 아래 알림 줄은 놓쳤다는 지적)
            if (!string.IsNullOrEmpty(headline)) GestureCalmHud.DrawHeadline(Area(-300, 80, 600, 88), headline, s);
        }

        private const float RailInside = TamingSceneRules.PanelHalf - RailWidth - 14;
    }
}
