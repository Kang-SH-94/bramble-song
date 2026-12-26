// 역할: 악기 공방 창. 악기 만들기(공방 단계: 하프 1, 북 2), 악기 다듬기(키 4 → 6 → 8, 목동 레벨),
//       소리 버전 고르기(나무·전자·신시사이저, 공방 단계로 열림, InstrumentVersionRules), 악보 만들기(SongSection), 공방 짓기·레벨 올리기.
//   첫 화면은 벽에 걸린 악기(WorkshopWallView, 화면 전체), 악보와 공방 넓히기는 아래 단추로 연다. Esc는 한 단계씩 돌아간다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 공방 문 앞(또는 빈 터)에서 E를 누르면 연다.
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class WorkshopPanel : VillagePanel
    {
        private readonly BuildingSection building;
        private readonly SongSection songs;
        private const int TabInstruments = 0, TabSongs = 1, TabBuilding = 2;

        public WorkshopPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Workshop);
            songs = new SongSection(ctx);
        }

        public override void Open()
        {
            base.Open();
            songs.Invalidate();
            wallStamp = int.MinValue; // 언어를 바꾸고 다시 열어도 새 글이 나오게
            if (SceneOn) { wall.Open(Ctx.Save); wallStamp = WallStamp(); }
        }

        public override void OnClosed()
        {
            base.OnClosed();
            PictureCache.ReleaseAll(); // 큰 그림(방, 악기)을 메모리에서 내린다
        }

        // ---------- 벽에 걸린 악기 화면 ----------

        /// <summary>벽 화면 스위치. 끄면 예전 탭 창(악기·악보·건물)으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private const float SubBackBright = 0.5f; // 악보·넓히기 창 뒤의 같은 방은 어둡게
        /// <summary>아직 안 지었으면 걸 악기가 없으니 예전 짓기 창을 쓴다.</summary>
        private bool SceneOn { get { return SceneEnabled && Ctx.Save.LevelOf(BuildingId.Workshop) > 0; } }

        private readonly WorkshopWallView wall = new WorkshopWallView();
        private int wallStamp = int.MinValue;

        public override bool FullScreen { get { return SceneOn || ExpandOn; } }
        protected override BuildingSection Expanding { get { return ShowsBuilding ? building : null; } }

        public override bool StepBack()
        {
            if (!SceneOn) return base.StepBack();
            if (Tab == TabInstruments) return false;
            SelectTab(TabInstruments);
            return true;
        }

        private int WallStamp()
        {
            var save = Ctx.Save;
            unchecked
            {
                int h = (VillageGui.Stamp(save) * 31 + ShepherdLevelRules.Level(save)) * 31 + (int)StormQuestRules.Stage(save);
                h = h * 31 + StormQuestRules.FeatherCount(save);
                h = h * 31 + SongRules.PendingCraftCount(save);
                for (int i = 0; i < Count; i++) h = (h * 31 + save.InstrumentGradeOf(InstrumentAt(i))) * 31 + save.InstrumentVersionOf(InstrumentAt(i));
                return h;
            }
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!SceneOn || ExpandOn) { base.Draw(area, out closeRequested); return; }
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 공방이 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            if (Tab != TabInstruments)
            {
                WorkshopWallView.DrawBack(SubBackBright);
                bool back;
                base.Draw(area, out back);
                if (back) StepBack();
                return;
            }
            int now = WallStamp();
            if (now != wallStamp) { wallStamp = now; wall.Rebuild(Ctx.Save); }
            switch (wall.Draw())
            {
                case WorkshopAction.Craft: Craft(wall.SelectedInstrument); break;
                case WorkshopAction.Refine: Upgrade(wall.SelectedInstrument); break;
                case WorkshopAction.CraftBell: CraftBell(); break;
                case WorkshopAction.PickSound: PickVersion(wall.SelectedInstrument, wall.PickedVersion); break;
                case WorkshopAction.Songs: SelectTab(TabSongs); break;
                case WorkshopAction.Grow: SelectTab(TabBuilding); break;
                case WorkshopAction.Leave: closeRequested = true; break;
            }
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal { get { return Ctx.Save.LevelOf(BuildingId.Workshop) > 0 ? TutorialSignal.WorkshopOpened : TutorialSignal.None; } }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Workshop); } }

        protected override string[] Tabs
        {
            get
            {
                // 아직 안 지었으면 만들 것이 없으니 짓기 칸만 보인다.
                // 벽 화면에서는 탭 대신 아래 단추로 여니 탭 줄이 없다.
                if (SceneOn || Ctx.Save.LevelOf(BuildingId.Workshop) <= 0) return null;
                return new[] { VillageText.Get("village.tab.instruments", "악기"), VillageText.Get("village.tab.songs", "악보"), VillageText.Get("village.tab.building", "건물") };
            }
        }

        private bool ShowsBuilding { get { return Ctx.Save.LevelOf(BuildingId.Workshop) <= 0 || Tab == TabBuilding; } }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Workshop; } }

        // 악기 카드 글은 저장 값이 바뀔 때만 다시 만든다. 0번은 피리(처음부터 가짐), 1번부터 만들 수 있는 악기.
        private const float CardH = 44, ReasonH = 16, VersionH = 26;
        private readonly CostView[] costs = { new CostView(), new CostView(), new CostView() };
        private readonly string[] names = new string[3], descs = new string[3], reasons = new string[3];
        private readonly UpgradeResult[] checks = new UpgradeResult[3];
        // 가진 악기는 "다듬기"(악기 등급 올리기) 칸이 된다. gradeChecks가 MaxLevel이면 최고 등급.
        private readonly bool[] owned = new bool[3];
        private readonly string[] icons = new string[3];
        private readonly UpgradeResult[] gradeChecks = new UpgradeResult[3];
        private string craftLabel, upgradeLabel, maxGradeText, versionLabel;
        // 소리 버전 줄: 버전 이름(나무·전자·신시사이저)과 그 악기에서 지금 고른 버전, 안 열린 다음 버전 안내.
        private readonly string[] versionNames = new string[InstrumentVersionRules.Count];
        private readonly int[] currentVersion = new int[3];
        private readonly string[] versionNext = new string[3];
        private int stamp = int.MinValue;

        private void Rebuild(SaveData save)
        {
            int now = (VillageGui.Stamp(save) * 31 + ShepherdLevelRules.Level(save)) * 31 + (int)StormQuestRules.Stage(save); // 목동 레벨이 오르면 만들 수 있는 악기 글을 다시 만든다
            if (now == stamp) return;
            stamp = now;
            craftLabel = VillageText.Get("village.workshop.craft", "만들기");
            RebuildBell(save);
            upgradeLabel = VillageText.Get("village.workshop.upgrade", "다듬기");
            maxGradeText = VillageText.Get("village.workshop.grade_max", "가장 높은 등급이에요");
            versionLabel = VillageText.Get("village.workshop.version", "소리");
            for (int v = 1; v <= InstrumentVersionRules.Count; v++) versionNames[v - 1] = VersionName(v);
            // 다음에 열릴 버전 안내(모두 열렸으면 없음). 악기마다 같다.
            string nextVersion = null;
            for (int v = 1; v <= InstrumentVersionRules.Count; v++)
                if (!InstrumentVersionRules.IsOpen(save, v))
                {
                    nextVersion = VillageText.Format("village.workshop.version_next", "공방 {0}레벨: {1}", InstrumentVersionRules.WorkshopLevelFor(v), VersionName(v));
                    break;
                }
            for (int k = 0; k < Count && k < names.Length; k++)
            {
                var inst = InstrumentAt(k);
                names[k] = VillageText.InstrumentName(inst);
                owned[k] = save.OwnedInstruments.Contains(inst);
                currentVersion[k] = InstrumentVersionRules.Current(save, inst);
                versionNext[k] = nextVersion;
                icons[k] = InstrumentIcon(inst, owned[k] ? currentVersion[k] : 1);
                if (!owned[k])
                {
                    // 악기는 공방 단계로 연다(하프 1, 북 2). 사용자 결정 12-17.
                    descs[k] = VillageText.Format("village.workshop.needs_level", "공방 {0}레벨에서 만들어요", BuildingRules.WorkshopLevelFor(inst));
                    checks[k] = VillageRules.CheckCraft(save, inst);
                    costs[k].Set(BuildingRules.InstrumentCost(inst), save);
                    // 공방 레벨이 모자란 것은 위 설명 줄이 이미 말한다(이유 줄을 겹쳐 쓰지 않는다).
                    reasons[k] = checks[k] == UpgradeResult.Done || checks[k] == UpgradeResult.NeedsWorkshop ? null : VillageText.UpgradeReason(checks[k], costs[k]);
                    continue;
                }
                // 가진 악기: 지금 소리 버전과 부르는 거리, 다음 단계로 다듬는 값.
                checks[k] = UpgradeResult.AlreadyOwned;
                if (!BuildingRules.RefineOpen)
                {
                    // 다듬기가 닫혀 있으면 소리만 고르는 칸이다.
                    descs[k] = VersionName(currentVersion[k]);
                    gradeChecks[k] = UpgradeResult.MaxLevel;
                    costs[k].Set(null, save);
                    reasons[k] = null;
                    continue;
                }
                int grade = save.InstrumentGradeOf(inst);
                descs[k] = VillageText.Format("village.workshop.grade", "{0} · 부르는 거리 {1}칸", VersionName(currentVersion[k]), CallRules.RangeFor(grade));
                gradeChecks[k] = BuildingRules.CheckInstrumentGrade(save, inst);
                if (gradeChecks[k] == UpgradeResult.MaxLevel)
                {
                    costs[k].Set(null, save);
                    reasons[k] = null;
                    continue;
                }
                int next = grade + 1;
                costs[k].Set(BuildingRules.InstrumentGradeCost(inst, next), save);
                string nextText = VillageText.Format("village.workshop.range_next", "다음: 부르는 거리 {0}칸 (목동 Lv{1})",
                    CallRules.RangeFor(next), ShepherdLevelRules.LevelForGrade(next));
                reasons[k] = gradeChecks[k] == UpgradeResult.Done || gradeChecks[k] == UpgradeResult.NeedsWorkshop || gradeChecks[k] == UpgradeResult.NeedsLevel
                    ? nextText : VillageText.UpgradeReason(gradeChecks[k], costs[k]);
            }
        }

        // ---------- 폭풍 방울(폭풍매 퀘스트) ----------

        private const float BellCardH = 60;
        private bool bellShown, bellReady;
        private string bellName, bellDesc, bellFeathers;
        private readonly CostView bellCost = new CostView();

        /// <summary>소소의 소문을 들은 뒤, 방울을 만들기 전까지만 맨 위에 보인다.</summary>
        private void RebuildBell(SaveData save)
        {
            bellShown = StormQuestRules.BellCardVisible(save);
            if (!bellShown) return;
            bellReady = StormQuestRules.CanCraftBell(save);
            bellName = VillageText.Get("storm.bell.name", "폭풍 방울");
            bellDesc = VillageText.Get("storm.bell.desc", "폭풍이 오는 날과 서식지를 울려서 알려 줘요");
            bellFeathers = VillageText.Format("storm.bell.feathers", "폭풍매 깃털 {0}/{1}", StormQuestRules.FeatherCount(save), StormQuestRules.FeathersNeeded);
            bellCost.Set(StormQuestRules.BellCost(), save);
        }

        private void DrawBellCard(Rect card, float s)
        {
            VillageGui.Card(card);
            var well = new Rect(card.x + 6 * s, card.y + 6 * s, 32 * s, 32 * s);
            VillageGui.Well(well);
            VillageGui.Icon(well, "icon.storm.bell", 2);
            float tx = well.xMax + 8 * s;
            var btn = new Rect(card.xMax - 92 * s, card.y + 19 * s, 84 * s, 22 * s);
            VillageGui.Label(new Rect(tx, card.y + 4 * s, btn.x - tx - 8 * s, 18 * s), bellName, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Label(new Rect(tx, card.y + 21 * s, btn.x - tx - 8 * s, 16 * s), bellDesc, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            var row = new Rect(tx, card.y + 38 * s, btn.x - tx - 8 * s, 18 * s);
            float cx = VillageGui.Chip(tx, row, "clue.feather", bellFeathers, StormQuestRules.FeatherCount(Ctx.Save) >= StormQuestRules.FeathersNeeded);
            for (int c = 0; c < bellCost.Count; c++)
                if (bellCost.Icons[c] != VillageGui.CoinIcon) cx = VillageGui.Chip(cx, row, bellCost.Icons[c], bellCost.Texts[c], bellCost.Enough[c]); // 멜은 들지 않는다
            if (VillageGui.Button(btn, craftLabel, bellReady)) CraftBell();
        }

        private void CraftBell()
        {
            if (!StormQuestRules.CraftBell(Ctx.Save)) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            var at = StormQuestRules.StormToday(Ctx.Save);
            Ctx.Toast(at.HasValue
                ? VillageText.Format("storm.bell.crafted", "폭풍 방울을 만들었어요! 벌써 울려요: 오늘 {0}에 폭풍이 와요", HintText.HabitatName(at.Value))
                : VillageText.Get("storm.bell.crafted_wait", "폭풍 방울을 만들었어요! 폭풍이 오는 날 울려서 알려 줘요"));
            PlayJournal.Write("폭풍매", "폭풍 방울 만듦, 오늘 폭풍 " + (at.HasValue ? at.Value.ToString() : "없음"));
            stamp = int.MinValue;
            Ctx.Commit();
        }

        private static Instrument InstrumentAt(int k)
        {
            return k == 0 ? Instrument.Flute : VillageRules.CraftableInstruments[k - 1];
        }

        /// <summary>소리 버전 이름(1 나무 악기, 2 전자 악기, 3 신시사이저). 예전 등급 이름 키를 그대로 쓴다.</summary>
        public static string VersionName(int version)
        {
            switch (version)
            {
                case 3: return VillageText.Get("instrument.grade.3", "신시사이저");
                case 2: return VillageText.Get("instrument.grade.2", "전자 악기");
                default: return VillageText.Get("instrument.grade.1", "나무 악기");
            }
        }

        private int Count { get { return 1 + VillageRules.CraftableInstruments.Length; } }

        private float CardHeight(int i)
        {
            return (CardH + (reasons[i] != null ? ReasonH : 0) + (HasVersionRow(i) ? VersionH : 0)) * VillageGui.S;
        }

        private bool HasVersionRow(int i)
        {
            return InstrumentVersionRules.Enabled && owned[i];
        }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            if (Tab == TabSongs) return songs.Height;
            Rebuild(Ctx.Save);
            float h = 4 * VillageGui.S;
            for (int i = 0; i < Count; i++) h += CardHeight(i) + 4 * VillageGui.S;
            if (bellShown) h += (BellCardH + 4) * VillageGui.S;
            return h;
        }

        protected override void DrawContent(Rect r)
        {
            if (ShowsBuilding) { building.Draw(r); return; }
            if (Tab == TabSongs) { songs.Draw(r); return; }
            float s = VillageGui.S;
            var save = Ctx.Save;
            Rebuild(save);
            float y = r.y + 4 * s;
            if (bellShown)
            {
                DrawBellCard(new Rect(r.x + 6 * s, y, r.width - 12 * s, BellCardH * s), s);
                y += (BellCardH + 4) * s;
            }
            for (int i = 0; i < Count; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardHeight(i));
                VillageGui.Card(card);
                var well = new Rect(card.x + 6 * s, card.y + 6 * s, 32 * s, 32 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, icons[i], 2);
                float tx = well.xMax + 8 * s;
                VillageGui.Label(new Rect(tx, card.y + 4 * s, 90 * s, 18 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx, card.y + 22 * s, card.xMax - tx - 8 * s, 16 * s), descs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                var btn = new Rect(card.xMax - 92 * s, card.y + 11 * s, 84 * s, 22 * s);
                bool maxed = owned[i] && gradeChecks[i] == UpgradeResult.MaxLevel;
                if (maxed)
                {
                    if (BuildingRules.RefineOpen) VillageGui.Label(new Rect(card.x, card.y, card.width - 12 * s, CardH * s), maxGradeText, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                }
                else
                {
                    // 드는 것: 이름 칸(90) 오른쪽부터 버튼 앞까지 한 줄
                    float cx = tx + 96 * s;
                    var row = new Rect(cx, card.y + 4 * s, btn.x - cx - 8 * s, 18 * s);
                    // 재료가 많으면(목장 부품까지 다섯) 멜은 뒤로 미루지 않고 글 대신 아이콘 + 수만 적어 버튼 밑으로 들어가지 않게 한다.
                    bool shortCost = costs[i].Count > 3;
                    for (int c = 0; c < costs[i].Count; c++) cx = VillageGui.Chip(cx, row, costs[i].Icons[c], shortCost ? costs[i].Counts[c] : costs[i].Texts[c], costs[i].Enough[c]);
                    if (owned[i])
                    {
                        if (VillageGui.Button(btn, upgradeLabel, gradeChecks[i] == UpgradeResult.Done))
                            Upgrade(InstrumentAt(i));
                    }
                    else if (VillageGui.Button(btn, craftLabel, checks[i] == UpgradeResult.Done))
                        Craft(InstrumentAt(i));
                    // 이유는 자기 줄을 따로 쓴다(좁은 칸에 끼우면 낱말 중간에서 줄이 끊겼다).
                    if (reasons[i] != null)
                        VillageGui.Label(new Rect(tx, card.y + 38 * s, card.xMax - tx - 8 * s, 16 * s), reasons[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                }
                if (HasVersionRow(i)) DrawVersionRow(i, tx, card.y + (CardH + (reasons[i] != null ? ReasonH : 0) - 2) * s, card.xMax - 8 * s);
                y += CardHeight(i) + 4 * s;
            }
        }

        /// <summary>
        /// 소리 버전 줄: "소리  [나무 악기] [전자 악기] [신시사이저]  공방 2레벨: 전자 악기". 안 열린 버전은 흐리게.
        /// 누르면 값 없이 바로 바뀐다(언제든 되돌릴 수 있다).
        /// </summary>
        private void DrawVersionRow(int i, float x, float y, float right)
        {
            float s = VillageGui.S, h = 20 * s;
            VillageGui.Label(new Rect(x, y, 34 * s, h), versionLabel, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            x += 36 * s;
            for (int v = 1; v <= InstrumentVersionRules.Count; v++)
            {
                string label = versionNames[v - 1];
                float w = VillageGui.TextWidth(label) + 16 * s;
                var b = new Rect(x, y, w, h);
                bool open = InstrumentVersionRules.IsOpen(Ctx.Save, v);
                if (VillageGui.Button(b, label, open, currentVersion[i] == v) && currentVersion[i] != v)
                    PickVersion(InstrumentAt(i), v);
                x = b.xMax + 4 * s;
            }
            if (versionNext[i] != null && right - x > 40 * s)
                VillageGui.Label(new Rect(x + 4 * s, y, right - x - 4 * s, h), versionNext[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
        }

        private void PickVersion(Instrument inst, int version)
        {
            if (!InstrumentVersionRules.Select(Ctx.Save, inst, version)) return;
            // 바꾼 소리를 바로 들려준다(그 악기·버전의 음 하나).
            AudioService.PlayNote(inst, inst == Instrument.Drum ? PhraseBook.DrumLow : 72);
            Ctx.Toast(VillageText.Format("village.toast.version", "{0} 소리를 {1}(으)로 바꿨어요", VillageText.InstrumentName(inst), VersionName(version)));
            stamp = int.MinValue;
            Ctx.Commit();
        }

        /// <summary>악기 그림. 고른 소리 버전을 따른다(전자: 키보드·일렉 기타, 신시사이저: 신시사이저).</summary>
        private static string InstrumentIcon(Instrument inst, int version)
        {
            if (version >= 3) return "icon.synth";
            if (version == 2) return inst == Instrument.Harp ? "icon.guitar" : "icon.keyboard";
            return inst == Instrument.Drum ? "icon.drum" : inst == Instrument.Harp ? "icon.harp" : "icon.flute";
        }

        private void Upgrade(Instrument inst)
        {
            if (BuildingRules.RefineInstrument(Ctx.Save, inst) != UpgradeResult.Done) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            int grade = Ctx.Save.InstrumentGradeOf(inst);
            Ctx.Toast(VillageText.Format("village.toast.range_up", "{0}을(를) 다듬었어요! 이제 {1}칸 떨어진 라비도 부를 수 있어요",
                VillageText.InstrumentName(inst), CallRules.RangeFor(grade)));
            stamp = int.MinValue;
            Ctx.Commit();
        }

        private void Craft(Instrument inst)
        {
            var newSong = BandInstrumentSongs.SongOpenedBy(Ctx.Save, inst); // 악기를 주기 전에 물어야 "새로" 열린 곡인지 안다
            if (BuildingRules.CraftInstrument(Ctx.Save, inst) != UpgradeResult.Done) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            Ctx.Toast(VillageText.Format("village.toast.crafted", "{0}을(를) 만들었어요! 서식지에서 {1}로 바꿔 들 수 있어요",
                VillageText.InstrumentName(inst), PlayInput.KeyName("SwitchInstrument")));
            if (newSong.HasValue) Ctx.Toast(VillageText.Format("band.toast.new_song", "새 곡이 열렸어요: {0}", StagePanel.SongName(newSong.Value)));
            stamp = int.MinValue;
            Ctx.Commit();
        }
    }
}
