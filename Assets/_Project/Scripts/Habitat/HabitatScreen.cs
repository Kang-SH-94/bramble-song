// 역할: 서식지 화면을 GameRoot에 등록하고, 돌아다닐 때의 글자 화면(HUD)을 그린다.
//       악기 알아보기·달래기·결과창은 CalmHud가 그린다.
// 붙이는 곳: 없음. Play를 누르면 스스로 등록된다 (RuntimeInitializeOnLoadMethod).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatScreen : MonoBehaviour
    {
        private HabitatController ctrl;
        // 왼쪽 위 줄·응원 대기 글: 값(동료 수, 남은 초, 언어)이 바뀔 때만 다시 만든다.
        // OnGUI는 한 프레임에 여러 번 불려서 매번 합치면 서식지에서 가비지가 계속 쌓인다(끊김 원인).
        private string topLine, timeText, weatherText, cheerWaitText;
        private int topLineAlive = -1, cheerWaitSeconds = -1;
        private Language topLineLang, cheerWaitLang, zoneTitleLang;
        private string zoneTitle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameRoot.ScreenFactories[GameScreen.Habitat] = parent =>
            {
                var go = new GameObject("Habitat");
                go.transform.SetParent(parent, false);
                var c = go.AddComponent<HabitatController>();
                go.AddComponent<HabitatScreen>().ctrl = c;
                var root = GameRoot.Instance;
                // 모든 들어가는 길이 지나는 입구에서 잠금을 한 번 더 본다(HabitatUnlockRules.SafeEntry). 걸리면 그 길이 검사를 빠뜨린 것: 일지에 남긴다.
                var target = HabitatUnlockRules.SafeEntry(root.Save, root.PendingHabitat);
                if (target != root.PendingHabitat)
                {
                    PlayJournal.Write("해금우회", "잠긴 " + root.PendingHabitat + "에 들어가려 함 → " + target + "로 바꿈");
                    Debug.LogWarning("[해금] 잠긴 서식지로 가는 길이 잠금 검사를 빠뜨렸어요: " + root.PendingHabitat);
                    HabitatZoneTravel.Set(0, ZoneExitKind.Village, null);
                    root.PendingHabitat = target;
                }
                c.Begin(root, target, root.Day.CurrentSlot);
                return go;
            };
        }

        private void OnDestroy()
        {
            BossSceneCast.Close(ctrl);
            CalmHud.CloseScene(ctrl); // 테이밍 도중에 서식지를 떠나도 큰 그림이 남지 않게
            songHud.Dispose();
            playWave.Dispose(); // 코드로 만든 그림은 Unity가 저절로 지우지 않는다
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // 세계 화면 위, 메뉴 아래. return보다 먼저 정한다 (GuiOrder 설명 참고).
            if (ctrl == null || ctrl.Player == null) return;
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;
            // 일시정지 메뉴에서 연 공연 테스트가 화면을 차지하면 서식지 HUD를 쉰다(공연 위 줄과 겹치지 않게).
            if (BrambleSong.Village.BandConcertHud.AnyActive) return;
            var area = root.View.ScreenRect;
            if (area.width <= 0) return;
            float s = Hud.UiScale;
            // 도감(기본 B): 걷는 중이든 지도 위든 도감만 그린다(아래 깔린 칸이 클릭을 받지 않게).
            if (DexPanel.IsOpen)
            {
                Hud.Fill(area, MapBack);
                DexPanel.Draw(area, s);
                return;
            }
            // 서식지에서 연 지도(기본 M): 서식지 HUD 대신 지도 판만 그린다(겹치지 않게).
            if (ctrl.MapOpen && ctrl.MapPanel != null)
            {
                DrawMapOverlay(root, area, s);
                return;
            }
            if (ctrl.PartyOpen)
            {
                // 동료 창은 열 때 한 번 글을 만든다(그리는 동안 문자열을 새로 만들지 않게).
                if (partyBuilt != ctrl.PartyOpenCount)
                {
                    partyBuilt = ctrl.PartyOpenCount;
                    partyWindow.Build(ctrl.Companions);
                }
                partyWindow.Draw(area, s, ctrl.Elapsed);
                return;
            }

            // 새 테이밍창은 풍경 그림이 화면을 가득 덮는다: 다른 칸보다 먼저 그리고, 세계에 붙은 표시는 그동안 쉰다.
            bool covered = CalmHud.DrawSceneBack(ctrl, area, s);
            avoid.Clear(); // 알림 말풍선이 비켜야 할 칸은 이 이벤트에서 다시 적는다
            // 범위 원·발밑 키는 세계에 붙은 표시라 다른 HUD 칸보다 먼저(아래에) 그린다.
            if (ctrl.Phase == HabitatPhase.Explore && ctrl.Events != null) ctrl.Events.DrawFireflyLights(root, s);
            if (ctrl.Phase == HabitatPhase.Explore) songHud.DrawLeaves(ctrl, root, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawPlayKeyFan(root, area, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawFierceRing(root, area, s);
            DrawTopLeft(area, s);
            // 목동 레벨 칸: 왼쪽 위 정보 창 오른쪽 같은 줄. 달래기 중에는 달래기 화면을 가리지 않게 숨기고, 탐험으로 돌아오면 그때 차오른다.
            // 위쪽 고정 칸(왼쪽 위 정보·레벨 칸·오른쪽 위 경계 칸)도 비킬 칸으로 적는다: 화면 위쪽 덤불의 알림 말풍선이 이 칸들을 덮었다(12-17 일지 "화면겹침").
            if (ctrl.Phase == HabitatPhase.Explore) TopLeftBottom = storyLine.Draw(area.x + 8 * s, TopLeftBottom + 4 * s, s, root.Save); // 고른 이야기 한 줄
            if (ctrl.Phase == HabitatPhase.Explore) TopLeftBottom = songHud.DrawChip(ctrl, area.x + 8 * s, TopLeftBottom + 4 * s, s);
            avoid.Reserve(area.x + 8 * s, area.y + 8 * s, TopLeftRight - area.x - 8 * s, TopLeftBottom - area.y - 8 * s);
            var lv = default(Rect);
            if (ctrl.Phase == HabitatPhase.Explore)
            {
                lv = ShepherdLevelHud.Draw(TopLeftRight + 6 * s, area.y + 8 * s, s, root.Save);
                avoid.Reserve(lv.x, lv.y, Mathf.Max(lv.xMax, ShepherdLevelHud.GainRight) - lv.x, lv.height);
                // 레벨 업 판(칸 아래로 4초 내려오는 넓은 판)도 비킬 칸이다: 합주 알림이 이 판을 덮었다(12-26 일지 "화면겹침").
                if (ShepherdLevelHud.BannerBottom > lv.yMax)
                {
                    avoid.Reserve(lv.x, lv.yMax, ShepherdLevelHud.BannerWidth * s, ShepherdLevelHud.BannerBottom - lv.yMax);
                    lv.height = ShepherdLevelHud.BannerBottom - lv.y; // 돌 가락 칸도 판 아래로 내려온다
                }
            }
            DrawMusicPlayer(root, area, s);
            DrawAlert(area, s);
            if (!covered) DrawFierceBar(root, s);
            if (!covered) DrawCompanionBars(root, s);
            if (ctrl.Phase == HabitatPhase.Explore) ReserveMessages(area, s); // 이정표 이름표가 알림 줄 밑에 깔리지 않게
            if (!covered) DrawPrompt(root, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawSignLabels(root, area, s);
            if (ctrl.Phase == HabitatPhase.Explore && ctrl.DuetGate == null) DrawWelcomeLabel(root, area, s);
            if (ctrl.Phase == HabitatPhase.Explore && ctrl.DuetGate == null) DrawLunchLabels(root, area, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawBeatGuideFixed(area, s);
            // 합주 칸·돌 가락 칸은 지금 눌러야 할 키라서 먼저 자리를 잡고, 알림 말풍선이 이 칸을 비킨다(예전엔 나중에 그려 서로 겹쳤다).
            if (!covered && ctrl.Events != null) ctrl.Events.DrawGui(ctrl, root, s, lv, avoid);
            if (ctrl.Phase == HabitatPhase.Explore) DrawPlayFeedback(root, area, s);
            if (!covered) DrawDuet(root, area, s);
            if (ctrl.Phase == HabitatPhase.Explore && ctrl.Events != null) ctrl.Events.DrawHerd(ctrl, root, s, avoid);
            if (ctrl.Phase == HabitatPhase.Explore && ctrl.DuetGate == null) // 합주 중에는 부르기가 안 되니 부르기 안내도 쉰다
            {
                if (ctrl.Call != null) callHud.DrawGuide(ctrl, root, area, s, avoid);
                else DrawHiddenGuide(root, area, s);
            }
            if (ctrl.Phase != HabitatPhase.Calm && ctrl.Phase != HabitatPhase.BossConcert && ctrl.Phase != HabitatPhase.StormConcert
                && ctrl.DuetGate == null) DrawNotices(root, area, s);
            // 얻은 것 알림("갈대 +2")은 말풍선(흔적·경고·키 안내) 다음에 그려 그 위로 비킨다: 흔적 말풍선 뒤에 가려 안 보였다(사용자 지적).
            if (ctrl.Phase == HabitatPhase.Explore) DrawGains(root, area, s);
            if (!covered && ctrl.DuetGate == null) DrawMeetMarker(root, s);
            DrawMessages(area, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawKeys(area, s);
            CalmHud.Draw(ctrl, area, s);
        }

        private readonly HabitatCallHud callHud = new HabitatCallHud();
        private readonly HabitatSongHud songHud = new HabitatSongHud();
        private readonly StoryLineHud storyLine = new StoryLineHud();
        private readonly BrambleSong.Village.MusicPlayerHud musicPlayer = new BrambleSong.Village.MusicPlayerHud();
        private float topRightBottom; // 오른쪽 위 음악 칸의 아래 끝. 경계 칸이 그 밑에 붙는다.
        private readonly HabitatTripPanel tripPanel = new HabitatTripPanel();
        // 물건 위 알림 말풍선이 덮으면 안 되는 칸(키 말풍선·연주 결과 줄·박자 칸). 매 프레임 다시 적는다.
        private readonly BubbleAvoidRules avoid = new BubbleAvoidRules();

        /// <summary>왼쪽 위 정보 창의 아래 끝(화면 픽셀, 이번 프레임). 그 아래에 다른 칸을 놓을 때 쓴다.</summary>
        public float TopLeftBottom { get; private set; }
        /// <summary>왼쪽 위 정보 창 오른쪽 끝(화면 x). 목동 레벨 칸이 그 옆에 붙는다.</summary>
        public float TopLeftRight { get; private set; }

        /// <summary>왼쪽 위 창 너비(논리 픽셀). 시간·날씨·동료 칸이 긴 언어(영어)에서 창 밖으로 나가지 않게, 지난 프레임에 잰 만큼 넓힌다.</summary>
        private float topLeftW = TopLeftMinW;
        private const float TopLeftMinW = 236f;

        private void DrawTopLeft(Rect area, float s)
        {
            // 서식지 이름(잎 아이콘 + 금색) 아래에 시간·날씨·동료를 아이콘 붙은 작은 칸으로 나눈다 (사용자 요청: 글만 나열하지 않게).
            // 탐험 중에는 아래에 "이번 나들이"(얻은 멜·재료·테이밍한 라비) 칸을 붙인다(사용자 요청: 마을 가기 전에도 보이게).
            // 달래기·살펴보기 중에는 그 화면의 왼쪽 칸과 겹치지 않게 예전 크기 그대로.
            bool showTrip = ctrl.Phase == HabitatPhase.Explore && ctrl.Summary != null;
            float tripH = showTrip ? tripPanel.Height(ctrl.Summary, (topLeftW - 20) * s, s) : 0f;
            var r = new Rect(area.x + 8 * s, area.y + 8 * s, topLeftW * s, (60 + (showTrip ? tripH + 2 : 0)) * s);
            TopLeftBottom = r.yMax;
            TopLeftRight = r.xMax;
            Hud.Box(r);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 9 * s, 16 * s, 16 * s), UiIcon.Leaf, UiSkin.Good);
            var nameStyle = Hud.Style(12, TextAnchor.MiddleLeft, true);
            var nameLang = BrambleSong.Localization.Loc.Current;
            if (zoneTitle == null || nameLang != zoneTitleLang)
            {
                // 구역 이름("숲속 빈터 1 · 솔바람 들머리")은 언어가 바뀔 때만 만든다(매 프레임 문자열을 만들지 않게).
                zoneTitle = ctrl.ZoneName;
                zoneTitleLang = nameLang;
            }
            UiSkin.Label(new Rect(r.x + 32 * s, r.y + 7 * s, r.width - 40 * s, 20 * s), zoneTitle, nameStyle, UiSkin.Accent);
            int alive = 0;
            for (int i = 0; i < ctrl.Companions.Count; i++) if (!ctrl.Companions[i].Down) alive++;
            var lang = BrambleSong.Localization.Loc.Current;
            if (topLine == null || alive != topLineAlive || lang != topLineLang)
            {
                // 글은 바뀔 때만 만든다 (매 프레임 문자열을 만들지 않게, 작업 규칙 1번)
                topLineAlive = alive;
                topLineLang = lang;
                timeText = HintText.TimeName(ctrl.Time);
                weatherText = HintText.WeatherName(ctrl.Weather);
                topLine = Hud.Format("habitat.companions", "동료 {0}", alive);
            }
            float cx = r.x + 10 * s, cy = r.y + 32 * s;
            cx = Chip(cx, cy, s, ctrl.Time == TimeSlot.Night ? UiIcon.Moon : UiIcon.Sun, UiSkin.Accent, timeText);
            cx = Chip(cx, cy, s, ctrl.Weather == Weather.Rain ? UiIcon.Rain : ctrl.Weather == Weather.Fog ? UiIcon.Cloud : UiIcon.Sun,
                ctrl.Weather == Weather.Sun ? (Color)UiSkin.Accent : (Color)UiSkin.Text, weatherText);
            cx = Chip(cx, cy, s, UiIcon.Paw, alive > 0 ? UiSkin.Good : UiSkin.Dim, topLine);
            float used = Mathf.Max(TopLeftMinW, Mathf.Ceil((cx - r.x) / s) + 8f);
            if (showTrip) tripPanel.Draw(ctrl.Summary, r.x + 10 * s, r.y + 55 * s, (topLeftW - 20) * s, s);
            if (Event.current.type == EventType.Repaint) topLeftW = used;
        }

        /// <summary>아이콘 + 짧은 글이 든 작은 칸. 다음 칸의 x를 돌려준다. 모양은 마을 위 줄과 같은 InfoChip 한곳에서 정한다.</summary>
        private static float Chip(float x, float y, float s, UiIcon icon, Color iconColor, string text)
        {
            return InfoChip.Draw(x, y, s, icon, iconColor, text, UiSkin.Text, Hud.Style(11, TextAnchor.MiddleLeft));
        }

        /// <summary>오른쪽 위 음악 플레이어 칸. 탐험 중에만 보이고, 악기를 꺼내 들면 노래가 쉬므로 칸도 숨는다.</summary>
        private void DrawMusicPlayer(GameRoot root, Rect area, float s)
        {
            topRightBottom = area.y + 4 * s;
            if (ctrl.Sound != null && ctrl.Sound.Raised) BrambleSong.Village.MusicPlayer.NoteInstrumentOut();
            else if (ctrl.Phase == HabitatPhase.Explore && BrambleSong.Village.MusicPlayer.Instance != null)
            {
                float top = area.y + 8 * s;
                topRightBottom = musicPlayer.Draw(area.xMax - 8 * s, top, s, root.Save);
                avoid.Reserve(area.xMax - 252 * s, top, 244 * s, topRightBottom - top); // 말풍선이 덮지 않게 가장 넓은 칸만큼 비킨다
            }
        }

        private void DrawAlert(Rect area, float s)
        {
            if (ctrl.Phase != HabitatPhase.Explore && ctrl.Phase != HabitatPhase.Probe) return;
            if (ctrl.ExploreAlert <= 0.5) return;
            // 위쪽 가운데는 튜토리얼 안내 자리라 오른쪽 위에 둔다.
            // 눈 아이콘 + 10칸 막대: 몇 칸 찼는지 한눈에 (사용자 요청: 가시성)
            var r = new Rect(area.xMax - 236 * s, topRightBottom + 4 * s, 228 * s, 46 * s);
            avoid.Reserve(r.x, r.y, r.width, r.height); // 알림 말풍선이 덮지 않게
            Hud.Box(r);
            float v = (float)(ctrl.ExploreAlert / AlertGauge.Max);
            var barColor = UiSkin.AlertBarColor(v);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 9 * s, 8 * s, 8 * s), UiIcon.Eye, barColor);
            UiSkin.Label(new Rect(r.x + 22 * s, r.y + 5 * s, r.width - 32 * s, 16 * s), Hud.Text("habitat.alert", "라비의 경계"), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            UiSkin.SegmentBar(new Rect(r.x + 10 * s, r.y + 25 * s, r.width - 20 * s, 10 * s), s, v, 10, barColor);
        }

        private void DrawFierceBar(GameRoot root, float s)
        {
            var f = ctrl.Fierce;
            if (f == null || f.Tamed || f.Actor == null) return;
            var p = root.View.WorldToGui(BarAnchor(f.Actor));
            var r = new Rect(p.x - 26 * s, p.y - 6 * s, 52 * s, 6 * s);
            Hud.Bar(r, f.Hp / f.MaxHp, f.Tired ? new Color(0.6f, 0.75f, 0.9f) : new Color(0.9f, 0.35f, 0.3f));
            if (f.Tired)
                Hud.Label(new Rect(p.x - 60 * s, p.y - 24 * s, 120 * s, 16 * s), Hud.Text("habitat.tired", "지쳤어요"), Hud.Style(11, TextAnchor.MiddleCenter, true));
        }

        /// <summary>
        /// 머리 위 막대 아래 끝 자리(세계). 그림 위 끝(실제 키)보다 조금 위라 키 큰 라비도 막대가 머리를 가리지 않는다.
        /// </summary>
        private static Vector3 BarAnchor(Actor a)
        {
            Vector3 feet = a.transform.position;
            Vector2 top = HabitatController.TopOf(a);
            return new Vector3(top.x, OverheadBarRules.BarBottom(top.y, feet.y), 0);
        }

        /// <summary>
        /// 사나운 라비 인식 범위 점선 원. 세계 그림으로 두면 밤 빛(그림판 전체에 곱하는 주변광)에 같이 어두워져
        /// 밤에는 안 보였다(사용자 지적). 그래서 HUD 층에서 그린다: 어두운 테 위에 밝은 점이라 낮·밤 모두 보인다.
        /// 원 크기·켜짐은 컨트롤러가 정한 Ring(보이지 않는 자리 표시)의 크기·enabled를 그대로 따른다.
        /// </summary>
        private void DrawFierceRing(GameRoot root, Rect area, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            var f = ctrl.Fierce;
            if (f == null || f.Tamed || f.Ring == null || !f.Ring.enabled) return;
            Vector3 center = f.Ring.transform.position;
            float radius = f.Ring.transform.lossyScale.x * HabitatFx.RingSpriteRadius;
            var c = root.View.WorldToGui(center);
            float rr = root.View.WorldToGui(center + new Vector3(radius, 0, 0)).x - c.x;
            float dot = Mathf.Max(2, Mathf.Round(2f * s));
            float bottom = area.yMax - 34 * s;
            for (int k = 0; k < PlayKeyFanRules.RingDots; k += 2) // 하나 건너 하나: 점선
            {
                PlayKeyFanRules.RingDir(k, out var ux, out var uy);
                float x = Mathf.Round(c.x + ux * rr - dot / 2), y = Mathf.Round(c.y + uy * rr - dot / 2);
                if (x < area.x || x > area.xMax || y < area.y || y > bottom) continue;
                UiSkin.Fill(new Rect(x - s, y - s, dot + 2 * s, dot + 2 * s), FierceRingEdge);
                UiSkin.Fill(new Rect(x, y, dot, dot), FierceRingDot);
            }
        }

        // 인식 범위 점 색: 경고 산호색 + 어두운 테(밝은 풀밭·어두운 밤 모두에서 보이게).
        private static readonly Color FierceRingDot = new Color(1f, 0.6f, 0.5f, 0.9f);
        private static readonly Color FierceRingEdge = new Color(0.12f, 0.08f, 0.08f, 0.6f);

        private void DrawCompanionBars(GameRoot root, float s)
        {
            if (ctrl.Fierce == null || !ctrl.Fierce.Aware || ctrl.Fierce.Tamed) return;
            foreach (var c in ctrl.Companions)
            {
                if (c.Down) continue;
                var p = root.View.WorldToGui(BarAnchor(c.Actor));
                Hud.Bar(new Rect(p.x - 14 * s, p.y - 4 * s, 28 * s, 4 * s), c.Hp / Mathf.Max(1, c.Monster.Hp), new Color(0.5f, 0.85f, 0.45f));
            }
        }

        private void DrawPrompt(GameRoot root, float s)
        {
            // 한 번 누른 뒤에는 "E ○○로 가기" 자리에 확인 안내(두 줄)를 대신 그린다. 따로 띄우면 같은 말이 두 칸에 나온다(사용자 지적).
            bool confirm = ctrl.ConfirmShown;
            var text = confirm ? ctrl.ConfirmText : ctrl.InteractPrompt();
            if (text == null) return;
            var p = root.View.WorldToGui(ctrl.Player.transform.position + new Vector3(0, 1.9f, 0));
            var foot = root.View.WorldToGui(ctrl.Player.transform.position + new Vector3(0, -0.3f, 0));
            var st = Hud.Style(11);
            string key = PlayInput.KeyName(confirm ? ctrl.ConfirmKey : ctrl.PromptIsInstrument ? "Instrument" : "Interact");
            float keyW = Mathf.Max(22 * s, Hud.TextWidth(key, Hud.Style(11, TextAnchor.MiddleCenter, true)) + 10 * s); // 긴 키 이름("Space")도 칸 안에
            float textW = Hud.TextWidth(text, st);
            if (confirm) textW = Mathf.Max(textW, Hud.TextWidth(ctrl.ConfirmSub, st));
            float bw = 5 * s + keyW + 5 * s + textW + 12 * s, bh = (confirm ? 44 : 26) * s, tail = 3 * s, gap = 2 * s; // 매 프레임 new GUIContent를 만들지 않는다
            // 화면 끝에 붙으면 말풍선을 안쪽으로 밀고, 위로 넘치면 발 아래로 옮긴다(위쪽 출구에서 키 글자가 잘린 버그).
            var area = root.View.ScreenRect;
            var spot = PromptPlacement.Place(p.x + 2 * s, p.y + 10 * s - bh, foot.y + tail + 2 * s, bw, bh,
                area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s);
            if (!confirm && ctrl.PromptTargetPos.HasValue && !spot.Below)
            {
                // 연주할 대상이 머리 바로 위쪽에 있으면 말풍선이 그것을 가려 빈자리처럼 보였다(사용자 지적). 발 아래로 옮긴다.
                var target = root.View.WorldToGui((Vector3)ctrl.PromptTargetPos.Value + new Vector3(0, 0.4f, 0));
                float below = foot.y + tail + 2 * s;
                if (PromptPlacement.Covers(spot, bw, bh, target.x, target.y, 20 * s, 16 * s) && below + bh <= area.yMax - 34 * s)
                {
                    spot.Y = below;
                    spot.Below = true;
                }
            }
            // 화면 위쪽에 서면 머리 위 말풍선이 목동 레벨 칸을 덮었다(12-26 일지 "화면겹침"). 걸리면 발 아래로 옮긴다.
            if (!spot.Below && avoid.PlaceY(spot.X, spot.Y, bw, bh, area.y + 4 * s, gap) != spot.Y)
            {
                spot.Y = foot.y + tail + gap;
                spot.Below = true;
            }
            var r = new Rect(Mathf.Round(spot.X), Mathf.Round(spot.Y), bw, bh);
            avoid.Reserve(r.x, r.y - tail, r.width, r.height + 2 * tail);
            Hud.Box(r, 0.7f);
            // 꼬리: 말풍선이 누구(목동) 안내인지 가리킨다. 머리 위면 아래로, 발 아래면 위로. 밀려나도 목동 쪽을 가리킨다.
            float tx = Mathf.Round(Mathf.Clamp(p.x, r.x + 6 * s, r.xMax - 6 * s));
            for (int i = 0; i < 3; i++)
            {
                float ty = spot.Below ? r.y - (i + 1) * s : r.yMax + i * s;
                UiSkin.Fill(new Rect(tx - (3 - i) * s, ty, (6 - 2 * i) * s, s), i == 2 ? UiSkin.Outline : UiSkin.Wood);
            }
            var click = confirm ? ctrl.ConfirmClick : ctrl.PromptIsInstrument ? ClickAction.Instrument : ClickAction.Interact;
            Hud.KeyCap(r.x + 5 * s, r.y + (confirm ? 4 : 3) * s, key, text, click);
            if (confirm) UiSkin.Label(new Rect(r.x + 10 * s + keyW, r.y + 24 * s, textW + 4 * s, 16 * s), ctrl.ConfirmSub, st, UiSkin.Dim);
        }

        /// <summary>알림을 띄운 물건 그림의 높이로 치는 값(타일). 말풍선이 아래로 비킬 때 이만큼 더 내려 물건을 가리지 않는다.</summary>
        private const float NoticeObjectHeight = 1.3f;

        /// <summary>탐험 중 알림 칸 너비(설계 픽셀). 글은 CalcHeight로 줄을 늘리니 잘리지 않는다.</summary>
        public const float MessageWidth = 300f;

        /// <summary>탐험 중 알림 줄(오른쪽 아래)이 차지할 칸을 비킬 칸으로 적는다. 자리 셈은 DrawMessages와 같다.</summary>
        private void ReserveMessages(Rect area, float s)
        {
            var list = ctrl.Messages;
            if (list.Count == 0) return;
            float w = MessageWidth * s, y = area.yMax - 34 * s, bottom = y;
            var st = Hud.Style(11);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                float h = Hud.TextHeight(list[i].Text, st, w - 10 * s) + 8 * s;
                if (y - h < area.y) break;
                y -= h;
            }
            avoid.Reserve(area.xMax - w - 8 * s, y, w, bottom - y);
        }

        private void DrawMessages(Rect area, float s)
        {
            var list = ctrl.Messages;
            float y = area.yMax - 8 * s;
            float x = area.x + 8 * s, w = 430 * s, top = area.y;
            if (ctrl.Phase == HabitatPhase.Calm)
            {
                // 달래는 동안은 노트 길 왼쪽 세로 칸 아래에 좁게 쌓는다(넓게 두면 왼쪽 상태 칸과 겹친다).
                CalmHud.MessageColumn(area, s, ctrl.Boss != null, out x, out w, out top, out y);
            }
            else if (ctrl.Phase == HabitatPhase.Probe) y = area.yMax - (CalmHud.ProbeHeight + 16) * s;
            else
            {
                // 탐험 중 알림(설명창)은 오른쪽 아래에 쌓는다. 가운데 아래는 노래하는 돌의 가락 칸 자리이고,
                // 왼쪽 아래에 넓게 두면 그 칸·목동과 겹쳤다(사용자 지적).
                bool waiting = BossSceneCast.IsWaitingConcert(ctrl);
                w = (waiting ? CalmHud.SideWidth : MessageWidth) * s;
                x = area.xMax - w - 8 * s;
                // 우두머리전 2단계를 기다릴 때는 그 자리에 동료와 목동이 서 있다: 머리 위로 올리고, 가운데 안내 판에 닿지 않게 좁힌다
                y = waiting ? area.y + BossSceneRules.WaitMessageY * area.height / TamingSceneRules.DesignHeight : y - 26 * s;
            }
            var st = Hud.Style(11);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                float age = ctrl.Elapsed - list[i].At;
                float a = Mathf.Clamp01(6f - age);
                // 그릴 때와 같은 줄 나눔(TextWrap)으로 높이를 잰다. 결과는 기억돼 매 프레임 새로 만들지 않는다.
                float h = Hud.TextHeight(list[i].Text, st, w - 10 * s) + 6 * s;
                // 쌓을 자리 위로 넘치는 옛 알림은 그리지 않는다(다른 칸과 겹치지 않게).
                if (y - h - 2 * s < top) break;
                y -= h + 2 * s;
                var r = new Rect(x, y, w, h);
                var c = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                // 알림 줄은 여러 줄이 되어도 얇은 테 (두꺼운 테가 글을 가리지 않게)
                var fill = UiSkin.PanelFill;
                fill.a = 0.76f * a;
                HudZones.Mark(r); // 판 자리를 적어야 이 위의 글이 아래 깔린 다른 칸과 견주어지지 않는다
                UiSkin.ThinFrame(r, s, fill);
                Hud.Label(new Rect(r.x + 5 * s, r.y + 3 * s, w - 10 * s, h - 6 * s), list[i].Text, st);
                GUI.color = c;
            }
        }

        /// <summary>
        /// 연주 결과: 목동 머리 위에 방금 분 토막 칸(최근 6개, 새것일수록 오른쪽),
        /// 그 위에 대상별 성공(초록)·실패(주황)·알림(회색) 줄을 쌓는다. 4초 뒤 흐려지며 사라진다.
        /// 목동이 화면 가운데에 있어 눈이 가장 먼저 가는 자리다(사용자 요청: 보기 편한 위치).
        /// </summary>
        private void DrawPlayFeedback(GameRoot root, Rect area, float s)
        {
            var log = ctrl.PlayLog;
            float now = ctrl.Elapsed;
            float phraseAlpha = log.PhraseCount > 0 ? PlayFeedbackLog.Alpha(log.LastPhraseAt, now) : 0;
            // 악기를 들고 있으면 토막 칸은 흐려지지 않고 남는다(이어 부는 순서를 볼 수 있게).
            if (log.PhraseCount > 0 && ctrl.Sound != null && ctrl.Sound.Raised) phraseAlpha = 1;
            bool anyResult = false;
            for (int i = 0; i < log.ResultCount; i++)
                if (PlayFeedbackLog.Alpha(log.ResultAt(i).At, now) > 0) anyResult = true;
            bool raised = ctrl.Sound != null && ctrl.Sound.Raised;
            // 악기를 넣으면 머리 위 토막 칸·결과 줄을 바로 지운다. 흐려지며 남으면 뒤에 뜨는 안내 말풍선과 겹쳤다(사용자 지적).
            if (!PlayFeedbackRules.Visible(raised)) return;
            if (phraseAlpha <= 0 && !anyResult && !raised) return;

            var head = root.View.WorldToGui(ctrl.Player.transform.position + new Vector3(0, 1.9f, 0));
            float y = head.y;
            var c0 = GUI.color;

            if (phraseAlpha > 0)
            {
                float cell = 18 * s, gap = 3 * s;
                int n = log.PhraseCount;
                float w = n * cell + (n - 1) * gap;
                float x = Mathf.Clamp(head.x - w / 2, area.x + 4 * s, area.xMax - w - 4 * s);
                y -= cell + 4 * s;
                avoid.Reserve(x, y, w, cell); // 뒤에 그리는 합주 칸·알림 말풍선이 비키게
                GUI.color = new Color(1, 1, 1, phraseAlpha);
                var keyStyle = Hud.Style(10, TextAnchor.MiddleCenter, true);
                for (int i = 0; i < n; i++)
                {
                    var k = log.PhraseAt(i);
                    var r = new Rect(x + i * (cell + gap), y, cell, cell);
                    bool newest = i == n - 1;
                    UiSkin.Fill(new Rect(r.x - s, r.y - s, r.width + 2 * s, r.height + 2 * s), newest ? UiSkin.Accent : UiSkin.Outline);
                    int ki = (int)k;
                    var kinds = GestureCalmHud.KindColors;
                    UiSkin.Fill(r, ki < kinds.Length ? kinds[ki] : UiSkin.NoteFill);
                    Hud.Label(r, HabitatEvents.PhraseKeyLabel(k), keyStyle);
                }
            }

            // 결과 줄: 새것이 아래(토막 칸 바로 위), 옛것이 위로.
            var lineStyle = Hud.Style(10, TextAnchor.MiddleLeft);
            float lh = 16 * s, tag = 6 * s;
            for (int i = log.ResultCount - 1; i >= 0; i--)
            {
                var line = log.ResultAt(i);
                float a = PlayFeedbackLog.Alpha(line.At, now);
                if (a <= 0) continue;
                float tw = Hud.TextWidth(line.Text, lineStyle);
                float w = Mathf.Min(tw + tag + 16 * s, area.width - 8 * s);
                y -= lh + 3 * s;
                if (y < area.y) break; // 화면 위로 넘치면 그리지 않는다(다른 칸과 겹치지 않게)
                float x = Mathf.Clamp(head.x - w / 2, area.x + 4 * s, area.xMax - w - 4 * s);
                y = Mathf.Round(avoid.PlaceY(x, y, w, lh, area.y + 4 * s, 2 * s)); // 위쪽 돌 가락 칸 등을 덮지 않게
                var r = new Rect(x, y, w, lh);
                avoid.Reserve(r.x, r.y, r.width, r.height);
                GUI.color = new Color(1, 1, 1, a);
                Hud.PlainBox(r, 0.82f);
                var col = line.Outcome == PlayVerdict.Success ? UiSkin.Good : line.Outcome == PlayVerdict.Fail ? UiSkin.Warn : UiSkin.Dim;
                UiSkin.Fill(new Rect(r.x, r.y, tag, r.height), col);
                var tc = lineStyle.normal.textColor;
                lineStyle.normal.textColor = line.Outcome == PlayVerdict.Info ? UiSkin.Dim : UiSkin.Text;
                Hud.Label(new Rect(r.x + tag + 6 * s, r.y, w - tag - 8 * s, lh), line.Text, lineStyle);
                lineStyle.normal.textColor = tc;
            }
            GUI.color = c0;
        }

        /// <summary>
        /// 박자 칸: 악기를 든 동안 화면 맨 아래(키 띠 바로 위) 가운데에 고정해 둔다.
        /// 왜: 목동 머리 위에 두니 물건 알림 말풍선에 가려 박을 볼 수 없었다(사용자 지적 "맨 아래로 고정").
        /// </summary>
        private void DrawBeatGuideFixed(Rect area, float s)
        {
            if (ctrl.Sound == null || !ctrl.Sound.Raised || !BeatGuideRules.Enabled) return;
            if (ctrl.Call != null && (ctrl.Sound.Quiet || !ctrl.PhrasesUseful)) return; // 부르기에는 박을 맞출 일이 없다
            float bottom = area.yMax - 34 * s; // 키 띠(DrawKeys) 위 끝
            float top = DrawBeatGuide(area.center.x, bottom, area, s);
            avoid.Reserve(area.center.x - 60 * s, top, 120 * s, bottom - top);
        }

        /// <summary>이정표 곁(타일)에 서면 이정표 위에 어디로 가는 길인지 띄운다.</summary>
        public const float SignReadRange = 3f;
        // 이정표 글은 언어가 바뀌거나 구역이 바뀔 때만 다시 만든다(매 프레임 글 합치기 금지, 작업 규칙 1번).
        private string[] signLabels;
        private object signExitsOf;
        private Language signLang;

        /// <summary>
        /// 이정표 위 이름표. 이정표는 길 끝에서 몇 칸 안쪽에 서 있어, 그 곁에 서도 아무 글이 없었다(사용자 지적: 표지판인데 정보가 없다).
        /// 길 끝(나가기 말풍선이 뜨는 곳)에 섰을 때는 말풍선이 같은 글을 보여 주니 이름표는 숨긴다.
        /// </summary>
        private void DrawSignLabels(GameRoot root, Rect area, float s)
        {
            var exits = ctrl.Exits;
            if (exits == null || exits.Exits.Count == 0) return;
            var lang = BrambleSong.Localization.Loc.Current;
            if (signLabels == null || !ReferenceEquals(signExitsOf, exits) || lang != signLang || signLabels.Length != exits.Exits.Count)
            {
                signExitsOf = exits;
                signLang = lang;
                signLabels = new string[exits.Exits.Count];
                for (int i = 0; i < signLabels.Length; i++) signLabels[i] = ctrl.SignText(exits.Exits[i]);
            }
            Vector2 player = ctrl.Player.transform.position;
            var st = Hud.Style(10, TextAnchor.MiddleCenter);
            for (int i = 0; i < exits.Exits.Count; i++)
            {
                var e = exits.Exits[i];
                if (e == ctrl.ExitHere) continue;
                Vector2 at = HabitatExits.SignSpot(e);
                if (Vector2.Distance(player, at) > SignReadRange) continue;
                var p = root.View.WorldToGui(new Vector3(at.x, at.y + 1.6f, 0));
                float w = Hud.TextWidth(signLabels[i], st) + 14 * s, h = 18 * s;
                var r = new Rect(Mathf.Round(Mathf.Clamp(p.x - w / 2, area.x + 4 * s, area.xMax - w - 4 * s)),
                    Mathf.Round(Mathf.Clamp(p.y - h, area.y + 4 * s, area.yMax - h - 34 * s)), w, h);
                r.y = Mathf.Round(avoid.PlaceY(r.x, r.y, r.width, r.height, area.y + 4 * s, 2 * s));
                avoid.Reserve(r.x, r.y, r.width, r.height); // 뒤에 그리는 알림 말풍선이 이정표 이름을 덮지 않게(12-26 일지)
                Hud.Box(r, 0.8f);
                Hud.Label(r, signLabels[i], st);
            }
        }

        // 마중 자리 이름표 글: 상태나 언어가 바뀔 때만 다시 만든다.
        private string welcomeLabel;
        private WelcomeState welcomeLabelState;
        private Language welcomeLabelLang;
        private const float WelcomeReadRange = 5f; // 이만큼 가까이 가면 자리 위에 이름표가 뜬다(칸)

        /// <summary>
        /// 마중 자리 위 이름표: 누구를 초대했고 언제 오는지. 와서 기다리는 동안에는 덤불 위 부르기 안내가 있으니 띄우지 않는다.
        /// 악기를 든 동안에도 쉰다(발밑 키와 안내가 먼저다).
        /// </summary>
        private void DrawWelcomeLabel(GameRoot root, Rect area, float s)
        {
            var w = ctrl.Welcome;
            if (w == null || ctrl.WaitingGuest() != null || (ctrl.Sound != null && ctrl.Sound.Raised)) return;
            for (int i = 0; i < ctrl.Bushes.Count; i++) if (ctrl.Bushes[i].IsGuest && ctrl.LunchOffered(ctrl.Bushes[i])) return; // "내일 다시" 글이 도시락 안내와 어긋난다
            Vector2 top = ctrl.WelcomeTop, player = ctrl.Player.transform.position;
            if (Vector2.Distance(player, top) > WelcomeReadRange) return;
            var lang = BrambleSong.Localization.Loc.Current;
            if (welcomeLabel == null || welcomeLabelState != ctrl.WelcomeNow || welcomeLabelLang != lang)
            {
                welcomeLabelState = ctrl.WelcomeNow;
                welcomeLabelLang = lang;
                welcomeLabel = WelcomeText.State(root.Save, w, ctrl.WelcomeNow);
            }
            // 들어서며 띄운 알림에 같은 글이 아직 떠 있으면 쉰다(같은 말풍선 두 개가 겹쳐 뜬다).
            for (int i = 0; i < ctrl.Notices.Count; i++)
            {
                var n = ctrl.Notices.Get(i);
                if (n.Text == welcomeLabel && WorldNoticeLog.Alpha(n, ctrl.Elapsed) > 0) return;
            }
            var st = Hud.Style(11);
            float tw = Mathf.Min(Mathf.Ceil(Hud.TextWidth(welcomeLabel, st)) + s, NoticeMaxWidth * s), th = Hud.TextHeight(welcomeLabel, st, tw);
            float bw = tw + 14 * s, bh = th + 8 * s;
            var p = root.View.WorldToGui(new Vector3(top.x, top.y, 0));
            var r = new Rect(Mathf.Round(Mathf.Clamp(p.x - bw / 2, area.x + 4 * s, area.xMax - bw - 4 * s)),
                Mathf.Round(Mathf.Clamp(p.y - bh - 3 * s, area.y + 4 * s, area.yMax - bh - 34 * s)), bw, bh);
            r.y = Mathf.Round(avoid.PlaceY(r.x, r.y, r.width, r.height, area.y + 4 * s, 2 * s));
            avoid.Reserve(r.x, r.y, r.width, r.height);
            Hud.Box(r, 0.85f);
            Hud.Label(new Rect(r.x + 7 * s, r.y + 4 * s, tw, th), welcomeLabel, st);
        }

        /// <summary>
        /// 라비가 달아난 덤불 위 안내: 챙긴 도시락을 놓을 수 있다는 것을 자리에 계속 띄운다. 알림처럼 사라지면 잊고 지나친다.
        /// 덤불 곁에 서면 머리 위 E 안내가 대신하므로 쉰다. 화면 밖 덤불은 끝으로 당겨 그리지 않는다.
        /// </summary>
        private void DrawLunchLabels(GameRoot root, Rect area, float s)
        {
            if (ctrl.Sound != null && ctrl.Sound.Raised) return;
            for (int i = 0; i < ctrl.Bushes.Count; i++)
            {
                var b = ctrl.Bushes[i];
                if (!ctrl.LunchOffered(b) || ctrl.LunchHere(ctrl.Player.transform.position) == b) continue;
                Vector2 top = HabitatController.TopOf(b.Renderer, b.Pos, 1.4f);
                var p = root.View.WorldToGui(new Vector3(top.x, top.y, 0));
                if (p.x < area.x || p.x > area.xMax || p.y < area.y || p.y > area.yMax) continue;
                string text = Hud.Text("outing.lunch.offer", "여기에 도시락을 놓으면 돌아와요");
                var st = Hud.Style(11);
                float tw = Mathf.Min(Mathf.Ceil(Hud.TextWidth(text, st)) + s, NoticeMaxWidth * s), th = Hud.TextHeight(text, st, tw);
                float bw = tw + 14 * s, bh = th + 8 * s;
                var r = new Rect(Mathf.Round(Mathf.Clamp(p.x - bw / 2, area.x + 4 * s, area.xMax - bw - 4 * s)),
                    Mathf.Round(Mathf.Clamp(p.y - bh - 3 * s, area.y + 4 * s, area.yMax - bh - 34 * s)), bw, bh);
                r.y = Mathf.Round(avoid.PlaceY(r.x, r.y, r.width, r.height, area.y + 4 * s, 2 * s));
                avoid.Reserve(r.x, r.y, r.width, r.height);
                Hud.Box(r, 0.85f);
                Hud.Label(new Rect(r.x + 7 * s, r.y + 4 * s, tw, th), text, st);
            }
        }

        // 숨은 덤불 안내 글: 언어·악기·필요 수·상태가 바뀔 때만 다시 만든다(매 프레임 글 합치기 금지).
        private string hiddenLikeText, hiddenStateText;
        private int hiddenKey = -1;
        private Language hiddenLang;

        /// <summary>
        /// 숨은 덤불 위 안내 칸: 좋아하는 악기(알면 이름, 모르면 ?), 이어 분 토막 칸(채운 수/필요 수),
        /// 지금 할 일("다음 키를 미리 눌러요" / "지금 눌러요!" + 줄어드는 막대). 박 점만 보고는 언제 눌러야
        /// 이어지는지 알 수 없었다(사용자 지적). 이어 불기는 박으로 센다(PhraseStreak.HearAtBeat).
        /// </summary>
        private void DrawHiddenGuide(GameRoot root, Rect area, float s)
        {
            var t = ctrl.HiddenTarget();
            if (t == null) return;
            if (Vector2.Distance(ctrl.Player.transform.position, t.Pos) > (float)HabitatPhraseBook.TargetRange) return;
            bool raised = ctrl.Sound != null && ctrl.Sound.Raised;
            var liked = ctrl.KnownLikedInstrument(t);
            var spec = MonsterCatalog.Get(t.TargetId);
            int need = spec != null ? GearShopRules.RequiredPhrases(root.Save, spec.Grade) : 3;
            var streak = ctrl.ListenStreak;
            bool mine = ctrl.ListenBush == t;
            int count = mine ? streak.Count : 0;
            double beat = raised ? ctrl.Sound.BeatPosition : -1;
            var phase = mine && raised ? streak.PhaseAt(beat) : HiddenListenRules.StreakPhase.None;

            var lang = BrambleSong.Localization.Loc.Current;
            int key = (liked.HasValue ? (int)liked.Value + 1 : 0) * 1000 + need * 10 + (int)phase + (raised ? 5 : 0);
            if (hiddenLikeText == null || key != hiddenKey || lang != hiddenLang)
            {
                hiddenKey = key;
                hiddenLang = lang;
                hiddenLikeText = liked.HasValue
                    ? Hud.Format("hidden.like_known", "좋아하는 악기: {0}", HintText.InstrumentName(liked.Value))
                    : Hud.Text("hidden.like_unknown", "좋아하는 악기: ?");
                hiddenStateText = !raised ? Hud.Format("hidden.state.raise", "[{0}] 악기를 꺼내 가락을 이어 불어요", PlayInput.KeyName("Instrument"))
                    : phase == HiddenListenRules.StreakPhase.Sounding ? Hud.Text("hidden.state.queue", "울리는 동안 다음 키를 미리 눌러요")
                    : phase == HiddenListenRules.StreakPhase.Window ? Hud.Text("hidden.state.now", "지금 눌러요!")
                    : Hud.Format("hidden.state.start", "{0}토막을 끊지 않고 이어 불어요", need);
            }

            var st = Hud.Style(11);
            float pad = 6 * s, lineH = 16 * s, slot = 10 * s, slotGap = 3 * s;
            float slotsW = need * slot + (need - 1) * slotGap;
            float w = Mathf.Ceil(Mathf.Max(Hud.TextWidth(hiddenLikeText, st), Hud.TextWidth(hiddenStateText, st), slotsW) + 1);
            float h = lineH * 2 + (raised ? slot + 4 * s : 0) + (phase == HiddenListenRules.StreakPhase.Window ? 6 * s : 0);
            float bw = w + pad * 2, bh = h + pad * 2 - 2 * s;
            Vector2 top = HabitatController.TopOf(t.Renderer, t.Pos, 1.4f);
            var p = root.View.WorldToGui(new Vector3(top.x, top.y, 0));
            var spot = PromptPlacement.Place(p.x, p.y - bh - 4 * s, p.y + 6 * s, bw, bh,
                area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s);
            // 목동 머리 위 칸(E 키 말풍선 등)을 덮지 않게 비키고, 자기 칸도 적어 뒤에 그리는 덤불 알림 말풍선이 이 안내를 덮지 않게 한다
            // (숨은 라비 안내와 "덤불 속에 라비가 숨어 있어요" 알림이 겹쳐 글이 섞인 지적).
            float gy = avoid.PlaceY(spot.X, spot.Y, bw, bh, area.y + 4 * s, 2 * s);
            var r = new Rect(Mathf.Round(spot.X), Mathf.Round(gy), bw, bh);
            avoid.Reserve(r.x, r.y, r.width, r.height);
            Hud.Box(r, 0.8f);
            float x = r.x + pad, y = r.y + pad - s;
            var tc = st.normal.textColor;
            st.normal.textColor = liked.HasValue ? UiSkin.Good : tc;
            Hud.Label(new Rect(x, y, w, lineH), hiddenLikeText, st);
            st.normal.textColor = tc;
            y += lineH;
            if (raised)
            {
                // 이어 분 토막 칸: 채운 칸 = 이어 분 수.
                for (int i = 0; i < need; i++)
                {
                    var c = new Rect(x + i * (slot + slotGap), y + 2 * s, slot, slot);
                    UiSkin.Fill(new Rect(c.x - s, c.y - s, c.width + 2 * s, c.height + 2 * s), UiSkin.Outline);
                    UiSkin.Fill(c, i < count ? UiSkin.Accent : UiSkin.BarEmpty);
                }
                y += slot + 4 * s;
            }
            if (phase == HiddenListenRules.StreakPhase.Window) st.normal.textColor = UiSkin.Accent;
            else if (phase == HiddenListenRules.StreakPhase.Sounding) st.normal.textColor = UiSkin.Good;
            Hud.Label(new Rect(x, y, w, lineH), hiddenStateText, st);
            st.normal.textColor = tc;
            if (phase == HiddenListenRules.StreakPhase.Window)
            {
                // 남은 틈: 박에 맞춰 줄어든다. 다 줄면 끊긴다.
                float left = (float)streak.WindowLeft01(beat);
                Hud.Bar(new Rect(x, y + lineH + s, w, 3 * s), left, UiSkin.Accent);
            }
        }

        /// <summary>물건 위 특수 알림 말풍선의 글 칸 최대 너비(설계 픽셀). 넘으면 낱말 자리에서 줄을 내린다.</summary>
        public const float NoticeMaxWidth = 210f;

        /// <summary>
        /// 특수 알림(막힌 길·사건·노래 자리)을 그 물건 머리 위 말풍선으로 그린다. 오른쪽 아래 알림 줄은 눈이 멀리 가야 해서
        /// "무거운 바위예요" 같은 중요한 알림을 못 봤다(사용자 지적). 화면 끝이면 안쪽으로 밀고, 위로 넘치면 물건 아래로 옮긴다.
        /// 글 높이는 Hud.TextHeight(그릴 때와 같은 줄 나눔, 결과 기억)로 재서 매 프레임 새 글을 만들지 않는다.
        /// </summary>
        /// <summary>
        /// 도와준 구역(MeetingRules)에서 숨은 라비 덤불 쪽을 가리킨다. 가까이 가면(덤불이 흔들려 보이는 거리) 사라져 그 위 안내를 가리지 않는다.
        /// 왜: "어딘가 덤불이 흔들려요"만으로는 입구에서 40칸 떨어진 덤불을 못 찾고 지나쳤다(사용자 지적 12-26).
        /// </summary>
        private void DrawMeetMarker(GameRoot root, float s)
        {
            var b = ctrl.MarkedBush();
            if (b == null) return;
            Vector2 p = ctrl.Player.transform.position;
            if (Vector2.Distance(p, b.Pos) < HabitatController.RustleRange) return;
            WayMarker.Draw(root.View, s, HabitatController.TopOf(b.Renderer, b.Pos, 1.4f), b.Pos, p,
                b.IsGuest ? Hud.Text("welcome.mark", "초대한 라비") : Hud.Text("habitat.meet.mark", "라비 기척"), 4 * s);
        }

        private void DrawNotices(GameRoot root, Rect area, float s)
        {
            // 목동 몸도 비킬 칸으로 적는다: 아래쪽 물건(흙더미) 알림이 목동을 통째로 덮었다(사용자 지적).
            // 머리 위 끝에서 조금 내려 잡아, 목동 머리 바로 위에 붙는 경고 말풍선은 밀리지 않게 한다.
            if (ctrl.Phase == HabitatPhase.Explore)
            {
                Vector2 headAt = HabitatController.TopOf(ctrl.Player);
                var head = root.View.WorldToGui(headAt);
                var feet = root.View.WorldToGui(ctrl.Player.transform.position);
                avoid.Reserve(feet.x - 10 * s, head.y + 3 * s, 20 * s, feet.y - head.y - 3 * s);
                if (ctrl.Sound != null && ctrl.Sound.Raised)
                {
                    // 악기를 들면 발밑의 가락 키도 비킬 칸이다(알림이 누를 키를 가렸다).
                    float half = PlayKeyFanRules.KeySize / 2 + 2;
                    avoid.Reserve(feet.x - (PlayKeyFanRules.RadiusX + half) * s, feet.y - half * s,
                        2 * (PlayKeyFanRules.RadiusX + half) * s, (PlayKeyFanRules.RadiusY + 2 * half) * s);
                }
            }
            var log = ctrl.Notices;
            float now = ctrl.Elapsed;
            var st = Hud.Style(11);
            var noticeText0 = st.normal.textColor; // 같이 쓰는 글 모양이라 그린 뒤 글 색을 되돌린다
            var c0 = GUI.color;
            for (int i = 0; i < log.Count; i++)
            {
                var n = log.Get(i);
                float a = WorldNoticeLog.Alpha(n, now);
                if (a <= 0 || n.Text == null) continue;
                // 목동에 대한 알림은 띄운 자리에 두고 오지 않고 지금 머리 위에 그린다.
                Vector2 at = n.FollowsPlayer && ctrl.Player != null ? HabitatController.TopOf(ctrl.Player) : new Vector2(n.X, n.Y);
                var p = root.View.WorldToGui(new Vector3(at.x, at.y, 0));
                float tw = Mathf.Ceil(Mathf.Min(Hud.TextWidth(n.Text, st) + 1, NoticeMaxWidth * s));
                float th = Mathf.Ceil(Hud.TextHeight(n.Text, st, tw));
                float bw = tw + 12 * s, bh = th + 8 * s, tail = 3 * s;
                var spot = PromptPlacement.Place(p.x, p.y - bh - tail - s, p.y + tail + 2 * s, bw, bh,
                    area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s);
                // 목동 머리 위 칸(키 말풍선·연주 결과·박자 칸)을 덮지 않게 비킨다(돌 알림이 "E 돌의 노래 듣기"를 가린 지적).
                float ry = avoid.PlaceY(spot.X, spot.Y, bw, bh, area.y + 4 * s, 2 * s);
                bool below = ry != spot.Y ? ry > spot.Y : spot.Below;
                // 위에 자리가 없어 아래로 내려왔으면 물건 자체도 덮지 않게 그 아래까지 내린다(흙더미 위 알림이 흙더미를 덮은 지적).
                if (below)
                {
                    float under = root.View.WorldToGui(new Vector3(at.x, at.y - NoticeObjectHeight, 0)).y + tail + 2 * s;
                    if (ry < under) ry = Mathf.Max(ry, avoid.PlaceY(spot.X, under, bw, bh, under, 2 * s));
                }
                // 위아래로만 비키면 화면 아래 키 띠 밑까지 밀려 나갔다(12-26 일지). 화면 밖이면 옆 빈자리까지 찾는다.
                float rx = spot.X;
                if (!avoid.PlaceInside(ref rx, ref ry, bw, bh, area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s, 2 * s)) continue;
                var r = new Rect(Mathf.Round(rx), Mathf.Round(ry), bw, bh);
                below = r.y > p.y;
                // 먼저 그린 말풍선 자리를 적는다: 같은 자리 근처 알림끼리 겹쳐 쌓이지 않고 위·아래로 비킨다(꼬리 칸 포함).
                avoid.Reserve(r.x, r.y - tail, r.width, r.height + 2 * tail);
                GUI.color = new Color(1, 1, 1, a);
                // 크림 판 + 금빛 테 + 진한 글씨(사용자 12-19 "머리 위 알림은 시안 말풍선으로"). 경고(주황)·특수 보상(금빛)·흔적(초록)은
                // 테 색으로 단순 알림과 구분한다(오른쪽 아래라 놓친 지적).
                var edge = n.Tone == NoticeTone.Warn ? UiSkin.NoticeWarnEdge : n.Tone == NoticeTone.Reward ? UiSkin.NoticeRewardEdge
                    : n.Tone == NoticeTone.Plain ? UiSkin.NoticeEdge : UiSkin.NoticeTrailEdge;
                UiSkin.NoticeBubble(r, s, edge);
                // 꼬리: 어느 물건 알림인지 가리킨다. 위에 있으면 아래로, 아래로 옮겨졌으면 위로.
                float tx = Mathf.Round(Mathf.Clamp(p.x, r.x + 6 * s, r.xMax - 6 * s));
                UiSkin.NoticeTail(r, tx, below, s, edge);
                st.normal.textColor = UiSkin.NoticeText;
                Hud.Label(new Rect(r.x + 6 * s, r.y + 4 * s, tw, th), n.Text, st);
            }
            st.normal.textColor = noticeText0;
            GUI.color = c0;
        }

        /// <summary>얻은 자리(덤불·재료 자리) 위로 "갈대 +2"가 떠오르며 흐려진다. 글은 얻을 때 한 번 만든 것을 그대로 쓴다.</summary>
        private void DrawGains(GameRoot root, Rect area, float s)
        {
            var gains = ctrl.Gains;
            float now = ctrl.Elapsed;
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var tc = st.normal.textColor;
            var c0 = GUI.color;
            for (int i = 0; i < gains.Count; i++)
            {
                var g = gains.Get(i);
                float a = GainPopupLog.Alpha(g.At, now);
                if (a <= 0 || g.Text == null) continue;
                var p = root.View.WorldToGui(new Vector3(g.X, g.Y + 1.2f + GainPopupLog.Rise(g.At, now), 0));
                float w = Hud.TextWidth(g.Text, st) + 12 * s, h = 18 * s;
                var r = new Rect(Mathf.Round(p.x - w / 2), Mathf.Round(p.y - h), w, h);
                if (!area.Overlaps(r)) continue;
                // 떠 있는 말풍선·고정 칸과 겹치면 그 위 빈자리로 올리고, 자기 칸도 적어 다음 알림끼리 쌓이지 않게 한다.
                r.y = Mathf.Round(avoid.PlaceY(r.x, r.y, r.width, r.height, area.y + 4 * s, 2 * s));
                avoid.Reserve(r.x, r.y, r.width, r.height);
                GUI.color = new Color(1, 1, 1, a);
                Hud.PlainBox(r, 0.75f);
                st.normal.textColor = UiSkin.Good;
                Hud.Label(r, g.Text, st);
            }
            st.normal.textColor = tc;
            GUI.color = c0;
        }

        /// <summary>
        /// 가이드 리듬 박 점 네 개(마디 첫 박은 조금 크게). 지금 박이 밝게 켜졌다 흐려지고, 지금 누르면 토막이 시작될 박에
        /// 작은 삼각 표시가 붙는다(반 박에 맞춰 시작하므로 "언제 울리는지"가 보이게). 아래 y를 돌려준다.
        /// </summary>
        private float DrawBeatGuide(float cx, float y, Rect area, float s)
        {
            double pos = ctrl.Sound.BeatPosition;
            if (pos < -0.5) return y;
            // 화면 아래에 고정되어 눈에서 멀어진 만큼 점을 키운다(머리 위일 때 7·9).
            float dot = 9 * s, gap = 12 * s;
            float w = BeatGuideRules.BeatsPerBar * dot + (BeatGuideRules.BeatsPerBar - 1) * gap;
            float x = Mathf.Clamp(cx - w / 2, area.x + 4 * s, area.xMax - w - 4 * s);
            y -= dot + 8 * s;
            long beat = (long)System.Math.Floor(pos);
            int cur = pos < 0 ? -1 : BeatGuideRules.BeatInBar(beat);
            float glow = 1f - (float)BeatGuideRules.Phase(pos);
            double start = ctrl.Sound.NextStartBeat;
            long startBeat = (long)System.Math.Floor(start + 1e-6);
            // 시작 박이 이번 마디 안이면 그 박 자리에, 반 박이면 두 점 사이에 표시한다.
            double startInBar = BeatGuideRules.BeatInBar(startBeat) + (start - startBeat);
            bool startThisBar = startBeat - beat < BeatGuideRules.BeatsPerBar - (cur < 0 ? 0 : cur);
            Hud.PlainBox(new Rect(x - 5 * s, y - 3 * s, w + 10 * s, dot + 6 * s), 0.7f);
            for (int i = 0; i < BeatGuideRules.BeatsPerBar; i++)
            {
                float size = i == 0 ? dot : dot - 2 * s;
                var r = new Rect(x + i * (dot + gap) + (dot - size) / 2, y + (dot - size) / 2, size, size);
                var col = i == cur ? Color.Lerp(UiSkin.Line, UiSkin.Accent, 0.35f + 0.65f * glow) : UiSkin.Line;
                UiSkin.Fill(r, col);
            }
            if (startThisBar && pos >= 0)
            {
                float sx = x + (float)startInBar * (dot + gap) + dot / 2;
                for (int i = 0; i < 3; i++)
                    UiSkin.Fill(new Rect(sx - (3 - i) * s, y + dot + 1 * s + i * s, (6 - 2 * i) * s, s), UiSkin.Good);
            }
            return y - 4 * s;
        }

        /// <summary>
        /// 동료와 합주: 막힌 자리 위의 칸 하나에 할 일(제목), 누를 키, 맞힌 수, 틀린 칸을 모두 보여 준다. 다른 말풍선·결과 줄은 띄우지 않는다.
        /// 초록 = 맞힘, 빨강 = 틀림(누른 키), 금빛 칸 = 동료가 지금 부르는 가락, 금빛 테 = 다음에 누를 키.
        /// </summary>
        private void DrawDuet(GameRoot root, Rect area, float s)
        {
            var g = ctrl.DuetGate;
            if (g == null || ctrl.DuetCall == null) return;
            var p = root.View.WorldToGui(new Vector3(g.Pos.x, g.Pos.y + 2.4f, 0));
            int n = ctrl.DuetCall.Length;
            bool wrong = ctrl.DuetWrongIndex >= 0;
            string title = wrong ? Hud.Text("gate.duet.restart", "가락이 달라요. 처음부터 눌러요") : ctrl.DuetTitle;
            var titleStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            float cell = 26 * s, gap = 6 * s, pad = 6 * s, head = 18 * s;
            float cellsW = cell * n + gap * (n - 1);
            float w = Mathf.Max(cellsW, Hud.TextWidth(title, titleStyle) + 8 * s) + pad * 2, h = pad + head + cell + pad;
            float bx = Mathf.Clamp(p.x - w / 2, area.x + 4 * s, area.xMax - w - 4 * s), by = Mathf.Clamp(p.y - h, area.y + 4 * s, area.yMax - 34 * s - h);
            avoid.PlaceInside(ref bx, ref by, w, h, area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s, 2 * s);
            var box = new Rect(Mathf.Round(bx), Mathf.Round(by), w, h);
            avoid.Reserve(box.x, box.y, box.width, box.height);
            Hud.Box(box, 0.85f);
            Hud.Label(new Rect(box.x, box.y + pad - 2 * s, box.width, head), title, titleStyle);
            float x0 = box.x + (box.width - cellsW) / 2;
            int singing = ctrl.DuetSinging;
            var st = Hud.Style(12, TextAnchor.MiddleCenter, true);
            var tc = st.normal.textColor;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (cell + gap), box.y + pad + head, cell, cell);
                bool bad = wrong && i == ctrl.DuetWrongIndex;
                var c = i < ctrl.DuetAnswered ? HabitatEvents.StoneCellGood : bad ? HabitatEvents.StoneCellWrong
                    : i == singing ? HabitatEvents.StoneCellSinging : HabitatEvents.StoneCellWaiting;
                if (i == ctrl.DuetAnswered) Hud.Fill(new Rect(r.x - 2 * s, r.y - 2 * s, r.width + 4 * s, r.height + 4 * s), UiSkin.Accent);
                Hud.Fill(r, c);
                // 밝은 칸 위에는 어두운 글씨, 어두운 칸 위에는 흰 글씨(노란 바탕 흰 글씨가 안 보인다는 지적).
                st.normal.textColor = c.grayscale > 0.45f ? HabitatEvents.StoneKeyDark : UiSkin.TextOnDark;
                Hud.Label(r, HabitatEvents.PhraseKeyLabel(ctrl.DuetCall[i]), st);
            }
            st.normal.textColor = tc;
        }

        /// <summary>범위 원 점 색: 금빛. 반투명이면 금빛 섞인 잔디에 묻혀서 거의 불투명하게 둔다.</summary>
        private static readonly Color RingDot = new Color(UiSkin.Accent.r, UiSkin.Accent.g, UiSkin.Accent.b, 0.95f);

        private readonly PlayWave playWave = new PlayWave();

        /// <summary>물결 스위치를 껐을 때의 옛 범위 표시(점선 원).</summary>
        private void DrawRangeDots(Rect area, Vector2 c, float rr, float bottom, float s)
        {
            float dot = Mathf.Max(2, Mathf.Round(2f * s));
            int dots = PlayKeyFanRules.RingDotsFor(rr / s);
            for (int k = 0; k < dots; k++)
            {
                PlayKeyFanRules.RingDir(k, dots, out var ux, out var uy);
                float x = Mathf.Round(c.x + ux * rr - dot / 2), y = Mathf.Round(c.y + uy * rr - dot / 2);
                if (x < area.x || x > area.xMax || y < area.y || y > bottom) continue;
                // 어두운 테 + 밝은 점: 밝은 잔디에서도 밤에도 보인다(인식 범위 원과 같은 방식).
                UiSkin.Fill(new Rect(x - s, y - s, dot + 2 * s, dot + 2 * s), FierceRingEdge);
                UiSkin.Fill(new Rect(x, y, dot, dot), RingDot);
            }
        }

        /// <summary>
        /// 악기를 들면 목동 발밑에 가락 키 네 칸을 부채꼴로 놓고(승인 시안 3번, 키 글자만), 가락이 들리는 범위(HearRange)를 퍼지는 물결로 보여 준다.
        /// 왜: 아래 키 띠만 있으면 연주할 때 눈이 캐릭터에서 멀어졌다(사용자 지적). 아래 키 띠는 이름과 함께 그대로 둔다.
        /// 원은 실제 판정(Vector2.Distance ≤ HearRange)과 같은 둥근 원이다. 납작하게 그리면 범위를 잘못 읽는다.
        /// </summary>
        private void DrawPlayKeyFan(GameRoot root, Rect area, float s)
        {
            if (!PlayKeyFanRules.Enabled || ctrl.Sound == null || !ctrl.Sound.Raised) return;
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.MouseDown) return;
            Vector3 feet = ctrl.Player.transform.position;
            var c = root.View.WorldToGui(feet);
            float bottom = area.yMax - 34 * s; // 아래 키 띠 위까지만
            bool phrases = ctrl.PhrasesUseful;

            if (Event.current.type == EventType.Repaint)
            {
                float range = phrases ? (float)ctrl.PlayRingRange : ctrl.CallRange;
                // 지나가는 무리는 덤불보다 멀리서도 듣는다. 물결도 그만큼 퍼져야 "닿지 않는데 멈췄다"로 보이지 않는다.
                if (phrases && ctrl.Events != null && ctrl.Events.LurableHerdDistance(feet) <= HabitatEventRules.LureRange) range = Mathf.Max(range, (float)HabitatEventRules.LureRange);
                float rr = root.View.WorldToGui(feet + new Vector3(range, 0, 0)).x - c.x;
                bool sounding = phrases ? ctrl.Sound.PhraseSounding : ctrl.Call != null && ctrl.Call.Blowing;
                if (PlayWaveRules.Enabled) playWave.Draw(area, bottom, c, rr, sounding, ctrl.Elapsed);
                else DrawRangeDots(area, c, rr, bottom, s);
            }

            if (!phrases)
            {
                callHud.DrawHoldKey(ctrl, root, area, s);
                return;
            }

            const int count = 4;
            PlayKeyFanRules.FitShift(c.x, c.y, s, count, area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, bottom, out var sx, out var sy);
            float size = PlayKeyFanRules.KeySize * s;
            var keyStyle = Hud.Style(11, TextAnchor.MiddleCenter, true);
            var kinds = GestureCalmHud.KindColors;
            bool fireflies = ctrl.Events != null && ctrl.Events.FireflyNear(feet);
            bool herd = ctrl.Events != null && ctrl.Events.HerdListening(feet);
            for (int i = 0; i < count; i++)
            {
                PlayKeyFanRules.KeyCenter(i, count, out var dx, out var dy);
                var r = new Rect(Mathf.Round(c.x + sx + dx * s - size / 2), Mathf.Round(c.y + sy + dy * s - size / 2), size, size);
                var kind = (PhraseKind)i;
                // 마우스로 눌러도 분다(아래 키 띠와 같은 행동).
                bool hover = Hud.ClickArea(r, ClickAction.Note0 + i);
                if (Event.current.type != EventType.Repaint) continue;
                bool justPlayed = ctrl.Sound.LastPhrase == kind && ctrl.Elapsed - ctrl.Sound.LastAt < 0.25f;
                UiSkin.Fill(new Rect(r.x - s, r.y - s, r.width + 2 * s, r.height + 2 * s), justPlayed || hover ? UiSkin.Accent : UiSkin.Outline);
                // 반딧불에게 이미 들려준 가락은 칸을 회색으로 가라앉혀, 색이 남은 키만 누르면 되게 한다.
                // 무리도 같다: 이미 들려준 가락은 하트가 안 차니 가라앉히고, 좋아하는 가락을 찾았으면 그 키는 밝게 두고 금빛 표시를 단다.
                bool herdFavorite = herd && ctrl.Events.HerdFavoriteFound(kind);
                bool heard = fireflies && ctrl.Events.FireflyHeard(kind) || herd && !herdFavorite && ctrl.Events.HerdHeard(kind);
                UiSkin.Fill(r, heard ? UiSkin.KeyShade : i < kinds.Length ? kinds[i] : UiSkin.NoteFill);
                UiSkin.Fill(new Rect(r.x, r.yMax - 2 * s, r.width, 2 * s), UiSkin.KeyShade); // 키 판처럼 아래 두께
                if (herdFavorite || !herd && ctrl.BushFavoriteKnown && kind == ctrl.BushFavorite)
                {
                    // 오늘 덤불이 좋아하는 가락을 알아냈으면 그 키 위에 금빛 표시(사용자: 알아낸 가락은 표시해 달라).
                    float m = 5 * s;
                    UiSkin.Fill(new Rect(r.center.x - m / 2 - s, r.y - m - 2 * s, m + 2 * s, m + 2 * s), UiSkin.Outline);
                    UiSkin.Fill(new Rect(r.center.x - m / 2, r.y - m - s, m, m), UiSkin.Accent);
                }
                // 색 칸은 밝은 색이라 어두운 글씨(작업 규칙 10번 UI)
                UiSkin.Label(new Rect(r.x, r.y - s, r.width, r.height), HabitatEvents.PhraseKeyLabel(kind), keyStyle, UiSkin.KeyText);
            }
        }

        private void DrawKeys(Rect area, float s)
        {
            float y = area.yMax - 26 * s;
            // 조작 안내는 화면 아래 어두운 띠 위에 (풀밭 그림과 섞이지 않게)
            UiSkin.Strip(new Rect(area.x, y - 5 * s, area.width, area.yMax - y + 5 * s), s);
            float x = area.x + 8 * s;
            if (ctrl.Sound != null && ctrl.Sound.Raised)
            {
                // 연주 자세: 토막 네 칸(누르면 분다), 악기 바꾸기, 넣기. 방금 분 토막 칸 밑에 짧은 밑줄.
                bool phrases = ctrl.PhrasesUseful;
                if (!phrases) x = Hud.KeyCap(x, y, PlayInput.KeyName("Cheer"), BrambleSong.Settings.GameSettings.CallToggle ? Hud.Text("key.call_toggle", "켜기·끄기: 라비 부르기") : Hud.Text("key.call", "누르고 있기: 라비 부르기"), ClickAction.Call);
                for (int i = 0; phrases && i < 4; i++)
                {
                    var kind = (PhraseKind)i;
                    float x0 = x;
                    x = Hud.KeyCap(x, y, HabitatEvents.PhraseKeyLabel(kind), HabitatController.PhraseName(kind), ClickAction.Note0 + i);
                    if (ctrl.Sound.LastPhrase == kind && ctrl.Elapsed - ctrl.Sound.LastAt < 0.8f)
                        Hud.Fill(new Rect(x0, y + 21 * s, x - x0 - 10 * s, 2 * s), new Color(0.62f, 0.86f, 0.78f));
                }
                x = Hud.KeyCap(x, y, PlayInput.KeyName("SwitchInstrument"), ctrl.Call != null ? HabitatController.SoundName(ctrl.Sound.Instrument, ctrl.SoundVersion) : HintText.InstrumentName(ctrl.Sound.Instrument), ClickAction.SwitchInstrument);
                if (!phrases && ctrl.CanPickTune) x = Hud.KeyCap(x, y, PlayInput.KeyName("CallSong"), Hud.Text(ctrl.CallTune.NameKey, ctrl.CallTune.Id), ClickAction.CallSong);
                Hud.KeyCap(x, y, PlayInput.KeyName("Instrument"), Hud.Text("key.lower", "넣기"), ClickAction.Instrument);
                return;
            }
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Move"), Hud.Text("key.move", "이동"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Sneak"), Hud.Text("key.sneak", "살금살금"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), Hud.Text("key.inspect", "살피기·줍기"), ClickAction.Interact);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Instrument"), Hud.Text("key.play", "악기 꺼내기"), ClickAction.Instrument);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Map"), Hud.Text("habitat.key.map", "지도"), ClickAction.Map);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Party"), Hud.Text("habitat.key.party", "동료"), ClickAction.Party);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Dex"), Hud.Text("map.key.dex", "도감"), ClickAction.Dex);
            if (StoryJournalRules.Enabled) x = Hud.KeyCap(x, y, PlayInput.KeyName("Journal"), Hud.Text("journal.key", "수첩"), ClickAction.Journal);
            if (ctrl.Fierce != null && ctrl.Fierce.Aware && !ctrl.Fierce.Tired && !ctrl.Fierce.Tamed)
            {
                string cheer;
                if (ctrl.CheerCooldownLeft > 0)
                {
                    // {0:0}과 같은 반올림(정수 초)이 바뀔 때만 새로 만든다
                    int sec = Mathf.RoundToInt((float)ctrl.CheerCooldownLeft);
                    var lang = BrambleSong.Localization.Loc.Current;
                    if (cheerWaitText == null || sec != cheerWaitSeconds || lang != cheerWaitLang)
                    {
                        cheerWaitSeconds = sec;
                        cheerWaitLang = lang;
                        cheerWaitText = Hud.Format("key.cheer_wait", "응원 ({0:0}초)", sec);
                    }
                    cheer = cheerWaitText;
                }
                else cheer = Hud.Text("key.cheer", "응원");
                x = Hud.KeyCap(x, y, PlayInput.KeyName("Cheer"), cheer, ClickAction.Cheer);
            }
            if (ctrl.CanGoHomeNow) HomeButton.DrawInStrip(area, s, x);
        }

        // 지도 판 위 줄 글: 시간대·지역이 바뀔 때만 다시 만든다.
        private string mapHereText;
        private int mapHereKey = -1;
        private BrambleSong.Logic.Language mapHereLang;

        /// <summary>서식지에서 연 지도: 어두운 바탕 + 위 줄(지금 시간대·지역) + 지도 판 + 아래 키 띠.</summary>
        private readonly CompanionInfoWindow partyWindow = new CompanionInfoWindow();
        private int partyBuilt = -1;

        private static readonly Color MapBack = new Color(0.08f, 0.11f, 0.09f, 1f); // 지도·도감 뒤 어두운 바탕

        private void DrawMapOverlay(GameRoot root, Rect area, float s)
        {
            Hud.Fill(area, MapBack);
            var save = root.Save;
            int key = (int)ctrl.Time * 1000 + (int)ctrl.Habitat.Id * 10 + ctrl.Habitat.Zone;
            if (mapHereText == null || key != mapHereKey || mapHereLang != BrambleSong.Localization.Loc.Current)
            {
                mapHereKey = key;
                mapHereLang = BrambleSong.Localization.Loc.Current;
                mapHereText = Hud.Format("map.slot_here", "지금은 {0} · {1}에 있어요", HintText.TimeName(ctrl.Time), ctrl.ZoneName);
            }
            UiSkin.Label(new Rect(area.x + 16 * s, area.y + 14 * s, area.width - 32 * s, 18 * s), mapHereText, Hud.Style(11), UiSkin.TextOnDark);
            DexPanel.DrawOpenButton(area.xMax - 16 * s, area.y + 4 * s, s);
            var content = new Rect(area.x + 16 * s, area.y + 40 * s, area.width - 32 * s, area.yMax - 37 * s - (area.y + 40 * s));
            ctrl.MapPanel.Draw(content, s, save, root.Day.NextSlot, ctrl.Time, ShepherdLevelRules.Level(save), null);
            float y = area.yMax - 26 * s;
            UiSkin.Strip(new Rect(area.x, y - 5 * s, area.width, area.yMax - y + 5 * s), s);
            float x = area.x + 16 * s;
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Play"), Hud.Text("map.key.theme", "테마"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Move"), Hud.Text("map.key.region", "지역"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"),
                ctrl.MapPanel.StaySlot(root.Day.NextSlot) >= 0 ? Hud.Text("map.region.stay_go", "시간 보내기") : Hud.Text("map.key.go", "가기"), ClickAction.Interact);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Dex"), Hud.Text("map.key.dex", "도감"), ClickAction.Dex);
            Hud.KeyCap(x, y, PlayInput.KeyName("Map"), Hud.Text("map.key.close", "지도 닫기"), ClickAction.Map);
        }
    }
}
