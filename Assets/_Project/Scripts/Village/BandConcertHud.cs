// 역할: 하모니 밴드 공연 화면을 그린다. 가운데 노트 길(4·6·8키, 위에서 아래로)은 달래기와 같은 "나무 라디오 장"(CalmCabinet),
//       양옆 무대 창(BandStageWindows: 오른쪽 악단 전부, 왼쪽 차례 큰 그림), 시작 전 4박 카운트다운,
//       위쪽 곡·난이도·점수·콤보, 판정 글, 끝나면 결과창(랭크·점수·판정 수·보상·다시/무대로).
// 붙이는 곳: 직접 붙이지 않는다. VillageScreen이 BandConcert와 같은 오브젝트에 붙인다. BandConcert 상태만 읽는다.
// 매 프레임 그리는 글(점수·콤보)은 값이 바뀔 때만 다시 만든다(매 프레임 문자열 합치기 금지, 작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public sealed class BandConcertHud : MonoBehaviour
    {
        [SerializeField, Tooltip("판정 글이 떠 있는 시간(초)")] private float judgeShowSeconds = 0.45f;
        [SerializeField, Tooltip("노트를 맞혔을 때 이펙트(빛기둥·퍼지는 테·불티)가 이어지는 시간(초)")] private float hitFxSeconds = 0.34f;
        [SerializeField, Tooltip("맞힘 빛기둥 높이(논리 픽셀). 길 전체를 덮으면 위 노트를 가려서 판정선 근처만 비춘다")] private float hitBeamHeight = 56f;
        [SerializeField, Tooltip("키를 누르고 있을 때 판정선 위로 번지는 빛 높이(논리 픽셀)")] private float pressGlowHeight = 40f;
        [SerializeField, Tooltip("맞힘 불티가 날아가는 거리(논리 픽셀)")] private float sparkDistance = 30f;

        // 불티가 날아가는 방향(위쪽 부채꼴). 완벽은 8개 모두, 좋아요는 앞 5개만.
        private static readonly Vector2[] SparkDirs =
        {
            new Vector2(-0.5f, -1f), new Vector2(0.5f, -1f), new Vector2(0f, -1.15f), new Vector2(-1f, -0.6f), new Vector2(1f, -0.6f),
            new Vector2(-0.8f, -1.1f), new Vector2(0.8f, -1.1f), new Vector2(-1.2f, -0.25f),
        };

        private BandConcert concert;

        // 켜져 있는 공연 화면들. 공연 테스트(일시정지 메뉴에서 연 것)는 마을·서식지 화면 위에 다른 오브젝트로 뜬다.
        // 그 아래 화면의 HUD(위 정보 줄 등)가 공연 위 줄과 겹쳐 그려졌다(12-17 일지 "화면겹침"). 아래 화면은 AnyActive를 보고 HUD를 쉰다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly System.Collections.Generic.List<BandConcertHud> shown = new System.Collections.Generic.List<BandConcertHud>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { shown.Clear(); }

        /// <summary>공연(테스트 포함)이 화면을 차지하고 있는가. 마을·서식지 HUD는 이때 그리지 않는다.</summary>
        public static bool AnyActive
        {
            get
            {
                for (int i = 0; i < shown.Count; i++)
                {
                    var h = shown[i];
                    if (h != null && h.concert != null && h.concert.Active) return true;
                }
                return false;
            }
        }

        private void OnEnable() { if (!shown.Contains(this)) shown.Add(this); }
        private void OnDisable()
        {
            shown.Remove(this);
            scene.Close();
            resultWindow.Reset();
        }

        // 공연이 끝나거나 그만두면 큰 그림을 바로 내린다. OnGUI는 공연이 끝나면 그리지 않으니 여기서 본다.
        private void Update()
        {
            if (concert == null || !concert.Active || concert.State != BandConcert.Phase.Playing) scene.Close();
        }


        // 바뀔 때만 다시 만드는 글
        private int shownScore = -1, shownCombo = -1;
        private string scoreText, comboText, titleText;
        private BandSong titleSong;
        private BandDifficulty titleDiff;
        private int titleMods;
        private bool titlePractice;
        private Language titleLanguage;
        // 무대 라비 악단을 크게 보여 주는 양옆 창(예전 왼쪽 위 작은 자리 칸을 대신한다, 12-17 사용자)
        private readonly BandStageWindows stageWindows = new BandStageWindows();
        // 새 공연 화면(무대 그림 + 누운 노트 길). BandSceneRules.Enabled를 끄면 아래 예전 화면으로 돌아간다.
        private readonly BandSceneHud scene = new BandSceneHud();

        // 가사 한 줄: 위 띠의 곡 이름과 점수 사이 빈자리. 노트와 양옆 창을 가리지 않고 보스전·폭풍 공연에서도 같은 자리다.
        private readonly SongLyricLine lyricLine = new SongLyricLine();
        private const float ScoreWidth = 168;

        /// <summary>공연 중 화면 위에 더 그릴 것(보스전 BossDuetHud). 인자: 화면 칸, UI 배율.</summary>
        public System.Action<Rect, float> Overlay;
        /// <summary>노트 길 뒤에 먼저 깔 풍경(보스전). 없으면 뒤 서식지가 그대로 보인다.</summary>
        public System.Action<Rect> Back;

        public void Setup(BandConcert c)
        {
            concert = c;
            // 결과 창이 나타나는 중에 누른 키는 연출 건너뛰기로 쓴다(BandConcert.UpdateResults가 먼저 묻는다)
            c.ResultAnimating = () => resultWindow.Animating;
            c.SkipResultAnimation = resultWindow.Skip;
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // return보다 먼저 정한다(작업 규칙: OnGUI 순서)
            if (concert == null || !concert.Active || GameRoot.Instance == null) return;
            var view = GameRoot.Instance.View.ScreenRect;
            float s = Hud.UiScale;
            if (BandSceneRules.Enabled && concert.State == BandConcert.Phase.Playing)
            {
                resultWindow.Reset();
                blind = BandModifiers.Has(concert.Modifiers, BandModifier.Blind);
                RefreshTexts();
                // 보스전·폭풍 공연은 뒤에 서식지가 보이고 양옆에 자기 창(Overlay)을 얹는다
                if (Back != null) Back(view);
                scene.Draw(concert, view, s, Overlay == null && !concert.BossMode, blind, titleText, scoreText);
                if (Overlay != null) Overlay(view, s);
                return;
            }
            Hud.Fill(view, new Color(0, 0, 0, 0.35f)); // 마을을 살짝 어둡게 해서 노트에 눈이 가게
            DrawTop(view, s);
            if (concert.State == BandConcert.Phase.Playing)
            {
                resultWindow.Reset(); // 다음 결과는 새로 연다(같은 점수로 다시 해도)
                var lanes = LanesRect(view, s);
                // 양옆 무대 창(오른쪽 악단 전부, 왼쪽 차례 큰 그림). 보스전은 자기 무대 창(Overlay)이 같은 자리를 써서 그리지 않는다.
                if (!concert.BossMode) stageWindows.Draw(concert, view, CalmCabinet.OuterLeft(lanes, s), CalmCabinet.OuterRight(lanes, s), s);
                DrawLanes(view, lanes, s);
                // 공연 위에 얹는 칸(흔적 우두머리 보스전: 오른쪽 위 무대·왼쪽 아래 동료 합주 칸·기세). 노트 길보다 나중에 그린다.
                if (Overlay != null) Overlay(view, s);
            }
            else DrawResults(view, s);
        }

        private bool blind;

        /// <summary>곡 이름·점수·콤보 글. 값이 바뀔 때만 다시 만든다.</summary>
        private void RefreshTexts()
        {
            var ses = concert.Session;
            if (titleSong != concert.Song || titleDiff != concert.Difficulty || titleMods != concert.Modifiers || titlePractice != concert.Practice || titleLanguage != BrambleSong.Localization.Loc.Current || titleText == null)
            {
                titleLanguage = BrambleSong.Localization.Loc.Current; // 멈춘 동안 옵션에서 언어를 바꿀 수 있다
                shownCombo = -1;
                titleMods = concert.Modifiers;
                titlePractice = concert.Practice;
                titleSong = concert.Song;
                titleDiff = concert.Difficulty;
                titleText = StagePanel.SongName(concert.Song.Id) + " · " + StagePanel.DifficultyName(concert.Difficulty) + StagePanel.ModifierTag(concert.Modifiers)
                    + (concert.Practice ? " · " + Hud.Text("band.practice.tag", "연습") : "");
            }
            if (ses.Score != shownScore) { shownScore = ses.Score; scoreText = shownScore.ToString("N0"); }
            if (ses.Combo != shownCombo) { shownCombo = ses.Combo; comboText = shownCombo >= 2 ? Hud.Format("band.hud.combo", "{0} 콤보", shownCombo) : null; }
        }

        private void DrawTop(Rect view, float s)
        {
            blind = BandModifiers.Has(concert.Modifiers, BandModifier.Blind);
            RefreshTexts();
            var bar = new Rect(view.x + 6 * s, view.y + 6 * s, view.width - 12 * s, (24 + LyricExtra(concert)) * s);
            if (LyricExtra(concert) > 0)
            {
                // 두 줄 높이면 Hud.Box가 두꺼운 창 테로 바꾸므로, 한 줄일 때와 같은 얇은 종이 칸을 직접 그린다.
                HudZones.Mark(bar);
                UiSkin.ThinFrame(bar, s, UiSkin.PanelFill);
            }
            else Hud.Box(bar, 0.85f);
            VillageGui.Label(new Rect(bar.x + 8 * s, bar.y, bar.width / 2, bar.height), titleText, 12, TextAnchor.MiddleLeft, true, VillageGui.Gold);
            // 블라인드: 연주 중에는 점수를 숨긴다(결과창에서만).
            if (!(blind && concert.State == BandConcert.Phase.Playing))
                VillageGui.Label(new Rect(bar.xMax - ScoreWidth * s, bar.y, 160 * s, bar.height), scoreText, 12, TextAnchor.MiddleRight, true);
            if (concert.State == BandConcert.Phase.Playing && concert.Lyrics != null)
            {
                // 글은 띠 가운데에 두고, 너비는 곡 이름과 점수 가운데 더 가까운 쪽까지만 쓴다.
                float titleEnd = bar.x + 16 * s + Hud.Style(12, TextAnchor.MiddleLeft, true).CalcSize(Hud.Content(titleText)).x;
                float half = Mathf.Min(bar.center.x - titleEnd, bar.xMax - ScoreWidth * s - bar.center.x);
                lyricLine.Draw(new Rect(bar.center.x - half, bar.y, half * 2, bar.height), concert.Lyrics, concert.LyricTime);
            }
        }

        // ---- 노트 길: 달래기와 같은 "나무 라디오 장" 디자인(CalmCabinet). 길 너비·판정선·키 줄 높이도 달래기(CalmHud)와 같은 값 ----
        private const float LaneWidth4 = 38;   // 4키 한 칸
        private const float LaneWidthWide = 32; // 6·8키 한 칸
        private const float LanesTop = 72;      // 위 곡 띠(6~30) 아래로 안테나(장 꼭대기 22 + 14)가 겹치지 않게
        private const float KeyRowHeight = 34;
        private Sprite stageSprite;
        private int stageStamp = -1, stageSeat;
        private int shownBpm = -1, shownComboDigits = -1;
        private string bpmText, comboDigits;
        private static readonly string[] CountDigits = { "", "1", "2", "3", "4" };

        // 6·8키 손가락 색(BandFinger 순서: 검지 금빛, 중지 하늘빛, 약지 초록, 새끼 분홍). 달래기 길 색 표에서 같은 색을 골랐다.
        private static readonly Color[] FingerColors =
        {
            CalmCabinet.LaneColors[2], CalmCabinet.LaneColors[0], CalmCabinet.LaneColors[1], CalmCabinet.LaneColors[3],
        };

        /// <summary>칸의 왼쪽 x. 6·8키는 오른손 칸들이 두 손 틈만큼 오른쪽에 있다.</summary>
        private float LaneX(Rect lanes, int col, float colW, float s)
        {
            return lanes.x + col * colW + BandLaneLayout.GapBefore(concert.KeyCount, col) * s;
        }

        /// <summary>칸 색. 6·8키는 같은 손가락 같은 색(거울 대칭), 4키는 예전 몸짓 색 그대로.</summary>
        private Color LaneColor(int col)
        {
            int keys = concert.KeyCount;
            return BandLaneLayout.UsesFingerColors(keys)
                ? FingerColors[(int)BandLaneLayout.FingerOf(keys, col)]
                : CalmCabinet.LaneColors[concert.Columns[col]];
        }

        /// <summary>노트 길 칸(장 유리 안쪽). 양옆 무대 창도 이 칸을 보고 장 바깥에 놓는다.</summary>
        private Rect LanesRect(Rect view, float s)
        {
            return LanesRect(concert, view, s);
        }

        /// <summary>
        /// 가사 번역 줄이 붙는 곡이면 위 곡 띠가 두꺼워지는 만큼(논리 픽셀), 아니면 0. 노트 장과 양옆 창이 모두 이만큼 내려간다.
        /// 곡마다 한 번 정해지는 값이라 공연 중에 들썩이지 않는다.
        /// </summary>
        public static float LyricExtra(BandConcert c)
        {
            return c.State == BandConcert.Phase.Playing && SongLyricLine.TwoLines(c.Lyrics) ? SongLyricLine.TranslationHeight : 0;
        }

        /// <summary>같은 칸을 이벤트 공연의 창(StormConcertHud)도 읽는다: 장과 겹치지 않게 바깥에 놓는다.</summary>
        public static Rect LanesRect(BandConcert c, Rect view, float s)
        {
            int keys = c.KeyCount;
            float colW = (keys > 4 ? LaneWidthWide : LaneWidth4) * s;
            float w = colW * keys + BandLaneLayout.TotalGap(keys) * s; // 6·8키는 두 손 사이 틈만큼 넓다
            float top = view.y + (LanesTop + LyricExtra(c)) * s;
            float bottom = view.yMax - (8 + CalmCabinet.StageHeight) * s;
            return new Rect(Mathf.Round(view.center.x - w / 2), top, w, bottom - top);
        }

        private void DrawLanes(Rect view, Rect lanes, float s)
        {
            var ses = concert.Session;
            int keys = concert.KeyCount;
            float colW = (keys > 4 ? LaneWidthWide : LaneWidth4) * s;
            float judgeY = lanes.yMax - KeyRowHeight * s - 8 * s;
            double now = concert.SongTime;
            int combo = ses.Combo;

            // 장 틀: 꼭대기 LED 8개는 콤보 8마다 하나씩 켜지고, 다 켜지면 유리가 노을빛(달래기 어울림과 같은 모양).
            int lit = Mathf.Min(CalmCabinet.HarmonyLeds, combo / 8);
            bool glow = lit >= CalmCabinet.HarmonyLeds;
            double beat = concert.BeatSeconds;
            float pulse = 0f;
            if (now >= 0 && beat > 0)
            {
                // 박마다 유리가 숨 쉬듯 살짝 밝아진다(달래기 BeatPulse와 같은 크기). 번쩍이지 않게 아주 옅게.
                double at = concert.BeatAt(now), ph = at - System.Math.Floor(at);
                pulse = (float)(0.05 * (1 - ph) * (1 - ph));
            }
            CalmCabinet.DrawFrame(lanes, s, glow, lit, pulse);
            DrawStage(lanes, s, now, combo);

            // 키 줄(키 판 + 길 색 눈금). 누르면 길 색으로 찬다. 마우스로 눌러도 된다.
            var keyRow = new Rect(lanes.x, judgeY + 8 * s, lanes.width, lanes.yMax - judgeY - 8 * s);
            CalmCabinet.KeyRow(keyRow, s);
            var keyStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var nameStyle = Hud.Style(11, TextAnchor.UpperCenter);
            var ev = Event.current;
            for (int col = 0; col < keys; col++)
            {
                int key = concert.Columns[col];
                float lx = LaneX(lanes, col, colW, s);
                var laneColor = LaneColor(col);
                bool down = concert.LaneDown[col];
                float gap = BandLaneLayout.GapBefore(keys, col) * s;
                if (gap > 0 && BandLaneLayout.GapBefore(keys, col - 1) == 0)
                {
                    // 두 손 사이 틈: 어두운 띠 + 가운데 놋쇠 실선(시안). 왼손·오른손이 한눈에 나뉜다.
                    UiSkin.Fill(new Rect(lx - gap, lanes.y, gap, lanes.yMax - lanes.y), new Color(0.05f, 0.07f, 0.08f, 0.85f));
                    UiSkin.Fill(new Rect(Mathf.Round(lx - gap / 2), lanes.y, Mathf.Max(1, s * 0.5f), lanes.yMax - lanes.y), new Color(CalmCabinet.Brass.r, CalmCabinet.Brass.g, CalmCabinet.Brass.b, 0.35f));
                }
                else if (col > 0) UiSkin.Fill(new Rect(Mathf.Round(lx), lanes.y, Mathf.Max(1, s * 0.5f), judgeY - lanes.y), new Color(1, 1, 1, 0.07f));
                // 누름 빛은 판정선 바로 위만 짧게, 위로 갈수록 흐려지게(길 전체를 칠하면 눈이 아프고 내려오는 노트를 가린다는 소감).
                if (down) SoftColumn(lx + 2 * s, colW - 4 * s, judgeY, Mathf.Min(pressGlowHeight * s, judgeY - lanes.y), laneColor, 0.22f, s);
                var cell = new Rect(lx, keyRow.y, colW, keyRow.height);
                CalmCabinet.KeyCell(cell, CalmHud.RhythmKeyLabel(key), "", laneColor, down, s, keyStyle, nameStyle);
                if (!concert.Paused && ev.type == EventType.MouseDown && ev.button == 0 && cell.Contains(ev.mousePosition))
                {
                    PlayInput.Click(ClickAction.Rhythm0 + key);
                    ev.Use();
                }
            }
            CalmCabinet.JudgeLine(lanes, judgeY, glow, s);
            float noteD = Mathf.Min(18f, colW / s - 8f); // 방울 지름(논리 픽셀): 좁은 8키 길에서도 양옆이 남게
            for (int col = 0; col < keys; col++)
                CalmCabinet.Receptor(new Vector2(LaneX(lanes, col, colW, s) + colW / 2, judgeY), noteD + 2, LaneColor(col), concert.LaneDown[col], s);

            // 흐린 큰 콤보: 노트 뒤 길 위쪽에(콤보 2부터). 흐름을 느끼게 하는 배경 글이라 옅게.
            // 멈췄다 이을 때 카운트 숫자와 겹치지 않게, 세는 동안은 쉰다.
            if (!blind && combo > 1 && now >= concert.StartTime)
            {
                float cy = lanes.y + lanes.height * 0.2f;
                UiSkin.Label(new Rect(lanes.x, cy - 22 * s, lanes.width, 16 * s), Hud.Text("calm.combo_label", "콤보"), Hud.Style(11, TextAnchor.MiddleCenter), new Color(0.8f, 0.86f, 0.82f, 0.45f));
                UiSkin.Label(new Rect(lanes.x - 20 * s, cy - 4 * s, lanes.width + 40 * s, 40 * s), comboDigits, Hud.Style(36, TextAnchor.MiddleCenter, true), new Color(0.86f, 0.92f, 0.88f, 0.28f));
            }

            // 낙하 속도 = 길 높이 / 고른 노트 속도의 내려오는 시간(BandNoteSpeed). 노트가 나타나는 때를 규칙 코드와 똑같이 맞춰,
            // 카운트 중에는 노트가 안 보이게 한 규칙(BandConcertChart)이 화면에서도 그대로 지켜진다.
            float speed = (float)((judgeY - lanes.y) / concert.ApproachSeconds);
            // 노트: 위에서 떨어지는 둥근 소리 방울(달래기와 같은 그림), 홀드는 점선 리본.
            var notes = ses.Notes;
            // 노트 숨김: 판정선에서 길 높이의 일정 비율 안으로 들어온 노트 머리는 그리지 않는다.
            float hideBelow = BandModifiers.Has(concert.Modifiers, BandModifier.Hidden) ? judgeY - (judgeY - lanes.y) * BandModifiers.HiddenFraction : float.MaxValue;
            float topLimit = lanes.y + 8 * s;
            // 노트는 Repaint(실제 그리는 때)에만 그린다. OnGUI는 한 프레임에 배치·입력 이벤트로도 여러 번 불려 같은 그림을 헛그렸다.
            // 끝난 앞 노트(FirstOpen 앞)는 건너뛰고, 한 번에 그리는 노트 수도 BandChartLimits.MaxDrawnNotes로 막는다(빽빽한 곡 대비).
            bool repaint = Event.current.type == EventType.Repaint;
            int drawn = 0;
            for (int i = repaint ? ses.FirstOpen : notes.Count; i < notes.Count; i++)
            {
                if (drawn >= BandChartLimits.MaxDrawnNotes) break;
                var n = notes[i];
                bool pending = ses.IsPending(i), holding = ses.IsHolding(i);
                if (!pending && !holding) continue;
                double headT = ses.TimeOf(n);
                float headY = judgeY - (float)((headT - now) * speed);
                if (headY < lanes.y - noteD * s) break;
                var color = LaneColor(n.Lane);
                float cx = LaneX(lanes, n.Lane, colW, s) + colW / 2;
                if (n.HoldSteps > 0)
                {
                    float tailY = judgeY - (float)((ses.EndTimeOf(n) - now) * speed);
                    float from = Mathf.Min(holding ? judgeY : headY, hideBelow);
                    float to = Mathf.Max(topLimit, tailY);
                    if (from > to) { CalmCabinet.HoldRibbon(new Vector2(cx, from), new Vector2(cx, to), Mathf.Max(6, noteD * 0.5f), color, 0.35f, holding ? 1f : 0f, 1f, s); drawn++; }
                }
                if (pending && headY >= topLimit && headY <= judgeY + 10 * s && headY < hideBelow)
                {
                    CalmCabinet.Note(new Vector2(cx, headY), noteD, color, 1f, s);
                    drawn++;
                }
            }

            DrawHitFx(lanes, colW, judgeY, now, s);

            // 판정 글: 길 가운데 판정선 위, 테두리 글(달래기와 같은 크기). 떠오르며 옅어진다.
            if (!blind && ses.LastJudge != BandJudge.None && now - ses.LastJudgeTime < judgeShowSeconds)
            {
                float jk = (float)((now - ses.LastJudgeTime) / judgeShowSeconds);
                var jc = JudgeColor(ses.LastJudge);
                jc.a = 1f - jk * jk;
                UiSkin.OutlinedLabel(new Rect(lanes.x - 30 * s, Mathf.Round(judgeY - (56 + 10 * jk) * s), lanes.width + 60 * s, 30 * s), JudgeText(ses.LastJudge), Hud.Style(24, TextAnchor.MiddleCenter, true), jc, s);
            }

            // 카운트다운 4·3·2·1: 박마다 하나씩(박 소리와 같은 시계, BandCountIn).
            int left = BandCountIn.Left(now, concert.StartTime, concert.CountBeatSeconds);
            if (left > 0)
                UiSkin.OutlinedLabel(new Rect(lanes.x - 20 * s, lanes.y + lanes.height * 0.3f, lanes.width + 40 * s, 40 * s), CountDigits[left], Hud.Style(36, TextAnchor.MiddleCenter, true), UiSkin.AccentOnDark, s);
            else if (now < concert.StartTime)
                UiSkin.OutlinedLabel(new Rect(lanes.x - 40 * s, lanes.y + lanes.height * 0.3f, lanes.width + 80 * s, 24 * s), Hud.Text("band.hud.ready", "준비…"), Hud.Style(12, TextAnchor.MiddleCenter, true), UiSkin.AccentOnDark, s);

            MenuHint(concert, view.xMax - 12 * s, view.yMax - 22 * s);
        }

        /// <summary>오른쪽 아래 "Esc 메뉴". 늘 보이고 마우스로 눌러도 메뉴가 열린다.</summary>
        internal static void MenuHint(BandConcert c, float right, float y)
        {
            bool clicked = VillageGui.KeyHintRight(right, y, BrambleSong.Controls.GameInput.KeyLabel(BrambleSong.Controls.GameInput.Cancel), Hud.Text("band.hud.menu", "메뉴"));
            if (clicked) c.RequestMenu();
        }

        /// <summary>
        /// 받침 무대(달래기와 같은 모양): 가운데 깔개에 주선율 라비(없으면 첫 자리), 자기 음이 나면 톡 튄다.
        /// 왼쪽 스피커 숫자 창은 BPM, 오른쪽은 콤보.
        /// </summary>
        private void DrawStage(Rect lanes, float s, double now, int combo)
        {
            int stamp = concert.Members.Count;
            for (int i = 0; i < concert.Members.Count; i++) stamp = stamp * 31 + concert.Members[i].Id;
            if (stamp != stageStamp)
            {
                stageStamp = stamp;
                stageSeat = 0;
                for (int i = 0; i < concert.Members.Count; i++)
                    if (BandRules.VoiceOf(MonsterCatalog.Get(concert.Members[i].SpeciesId)).Part == BandPart.Melody) { stageSeat = i; break; }
                var m = concert.Members.Count > 0 ? concert.Members[stageSeat] : null;
                stageSprite = m != null ? SpriteRegistry.Frame("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : ""), "idle", 0) : null;
            }
            int bpm = Mathf.RoundToInt((float)concert.Song.FeltBpm);
            if (bpm != shownBpm || bpmText == null) { shownBpm = bpm; bpmText = bpm.ToString(); }
            if (combo != shownComboDigits || comboDigits == null) { shownComboDigits = combo; comboDigits = combo > 0 ? combo.ToString() : "-"; }
            float hop = 0;
            if (stageSeat < concert.SeatLastSound.Length)
            {
                double since = now - concert.SeatLastSound[stageSeat];
                if (since >= 0 && since < 0.15) hop = Mathf.Round(3 * s * (float)(1 - since / 0.15));
            }
            CalmCabinet.DrawStage(lanes, s, stageSprite, hop, Color.clear, bpmText, Hud.Text("calm.bpm", "BPM"), comboDigits, Hud.Text("calm.combo_label", "콤보"), Hud.Style(11, TextAnchor.MiddleCenter));
        }

        /// <summary>
        /// 노트를 맞힌 칸마다: 판정선에서 위로 옅어지는 빛기둥, 달래기와 같은 둥근 고리(CalmCabinet.HitFx) + 크게 퍼지는 고리, 위로 튀는 불티.
        /// 완벽(과 홀드 끝까지)은 금빛에 불티를 더 많이. 번쩍임 없이 0.34초 동안 부드럽게 옅어진다(작업 규칙 10번: 눈이 편하게).
        /// </summary>
        // 아래(bottomY)가 가장 진하고 위로 갈수록 (1-t)² 으로 흐려지는 빛 기둥.
        // 2 논리 픽셀 띠로 나눠 그린다: 1픽셀마다 그리면 8길×맞힘 때 그리기 수가 너무 많아지고, 2픽셀이면 눈에 계단이 안 보인다.
        private static void SoftColumn(float x, float w, float bottomY, float height, Color c, float peakAlpha, float s)
        {
            if (height <= 0 || w <= 0 || peakAlpha <= 0) return;
            float step = Mathf.Max(1f, Mathf.Round(2 * s));
            int bands = Mathf.CeilToInt(height / step);
            for (int i = 0; i < bands; i++)
            {
                float t = (i + 0.5f) / bands;
                float a = peakAlpha * (1f - t) * (1f - t);
                float y = bottomY - (i + 1) * step;
                UiSkin.Fill(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), step), new Color(c.r, c.g, c.b, a));
            }
        }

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
                var c = great ? UiSkin.AccentOnDark : LaneColor(lane);
                float cx = LaneX(lanes, lane, laneW, s) + laneW / 2;
                var center = new Vector2(Mathf.Round(cx), judgeY);

                // 1) 빛기둥: 판정선 근처만 짧게, 위 끝은 줄마다 흐려져 딱 잘린 모서리가 없다.
                float beamH = Mathf.Min(hitBeamHeight * s * (0.7f + 0.3f * fade), judgeY - lanes.y);
                float beamW = laneW - 10 * s;
                SoftColumn(Mathf.Round(cx - beamW / 2), beamW, judgeY, beamH, c, 0.32f * fade, s);
                // 2) 둥근 고리: 달래기 맞춤 효과 + 완벽이면 한 겹 더 크게 퍼진다.
                CalmCabinet.HitFx(center, c, k, s);
                if (great) CalmCabinet.RingAt(center, 24 + k * 22, new Color(c.r, c.g, c.b, 0.6f * fade), s);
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
                    UiSkin.Fill(new Rect(Mathf.Round(x - px / 2), Mathf.Round(y - px / 2), px, px), sc);
                }
            }
        }

        internal static string JudgeText(BandJudge j)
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

        internal static Color JudgeColor(BandJudge j)
        {
            switch (j)
            {
                case BandJudge.Perfect:
                case BandJudge.HoldDone: return UiSkin.AccentOnDark; // 노트 길은 어두운 유리라 밝은 색
                case BandJudge.Good: return UiSkin.GoodOnDark;
                default: return UiSkin.WarnOnDark;
            }
        }

        // 결과 창은 BandResultWindow가 그린다(악단·등급 도장·점수 올라가기·아이콘 카드, 사용자 요청: 글만 있는 창 고치기).
        private readonly BandResultWindow resultWindow = new BandResultWindow();

        private void DrawResults(Rect view, float s)
        {
            resultWindow.Draw(concert, view, s, titleText);
        }
    }
}
