// 역할: 악기 공방 창. 악기 만들기와 공방 짓기·레벨 올리기.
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

        public WorkshopPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Workshop);
        }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Workshop); } }

        protected override string[] Tabs
        {
            get
            {
                // 아직 안 지었으면 만들 것이 없으니 짓기 칸만 보인다.
                if (Ctx.Save.LevelOf(BuildingId.Workshop) <= 0) return null;
                return new[] { VillageText.Get("village.tab.instruments", "악기"), VillageText.Get("village.tab.building", "건물") };
            }
        }

        private bool ShowsBuilding { get { return Tabs == null || Tab == 1; } }

        protected override float ContentHeight(float width)
        {
            return ShowsBuilding ? building.Height : 30 * VillageGui.S * (1 + VillageRules.CraftableInstruments.Length) + 10 * VillageGui.S;
        }

        protected override void DrawContent(Rect r)
        {
            if (ShowsBuilding) { building.Draw(r); return; }
            float s = VillageGui.S;
            var save = Ctx.Save;
            float y = r.y;
            VillageGui.Label(new Rect(r.x, y, r.width, 22 * s),
                VillageText.InstrumentName(Instrument.Flute) + " · " + VillageText.Get("village.workshop.flute", "처음부터 가지고 있어요"), 11, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 30 * s;
            foreach (var inst in VillageRules.CraftableInstruments)
            {
                var check = VillageRules.CheckCraft(save, inst);
                VillageGui.Label(new Rect(r.x, y, 70 * s, 22 * s), VillageText.InstrumentName(inst), 12, TextAnchor.MiddleLeft, true);
                if (check == UpgradeResult.AlreadyOwned)
                {
                    VillageGui.Label(new Rect(r.x + 74 * s, y, r.width - 74 * s, 22 * s), VillageText.UpgradeReason(check), 11, TextAnchor.MiddleLeft, false, VillageGui.Good);
                }
                else
                {
                    VillageGui.CostLine(new Rect(r.x + 74 * s, y, 230 * s, 22 * s), save, BuildingRules.InstrumentCost(inst));
                    if (VillageGui.Button(new Rect(r.x + 310 * s, y, 70 * s, 22 * s), VillageText.Get("village.workshop.craft", "만들기"), check == UpgradeResult.Done))
                        Craft(inst);
                    if (check != UpgradeResult.Done)
                        VillageGui.Label(new Rect(r.x + 386 * s, y, r.width - 386 * s, 22 * s), VillageText.UpgradeReason(check), 10, TextAnchor.MiddleLeft, false, VillageGui.Short);
                }
                y += 30 * s;
            }
        }

        private void Craft(Instrument inst)
        {
            if (BuildingRules.CraftInstrument(Ctx.Save, inst) != UpgradeResult.Done) return;
            AudioService.PlaySfx(SoundKeys.Craft);
            Ctx.Toast(VillageText.Format("village.toast.crafted", "{0}을(를) 만들었어요! 서식지에서 {1}로 바꿔 들 수 있어요",
                VillageText.InstrumentName(inst), "Q"));
            Ctx.Commit();
        }
    }
}
