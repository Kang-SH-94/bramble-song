// 역할: 하모니 밴드 공연 화면을 그린다. 가운데 노트 길(4·6·8키, 위에서 아래로), 왼쪽 무대 자리(음을 내면 반짝),
//       위쪽 곡·난이도·점수·콤보, 판정 글, 끝나면 결과창(랭크·점수·판정 수·보상·다시/무대로).
// 붙이는 곳: 직접 붙이지 않는다. VillageScreen이 BandConcert와 같은 오브젝트에 붙인다. BandConcert 상태만 읽는다.
// 매 프레임 그리는 글(점수·콤보)은 값이 바뀔 때만 다시 만든다(매 프레임 문자열 합치기 금지, 작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandConcertHud : MonoBehaviour
    {
        [SerializeField, Tooltip("노트가 내려오는 빠르기(논리 픽셀/초). 클수록 노트 간격이 넓어 읽기 쉽다")] private float scrollSpeed = 220f;
        [SerializeField, Tooltip("판정 글이 떠 있는 시간(초)")] private float judgeShowSeconds = 0.45f;
        [SerializeField, Tooltip("노트를 맞혔을 때 이펙트(빛기둥·퍼지는 테·불티)가 이어지는 시간(초)")] private float hitFxSeconds = 0.34f;
        [SerializeField, Tooltip("맞힘 빛기둥 높이(논리 픽셀)")] private float hitBeamHeight = 96f;
        [SerializeField, Tooltip("맞힘 불티가 날아가는 거리(논리 픽셀)")] private float sparkDistance = 30f;

        // 불티가 날아가는 방향(위쪽 부채꼴). 완벽은 8개 모두, 좋아요는 앞 5개만.
        private static readonly Vector2[] SparkDirs =
        {
            new Vector2(-0.5f, -1f), new Vector2(0.5f, -1f), new Vector2(0f, -1.15f), new Vector2(-1f, -0.6f), new Vector2(1f, -0.6f),
            new Vector2(-0.8f, -1.1f), new Vector2(0.8f, -1.1f), new Vector2(-1.2f, -0.25f),
        };

        private BandConcert concert;

        // 파트 색(눈이 편한 차분한 색, 작업 규칙 10번)
        private static readonly Color[] PartColors =
        {
            new Color(0.86f, 0.55f, 0.34f), // 리듬
            new Color(0.42f, 0.6f, 0.82f),  // 베이스
            new Color(0.52f, 0.74f, 0.5f),  // 화음
            new Color(0.95f, 0.8f, 0.42f),  // 주선율
            new Color(0.86f, 0.6f, 0.72f),  // 반짝이
        };
        private static readonly Color LaneBg = new Color(0.08f, 0.1f, 0.12f, 0.82f);
        private static readonly Color LaneLine = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color JudgeLine = new Color(0.98f, 0.86f, 0.55f, 0.9f);

        // 바뀔 때만 다시 만드는 글
        private int shownScore = -1, shownCombo = -1;
        private string scoreText, comboText, titleText;
        private BandSong titleSong;
        private BandDifficulty titleDiff;
        private int titleMods;
        private bool titlePractice;
        private int resultStamp = -1;
        private string resultRank, resultScore, resultCounts, resultCombo, resultBadge, retryLabel, closeLabel;
        private readonly string[] seatNames = new string[BandRules.MaxSeats];
        private readonly string[] seatPortraits = new string[BandRules.MaxSeats];
        private int seatStamp = -1;

        public void Setup(BandConcert c)
        {
            concert = c;
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // return보다 먼저 정한다(작업 규칙: OnGUI 순서)
            if (concert == null || !concert.Active || GameRoot.Instance == null) return;
            var view = GameRoot.Instance.View.ScreenRect;
            float s = Hud.UiScale;
            Hud.Fill(view, new Color(0, 0, 0, 0.35f)); // 마을을 살짝 어둡게 해서 노트에 눈이 가게
            DrawTop(view, s);
            DrawSeats(view, s);
            if (concert.State == BandConcert.Phase.Playing) DrawLanes(view, s);
            else DrawResults(view, s);
        }

        private bool blind;

        private void DrawTop(Rect view, float s)
        {
            blind = BandModifiers.Has(concert.Modifiers, BandModifier.Blind);
            var ses = concert.Session;
            if (titleSong != concert.Song || titleDiff != concert.Difficulty || titleMods != concert.Modifiers || titlePractice != concert.Practice || titleText == null)
            {
                titleMods = concert.Modifiers;
                titlePractice = concert.Practice;
                titleSong = concert.Song;
                titleDiff = concert.Difficulty;
                titleText = StagePanel.SongName(concert.Song.Id) + " · " + StagePanel.DifficultyName(concert.Difficulty) + StagePanel.ModifierTag(concert.Modifiers)
                    + (concert.Practice ? " · " + Hud.Text("band.practice.tag", "연습") : "");
            }
            if (ses.Score != shownScore) { shownScore = ses.Score; scoreText = shownScore.ToString("N0"); }
            if (ses.Combo != shownCombo) { shownCombo = ses.Combo; comboText = shownCombo >= 2 ? Hud.Format("band.hud.combo", "{0} 콤보", shownCombo) : null; }
            var bar = new Rect(view.x + 6 * s, view.y + 6 * s, view.width - 12 * s, 24 * s);
            Hud.Box(bar, 0.85f);
            VillageGui.Label(new Rect(bar.x + 8 * s, bar.y, bar.width / 2, bar.height), titleText, 12, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            // 블라인드: 연주 중에는 점수를 숨긴다(결과창에서만).
            if (!(blind && concert.State == BandConcert.Phase.Playing))
                VillageGui.Label(new Rect(bar.xMax - 168 * s, bar.y, 160 * s, bar.height), scoreText, 12, TextAnchor.MiddleRight, true);
        }

        private void DrawSeats(Rect view, float s)
        {
            int stamp = concert.Members.Count;
            for (int i = 0; i < concert.Members.Count; i++) stamp = stamp * 31 + concert.Members[i].Id;
            if (stamp != seatStamp)
            {
                seatStamp = stamp;
                for (int i = 0; i < BandRules.MaxSeats; i++)
                {
                    var m = i < concert.Members.Count ? concert.Members[i] : null;
                    seatNames[i] = m != null ? StagePanel.PartName(BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part) : null;
                    seatPortraits[i] = m != null ? "monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0" : null;
                }
            }
            double t = concert.State == BandConcert.Phase.Playing ? concert.SongTime : -100;
            float y = view.y + 40 * s;
            for (int i = 0; i < concert.Members.Count; i++)
            {
                var card = new Rect(view.x + 10 * s, y, 70 * s, 50 * s);
                bool lit = t - concert.SeatLastSound[i] < 0.18 && t >= concert.SeatLastSound[i];
                VillageGui.Card(card, lit);
                var well = new Rect(card.x + 4 * s, card.y + 4 * s, 30 * s, 30 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, seatPortraits[i], 1);
                VillageGui.Label(new Rect(card.x + 2 * s, card.y + 34 * s, card.width - 4 * s, 14 * s), seatNames[i], 10, TextAnchor.MiddleCenter, false, VillageGui.Gold);
                y += 54 * s;
            }
        }

        private void DrawLanes(Rect view, float s)
        {
            var ses = concert.Session;
            int keys = concert.KeyCount;
            float laneW = 34 * s;
            float w = laneW * keys;
            var lanes = new Rect(Mathf.Round(view.center.x - w / 2), view.y + 36 * s, w, view.height - 44 * s);
            Hud.Fill(lanes, LaneBg);
            for (int i = 1; i < keys; i++) Hud.Fill(new Rect(lanes.x + i * laneW, lanes.y, 1, lanes.height), LaneLine);
            float keyH = 30 * s;
            float judgeY = lanes.yMax - keyH - 4 * s;
            Hud.Fill(new Rect(lanes.x, judgeY - 1 * s, lanes.width, 2 * s), JudgeLine);

            // 노트: 판정 선까지 남은 시간 × 빠르기만큼 위에. 화면 위로 넘친 노트는 아직 안 그린다(칸 순서라 거기서 멈춘다).
            double now = concert.SongTime;
            float speed = scrollSpeed * s;
            var notes = ses.Notes;
            float noteH = 8 * s;
            // 노트 숨김: 판정선에서 길 높이의 일정 비율 안으로 들어온 노트 머리는 그리지 않는다.
            float hideBelow = BandModifiers.Has(concert.Modifiers, BandModifier.Hidden) ? judgeY - (judgeY - lanes.y) * BandModifiers.HiddenFraction : float.MaxValue;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                bool pending = ses.IsPending(i), holding = ses.IsHolding(i);
                if (!pending && !holding) continue;
                double headT = ses.TimeOf(n);
                float headY = judgeY - (float)((headT - now) * speed);
                if (headY < lanes.y - noteH) break;
                var color = PartColors[(int)n.Part];
                float x = lanes.x + n.Lane * laneW + 3 * s, nw = laneW - 6 * s;
                if (n.HoldSteps > 0)
                {
                    float tailY = judgeY - (float)((ses.EndTimeOf(n) - now) * speed);
                    float top = Mathf.Max(lanes.y, tailY), bottom = holding ? judgeY : headY;
                    bottom = Mathf.Min(bottom, hideBelow);
                    if (bottom > top) Hud.Fill(new Rect(x + nw * 0.25f, top, nw * 0.5f, bottom - top), color * new Color(1, 1, 1, holding ? 0.9f : 0.55f));
                }
                if (pending && headY <= lanes.yMax && headY < hideBelow)
                {
                    var r = new Rect(x, Mathf.Round(headY - noteH / 2), nw, noteH);
                    Hud.Fill(r, color);
                    Hud.Fill(new Rect(r.x, r.y, r.width, 2 * s), Color.Lerp(color, Color.white, 0.45f));
                }
            }

            // 키 칸: 손가락 순서(ColumnsFor). 누르면 빛난다. 마우스로 눌러도 된다.
            var ev = Event.current;
            for (int col = 0; col < keys; col++)
            {
                int key = concert.Columns[col];
                var cell = new Rect(lanes.x + col * laneW + 1, lanes.yMax - keyH, laneW - 2, keyH);
                bool down = concert.LaneDown[col];
                Hud.Fill(cell, down ? new Color(0.98f, 0.86f, 0.55f, 0.85f) : new Color(0.16f, 0.2f, 0.18f, 0.95f));
                VillageGui.Label(cell, CalmHud.RhythmKeyLabel(key), 11, TextAnchor.MiddleCenter, true, down ? new Color(0.15f, 0.1f, 0.05f) : Color.white);
                if (ev.type == EventType.MouseDown && ev.button == 0 && cell.Contains(ev.mousePosition))
                {
                    PlayInput.Click(ClickAction.Rhythm0 + key);
                    ev.Use();
                }
            }

            DrawHitFx(lanes, laneW, judgeY, now, s);

            // 판정 글과 콤보: 판정 선 위 가운데.
            if (!blind && ses.LastJudge != BandJudge.None && now - ses.LastJudgeTime < judgeShowSeconds)
            {
                // 판정 글은 떠오르며 옅어진다(제자리에 박혀 있으면 연달아 맞혀도 바뀐 줄 모른다).
                float jk = (float)((now - ses.LastJudgeTime) / judgeShowSeconds);
                var jc = JudgeColor(ses.LastJudge);
                jc.a = 1f - jk * jk;
                VillageGui.Label(new Rect(lanes.x - 40 * s, Mathf.Round(judgeY - (60 + 8 * jk) * s), lanes.width + 80 * s, 20 * s), JudgeText(ses.LastJudge), 14, TextAnchor.MiddleCenter, true, jc);
            }
            if (!blind && comboText != null)
                VillageGui.Label(new Rect(lanes.x - 40 * s, judgeY - 84 * s, lanes.width + 80 * s, 20 * s), comboText, 12, TextAnchor.MiddleCenter, true, VillageGui.Ink);
            if (now < concert.StartTime)
                VillageGui.Label(new Rect(lanes.x - 60 * s, lanes.y + 40 * s, lanes.width + 120 * s, 20 * s), Hud.Text("band.hud.ready", "준비…"), 14, TextAnchor.MiddleCenter, true, VillageGui.Gold);

            // 아래 안내: Esc 멈추기
            VillageGui.KeyHintRight(view.xMax - 12 * s, view.yMax - 22 * s, "Esc", Hud.Text("band.hud.stop", "멈추기"));
        }

        /// <summary>
        /// 노트를 맞힌 칸마다: 판정선에서 위로 옅어지는 빛기둥, 납작하게 퍼지는 테, 위로 튀었다 떨어지는 불티.
        /// 완벽(과 홀드 끝까지)은 금빛에 불티를 더 많이. 번쩍임은 넣지 않고 0.34초 동안 부드럽게 옅어진다(작업 규칙 10번: 눈이 편하게).
        /// 노트 길 위에 그린다(위치는 픽셀 격자에 맞춰 번지지 않게).
        /// </summary>
        private void DrawHitFx(Rect lanes, float laneW, float judgeY, double now, float s)
        {
            if (blind) return; // 블라인드: 맞힘 여부를 화면으로 알리지 않는다
            for (int lane = 0; lane < concert.KeyCount && lane < concert.LaneHitTime.Length; lane++)
            {
                double age = now - concert.LaneHitTime[lane];
                if (age < 0 || age > hitFxSeconds) continue;
                float k = (float)(age / hitFxSeconds);
                float fade = 1f - k;
                var j = concert.LaneHitJudge[lane];
                bool great = j == BandJudge.Perfect || j == BandJudge.HoldDone;
                var c = JudgeColor(j);
                float cx = lanes.x + lane * laneW + laneW / 2;

                // 1) 빛기둥: 세 겹으로 아래가 진하고 위로 옅게.
                for (int b = 0; b < 3; b++)
                {
                    float h = Mathf.Round(hitBeamHeight * s * (1f - b * 0.3f) * (0.6f + 0.4f * fade));
                    float w = laneW - (4 + b * 4) * s;
                    Hud.Fill(new Rect(Mathf.Round(cx - w / 2), judgeY - h, w, h), new Color(c.r, c.g, c.b, 0.1f * fade));
                }
                // 2) 퍼지는 테: 판정선을 중심으로 납작한 네모 테가 칸보다 크게 벌어진다.
                float size = Mathf.Lerp(laneW * 0.55f, laneW * (great ? 1.7f : 1.35f), Mathf.Sqrt(k));
                float hh = size * 0.42f;
                float t = Mathf.Max(1f, Mathf.Round(2 * s));
                var ring = new Rect(Mathf.Round(cx - size / 2), Mathf.Round(judgeY - hh / 2), Mathf.Round(size), Mathf.Round(hh));
                var rc = new Color(c.r, c.g, c.b, 0.85f * fade);
                Hud.Fill(new Rect(ring.x, ring.y, ring.width, t), rc);
                Hud.Fill(new Rect(ring.x, ring.yMax - t, ring.width, t), rc);
                Hud.Fill(new Rect(ring.x, ring.y, t, ring.height), rc);
                Hud.Fill(new Rect(ring.xMax - t, ring.y, t, ring.height), rc);
                // 판정선 위 칸 안쪽이 잠깐 환해진다(맞힌 자리를 눈으로 확인).
                Hud.Fill(new Rect(lanes.x + lane * laneW + 1, judgeY - 5 * s, laneW - 2, 10 * s), new Color(1f, 0.97f, 0.85f, 0.35f * fade));
                // 3) 불티: 위로 튀었다가 조금 떨어진다(k² 만큼 아래로).
                int sparks = great ? SparkDirs.Length : 5;
                float px = Mathf.Round((great ? 3 : 2) * s);
                var sc = new Color(Mathf.Lerp(c.r, 1f, 0.5f), Mathf.Lerp(c.g, 1f, 0.5f), Mathf.Lerp(c.b, 1f, 0.5f), fade);
                for (int i = 0; i < sparks; i++)
                {
                    var d = SparkDirs[i];
                    float dist = sparkDistance * s * Mathf.Sqrt(k);
                    float x = cx + d.x * dist;
                    float y = judgeY + d.y * dist + 18 * s * k * k;
                    Hud.Fill(new Rect(Mathf.Round(x - px / 2), Mathf.Round(y - px / 2), px, px), sc);
                }
            }
        }

        private static string JudgeText(BandJudge j)
        {
            switch (j)
            {
                case BandJudge.Perfect: return Hud.Text("band.judge.perfect", "완벽");
                case BandJudge.Good: return Hud.Text("band.judge.good", "좋아요");
                case BandJudge.HoldDone: return Hud.Text("band.judge.hold", "끝까지!");
                case BandJudge.HoldBroken: return Hud.Text("band.judge.broken", "끊김");
                default: return Hud.Text("band.judge.miss", "놓침");
            }
        }

        private static Color JudgeColor(BandJudge j)
        {
            switch (j)
            {
                case BandJudge.Perfect:
                case BandJudge.HoldDone: return VillageGui.Gold;
                case BandJudge.Good: return VillageGui.Good;
                default: return VillageGui.Short;
            }
        }

        private void DrawResults(Rect view, float s)
        {
            var ses = concert.Session;
            int stamp = ses.Score * 7 + (concert.Interrupted ? 1 : 0) + (concert.NewBest ? 2 : 0) + concert.ResultNotes.Count * 131;
            if (stamp != resultStamp)
            {
                resultStamp = stamp;
                var r = concert.Result;
                resultRank = concert.Interrupted ? "-" : BandPlaySession.RankText(r.Rank);
                resultScore = concert.Interrupted ? "" : r.Score.ToString("N0");
                resultCounts = Hud.Format("band.result.counts", "완벽 {0} · 좋아요 {1} · 놓침 {2} · 홀드 {3}",
                    ses.Perfect, ses.Good, ses.Miss + ses.HoldBroken, ses.HoldDone);
                resultCombo = Hud.Format("band.result.combo", "최대 콤보 {0}", ses.MaxCombo);
                resultBadge = concert.Interrupted ? null
                    : r.AllPerfect ? Hud.Text("band.result.all_perfect", "올 퍼펙트!")
                    : r.FullCombo ? Hud.Text("band.result.full_combo", "풀 콤보!")
                    : concert.NewBest ? Hud.Text("band.result.new_best", "최고 기록!") : null;
                if (resultBadge != null && concert.NewBest && (r.FullCombo || r.AllPerfect))
                    resultBadge += " " + Hud.Text("band.result.new_best", "최고 기록!");
                retryLabel = Hud.Text("band.result.retry", "다시 하기") + " [" + PlayInput.KeyName("Interact") + "]";
                closeLabel = Hud.Text("band.result.close", "무대로") + " [Esc]";
            }
            float w = Mathf.Min(view.width - 40 * s, 360 * s);
            float h = (150 + concert.ResultNotes.Count * 18) * s;
            var box = new Rect(Mathf.Round(view.center.x - w / 2), Mathf.Round(view.center.y - h / 2), w, h);
            VillageGui.Frame(box);
            float y = box.y + 12 * s;
            VillageGui.Label(new Rect(box.x, y, box.width, 40 * s), resultRank, 36, TextAnchor.MiddleCenter, true, VillageGui.Gold);
            y += 40 * s;
            VillageGui.Label(new Rect(box.x, y, box.width, 18 * s), resultScore, 14, TextAnchor.MiddleCenter, true);
            y += 20 * s;
            if (resultBadge != null) VillageGui.Label(new Rect(box.x, y, box.width, 16 * s), resultBadge, 12, TextAnchor.MiddleCenter, true, VillageGui.Good);
            y += 18 * s;
            VillageGui.Label(new Rect(box.x + 10 * s, y, box.width - 20 * s, 16 * s), resultCounts, VillageGui.BodySize, TextAnchor.MiddleCenter);
            y += 16 * s;
            VillageGui.Label(new Rect(box.x + 10 * s, y, box.width - 20 * s, 16 * s), resultCombo, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Dim);
            y += 18 * s;
            for (int i = 0; i < concert.ResultNotes.Count; i++)
            {
                VillageGui.Label(new Rect(box.x + 10 * s, y, box.width - 20 * s, 16 * s), concert.ResultNotes[i], VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Gold);
                y += 18 * s;
            }
            float bw = 110 * s;
            var retry = new Rect(box.center.x - bw - 4 * s, box.yMax - 30 * s, bw, 22 * s);
            var close = new Rect(box.center.x + 4 * s, box.yMax - 30 * s, bw, 22 * s);
            if (VillageGui.Button(retry, retryLabel)) concert.Retry();
            if (VillageGui.Button(close, closeLabel)) concert.Close();
        }
    }
}
