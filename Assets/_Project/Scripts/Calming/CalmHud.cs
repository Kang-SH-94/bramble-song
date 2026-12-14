// 역할: 악기 알아보기 창, 달래기(리듬) 창, 길들이기 결과창을 그린다(OnGUI).
//       달래기 창: 아래 가운데에 괴물 상태(초상, 기분, 연주법, 편안함·경계 막대), 오른쪽에 세로 4줄 노트 길.
//       노트는 위에서 떨어져 아래 판정선에 닿을 때 누른다(세로로 떨어지는 리듬게임 방식). 판정(완벽/좋아요/놓침)과 빠름·느림, 콤보, 어울림을 보여 준다.
// 붙이는 곳: 없음 (HabitatScreen.OnGUI가 부른다).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class CalmHud
    {
        /// <summary>아래 창 높이(배율 1 기준). 알림 글이 이 위에 뜬다.</summary>
        public const float PanelHeight = 84;
        /// <summary>악기 알아보기 창 높이(배율 1 기준).</summary>
        public const float ProbeHeight = 112;
        private const float PanelWidth = 600;
        /// <summary>세로 노트 길 한 줄의 너비(배율 1 기준).</summary>
        private const float LaneWidth = 38;
        /// <summary>노트 길 위쪽 여백: 오른쪽 위 HUD(경계 칸)와 겹치지 않게.</summary>
        private const float HighwayTop = 96;
        /// <summary>노트 길 맨 아래 키 이름 칸 높이.</summary>
        private const float KeyRowHeight = 24;

        private static readonly Color[] LaneColors =
        {
            new Color(0.55f, 0.8f, 0.95f),
            new Color(0.6f, 0.9f, 0.55f),
            new Color(0.98f, 0.82f, 0.4f),
            new Color(0.95f, 0.55f, 0.6f),
        };

        private static readonly string[] NoteNames = { "도", "레", "미", "솔" };
        private static readonly string[] NoteKeys = { "calm.note.do", "calm.note.re", "calm.note.mi", "calm.note.sol" };

        // ---- 글 캐시 ----
        // 왜: 달래기 창은 OnGUI로 프레임마다 2번 이상 그린다. 글을 그때마다 합치면 메모리를 새로 써서 쓰레기 수거(GC)가
        // 리듬 도중에 끊김을 만든다(작업 규칙 1번). 재료 글(번역표에서 받은 같은 문자열)이 바뀔 때만 다시 합친다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string line1, line1A, line1B;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string line2, line2A, line2B;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int line2Bpm = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string comboText;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int comboValue = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool comboHarmony;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string portraitSpecId;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Sprite portraitSprite;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string goodEarly, goodLate, goodBase, earlyBase, lateBase;
        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            line1 = line1A = line1B = null;
            line2 = line2A = line2B = null;
            line2Bpm = -1;
            comboText = null;
            comboValue = -1;
            comboHarmony = false;
            portraitSpecId = null;
            portraitSprite = null; // 지난 Play의 그림(다시 만들어졌을 수 있다)을 쥐지 않게
            goodEarly = goodLate = goodBase = earlyBase = lateBase = null;
            resultCached = null;
            resTitle = resRank = resName = resDesc = resStats = resIncome = resRhythm = resReward = resRanchFull = resContinue = null;
            measureContent.text = null;
        }

        public static void Draw(HabitatController c, Rect area, float s)
        {
            switch (c.Phase)
            {
                case HabitatPhase.Probe: DrawProbe(c, area, s); break;
                case HabitatPhase.Calm: if (c.Session != null) DrawCalm(c, area, s); break;
                case HabitatPhase.Result: if (c.Result != null) DrawResult(c, area, s); break;
            }
        }

        private static Rect Panel(Rect area, float s, float height)
        {
            return new Rect(area.center.x - PanelWidth / 2 * s, area.yMax - (height + 8) * s, PanelWidth * s, height * s);
        }

        // ---------- 악기 알아보기 ----------

        private static void DrawProbe(HabitatController c, Rect area, float s)
        {
            var r = Panel(area, s, ProbeHeight);
            Hud.Box(r, 0.85f);
            GUI.Label(new Rect(r.x + 10 * s, r.y + 6 * s, r.width - 20 * s, 18 * s), Hud.Text("calm.probe.title", "악기 알아보기: 어떤 소리를 좋아할까요?"), Hud.Style(12, TextAnchor.UpperLeft, true));
            float x = r.x + 10 * s;
            float y = r.y + 30 * s;
            for (int i = 0; i < 3; i++)
            {
                var inst = (Instrument)i;
                bool owned = GameRoot.Instance.Save.OwnedInstruments.Contains(inst);
                bool tried = c.Probe != null && c.Probe.WasTried(inst);
                var box = new Rect(x, y, 186 * s, 44 * s);
                Hud.Fill(box, owned ? (tried ? new Color(0.2f, 0.16f, 0.14f) : new Color(0.16f, 0.24f, 0.19f)) : new Color(0.12f, 0.12f, 0.12f));
                string key = GameInput_PlayLabel(i);
                string label = HintText.InstrumentName(inst);
                string state = !owned ? Hud.Text("calm.probe.not_owned", "아직 없어요") : tried ? Hud.Text("calm.probe.no_reaction", "반응 없음") : Hud.Text("calm.probe.try", "들려주기");
                Hud.KeyCap(box.x + 6 * s, box.y + 4 * s, key, label);
                var st = Hud.Style(11);
                GUI.Label(new Rect(box.x + 8 * s, box.y + 24 * s, box.width - 12 * s, 16 * s), state, st);
                x += 194 * s;
            }
            GUI.Label(new Rect(r.x + 10 * s, r.yMax - 20 * s, r.width - 20 * s, 16 * s),
                Hud.Text("calm.probe.help", "틀린 악기는 경계를 올려요. 멀어지거나 Esc를 누르면 그만둬요."), Hud.Style(11));
        }

        private static string GameInput_RhythmLabel(int i)
        {
            // 리듬 키 i번(옵션에서 바꾼 키 이름). 입력이 아직 준비되지 않았으면 기본 D F J K.
            var keys = BrambleSong.Controls.GameInput.Rhythm;
            if (keys != null && i < keys.Length && keys[i] != null)
            {
                var label = BrambleSong.Controls.GameInput.KeyLabel(keys[i]);
                if (!string.IsNullOrEmpty(label)) return label;
            }
            return DefaultRhythmLabels[i];
        }

        private static readonly string[] DefaultRhythmLabels = { "D", "F", "J", "K" };

        private static string GameInput_PlayLabel(int i)
        {
            // 연주 키 i번(옵션에서 바꾼 키 이름). 입력이 아직 준비되지 않았으면 숫자.
            var play = BrambleSong.Controls.GameInput.Play;
            if (play != null && i < play.Length && play[i] != null)
            {
                var label = BrambleSong.Controls.GameInput.KeyLabel(play[i]);
                if (!string.IsNullOrEmpty(label)) return label;
            }
            return (i + 1).ToString();
        }

        // ---------- 달래기 ----------

        private static void DrawCalm(HabitatController c, Rect area, float s)
        {
            var ses = c.Session;
            var spec = c.CalmSpec;
            double now = c.CalmNow;
            var r = Panel(area, s, PanelHeight);
            Hud.Box(r, 0.88f);

            // 상태 줄: 초상, 이름, 기분과 연주법, 막대.
            var portrait = new Rect(r.x + 8 * s, r.y + 8 * s, 44 * s, 44 * s);
            Hud.Fill(portrait, new Color(0.12f, 0.18f, 0.14f));
            if (portraitSpecId != spec.Id || portraitSprite == null)
            {
                portraitSpecId = spec.Id;
                portraitSprite = SpriteRegistry.Frame("monster." + spec.Id, "idle", 0);
            }
            DrawSprite(portrait, portraitSprite);
            float tx = portrait.xMax + 8 * s;
            var mood = ses.CurrentMood;
            string a1 = HintText.MonsterName(spec.Id), b1 = HintText.MoodName(mood);
            if (!ReferenceEquals(a1, line1A) || !ReferenceEquals(b1, line1B))
            {
                line1A = a1; line1B = b1;
                line1 = a1 + "  ·  " + b1;
            }
            GUI.Label(new Rect(tx, r.y + 6 * s, 220 * s, 18 * s), line1, Hud.Style(12, TextAnchor.UpperLeft, true));
            string a2 = HintText.InstrumentName(c.CalmInstrument), b2 = HintText.MoodHow(mood);
            int bpm = Mathf.RoundToInt((float)ses.CurrentChart.Bpm);
            if (!ReferenceEquals(a2, line2A) || !ReferenceEquals(b2, line2B) || bpm != line2Bpm)
            {
                line2A = a2; line2B = b2; line2Bpm = bpm;
                line2 = a2 + " · " + b2 + " · " + bpm + " BPM";
            }
            GUI.Label(new Rect(tx, r.y + 24 * s, 260 * s, 32 * s), line2, Hud.Style(11)); // 두 줄(16×2)이 다 들어가게. 예전 30은 둘째 줄 아래가 잘렸다

            float bx = r.x + r.width - 210 * s;
            GUI.Label(new Rect(bx, r.y + 6 * s, 60 * s, 16 * s), Hud.Text("calm.calm", "편안함"), Hud.Style(11));
            Hud.Bar(new Rect(bx + 62 * s, r.y + 10 * s, 140 * s, 8 * s), (float)(ses.Calm / 100), ses.IsHarmony ? new Color(1f, 0.85f, 0.4f) : new Color(0.55f, 0.85f, 0.6f));
            GUI.Label(new Rect(bx, r.y + 22 * s, 60 * s, 16 * s), Hud.Text("calm.alert", "경계"), Hud.Style(11));
            float alert = (float)(ses.Alert.Value / AlertGauge.Max);
            Hud.Bar(new Rect(bx + 62 * s, r.y + 26 * s, 140 * s, 8 * s), alert, Color.Lerp(new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.3f, 0.25f), alert));
            if (comboText == null || ses.Combo != comboValue || ses.IsHarmony != comboHarmony)
            {
                // 콤보가 바뀔 때(노트 하나마다 한 번)만 글을 만든다.
                comboValue = ses.Combo;
                comboHarmony = ses.IsHarmony;
                comboText = ses.Combo > 1 ? Hud.Format("calm.combo", "콤보 {0}", ses.Combo) : "";
                if (ses.IsHarmony) comboText += "  " + Hud.Text("calm.harmony", "어울림 ×1.5");
            }
            GUI.Label(new Rect(bx, r.y + 38 * s, 202 * s, 16 * s), comboText, Hud.Style(11, TextAnchor.UpperRight, true));

            // 노트 길: 화면 오른쪽 세로 4줄. 왼쪽부터 도·레·미·솔(리듬 키 D·F·J·K와 같은 순서), 아래 판정선.
            float hw = LaneWidth * 4 * s;
            var lanes = new Rect(area.xMax - hw - 12 * s, area.y + HighwayTop * s, hw, area.height - (HighwayTop + 8) * s);
            float hitY = lanes.yMax - KeyRowHeight * s - 6 * s;
            // 떨어지는 빠르기: 노트가 길 맨 위에서 판정선까지 정확히 다가오는 시간(ApproachSeconds)에 닿게 한다.
            // 그래야 준비 숫자가 끝난 순간 첫 노트가 맨 위에서 나타난다(숫자 세는 동안 노트가 안 보이게).
            float speed = (float)((hitY - lanes.y) / System.Math.Max(0.5, ses.ApproachSeconds));
            bool showNotes = now >= ses.NotesShowFrom;
            Hud.Box(new Rect(lanes.x - 4 * s, lanes.y - 4 * s, lanes.width + 8 * s, lanes.height + 8 * s), 0.88f);
            Hud.Fill(lanes, ses.IsHarmony ? new Color(0.24f, 0.2f, 0.1f) : new Color(0.08f, 0.11f, 0.09f));
            for (int i = 0; i < 4; i++)
            {
                float lx = lanes.x + i * LaneWidth * s;
                bool pressed = c.LastLane == i && c.Elapsed - c.LastLaneAt < 0.12f;
                if (i > 0) Hud.Fill(new Rect(lx, lanes.y, 1, lanes.height), new Color(1, 1, 1, 0.08f));
                // 누른 줄은 판정선 아래가 잠깐 밝아진다.
                if (pressed)
                {
                    var glow = LaneColors[i];
                    glow.a = 0.25f;
                    Hud.Fill(new Rect(lx, lanes.y, LaneWidth * s, hitY - lanes.y), glow);
                }
                var keyCell = new Rect(lx + 1, hitY + 6 * s, LaneWidth * s - 2, KeyRowHeight * s);
                Hud.Fill(keyCell, pressed ? LaneColors[i] * 0.8f : new Color(0.14f, 0.2f, 0.16f));
                GUI.Label(new Rect(keyCell.x, keyCell.y, keyCell.width, keyCell.height * 0.55f), GameInput_RhythmLabel(i), Hud.Style(11, TextAnchor.MiddleCenter, true));
                GUI.Label(new Rect(keyCell.x, keyCell.y + keyCell.height * 0.45f, keyCell.width, keyCell.height * 0.55f), Hud.Text(NoteKeys[i], NoteNames[i]), Hud.Style(11, TextAnchor.MiddleCenter));
            }

            // 박자 줄: 박마다 옅은 가로줄, 마디(4박)마다 진한 줄. 음악과 같은 시계라 귀와 눈이 맞는다.
            double spb = ses.CurrentChart.SecondsPerBeat;
            double firstBeat = ses.StartTime + System.Math.Ceiling((now - 0.3 - ses.StartTime) / spb) * spb;
            for (double t = firstBeat; ; t += spb)
            {
                float y = hitY - (float)(t - now) * speed;
                if (y < lanes.y) break;
                if (y > hitY) continue;
                int beatIndex = (int)System.Math.Round((t - ses.StartTime) / spb);
                bool bar = ((beatIndex % 4) + 4) % 4 == 0;
                Hud.Fill(new Rect(lanes.x, y, lanes.width, Mathf.Max(1, s)), new Color(1, 1, 1, bar ? 0.22f : 0.08f));
            }

            // 판정선.
            Hud.Fill(new Rect(lanes.x - 2 * s, hitY - 1 * s, lanes.width + 4 * s, 3 * s), ses.IsHarmony ? new Color(1f, 0.85f, 0.4f) : new Color(0.95f, 0.92f, 0.84f, 0.9f));

            // 노트: 위에서 떨어진다.
            var notes = ses.Notes;
            for (int ni = 0; showNotes && ni < notes.Count; ni++) // foreach는 IReadOnlyList에서 열거자를 새로 만든다(메모리 할당)
            {
                var n = notes[ni];
                float y = hitY - (float)(n.Time - now) * speed;
                if (y < lanes.y + 4 * s || y > hitY + 10 * s) continue;
                float lx = lanes.x + n.Note * LaneWidth * s;
                var nr = new Rect(lx + 4 * s, y - 5 * s, (LaneWidth - 8) * s, 10 * s);
                if (n.Judged)
                {
                    if (n.Result == Judgement.Perfect || n.Result == Judgement.Good)
                    {
                        float age = (float)(now - n.Time);
                        var glow = LaneColors[n.Note];
                        glow.a = Mathf.Clamp01(0.6f - age * 2);
                        Hud.Fill(new Rect(lx + 1 * s, hitY - 8 * s, (LaneWidth - 2) * s, 16 * s), glow);
                    }
                    continue;
                }
                bool warm = n.Index < CalmSession.WarmupNotes;
                var col = LaneColors[n.Note];
                if (warm) col.a = 0.55f;
                Hud.Fill(nr, col * 0.6f + new Color(0, 0, 0, 0.4f));
                Hud.Fill(new Rect(nr.x + 1 * s, nr.y + 1 * s, nr.width - 2 * s, nr.height - 2 * s), col);
            }

            // 판정 글.
            float jAge = c.Elapsed - c.LastJudgeAt;
            if (jAge < 0.6f)
            {
                string jt;
                Color jc;
                JudgementText(c.LastJudgement, c.LastOffset, ses.PerfectLimit, out jt, out jc);
                jc.a = Mathf.Clamp01(1.2f - jAge * 2);
                var st = Hud.Style(14, TextAnchor.MiddleCenter, true);
                var old = st.normal.textColor;
                st.normal.textColor = jc;
                GUI.Label(new Rect(lanes.center.x - 80 * s, hitY - 60 * s - jAge * 10 * s, 160 * s, 22 * s), jt, st);
                st.normal.textColor = old;
            }

            // 준비 박.
            int left = ses.CountInLeft(now);
            if (left > 0)
            {
                var st = Hud.Style(24, TextAnchor.MiddleCenter, true);
                GUI.Label(new Rect(lanes.x, lanes.y + lanes.height * 0.25f, lanes.width, 40 * s), left < Digits.Length ? Digits[left] : left.ToString(), st);
                // 안내 글은 길이 좁아 아래 상태 창 위에 띄운다.
                GUI.Label(new Rect(r.x, r.y - 22 * s, r.width, 18 * s),
                    Hud.Text("calm.countin", "박자를 들어요. 노트가 선에 닿을 때 눌러요."), Hud.Style(11, TextAnchor.MiddleCenter));
            }

            GUI.Label(new Rect(r.x + 10 * s, r.yMax - 20 * s, r.width - 20 * s, 16 * s),
                Hud.Text("calm.help", "처음 두 음은 연습이에요. 콤보 8부터 어울림! Esc 그만두기"), Hud.Style(11));
        }

        private static void JudgementText(Judgement j, double offset, double perfectLimit, out string text, out Color color)
        {
            switch (j)
            {
                case Judgement.Perfect:
                    text = Hud.Text("calm.j.perfect", "완벽!");
                    color = new Color(1f, 0.86f, 0.4f);
                    return;
                case Judgement.Good:
                    string g = Hud.Text("calm.j.good", "좋아요"), e = Hud.Text("calm.j.early", "(빠름)"), l = Hud.Text("calm.j.late", "(느림)");
                    if (!ReferenceEquals(g, goodBase) || !ReferenceEquals(e, earlyBase) || !ReferenceEquals(l, lateBase))
                    {
                        goodBase = g; earlyBase = e; lateBase = l;
                        goodEarly = g + " " + e;
                        goodLate = g + " " + l;
                    }
                    text = offset < 0 ? goodEarly : goodLate;
                    color = new Color(0.6f, 0.9f, 0.6f);
                    return;
                case Judgement.WrongNote:
                    text = Hud.Text("calm.j.wrong", "엉뚱한 음");
                    color = new Color(0.98f, 0.6f, 0.3f);
                    return;
                case Judgement.Stray:
                    text = Hud.Text("calm.j.stray", "헛누름");
                    color = new Color(0.75f, 0.75f, 0.75f);
                    return;
                default:
                    text = Hud.Text("calm.j.miss", "놓침");
                    color = new Color(0.95f, 0.4f, 0.35f);
                    return;
            }
        }

        // ---------- 결과창 ----------

        // 결과창 글자: 결과(또는 언어)가 바뀔 때만 만든다. OnGUI는 한 프레임에 여러 번 불려서
        // 매번 문자열을 합치면 가비지가 계속 생긴다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static TamingResult resultCached;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Language resultLanguage;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string resTitle, resRank, resName, resDesc, resStats, resIncome, resRhythm, resReward, resRanchFull, resContinue;
        // 글 높이를 재는 데 쓰는 그릇(매 프레임 new 하지 않으려고 하나만 둔다).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly GUIContent measureContent = new GUIContent();

        private static void BuildResultTexts(TamingResult res)
        {
            var m = res.Monster;
            resTitle = res.Fierce ? Hud.Text("result.title_fierce", "사나운 괴물을 길들였어요!") : Hud.Text("result.title", "길들였어요!");
            if (m.IsVariant) resTitle += "  " + Hud.Text("result.variant", "★ 반짝이");
            resRank = res.Rank.ToString();
            resName = HintText.MonsterName(res.Spec.Id) + "  Lv." + m.Level;
            resDesc = HintText.MonsterDescription(res.Spec.Id);
            resStats = Hud.Format("result.stats", "체력 {0} · 힘 {1} · 빠르기 {2}", m.Hp, m.Attack, m.Speed);
            int income = RanchRules.DailyIncome(m, res.Spec, false);
            resIncome = Hud.Format("result.income", "목장에 두면 하루 {0}냥 (좋아하는 구역이면 더)", income);
            resRhythm = Hud.Format("result.rhythm", "완벽 {0} · 좋아요 {1} · 놓침 {2} · 최고 콤보 {3}", res.Perfect, res.Good, res.Miss, res.BestCombo);
            resReward = Hud.Format("result.reward", "보상 +{0}냥", res.Reward);
            if (res.RankBonus > 0) resReward += " " + Hud.Format("result.rank_bonus", "(연주 {0} +{1})", resRank, res.RankBonus);
            if (res.Fierce) resReward += " · " + Hud.Format("result.fang", "{0} +{1}", HintText.MaterialName(CraftMaterial.Fang), BuildingRules.FangsFromFierce);
            resRanchFull = res.RanchFull ? Hud.Text("result.ranch_full", "목장이 가득 차서 숲으로 돌려보냈어요. 도감에는 적혔어요.") : null;
            resContinue = Hud.Text("result.continue", "계속");
        }

        /// <summary>글이 주어진 너비에서 몇 줄로 꺾이는지 재서 높이를 돌려준다(최소 한 줄).</summary>
        private static float TextHeight(string text, GUIStyle style, float width, float minHeight)
        {
            measureContent.text = text;
            return Mathf.Max(minHeight, style.CalcHeight(measureContent, width));
        }

        private static void DrawResult(HabitatController c, Rect area, float s)
        {
            var res = c.Result;
            var m = res.Monster;
            var lang = BrambleSong.Localization.Loc.Current;
            if (!ReferenceEquals(res, resultCached) || lang != resultLanguage)
            {
                resultCached = res;
                resultLanguage = lang;
                BuildResultTexts(res);
            }

            // 글 높이를 먼저 재고 창 크기를 정한다. 예전에는 설명 칸을 2줄 높이로 고정해서
            // 3줄이 되면 아래 능력치 줄 뒤로 잘렸다(언어마다 줄 수가 다르다).
            const float panelW = 380, rankW = 44;
            float width = panelW * s;
            var body = Hud.Style(11);
            var bold = Hud.Style(11, TextAnchor.UpperLeft, true);
            float line = TextHeight("A", body, width, 14 * s);
            float tx = 14 * s + 76 * s + 12 * s;             // 초상 오른쪽
            float tw = width - tx - (rankW + 12) * s;          // 등급 글자 자리를 비워 둔다(겹침 방지)
            float fw = width - 28 * s;                        // 아래 줄 너비

            float nameH = TextHeight(resName, Hud.Style(12, TextAnchor.UpperLeft, true), tw, 18 * s);
            float descH = TextHeight(resDesc, body, tw, line);
            float statsH = TextHeight(resStats, body, tw, line);
            float rightBottom = 38 * s + nameH + descH + 2 * s + statsH;
            float y = Mathf.Max(40 * s + 76 * s, rightBottom) + 8 * s;   // 초상·오른쪽 글 중 더 긴 쪽 아래부터
            float incomeH = TextHeight(resIncome, body, fw, line);
            float rhythmH = TextHeight(resRhythm, body, fw, line);
            float rewardH = TextHeight(resReward, bold, fw, line);
            float fullH = resRanchFull != null ? TextHeight(resRanchFull, body, fw, line) : 0f;
            float contentBottom = y + incomeH + rhythmH + rewardH + fullH;
            float height = Mathf.Max(240 * s, contentBottom + 40 * s);  // 아래에 [키] 계속 자리
            height = Mathf.Min(height, area.height);

            float top = Mathf.Max(area.y, area.center.y - height * 0.5f);
            var r = new Rect(area.center.x - width * 0.5f, top, width, height);
            Hud.Box(r, 0.92f);
            GUI.Label(new Rect(r.x, r.y + 8 * s, r.width, 22 * s), resTitle, Hud.Style(14, TextAnchor.MiddleCenter, true));
            // 연주 등급: 오른쪽 위에 크게. 오른쪽 글 칸(tw)은 이 자리를 비워 둔다.
            var rs = Hud.Style(24, TextAnchor.MiddleCenter, true);
            var oldC = rs.normal.textColor;
            rs.normal.textColor = RankColor(res.Rank);
            GUI.Label(new Rect(r.xMax - (rankW + 8) * s, r.y + 34 * s, rankW * s, 34 * s), resRank, rs);
            rs.normal.textColor = oldC;

            var portrait = new Rect(r.x + 14 * s, r.y + 40 * s, 76 * s, 76 * s);
            Hud.Fill(portrait, new Color(0.12f, 0.18f, 0.14f));
            DrawSprite(portrait, SpriteRegistry.Frame(HabitatController.MonsterKey(m), "idle", 0));

            float ry = r.y + 38 * s;
            GUI.Label(new Rect(r.x + tx, ry, tw, nameH), resName, Hud.Style(12, TextAnchor.UpperLeft, true));
            ry += nameH;
            GUI.Label(new Rect(r.x + tx, ry, tw, descH), resDesc, body);
            ry += descH + 2 * s;
            GUI.Label(new Rect(r.x + tx, ry, tw, statsH), resStats, body);

            float ly = r.y + y;
            float lx = r.x + 14 * s;
            GUI.Label(new Rect(lx, ly, fw, incomeH), resIncome, body); ly += incomeH;
            GUI.Label(new Rect(lx, ly, fw, rhythmH), resRhythm, body); ly += rhythmH;
            GUI.Label(new Rect(lx, ly, fw, rewardH), resReward, bold); ly += rewardH;
            if (resRanchFull != null) GUI.Label(new Rect(lx, ly, fw, fullH), resRanchFull, body);
            Hud.KeyCap(r.center.x - 40 * s, r.yMax - 28 * s, PlayInput.KeyName("Interact"), resContinue); // 키는 옵션에서 바꿀 수 있어 매번 읽는다
        }

        private static Color RankColor(CalmRank r)
        {
            switch (r)
            {
                case CalmRank.S: return new Color(1f, 0.85f, 0.35f);
                case CalmRank.A: return new Color(0.6f, 0.9f, 0.6f);
                case CalmRank.B: return new Color(0.6f, 0.78f, 0.95f);
                default: return new Color(0.8f, 0.76f, 0.7f);
            }
        }

        /// <summary>스프라이트 한 장을 칸 안에 비율 맞춰 그린다(정수배로 키워 픽셀이 고르게).</summary>
        public static void DrawSprite(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Mathf.Max(1, Mathf.Floor(Mathf.Min(box.width / tr.width, box.height / tr.height)));
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(box.center.x - w / 2, box.center.y - h / 2, w, h);
            var tex = sp.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv);
        }
    }
}
