// 역할: 악기 공방 창. 악기 만들기, 악보 만들기(SongSection), 공방 짓기·레벨 올리기.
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
        private string ownedText, craftLabel;
        private int stamp = int.MinValue;

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save);
            if (now == stamp) return;
            stamp = now;
            ownedText = VillageText.UpgradeReason(UpgradeResult.AlreadyOwned);
            craftLabel = VillageText.Get("village.workshop.craft", "만들기");
            names[0] = VillageText.InstrumentName(Instrument.Flute);
            descs[0] = VillageText.Get("village.workshop.flute", "처음부터 가지고 있어요");
            checks[0] = UpgradeResult.AlreadyOwned;
            reasons[0] = null;
            costs[0].Set(null, save);
            var list = VillageRules.CraftableInstruments;
            for (int i = 0; i < list.Length && i + 1 < names.Length; i++)
            {
                var inst = list[i];
                int k = i + 1;
                names[k] = VillageText.InstrumentName(inst);
                descs[k] = VillageText.Format("village.workshop.needs_level", "공방 {0}레벨에서 만들어요", BuildingRules.WorkshopLevelFor(inst));
                checks[k] = VillageRules.CheckCraft(save, inst);
                costs[k].Set(checks[k] == UpgradeResult.AlreadyOwned ? null : BuildingRules.InstrumentCost(inst), save);
                reasons[k] = checks[k] == UpgradeResult.Done || checks[k] == UpgradeResult.AlreadyOwned ? null : VillageText.UpgradeReason(checks[k], costs[k]);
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
                VillageGui.Icon(well, InstrumentIcon(i), 2);
                float tx = well.xMax + 8 * s;
                VillageGui.Label(new Rect(tx, card.y + 4 * s, 90 * s, 18 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx, card.y + 22 * s, card.xMax - tx - 8 * s, 16 * s), descs[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                var btn = new Rect(card.xMax - 92 * s, card.y + 11 * s, 84 * s, 22 * s);
                if (checks[i] == UpgradeResult.AlreadyOwned)
                {
                    VillageGui.Label(new Rect(card.x, card.y, card.width - 12 * s, CardH * s), ownedText, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Good);
                }
                else
                {
                    // 드는 것: 이름 칸(90) 오른쪽부터 버튼 앞까지 한 줄
                    float cx = tx + 96 * s;
                    var row = new Rect(cx, card.y + 4 * s, btn.x - cx - 8 * s, 18 * s);
                    for (int c = 0; c < costs[i].Count; c++) cx = VillageGui.Chip(cx, row, costs[i].Icons[c], costs[i].Texts[c], costs[i].Enough[c]);
                    if (VillageGui.Button(btn, craftLabel, checks[i] == UpgradeResult.Done))
                        Craft(VillageRules.CraftableInstruments[i - 1]);
                    // 이유는 자기 줄을 따로 쓴다(좁은 칸에 끼우면 낱말 중간에서 줄이 끊겼다).
                    if (reasons[i] != null)
                        VillageGui.Label(new Rect(tx, card.y + 38 * s, card.xMax - tx - 8 * s, 16 * s), reasons[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
                }
                y += CardHeight(i) + 4 * s;
            }
        }

        private static string InstrumentIcon(int i)
        {
            return i == 0 ? "icon.flute" : i == 1 ? "icon.drum" : "icon.harp";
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
