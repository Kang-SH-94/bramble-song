// 역할: 하모니 밴드 공연이 끝나면 뜨는 결과 창. 무대 위 악단(라비·목동), 등급 도장, 점수 올라가기, 기록 표(올 퍼펙트·풀 콤보·최고 기록),
//       판정 카드(완벽·좋아요·놓침·홀드·최대 콤보), 소식 줄(보상·새 궁합·새 곡), 다시 하기·무대로 버튼을 차례로 보여 준다.
// 붙이는 곳: 없음 (BandConcertHud가 하나 들고 Draw를 부르고, BandConcert가 Animating/Skip으로 키를 처리한다).
// 왜: 예전 창은 큰 등급 글자와 글 줄뿐이라 허전했다(사용자 소감: 글만 있는 창은 모두 고치기). 다녀왔어요·길들였어요 창과 같은 모양(ResultFx).
//     순서·시간은 BandResultRules(엔진 없음, 테스트)에 있고 여기는 그리기만 한다. 글은 결과가 바뀔 때만 만든다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandResultWindow
    {
        private const float WindowW = 600f, LeftW = 210f, TitleBandH = 64f, TopH = 92f, CardH = 38f, NoteH = 18f, BottomH = 44f;

        private struct Stat
        {
            public string Icon, Label, ShownText;
            public int Target, Shown;
            public Color Color;
        }

        private int stamp = -1;
        private float openedAt;
        private bool skipped;
        private string title, sub, rankText, badge, scoreLabel, retryLabel, closeLabel, offsetLabel, scoreText;
        private int shownScore = -1, offsetFor = int.MinValue, noteCount;
        private bool titleRoundOk;
        private readonly Stat[] stats = new Stat[BandResultRules.CardCount];
        // 악단 그림: 맨 앞이 주선율 라비. 색 다른 라비는 자기 색으로 칠한 그림
        private readonly List<string> seatPaths = new List<string>(), seatFallbacks = new List<string>();
        private readonly List<Sprite> seatLumi = new List<Sprite>();
        private readonly BandPart[] seatParts = new BandPart[BandRules.MaxSeats];
        private string stagePath;
        // 결과 창 계단 무대의 나무색. 짙은 라비도 흰 라비도 보이게 가운데 밝기로 둔다
        private const int StepPlanks = 7;
        private static readonly Color StepFace = new Color32(158, 112, 84, 255), StepSeam = new Color32(126, 86, 66, 255), StepTop = new Color32(204, 156, 112, 255), StepEdge = new Color32(236, 200, 150, 255);

        private float Now { get { return skipped || !BandResultRules.Animate ? 999f : Time.unscaledTime - openedAt; } }

        /// <summary>아직 나타나는 중인지(키를 누르면 먼저 연출을 건너뛴다).</summary>
        public bool Animating { get { return stamp != -1 && Now < BandResultRules.DoneAt(noteCount); } }

        public void Skip() { skipped = true; }

        /// <summary>창이 닫히면(다시 하기·무대로) 다음 결과가 새로 열리게 지운다.</summary>
        public void Reset()
        {
            if (stamp == -1) return; // 공연 중에는 매 프레임 불린다: 공연창이 읽은 그림을 내리지 않게
            stamp = -1;
            Release();
        }

        // 이번에 연 결과 창에서 "누른 때·흔들림" 도움말을 이미 알렸는지(OnGUI마다 알리지 않게).
        private bool timingCardAsked;

        private static readonly Color ComboColor = new Color32(184, 92, 24, 255);
        private static readonly Color HoldColor = new Color32(52, 104, 140, 255);
        private static readonly Color StampFill = new Color32(60, 48, 34, 255);

        private void Open(BandConcert concert, string songLine)
        {
            openedAt = Time.unscaledTime;
            skipped = false;
            timingCardAsked = false;
            var ses = concert.Session;
            var r = concert.Result;
            title = concert.Interrupted ? Hud.Text("band.result.title_stopped", "공연을 멈췄어요") : Hud.Text("band.result.title", "공연 끝!");
            titleRoundOk = ResultFx.CanRound(title);
            sub = songLine;
            rankText = concert.Interrupted ? "-" : BandPlaySession.RankText(r.Rank);
            badge = concert.Interrupted ? null
                : r.AllPerfect ? Hud.Text("band.result.all_perfect", "올 퍼펙트!")
                : r.FullCombo ? Hud.Text("band.result.full_combo", "풀 콤보!")
                : concert.NewBest ? Hud.Text("band.result.new_best", "최고 기록!") : null;
            if (badge != null && concert.NewBest && (r.FullCombo || r.AllPerfect))
                badge += " " + Hud.Text("band.result.new_best", "최고 기록!");
            scoreLabel = Hud.Text("band.result.score", "점수");
            retryLabel = Hud.Text("band.result.retry", "다시 하기") + " [" + PlayInput.KeyName("Interact") + "]";
            closeLabel = Hud.Text("band.result.close", "무대로") + " [Esc]";
            shownScore = -1;
            stats[0] = new Stat { Icon = TameResultRules.IconPerfect, Label = Hud.Text("band.judge.perfect", "완벽"), Target = ses.Perfect, Shown = -1, Color = UiSkin.Accent };
            stats[1] = new Stat { Icon = TameResultRules.IconGood, Label = Hud.Text("band.judge.good", "좋아요"), Target = ses.Good, Shown = -1, Color = UiSkin.Good };
            stats[2] = new Stat { Icon = TameResultRules.IconMiss, Label = Hud.Text("band.judge.miss", "놓침"), Target = ses.Miss + ses.HoldBroken, Shown = -1, Color = UiSkin.Dim };
            stats[3] = new Stat { Icon = BandResultRules.IconHold, Label = Hud.Text("band.result.hold", "홀드"), Target = ses.HoldDone, Shown = -1, Color = HoldColor };
            stats[4] = new Stat { Icon = TameResultRules.IconCombo, Label = Hud.Text("tame.result.combo", "최고 콤보"), Target = ses.MaxCombo, Shown = -1, Color = ComboColor };
            stagePath = BandSceneRules.FileOf(BandSceneRules.SceneOf(concert.Song.Id), true);
            seatPaths.Clear();
            seatFallbacks.Clear();
            seatLumi.Clear();
            int count = Mathf.Min(concert.Members.Count, BandRules.MaxSeats);
            for (int i = 0; i < count; i++) seatParts[i] = BandRules.VoiceOf(MonsterCatalog.Get(concert.Members[i].SpeciesId)).Part;
            int lead = BandSpotlight.FirstSeat(seatParts, count);
            for (int n = 0; n < count; n++)
            {
                // 주선율 라비를 맨 앞(첫째)으로, 나머지는 자리 순서대로
                var m = concert.Members[n == 0 ? lead : n <= lead ? n - 1 : n];
                seatPaths.Add("RabiPoses/" + m.SpeciesId + "/happy");
                seatFallbacks.Add("RabiPoses/" + m.SpeciesId + "/sing");
                seatLumi.Add(m.IsVariant ? PortraitPngLoader.LoadLumi(seatPaths[n], m.SpeciesId) : null);
            }
        }

        public void Draw(BandConcert concert, Rect view, float s, string songLine)
        {
            var ses = concert.Session;
            int st = ses.Score * 7 + (concert.Interrupted ? 1 : 0) + (concert.NewBest ? 2 : 0) + concert.Members.Count * 131 + (int)concert.Song.Id * 17;
            if (stamp != st) { stamp = st; Open(concert, songLine); } // 새 판의 결과(다시 하기 뒤 포함)면 새로 연다
            noteCount = concert.ResultNotes.Count; // "소리 맞춤 적용"을 누르면 줄이 늘어난다
            float t = Now;

            // 높이: 위(등급·점수) + 판정 카드 2줄 + 소식 줄(길면 줄바꿈) + 소리 맞춤 버튼
            float rightW = WindowW - 36f - LeftW - 14f - 24f;
            var ns = Hud.Style(11);
            float notesH = 0f;
            for (int i = 0; i < noteCount; i++) notesH += NoteHeight(concert.ResultNotes[i], ns, (rightW - 20f) * s, s) + 2 * s;
            bool offer = concert.SuggestedOffsetMs.HasValue;
            float bodyH = Mathf.Max(220f, TopH + 2 * (CardH + 6f) + 8f + notesH / s + (offer ? 28f : 0f) + 8f);
            float h = TitleBandH + bodyH + BottomH;
            var win = new Rect(Mathf.Round(view.center.x - WindowW / 2 * s), 0, Mathf.Min(WindowW * s, view.width - 20 * s), Mathf.Min(h * s, view.height - 40 * s));
            win.y = Mathf.Round(Mathf.Max(view.y + 40 * s, view.center.y - win.height / 2 + 10 * s));
            HudZones.Mark(win);

            double open = VisitResultRules.Progress(t, 0, BandResultRules.OpenSeconds);
            if (open < 1)
            {
                float k = 0.85f + 0.15f * (float)VisitResultRules.Pop(open);
                UiSkin.Frame(new Rect(win.center.x - win.width * k / 2, win.center.y - win.height * k / 2, win.width * k, win.height * k), s);
                return;
            }
            UiSkin.Frame(win, s);
            ResultFx.TitleRibbon(win, title, titleRoundOk, s, t, (float)BandResultRules.OpenSeconds);
            UiSkin.Label(new Rect(win.x, win.y + 36 * s, win.width, 16 * s), sub, Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.Dim);

            float bodyY = win.y + TitleBandH * s;
            var left = new Rect(win.x + 18 * s, bodyY, LeftW * s, bodyH * s);
            DrawBand(left, s, t);
            var right = new Rect(left.xMax + 14 * s, bodyY, win.xMax - 18 * s - left.xMax - 14 * s, bodyH * s);
            DrawRight(concert, right, s, t, ns);

            bool animating = Animating;
            if (!animating)
            {
                float bw = 130 * s, by = win.yMax - 34 * s;
                if (VillageGui.Button(new Rect(win.center.x - bw - 4 * s, by, bw, 22 * s), retryLabel)) { Reset(); concert.Retry(); }
                else if (VillageGui.Button(new Rect(win.center.x + 4 * s, by, bw, 22 * s), closeLabel)) { Reset(); concert.Close(); }
            }
            else
            {
                // 연출 중 화면 아무 곳이나 누르면 다 나온 결과 창을 바로 보여 준다(다른 결과 창과 같은 방식).
                var e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    Skip();
                    e.Use();
                }
            }
        }

        /// <summary>창이 쥔 큰 그림(악단·무대)을 내린다. 이미 닫혔으면 아무 일도 없다.</summary>
        private void Release()
        {
            PictureCache.ReleaseAll();
            OutfitTintSprites.DropPortrait();
            for (int i = 0; i < seatLumi.Count; i++)
            {
                // 색을 바꿔 새로 만든 그림이라 우리가 지운다
                if (seatLumi[i] == null) continue;
                Object.Destroy(seatLumi[i].texture);
                Object.Destroy(seatLumi[i]);
            }
            seatLumi.Clear();
            seatPaths.Clear();
        }

        private void DrawBand(Rect sec, float s, float t)
        {
            // 공연한 무대 위 계단에 악단이 하나씩 올라온다: 뒷단 가운데 목동, 맨 앞은 주선율 라비. 공연창과 같은 수채 그림이라 굵기가 고르다.
            UiSkin.Section(sec, s, null, null);
            var inner = new Rect(sec.x + 3 * s, sec.y + 3 * s, sec.width - 6 * s, sec.height - 6 * s);
            var stage = PictureCache.Get(stagePath);
            if (stage != null) PictureCache.DrawCover(inner, stage, Color.white);
            int labis = seatPaths.Count, rows = BandResultStage.Rows(labis);
            float aspect = inner.width / inner.height;
            for (int row = 0; row < rows; row++)
            {
                float floor = inner.y + BandResultStage.FloorOf(row, labis) * inner.height, inset = (rows - 1 - row) * 9 * s;
                // 허공에 뜬 선반처럼 보이지 않게, 디딤판 아래를 다음 단(맨 앞은 칸 바닥)까지 나무 벽으로 채운다
                float below = row == rows - 1 ? inner.yMax : inner.y + BandResultStage.FloorOf(row + 1, labis) * inner.height;
                var step = new Rect(inner.x + inset, floor - 3 * s, inner.width - 2 * inset, below - floor + 3 * s);
                UiSkin.Fill(step, StepFace);
                for (int n = 1; n < StepPlanks; n++) UiSkin.Fill(new Rect(step.x + step.width * n / StepPlanks, step.y, s, step.height), StepSeam);
                UiSkin.Fill(new Rect(step.x, step.y + 6 * s, step.width, 4 * s), StepSeam); // 디딤판 그늘
                UiSkin.Fill(new Rect(step.x, step.y, step.width, 6 * s), StepTop);
                UiSkin.Fill(new Rect(step.x, step.y, step.width, s), StepEdge);
                for (int i = 0; i <= labis; i++)
                {
                    int at;
                    float x, w, h;
                    BandResultStage.Place(i, labis, aspect, out at, out x, out w, out h);
                    if (at != row) continue;
                    double p = VisitResultRules.Progress(t, BandResultRules.SeatAtOf(i), BandResultRules.PopSeconds);
                    if (p <= 0) continue;
                    // 커지며 나타나되 제 크기를 넘지 않는다(옆 라비와 겹치지 않게). 다 나오면 서로 엇갈려 살짝 숨 쉬듯 들썩인다.
                    float k = Mathf.Min(1, (float)VisitResultRules.Pop(p)), bob = p >= 1 ? (1 - Mathf.Cos(t * 3.2f + i * 1.3f)) * 0.75f * s : 0;
                    var box = new Rect(inner.x + (x - w * k / 2) * inner.width, floor - h * k * inner.height - bob, w * k * inner.width, h * k * inner.height);
                    RhythmPaint.Glow(box.center.x, floor, box.width * 0.42f, Color.black, 0.45f, 0.18f);
                    DrawFigure(i, box, x > 0.55f);
                }
            }
            if (badge != null && t >= BandResultRules.RankAt + BandResultRules.StampSeconds)
            {
                var bs = Hud.Style(11, TextAnchor.MiddleCenter);
                float bw = Mathf.Min(sec.width - 16 * s, Hud.TextWidth(badge, bs) + 14 * s);
                var br = new Rect(Mathf.Round(sec.center.x - bw / 2), sec.yMax - 21 * s, bw, 18 * s); // 맨 앞단 아래 빈자리
                UiSkin.Fill(br, UiSkin.AccentFill);
                UiSkin.Label(br, badge, bs, UiSkin.KeyText); // 밝은 칸에는 어두운 글씨
                ResultFx.Sparkle(br.x - 6 * s, br.y + 4 * s, s, t, 0.3f);
                ResultFx.Sparkle(br.xMax + 6 * s, br.yMax - 4 * s, s, t, 1.4f);
            }
            ResultFx.Sparkle(sec.x + 30 * s, sec.y + 24 * s, s, t, 0.4f);
            ResultFx.Sparkle(sec.xMax - 30 * s, sec.y + 44 * s, s, t, 1.7f);
        }

        /// <summary>목동(0)이나 라비(1부터) 한 명. 그림은 오른쪽을 보므로 오른쪽에 선 라비는 뒤집어 가운데를 보게 한다.</summary>
        private void DrawFigure(int figure, Rect box, bool flip)
        {
            Texture tex;
            var uv = flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
            if (figure == 0)
            {
                var save = GameRoot.Instance.Save;
                tex = OutfitTintSprites.Portrait(ShepherdArt.Base == ShepherdLookRules.FemaleBase, WardrobeRules.Worn(save, (OutfitPart)0), WardrobeRules.Worn(save, (OutfitPart)1), WardrobeRules.Worn(save, (OutfitPart)2));
                if (tex == null) { ResultFx.SpriteBottom(box, SpriteRegistry.Frame(ShepherdArt.Base, "idle", 0)); return; }
                uv = new Rect(0, 0, 1f / OutfitTintSprites.PortraitFrames, 1);
            }
            else
            {
                var lumi = seatLumi[figure - 1];
                tex = lumi != null ? lumi.texture : PictureCache.Get(seatPaths[figure - 1], seatFallbacks[figure - 1]);
            }
            if (tex != null && Event.current.type == EventType.Repaint) GUI.DrawTextureWithTexCoords(box, tex, uv);
        }

        private void DrawRight(BandConcert concert, Rect sec, float s, float t, GUIStyle ns)
        {
            UiSkin.Section(sec, s, null, null);
            // 등급 도장 + 점수
            double k = BandResultRules.StampScale(t);
            var mc = new Vector2(sec.x + 52 * s, sec.y + 46 * s);
            if (k > 0)
            {
                var col = RankColor(rankText);
                float r = 34 * s * (float)k;
                ResultFx.Disk(new Rect(mc.x - r, mc.y - r, 2 * r, 2 * r), UiSkin.Outline);
                ResultFx.Disk(new Rect(mc.x - r + 2 * s, mc.y - r + 2 * s, 2 * r - 4 * s, 2 * r - 4 * s), StampFill);
                ResultFx.Disk(new Rect(mc.x - r + 5 * s, mc.y - r + 5 * s, 2 * r - 10 * s, 2 * r - 10 * s), col);
                ResultFx.Disk(new Rect(mc.x - r + 7 * s, mc.y - r + 7 * s, 2 * r - 14 * s, 2 * r - 14 * s), StampFill);
                int size = rankText.Length >= 3 ? 22 : rankText.Length == 2 ? 30 : 40; // SSS도 도장 안에 들어가게
                UiSkin.OutlinedLabel(new Rect(mc.x - r, mc.y - r - 2 * s, 2 * r, 2 * r), rankText, ResultFx.RoundStyle(size, TextAnchor.MiddleCenter, true), col, s * 0.5f);
                double since = t - BandResultRules.RankAt;
                if (since < 0.6)
                    for (int a = 0; a < 8; a++)
                    {
                        float ang = a * Mathf.PI / 4, d = (38 + (float)since * 20) * s;
                        ResultFx.Sparkle(mc.x + Mathf.Cos(ang) * d, mc.y + Mathf.Sin(ang) * d, s, t, 0f, (float)(1 - since / 0.6));
                    }
            }
            if (!concert.Interrupted && t >= BandResultRules.ScoreAt)
            {
                int v = BandResultRules.ScoreValue(concert.Result.Score, t);
                if (v != shownScore) { shownScore = v; scoreText = v.ToString("N0"); } // 숫자가 바뀔 때만 글을 만든다
                float sx = sec.x + 100 * s;
                UiSkin.Label(new Rect(sx, sec.y + 16 * s, sec.xMax - sx - 12 * s, 16 * s), scoreLabel, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Dim);
                UiSkin.OutlinedLabel(new Rect(sx, sec.y + 32 * s, sec.xMax - sx - 12 * s, 36 * s), scoreText, ResultFx.RoundStyle(32, TextAnchor.MiddleLeft, true), UiSkin.Text, s * 0.5f);
            }

            // 판정 카드: 3칸 + 2칸
            float cy = sec.y + TopH * s;
            float cw = (sec.width - 24 * s - 2 * 6 * s) / 3;
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft);
            var numStyle = ResultFx.RoundStyle(16, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < stats.Length; i++)
            {
                double at = BandResultRules.CardAt(i);
                double p = VisitResultRules.Progress(t, at, BandResultRules.PopSeconds);
                if (p <= 0) continue;
                float slide = (1f - (float)p) * 12 * s;
                var c = new Rect(sec.x + 12 * s + (i % 3) * (cw + 6 * s) + slide, cy + (i / 3) * (CardH + 6f) * s, cw, CardH * s);
                UiSkin.ThinFrame(c, s, UiSkin.NoteFill);
                var stt = stats[i];
                ResultFx.SpriteBottom(new Rect(c.x + 6 * s, c.y + 11 * s, 16 * s, 16 * s), SpriteRegistry.Get(stt.Icon));
                UiSkin.Label(new Rect(c.x + 28 * s, c.y + 3 * s, c.width - 30 * s, 16 * s), stt.Label, labelStyle, UiSkin.Dim);
                int shown = VisitResultRules.CountValue(stt.Target, t, at - VisitResultRules.PopSeconds + BandResultRules.PopSeconds);
                if (shown != stt.Shown) { stt.Shown = shown; stt.ShownText = shown.ToString(); stats[i] = stt; }
                UiSkin.OutlinedLabel(new Rect(c.x + 28 * s, c.y + 17 * s, c.width - 30 * s, 20 * s), stt.ShownText, numStyle, stt.Color, s * 0.5f);
            }

            // 소식 줄(보상·새 궁합·새 곡·누른 때)
            float ny = cy + 2 * (CardH + 6f) * s + 4 * s;
            for (int i = 0; i < noteCount; i++)
            {
                if (t < BandResultRules.NoteAt(i)) break;
                string text = concert.ResultNotes[i];
                float nh = NoteHeight(text, ns, sec.width - 24 * s - 20 * s, s);
                var nr = new Rect(sec.x + 12 * s, ny, sec.width - 24 * s, nh);
                UiSkin.Fill(nr, UiSkin.NoteFill);
                UiSkin.Icon(new Rect(nr.x + 5 * s, nr.y + 5 * s, 8 * s, 8 * s), UiIcon.Heart, UiSkin.Accent);
                Hud.Label(new Rect(nr.x + 18 * s, nr.y + 1 * s, nr.width - 20 * s, nh), text, ns);
                ny += nh + 2 * s;
            }
            // "누른 때·흔들림" 줄이 다 보인 뒤 처음 한 번 그 뜻을 알려 주는 도움말 카드(사용자 12-17 "흔들림은 뭐야").
            if (!timingCardAsked && concert.HasTimingNote && !Animating)
            {
                timingCardAsked = true;
                BrambleSong.Guide.Tutorial.Report(TutorialSignal.BandTimingShown);
            }
            if (concert.SuggestedOffsetMs.HasValue && !Animating)
            {
                if (offsetFor != concert.SuggestedOffsetMs.Value)
                {
                    offsetFor = concert.SuggestedOffsetMs.Value;
                    offsetLabel = Hud.Format("band.result.apply_offset", "소리 맞춤 {0}ms 적용", offsetFor > 0 ? "+" + offsetFor : offsetFor.ToString());
                }
                if (VillageGui.Button(new Rect(sec.center.x - 90 * s, ny + 3 * s, 180 * s, 22 * s), offsetLabel)) concert.ApplySuggestedOffset();
            }
        }

        private static float NoteHeight(string text, GUIStyle style, float width, float s)
        {
            return Mathf.Max(NoteH * s, Hud.TextHeight(text, style, width) + 2 * s);
        }

        private static Color RankColor(string rank)
        {
            if (rank.Length > 0 && rank[0] == 'S') return new Color(1f, 0.85f, 0.35f);
            if (rank == "A") return new Color(0.6f, 0.9f, 0.6f);
            if (rank == "B") return new Color(0.6f, 0.78f, 0.95f);
            return new Color(0.8f, 0.76f, 0.7f);
        }
    }
}
