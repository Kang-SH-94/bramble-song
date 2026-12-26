// 역할: 오두막 창. 자고 내일로 넘어가기(하루 결과 보기), 상점(장비, 동료 칸), 옷장(실타래로 목동 옷 색 바꾸기).
//   세 화면 모두 화면 전체를 쓴다: 첫 화면(CabinRoomView) → 상점(CabinShopView)·옷장(WardrobeSection). Esc는 한 단계씩 돌아간다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 오두막 문 앞에서 E를 누르면 연다.
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class CabinPanel : VillagePanel
    {
        /// <summary>
        /// "자고 내일로"를 눌렀다. VillageScreen이 보고 오두막 창을 닫고 아침 소식(ReportLines)을 알림으로 띄운다.
        /// 예전에는 창 안에 소식을 띄워 둬서, 밤→아침 하늘 연출을 창이 가렸다.
        /// </summary>
        public bool SleepStarted;
        public readonly List<string> ReportLines = new List<string>();
        /// <summary>마지막으로 잔 밤의 결과. VillageScreen이 아침 소식 창(MorningReportWindow)에 넘긴다.</summary>
        public DayEndReport LastReport;

        /// <summary>오늘 뒤 시간대까지 쉬었다. VillageScreen이 보고 창을 닫아 하늘이 흐르는 연출을 보여 준다.</summary>
        public bool RestStarted;

        /// <summary>"도감 보기"를 눌렀다. VillageScreen이 보고 오두막 창을 닫고 도감을 연다.</summary>
        public bool DexRequested;

        public CabinPanel(VillageContext ctx) : base(ctx) { }

        /// <summary>
        /// 처음 열 때 한 번 뜨는 도움말(TutorialFlow). 소개를 이미 본 사람에게는 시간을 골라 쉴 수 있을 때 그 방법을 한 번 알린다.
        /// 처음 온 날 두 장이 잇달아 뜨지 않게, 소개를 봤는지는 창을 연 순간의 것으로 본다.
        /// </summary>
        public override TutorialSignal HelpSignal { get { return introSeen && !wardrobeOpen && !shopOpen && CanRestNow ? TutorialSignal.CabinRestReady : TutorialSignal.CabinOpened; } }
        private bool introSeen;

        /// <summary>달밤 화면 스위치. 끄면 예전 탭 창(쉬기·상점)으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private static bool SceneOn { get { return SceneEnabled && GearShopRules.Enabled; } }

        private readonly CabinRoomView room = new CabinRoomView();
        private readonly CabinShopView shop = new CabinShopView();
        private bool shopOpen;

        public override string Title { get { return VillageText.Get("village.cabin.name", "오두막"); } }

        protected override string[] Tabs
        {
            get
            {
                return new[] { VillageText.Get("village.tab.rest", "쉬기"), VillageText.Get("village.tab.shop", "상점") };
            }
        }

        public override void Open()
        {
            base.Open();
            DexRequested = false;
            SleepStarted = false;
            RestStarted = false;
            introSeen = BrambleSong.Guide.Tutorial.Flow.HasSeen(TutorialOnce.CabinIntro);
            ReportLines.Clear();
            shopOpen = false;
            stamp = int.MinValue; // 언어를 바꾸고 다시 열어도 새 글이 나오게
        }

        public override void OnClosed()
        {
            base.OnClosed();
            LeaveWardrobe();
            ReleaseScene();
        }

        /// <summary>큰 그림(달밤, 물건, 일러스트)을 메모리에서 내린다. 자거나 도감으로 넘어갈 때는 OnClosed를 거치지 않아 VillageScreen이 직접 부른다.</summary>
        public void ReleaseScene()
        {
            shopOpen = false;
            PictureCache.ReleaseAll();
            OutfitIllust.Drop();
        }

        // ---------- 옷장: 탭이 아니라 단추로 여는 따로 된 화면(사용자 결정). 화면 전체를 써서 큰 일러스트가 주인공이고, 의상이 늘어도 목록이 좁아지지 않는다 ----------

        private bool wardrobeOpen;

        public override bool FullScreen { get { return wardrobeOpen || SceneOn; } }

        /// <summary>옷장 화면을 연다. 닫으면(Esc, "오두막으로") 보던 오두막 창으로 돌아온다.</summary>
        public void OpenWardrobe()
        {
            wardrobeOpen = true;
            PendingConfirm = null;
            AudioService.PlaySfx(SoundKeys.UiTab);
            wardrobe.Open(Ctx.Save);
        }

        public override bool StepBack()
        {
            if (!wardrobeOpen && !shopOpen) return false;
            shopOpen = false;
            LeaveWardrobe();
            AudioService.PlaySfx(SoundKeys.UiTab);
            return true;
        }

        private void LeaveWardrobe()
        {
            if (!wardrobeOpen) return;
            wardrobeOpen = false;
            wardrobe.Close();
            TitleGlade.Release();
        }

        protected override void DrawBesideTabs(Rect row)
        {
            bool on = WardrobeRules.Enabled; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
            if (!on) return;
            string label = VillageText.Get("wardrobe.open", "옷장 열기");
            float w = VillageGui.TextWidth(label) + 44 * VillageGui.S;
            if (VillageGui.Button(new Rect(row.xMax - w, row.y, w, row.height), label)) OpenWardrobe();
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!wardrobeOpen && !SceneOn) { base.Draw(area, out closeRequested); return; }
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 오두막이 눌리지 않게 한다.
            var ui = UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            if (wardrobeOpen) { if (wardrobe.Draw(Ctx)) StepBack(); }
            else if (shopOpen) DrawShopScene();
            else DrawRoom(out closeRequested);
        }

        private void DrawRoom(out bool closeRequested)
        {
            closeRequested = false;
            Rebuild();
            bool ask = DuskPromiseRules.AsksBeforeSleep(Ctx.Save, Ctx.Root.Day.IsOver), on = WardrobeRules.Enabled;
            var action = room.Draw(Ctx.Save, PendingConfirm == "sleep", PendingConfirm == RestConfirm ? restSlot : -1, on);
            CabinShopView.Warm(); // 상점을 열 때 물건이 하나씩 튀어나오지 않게 미리 읽어 둔다
            if (action == CabinRoomAction.Sleep)
            {
                // 나들이나 저녁 약속이 남았으면 두 번 눌러야 잔다.
                if (!ask || PendingConfirm == "sleep") { PendingConfirm = null; Sleep(); }
                else { PendingConfirm = "sleep"; AudioService.PlaySfx(SoundKeys.UiTab); }
            }
            else if (action == CabinRoomAction.Rest) PickRest(room.PickedSlot);
            else if (action == CabinRoomAction.Wardrobe) OpenWardrobe();
            else if (action == CabinRoomAction.Shop)
            {
                PendingConfirm = null;
                shopOpen = true;
                shop.Open();
                AudioService.PlaySfx(SoundKeys.UiTab);
            }
            else if (action == CabinRoomAction.Dex) DexRequested = true;
            else if (action == CabinRoomAction.Leave) closeRequested = true;
            else if (Event.current.type == EventType.MouseDown) PendingConfirm = null; // 빈 곳을 누르면 자기 확인을 푼다
        }

        // ---------- 시간 보내기: 되돌릴 수 없으니 같은 칸을 두 번 눌러야 쉰다 ----------

        private const string RestConfirm = "rest";
        private int restSlot = -1;
        private readonly RestChoice[] restStates = new RestChoice[CabinRestRules.SlotCount];

        private static bool TutorialRunning { get { return BrambleSong.Guide.Tutorial.Enabled && !BrambleSong.Guide.Tutorial.Flow.IsDone; } }

        private bool CanRestNow { get { return CabinRestRules.CanRest(TimeSlot.Night, Ctx.Root.Day.NextSlot, TutorialRunning); } } // 밤은 맨 끝이라, 밤으로 못 가면 어디로도 못 간다

        private void PickRest(TimeSlot slot)
        {
            if (PendingConfirm != RestConfirm || restSlot != (int)slot)
            {
                PendingConfirm = RestConfirm;
                restSlot = (int)slot;
                room.RestAskText = VillageText.Format("map.region.stay_confirm", "한 번 더 누르면 {0}이 돼요", HintText.TimeName(slot));
                room.RestSkipText = VillageText.Format("cabin.rest_skip", "오늘 나들이 {0}번을 건너뛰어요", CabinRestRules.TripsSkipped(slot, Ctx.Root.Day.NextSlot));
                AudioService.PlaySfx(SoundKeys.UiTab);
                return;
            }
            PendingConfirm = null;
            if (!Ctx.Root.RestUntil(slot, TutorialRunning)) return;
            AudioService.PlaySfx(SoundKeys.UiConfirm);
            RestStarted = true;
            if (Ctx.WorldChanged != null) Ctx.WorldChanged(); // 저녁에만 나오는 이웃을 새로 놓는다
        }

        private void BuildRestTexts()
        {
            bool on = CabinRestRules.Enabled; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
            room.RestStates = on ? restStates : null;
            int next = Ctx.Root.Day.NextSlot;
            bool tutorial = TutorialRunning;
            for (int i = 0; i < restStates.Length; i++)
            {
                restStates[i] = CabinRestRules.StateOf((TimeSlot)i, next, tutorial);
                string name = HintText.TimeName((TimeSlot)i);
                room.RestNames[i] = char.ToUpperInvariant(name[0]) + name.Substring(1); // 영어 이름은 문장 속에서 쓰느라 소문자다
            }
            room.RestTitle = VillageText.Get("map.region.stay_go", "시간 보내기");
            var now = AmbientLightRules.VillageSlot(next);
            room.RestNowText = now == TimeSlot.Night ? VillageText.Get("cabin.rest_night", "밤이에요. 자면 아침이 돼요")
                : tutorial ? VillageText.Get("cabin.rest_locked", "첫 나들이 뒤에 쓸 수 있어요")
                : VillageText.Get("cabin.rest_pick", "언제까지 쉴까요?");
        }

        private void DrawShopScene()
        {
            Rebuild();
            int bought;
            var back = CabinRoomLayout.For(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight).Back;
            if (shop.Draw(back, room.Slot, out bought)) StepBack();
            else if (bought >= 0) Buy(bought);
        }

        private readonly WardrobeSection wardrobe = new WardrobeSection();

        // 쉬기·상점 글은 저장 값이나 남은 나들이가 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        // 목장 산물 미리 보기 칸(재료 번호별 개수와 가장 많은 재료 아이콘). 값이 바뀔 때만 다시 센다.
        private readonly int[] produceCounts = new int[CraftMaterials.Count];
        private string produceIcon = "icon.mat.wood";
        private string dayText, incomeText, eggsText, sleepText, sleepConfirmText, dexText, instrumentsText, ownedText;
        // 상점 줄(GearShopRules.Order 순서). 글은 값이 바뀔 때만 다시 만든다(Rebuild).
        // 개수를 여기 따로 적지 않는다: 물건(노래 오르골)을 더했을 때 여기만 10으로 남아, 오두막을 열면 오류로 화면이 비었다.
        private const int ItemCount = CabinShopLayout.ItemCount;
        private readonly string[] itemNames = new string[ItemCount], itemDescs = new string[ItemCount], itemPrices = new string[ItemCount], itemStatus = new string[ItemCount];
        private readonly ShopState[] itemStates = new ShopState[ItemCount];
        private readonly int[] itemPriceValues = new int[ItemCount];
        private readonly string[] sectionNames = new string[4];
        private const float ShopCardH = 40;
        private const float ShopHeadH = 18;

        /// <summary>상점에 보일 물건. 기능 스위치(GearShopRules.Enabled)를 끄면 예전 세 줄만.</summary>
        private static ShopItem[] ShopItems
        {
            get
            {
                bool on = GearShopRules.Enabled; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
                return on ? GearShopRules.Order : LegacyItems;
            }
        }
        private static readonly ShopItem[] LegacyItems = { ShopItem.Boots, ShopItem.Cloak, ShopItem.CompanionSlot };

        private void Rebuild()
        {
            var save = Ctx.Save;
            var day = Ctx.Root.Day;
            int now = ((VillageGui.Stamp(save) * 31 + day.NextSlot) * 31 + ShepherdLevelRules.Level(save)) * 2 + (NaraeNightRules.Waiting(save) ? 1 : 0);
            now = now * 4 + (int)DuskPromiseRules.Pending(save);
            now = now * 2 + (TutorialRunning ? 1 : 0); // 레벨이 오르면 동료 칸 글을 다시 만든다
            if (now == stamp) return;
            stamp = now;
            int left = Mathf.Max(0, (int)TimeSlot.Night + 1 - day.NextSlot);
            dayText = VillageText.Format("village.cabin.day", "{0}일째 · 오늘 남은 나들이 {1}번", save.Day, left);
            System.Array.Clear(produceCounts, 0, produceCounts.Length);
            int produce = RanchProduceRules.Tonight(save, produceCounts);
            produceIcon = VillageGui.MaterialIcon(RanchProduceRules.Most(produceCounts));
            incomeText = VillageText.Format("village.cabin.produce", "내일 아침 목장 재료 {0}개", produce);
            eggsText = save.Eggs.Count == 0 ? null
                : DayFlow.CanHatch(save) ? VillageText.Format("village.cabin.eggs", "알 {0}개가 내일 아침에 깨요", save.Eggs.Count)
                : VillageText.Format("village.cabin.eggs_wait", "알 {0}개가 부화장을 기다려요", save.Eggs.Count);
            sleepText = VillageText.Get("village.cabin.sleep", "자고 내일로");
            sleepConfirmText = VillageText.Format("village.cabin.sleep_confirm", "아직 {0}번 더 나갈 수 있어요. 한 번 더 누르면 자요", left);
            // 이야기를 기다리다 모르고 자는 일을 막는다: 오늘 밤에 할 수 있는 일을 자기 전에 한 번 알린다.
            if (left > 0 && NaraeNightRules.Waiting(save))
                sleepConfirmText = VillageText.Get("village.cabin.sleep_confirm_narae", "오늘 밤 언덕의 노랫소리를 들을 수 있어요. 그래도 자려면 한 번 더 눌러요");
            promiseText = PromiseText(save, day.NextSlot);
            if (promiseText != null) sleepConfirmText = VillageText.Format("village.cabin.sleep_confirm_promise", "{0}. 그래도 자려면 한 번 더 눌러요", promiseText);
            dexText = VillageText.Get("village.cabin.dex", "라비 도감 보기");
            ownedText = VillageText.UpgradeReason(UpgradeResult.AlreadyOwned);
            BuildShopTexts(save);
            BuildSceneTexts(save, left, produce);
            BuildRestTexts();
            // 악기는 팔지 않고 공방에서 만든다. 상점에서 악기를 찾는 사람이 많아(테스트 지적) 흐린 글이 아니라 보통 글로 어디로 가야 하는지 적는다.
            // 악기를 다 가졌으면 할 일이 없는 안내라 쉰다.
            instrumentsText = VillageRules.OwnsAllInstruments(save) ? null : save.LevelOf(BuildingId.Workshop) <= 0
                ? VillageText.Get("village.shop.instruments_build", "악기는 팔지 않아요. 마을 위쪽 빈 터에 악기 공방을 지으면 만들 수 있어요")
                : VillageText.Get("village.shop.instruments", "악기는 악기 공방에서 만들어요");
        }

        // 자면 놓치는 저녁 약속 한 줄. 없으면 null.
        private string promiseText;

        private static string PromiseText(SaveData save, int nextSlot)
        {
            var now = DuskPromiseRules.WaitingNow(save, nextSlot);
            if (now != DuskPromise.None) return VillageText.Get(DuskPromiseRules.WaitKey(now), "");
            var later = DuskPromiseRules.Pending(save);
            return later != DuskPromise.None ? VillageText.Get(DuskPromiseRules.LaterKey(later), "") : null;
        }

        private void BuildSceneTexts(SaveData save, int left, int produce)
        {
            // 날짜 옆에 지금 시간대를 적고 배경도 거기에 맞춘다(저녁인지 낮인지 알 수 없다는 지적).
            room.Slot = AmbientLightRules.VillageSlot(Ctx.Root.Day.NextSlot);
            room.DayText = VillageText.Format("cabin.day_time", "{0}일째 {1}", save.Day, HintText.TimeName(room.Slot));
            room.NowTag = VillageText.Get("cabin.now", "지금");
            room.LeftText = left == 0 ? VillageText.Get("cabin.left_none", "오늘 나들이를 모두 다녀왔어요") : VillageText.Format("cabin.left", "오늘 남은 나들이 {0}번", left);
            room.SleepText = sleepText;
            room.ArmedText = VillageText.Get("cabin.sleep_again", "한 번 더 누르면 자요");
            room.NoteText = promiseText != null ? promiseText : left == 0 ? null : NaraeNightRules.Waiting(save)
                ? VillageText.Get("cabin.sleep_note_narae", "오늘 밤 언덕의 노랫소리를 들을 수 있어요")
                : VillageText.Format("cabin.sleep_note", "아직 {0}번 더 나갈 수 있어요", left);
            room.AfterText = VillageText.Get("cabin.after", "자고 나면");
            room.ProduceText = produce > 0 ? incomeText : VillageText.Get("cabin.no_produce", "내일 들어올 목장 재료가 없어요");
            room.ProduceIcon = produceIcon;
            room.EggsText = eggsText;
            room.WardrobeText = VillageText.Get("wardrobe.title", "옷장");
            room.ShopText = VillageText.Get("village.tab.shop", "상점");
            room.DexText = VillageText.Get("action.dex", "라비 도감");
            room.LeaveText = VillageText.Get("cabin.leave", "나가기");
            shop.Rebuild(save, save.LevelOf(BuildingId.Workshop) <= 0
                ? VillageText.Get("shop.note.build", "악기는 마을 빈 터에 악기 공방을 지으면 만들 수 있어요")
                : instrumentsText);
        }

        protected override float ContentHeight(float width)
        {
            float s = VillageGui.S;
            Rebuild();
            if (Tab == 1) return ShopHeight() * s;
            return (4 + 64 + 8 + 26 + 6 + 24 + 4) * s;
        }

        protected override void DrawContent(Rect r)
        {
            Rebuild();
            if (Tab == 1) DrawShop(r);
            else DrawRest(r);
        }

        private void DrawRest(Rect r)
        {
            float s = VillageGui.S;
            var root = Ctx.Root;
            float y = r.y + 4 * s;
            // 오늘 상황 카드
            var info = new Rect(r.x + 6 * s, y, r.width - 12 * s, 64 * s);
            VillageGui.Card(info);
            VillageGui.Label(new Rect(info.x + 8 * s, info.y + 4 * s, info.width - 16 * s, 18 * s), dayText, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Chip(info.x + 8 * s, new Rect(info.x, info.y + 23 * s, info.width, 18 * s), produceIcon, incomeText);
            if (eggsText != null)
                VillageGui.Label(new Rect(info.x + 8 * s, info.y + 42 * s, info.width - 16 * s, 18 * s), eggsText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y = info.yMax + 8 * s;

            // 자기: 나들이나 저녁 약속이 남았으면 두 번 눌러야 잔다. 버튼 너비는 긴 확인 글에 맞춰 잰다(양 끝 장식 무늬에 글이 닿지 않게 여백을 넉넉히).
            bool armed = PendingConfirm == "sleep";
            float bw = Mathf.Max(130 * s, VillageGui.TextWidth(armed ? sleepConfirmText : sleepText) + 44 * s);
            var btn = new Rect(r.x + 6 * s, y, Mathf.Min(bw, r.width - 12 * s), 26 * s);
            bool ok = DuskPromiseRules.AsksBeforeSleep(Ctx.Save, root.Day.IsOver) ? ConfirmButton(btn, "sleep", sleepText, sleepConfirmText) : VillageGui.Button(btn, sleepText);
            if (ok) Sleep();
            y += 32 * s;
            if (VillageGui.Button(new Rect(r.x + 6 * s, y, Mathf.Max(130 * s, VillageGui.TextWidth(dexText) + 24 * s), 22 * s), dexText))
                DexRequested = true;
        }

        private void Sleep()
        {
            var report = Ctx.Root.EndDay();
            LastReport = report;
            AudioService.PlaySfx(SoundKeys.JingleDayEnd);
            if (report.Hatched.Count > 0) AudioService.PlaySfx(SoundKeys.EggHatch);
            ReportLines.Clear();
            ReportLines.Add(VillageText.Format("village.report.morning", "{0}일째 아침이에요", Ctx.Save.Day));
            // 오늘의 라비 소식: 어디로 갈지 정할 거리(사용자 지적 12-21, LabiNewsRules).
            var news = LabiNewsRules.Today(Ctx.Save);
            if (news != null)
                ReportLines.Add(VillageText.Format("village.report.news", "오늘 소식: {0} {1}에 {2}이(가) 자주 보인대요", HintText.HabitatName(news.Habitat), HintText.TimeName(news.Time), VillageText.MonsterName(news.SpeciesId)));
            foreach (var m in report.GrownUp)
                ReportLines.Add(VillageText.Format("village.report.grown", "{0}이(가) 다 자랐어요!", VillageText.LabiName(m)));
            foreach (var baby in report.Hatched)
                ReportLines.Add(VillageText.Format("village.report.hatched", "{0}이(가) 알에서 나왔어요!", VillageText.MonsterName(baby.SpeciesId) + (baby.IsVariant ? " ★" : "")));
            for (int i = 0; i < report.Produce.Length; i++)
                if (report.Produce[i] > 0)
                    ReportLines.Add(VillageText.Format("village.report.produce", "목장 라비들이 {0} {1}개를 만들었어요", VillageText.MaterialName((CraftMaterial)i), report.Produce[i]));
            if (report.TrainedLevelUps > 0)
                ReportLines.Add(VillageText.Format("village.report.trained", "훈련으로 {0}마리가 레벨이 올랐어요", report.TrainedLevelUps));
            SleepStarted = true;
            // EndDay가 이미 저장했다. 새로 깬 괴물을 목장에 놓으려고 그림만 다시 놓는다.
            if (Ctx.WorldChanged != null) Ctx.WorldChanged();
        }

        private void BuildShopTexts(SaveData save)
        {
            sectionNames[(int)ShopKind.Tiered] = VillageText.Get("shop.section.gear", "장비: 단계를 올려요");
            sectionNames[(int)ShopKind.Tool] = VillageText.Get("shop.section.tool", "연주 도구: 한 번 사면 계속");
            sectionNames[(int)ShopKind.Daily] = VillageText.Get("shop.section.daily", "하루 쓰는 물건: 오늘만");
            sectionNames[(int)ShopKind.Slot] = VillageText.Get("shop.section.slot", "동료");
            var items = ShopItems;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var st = GearShopRules.State(save, item);
                itemStates[i] = st;
                itemPriceValues[i] = GearShopRules.Price(save, item);
                itemPrices[i] = itemPriceValues[i].ToString();
                itemNames[i] = ItemName(save, item);
                itemDescs[i] = ItemDesc(save, item);
                itemStatus[i] = st == ShopState.Maxed ? ownedText
                    : st == ShopState.NeedsLevel ? VillageText.Format("shop.state.needs_level", "목동 Lv{0} 필요", GearShopRules.LevelNeeded(save, item))
                    : st == ShopState.HaveToday ? VillageText.Get("shop.state.have_today", "오늘 것 있어요")
                    : st == ShopState.UsedToday ? VillageText.Get("shop.state.used_today", "오늘 썼어요")
                    : null;
            }
        }

        /// <summary>단계를 뺀 이름.</summary>
        internal static string PlainName(ShopItem item)
        {
            switch (item)
            {
                case ShopItem.Boots: return VillageText.Get("item.soft_boots.name", "부드러운 신발");
                case ShopItem.Cloak: return VillageText.Get("item.moss_cloak.name", "이끼 망토");
                case ShopItem.Bag: return VillageText.Get("item.bag.name", "채집 가방");
                case ShopItem.TuningFork: return VillageText.Get("item.tuning_fork.name", "소리굽쇠");
                case ShopItem.MusicStand: return VillageText.Get("item.music_stand.name", "악보 받침");
                case ShopItem.EchoBell: return VillageText.Get("item.echo_bell.name", "메아리 방울");
                case ShopItem.SongOrgel: return VillageText.Get("item.song_orgel.name", "노래 오르골");
                case ShopItem.Lunchbox: return VillageText.Get("item.lunchbox.name", "도시락");
                case ShopItem.Snack: return VillageText.Get("item.snack.name", "간식 주머니");
                case ShopItem.Lamp: return VillageText.Get("item.lamp.name", "반딧불 등");
                default: return VillageText.Get("item.companion_slot.name", "동료 칸 늘리기"); // "동료 칸"만 적으면 라비를 파는 것처럼 읽힌다(사용자 지적)
            }
        }

        private static string ItemName(SaveData save, ShopItem item)
        {
            if (GearShopRules.KindOf(item) != ShopKind.Tiered) return PlainName(item);
            // 단계 장비는 지금 단계를 이름 옆에 붙인다.
            return VillageText.Format("shop.tier", "{0} {1}/{2}단계", PlainName(item), GearShopRules.TierOf(save, item), GearShopRules.MaxTier);
        }

        /// <summary>단계 장비는 다음 단계 효과(다 올렸으면 지금 효과)를 숫자로 적는다.</summary>
        internal static string ItemDesc(SaveData save, ShopItem item)
        {
            int tier = System.Math.Min(GearShopRules.TierOf(save, item) + 1, GearShopRules.MaxTier);
            switch (item)
            {
                case ShopItem.Boots: return VillageText.Format("item.soft_boots.desc_tier", "뛸 때 발소리가 {0}%로 줄어요", Pct(GearShopRules.FootstepMultiplier(tier)));
                case ShopItem.Cloak: return VillageText.Format("item.moss_cloak.desc_tier", "경계가 {0}%만 올라요", Pct(GearShopRules.AlertMultiplier(tier)));
                case ShopItem.Bag: return VillageText.Format("item.bag.desc_tier", "재료를 {0}% 확률로 하나 더 주워요", Pct(GearShopRules.BagChance(tier)));
                case ShopItem.TuningFork: return VillageText.Get("item.tuning_fork.desc", "테이밍 때 좋아하는 가락 한 토막을 미리 알아요");
                case ShopItem.MusicStand: return VillageText.Get("item.music_stand.desc", "테이밍마다 첫 실수 한 번을 넘겨요");
                case ShopItem.EchoBell: return VillageText.Get("item.echo_bell.desc", "숨은 라비가 한 토막 덜 들어도 나와요");
                case ShopItem.SongOrgel: return VillageText.Get("item.song_orgel.desc", "오늘의 노래를 놀이 없이 바로 틀 수 있어요");
                case ShopItem.Lunchbox: return VillageText.Get("item.lunchbox.desc", "오늘 한 번, 옮겨 가도 시간이 안 흘러요");
                case ShopItem.Snack: return VillageText.Format("item.snack.desc", "오늘 첫 테이밍을 편안함 {0} 찬 채 시작해요", GearShopRules.SnackStartCalm);
                case ShopItem.Lamp: return VillageText.Get("item.lamp.desc", "오늘 밤 숨은 라비가 있는 덤불을 비춰요");
                default: return VillageText.Get("item.companion_slot.desc", "서식지에 함께 데려갈 동료가 한 마리 늘어요");
            }
        }

        private static int Pct(double v) { return (int)System.Math.Round(v * 100); }

        /// <summary>상점 내용 높이(논리 칸). 갈래가 바뀌는 곳마다 제목 줄이 하나 붙는다.</summary>
        private float ShopHeight()
        {
            var items = ShopItems;
            float h = 4;
            for (int i = 0; i < items.Length; i++)
            {
                if (i == 0 || GearShopRules.KindOf(items[i]) != GearShopRules.KindOf(items[i - 1])) h += ShopHeadH;
                h += ShopCardH + 4;
            }
            return h + 24;
        }

        private void DrawShop(Rect r)
        {
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            var items = ShopItems;
            for (int i = 0; i < items.Length; i++)
            {
                var kind = GearShopRules.KindOf(items[i]);
                if (i == 0 || kind != GearShopRules.KindOf(items[i - 1]))
                {
                    VillageGui.CardTitle(new Rect(r.x + 8 * s, y, r.width - 16 * s, ShopHeadH * s), sectionNames[(int)kind]);
                    y += ShopHeadH * s;
                }
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, ShopCardH * s);
                VillageGui.Card(card);
                var btn = new Rect(card.xMax - 104 * s, card.y + 9 * s, 96 * s, 22 * s);
                float tw = btn.x - card.x - 16 * s;
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 3 * s, tw, 18 * s), itemNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(card.x + 8 * s, card.y + 20 * s, tw, 16 * s), itemDescs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                var st = itemStates[i];
                if (st == ShopState.CanBuy)
                {
                    if (VillageGui.Button(btn, itemPrices[i], Ctx.Save.Coins >= itemPriceValues[i], false, VillageGui.CoinIcon))
                        Buy(i);
                }
                else
                {
                    // 다 샀거나 오늘 것이 있으면 초록, 레벨이 모자라면 흐리게(이유를 적는다).
                    var color = st == ShopState.NeedsLevel ? VillageGui.Dim : VillageGui.Good;
                    VillageGui.Label(new Rect(btn.x - 40 * s, btn.y, btn.width + 40 * s, btn.height), itemStatus[i], VillageGui.BodySize, TextAnchor.MiddleRight, false, color);
                }
                y += (ShopCardH + 4) * s;
            }
            if (instrumentsText != null) VillageGui.Label(new Rect(r.x + 10 * s, y + 2 * s, r.width - 20 * s, 18 * s), instrumentsText, VillageGui.BodySize);
        }

        private void Buy(int index)
        {
            var item = ShopItems[index];
            var result = GearShopRules.Buy(Ctx.Save, item);
            if (result != BuyResult.Bought) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            string name = ItemName(Ctx.Save, item); // 단계 장비는 오른 단계로 알린다
            Ctx.Toast(item == ShopItem.CompanionSlot
                ? VillageText.Format("shop.toast.slot", "이제 동료를 {0}마리까지 데려갈 수 있어요", Ctx.Save.CompanionSlots)
                : VillageText.Format("village.toast.bought", "{0}을(를) 샀어요", name));
            PlayJournal.Write("상점", item + " 삼, 남은 멜 " + Ctx.Save.Coins);
            stamp = int.MinValue;
            Ctx.Commit();
        }
    }
}
