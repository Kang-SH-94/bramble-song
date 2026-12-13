// 역할: 건물 창 안의 "짓기·레벨 올리기" 칸(지금 효과, 다음 효과, 드는 값, 버튼).
// 붙이는 곳: 없음 (일반 C# 클래스). 목장·공방·부화장 창이 같이 쓴다.
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BuildingSection
    {
        private readonly VillageContext ctx;
        private readonly BuildingId building;

        public BuildingSection(VillageContext ctx, BuildingId building)
        {
            this.ctx = ctx;
            this.building = building;
        }

        public float Height { get { return 150 * VillageGui.S; } }

        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            var save = ctx.Save;
            int level = save.LevelOf(building);
            float y = r.y;
            string levelText = level <= 0
                ? VillageText.Get("village.not_built", "아직 짓지 않았어요")
                : VillageText.Format("village.level", "{0}레벨", level) + " / " + BuildingRules.MaxLevel;
            VillageGui.Label(new Rect(r.x, y, r.width, 18 * s), VillageText.BuildingName(building) + "  " + levelText, 12, TextAnchor.MiddleLeft, true);
            y += 20 * s;
            if (level > 0)
            {
                VillageGui.Label(new Rect(r.x, y, r.width, 18 * s), VillageText.Get("village.now", "지금") + ": " + VillageText.Effect(building, level), 11);
                y += 18 * s;
            }

            var cost = BuildingRules.CostToReach(building, level + 1);
            if (cost == null)
            {
                VillageGui.Label(new Rect(r.x, y, r.width, 18 * s), VillageText.UpgradeReason(UpgradeResult.MaxLevel), 11, TextAnchor.MiddleLeft, false, VillageGui.Good);
                return;
            }
            VillageGui.Label(new Rect(r.x, y, r.width, 18 * s), VillageText.Get("village.next", "다음") + ": " + VillageText.Effect(building, level + 1), 11, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 20 * s;
            VillageGui.CostLine(new Rect(r.x, y, r.width, 18 * s), save, cost);
            y += 24 * s;

            var check = VillageRules.CheckUpgrade(save, building);
            string label = level <= 0 ? VillageText.Get("village.build", "짓기") : VillageText.Get("village.upgrade", "레벨 올리기");
            if (VillageGui.Button(new Rect(r.x, y, 110 * s, 22 * s), label, check == UpgradeResult.Done))
            {
                if (BuildingRules.Upgrade(save, building) == UpgradeResult.Done)
                {
                    int now = save.LevelOf(building);
                    // 처음 지으면 망치 소리 + 완성 소리, 레벨이 오르면 축하 가락.
                    if (now == 1)
                    {
                        AudioService.PlaySfx(SoundKeys.BuildHammer);
                        AudioService.PlaySfx(SoundKeys.BuildDone);
                    }
                    else AudioService.PlaySfx(SoundKeys.JingleLevelUp);
                    ctx.Toast(VillageText.Format("village.toast.upgraded", "{0}이(가) {1}레벨이 됐어요! {2}",
                        VillageText.BuildingName(building), now, VillageText.Effect(building, now)));
                    ctx.Commit(true);
                }
            }
            if (check != UpgradeResult.Done)
                VillageGui.Label(new Rect(r.x + 118 * s, y, r.width - 118 * s, 22 * s), VillageText.UpgradeReason(check), 11, TextAnchor.MiddleLeft, false, VillageGui.Short);
        }
    }
}
