// 역할: 악기 알아보기 창, 달래기(리듬) 창, 길들이기 결과창을 그린다(OnGUI).
//       달래기 창: 화면 가운데 세로 4줄 노트 길, 왼쪽 세로 칸에 괴물(초상, 이름, 기분, 연주법), 오른쪽 세로 칸에 콤보와 편안함·경계 가로 막대.
//       창이 열리면 바로 시작하지 않고 "눌러서 시작"을 기다린다(정보를 읽을 틈). 시작 키를 누르면 준비 박부터 간다.
//       노트는 위에서 떨어져 아래 판정선에 닿을 때 누른다(세로로 떨어지는 리듬게임 방식). 판정(완벽/좋아요/놓침)과 빠름·느림, 콤보, 어울림을 보여 준다.
// 붙이는 곳: 없음 (HabitatScreen.OnGUI가 부른다).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class CalmHud
    {
        /// <summary>악기 알아보기 창 높이(배율 1 기준).</summary>
        public const float ProbeHeight = 112;
        private const float PanelWidth = 600;
        /// <summary>세로 노트 길 한 줄의 너비(배율 1 기준).</summary>
        private const float LaneWidth = 38;
        /// <summary>몸짓 방식 6키·8키에서 키 칸 하나의 너비. 키가 늘면 가운데 칸을 넓힌다(4키는 예전 너비 그대로).</summary>
        private const float WideKeyWidth = 32;
        /// <summary>
        /// 지금 가운데 칸의 키 수. DrawCalm이 그리기 전에 정하고, 같은 프레임의 MessageColumn이 같은 너비를 쓴다.
        /// </summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int laneKeys = 4;
        /// <summary>노트 길과 옆 칸의 위쪽 여백: 왼쪽 위 서식지 칸·오른쪽 위 경계 칸과 겹치지 않게.</summary>
        private const float HighwayTop = 96;
        /// <summary>노트 길 맨 아래 키 이름 칸 높이.</summary>
        private const float KeyRowHeight = 34; // 키 이름과 음 이름 두 줄(12px 글꼴 한 줄 = 16)이 겹치지 않게
        /// <summary>노트 길 양옆 세로 상태 칸의 너비·높이(배율 1 기준). 좌우 칸을 같은 크기로 둬 균형을 맞춘다.</summary>
        public const float SideWidth = 196;
        public const float SideHeight = 206;
        /// <summary>노트 길 테두리와 옆 칸 사이.</summary>
        private const float SideGap = 10;
        /// <summary>오른쪽 아래 도움말 칸 높이(세 줄).</summary>
        private const float HelpHeight = 60;

        private static readonly Color[] LaneColors =
        {
            new Color(0.55f, 0.8f, 0.95f),
            new Color(0.6f, 0.9f, 0.55f),
            new Color(0.98f, 0.82f, 0.4f),
            new Color(0.95f, 0.55f, 0.6f),
        };

        private static readonly string[] NoteNames = { "도", "레", "미", "솔" };
        private static readonly string[] NoteKeys = { "calm.note.do", "calm.note.re", "calm.note.mi", "calm.note.sol" };
        // 북 괴물 곡은 네 길이 음 높이가 아니라 북 네 소리(낮은 북·가운데·높은 테·손바닥, PhraseBook.Drum*)라 이름도 북 소리로 쓴다.
        private static readonly string[] DrumNames = { "둥", "덩", "딱", "탁" };
        private static readonly string[] DrumKeys = { "calm.drum.low", "calm.drum.mid", "calm.drum.high", "calm.drum.slap" };

        // ---- 글 캐시 ----
        // 왜: 달래기 창은 OnGUI로 프레임마다 2번 이상 그린다. 글을 그때마다 합치면 메모리를 새로 써서 쓰레기 수거(GC)가
        // 리듬 도중에 끊김을 만든다(작업 규칙 1번). 재료 글(번역표에서 받은 같은 문자열)이 바뀔 때만 다시 합친다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string bpmText;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int bpmValue = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int bpmGrade = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string waitingSpecId;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int waitingBpm;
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
            bpmText = null;
            bpmValue = -1;
            bpmGrade = -1;
            laneKeys = 4;
            waitingSpecId = null;
            waitingBpm = 0;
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
                case HabitatPhase.Calm: if (c.CalmSpec != null) DrawCalm(c, area, s); break; // Session이 없으면 "누르면 시작" 화면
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
            Hud.Label(new Rect(r.x + 10 * s, r.y + 6 * s, r.width - 20 * s, 18 * s), Hud.Text("calm.probe.title", "악기 알아보기: 어떤 소리를 좋아할까요?"), Hud.Style(12, TextAnchor.UpperLeft, true));
            float x = r.x + 10 * s;
            float y = r.y + 30 * s;
            for (int i = 0; i < 3; i++)
            {
                var inst = (Instrument)i;
                bool owned = GameRoot.Instance.Save.OwnedInstruments.Contains(inst);
                bool tried = c.Probe != null && c.Probe.WasTried(inst);
                var box = new Rect(x, y, 186 * s, 44 * s);
                // 악기 칸을 마우스로 눌러도 그 악기를 들려준다(숫자 키와 같은 길). 올리면 조금 밝아진다.
                bool hover = owned && !tried && Hud.ClickArea(box, ClickAction.Note0 + i);
                Hud.Fill(box, owned ? (tried ? new Color(0.2f, 0.16f, 0.14f) : hover ? new Color(0.22f, 0.32f, 0.25f) : new Color(0.16f, 0.24f, 0.19f)) : new Color(0.12f, 0.12f, 0.12f));
                string key = GameInput_PlayLabel(i);
                string label = HintText.InstrumentName(inst);
                string state = !owned ? Hud.Text("calm.probe.not_owned", "아직 없어요") : tried ? Hud.Text("calm.probe.no_reaction", "반응 없음") : Hud.Text("calm.probe.try", "들려주기");
                Hud.KeyCap(box.x + 6 * s, box.y + 4 * s, key, label);
                var st = Hud.Style(11);
                Hud.Label(new Rect(box.x + 8 * s, box.y + 24 * s, box.width - 12 * s, 16 * s), state, st);
                x += 194 * s;
            }
            Hud.Label(new Rect(r.x + 10 * s, r.yMax - 20 * s, r.width - 20 * s, 16 * s),
                Hud.Text("calm.probe.help", "틀린 악기는 경계를 올려요. 멀어지거나 Esc를 누르면 그만둬요."), Hud.Style(11));
        }

        /// <summary>리듬 키 i번의 지금 이름(몸짓 방식 화면도 쓴다).</summary>
        public static string RhythmKeyLabel(int i)
        {
            return GameInput_RhythmLabel(i);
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

        private static readonly string[] DefaultRhythmLabels = { "D", "F", "J", "K", "S", "L", "A", ";" };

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

        /// <summary>가운데 노트 길의 바깥 테두리를 뺀 길 자리(배율 반영 화면 좌표).</summary>
        private static Rect LaneRect(Rect area, float s)
        {
            float hw = (laneKeys > 4 ? WideKeyWidth * laneKeys : LaneWidth * 4) * s;
            return new Rect(Mathf.Round(area.center.x - hw / 2), area.y + HighwayTop * s, hw, area.height - (HighwayTop + 8) * s);
        }

        /// <summary>노트 길 왼쪽(0)·오른쪽(1) 세로 상태 칸의 x. 길 테두리(4)와 사이(SideGap)를 띄운다.</summary>
        private static float SideX(Rect lanes, float s, int side)
        {
            return side == 0 ? lanes.x - (4 + SideGap + SideWidth) * s : lanes.xMax + (4 + SideGap) * s;
        }

        /// <summary>
        /// 달래는 동안 알림 글을 쌓을 자리: 왼쪽 세로 칸 아래(괴물 정보 칸 밑)부터 노트 길 바닥까지.
        /// 왜: 화면 왼쪽 아래에 넓게 쌓으면 왼쪽 상태 칸과 겹친다(작업 규칙 10번 UI). HabitatScreen이 부른다.
        /// </summary>
        public static void MessageColumn(Rect area, float s, out float x, out float width, out float top, out float bottom)
        {
            var lanes = LaneRect(area, s);
            x = SideX(lanes, s, 0);
            width = SideWidth * s;
            top = lanes.y - 4 * s + (SideHeight + 8) * s;
            bottom = lanes.yMax + 4 * s;
        }

        /// <summary>달래기 창 하나만 그린다(노래 테스트 화면처럼 서식지 밖에서 쓸 때).</summary>
        public static void DrawCalmView(ICalmView c, Rect area, float s)
        {
            if (c.Session != null) DrawCalm(c, area, s);
        }

        private static void DrawCalm(ICalmView c, Rect area, float s)
        {
            var ses = c.Session;
            var spec = c.CalmSpec;
            double now = c.CalmNow;
            // 시작 키를 기다리는 중(Session 없음): 괴물 정보와 빈 노트 길, "누르면 시작" 안내만 그린다.
            bool waiting = ses == null;
            bool harmony = !waiting && ses.IsHarmony;
            // 몸짓 방식은 악기 키 수(4·6·8)만큼 키 칸을 둔다. 줄 방식은 늘 4줄.
            laneKeys = waiting ? (GestureRules.Enabled ? c.CalmKeyCount : 4) : (ses.Style == CalmStyle.GestureAnswer ? ses.KeyCount : 4);

            // 배치: 화면 가운데 세로 4줄 노트 길. 왼쪽 칸은 괴물(초상·이름·기분·연주법), 오른쪽 칸은 연주 상태(콤보·편안함·경계 가로 막대),
            // 두 칸은 같은 크기로 길 양옆에 붙여 좌우 균형을 맞춘다. 오른쪽 아래는 도움말, 왼쪽 아래는 알림 글 자리.
            var lanes = LaneRect(area, s);
            float hitY = lanes.yMax - KeyRowHeight * s - 6 * s;
            // 떨어지는 빠르기: 노트가 길 맨 위에서 판정선까지 정확히 다가오는 시간(ApproachSeconds)에 닿게 한다.
            // 그래야 준비 숫자가 끝난 순간 첫 노트가 맨 위에서 나타난다(숫자 세는 동안 노트가 안 보이게).
            float speed = waiting ? 0 : (float)((hitY - lanes.y) / System.Math.Max(0.5, ses.ApproachSeconds));
            bool showNotes = !waiting && now >= ses.NotesShowFrom;
            float sideTop = lanes.y - 4 * s;
            float pad = 10 * s;
            float inner = (SideWidth - 20) * s;

            // ---- 왼쪽: 괴물 칸 ----
            var left = new Rect(SideX(lanes, s, 0), sideTop, SideWidth * s, SideHeight * s);
            Hud.Box(left, 0.88f);
            var portrait = new Rect(left.center.x - 32 * s, left.y + pad, 64 * s, 64 * s);
            UiSkin.ThinFrame(new Rect(portrait.x - 2 * s, portrait.y - 2 * s, portrait.width + 4 * s, portrait.height + 4 * s), s, UiSkin.SectionFill); // 초상도 액자처럼 테를 둘러 칸으로 읽히게
            // 몸짓 방식: 괴물이 몸짓하면 초상이 톡 튀고 그 몸짓 색으로 테두리가 빛난다.
            int gestureKind = -1;
            float hop = waiting ? 0 : GestureCalmHud.PortraitHop(ses, now, out gestureKind);
            if (!waiting && gestureKind >= 0)
            {
                var gc = GestureCalmHud.KindColors[gestureKind];
                Hud.Fill(new Rect(portrait.x - 2 * s, portrait.y - 2 * s, portrait.width + 4 * s, portrait.height + 4 * s), new Color(gc.r, gc.g, gc.b, 0.5f));
                Hud.Fill(portrait, new Color(0.12f, 0.18f, 0.14f));
            }
            portrait.y -= Mathf.Round(hop * s);
            if (portraitSpecId != spec.Id || portraitSprite == null)
            {
                portraitSpecId = spec.Id;
                portraitSprite = SpriteRegistry.Frame("monster." + spec.Id, "idle", 0);
            }
            DrawSprite(portrait, portraitSprite);
            float lx0 = left.x + pad;
            var mood = waiting ? spec.StartMood : ses.CurrentMood;
            Hud.Label(new Rect(lx0, left.y + 80 * s, inner, 18 * s), HintText.MonsterName(spec.Id), Hud.Style(12, TextAnchor.UpperCenter, true));
            Hud.Label(new Rect(lx0, left.y + 100 * s, inner, 16 * s), HintText.MoodName(mood), Hud.Style(11, TextAnchor.UpperCenter));
            Hud.Fill(new Rect(lx0, left.y + 122 * s, inner, Mathf.Max(1, s)), new Color(1, 1, 1, 0.15f));
            Hud.Label(new Rect(lx0, left.y + 128 * s, inner, 16 * s), HintText.InstrumentName(c.CalmInstrument), Hud.Style(11, TextAnchor.UpperCenter, true));
            // 연주법은 언어에 따라 길어서 두 줄 칸을 준다(check_text_widths.py 표와 맞춤).
            Hud.Label(new Rect(lx0, left.y + 146 * s, inner, 32 * s), HintText.MoodHow(mood), Hud.Style(11, TextAnchor.UpperCenter));
            int bpm = waiting ? WaitingBpm(spec) : Mathf.RoundToInt((float)ses.CurrentChart.Bpm);
            if (bpm != bpmValue || bpmText == null || spec.Grade != bpmGrade)
            {
                bpmValue = bpm;
                bpmGrade = spec.Grade;
                // 등급 별(=난이도)과 빠르기를 한 줄로. 빠르기·라비가 바뀔 때만 만든다(달래는 동안은 한 번).
                bpmText = DexPanel.GradeStars(spec.Grade) + "  " + bpm + " BPM";
            }
            Hud.Label(new Rect(lx0, left.y + 182 * s, inner, 16 * s), bpmText, Hud.Style(11, TextAnchor.UpperCenter));

            // ---- 오른쪽: 연주 상태 칸 ----
            var right = new Rect(SideX(lanes, s, 1), sideTop, SideWidth * s, SideHeight * s);
            Hud.Box(right, 0.88f);
            float rx0 = right.x + pad;
            int combo = waiting ? 0 : ses.Combo;
            if (comboText == null || combo != comboValue || harmony != comboHarmony)
            {
                // 콤보가 바뀔 때(노트 하나마다 한 번)만 글을 만든다.
                comboValue = combo;
                comboHarmony = harmony;
                comboText = combo > 1 ? Hud.Format("calm.combo", "콤보 {0}", combo) : "";
            }
            Hud.Label(new Rect(rx0, right.y + pad, inner, 28 * s), comboText, Hud.Style(18, TextAnchor.MiddleCenter, true));
            if (harmony)
            {
                var hs = Hud.Style(11, TextAnchor.UpperCenter, true);
                var old = hs.normal.textColor;
                hs.normal.textColor = new Color(1f, 0.85f, 0.4f);
                Hud.Label(new Rect(rx0, right.y + 40 * s, inner, 16 * s), Hud.Text("calm.harmony", "어울림 ×1.5"), hs);
                hs.normal.textColor = old;
            }
            // 가로 막대 둘: 위 편안함(차오르면 달래기 성공), 아래 경계(차면 실패). 이름 줄 아래에 칸 너비 가득 눕힌다.
            float alert = waiting ? 0 : (float)(ses.Alert.Value / AlertGauge.Max);
            float calm = waiting ? 0 : (float)(ses.Calm / 100);
            Hud.Label(new Rect(rx0, right.y + 72 * s, inner, 16 * s), Hud.Text("calm.calm", "편안함"), Hud.Style(11));
            Hud.Bar(new Rect(rx0, right.y + 92 * s, inner, 12 * s), calm, harmony ? new Color(1f, 0.85f, 0.4f) : new Color(0.55f, 0.85f, 0.6f));
            Hud.Label(new Rect(rx0, right.y + 126 * s, inner, 16 * s), Hud.Text("calm.alert", "경계"), Hud.Style(11));
            Hud.Bar(new Rect(rx0, right.y + 146 * s, inner, 12 * s), alert, Color.Lerp(new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.3f, 0.25f), alert));

            // 오른쪽 아래: 도움말(준비 박 동안은 박자 안내). 노트 길 바닥에 맞춘다.
            var help = new Rect(right.x, lanes.yMax + 4 * s - HelpHeight * s, SideWidth * s, HelpHeight * s);
            bool gesture = waiting ? GestureRules.Enabled && c is HabitatController : ses.Style == CalmStyle.GestureAnswer;
            if (gesture && !waiting && !ses.IsCountingDown(now))
            {
                // 몸짓 방식: 도움말 자리에 "알아낸 취향"(빈 박에 더한 가락에 괴물이 보인 반응)을 보여 준다.
                var tastes = new Rect(help.x, help.y - 12 * s, help.width, help.height + 12 * s);
                GestureCalmHud.DrawTastes(ses, tastes, s, now);
                GestureCalmHud.Draw(c, lanes, s, KeyRowHeight);
                DrawCountIn(ses, lanes, now, s);
                return;
            }
            Hud.Box(help, 0.88f);
            string helpText = waiting
                ? Hud.Text("calm.ready_help", "라비 정보를 확인하고 준비되면 시작해요. Esc 그만두기")
                : gesture
                ? Hud.Text("calm.g.countin", "라비가 먼저 몸짓으로 불러요. 다음 마디에 같은 몸짓 키로 대답해요.")
                : ses.IsCountingDown(now)
                ? Hud.Text("calm.countin", "박자를 들어요. 노트가 선에 닿을 때 눌러요.")
                : Hud.Text("calm.help", "처음 두 음은 연습이에요. 콤보 8부터 어울림! Esc 그만두기");
            Hud.Label(new Rect(help.x + pad, help.y + 6 * s, inner, help.height - 12 * s), helpText, Hud.Style(11, TextAnchor.MiddleCenter));

            if (gesture && !waiting)
            {
                GestureCalmHud.Draw(c, lanes, s, KeyRowHeight);
                DrawCountIn(ses, lanes, now, s);
                return;
            }

            // ---- 가운데: 노트 길. 왼쪽부터 도·레·미·솔(리듬 키 D·F·J·K와 같은 순서), 아래 판정선 ----
            Hud.Box(new Rect(lanes.x - 4 * s, lanes.y - 4 * s, lanes.width + 8 * s, lanes.height + 8 * s), 0.88f);
            Hud.Fill(lanes, harmony ? new Color(0.24f, 0.2f, 0.1f) : new Color(0.08f, 0.11f, 0.09f));
            // 몸짓 방식(시작 대기 화면)은 악기 키 수만큼 손가락 자리 순서로, 줄 방식은 4줄.
            var columns = gesture ? GestureCalmHud.ColumnsFor(laneKeys) : GestureCalmHud.ColumnsFor(4);
            float colW = lanes.width / columns.Length;
            for (int col = 0; col < columns.Length; col++)
            {
                int i = columns[col];
                float lx = lanes.x + col * colW;
                var laneColor = gesture ? GestureCalmHud.KindColors[i] : LaneColors[i];
                bool pressed = c.LastLane == i && c.Elapsed - c.LastLaneAt < 0.12f;
                if (col > 0) Hud.Fill(new Rect(lx, lanes.y, 1, lanes.height), new Color(1, 1, 1, 0.08f));
                // 누른 줄은 판정선 위가 잠깐 밝아진다.
                if (pressed)
                {
                    var glow = laneColor;
                    glow.a = 0.25f;
                    Hud.Fill(new Rect(lx, lanes.y, colW, hitY - lanes.y), glow);
                }
                var keyCell = new Rect(lx + 1, hitY + 6 * s, colW - 2, KeyRowHeight * s);
                Hud.Fill(keyCell, pressed ? laneColor * 0.8f : new Color(0.14f, 0.2f, 0.16f));
                Hud.Label(new Rect(keyCell.x, keyCell.y + 1 * s, keyCell.width, 16 * s), GameInput_RhythmLabel(i), Hud.Style(11, TextAnchor.MiddleCenter, true));
                // 몸짓 대답 방식은 키마다 가락 토막 이름, 길 방식은 북 곡이면 북 소리, 아니면 음 이름.
                string laneName = gesture ? GestureCalmHud.PartName(i)
                    : c.CalmInstrument == Instrument.Drum ? Hud.Text(DrumKeys[i], DrumNames[i]) : Hud.Text(NoteKeys[i], NoteNames[i]);
                Hud.Label(new Rect(keyCell.x, keyCell.y + 17 * s, keyCell.width, 16 * s), laneName, Hud.Style(11, TextAnchor.MiddleCenter));
            }

            if (waiting)
            {
                // 빈 길 가운데에 시작 키 안내. 키 이름은 지금 설정된 키(옵션에서 바꾼 키)로 보여 준다.
                Hud.Fill(new Rect(lanes.x - 2 * s, hitY - 1 * s, lanes.width + 4 * s, 3 * s), new Color(0.95f, 0.92f, 0.84f, 0.9f));
                float py = lanes.y + lanes.height * 0.35f;
                // 빈 길 전체를 눌러도 시작한다(마우스로도 할 수 있게). 올려 두면 길이 살짝 밝아진다.
                if (Hud.ClickArea(lanes, ClickAction.Interact)) Hud.Fill(lanes, new Color(1, 1, 1, 0.05f));
                Hud.KeyCap(lanes.center.x - 18 * s, py, PlayInput.KeyName("Interact"), "", ClickAction.Interact);
                Hud.Label(new Rect(lanes.x, py + 26 * s, lanes.width, 36 * s), Hud.Text("calm.press_start", "눌러서 시작"), Hud.Style(12, TextAnchor.UpperCenter, true));
                return;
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

            // 판정 글: 길 가운데, 판정선 위.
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
                Hud.Label(new Rect(lanes.center.x - 80 * s, hitY - 60 * s - jAge * 10 * s, 160 * s, 22 * s), jt, st);
                st.normal.textColor = old;
            }

            DrawCountIn(ses, lanes, now, s);
        }

        /// <summary>준비 박 숫자(4·3·2·1).</summary>
        private static void DrawCountIn(CalmSession ses, Rect lanes, double now, float s)
        {
            int left4 = ses.CountInLeft(now);
            if (left4 <= 0) return;
            var st = Hud.Style(24, TextAnchor.MiddleCenter, true);
            Hud.Label(new Rect(lanes.x, lanes.y + lanes.height * 0.25f, lanes.width, 40 * s), left4 < Digits.Length ? Digits[left4] : left4.ToString(), st);
        }

        /// <summary>시작 전 화면의 BPM. 악보를 찾으면 글자 합치기(메모리)가 생겨 괴물이 바뀔 때만 찾는다.</summary>
        private static int WaitingBpm(MonsterSpec spec)
        {
            if (waitingSpecId != spec.Id)
            {
                waitingSpecId = spec.Id;
                waitingBpm = Mathf.RoundToInt((float)CalmSongBook.Get(spec.Id, spec.StartMood).Bpm);
            }
            return waitingBpm;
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
            resTitle = res.Fierce ? Hud.Text("result.title_fierce", "사나운 라비를 길들였어요!") : Hud.Text("result.title", "길들였어요!");
            if (m.IsVariant) resTitle += "  " + Hud.Text("result.variant", "★ 반짝이");
            resRank = res.Rank.ToString();
            resName = HintText.MonsterName(res.Spec.Id) + "  Lv." + m.Level;
            resDesc = HintText.MonsterDescription(res.Spec.Id);
            resStats = Hud.Format("result.stats", "체력 {0} · 힘 {1} · 빠르기 {2}", m.Hp, m.Attack, m.Speed);
            int income = RanchRules.DailyIncome(m, res.Spec, false);
            resIncome = Hud.Format("result.income", "목장에 두면 하루 {0}멜 (좋아하는 구역이면 더)", income);
            resRhythm = Hud.Format("result.rhythm", "완벽 {0} · 좋아요 {1} · 놓침 {2} · 최고 콤보 {3}", res.Perfect, res.Good, res.Miss, res.BestCombo);
            resReward = Hud.Format("result.reward", "보상 +{0}멜", res.Reward);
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
            float y = Mathf.Max(40 * s + 76 * s, rightBottom) + 14 * s; // 아래 칸 테두리·안쪽 여백 자리   // 초상·오른쪽 글 중 더 긴 쪽 아래부터
            float incomeH = TextHeight(resIncome, body, fw, line);
            float rhythmH = TextHeight(resRhythm, body, fw, line);
            float rewardH = TextHeight(resReward, bold, fw, line);
            float fullH = resRanchFull != null ? TextHeight(resRanchFull, body, fw, line) : 0f;
            float contentBottom = y + incomeH + rhythmH + rewardH + fullH + 6 * s;
            float height = Mathf.Max(240 * s, contentBottom + 40 * s);  // 아래에 [키] 계속 자리
            height = Mathf.Min(height, area.height);

            float top = Mathf.Max(area.y, area.center.y - height * 0.5f);
            var r = new Rect(area.center.x - width * 0.5f, top, width, height);
            Hud.Box(r, 0.92f);
            Hud.Label(new Rect(r.x, r.y + 8 * s, r.width, 22 * s), resTitle, Hud.Style(14, TextAnchor.MiddleCenter, true));
            // 제목 아래 가는 선: 제목과 내용을 눈으로 나눈다(글만 나열되면 읽기 어렵다는 지적).
            UiSkin.Fill(new Rect(r.x + 14 * s, r.y + 31 * s, r.width - 28 * s, s), UiSkin.Line);
            // 연주 등급: 오른쪽 위에 크게. 오른쪽 글 칸(tw)은 이 자리를 비워 둔다.
            var rs = Hud.Style(24, TextAnchor.MiddleCenter, true);
            var oldC = rs.normal.textColor;
            rs.normal.textColor = RankColor(res.Rank);
            Hud.Label(new Rect(r.xMax - (rankW + 8) * s, r.y + 34 * s, rankW * s, 34 * s), resRank, rs);
            rs.normal.textColor = oldC;

            var portrait = new Rect(r.x + 14 * s, r.y + 40 * s, 76 * s, 76 * s);
            UiSkin.ThinFrame(new Rect(portrait.x - 2 * s, portrait.y - 2 * s, portrait.width + 4 * s, portrait.height + 4 * s), s, UiSkin.SectionFill); // 초상도 액자처럼 테를 둘러 칸으로 읽히게
            DrawSprite(portrait, SpriteRegistry.Frame(HabitatController.MonsterKey(m), "idle", 0));

            float ry = r.y + 38 * s;
            Hud.Label(new Rect(r.x + tx, ry, tw, nameH), resName, Hud.Style(12, TextAnchor.UpperLeft, true));
            ry += nameH;
            Hud.Label(new Rect(r.x + tx, ry, tw, descH), resDesc, body);
            ry += descH + 2 * s;
            Hud.Label(new Rect(r.x + tx, ry, tw, statsH), resStats, body);

            float ly = r.y + y;
            float lx = r.x + 14 * s;
            // 수입·박자·보상 줄은 한 칸에 묶는다. 글 너비는 그대로 두고 테를 바깥에 그린다.
            UiSkin.Section(new Rect(lx - 6 * s, ly - 5 * s, fw + 12 * s, contentBottom - y + 4 * s), s, null, null);
            Hud.Label(new Rect(lx, ly, fw, incomeH), resIncome, body); ly += incomeH;
            Hud.Label(new Rect(lx, ly, fw, rhythmH), resRhythm, body); ly += rhythmH;
            Hud.Label(new Rect(lx, ly, fw, rewardH), resReward, bold); ly += rewardH;
            if (resRanchFull != null) Hud.Label(new Rect(lx, ly, fw, fullH), resRanchFull, body);
            Hud.KeyCap(r.center.x - 40 * s, r.yMax - 28 * s, PlayInput.KeyName("Interact"), resContinue, ClickAction.Interact); // 키는 옵션에서 바꿀 수 있어 매번 읽는다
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
