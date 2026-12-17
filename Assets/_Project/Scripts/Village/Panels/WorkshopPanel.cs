// 역할: 악기 공방 창. 악기 만들기, 악기 다듬기(등급 1 나무 4키 → 2 전자 6키 → 3 신시사이저 8키), 악보 만들기(SongSection), 공방 짓기·레벨 올리기.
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
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal { get { return Ctx.Save.LevelOf(BuildingId.Workshop) > 0 ? TutorialSignal.WorkshopOpened : TutorialSignal.None; } }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Workshop); } }

        protected override string[] Tabs
        {
            get
            {
                // 아직 안 지었으면 만들 것이 없으니 짓기 칸만 보인다.
                if (Ctx.Save.LevelOf(BuildingId.Workshop) <= 0) return null;
                return new[] { VillageText.Get("village.tab.instruments", "악기"), VillageText.Get("village.tab.songs", "악보"), VillageText.Get("village.tab.building", "건물") };
            }
        }

        private bool ShowsBuilding { get { return Ctx.Save.LevelOf(BuildingId.Workshop) <= 0 || Tab == TabBuilding; } }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Workshop; } }

        // 악기 카드 글은 저장 값이 바뀔 때만 다시 만든다. 0번은 피리(처음부터 가짐), 1번부터 만들 수 있는 악기.
        private const float CardH = 44, ReasonH = 16;
        private readonly CostView[] costs = { new CostView(), new CostView(), new CostView() };
        private readonly string[] names = new string[3], descs = new string[3], reasons = new string[3];
        private readonly UpgradeResult[] checks = new UpgradeResult[3];
        // 가진 악기는 "다듬기"(악기 등급 올리기) 칸이 된다. gradeChecks가 MaxLevel이면 최고 등급.
        private readonly bool[] owned = new bool[3];
        private readonly string[] icons = new string[3];
        private readonly UpgradeResult[] gradeChecks = new UpgradeResult[3];
        private string craftLabel, upgradeLabel, maxGradeText;
        private int stamp = int.MinValue;

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save) * 31 + ShepherdLevelRules.Level(save); // 목동 레벨이 오르면 만들 수 있는 악기 글을 다시 만든다
            if (now == stamp) return;
            stamp = now;
            craftLabel = VillageText.Get("village.workshop.craft", "만들기");
            upgradeLabel = VillageText.Get("village.workshop.upgrade", "다듬기");
            maxGradeText = VillageText.Get("village.workshop.grade_max", "가장 높은 등급이에요");
            for (int k = 0; k < Count && k < names.Length; k++)
            {
                var inst = InstrumentAt(k);
                names[k] = VillageText.InstrumentName(inst);
                owned[k] = save.OwnedInstruments.Contains(inst);
                icons[k] = InstrumentIcon(inst, owned[k] ? save.InstrumentGradeOf(inst) : 1);
                if (!owned[k])
                {
                    // 악기는 목동 레벨로 연다(ShepherdLevelRules). 예전 "공방 n레벨" 글 대신 목동 레벨을 적는다.
                    descs[k] = VillageText.Format("village.workshop.needs_herder", "목동 Lv{0}에서 만들어요", ShepherdLevelRules.LevelForInstrument(inst));
                    checks[k] = VillageRules.CheckCraft(save, inst);
                    costs[k].Set(BuildingRules.InstrumentCost(inst), save);
                    reasons[k] = checks[k] == UpgradeResult.Done ? null : VillageText.UpgradeReason(checks[k], costs[k]);
                    continue;
                }
                // 가진 악기: 지금 등급과 키 수, 다음 등급으로 다듬는 값.
                checks[k] = UpgradeResult.AlreadyOwned;
                int grade = save.InstrumentGradeOf(inst);
                descs[k] = VillageText.Format("village.workshop.grade", "{0} · 키 {1}개", GradeName(grade), BuildingRules.KeyCountFor(grade));
                gradeChecks[k] = BuildingRules.CheckInstrumentGrade(save, inst);
                if (gradeChecks[k] == UpgradeResult.MaxLevel)
                {
                    costs[k].Set(null, save);
                    reasons[k] = null;
                    continue;
                }
                int next = grade + 1;
                costs[k].Set(BuildingRules.InstrumentGradeCost(inst, next), save);
                string nextText = VillageText.Format("village.workshop.grade_next_herder", "다음: {0} (키 {1}개, 목동 Lv{2})",
                    GradeName(next), BuildingRules.KeyCountFor(next), ShepherdLevelRules.LevelForGrade(next));
                reasons[k] = gradeChecks[k] == UpgradeResult.Done || gradeChecks[k] == UpgradeResult.NeedsWorkshop || gradeChecks[k] == UpgradeResult.NeedsLevel
                    ? nextText : VillageText.UpgradeReason(gradeChecks[k], costs[k]);
            }
        }

        private static Instrument InstrumentAt(int k)
        {
            return k == 0 ? Instrument.Flute : VillageRules.CraftableInstruments[k - 1];
        }

        public static string GradeName(int grade)
        {
            switch (grade)
            {
                case 3: return VillageText.Get("instrument.grade.3", "신시사이저");
                case 2: return VillageText.Get("instrument.grade.2", "전자 악기");
                default: return VillageText.Get("instrument.grade.1", "나무 악기");
            }
        }

        private int Count { get { return 1 + VillageRules.CraftableInstruments.Length; } }

        private float CardHeight(int i)
        {
            return (CardH + (reasons[i] != null ? ReasonH : 0)) * VillageGui.S;
        }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            if (Tab == TabSongs) return songs.Height;
            Rebuild(Ctx.Save);
            float h = 4 * VillageGui.S;
            for (int i = 0; i < Count; i++) h += CardHeight(i) + 4 * VillageGui.S;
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
                    VillageGui.Label(new Rect(card.x, card.y, card.width - 12 * s, CardH * s), maxGradeText, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                }
                else
                {
                    // 드는 것: 이름 칸(90) 오른쪽부터 버튼 앞까지 한 줄
                    float cx = tx + 96 * s;
                    var row = new Rect(cx, card.y + 4 * s, btn.x - cx - 8 * s, 18 * s);
                    for (int c = 0; c < costs[i].Count; c++) cx = VillageGui.Chip(cx, row, costs[i].Icons[c], costs[i].Texts[c], costs[i].Enough[c]);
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
                y += CardHeight(i) + 4 * s;
            }
        }

        /// <summary>악기 그림. 등급이 오르면 최신 악기 그림(2등급 키보드·일렉 기타, 3등급 신시사이저).</summary>
        private static string InstrumentIcon(Instrument inst, int grade)
        {
            if (grade >= 3) return "icon.synth";
            if (grade == 2) return inst == Instrument.Harp ? "icon.guitar" : "icon.keyboard";
            return inst == Instrument.Drum ? "icon.drum" : inst == Instrument.Harp ? "icon.harp" : "icon.flute";
        }

        private void Upgrade(Instrument inst)
        {
            if (BuildingRules.UpgradeInstrumentGrade(Ctx.Save, inst) != UpgradeResult.Done) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            int grade = Ctx.Save.InstrumentGradeOf(inst);
            Ctx.Toast(VillageText.Format("village.toast.graded", "{0}을(를) {1}(으)로 다듬었어요! 이제 달랠 때 키 {2}개로 불어요",
                VillageText.InstrumentName(inst), GradeName(grade), BuildingRules.KeyCountFor(grade)));
            stamp = int.MinValue;
            Ctx.Commit();
        }

        private void Craft(Instrument inst)
        {
            if (BuildingRules.CraftInstrument(Ctx.Save, inst) != UpgradeResult.Done) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            Ctx.Toast(VillageText.Format("village.toast.crafted", "{0}을(를) 만들었어요! 서식지에서 {1}로 바꿔 들 수 있어요",
                VillageText.InstrumentName(inst), PlayInput.KeyName("SwitchInstrument")));
            stamp = int.MinValue;
            Ctx.Commit();
        }
    }
}
