// 역할: 지금 화면과 입력을 보고 튜토리얼 단계를 넘기고, 화면 위쪽에 짧은 안내(키 그림 칸 + 글 + 진행 막대)를 그린다.
//       설명 카드가 필요한 단계면 카드 화면(TutorialCardScreen)을 띄운다 (그동안 게임이 멈춘다).
// 붙이는 곳: 직접 붙이지 않는다. Play를 누르면 스스로 하나 만들어진다 (RuntimeInitializeOnLoadMethod).
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Guide
{
    public sealed class TutorialDirector : MonoBehaviour
    {
        private TutorialScreen lastScreen = TutorialScreen.Other;
        private TutorialPrompt shown;
        private string hintText, hintKey;
        private bool dirty = true;
        private readonly GUIContent measureContent = new GUIContent();
        private string measuredText;
        private float measuredScale; private int measuredWidth;

        // 지금 화면에 그린 안내 상자의 아래 끝(GUI 픽셀)과 그린 프레임. 위 가운데에 붙는 다른 칸(노래하는 돌 가락 칸)이
        // 안내 상자 아래로 비켜 그리려고 읽는다(Shift 살금살금 안내가 돌 가락 칸을 덮은 버그).
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float hintBottomGui = -1;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int hintBottomFrame = -10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            hintBottomGui = -1;
            hintBottomFrame = -10;
        }

        /// <summary>
        /// 화면 위쪽 안내 상자의 아래 끝(GUI 픽셀). 이번·지난 프레임에 그린 상자가 없으면 -1.
        /// 지난 프레임 값도 받는 이유: OnGUI 순서(튜토리얼은 HUD보다 앞에 그려진다)에 따라 이번 프레임 값이 아직 없을 수 있다.
        /// </summary>
        public static float HintBottomGui
        {
            get { return Time.frameCount - hintBottomFrame <= 1 ? hintBottomGui : -1; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("TutorialDirector");
            DontDestroyOnLoad(go);
            go.AddComponent<TutorialDirector>();
        }

        private void Start()
        {
            Tutorial.Changed += MarkDirty;
            Loc.LanguageChanged += MarkDirty;
            GameInput.BindingsChanged += MarkDirty;
            GameSettings.Changed += OnSettingsChanged;
        }

        private void OnDestroy()
        {
            Tutorial.Changed -= MarkDirty;
            Loc.LanguageChanged -= MarkDirty;
            GameInput.BindingsChanged -= MarkDirty;
            GameSettings.Changed -= OnSettingsChanged;
        }

        private void MarkDirty()
        {
            dirty = true;
        }

        private void OnSettingsChanged()
        {
            // 옵션에서 튜토리얼을 끄면 남은 단계를 건너뛴다. 다시 켜도 이미 지나간 단계는 돌아오지 않는다 (한 번 카드는 계속 뜬다).
            if (!Tutorial.Enabled && !Tutorial.Flow.IsDone) Tutorial.SkipAll();
            dirty = true;
        }

        private static TutorialScreen CurrentScreen()
        {
            var root = GameRoot.Instance;
            if (root == null) return TutorialScreen.Other;
            switch (root.Current)
            {
                case GameScreen.Village: return TutorialScreen.Village;
                case GameScreen.Map: return TutorialScreen.Map;
                case GameScreen.Habitat: return TutorialScreen.Habitat;
                default: return TutorialScreen.Other;
            }
        }

        /// <summary>메뉴·타이틀·포커스로 멈춘 동안에는 튜토리얼도 쉰다. 튜토리얼 카드로 멈춘 것은 예외.</summary>
        private static bool BlockedByOtherPause()
        {
            return PauseService.Has(PauseReason.Title) || PauseService.Has(PauseReason.Menu) || PauseService.Has(PauseReason.FocusLost);
        }

        private void Update()
        {
            if (BlockedByOtherPause()) return;
            var flow = Tutorial.Flow;
            var screen = CurrentScreen();
            // 돌의 노래를 아직 못 배웠는지(튜토리얼 판만). 값 하나 읽기라 매 프레임 해도 할당이 없다.
            var rootNow = GameRoot.Instance;
            flow.StonePending = rootNow != null && HabitatUnlockRules.StoneSongPending(rootNow.Save);
            if (screen != lastScreen)
            {
                lastScreen = screen;
                if (Tutorial.Enabled && flow.OnScreen(screen)) Tutorial.Store();
                if (Tutorial.Enabled && rootNow != null && flow.UpdateGuide(screen, rootNow.Save)) Tutorial.Store();
                // 첫 테이밍 뒤 마을에 오면 한 번: 첫 라비는 동료로 함께 다니고, 다음부터는 목장/동료를 묻는다고 알린다(사용자 12-17).
                // 화면이 바뀔 때만 보므로 매 프레임 일이 없다.
                var save = GameRoot.Instance != null ? GameRoot.Instance.Save : null;
                if (screen == TutorialScreen.Village && save != null && save.Ranch.Count > 0) Tutorial.ReportCompanion(save);
                // 오늘의 노래 도움말: 이 카드가 생기기 전에 악보를 만든 저장도 마을에 오면 한 번 본다(이미 봤으면 아무 일 없다).
                if (screen == TutorialScreen.Village && TodaySongRules.Available(save)) Tutorial.Report(TutorialSignal.ScoreReady);
            }

            // 마을 건물 창을 처음 연 것(마을 첫 카드·건물별 도움말)은 VillageScreen이 연 창을 보고 직접 알린다(VillagePanel.HelpSignal).

            if (Tutorial.Enabled && screen == TutorialScreen.Habitat && !PauseService.IsPaused)
            {
                bool moving = GameInput.Move.ReadValue<Vector2>().sqrMagnitude > 0.1f;
                bool sneaking = GameInput.Sneak.IsPressed();
                float before = flow.Meter01;
                if (flow.Tick(Time.deltaTime, moving, sneaking)) Tutorial.Store();
                else if (flow.Meter01 != before) shown.Progress = -2f; // 진행 막대만 새로 (글은 그대로)
            }

            // 목동 레벨 도움말: 경험치를 얻은 뒤 마을이 조용할 때 한 번(이미 봤으면 비트 하나 확인으로 끝난다).
            if (rootNow != null && rootNow.Save != null)
            {
                bool calm = screen == TutorialScreen.Village && !PauseService.IsPaused && !BrambleSong.Village.VillageScreen.IsPanelOpen
                    && (UiRoot.Instance == null || UiRoot.Instance.Top == null);
                if (flow.TickLevelCard(Time.unscaledDeltaTime, calm, rootNow.Save.ShepherdExp)) Tutorial.Store();
            }

            // 꺼진 상태에서도 한 번 카드(사나운 괴물 등 안전 안내)는 보인다. 순서 안내(첫 환영 카드 포함)는 숨긴다.
            var prompt = flow.Current(screen, Tutorial.Enabled);
            if (prompt.Kind == PromptKind.None && Tutorial.Enabled && flow.GuideRunning && rootNow != null) prompt = GuidePrompt(flow, screen, rootNow);

            // 다른 창이 하나라도 떠 있으면 카드는 그 창이 닫힌 뒤에 띄운다. 창 이름을 하나씩 적어 막던 때는
            // 도입이 새 그림 장면(StoryFilmScreen)으로 바뀐 뒤 빠져서, 환영 카드가 도입을 바로 덮었다.
            if (UiRoot.Instance != null && TutorialFlow.CardMayOpen(prompt, UiRoot.Instance.Top != null))
            {
                UiAudio.Play(UiSfx.TutorialStep);
                UiRoot.Instance.Push(new TutorialCardScreen(prompt));
            }

            if (dirty || prompt.TextKey != shown.TextKey || prompt.Kind != shown.Kind)
            {
                if (shown.Kind == PromptKind.Hint && prompt.TextKey != shown.TextKey && prompt.Kind != PromptKind.None) UiAudio.Play(UiSfx.TutorialStep);
                dirty = false;
                // 부르기를 "한 번 눌러 켜고 끄기"로 바꿔 두었으면 안내도 그 방식으로 적는다.
                string textKey = prompt.TextKey == "tutorial.call" && GameSettings.CallToggle ? "tutorial.call_toggle" : prompt.TextKey;
                hintText = textKey != null ? Loc.Get(textKey) : string.Empty;
                // 악기 바꾸기 안내는 지금 설정된 키를 글에 넣는다(키를 글에 직접 적지 않는다, 작업 규칙 10번). 바뀔 때만 만든다.
                if (prompt.TextKey == "tutorial.probe" || prompt.TextKey == "tutorial.call") hintText = string.Format(hintText, KeyFor("SwitchInstrument"));
                if (prompt.TextKey == "guide.ranch") hintText = string.Format(hintText, KeyFor("Ranch"));
                if (prompt.TextKey == "guide.rest") hintText = string.Format(hintText, KeyFor("Cabin"));
                if (prompt.TextKey == "guide.workshop_gather" && rootNow != null) hintText = string.Format(hintText, MissingText(rootNow.Save));
                hintKey = KeyFor(prompt.KeyAction);
            }
            shown = prompt;
        }

        // 마을 안내의 모자란 재료 글을 다시 만들지 보는 값(재료·멜이 바뀔 때만 글을 새로 만든다, 매 프레임 글 합치기 금지).
        private int guideStamp;

        /// <summary>마을로 돌아온 뒤 안내(VillageGuideRules)를 순서 안내와 같은 칸에 띄운다. 리듬 놀이 중에는 쉰다.</summary>
        private TutorialPrompt GuidePrompt(TutorialFlow flow, TutorialScreen screen, GameRoot root)
        {
            bool habitat = screen == TutorialScreen.Habitat;
            if (!habitat && screen != TutorialScreen.Village) return default(TutorialPrompt);
            // 건물 창·아침 소식이 떠 있으면 쉰다: 아래쪽 자리가 창 안의 단추(목장 "일 맡기기"의 짓기)를 덮는다. 창은 그 안의 설명으로 충분하다.
            if (!habitat && BrambleSong.Village.VillageScreen.IsPanelOpen) return default(TutorialPrompt);
            if (habitat && BrambleSong.Audio.AudioService.InCalmFocus) return default(TutorialPrompt);
            var step = flow.GuideStep(root.Save);
            string key = VillageGuideRules.TextKey(step, root.Day.IsOver, habitat);
            if (key == null || (key == VillageGuideRules.RestKey && DuskPromiseRules.HoldsRestHint(root.Save, root.Day.NextSlot))) return default(TutorialPrompt);
            if (step == VillageGuideStep.WorkshopGather)
            {
                var cost = BuildingRules.CostToReach(BuildingId.Workshop, 1);
                int stamp = root.Save.Coins;
                foreach (var m in cost.Materials) stamp = stamp * 31 + root.Save.MaterialCount(m.Kind);
                if (stamp != guideStamp) { guideStamp = stamp; dirty = true; }
            }
            return new TutorialPrompt { Kind = PromptKind.Hint, TextKey = key, Screen = screen, Progress = -1f };
        }

        /// <summary>공방 값 가운데 아직 모자란 것만 "나무 2/3 · 멜 12/15"처럼 적는다.</summary>
        private static string MissingText(SaveData save)
        {
            var cost = BuildingRules.CostToReach(BuildingId.Workshop, 1);
            string text = "";
            foreach (var m in cost.Materials)
                if (save.MaterialCount(m.Kind) < m.Amount) text += (text.Length > 0 ? " · " : "") + HintText.MaterialName(m.Kind) + " " + save.MaterialCount(m.Kind) + "/" + m.Amount;
            if (save.Coins < cost.Coins) text += (text.Length > 0 ? " · " : "") + Loc.Get("village.coins") + " " + save.Coins + "/" + cost.Coins;
            return text;
        }

        /// <summary>안내에 넣을 지금 설정된 키 이름 (작업 규칙 10번).</summary>
        public static string KeyFor(string action)
        {
            switch (action)
            {
                case "Move": return GameInput.KeyLabel(GameInput.Move);
                case "Sneak": return GameInput.KeyLabel(GameInput.Sneak);
                case "Interact": return GameInput.KeyLabel(GameInput.Interact);
                case "Cheer": return GameInput.KeyLabel(GameInput.Cheer);
                case "SwitchInstrument": return GameInput.KeyLabel(GameInput.SwitchInstrument);
                case "CallSong": return GameInput.KeyLabel(GameInput.CallSong);
                case "Instrument": return GameInput.KeyLabel(GameInput.Instrument);
                case "Play": return GameInput.PlayKeysLabel;
                case "Rhythm": return GameInput.RhythmKeysLabel;
                case "Map": return GameInput.KeyLabel(GameInput.Map);
                case "Dex": return GameInput.KeyLabel(GameInput.Dex);
                case "Party": return GameInput.KeyLabel(GameInput.Party);
                case "GoHome": return GameInput.KeyLabel(GameInput.GoHome);
                case "Ranch": return GameInput.KeyLabel(GameInput.Ranch);
                case "Stage": return GameInput.KeyLabel(GameInput.Stage);
                case "Cabin": return GameInput.KeyLabel(GameInput.Cabin);
                default: return null;
            }
        }

        private void OnGUI()
        {
            // 순서는 모든 이벤트(Layout 포함)에서 return보다 먼저 정한다 (GuiOrder 설명 참고).
            GUI.depth = GuiOrder.TutorialHint; // 놀이 HUD보다 앞, 메뉴보다 뒤
            if (Event.current.type != EventType.Repaint) return;
            if (shown.Kind != PromptKind.Hint || BlockedByOtherPause() || string.IsNullOrEmpty(hintText)) return;
            DrawHint();
        }

        /// <summary>
        /// 안내 상자의 최대 너비(논리 픽셀). 서식지 위쪽의 왼쪽 상자(x 8~238)와 오른쪽 경계 막대(오른쪽 끝 228)를 피하려면
        /// 960 논리 폭에서 가운데 480 정도가 안전하다. 길면 글이 잘리므로 번역은 이 안에 들어가게 짧게 쓴다.
        /// </summary>
        private const int MaxHintWidth = 480;
        /// <summary>
        /// 오른쪽 위 안내 칸 최대 너비(논리 픽셀)와 머리 띠 높이. 위 가운데 안내가 캐릭터·사건 칸을 계속 가린다는 지적으로
        /// 서식지·마을에서는 오른쪽 위에 "튜토리얼" 띠를 단 좁은 칸으로 두고, 긴 글은 낱말 자리에서 여러 줄로 접는다(사용자 승인 시안).
        /// </summary>
        private const int CornerHintWidth = 250, CornerHeaderH = 16;
        // 머리 띠 글(언어가 바뀔 때만 다시 만든다)
        private string badgeText, stepText;
        private int badgeStage = -1;
        private Language badgeLang = (Language)(-1);

        /// <summary>오른쪽 위 칸으로 그리는 화면인지. 지도·건물 창이 열린 마을은 예전 자리.</summary>
        private static bool UseCorner(TutorialScreen screen)
        {
            if (screen == TutorialScreen.Habitat) return true;
            return screen == TutorialScreen.Village && !BrambleSong.Village.VillageScreen.IsPanelOpen;
        }

        /// <summary>
        /// 화면마다 HUD와 겹치지 않는 안내 자리 (작업 규칙 10번 UI: 화면 글자는 서로 겹치지 않는다).
        /// - 서식지: 위쪽 왼쪽·오른쪽 상자(y 8~54) 아래, 달래기 판(아래 가운데)과 먼 위쪽 가운데.
        /// - 마을: 위쪽 줄(y 6~28)과 알림(y 36~58) 아래. 건물 창이 열리면 창이 가운데를 덮으므로 아래쪽(알림 줄 위).
        /// - 지도: 오른쪽 위(정보 줄 오른쪽 빈자리, 잠긴 곳 알림 칸 바로 아래). 아래쪽에 두면 "바로 가기" 칸의 E 키를 덮어
        ///   처음 하는 사람이 무엇을 누를지 못 봤다.
        /// 왜 viewTop·viewBottom: 마을·서식지·지도 HUD는 세계 그림(LowResView.ScreenRect) 기준으로 그린다. 창 크기가 480×270의 정수배가
        /// 아니면 그림 위아래에 검은 띠가 생겨 그림이 아래로 내려온다. 화면 맨 위 기준으로 놓으면 마을 알림과 겹쳤다(2026-12-14 테스트).
        /// </summary>
        private static int HintY(TutorialScreen screen, int viewTop, int viewBottom, int boxH)
        {
            switch (screen)
            {
                case TutorialScreen.Village:
                    return BrambleSong.Village.VillageScreen.IsPanelOpen ? viewBottom - 34 - 6 - boxH : viewTop + 62;
                case TutorialScreen.Map:
                    return viewTop + 38;
                default:
                    return viewTop + 60;
            }
        }

        // 빈자리 찾기 결과(판 자리·글·배율이 같으면 다시 찾지 않는다: OnGUI는 매 프레임 돈다).
        private int placedSignature, placedX, placedY, placedW, placedH;
        private string placedText;
        private static readonly int[] NarrowWidths = { 360, 280, 220 };

        /// <summary>
        /// 안내 상자를 HUD 판과 겹치지 않는 자리로 옮긴다. 먼저 지금 너비로, 안 되면 좁은 너비(여러 줄)로 찾는다.
        /// 끝내 못 찾으면 맨 아래 한 줄 자리(보기 영역 바닥)에 둔다.
        /// </summary>
        private void PlaceAwayFromHud(ref UiRect box, ref string drawText, ref bool twoLines, int keyW, int viewTop, int viewBottom, bool hasBar, float s, GUIStyle ls)
        {
            var zones = HudZones.Current;
            int sig = Mathf.RoundToInt(s * 100) * 31 + box.W * 7 + box.Y;
            for (int i = 0; i < zones.Count; i++) { var z = zones[i]; sig = sig * 31 + (int)z.X + (int)z.Y * 3 + (int)z.W * 5 + (int)z.H * 7; }
            if (sig == placedSignature && ReferenceEquals(placedText, hintText) && placedW > 0)
            {
                box = new UiRect(placedX, placedY, placedW, placedH);
                ApplyPlacedText(box, keyW, ref drawText, ref twoLines, s, ls);
                return;
            }
            int w = MenuDraw.LogicalWidth;
            int viewH = viewBottom - viewTop;
            float fx, fy;
            int found = -1;
            for (int k = -1; k < NarrowWidths.Length && found < 0; k++)
            {
                int bw = k < 0 ? box.W : Mathf.Min(box.W, NarrowWidths[k]);
                if (k >= 0 && bw == box.W) continue;
                int lines = k < 0 ? (twoLines ? 2 : 1) : LineCount(hintText, bw - keyW - 18, s, ls);
                int bh = placeHeader + (lines <= 1 ? 28 : 12 + lines * 16) + (hasBar ? 6 : 0);
                if (zones.FindFreeSpot(0, viewTop * s, w * s, viewH * s, bw * s, bh * s, box.Y * s, 8 * s, 4 * s, out fx, out fy))
                {
                    box = new UiRect(Mathf.RoundToInt(fx / s), Mathf.RoundToInt(fy / s), bw, bh);
                    found = k;
                }
            }
            if (found < 0)
            {
                // 빈자리가 없으면(달래기 장·옆 칸이 화면을 거의 다 덮음) 가장 좁은 칸으로, HUD 판을 가장 적게 가리는 자리에 둔다.
                // 예전엔 맨 아래에 두어 키 판을 통째로 덮었다(12-17 일지 "화면겹침").
                int bw = Mathf.Min(box.W, NarrowWidths[NarrowWidths.Length - 1]);
                int lines = LineCount(hintText, bw - keyW - 18, s, ls);
                int bh = placeHeader + (lines <= 1 ? 28 : 12 + lines * 16) + (hasBar ? 6 : 0);
                zones.LeastCoveredSpot(0, viewTop * s, w * s, viewH * s, bw * s, bh * s, 8 * s, 8 * s, out fx, out fy);
                box = new UiRect(Mathf.RoundToInt(fx / s), Mathf.RoundToInt(fy / s), bw, bh);
            }
            placedSignature = sig;
            placedText = hintText;
            placedX = box.X; placedY = box.Y; placedW = box.W; placedH = box.H;
            ApplyPlacedText(box, keyW, ref drawText, ref twoLines, s, ls);
        }

        // 이번에 그리는 칸의 머리 띠 높이(오른쪽 위 칸이면 CornerHeaderH). 빈자리 찾기에서 높이를 같게 잡는다.
        private int placeHeader;

        /// <summary>"튜토리얼" 띠 글과 진행 단계("3 / 9")는 언어·단계가 바뀔 때만 만든다(매 프레임 글 합치기 금지).</summary>
        private void RefreshBadge()
        {
            int stage = (int)Tutorial.Flow.Data.Stage;
            var lang = Loc.Current;
            if (badgeText != null && stage == badgeStage && lang == badgeLang) return;
            badgeStage = stage;
            badgeLang = lang;
            badgeText = Loc.Get("tutorial.badge");
            int total = (int)TutorialStage.Done;
            stepText = stage >= 0 && stage < total ? (stage + 1) + " / " + total : null;
        }

        private void ApplyPlacedText(UiRect box, int keyW, ref string drawText, ref bool twoLines, float s, GUIStyle ls)
        {
            int lines = LineCount(hintText, box.W - keyW - 18, s, ls);
            twoLines = lines > 1;
            drawText = twoLines ? wrappedHint : null;
        }

        // 좁은 칸 줄바꿈 결과(같은 글·너비면 다시 만들지 않는다).
        private string wrappedFor, wrappedHint;
        private int wrappedWidth;
        private float measureScale;

        /// <summary>글을 논리 너비 textW에 낱말 자리로 접었을 때 줄 수. 접은 글은 wrappedHint에 남긴다(WordWrapRules: 한글을 글자 단위로 끊지 않게).</summary>
        private int LineCount(string text, int textW, float s, GUIStyle ls)
        {
            if (!ReferenceEquals(wrappedFor, text) || wrappedWidth != textW || measureScale != s)
            {
                measureScale = s;
                wrappedFor = text;
                wrappedWidth = textW;
                // 그릴 때(MenuDraw.Wrapped → TextWrap)와 같은 줄 나눔으로 센다. ls는 줄바꿈을 끈 모양이라 잠깐 켠다.
                bool wrap = ls.wordWrap;
                ls.wordWrap = true;
                wrappedHint = TextWrap.For(text, ls, textW * s);
                ls.wordWrap = wrap;
            }
            int n = 1;
            for (int i = 0; i < wrappedHint.Length; i++) if (wrappedHint[i] == '\n') n++;
            return n;
        }

        private void DrawHint()
        {
            int w = MenuDraw.LogicalWidth;
            var ls = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float s = MenuDraw.Scale;
            // 글 너비는 글이나 배율이 바뀔 때만 잰다 (OnGUI는 매 프레임 돌아서 새 GUIContent를 만들지 않으려고).
            if (!ReferenceEquals(measuredText, hintText) || measuredScale != s)
            {
                measuredText = hintText;
                measuredScale = s;
                measureContent.text = hintText;
                measuredWidth = Mathf.CeilToInt(ls.CalcSize(measureContent).x / s);
            }
            int textW = measuredWidth;
            int keyW = string.IsNullOrEmpty(hintKey) ? 0 : MenuDraw.KeyHintWidth(hintKey, string.Empty) - 4;
            bool corner = UseCorner(lastScreen);
            int header = corner ? CornerHeaderH : 0;
            int maxW = corner ? CornerHintWidth : MaxHintWidth;
            int boxW = Mathf.Min(maxW, textW + keyW + 24);
            // 한 줄에 안 들어가면 여러 줄로 접는다 (잘리지 않게).
            bool twoLines = textW + keyW + 24 > maxW;
            bool hasBar = Tutorial.Flow.Meter01 > 0f && (shown.TextKey == "tutorial.move" || shown.TextKey == "tutorial.sneak");
            // 접을 때도 실제 줄 수(낱말 자리 줄바꿈)로 높이를 잡는다(세 줄이 되면 잘리지 않게).
            int hintLines = twoLines ? Mathf.Max(2, LineCount(hintText, boxW - keyW - 18, s, ls)) : 1;
            int boxH = header + (hintLines <= 1 ? 28 : 12 + hintLines * 16) + (hasBar ? 6 : 0);
            // 세계 그림 영역(논리 픽셀). GameRoot가 없으면(타이틀 등) 화면 전체.
            int viewTop = 0, viewBottom = MenuDraw.LogicalHeight, viewRight = w;
            var root = GameRoot.Instance;
            if (root != null && root.View != null && root.View.ScreenRect.height > 0)
            {
                viewTop = Mathf.CeilToInt(root.View.ScreenRect.y / s);
                viewBottom = Mathf.FloorToInt(root.View.ScreenRect.yMax / s);
                viewRight = Mathf.FloorToInt(root.View.ScreenRect.xMax / s);
            }
            var box = corner
                ? new UiRect(viewRight - boxW - 6, viewTop + (lastScreen == TutorialScreen.Village ? 40 : 6), boxW, boxH)
                : new UiRect(lastScreen == TutorialScreen.Map ? viewRight - boxW - 16 : (w - boxW) / 2, HintY(lastScreen, viewTop, viewBottom, boxH), boxW, boxH);
            string drawText = twoLines ? wrappedHint : null;
            // 정해 둔 자리가 이번 프레임에 그린 HUD 판(달래기 장·정보 칸 등)을 가리면, 가리지 않는 빈자리를 찾는다.
            // 넓은 칸으로 자리가 없으면 좁은 칸(낱말 자리 줄바꿈, 여러 줄)으로 다시 찾는다(작업 규칙 10번 UI: 글자 가림 금지).
            var zones = HudZones.Current;
            placeHeader = header;
            if (zones.Blocked(box.X * s, box.Y * s, box.W * s, box.H * s))
            {
                PlaceAwayFromHud(ref box, ref drawText, ref twoLines, keyW, viewTop, viewBottom, hasBar, s, ls);
            }
            HudZones.Mark(MenuDraw.ToScreen(box), true); // 떠 있는 안내: HUD와 겹치면 일지에 적힌다
            MenuDraw.Panel(box);
            // 위 가운데 칸(노래하는 돌 가락 칸)은 안내가 위 가운데에 있을 때만 그 아래로 비킨다.
            hintBottomGui = corner ? -1 : MenuDraw.ToScreen(box).yMax;
            hintBottomFrame = Time.frameCount;
            if (corner)
            {
                RefreshBadge();
                // 머리 띠: "튜토리얼" + 진행 단계(사용자 요청: 튜토리얼이라는 것도 표시)
                MenuDraw.Fill(new UiRect(box.X + 3, box.Y + 3, box.W - 6, header - 2), MenuDraw.HoverColor);
                MenuDraw.Text(new UiRect(box.X + 9, box.Y + 2, box.W - 18, header), badgeText, MenuDraw.Style(1, TextAnchor.MiddleLeft), MenuDraw.AccentText);
                if (stepText != null) MenuDraw.Text(new UiRect(box.X + 9, box.Y + 2, box.W - 18, header), stepText, MenuDraw.Style(1, TextAnchor.MiddleRight), MenuDraw.TextColor);
            }
            int bodyY = box.Y + header;
            int x = box.X + 10;
            if (!string.IsNullOrEmpty(hintKey)) x = MenuDraw.KeyHint(x, bodyY + 3, hintKey, string.Empty) - 8;
            if (drawText != null) MenuDraw.Text(new UiRect(x, bodyY + 6, box.Right - x - 8, box.H - header - 12 - (hasBar ? 6 : 0)), drawText, MenuDraw.Style(1, TextAnchor.UpperLeft), MenuDraw.TextColor);
            else MenuDraw.Text(new UiRect(x, bodyY + 3, box.Right - x - 8, 22), hintText, ls, MenuDraw.TextColor);
            if (hasBar)
            {
                float need = shown.TextKey == "tutorial.move" ? TutorialFlow.MoveSeconds : TutorialFlow.SneakSeconds;
                float t = Mathf.Clamp01(Tutorial.Flow.Meter01 / need);
                var bar = new UiRect(box.X + 10, box.Bottom - 7, box.W - 20, 3);
                MenuDraw.Fill(bar, MenuDraw.HoverColor);
                MenuDraw.Fill(new UiRect(bar.X, bar.Y, Mathf.RoundToInt(bar.W * t), bar.H), MenuDraw.AccentText);
            }
        }
    }
}
