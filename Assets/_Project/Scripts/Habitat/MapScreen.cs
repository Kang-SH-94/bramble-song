// 역할: 서식지 지도. 오늘 날씨와 지금 시간대를 보여 주고, 테마(서식지 4곳)를 고르면 그 안의 지역(구역)이 보이며
//       한 번 가 본 지역(1구역은 늘)으로 바로 간다. 고른 지역의 미니맵과 알아낸 정보도 보여 준다(RegionMapPanel).
//       하루는 아침·낮·저녁·밤 네 번 다녀오면 끝나고, 마을로 돌아가 하루를 마친다.
//       튜토리얼로 시작한 판은 잠긴 테마에 여는 조건과 진행을 보이고, 조건을 채우면 지도에 들어올 때 연다(HabitatUnlockRules).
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
        private readonly RegionMapPanel panel = new RegionMapPanel();
        private DayEndReport lastReport;
        private readonly BrambleSong.Village.MorningReportWindow morning = new BrambleSong.Village.MorningReportWindow();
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
        private TodaySongDesk songs; // 오늘의 노래(위쪽 칸, 고르기 창, 부르기 화면)
        private readonly OutingDesk outing = new OutingDesk(); // 나들이 채비(마중 자리 칸 왼쪽, 챙기는 창)
        private bool outingCardOk; // 마중 자리 카드를 이미 본 채로 지도를 열었는지. 두 카드가 잇달아 뜨지 않게 다음 지도로 미룬다
        private readonly WelcomeDesk welcome = new WelcomeDesk(); // 마중 자리(안내 줄 오른쪽 칸, 초대 창)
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
            songs = new TodaySongDesk(transform);
            outingCardOk = BrambleSong.Guide.Tutorial.Flow != null && BrambleSong.Guide.Tutorial.Flow.HasSeen(TutorialOnce.Welcome);
            summary = PendingSummary;
            PendingSummary = null;
            // 나들이에서 돌아온 길이면 결과 창만 보이고 바로 마을로 간다. 새로 열린 서식지는 지도가 보이는 다음번에 열고 알린다
            // (여기서 알리면 결과 창 뒤에 묻혀 못 본다).
            if (summary == null || !HasVillage) OpenReadyHabitats(GameRoot.Instance);
            panel.Open(HabitatId.Glade, 0, false, HabitatId.Glade, -1, Vector2.zero);
            // 지도에서 Esc는 결과 창 닫기에만 쓰고, 그 밖에는 다른 화면처럼 일시정지 메뉴를 연다.
            // Esc로 마을에 가지 않는다(사용자 요청으로 없앰). 마을은 버튼과 지도 키로 간다.
            var gameRoot = GameRoot.Instance;
            escBlocker = () => summary != null || showReport || songs.IsOpen || welcome.IsOpen || outing.IsOpen || !gameRoot.Day.IsOver && songs.GuideOn(gameRoot.Save);
            BrambleSong.UI.PauseService.EscBlockers.Add(escBlocker);
        }

        private System.Func<bool> escBlocker;

        // 지도 아래 알림 칸 (새로 열린 서식지, 잠긴 곳을 고름). 글과 사라질 시각(실제 시간)만 들고 있다.
        private string noticeText;
        private bool noticeGood;
        private float noticeUntil;
        private readonly System.Collections.Generic.List<HabitatId> openedNow = new System.Collections.Generic.List<HabitatId>();

        /// <summary>조건을 채운 잠긴 서식지를 열고 알린다. 마을에서 지도를 열 때마다 부른다.</summary>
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
            if (root == null) return;
            if (root.FocusPaused)
            {
                songs.ReleaseKeys();
                return;
            }
            if (showReport)
            {
                // 나타나는 중에 누르면 다 나온 창을 바로, 다 나온 뒤에 누르면 닫는다. Esc도 닫기(마을 아침 소식 창과 같게).
                if (PlayInput.Confirm || PlayInput.Interact || PlayInput.Back)
                {
                    if (!morning.Done) morning.Skip();
                    else { morning.Close(); showReport = false; }
                }
                return;
            }
            if (summary != null)
            {
                // 연출 중에 누르면 먼저 연출을 끝까지 넘기고, 다 나온 뒤 누르면 닫는다(보람 있는 결과를 실수로 건너뛰지 않게).
                if (PlayInput.Confirm || PlayInput.Interact || PlayInput.Back)
                {
                    if (!resultWindow.Done && !PlayInput.Back) resultWindow.Skip();
                    else
                    {
                        summary = null;
                        resultWindow.Close();
                        // "마을로 가기" 길로 나왔으니 서식지 고르는 지도를 띄우지 않고 바로 마을로 간다.
                        if (HasVillage) root.GoTo(GameScreen.Village);
                    }
                }
                return;
            }
            if (DexPanel.IsOpen)
            {
                DexPanel.Update();
                return;
            }
            if (songs.IsOpen)
            {
                songs.Update(root.Save);
                return;
            }
            if (!root.Day.IsOver && songs.GuideOn(root.Save))
            {
                songs.UpdateGuide(root.Save);
                return;
            }
            if (welcome.IsOpen)
            {
                welcome.Update(root.Save);
                return;
            }
            if (outing.IsOpen)
            {
                outing.Update(root.Save);
                return;
            }
            if (!root.Day.IsOver)
            {
                welcome.Refresh(root, (TimeSlot)root.Day.NextSlot);
                // 바로 초대할 수 있는 지도가 처음 보일 때 한 번 카드를 띄운다. 받는 곳: TutorialFlow.OnSignal(WelcomeReady).
                if (welcome.Ready) BrambleSong.Guide.Tutorial.Report(TutorialSignal.WelcomeReady);
                if (PlayInput.Instrument && welcome.CanOpen)
                {
                    welcome.Open(root.Save);
                    return;
                }
                outing.Refresh(root.Save);
                // 받는 곳: TutorialFlow.OnSignal(OutingReady).
                if (outing.Ready && (outingCardOk || !WelcomeRules.Enabled)) BrambleSong.Guide.Tutorial.Report(TutorialSignal.OutingReady);
                if (PlayInput.Party && outing.CanOpen)
                {
                    outing.Open();
                    return;
                }
            }
            // 악보가 있으면 Q는 오늘의 노래다. 도감은 도감 키로 연다.
            if (PlayInput.SwitchInstrument && !root.Day.IsOver && TodaySongRules.Available(root.Save))
            {
                songs.Open(root.Save);
                return;
            }
            if (PlayInput.Dex || PlayInput.SwitchInstrument)
            {
                DexPanel.Open();
                AudioService.PlaySfx(SoundKeys.UiOpen);
                return;
            }
            if (root.Day.IsOver)
            {
                if (PlayInput.Confirm || PlayInput.Interact) FinishDay(root);
                return;
            }
            // 지도 키(기본 M)나 위 버튼으로 마을에 돌아간다(마을에서 M으로 바로 열었을 때 같은 키로 닫는다).
            if (HasVillage && PlayInput.Map)
            {
                root.GoTo(GameScreen.Village);
                return;
            }
            DevUnlockKey(root);
            // 잠긴 곳·못 가는 곳은 판이 오류 소리를 내고, 까닭은 가운데 아래 칸에 늘 적혀 있다.
            if (panel.Update(root.Save, root.Day.NextSlot) == RegionMapCommand.Travel) Go(root, panel.Theme, panel.Zone);
        }

        /// <summary>개발용(테스터 버전 TesterMode): F9 = 서식지 네 곳 모두 열기, F8 = 오늘의 노래를 다시 부를 수 있게 하기.</summary>
        private void DevUnlockKey(GameRoot root)
        {
#if UNITY_EDITOR || LABI_TESTER
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (!TesterMode.On || k == null) return;
            if (k.f8Key.wasPressedThisFrame)
            {
                root.Save.TodaySongDay = 0;
                root.StoreSave();
                ShowNotice("[시험] 오늘의 노래를 다시 부를 수 있어요.", true, 2.5f);
            }
            if (!k.f9Key.wasPressedThisFrame) return;
            HabitatUnlockRules.OpenAllForTest(root.Save);
            root.StoreSave();
            ShowNotice("[시험] 서식지 네 곳을 모두 열었어요.", true, 2.5f);
#endif
        }

        // 안개올빼미(Scout): 지금 시간대에 드문 괴물이 숨은 서식지에 ★ 표시. 날·시간대·동료가 바뀔 때만 다시 계산한다
        // (OnGUI는 한 프레임에 여러 번 불리므로 매번 방문 계획을 만들지 않는다).
        private bool[] rareHere { get { return panel.RareHere; } }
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

        /// <summary>
        /// 고른 지역으로 간다. 1구역이 아니면 그 구역에 바로 들어간다(아래 입구에 선다, HabitatZoneTravel).
        /// 서식지에 들어가는 순간 시간대를 써 버린다(껐다 켜서 다시 돌기 막기).
        /// </summary>
        private void Go(GameRoot root, HabitatId h, int zone)
        {
            AudioService.PlaySfx(SoundKeys.MapTravel);
            root.PendingHabitat = h;
            if (zone > 0) HabitatZoneTravel.Set(zone, ZoneExitKind.Next, null);
            root.Day.CurrentSlot = (TimeSlot)root.Day.NextSlot;
            // 상점 도시락: 하루 한 번 이 나들이는 시간대를 쓰지 않는다(나들이 +1).
            if (GearShopRules.TryUseLunchbox(root.Save)) PlayJournal.Write("상점", "도시락 씀: 나들이에 시간 안 흐름");
            else root.Day.NextSlot++;
            root.StoreSave();
            PlayJournal.Write("지도", "바로 가기: " + HintText.HabitatName(h) + " " + (zone + 1) + "구역");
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
            morning.Open(lastReport, root.Save);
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
            if (songs.StageOpen)
            {
                songs.Draw(save);
                return;
            }
            // 고르기 창 아래로는 지도가 보이기만 한다: 누름은 창이 먼저 받아야 해서 그릴 때 말고는 지도를 건너뛴다.
            if (songs.IsOpen && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
            {
                songs.Draw(save);
                return;
            }
            if (welcome.IsOpen && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
            {
                welcome.Draw(save);
                return;
            }
            if (outing.IsOpen && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
            {
                outing.Draw(save);
                return;
            }
            Hud.Fill(area, new Color(0.1f, 0.14f, 0.11f));

            var weather = DayRules.WeatherOf(save.Day);
            // 위쪽 정보 줄: 날짜·날씨·멜을 아이콘 칸으로 (마을 위 줄과 같은 모양, 판은 내용만큼만). 시간대 안내는 그 아래 줄.
            bool guide = summary == null && !showReport && !root.Day.IsOver && !DexPanel.IsOpen && songs.GuideOn(save);
            if (guide && Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
            {
                songs.ClickGuide();
                return;
            }
            float headerRight = header.Draw(area, s, save.Day, weather, save.Coins);
            // 목동 레벨 칸: 정보 줄 오른쪽, 같은 높이 (누르면 레벨 창, 경험치가 오르면 차오름)
            float levelRight = ShepherdLevelHud.Draw(headerRight + 6 * s, area.y + 6 * s, s, save).xMax;

            if (showReport)
            {
                morning.Draw(area, s); // 마을 없이 지도에서 하루를 마칠 때도 마을과 같은 아침 소식 창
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

            // 도감이 열려 있으면 도감만 그린다: 아래에 깔린 버튼·키 칸이 클릭을 먼저 받지 않게.
            if (DexPanel.IsOpen)
            {
                DexPanel.Draw(area, s);
                return;
            }

            var slot = (TimeSlot)root.Day.NextSlot;
            // 폭풍 방울이 울리는 날에는 어디로 가야 하는지를 이 줄에서 알려 준다.
            var stormAt = StormQuestRules.StormToday(save);
            float chipLeft = welcome.DrawChip(area.xMax - 32 * s, area.y + (MapHeader.Bottom + 2) * s, s);
            chipLeft = outing.DrawChip(welcome.CanOpen ? chipLeft - 6 * s : chipLeft, area.y + (MapHeader.Bottom + 2) * s, s);
            UiSkin.Label(new Rect(area.x + 16 * s, area.y + (MapHeader.Bottom + 4) * s, chipLeft - area.x - 24 * s, 18 * s),
                stormAt.HasValue
                    ? Hud.Format("map.slot_storm", "지금은 {0}. 폭풍 방울이 울려요: 오늘 {1}에 폭풍이 와요.", HintText.TimeName(slot), HintText.HabitatName(stormAt.Value))
                    : welcome.NowText ?? Hud.Format("map.slot", "지금은 {0}. 어디로 갈까요? (하루에 네 번: 아침 · 낮 · 저녁 · 밤)", HintText.TimeName(slot)), Hud.Style(11), UiSkin.TextOnDark);

            if (Event.current.type == EventType.Layout) RefreshScout(root, slot);
            // 테마 칸·지역 길·미니맵·정보 표(시안 승인 12-17). 위 정보 줄 아래부터 아래 키 띠 위까지.
            var content = new Rect(area.x + 16 * s, area.y + 66 * s, area.width - 32 * s, area.yMax - 37 * s - (area.y + 66 * s));
            panel.Draw(content, s, save, root.Day.NextSlot, slot, ShepherdLevelRules.Level(save), null);
            float noticeRight = area.xMax - 16 * s;
            if (HasVillage)
            {
                // 마을로 돌아가기: 위 줄 오른쪽 끝의 버튼. 아래 키 띠만으로는 눈에 안 띄었다(사용자 지적).
                // 여기서는 나들이가 시작되지 않아 잃는 것이 없으니 서식지 지도와 달리 한 번에 간다.
                string label = Hud.Text("map.to_village", "마을로 돌아가기");
                float w = BrambleSong.Village.VillageGui.TextWidth(label) + DexPanel.MapButtonPad * s;
                var home = new Rect(noticeRight - w, area.y + 8 * s, w, DexPanel.MapButtonH * s);
                if (BrambleSong.Village.VillageGui.Button(home, label)) PlayInput.Click(ClickAction.Map);
                noticeRight = home.x - 8 * s;
            }
            noticeRight = DexPanel.DrawOpenButton(noticeRight, area.y + 8 * s, s) - 8 * s;
            var songChip = songs.DrawChip(save, levelRight + 6 * s, noticeRight, area.y + 7 * s, s);
            DrawNotice(area, s, area.y + (songChip.width > 0 ? MapHeader.Bottom + 2 : 6) * s, songChip.width > 0 ? Mathf.Min(noticeRight, chipLeft - 6 * s) : noticeRight);

            float y = area.yMax - 26 * s;
            float x = area.x + 16 * s;
            UiSkin.Strip(new Rect(area.x, y - 5 * s, area.width, area.yMax - y + 5 * s), s);
            if (songs.IsOpen)
            {
                songs.Draw(save); // 고르기 창은 자기 키 안내를 같은 자리에 그린다
                return;
            }
            if (welcome.IsOpen)
            {
                welcome.Draw(save);
                return;
            }
            if (outing.IsOpen)
            {
                outing.Draw(save);
                return;
            }
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Play"), Hud.Text("map.key.theme", "테마"));
            x = Hud.KeyCap(x, y, ArrowKeys, Hud.Text("map.key.region", "지역"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), Hud.Text("map.key.go", "가기"), ClickAction.Interact);
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Dex"), Hud.Text("map.key.dex", "도감"), ClickAction.Dex);
            if (HasVillage) Hud.KeyCap(x, y, PlayInput.KeyName("Map"), Hud.Text("map.key.village", "마을"), ClickAction.Map);
            songs.DrawGuide(save, songChip, area, s);
        }

        /// <summary>위 정보 줄 오른쪽(마을 버튼 왼쪽)에 알림 칸(새로 열림)을 그린다. 지도 판과 겹치지 않게 위 줄에 둔다. 시간이 지나면 사라진다.</summary>
        private void DrawNotice(Rect area, float s, float y, float right)
        {
            if (noticeText == null || Time.unscaledTime > noticeUntil) return;
            var style = Hud.Style(11, TextAnchor.MiddleCenter, true);
            scoutMeasure.text = noticeText;
            float w = Mathf.Min(area.width - 32 * s, style.CalcSize(scoutMeasure).x + 48 * s);
            var r = new Rect(right - w, y, w, 30 * s);
            Hud.Box(r);
            if (!noticeGood) UiSkin.Icon(new Rect(r.x + 14 * s, r.center.y - 4 * s, 8 * s, 8 * s), UiIcon.Lock, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 24 * s, r.y, r.width - 36 * s, r.height), noticeText, style, noticeGood ? UiSkin.Accent : UiSkin.Text);
        }

        private void OnDestroy()
        {
            DexPanel.Close();
            if (songs != null) songs.Dispose();
            welcome.Dispose();
            outing.Dispose();
            resultWindow.Dispose();
            panel.Dispose();
            if (escBlocker != null) BrambleSong.UI.PauseService.EscBlockers.Remove(escBlocker);
        }

        /// <summary>지역 고르기 키 이름(위아래 이동 키). 키를 바꾸면 따라 바뀐다.</summary>
        private static string ArrowKeys { get { return PlayInput.KeyName("Move"); } }
    }
}
