// 역할: 하모니 밴드 공연이 끝나면 뜨는 결과 창. 함께 공연한 목동과 라비들(아침 창과 같은 LabiGroup), 등급 도장, 점수 올라가기, 기록 표(올 퍼펙트·풀 콤보·최고 기록),
//       판정 카드(완벽·좋아요·놓침·홀드·최대 콤보), 소식 줄(새 곡·새 궁합·보상), 누른 때 칸, 다시 하기·무대로 버튼을 차례로 보여 준다.
// 붙이는 곳: 없음 (BandConcertHud가 하나 들고 Draw를 부르고, BandConcert가 Animating/Skip으로 키를 처리한다).
// 왜: 예전 창은 큰 등급 글자와 글 줄뿐이라 허전했다(사용자 소감: 글만 있는 창은 모두 고치기). 다녀왔어요·길들였어요 창과 같은 모양(ResultFx).
//     순서·시간은 BandResultRules(엔진 없음, 테스트)에 있고 여기는 그리기만 한다. 글은 결과가 바뀔 때만 만든다(작업 규칙 1번).
using BrambleSong.Art;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandResultWindow
    {
        private const float WindowW = 720f, LeftW = LabiGroupRules.BoxW, TitleBandH = 64f, TopH = 92f, CardH = 38f, NoteH = 18f, BottomH = 44f;
        /// <summary>창 위에 비워 두는 자리(위쪽 곡 이름 칸).</summary>
        private const float TopMargin = 40f;
        /// <summary>오른쪽 칸 안에서 소식 줄이 시작하는 높이, 소식 글 한 줄의 너비.</summary>
        private const float NotesTop = TopH + CardH + 10f, NoteTextW = WindowW - 36f - LeftW - 14f - 24f - 20f;
        // 새로 열린 곡 카드: 한 줄에 네 장, 두 줄까지. 더 많으면 마지막 칸에 나머지 수를 적는다.
        private const int SongCols = 4, MaxSongTiles = 8;
        private const float SongTitleH = 20f, TallPicH = 52f, LowPicH = 42f, SongGap = 6f;
        private const float TimingGap = 14f, OfferH = 26f;

        private struct Stat
        {
            public string Icon, Label, ShownText;
            public int Target, Shown;
            public Color Color;
        }

        private int stamp = -1;
        private float openedAt;
        private bool skipped;
        private string title, sub, rankText, badge, scoreLabel, retryLabel, closeLabel, offsetLabel, scoreText, bandTitle, timingTitle;
        private int shownScore = -1, offsetFor = int.MinValue, noteCount;
        private bool titleRoundOk;
        private readonly Stat[] stats = new Stat[BandResultRules.CardCount];
        // 악단 그림: 첫째가 주선율 라비. 색 다른 라비는 자기 색으로 칠한 그림
        private readonly LabiGroup band = new LabiGroup { WithShepherd = true };
        private readonly BandPart[] seatParts = new BandPart[BandRules.MaxSeats];
        private readonly System.Collections.Generic.List<string> songNames = new System.Collections.Generic.List<string>();
        private float songPicH, songTileH;
        private string songTitle, songMore, coinText, energyText;
        private readonly ScrollArea notes = new ScrollArea();
        private const float BadgeH = 20f;

        private float Now { get { return skipped || !BandResultRules.Animate ? 999f : Time.unscaledTime - openedAt; } }

        /// <summary>아직 나타나는 중인지(키를 누르면 먼저 연출을 건너뛴다).</summary>
        public bool Animating { get { return stamp != -1 && Now < BandResultRules.DoneAt(noteCount); } }

        public void Skip() { skipped = true; }

        /// <summary>창이 닫히면(다시 하기·무대로) 다음 결과가 새로 열리게 지운다.</summary>
        public void Reset()
        {
            if (stamp == -1) return; // 공연 중에는 매 프레임 불린다: 공연창이 읽은 그림을 내리지 않게
            stamp = -1;
            band.Release();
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
            notes.Reset();
            songNames.Clear();
            for (int i = 0; i < concert.NewSongs.Count; i++) songNames.Add(StagePanel.SongName(concert.NewSongs[i]));
            songTitle = Hud.Format("band.result.songs_title", "새로 열린 곡 {0}", songNames.Count);
            songMore = "+" + (songNames.Count - MaxSongTiles + 1);
            coinText = null;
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
            timingTitle = Hud.Text("band.result.timing_title", "박자");
            bandTitle = Hud.Text("band.result.band", "우리 악단");
            band.Clear();
            int count = Mathf.Min(concert.Members.Count, BandRules.MaxSeats);
            for (int i = 0; i < count; i++) seatParts[i] = BandRules.VoiceOf(MonsterCatalog.Get(concert.Members[i].SpeciesId)).Part;
            int lead = BandSpotlight.FirstSeat(seatParts, count);
            for (int n = 0; n < count; n++)
            {
                // 주선율 라비를 첫째로, 나머지는 자리 순서대로
                var m = concert.Members[n == 0 ? lead : n <= lead ? n - 1 : n];
                band.Add(m.SpeciesId, m.IsVariant);
            }
        }

        public void Draw(BandConcert concert, Rect view, float s, string songLine)
        {
            var ses = concert.Session;
            int st = ses.Score * 7 + (concert.Interrupted ? 1 : 0) + (concert.NewBest ? 2 : 0) + concert.Members.Count * 131 + (int)concert.Song.Id * 17;
            if (stamp != st) { stamp = st; Open(concert, songLine); } // 새 판의 결과(다시 하기 뒤 포함)면 새로 연다
            noteCount = concert.ResultNotes.Count;
            float t = Now;

            // 높이: 오른쪽 = 위(등급·점수) + 판정 카드 2줄 + 소식 줄, 왼쪽 = 악단 + 누른 때 칸. 화면보다 길면 소식 줄만 칸 안에서 굴린다(버튼 자리는 늘 그대로).
            var ns = Hud.Style(11);
            float notesH = 0f;
            for (int i = 0; i < noteCount; i++) notesH += NoteHeight(concert.ResultNotes[i], ns, NoteTextW * s, s) + 2 * s;
            // 긴 곡 이름이 하나라도 두 줄이면 카드를 모두 같은 높이로 키운다(이름이 잘리지 않게)
            float nameH = 16f, tileW = ((NoteTextW + 20f - (SongCols - 1) * SongGap) / SongCols - 6f) * s;
            for (int i = 0; i < Mathf.Min(songNames.Count, MaxSongTiles); i++) nameH = Mathf.Max(nameH, Hud.TextHeight(songNames[i], Hud.Style(11, TextAnchor.MiddleCenter), tileW) / s);
            songPicH = songNames.Count > SongCols ? LowPicH : TallPicH; // 두 줄이면 그림을 낮춰 아래 소식 줄 자리를 남긴다
            songTileH = songPicH + nameH + 4f;
            float timingH = TimingHeight(concert, ns, s) / s;
            float need = Mathf.Max(LabiGroupRules.BoxH + (badge != null ? BadgeH : 0f) + timingH, NotesTop + SongsHeight(concert) + notesH / s + 8f);
            float bodyH = ResultLayoutRules.BodyHeight(need, view.height / s, TopMargin, TitleBandH, BottomH);
            float h = TitleBandH + bodyH + BottomH;
            var win = new Rect(Mathf.Round(view.center.x - WindowW / 2 * s), 0, WindowW * s, h * s);
            win.y = Mathf.Round(Mathf.Clamp(view.center.y - win.height / 2 + 10 * s, view.y + TopMargin * s, Mathf.Max(view.y + TopMargin * s, view.yMax - ResultLayoutRules.BottomMargin * s - win.height)));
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
            var left = new Rect(win.x + 18 * s, bodyY, LeftW * s, (bodyH - timingH) * s);
            DrawBand(left, s, t);
            if (timingH > 0 && !Animating) DrawTiming(concert, new Rect(left.x, left.yMax + TimingGap * s, left.width, (timingH - TimingGap) * s), s, ns);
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

        private void DrawBand(Rect sec, float s, float t)
        {
            // 아침 창 "우리 라비들"과 같은 모습. 배지가 뜨면 그 자리만큼 라비들이 위로 비킨다.
            UiSkin.Section(sec, s, bandTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            band.Draw(new Rect(sec.x, sec.y, sec.width, sec.height - (badge != null ? BadgeH * s : 0f)), s, t, BandResultRules.SeatAt, BandResultRules.SeatGap);
            if (badge != null && t >= BandResultRules.RankAt + BandResultRules.StampSeconds)
            {
                var bs = Hud.Style(11, TextAnchor.MiddleCenter);
                float bw = Mathf.Min(sec.width - 16 * s, Hud.TextWidth(badge, bs) + 14 * s);
                var br = new Rect(Mathf.Round(sec.center.x - bw / 2), sec.yMax - 21 * s, bw, 18 * s); // 라비들 발 아래 빈자리
                UiSkin.Fill(br, UiSkin.AccentFill);
                UiSkin.Label(br, badge, bs, UiSkin.KeyText); // 밝은 칸에는 어두운 글씨
                ResultFx.Sparkle(br.x - 6 * s, br.y + 4 * s, s, t, 0.3f);
                ResultFx.Sparkle(br.xMax + 6 * s, br.yMax - 4 * s, s, t, 1.4f);
            }
            ResultFx.Sparkle(sec.x + 30 * s, sec.y + 24 * s, s, t, 0.4f);
            ResultFx.Sparkle(sec.xMax - 30 * s, sec.y + 44 * s, s, t, 1.7f);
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

            if (concert.RewardGiven && t >= BandResultRules.ScoreAt + BandResultRules.ScoreSeconds) DrawRewards(concert, sec, s);

            // 판정 카드 다섯 장을 한 줄로
            float cy = sec.y + TopH * s;
            float cw = (sec.width - 24 * s - (stats.Length - 1) * 5 * s) / stats.Length;
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft);
            var numStyle = ResultFx.RoundStyle(16, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < stats.Length; i++)
            {
                double at = BandResultRules.CardAt(i);
                double p = VisitResultRules.Progress(t, at, BandResultRules.PopSeconds);
                if (p <= 0) continue;
                float slide = (1f - (float)p) * 12 * s;
                var c = new Rect(sec.x + 12 * s + i * (cw + 5 * s) + slide, cy, cw, CardH * s);
                UiSkin.ThinFrame(c, s, UiSkin.NoteFill);
                var stt = stats[i];
                ResultFx.SpriteBottom(new Rect(c.x + 6 * s, c.y + 19 * s, 15 * s, 15 * s), SpriteRegistry.Get(stt.Icon));
                UiSkin.Label(new Rect(c.x + 6 * s, c.y + 3 * s, c.width - 8 * s, 16 * s), stt.Label, labelStyle, UiSkin.Dim);
                int shown = VisitResultRules.CountValue(stt.Target, t, at - VisitResultRules.PopSeconds + BandResultRules.PopSeconds);
                if (shown != stt.Shown) { stt.Shown = shown; stt.ShownText = shown.ToString(); stats[i] = stt; }
                UiSkin.OutlinedLabel(new Rect(c.x + 25 * s, c.y + 17 * s, c.width - 27 * s, 20 * s), stt.ShownText, numStyle, stt.Color, s * 0.5f);
            }

            // 새로 열린 곡이 가장 먼저, 그림으로. 소식 줄(새 궁합·레벨 등)은 그 아래
            if (concert.NewSongs.Count > 0 && t >= BandResultRules.NoteAt(0)) DrawSongs(concert, new Rect(sec.x + 12 * s, sec.y + NotesTop * s, sec.width - 24 * s, 0), s);
            float ny0 = sec.y + (NotesTop + SongsHeight(concert)) * s, total = 0f;
            var list = new Rect(sec.x + 12 * s, ny0, sec.width - 24 * s, sec.yMax - 8 * s - ny0);
            for (int i = 0; i < noteCount; i++) total += NoteHeight(concert.ResultNotes[i], ns, NoteTextW * s, s) + 2 * s;
            var at0 = notes.Begin(list, total - 2 * s, s);
            float ny = at0.y;
            for (int i = 0; i < noteCount; i++)
            {
                if (t < BandResultRules.NoteAt(i)) break;
                string text = concert.ResultNotes[i];
                float nh = NoteHeight(text, ns, NoteTextW * s, s);
                var nr = new Rect(at0.x, ny, list.width, nh);
                UiSkin.Fill(nr, UiSkin.NoteFill);
                UiSkin.Icon(new Rect(nr.x + 5 * s, nr.y + 5 * s, 8 * s, 8 * s), UiIcon.Heart, UiSkin.Accent);
                UiSkin.Label(new Rect(nr.x + 18 * s, nr.y + 1 * s, NoteTextW * s, nh), text, ns, UiSkin.Text);
                ny += nh + 2 * s;
            }
            notes.End(s);
        }

        /// <summary>악단 아래 "누른 때" 칸: 누른 때·흔들림과 소리 지연 보정. 보상과 뜻이 달라 소식 줄에 섞지 않는다.</summary>
        private void DrawTiming(BandConcert concert, Rect sec, float s, GUIStyle ns)
        {
            UiSkin.Section(sec, s, timingTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            float y = sec.y + 12 * s, w = sec.width - 20 * s;
            for (int i = 0; i < concert.TimingNotes.Count; i++)
            {
                float h = Hud.TextHeight(concert.TimingNotes[i], ns, w);
                Hud.Label(new Rect(sec.x + 10 * s, y, w, h), concert.TimingNotes[i], ns);
                y += h + 2 * s;
            }
            // "누른 때·흔들림" 줄이 다 보인 뒤 처음 한 번 그 뜻을 알려 주는 도움말 카드(사용자 12-17 "흔들림은 뭐야").
            if (!timingCardAsked && concert.HasTimingNote)
            {
                timingCardAsked = true;
                BrambleSong.Guide.Tutorial.Report(TutorialSignal.BandTimingShown);
            }
            if (concert.SuggestedOffsetMs.HasValue)
            {
                if (offsetFor != concert.SuggestedOffsetMs.Value)
                {
                    offsetFor = concert.SuggestedOffsetMs.Value;
                    offsetLabel = Hud.Format("band.result.apply_offset", "소리 지연 보정 {0}ms 적용", offsetFor > 0 ? "+" + offsetFor : offsetFor.ToString());
                }
                if (VillageGui.Button(new Rect(sec.center.x - 90 * s, y + 2 * s, 180 * s, 22 * s), offsetLabel)) concert.ApplySuggestedOffset();
            }
        }

        private static float TimingHeight(BandConcert concert, GUIStyle ns, float s)
        {
            if (concert.TimingNotes.Count == 0) return 0f;
            float h = (TimingGap + 12f + 6f) * s;
            for (int i = 0; i < concert.TimingNotes.Count; i++) h += Hud.TextHeight(concert.TimingNotes[i], ns, (LeftW - 20f) * s) + 2 * s;
            return concert.SuggestedOffsetMs.HasValue ? h + OfferH * s : h;
        }

        private float SongsHeight(BandConcert concert)
        {
            int n = Mathf.Min(concert.NewSongs.Count, MaxSongTiles);
            return n == 0 ? 0f : SongTitleH + (n + SongCols - 1) / SongCols * (songTileH + SongGap) + 2f;
        }

        /// <summary>"새로 열린 곡" 금빛 띠와 곡 그림 카드.</summary>
        private void DrawSongs(BandConcert concert, Rect r, float s)
        {
            int n = concert.NewSongs.Count, tiles = Mathf.Min(n, MaxSongTiles);
            var bar = new Rect(r.x, r.y, r.width, 17 * s);
            UiSkin.Fill(bar, UiSkin.AccentFill);
            UiSkin.Label(new Rect(bar.x + 8 * s, bar.y, bar.width - 16 * s, bar.height), songTitle, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.KeyText);
            float w = (r.width - (SongCols - 1) * SongGap * s) / SongCols;
            var st = Hud.Style(11, TextAnchor.MiddleCenter);
            for (int i = 0; i < tiles; i++)
            {
                var c = new Rect(r.x + i % SongCols * (w + SongGap * s), r.y + (SongTitleH + i / SongCols * (songTileH + SongGap)) * s, w, songTileH * s);
                UiSkin.Fill(c, UiSkin.AccentFill);
                UiSkin.Fill(new Rect(c.x + 2 * s, c.y + 2 * s, c.width - 4 * s, c.height - 4 * s), UiSkin.NoteFill);
                if (n > MaxSongTiles && i == tiles - 1) { UiSkin.Label(c, songMore, st, UiSkin.Text); continue; }
                PictureCache.DrawCover(new Rect(c.x + 2 * s, c.y + 2 * s, c.width - 4 * s, songPicH * s), PictureCache.Get(BrambleSong.UI.SongPickerScreen.PictureOf(concert.NewSongs[i])), Color.white);
                UiSkin.Label(new Rect(c.x + 3 * s, c.y + (songPicH + 2f) * s, c.width - 6 * s, (songTileH - songPicH - 4f) * s), songNames[i], st, UiSkin.Text);
            }
        }

        /// <summary>점수 오른쪽의 보상 두 칸(멜, 노래 기운).</summary>
        private void DrawRewards(BandConcert concert, Rect sec, float s)
        {
            if (coinText == null)
            {
                coinText = Hud.Format("map.visit.coins", "+{0}멜", concert.RewardCoins);
                energyText = Hud.Format("band.result.energy_short", "노래 기운 +{0}", concert.RewardEnergy);
            }
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            float w = 128 * s, x = sec.xMax - 12 * s - w, y = sec.y + 18 * s;
            for (int i = 0; i < (concert.RewardEnergy > 0 ? 2 : 1); i++)
            {
                var c = new Rect(x, y + i * 30 * s, w, 26 * s);
                UiSkin.ThinFrame(c, s, UiSkin.NoteFill);
                ResultFx.SpriteBottom(new Rect(c.x + 8 * s, c.y + 5 * s, 16 * s, 16 * s), SpriteRegistry.Get(i == 0 ? "icon.coin" : TameResultRules.IconGood));
                UiSkin.Label(new Rect(c.x + 30 * s, c.y, c.width - 34 * s, c.height), i == 0 ? coinText : energyText, st, UiSkin.Text);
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
