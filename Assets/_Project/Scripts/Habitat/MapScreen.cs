// 역할: 서식지 지도. 오늘 날씨와 지금 시간대를 보여 주고, 서식지 4곳 중 하나를 골라 다녀온다.
//       서식지마다 지금 시간대의 위험도(사나운 괴물이 나올 수 있는지)와 그곳 사나운 괴물 이름을 미리 보여 준다.
//       하루는 아침·낮·저녁·밤 네 번 다녀오면 끝나고, 마을로 돌아가 하루를 마친다.
//       튜토리얼로 시작한 판은 잠긴 서식지를 자물쇠 카드(여는 조건과 진행)로 보이고, 조건을 채우면 지도에 들어올 때 연다(HabitatUnlockRules).
// 붙이는 곳: 없음. Play를 누르면 스스로 등록된다 (RuntimeInitializeOnLoadMethod).
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public sealed class MapScreen : MonoBehaviour
    {
        private int selected;
        private DayEndReport lastReport;
        private bool showReport;
        /// <summary>서식지에서 돌아올 때 서식지가 넣어 둔다. 지도가 한 번 보여 주고 비운다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static VisitSummary PendingSummary;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PendingSummary = null; // 지난 Play의 다녀온 결과가 첫 지도에 뜨지 않게
        }
        private VisitSummary summary;
        private readonly MapHeader header = new MapHeader();
        private readonly VisitResultWindow resultWindow = new VisitResultWindow();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameRoot.ScreenFactories[GameScreen.Map] = parent =>
            {
                var go = new GameObject("Map");
                go.transform.SetParent(parent, false);
                go.AddComponent<MapScreen>();
                return go;
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void BlockEsc()
        {
            // 도감이 열려 있으면 Esc는 도감 닫기라 일시정지 메뉴를 열지 않는다.
            BrambleSong.UI.PauseService.EscBlockers.Add(() => DexPanel.IsOpen);
        }

        private static bool HasVillage { get { return GameRoot.ScreenFactories.ContainsKey(GameScreen.Village); } }

        private void Start()
        {
            var cam = GameRoot.Instance.WorldCamera;
            if (cam != null) cam.transform.position = new Vector3(0, 0, -10);
            AudioService.PlayMusic(SoundKeys.MusicMap);
            AudioService.PlayAmbience(null);
            AudioService.PlayWeatherAmbience(null);
            summary = PendingSummary;
            PendingSummary = null;
            OpenReadyHabitats(GameRoot.Instance);
            // 지도에서 Esc는 "마을로"(아래 키 안내에도 Esc 마을이라고 적혀 있다)와 결과창 닫기다.
            // 예전에는 일시정지 메뉴도 같이 Esc를 받아 메뉴가 먼저 떴다. 마을이 없을 때만 Esc가 메뉴를 연다.
            escBlocker = () => summary != null || HasVillage;
            BrambleSong.UI.PauseService.EscBlockers.Add(escBlocker);
        }

        private System.Func<bool> escBlocker;

        // 지도 아래 알림 칸 (새로 열린 서식지, 잠긴 곳을 고름). 글과 사라질 시각(실제 시간)만 들고 있다.
        private string noticeText;
        private bool noticeGood;
        private float noticeUntil;
        private readonly System.Collections.Generic.List<HabitatId> openedNow = new System.Collections.Generic.List<HabitatId>();

        /// <summary>조건을 채운 잠긴 서식지를 열고 알린다. 지도에 들어올 때(마을·서식지에서 돌아올 때마다) 부른다.</summary>
        private void OpenReadyHabitats(GameRoot root)
        {
            if (root == null || root.Save == null) return;
            openedNow.Clear();
            if (!HabitatUnlockRules.Refresh(root.Save, openedNow)) return;
            root.StoreSave();
            string names = "";
            for (int i = 0; i < openedNow.Count; i++) names += (i > 0 ? ", " : "") + HintText.HabitatName(openedNow[i]);
            ShowNotice(Hud.Format("map.unlock.opened", "새 서식지가 열렸어요: {0}", names), true, 5f);
            AudioService.PlaySfx(SoundKeys.UiTutorialStep);
            PlayJournal.Write("지도", "서식지 열림: " + names);
        }

        private void ShowNotice(string text, bool good, float seconds)
        {
            noticeText = text;
            noticeGood = good;
            noticeUntil = Time.unscaledTime + seconds;
        }

        private void Update()
        {
            var root = GameRoot.Instance;
            // 마우스로 누른 카드는 OnGUI가 적어 두고 여기서 한 번만 쓴다 (화면 바꾸기는 OnGUI 이벤트 도중이 아니라 Update에서).
            int clicked = clickedCard;
            clickedCard = -1;
            if (root == null || root.FocusPaused) return;
            if (showReport)
            {
                if (PlayInput.Confirm || PlayInput.Interact) showReport = false;
                return;
            }
            if (summary != null)
            {
                // 연출 중에 누르면 먼저 연출을 끝까지 넘기고, 다 나온 뒤 누르면 닫는다(보람 있는 결과를 실수로 건너뛰지 않게).
                if (PlayInput.Confirm || PlayInput.Interact || PlayInput.Back)
                {
                    if (!resultWindow.Done && !PlayInput.Back) resultWindow.Skip();
                    else { summary = null; resultWindow.Close(); }
                }
                return;
            }
            if (DexPanel.IsOpen)
            {
                DexPanel.Update();
                return;
            }
            if (PlayInput.SwitchInstrument)
            {
                DexPanel.Open();
                AudioService.PlaySfx(SoundKeys.UiOpen);
                return;
            }
            if (root.Day.IsOver)
            {
                if (PlayInput.Confirm || PlayInput.Interact || (PlayInput.Back && HasVillage)) FinishDay(root);
                return;
            }
            var move = PlayInput.Move;
            if (Mathf.Abs(move.y) > 0.5f || Mathf.Abs(move.x) > 0.5f)
            {
                if (!held)
                {
                    int dir = move.y > 0.5f || move.x < -0.5f ? -1 : 1;
                    selected = (selected + dir + 4) % 4;
                    AudioService.PlaySfx(SoundKeys.MapSelect);
                    held = true;
                }
            }
            else held = false;
            int k = PlayInput.NotePressed;
            if (k >= 0 && k != selected)
            {
                selected = k;
                AudioService.PlaySfx(SoundKeys.MapSelect);
            }
            DevUnlockKey(root);
            if (clicked >= 0 || PlayInput.Confirm || PlayInput.Interact)
            {
                if (HabitatUnlockRules.IsOpen(root.Save, (HabitatId)selected)) Go(root, (HabitatId)selected);
                else
                {
                    // 잠긴 곳은 가지 않고, 카드에 적힌 조건을 보라고 아래 칸에 알린다.
                    AudioService.PlaySfx(SoundKeys.UiError);
                    ShowNotice(Hud.Text("map.unlock.cant_go", "아직 갈 수 없어요. 조건을 채우면 지도에서 열려요."), false, 2.5f);
                }
            }
            else if (PlayInput.Back && HasVillage) root.GoTo(GameScreen.Village);
        }

        private bool held;

        /// <summary>개발용(에디터·개발 빌드): F9 = 서식지 네 곳 모두 열기.</summary>
        private void DevUnlockKey(GameRoot root)
        {
#if UNITY_EDITOR || DEBUG // DEVELOPMENT_BUILD는 Unity 6.7에서 폐기(UAC0009). DEBUG는 에디터·개발 빌드에서만 켜진다
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null || !k.f9Key.wasPressedThisFrame) return;
            HabitatUnlockRules.OpenAllForTest(root.Save);
            root.StoreSave();
            ShowNotice("[시험] 서식지 네 곳을 모두 열었어요.", true, 2.5f);
#endif
        }

        // 마우스로 고르기: OnGUI가 그린 카드 자리를 기억해 두고, 올리면 고르고 누르면 간다.
        private readonly Rect[] cardRects = new Rect[4];
        private int clickedCard = -1;
        private Vector2 lastMouse = new Vector2(-1, -1);

        // 안개올빼미(Scout): 지금 시간대에 드문 괴물이 숨은 서식지에 ★ 표시. 날·시간대·동료가 바뀔 때만 다시 계산한다
        // (OnGUI는 한 프레임에 여러 번 불리므로 매번 방문 계획을 만들지 않는다).
        private readonly bool[] rareHere = new bool[4];
        private int scoutDay = -1, scoutSlot = -1, scoutParty = -1;
        private readonly GUIContent scoutMeasure = new GUIContent();

        private void RefreshScout(GameRoot root, TimeSlot slot)
        {
            var save = root.Save;
            // 동료 구성·쓰러짐·달아남이 바뀌면 다시 계산하도록 값들을 섞은 열쇠 (정확한 해시일 필요는 없다).
            int partyKey = root.Day.DownedToday.Count * 7919 + root.Day.FledToday.Count * 104729;
            for (int i = 0; i < save.CompanionIds.Count; i++) partyKey = unchecked(partyKey * 31 + save.CompanionIds[i] + 1);
            if (scoutDay == save.Day && scoutSlot == (int)slot && scoutParty == partyKey) return;
            scoutDay = save.Day;
            scoutSlot = (int)slot;
            scoutParty = partyKey;
            var ctx = HabitatController.MakeContext(root, slot);
            bool scout = EncounterRules.PartyHas(ctx.CompanionSpecies, CompanionAbility.Scout);
            for (int i = 0; i < rareHere.Length; i++)
            {
                rareHere[i] = false;
                if (!scout) continue;
                var plan = EncounterRules.Plan(HabitatCatalog.Get((HabitatId)i), ctx);
                var target = plan.TargetId != null ? MonsterCatalog.Get(plan.TargetId) : null;
                rareHere[i] = target != null && target.IsRare;
            }
        }

        private void Go(GameRoot root, HabitatId h)
        {
            AudioService.PlaySfx(SoundKeys.MapTravel);
            root.PendingHabitat = h;
            root.Day.CurrentSlot = (TimeSlot)root.Day.NextSlot;
            root.Day.NextSlot++;
            root.StoreSave(); // 서식지에 들어가는 순간 시간대를 써 버린다(껐다 켜서 다시 돌기 막기).
            root.GoTo(GameScreen.Habitat);
        }

        private void FinishDay(GameRoot root)
        {
            // 마을 화면이 있으면 마을에서 하루를 마친다(수입·알 깨기 결과를 마을이 보여 준다).
            if (HasVillage)
            {
                root.GoTo(GameScreen.Village);
                return;
            }
            lastReport = root.EndDay();
            showReport = true;
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // 세계 화면 위, 메뉴 아래. return보다 먼저 정한다 (GuiOrder 설명 참고).
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;
            var area = root.View.ScreenRect;
            if (area.width <= 0) return;
            float s = Hud.UiScale;
            var save = root.Save;
            Hud.Fill(area, new Color(0.1f, 0.14f, 0.11f));

            var weather = DayRules.WeatherOf(save.Day);
            // 위쪽 정보 줄: 날짜·날씨·멜을 아이콘 칸으로 (마을 위 줄과 같은 모양, 판은 내용만큼만). 시간대 안내는 그 아래 줄.
            float headerRight = header.Draw(area, s, save.Day, weather, save.Coins);
            // 목동 레벨 칸: 정보 줄 오른쪽, 같은 높이 (누르면 레벨 창, 경험치가 오르면 차오름)
            ShepherdLevelHud.Draw(headerRight + 6 * s, area.y + 6 * s, s, save);

            if (showReport)
            {
                DrawReport(area, s);
                return;
            }
            if (summary != null)
            {
                if (!resultWindow.IsOpen) resultWindow.Open(summary);
                resultWindow.Draw(area, s);
                return;
            }
            if (root.Day.IsOver)
            {
                var r = new Rect(area.center.x - 180 * s, area.center.y - 40 * s, 360 * s, 80 * s);
                Hud.Box(r);
                Hud.Label(new Rect(r.x, r.y + 10 * s, r.width, 22 * s), Hud.Text("map.day_over", "오늘은 밤까지 다 다녀왔어요."), Hud.Style(12, TextAnchor.MiddleCenter, true));
                Hud.KeyCap(r.center.x - 60 * s, r.y + 44 * s, PlayInput.KeyName("Interact"), HasVillage ? Hud.Text("map.to_village", "마을로 돌아가기") : Hud.Text("map.end_day", "하루 마치기"), ClickAction.Interact);
                return;
            }

            var slot = (TimeSlot)root.Day.NextSlot;
            Hud.Label(new Rect(area.x + 16 * s, area.y + (MapHeader.Bottom + 4) * s, area.width - 32 * s, 18 * s),
                Hud.Format("map.slot", "지금은 {0}. 어디로 갈까요? (하루에 네 번: 아침 · 낮 · 저녁 · 밤)", HintText.TimeName(slot)), Hud.Style(11));

            if (Event.current.type == EventType.Layout) RefreshScout(root, slot);
            float cw = (area.width - 40 * s) / 2, ch = 92 * s;
            for (int i = 0; i < 4; i++)
            {
                var h = (HabitatId)i;
                var spec = HabitatCatalog.Get(h);
                var r = new Rect(area.x + 16 * s + (i % 2) * (cw + 8 * s), area.y + 66 * s + (i / 2) * (ch + 8 * s), cw, ch);
                cardRects[i] = r;
                if (!HabitatUnlockRules.IsOpen(save, h))
                {
                    DrawLockedCard(r, s, h, save, i == selected);
                    continue;
                }
                Hud.Box(r, i == selected ? 0.95f : 0.6f);
                if (i == selected) Hud.Fill(new Rect(r.x, r.y, 3 * s, r.height), new Color(1f, 0.85f, 0.4f));
                var titleStyle = Hud.Style(12, TextAnchor.UpperLeft, true);
                string title = (i + 1) + ". " + HintText.HabitatName(h);
                Hud.Label(new Rect(r.x + 10 * s, r.y + 6 * s, r.width - 20 * s, 18 * s), title, titleStyle);
                if (rareHere[i])
                {
                    // 제목 바로 오른쪽에 금빛 ★. 오른쪽 끝 재료 글과 겹치지 않게 제목 너비를 재서 붙인다.
                    scoutMeasure.text = title;
                    float tx = r.x + 10 * s + titleStyle.CalcSize(scoutMeasure).x + 6 * s;
                    var rs = Hud.Style(11, TextAnchor.UpperLeft, true);
                    var rc = rs.normal.textColor;
                    rs.normal.textColor = new Color(1f, 0.85f, 0.4f);
                    Hud.Label(new Rect(tx, r.y + 7 * s, 120 * s, 18 * s), Hud.Text("map.rare_here", "★ 드문 라비"), rs);
                    rs.normal.textColor = rc;
                }
                // 이 서식지에서 나오는 재료(테스트 지적: 북에 쓸 돌이 어디서 나오는지 알 수 없었다). 제목 줄 오른쪽에 둔다.
                Hud.Label(new Rect(r.x + 10 * s, r.y + 6 * s, r.width - 20 * s, 18 * s), MaterialsText(h), Hud.Style(11, TextAnchor.UpperRight));
                Hud.Label(new Rect(r.x + 10 * s, r.y + 24 * s, r.width - 20 * s, 32 * s), HintText.HabitatDesc(h), Hud.Style(11));
                // 첫 서식지는 목동 Lv5 전에 사나운 라비가 안 나오므로 "안전"으로 보여 준다(FierceGateRules).
                var level = FierceGateRules.Allows(h, ShepherdLevelRules.Level(save)) ? HabitatCatalog.LevelOf(spec.Danger(slot)) : DangerLevel.Safe;
                string danger;
                Color dc;
                switch (level)
                {
                    case DangerLevel.Safe: danger = Hud.Text("map.safe", "안전"); dc = new Color(0.6f, 0.9f, 0.6f); break;
                    case DangerLevel.Normal: danger = Hud.Text("map.normal", "조금 위험"); dc = new Color(0.98f, 0.82f, 0.4f); break;
                    default: danger = Hud.Text("map.danger", "위험"); dc = new Color(0.95f, 0.45f, 0.4f); break;
                }
                if (level != DangerLevel.Safe)
                {
                    string names = "";
                    foreach (var f in spec.FierceIds) names += (names.Length > 0 ? ", " : "") + HintText.MonsterName(f);
                    danger += " · " + Hud.Format("map.fierce", "사나운 라비: {0}", names);
                }
                // 위험 줄: 나눔 선 아래, 위험 색 눈 아이콘 + 같은 색 글 (설명과 칸으로 나눈다)
                Hud.Fill(new Rect(r.x + 8 * s, r.yMax - 27 * s, r.width - 16 * s, s), UiSkin.Line);
                UiSkin.Icon(new Rect(r.x + 10 * s, r.yMax - 19 * s, 8 * s, 8 * s), UiIcon.Eye, dc);
                var dangerStyle = Hud.Style(11, TextAnchor.UpperLeft, true);
                UiSkin.Label(new Rect(r.x + 22 * s, r.yMax - 22 * s, r.width - 32 * s, 18 * s), danger, dangerStyle, dc);
                // 그곳 라비가 가장 많이 좋아하는 악기가 없으면 위험 줄 오른쪽 끝에 알린다(튜토리얼을 건너뛴 판은 잠금이 없어
                // 다른 곳에 가서 아무도 테이밍하지 못하는 일이 생겼다). 위험 글과 겹치면 그리지 않는다.
                if (!HabitatUnlockRules.HasKeyInstrument(save, h))
                {
                    string warn = Hud.Format("map.unlock.no_instrument", "{0} 없음", HintText.InstrumentName(HabitatUnlockRules.KeyInstrument(h)));
                    scoutMeasure.text = danger;
                    float dw = dangerStyle.CalcSize(scoutMeasure).x;
                    var ws = Hud.Style(11, TextAnchor.UpperRight, true);
                    scoutMeasure.text = warn;
                    float ww = ws.CalcSize(scoutMeasure).x;
                    if (22 * s + dw + 20 * s + ww + 12 * s <= r.width)
                    {
                        UiSkin.Icon(new Rect(r.xMax - 22 * s - ww, r.yMax - 19 * s, 8 * s, 8 * s), UiIcon.Note, UiSkin.Warn);
                        UiSkin.Label(new Rect(r.x + 10 * s, r.yMax - 22 * s, r.width - 20 * s, 18 * s), warn, ws, UiSkin.Warn);
                    }
                }
            }
            HandleCardMouse(Event.current);
            DrawNotice(area, s, area.y + 66 * s + 2 * (ch + 8 * s) + 6 * s);

            float y = area.yMax - 26 * s;
            float x = area.x + 16 * s;
            UiSkin.Strip(new Rect(area.x, y - 5 * s, area.width, area.yMax - y + 5 * s), s);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Play"), Hud.Text("map.key.pick", "서식지 고르기"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), Hud.Text("map.key.go", "가기"), ClickAction.Interact);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("SwitchInstrument"), Hud.Text("map.key.dex", "도감"), ClickAction.SwitchInstrument);
            if (HasVillage) Hud.KeyCap(x, y, "Esc", Hud.Text("map.key.village", "마을"), ClickAction.Back);
            DexPanel.Draw(area, s);
        }


        /// <summary>
        /// 잠긴 서식지 카드: 흐린 판 + 자물쇠 제목 + "열 조건 n/m" + 조건 줄(채운 것은 ✓ 초록, 남은 것은 ○와 진행 수).
        /// 조건 줄은 최대 3개라 92px 카드 안에 16px씩 들어간다(글 한 줄 높이 16, 작업 규칙 2번).
        /// </summary>
        private static void DrawLockedCard(Rect r, float s, HabitatId h, SaveData save, bool selected)
        {
            Hud.Box(r, selected ? 0.75f : 0.45f);
            if (selected) Hud.Fill(new Rect(r.x, r.y, 3 * s, r.height), UiSkin.Accent);
            var conds = HabitatUnlockRules.Conditions(save, h);
            int met = HabitatUnlockRules.MetCount(save, h);
            var titleStyle = Hud.Style(12, TextAnchor.UpperLeft, true);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 9 * s, 8 * s, 8 * s), UiIcon.Lock, UiSkin.Dim);
            UiSkin.Label(new Rect(r.x + 24 * s, r.y + 6 * s, r.width - 34 * s, 18 * s), (int)h + 1 + ". " + HintText.HabitatName(h), titleStyle, UiSkin.Dim);
            UiSkin.Label(new Rect(r.x + 10 * s, r.y + 6 * s, r.width - 20 * s, 18 * s),
                Hud.Format("map.unlock.count", "열 조건 {0}/{1}", met, conds.Length), Hud.Style(11, TextAnchor.UpperRight, true),
                selected ? UiSkin.Accent : UiSkin.Dim);
            var lineStyle = Hud.Style(11);
            var progStyle = Hud.Style(11, TextAnchor.UpperRight);
            float y = r.y + 26 * s;
            for (int c = 0; c < conds.Length; c++)
            {
                bool ok = HabitatUnlockRules.Met(save, conds[c]);
                UiSkin.Icon(new Rect(r.x + 12 * s, y + 4 * s, 8 * s, 8 * s), ok ? UiIcon.Check : UiIcon.Ring, ok ? UiSkin.Good : UiSkin.Dim);
                string prog = ProgressText(save, conds[c]);
                UiSkin.Label(new Rect(r.x + 26 * s, y, r.width - 90 * s, 16 * s), CondText(conds[c]), lineStyle, ok ? UiSkin.Text : UiSkin.Text);
                if (prog != null) UiSkin.Label(new Rect(r.x + 10 * s, y, r.width - 20 * s, 16 * s), prog, progStyle, ok ? UiSkin.Good : UiSkin.Accent);
                y += 16 * s;
            }
        }

        private static string CondText(UnlockCond c)
        {
            switch (c.Kind)
            {
                case UnlockCondKind.Level: return Hud.Format("map.unlock.level", "목동 Lv{0}", c.Need);
                case UnlockCondKind.HeardSong: return Hud.Text("map.unlock.heard_song", "노래하는 돌의 가락 듣기");
                case UnlockCondKind.Companion: return Hud.Text("map.unlock.companion", "마을에서 첫 동료 고르기");
                case UnlockCondKind.FriendSpecies: return Hud.Format("map.unlock.friends", "라비 친구 {0}종", c.Need);
                case UnlockCondKind.SongsMade: return Hud.Format("map.unlock.songs", "공방에서 악보 곡 {0}개 만들기", c.Need);
                case UnlockCondKind.HasInstrument: return Hud.Format("map.unlock.instrument", "공방에서 {0} 갖기", HintText.InstrumentName((Instrument)c.Need));
                default: return "";
            }
        }

        /// <summary>수를 세는 조건만 "2/4"를 붙인다. 했다/안 했다 조건은 ✓·○ 아이콘으로 충분하다.</summary>
        private static string ProgressText(SaveData save, UnlockCond c)
        {
            int p = HabitatUnlockRules.Progress(save, c.Kind);
            if (c.Kind == UnlockCondKind.Level) return Hud.Format("map.unlock.level_now", "지금 Lv{0}", p);
            if (c.Kind != UnlockCondKind.FriendSpecies && c.Kind != UnlockCondKind.SongsMade) return null;
            return Mathf.Min(p, c.Need) + "/" + c.Need;
        }

        /// <summary>카드 아래 빈 자리에 알림 칸(새로 열림·갈 수 없음)을 그린다. 시간이 지나면 사라진다.</summary>
        private void DrawNotice(Rect area, float s, float y)
        {
            if (noticeText == null || Time.unscaledTime > noticeUntil) return;
            var style = Hud.Style(11, TextAnchor.MiddleCenter, true);
            scoutMeasure.text = noticeText;
            float w = Mathf.Min(area.width - 32 * s, style.CalcSize(scoutMeasure).x + 48 * s);
            var r = new Rect(area.center.x - w / 2, y, w, 30 * s);
            Hud.Box(r);
            if (!noticeGood) UiSkin.Icon(new Rect(r.x + 14 * s, r.center.y - 4 * s, 8 * s, 8 * s), UiIcon.Lock, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 24 * s, r.y, r.width - 36 * s, r.height), noticeText, style, noticeGood ? UiSkin.Accent : UiSkin.Text);
        }

        // 카드마다 "재료: 돌 · 갈대" 글. OnGUI는 한 프레임에 여러 번 불리니 언어가 바뀔 때만 다시 만든다.
        private readonly string[] materialsTexts = new string[4];
        private Language materialsLanguage;
        private bool materialsBuilt;

        private string MaterialsText(HabitatId h)
        {
            if (!materialsBuilt || materialsLanguage != BrambleSong.Localization.Loc.Current)
            {
                materialsBuilt = true;
                materialsLanguage = BrambleSong.Localization.Loc.Current;
                for (int i = 0; i < materialsTexts.Length; i++)
                {
                    var mats = BuildingRules.MaterialsOf((HabitatId)i);
                    string names = "";
                    for (int m = 0; m < mats.Length; m++) names += (m > 0 ? " · " : "") + HintText.MaterialName(mats[m]);
                    materialsTexts[i] = Hud.Format("map.materials", "재료: {0}", names);
                }
            }
            return materialsTexts[(int)h];
        }

        private void OnDestroy()
        {
            DexPanel.Close();
            resultWindow.Dispose();
            if (escBlocker != null) BrambleSong.UI.PauseService.EscBlockers.Remove(escBlocker);
        }

        /// <summary>카드 위에 마우스를 올리면 그 카드를 고르고, 왼쪽 단추로 누르면 그곳으로 간다.</summary>
        private void HandleCardMouse(Event e)
        {
            if (BrambleSong.UI.PauseService.IsPaused || DexPanel.IsOpen) return;
            if (e.type != EventType.MouseMove && e.type != EventType.MouseDown && e.type != EventType.Repaint) return;
            // 마우스가 실제로 움직였을 때만 고르기를 옮긴다 (키보드로 고른 카드를 가만히 있는 마우스가 빼앗지 않게).
            bool moved = (e.mousePosition - lastMouse).sqrMagnitude > 0.5f;
            lastMouse = e.mousePosition;
            int hit = -1;
            for (int i = 0; i < cardRects.Length; i++)
                if (cardRects[i].Contains(e.mousePosition)) { hit = i; break; }
            if (hit < 0) return;
            if (e.type == EventType.MouseDown)
            {
                if (e.button != 0) return;
                selected = hit;
                clickedCard = hit;
                e.Use();
            }
            else if (moved && hit != selected)
            {
                selected = hit;
                AudioService.PlaySfx(SoundKeys.MapSelect);
            }
        }

        private void DrawReport(Rect area, float s)
        {
            var r = new Rect(area.center.x - 180 * s, area.center.y - 60 * s, 360 * s, 120 * s);
            Hud.Box(r);
            Hud.Label(new Rect(r.x, r.y + 10 * s, r.width, 22 * s), Hud.Text("map.report", "하루를 마쳤어요"), Hud.Style(12, TextAnchor.MiddleCenter, true));
            if (lastReport != null)
                Hud.Label(new Rect(r.x + 14 * s, r.y + 38 * s, r.width - 28 * s, 40 * s),
                    Hud.Format("map.report_income", "목장 수입 +{0}멜", lastReport.Income), Hud.Style(11, TextAnchor.UpperCenter));
            Hud.KeyCap(r.center.x - 40 * s, r.yMax - 28 * s, PlayInput.KeyName("Interact"), Hud.Text("result.continue", "계속"), ClickAction.Interact);
        }
    }
}
