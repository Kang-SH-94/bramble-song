// 역할: 악기 알아보기 창, 달래기(리듬) 창, 길들이기 결과창을 그린다(OnGUI).
//       달래기 창: "나무 라디오 장"(CalmCabinet이 그림) 안의 세로 노트 길, 장 양옆 유리관 게이지(편안함·경계), 아래 무대의 라비,
//       왼쪽 칸에 라비 정보(이름, 기분, 연주법, 빠르기), 오른쪽 아래에 도움말.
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
        // 몸짓 방식인지(장 너비를 정할 때 쓴다). 그릴 때마다 다시 정한다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 되돌린다
        private static bool laneGesture;
        // 몸짓 방식 장의 가장 좁은 너비(배율 1). 엇박 방울(반 박 간격)이 겹치지 않고 마지막 엇박(3.5박) 방울이
        // 유리 밖으로 나가지 않게 줄 방식(38×4)보다 넓힌다(시험 소감: 노트가 겹치고 화면을 벗어남).
        // 232 → 272: 방울을 칸 안에만 두니(MarkLayoutRules.FitDiameter) 박 칸이 66은 되어야 키 글자 방울(약 23)이 들어간다
        // (232일 때 줄 끝 방울이 칸 밖 테로 삐져나온 소감). 양옆 칸까지 합쳐 776으로 960 화면 안이다.
        private const float GestureLaneMinWidth = 272;
        /// <summary>노트 길과 옆 칸의 위쪽 여백: 왼쪽 위 서식지 칸·오른쪽 위 경계 칸과 겹치지 않게.</summary>
        private const float HighwayTop = 100; // 장 꼭대기(22)와 어울림 글(18)이 위 칸들 아래에 오게
        /// <summary>노트 길 맨 아래 키 이름 칸 높이.</summary>
        // 키 판(위 3 + 14) + 이름 한 줄(1 + 16) + 밑 색 줄(2) + 여유 2. 34였을 때 이름 아래가 잘리고 색 줄과 겹쳤다(시험 소감).
        private const float KeyRowHeight = 38;
        /// <summary>노트 길 양옆 세로 상태 칸의 너비·높이(배율 1 기준). 좌우 칸을 같은 크기로 둬 균형을 맞춘다.</summary>
        public const float SideWidth = 196;
        public const float SideHeight = 136;
        /// <summary>노트 길 테두리와 옆 칸 사이.</summary>
        private const float SideGap = 22; // 게이지 이름(48 너비)이 관 양옆으로 17씩 넘친다
        /// <summary>오른쪽 아래 도움말 칸 높이(세 줄).</summary>
        private const float HelpHeight = 60;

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
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string bpmNumber = "", comboNumber = "0", calmPctText, alertPctText;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int calmPct = -1, alertPct = -1;
        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            scene = new TamingSceneHud(); // 지난 Play의 그림은 이미 지워졌다
            bpmText = null;
            bpmValue = -1;
            bpmGrade = -1;
            laneKeys = 4;
            laneGesture = false;
            waitingSpecId = null;
            waitingBpm = 0;
            comboText = null;
            comboValue = -1;
            comboHarmony = false;
            portraitSpecId = null;
            portraitSprite = null; // 지난 Play의 그림(다시 만들어졌을 수 있다)을 쥐지 않게
            goodEarly = goodLate = goodBase = earlyBase = lateBase = null;
            bpmNumber = "";
            comboNumber = "0";
            calmPctText = alertPctText = null;
            calmPct = alertPct = -1;
        }

        public static void Draw(HabitatController c, Rect area, float s)
        {
            switch (c.Phase)
            {
                case HabitatPhase.Probe: DrawProbe(c, area, s); break;
                case HabitatPhase.Calm: if (c.CalmSpec != null) DrawCalm(c, area, s); break; // Session이 없으면 "누르면 시작" 화면
                // 흔적 우두머리 2단계: 시작 전 안내 판. 공연 중에는 공연 화면(BandConcertHud)이 그리고 이 HUD는 쉰다.
                case HabitatPhase.BossConcert: BossDuetHud.DrawReady(c, area, s, c.CalmNow); break;
                case HabitatPhase.Result: if (c.Result != null) TameResultWindow.Draw(c.Result, area, s); break;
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
                UiSkin.ThinFrame(box, s, hover ? UiSkin.Selected : UiSkin.SectionFill);
                if (!owned || tried) Hud.Fill(new Rect(box.x + 2 * s, box.y + 2 * s, box.width - 4 * s, box.height - 4 * s), new Color(UiSkin.RoleLock.r, UiSkin.RoleLock.g, UiSkin.RoleLock.b, 0.6f)); // 못 고르는 악기는 잿빛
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

        /// <summary>
        /// 가운데 노트 길(유리)의 자리(배율 반영 화면 좌표). 위에 장 꼭대기(CalmCabinet.CrestHeight), 아래에 받침 무대(StageHeight)를 둔다.
        /// </summary>
        private static Rect LaneRect(Rect area, float s)
        {
            float hw = (laneKeys > 4 ? WideKeyWidth * laneKeys : LaneWidth * 4) * s;
            if (laneGesture) hw = Mathf.Max(hw, GestureLaneMinWidth * s);
            float top = area.y + HighwayTop * s;
            float bottom = area.yMax - (8 + CalmCabinet.StageHeight) * s;
            return new Rect(Mathf.Round(area.center.x - hw / 2), top, hw, bottom - top);
        }

        /// <summary>왼쪽(0)·오른쪽(1) 칸의 x. 장 기둥 + 유리관 게이지 + 게이지 이름이 넘치는 자리(SideGap)를 띄운다.</summary>
        private static float SideX(Rect lanes, float s, int side)
        {
            float off = (CalmCabinet.Pillar + CalmCabinet.TubeGap + CalmCabinet.TubeWidth + SideGap) * s;
            return side == 0 ? lanes.x - off - SideWidth * s : lanes.xMax + off;
        }

        /// <summary>
        /// 달래는 동안 알림 글을 쌓을 자리: 왼쪽 라비 정보 칸 아래부터 받침 무대 바닥까지.
        /// 왜: 화면 왼쪽 아래에 넓게 쌓으면 왼쪽 칸·게이지와 겹친다(작업 규칙 10번 UI). HabitatScreen이 부른다.
        /// </summary>
        public static void MessageColumn(Rect area, float s, out float x, out float width, out float top, out float bottom)
        {
            MessageColumn(area, s, false, out x, out width, out top, out bottom);
        }

        /// <summary>boss면 왼쪽 아래 동료 합주 칸(BossDuetHud) 위까지만 쌓는다.</summary>
        public static void MessageColumn(Rect area, float s, bool boss, out float x, out float width, out float top, out float bottom)
        {
            if (TamingSceneRules.Enabled && laneGesture)
            {
                // 새 화면: 라비 정보 칸과 편안함 게이지 사이. 우두머리전은 그 자리에 합주 칸이 있어 라비 왼쪽 위 빈자리에 쌓는다.
                float u = area.height / TamingSceneRules.DesignHeight, side = TamingSceneRules.SideTop * u;
                if (boss && BossSceneRules.Enabled)
                {
                    // 한 장면: 왼쪽 위 빈자리에는 이제 우두머리가 선다. 오른쪽 취향 칸 아래, 목동 등 뒤에 쌓는다(좁은 화면에서는 목동을 가리지 않게 칸을 좁힌다).
                    width = Mathf.Min(SideWidth * s, area.width / 2 - (TamingSceneRules.SideMargin + BossSceneRules.ShepherdRight) * u);
                    x = area.xMax - TamingSceneRules.SideMargin * u - width;
                    top = area.y + side + (TastesHeight + 40) * s; // 40 = 취향 칸이 늘어나는 두 줄 + 틈
                    bottom = area.y + (TamingSceneRules.GaugeTop - 8) * u;
                    return;
                }
                x = area.x + TamingSceneRules.SideMargin * u + (boss ? (SideWidth + 8) * s : 0);
                width = (boss ? 150 : SideWidth) * s;
                top = area.y + side + (boss ? 0 : (SideHeight + 4) * s);
                bottom = area.y + (boss ? 460 : TamingSceneRules.GaugeTop - 8) * u;
                return;
            }
            var lanes = LaneRect(area, s);
            x = SideX(lanes, s, 0);
            width = SideWidth * s;
            top = lanes.y - CalmCabinet.CrestHeight * s + (SideHeight + 8) * s;
            bottom = lanes.yMax + CalmCabinet.StageHeight * s;
            if (boss) bottom -= (BossDuetHud.DuetHeight + 6) * s;
        }

        /// <summary>달래기 창 하나만 그린다(노래 테스트 화면처럼 서식지 밖에서 쓸 때).</summary>
        public static void DrawCalmView(ICalmView c, Rect area, float s)
        {
            if (c.Session == null) return;
            if (UsesScene(c))
            {
                GestureCalmHud.UseSpecies(c.CalmSpec.Id);
                scene.DrawBack(c, area, s);
            }
            DrawCalm(c, area, s);
        }

        /// <summary>등급 별(=난이도)과 빠르기 글.</summary>
        private static void UpdateBpmText(CalmSession ses, MonsterSpec spec)
        {
            int bpm = ses == null ? WaitingBpm(spec) : Mathf.RoundToInt((float)ses.CurrentChart.Bpm);
            if (bpm != bpmValue || bpmText == null || spec.Grade != bpmGrade)
            {
                bpmValue = bpm;
                bpmGrade = spec.Grade;
                // 등급 별(=난이도)과 빠르기를 한 줄로. 빠르기·라비가 바뀔 때만 만든다(달래는 동안은 한 번).
                bpmText = DexPanel.GradeStars(spec.Grade) + "  " + bpm + " BPM";
                bpmNumber = bpm.ToString();
            }
        }

        /// <summary>왼쪽 라비 정보 칸: 이름, 기분, 악기, 연주법, 등급 별과 빠르기.</summary>
        private static void DrawInfo(ICalmView c, Rect left, float s)
        {
            var ses = c.Session;
            var spec = c.CalmSpec;
            float inner = (SideWidth - 20) * s;
            UpdateBpmText(ses, spec);
            Hud.Box(left, 0.9f);
            float lx0 = left.x + 10 * s;
            var mood = ses == null ? spec.StartMood : ses.CurrentMood;
            UiSkin.Label(new Rect(lx0, left.y + 8 * s, inner, 18 * s), HintText.MonsterName(spec.Id), Hud.Style(12, TextAnchor.UpperCenter, true), UiSkin.Accent);
            UiSkin.Fill(new Rect(lx0, left.y + 29 * s, inner, s), UiSkin.Line);
            Hud.Label(new Rect(lx0, left.y + 34 * s, inner, 16 * s), HintText.MoodName(mood), Hud.Style(11, TextAnchor.UpperCenter));
            Hud.Label(new Rect(lx0, left.y + 52 * s, inner, 16 * s), HintText.InstrumentName(c.CalmInstrument), Hud.Style(11, TextAnchor.UpperCenter, true));
            // 연주법은 언어에 따라 길어서 두 줄 칸을 준다(check_text_widths.py 표와 맞춤).
            Hud.Label(new Rect(lx0, left.y + 70 * s, inner, 32 * s), HintText.MoodHow(mood), Hud.Style(11, TextAnchor.UpperCenter));
            UiSkin.Fill(new Rect(lx0, left.y + 106 * s, inner, s), UiSkin.Line);
            Hud.Label(new Rect(lx0, left.y + 112 * s, inner, 16 * s), bpmText, Hud.Style(11, TextAnchor.UpperCenter));
        }

        // ---------- 새 테이밍창(큰 풍경 + 큰 라비) ----------

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static TamingSceneHud scene = new TamingSceneHud();

        /// <summary>새 테이밍창으로 그리는 판인지. 줄 방식(예전 노트 길)은 예전 화면 그대로다.</summary>
        public static bool UsesScene(ICalmView c)
        {
            if (!TamingSceneRules.Enabled || c.CalmSpec == null) return false;
            return c.Session == null ? GestureRules.Enabled && c is HabitatController : c.Session.Style == CalmStyle.GestureAnswer;
        }

        /// <summary>
        /// 새 테이밍창의 풍경과 라비를 그린다. 화면을 가득 덮으므로 HabitatScreen이 다른 칸보다 먼저 부른다.
        /// 덮었으면 true: 세계에 붙은 표시(말풍선·체력 막대)는 그동안 쉰다. 테이밍 중이 아니면 큰 그림을 내린다.
        /// </summary>
        public static bool DrawSceneBack(HabitatController c, Rect area, float s)
        {
            // 우두머리전 2단계를 기다리는 동안에도 같은 숲 장면이 이어진다
            if (BossSceneCast.IsWaitingConcert(c)) { BossSceneCast.DrawWaiting(c, area); return true; }
            if (c.Phase != HabitatPhase.Calm || !UsesScene(c)) { CloseScene(c); BossSceneCast.Close(); return false; }
            laneGesture = true; // 알림 줄 자리(MessageColumn)를 창이 열린 첫 프레임부터 새 화면 기준으로
            GestureCalmHud.UseSpecies(c.CalmSpec.Id);
            scene.DrawBack(c, area, s);
            return true;
        }

        /// <summary>owner가 연 새 테이밍창의 큰 그림을 내린다. 남이 연 창(일시정지 위의 노래 테스트)은 건드리지 않는다.</summary>
        public static void CloseScene(ICalmView owner) { if (ReferenceEquals(scene.Owner, owner)) scene.Close(); }

        /// <summary>풍경 위의 칸들: 왼쪽 라비 정보, 오른쪽 알아낸 취향(시작 전에는 도움말), 아래 판과 게이지.</summary>
        private static void DrawSceneFront(ICalmView c, Rect area, float s)
        {
            var ses = c.Session;
            double now = c.CalmNow;
            var habitat = c as HabitatController;
            bool boss = habitat != null && habitat.Boss != null;
            scene.Panel.Draw(c, s);
            float u = scene.U, top = area.y + TamingSceneRules.SideTop * u, w = SideWidth * s;
            var left = new Rect(area.x + TamingSceneRules.SideMargin * u, top, w, SideHeight * s);
            var right = new Rect(area.xMax - TamingSceneRules.SideMargin * u - w, top, w, TastesHeight * s);
            if (boss)
            {
                BossDuetHud.DrawBossCard(habitat, left, s);
                BossDuetHud.DrawDuetCard(habitat, new Rect(left.x, left.yMax + 4 * s, w, BossDuetHud.DuetHeight * s), s, now);
                if (!BossSceneRules.Enabled)
                {
                    BossDuetHud.DrawStage(habitat, new Rect(right.x, top, w, BossStageHeight * s), s, now);
                    right.y = top + (BossStageHeight + 4) * s;
                }
            }
            else DrawInfo(c, left, s);
            if (ses != null && !ses.IsCountingDown(now))
            {
                right.height += GestureCalmHud.MotifExtraHeight(ses, w, s);
                GestureCalmHud.DrawTastes(ses, right, s, now);
            }
            else
            {
                Hud.Box(right, 0.9f);
                string help = ses == null
                    ? Hud.Text("calm.ready_help", "라비 정보를 확인하고 준비되면 시작해요. Esc 그만두기")
                    : Hud.Text("calm.g.countin", "라비가 먼저 몸짓으로 불러요. 다음 마디에 같은 몸짓 키로 대답해요.");
                Hud.Label(new Rect(right.x + 10 * s, right.y + 6 * s, w - 20 * s, right.height - 12 * s), help, Hud.Style(11, TextAnchor.MiddleCenter));
            }
            BrambleSong.Village.VillageGui.KeyHintRight(area.xMax - 12 * s, area.y + 10 * s, "Esc", Hud.Text("boss.quit", "그만두기"));
        }

        /// <summary>새 테이밍창 오른쪽 위 "알아낸 취향" 칸 높이(좋아하는 가락이 두 줄이면 MotifExtraHeight만큼 늘어난다).</summary>
        private const float TastesHeight = 78;
        /// <summary>우두머리전 오른쪽 위 무대 칸 높이.</summary>
        private const float BossStageHeight = 150;

        private static void DrawCalm(ICalmView c, Rect area, float s)
        {
            var ses = c.Session;
            var spec = c.CalmSpec;
            double now = c.CalmNow;
            GestureCalmHud.UseSpecies(spec.Id); // 몸짓 이름을 이 라비 몸에 맞게(종마다 캐시라 할당 없음)
            // 시작 키를 기다리는 중(Session 없음): 라비 정보와 빈 노트 길, "누르면 시작" 안내만 그린다.
            bool waiting = ses == null;
            bool harmony = !waiting && ses.IsHarmony;
            // 몸짓 방식은 악기 키 수(4·6·8)만큼 키 칸을 둔다. 줄 방식은 늘 4줄.
            laneKeys = waiting ? (GestureRules.Enabled ? c.CalmKeyCount : 4) : (ses.Style == CalmStyle.GestureAnswer ? ses.KeyCount : 4);
            bool gesture = waiting ? GestureRules.Enabled && c is HabitatController : ses.Style == CalmStyle.GestureAnswer;
            laneGesture = gesture;
            if (UsesScene(c)) { DrawSceneFront(c, area, s); return; }

            // 배치("나무 라디오 장"): 가운데 유리 노트 길을 나무 장이 두르고, 꼭대기에 LED(콤보), 아래 받침 무대에 라비와 스피커(빠르기·콤보 숫자).
            // 장 양옆에 세로 유리관 게이지(왼쪽 편안함, 오른쪽 경계), 그 바깥 왼쪽에 라비 정보 칸, 오른쪽 아래에 도움말(몸짓 방식은 알아낸 취향).
            var lanes = LaneRect(area, s);
            float hitY = lanes.yMax - KeyRowHeight * s - 8 * s;
            // 떨어지는 빠르기: 노트가 길 맨 위에서 판정선까지 정확히 다가오는 시간(ApproachSeconds)에 닿게 한다.
            // 그래야 준비 숫자가 끝난 순간 첫 노트가 맨 위에서 나타난다(숫자 세는 동안 노트가 안 보이게).
            float speed = waiting ? 0 : (float)((hitY - lanes.y) / System.Math.Max(0.5, ses.ApproachSeconds));
            bool showNotes = !waiting && now >= ses.NotesShowFrom;
            float sideTop = lanes.y - CalmCabinet.CrestHeight * s;
            float pad = 10 * s;
            float inner = (SideWidth - 20) * s;
            int combo = waiting ? 0 : ses.Combo;
            UpdateComboText(combo, harmony);

            // 흔적 우두머리 보스전이면 왼쪽 위는 우두머리 칸, 오른쪽 위는 무대, 왼쪽 아래에 동료 합주 칸(시안 승인 12-17).
            var bossView = c as HabitatController;
            var boss = bossView != null ? bossView.Boss : null;
            UpdateBpmText(ses, spec);

            // ---- 왼쪽: 라비 정보 칸(초상은 아래 무대로 옮겼다) ----
            var left = new Rect(SideX(lanes, s, 0), sideTop, SideWidth * s, SideHeight * s);
            if (boss != null)
            {
                BossDuetHud.DrawBossCard(bossView, left, s);
                BossDuetHud.DrawDuetCard(bossView, new Rect(left.x, lanes.yMax + CalmCabinet.StageHeight * s - BossDuetHud.DuetHeight * s, SideWidth * s, BossDuetHud.DuetHeight * s), s, now);
            }
            else
            {
                DrawInfo(c, left, s);
            }

            // ---- 장 틀 + 받침 무대(라비) ----
            int lit = harmony ? CalmCabinet.HarmonyLeds : Mathf.Min(combo, CalmCabinet.HarmonyLeds - 1);
            float pulse = gesture && !waiting ? GestureCalmHud.BeatPulse(ses, now) : 0f;
            CalmCabinet.DrawFrame(lanes, s, harmony, lit, pulse);
            // 장 전체(안테나·어울림 글 자리 ~ 받침 무대, 양옆 게이지 관 포함)를 판 자리로 적는다: 떠 있는 안내가 장을 덮지 않게(HudZones).
            // 게이지 이름·값(GaugeLabelWidth)은 관보다 넓어 바깥으로 넘치니 그 자리까지 넣는다(빠지면 "편안함"·"0%"가 칸넘침으로 적혔다, 12-17 일지).
            float labelOver = Mathf.Max(0f, (CalmCabinet.GaugeLabelWidth - CalmCabinet.TubeWidth) / 2f);
            float cabL = CalmCabinet.OuterLeft(lanes, s) - (CalmCabinet.TubeGap + CalmCabinet.TubeWidth + labelOver) * s;
            float cabR = CalmCabinet.OuterRight(lanes, s) + (CalmCabinet.TubeGap + CalmCabinet.TubeWidth + labelOver) * s;
            HudZones.Mark(new Rect(cabL, sideTop - 18 * s, cabR - cabL, lanes.yMax + CalmCabinet.StageHeight * s - (sideTop - 18 * s)));
            if (harmony)
            {
                // 어울림: 장 꼭대기 위에 금빛 글(글 너비만큼만 차지해 안테나와 겹치지 않게).
                var hs = Hud.Style(11, TextAnchor.MiddleCenter, true);
                string ht = Hud.Text("calm.harmony", "어울림 ×1.5");
                float hw = Hud.TextWidth(ht, hs) + 8 * s;
                UiSkin.OutlinedLabel(new Rect(Mathf.Round(lanes.center.x - hw / 2), sideTop - 18 * s, hw, 16 * s), ht, hs, UiSkin.AccentOnDark, s);
            }
            if (portraitSpecId != spec.Id || portraitSprite == null)
            {
                portraitSpecId = spec.Id;
                portraitSprite = SpriteRegistry.Frame("monster." + spec.Id, "idle", 0);
            }
            // 몸짓 방식: 라비가 몸짓하면 무대 위에서 톡 튀고, 깔개가 그 몸짓 색으로 빛난다.
            int gestureKind = -1;
            float hop = waiting ? 0 : GestureCalmHud.PortraitHop(ses, now, out gestureKind);
            var glow = gestureKind >= 0 ? CalmCabinet.LaneColors[gestureKind] : Color.clear;
            var small = Hud.Style(11, TextAnchor.MiddleCenter);
            CalmCabinet.DrawStage(lanes, s, portraitSprite, Mathf.Round(hop * s), glow,
                bpmNumber, Hud.Text("calm.bpm", "BPM"), combo > 0 ? comboNumber : "-", Hud.Text("calm.combo_label", "콤보"), small);

            // ---- 오른쪽 위: 큰 라비 그림(초상). 몸짓·기쁨·움찔에 반응한다 ----
            // 맨 위(라비 정보 칸과 같은 높이)에 붙인다. 왜: 눈은 위쪽 부름 줄을 보는데 그림이 아래에 있어 라비 몸짓을 볼 틈이 없었다(시험 소감).
            // 칸 높이는 그림에 맞춰 PortraitHeight까지만, 아래 도움말·취향 칸과는 PortraitGap만큼 띄운다.
            float portraitBottom = lanes.yMax + CalmCabinet.StageHeight * s - HelpHeight * s - PortraitGap * s;
            float portraitH = Mathf.Min(PortraitHeight * s, portraitBottom - sideTop);
            if (boss != null) BossDuetHud.DrawStage(bossView, new Rect(SideX(lanes, s, 1), sideTop, SideWidth * s, portraitH), s, now);
            else DrawPortrait(c, ses, spec, now, waiting, new Rect(SideX(lanes, s, 1), sideTop, SideWidth * s, portraitH), s);

            // ---- 장 양옆: 세로 유리관 게이지(위로 찰수록 편안함이 달래기 성공, 경계가 차면 실패) ----
            float alert = waiting ? 0 : (float)(ses.Alert.Value / AlertGauge.Max);
            float calm = waiting ? 0 : (float)(ses.Calm / 100);
            UpdateGaugeText(calm, alert);
            float tubeTop = lanes.y + 8 * s;
            float tubeH = lanes.yMax - tubeTop - 34 * s; // 아래 이름·값 두 줄 자리
            var ls = Hud.Style(11, TextAnchor.MiddleCenter);
            CalmCabinet.Tube(new Rect(CalmCabinet.OuterLeft(lanes, s) - (CalmCabinet.TubeGap + CalmCabinet.TubeWidth) * s, tubeTop, CalmCabinet.TubeWidth * s, tubeH),
                calm, harmony ? UiSkin.AccentOnDark : CalmGaugeBottom, CalmGaugeTop, s, Hud.Text("calm.calm", "편안함"), calmPctText, UiSkin.GoodOnDark, ls);
            CalmCabinet.Tube(new Rect(CalmCabinet.OuterRight(lanes, s) + CalmCabinet.TubeGap * s, tubeTop, CalmCabinet.TubeWidth * s, tubeH),
                alert, AlertGaugeBottom, AlertGaugeTop, s, Hud.Text("calm.alert", "경계"), alertPctText, UiSkin.WarnOnDark, ls);

            // ---- 오른쪽 아래: 도움말(준비 박 동안은 박자 안내). 받침 무대 바닥에 맞춘다 ----
            float rightX = SideX(lanes, s, 1);
            var help = new Rect(rightX, lanes.yMax + CalmCabinet.StageHeight * s - HelpHeight * s, SideWidth * s, HelpHeight * s);
            if (gesture && !waiting && !ses.IsCountingDown(now))
            {
                // 몸짓 방식: 도움말 자리에 "알아낸 취향"(빈 박에 더한 가락에 라비가 보인 반응)을 보여 준다.
                var tastes = new Rect(help.x, help.y - 12 * s, help.width, help.height + 12 * s);
                GestureCalmHud.DrawTastes(ses, tastes, s, now);
                GestureCalmHud.Draw(c, lanes, s, KeyRowHeight); // 준비 숫자도 GestureCalmHud가 가운데 칸에 그린다
                return;
            }
            Hud.Box(help, 0.9f);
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
                GestureCalmHud.Draw(c, lanes, s, KeyRowHeight); // 준비 숫자도 GestureCalmHud가 가운데 칸에 그린다
                return;
            }
            if (gesture)
            {
                // 몸짓 방식 시작 대기: 옛 노트 길 대신 실제 달래기와 같은 배치를 비워 둔 채 보여 준다.
                GestureCalmHud.DrawWaiting(c, lanes, s, KeyRowHeight);
                return;
            }

            // ---- 가운데: 노트 길. 왼쪽부터 도·레·미·솔(리듬 키 D·F·J·K와 같은 순서), 아래 판정선과 키 줄 ----
            // 몸짓 방식(시작 대기 화면)은 악기 키 수만큼 손가락 자리 순서로, 줄 방식은 4줄.
            var columns = gesture ? GestureCalmHud.ColumnsFor(laneKeys) : GestureCalmHud.ColumnsFor(4);
            float colW = lanes.width / columns.Length;
            float noteD = Mathf.Min(18f, colW / s - 8f); // 방울 지름(논리 픽셀): 좁은 8키 길에서도 양옆이 남게
            var keyRow = new Rect(lanes.x, hitY + 8 * s, lanes.width, lanes.yMax - hitY - 8 * s);
            CalmCabinet.KeyRow(keyRow, s);
            var keyStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var nameStyle = Hud.Style(11, TextAnchor.UpperCenter);
            for (int col = 0; col < columns.Length; col++)
            {
                int i = columns[col];
                float lx = lanes.x + col * colW;
                var laneColor = CalmCabinet.LaneColors[i];
                bool pressed = c.LastLane == i && c.Elapsed - c.LastLaneAt < 0.12f;
                if (col > 0) UiSkin.Fill(new Rect(Mathf.Round(lx), lanes.y, Mathf.Max(1, s * 0.5f), hitY - lanes.y), new Color(1, 1, 1, 0.07f));
                // 누른 줄은 판정선 위가 잠깐 그 색으로 비친다.
                if (pressed) UiSkin.Fill(new Rect(lx, lanes.y, colW, hitY - lanes.y), new Color(laneColor.r, laneColor.g, laneColor.b, 0.16f));
                // 몸짓 대답 방식은 키마다 몸짓 이름, 길 방식은 북 곡이면 북 소리, 아니면 음 이름.
                string laneName = gesture ? GestureCalmHud.PartName(i)
                    : c.CalmInstrument == Instrument.Drum ? Hud.Text(DrumKeys[i], DrumNames[i]) : Hud.Text(NoteKeys[i], NoteNames[i]);
                CalmCabinet.KeyCell(new Rect(lx, keyRow.y, colW, keyRow.height), GameInput_RhythmLabel(i), laneName, laneColor, pressed, s, keyStyle, nameStyle);
            }
            CalmCabinet.JudgeLine(lanes, hitY, harmony, s);
            for (int col = 0; col < columns.Length; col++)
            {
                int i = columns[col];
                bool pressed = c.LastLane == i && c.Elapsed - c.LastLaneAt < 0.12f;
                CalmCabinet.Receptor(new Vector2(lanes.x + (col + 0.5f) * colW, hitY), noteD + 2, CalmCabinet.LaneColors[i], pressed, s);
            }

            if (waiting)
            {
                // 빈 길 가운데에 시작 키 안내. 키 이름은 지금 설정된 키(옵션에서 바꾼 키)로 보여 준다.
                float py = lanes.y + lanes.height * 0.35f;
                // 빈 길 전체를 눌러도 시작한다(마우스로도 할 수 있게). 올려 두면 길이 살짝 밝아진다.
                if (Hud.ClickArea(lanes, ClickAction.Interact)) UiSkin.Fill(lanes, new Color(1, 1, 1, 0.05f));
                Hud.KeyCap(lanes.center.x - 18 * s, py, PlayInput.KeyName("Interact"), "", ClickAction.Interact);
                UiSkin.OutlinedLabel(new Rect(lanes.x, py + 26 * s, lanes.width, 36 * s), Hud.Text("calm.press_start", "눌러서 시작"), Hud.Style(12, TextAnchor.UpperCenter, true), UiSkin.TextOnDark, s);
                return;
            }

            // 흐린 큰 콤보: 노트 뒤 길 위쪽에(콤보 2부터). 읽기용이 아니라 흐름을 느끼게 하는 배경 글이라 옅게.
            if (combo > 1)
            {
                float cy = lanes.y + lanes.height * 0.2f;
                UiSkin.Label(new Rect(lanes.x, cy - 22 * s, lanes.width, 16 * s), Hud.Text("calm.combo_label", "콤보"), Hud.Style(11, TextAnchor.MiddleCenter), new Color(0.8f, 0.86f, 0.82f, 0.45f));
                UiSkin.Label(new Rect(lanes.x - 20 * s, cy - 4 * s, lanes.width + 40 * s, 40 * s), comboNumber, Hud.Style(36, TextAnchor.MiddleCenter, true), new Color(0.86f, 0.92f, 0.88f, 0.28f));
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
                UiSkin.Fill(new Rect(lanes.x, y, lanes.width, Mathf.Max(1, s)), new Color(1, 1, 1, bar ? 0.14f : 0.05f));
            }

            // 노트: 위에서 떨어지는 둥근 소리 방울. 맞힌 노트는 판정 고리에서 퍼지는 고리로 바뀐다.
            var notes = ses.Notes;
            for (int ni = 0; showNotes && ni < notes.Count; ni++) // foreach는 IReadOnlyList에서 열거자를 새로 만든다(메모리 할당)
            {
                var n = notes[ni];
                float y = hitY - (float)(n.Time - now) * speed;
                if (y > hitY + 10 * s) continue;
                float cx = lanes.x + (n.Note + 0.5f) * colW;
                var col = CalmCabinet.LaneColors[n.Note];
                if (n.Judged)
                {
                    if (n.Result == Judgement.Perfect || n.Result == Judgement.Good)
                        CalmCabinet.HitFx(new Vector2(cx, hitY), col, (float)(now - n.Time) / 0.35f, s);
                    continue;
                }
                if (y < lanes.y + 8 * s) continue;
                bool warm = n.Index < CalmSession.WarmupNotes;
                CalmCabinet.Note(new Vector2(cx, y), noteD, col, warm ? 0.55f : 1f, s);
            }

            // 판정 글: 길 가운데, 판정선 위. 테두리 글이라 유리·노트 위에서도 읽힌다.
            float jAge = c.Elapsed - c.LastJudgeAt;
            if (jAge < 0.6f)
            {
                string jt;
                Color jc;
                JudgementText(c.LastJudgement, c.LastOffset, ses.PerfectLimit, out jt, out jc);
                jc.a = Mathf.Clamp01(1.2f - jAge * 2);
                UiSkin.OutlinedLabel(new Rect(lanes.x - 30 * s, hitY - 56 * s - jAge * 10 * s, lanes.width + 60 * s, 30 * s), jt, Hud.Style(24, TextAnchor.MiddleCenter, true), jc, s);
            }

            DrawCountIn(ses, lanes, now, s);
        }

        /// <summary>콤보 글·숫자: 콤보가 바뀔 때(노트 하나마다 한 번)만 만든다.</summary>
        private static void UpdateComboText(int combo, bool harmony)
        {
            if (comboText != null && combo == comboValue && harmony == comboHarmony) return;
            comboValue = combo;
            comboHarmony = harmony;
            comboText = combo > 1 ? Hud.Format("calm.combo", "콤보 {0}", combo) : "";
            comboNumber = combo < Digits.Length ? Digits[combo] : combo.ToString();
        }

        /// <summary>게이지 아래 "62%" 글: 정수 퍼센트가 바뀔 때만 만든다.</summary>
        private static void UpdateGaugeText(float calm, float alert)
        {
            int cp = Mathf.RoundToInt(Mathf.Clamp01(calm) * 100), ap = Mathf.RoundToInt(Mathf.Clamp01(alert) * 100);
            if (cp != calmPct || calmPctText == null) { calmPct = cp; calmPctText = cp + "%"; }
            if (ap != alertPct || alertPctText == null) { alertPct = ap; alertPctText = ap + "%"; }
        }

        private static readonly Color CalmGaugeBottom = new Color32(120, 196, 120, 255);
        private static readonly Color CalmGaugeTop = new Color32(250, 214, 110, 255);
        private static readonly Color AlertGaugeBottom = new Color32(240, 196, 90, 255);
        private static readonly Color AlertGaugeTop = new Color32(232, 110, 80, 255);

        /// <summary>준비 박 숫자(4·3·2·1).</summary>
        private static void DrawCountIn(CalmSession ses, Rect lanes, double now, float s)
        {
            int left4 = ses.CountInLeft(now);
            if (left4 <= 0) return;
            var st = Hud.Style(24, TextAnchor.MiddleCenter, true);
            UiSkin.Label(new Rect(lanes.x, lanes.y + lanes.height * 0.25f, lanes.width, 40 * s), left4 < Digits.Length ? Digits[left4] : left4.ToString(), st, UiSkin.TextOnDark);
        }

        /// <summary>시작 전 화면의 BPM. 악보를 찾으면 글자 합치기(메모리)가 생겨 괴물이 바뀔 때만 찾는다.</summary>
        private static int WaitingBpm(MonsterSpec spec)
        {
            if (waitingSpecId != spec.Id)
            {
                waitingSpecId = spec.Id;
                waitingBpm = Mathf.RoundToInt((float)TamingStarRules.BpmFor(spec.Grade, CalmSongBook.Get(spec.Id, spec.StartMood).Bpm));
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
                    // 박을 벗어난 누름은 빠름·늦음을 알려 준다(어느 쪽으로 고칠지 몰라 계속 어긋났다 — 시험 소감).
                    text = offset < -0.01 ? Hud.Text("calm.j.too_early", "너무 빨라요")
                        : offset > 0.01 ? Hud.Text("calm.j.too_late", "너무 늦어요")
                        : Hud.Text("calm.j.stray", "헛누름");
                    color = new Color(0.75f, 0.75f, 0.75f);
                    return;
                default:
                    text = Hud.Text("calm.j.miss", "놓침");
                    color = new Color(0.95f, 0.4f, 0.35f);
                    return;
            }
        }

        // ---------- 결과창 ----------
        // "길들였어요!" 창은 TameResultWindow가 그린다(큰 수채 라비·아이콘 카드·차례로 나타나기, 사용자 요청).

        /// <summary>초상 칸과 아래 도움말 칸 사이. 몸짓 방식의 "알아낸 취향" 칸이 도움말보다 12 위로 올라오므로 그보다 넉넉히.</summary>
        private const float PortraitGap = 20;
        /// <summary>초상 칸 최대 높이(배율 1). 초상 52×40이 3배로 들어가고 뛸 자리가 남는다.</summary>
        private const float PortraitHeight = 180;

        /// <summary>
        /// 달래기 창 오른쪽의 큰 라비 그림. 칸(액자)만 이 화면이 그리고, 그림과 움직임은 RabiPortrait가 맡는다.
        /// 반응은 CalmPortraitRules가 고른다(라비 몸짓 → 그 부위, 깨끗한 대답·좋아하는 가락 → 기쁨, 실수 → 움찔).
        /// </summary>
        private static void DrawPortrait(ICalmView c, CalmSession ses, MonsterSpec spec, double now, bool waiting, Rect box, float s)
        {
            if (!PortraitMotion.Enabled || box.height < 80 * s) return; // 화면이 너무 낮으면(아주 작은 창) 그리지 않는다
            UiSkin.Section(box, s, null, null);
            var reaction = PortraitReaction.None;
            double age = 0;
            int cue = -1;
            double cueAge = 99, happyAge = 99, judgeAge = c.Elapsed - c.LastJudgeAt;
            if (waiting) PortraitMarks.Clear(); // 새 판 준비 화면: 지난 판 음표를 지운다
            else
            {
                cue = GestureCalmHud.LatestCue(ses, now, out cueAge);
                happyAge = now - System.Math.Max(ses.LastPhraseCleanAt, ses.LastMotifAt);
                reaction = CalmPortraitRules.Pick(cue, cueAge, happyAge, c.LastJudgement, judgeAge, out age);
                PortraitMarks.Observe(c.LastJudgement, c.LastJudgeAt, c.Elapsed);
            }
            var inner = new Rect(box.x + 8 * s, box.y + 8 * s, box.width - 16 * s, box.height - 16 * s);
            // 자세: 시작 전엔 경계, 좋아하는 가락을 찾으면 노래, 깨끗이 대답하면 기쁨, 그 밖엔 몸짓이 보이는 옆모습(PortraitPoseRules).
            var poseKind = PortraitPoseRules.ForCalm(waiting ? null : ses, now); // 준비 화면(세션 없음)도 그림이 나오게
            // 내가 맞힐 때마다 몸 전체가 살짝 눌렸다 펴진다(부위를 따로 옮기지 않아 이음매가 안 벌어진다).
            float squash = waiting ? 0f : PortraitMarkRules.Squash(PortraitMarks.HitAge(c.Elapsed));
            // 보는 쪽은 판마다 무작위로 시작하고, 가끔 돌아선다(노래 테스트 포함, PortraitFacingPicker·PortraitFacing).
            RabiPortrait.Draw(inner, spec.Id, c.Elapsed, reaction, (float)age, false, PortraitFacingPicker.Seed(ses, spec.Id), poseKind, squash);
            // 반응 표시: 눈이 노트 길에 있어도 곁눈으로 보이게 머리 위에 부름 방울·음표·하트·땀방울(PortraitMarks, 12-17 소감).
            if (!waiting)
                PortraitMarks.Draw(inner, s, c.Elapsed, cue, cueAge, happyAge, CalmPortraitRules.IsMistake(c.LastJudgement), judgeAge);
        }

        /// <summary>스프라이트 한 장을 칸 안에 비율 맞춰 그린다(정수배로 키워 픽셀이 고르게).</summary>
        public static void DrawSprite(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null) return;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, box.width, box.height); // 1배·2배 그림이 같은 크기로
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(box.center.x - w / 2, box.center.y - h / 2, w, h);
            var tex = sp.texture;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv);
        }
    }
}
