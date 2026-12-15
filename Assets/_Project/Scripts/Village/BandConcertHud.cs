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

            // 판정 글과 콤보: 판정 선 위 가운데.
            if (!blind && ses.LastJudge != BandJudge.None && now - ses.LastJudgeTime < judgeShowSeconds)
                VillageGui.Label(new Rect(lanes.x - 40 * s, judgeY - 60 * s, lanes.width + 80 * s, 20 * s), JudgeText(ses.LastJudge), 14, TextAnchor.MiddleCenter, true, JudgeColor(ses.LastJudge));
            if (!blind && comboText != null)
                VillageGui.Label(new Rect(lanes.x - 40 * s, judgeY - 84 * s, lanes.width + 80 * s, 20 * s), comboText, 12, TextAnchor.MiddleCenter, true, VillageGui.Ink);
            if (now < concert.StartTime)
                VillageGui.Label(new Rect(lanes.x - 60 * s, lanes.y + 40 * s, lanes.width + 120 * s, 20 * s), Hud.Text("band.hud.ready", "준비…"), 14, TextAnchor.MiddleCenter, true, VillageGui.Gold);

            // 아래 안내: Esc 멈추기
            VillageGui.KeyHintRight(view.xMax - 12 * s, view.yMax - 22 * s, "Esc", Hud.Text("band.hud.stop", "멈추기"));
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
