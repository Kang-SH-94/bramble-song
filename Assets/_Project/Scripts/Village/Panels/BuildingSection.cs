// 역할: 건물 창 안의 "짓기·레벨 올리기" 칸. 지금 모습과 다음 레벨 모습을 나란히 보이고, 드는 것(아이콘 + 가진/필요), 버튼, 효과를 적는다.
// 붙이는 곳: 없음 (일반 C# 클래스). 목장·공방·부화장 창이 같이 쓴다.
// 배치(논리 픽셀): 그림 카드 두 장(150×110) + 화살표 + 오른쪽 "드는 것" 칸. 효과 글은 길어서 카드 밖 아래에 온 줄로 쓴다(잘리지 않게).
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BuildingSection
    {
        private const float CardW = 150, CardH = 110, SideX = 352;

        private readonly VillageContext ctx;
        private readonly BuildingId building;
        private readonly CostView cost = new CostView();

        // 글은 저장 값이 바뀔 때만 다시 만든다.
        private int stamp = int.MinValue;
        private string nowKey, nextKey, nowTitle, nextTitle, nowEffect, nextEffect, buttonLabel, reason;
        private bool atMax;
        private UpgradeResult check;

        public BuildingSection(VillageContext ctx, BuildingId building)
        {
            this.ctx = ctx;
            this.building = building;
        }

        public float Height { get { return (8 + CardH + 8 + 18 + 18 + 18 + 8) * VillageGui.S; } }

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save);
            if (now == stamp) return;
            stamp = now;
            int level = save.LevelOf(building);
            atMax = level >= BuildingRules.MaxLevel;
            nowKey = VillageArt.BuildingKey(building, level);
            nowTitle = level <= 0 ? VillageText.Get("village.not_built", "아직 짓지 않았어요") : VillageText.Get("village.now", "지금");
            nowEffect = level <= 0 ? null : VillageText.Get("village.now", "지금") + ": " + VillageText.Effect(building, level);
            if (atMax)
            {
                nextKey = null;
                nextTitle = VillageText.UpgradeReason(UpgradeResult.MaxLevel);
                nextEffect = null;
                cost.Set(null, save);
                check = UpgradeResult.MaxLevel;
            }
            else
            {
                nextKey = VillageArt.BuildingKey(building, level + 1);
                nextTitle = VillageText.Format("village.level", "{0}레벨", level + 1);
                nextEffect = VillageText.Get("village.next", "다음") + ": " + VillageText.Effect(building, level + 1);
                cost.Set(BuildingRules.CostToReach(building, level + 1), save);
                check = VillageRules.CheckUpgrade(save, building);
            }
            buttonLabel = level <= 0 ? VillageText.Get("village.build", "짓기") : VillageText.Get("village.upgrade", "레벨 올리기");
            reason = check == UpgradeResult.Done || atMax ? null : VillageText.UpgradeReason(check, cost);
        }

        public void Draw(Rect r)
        {
            float s = VillageGui.S;
            var save = ctx.Save;
            Rebuild(save);
            float y = r.y + 8 * s;

            // 지금 모습
            var a = new Rect(r.x + 8 * s, y, CardW * s, CardH * s);
            VillageGui.Card(a);
            VillageGui.Label(new Rect(a.x + 8 * s, a.y + 4 * s, a.width - 16 * s, 16 * s), nowTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            VillageGui.IconBottom(new Rect(a.x + 6 * s, a.y + 22 * s, a.width - 12 * s, a.height - 28 * s), nowKey, 2);

            // 화살표(칸으로 그린 삼각형, 글꼴에 없는 기호를 쓰지 않으려고)
            float ax = a.xMax + 12 * s, ay = a.y + a.height / 2;
            Hud.Fill(new Rect(ax - 4 * s, ay - s, 6 * s, 2 * s), VillageGui.Gold);
            for (int i = 0; i < 4; i++) Hud.Fill(new Rect(ax + 2 * s + i * s, ay - (4 - i) * s, s, (8 - 2 * i) * s), VillageGui.Gold);

            // 다음 모습 (최고 레벨이면 글만)
            var b = new Rect(a.xMax + 32 * s, y, CardW * s, CardH * s);
            VillageGui.Card(b);
            VillageGui.Label(new Rect(b.x + 8 * s, b.y + 4 * s, b.width - 16 * s, 16 * s), nextTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, false, atMax ? VillageGui.Good : VillageGui.Gold);
            if (nextKey != null) VillageGui.IconBottom(new Rect(b.x + 6 * s, b.y + 22 * s, b.width - 12 * s, b.height - 28 * s), nextKey, 2);

            // 드는 것 + 버튼 + 이유 (오른쪽 칸)
            float sx = r.x + SideX * s, sw = r.xMax - sx - 8 * s;
            if (!atMax)
            {
                VillageGui.Label(new Rect(sx, y, sw, 16 * s), VillageText.Get("village.cost", "드는 것"), VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                float cy = y + 18 * s;
                for (int i = 0; i < cost.Count; i++)
                {
                    VillageGui.Chip(sx + 2 * s, new Rect(sx, cy, sw, 16 * s), cost.Icons[i], cost.Texts[i], cost.Enough[i]);
                    cy += 17 * s;
                }
                var btn = new Rect(sx, y + 72 * s, Mathf.Min(sw, 170 * s), 22 * s);
                if (VillageGui.Button(btn, buttonLabel, check == UpgradeResult.Done)) Upgrade(save);
            }

            // 효과: 카드 밑에 온 줄로 (길어도 잘리지 않게)
            float ey = y + CardH * s + 8 * s;
            if (nowEffect != null) VillageGui.Label(new Rect(r.x + 8 * s, ey, r.width - 16 * s, 18 * s), nowEffect, VillageGui.BodySize);
            if (nextEffect != null) VillageGui.Label(new Rect(r.x + 8 * s, ey + 18 * s, r.width - 16 * s, 18 * s), nextEffect, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);
            // 못 올리는 이유는 좁은 오른쪽 칸이 아니라 온 줄로 (번역하면 길어져 낱말 중간에서 끊겼다).
            if (reason != null) VillageGui.Label(new Rect(r.x + 8 * s, ey + 36 * s, r.width - 16 * s, 18 * s), reason, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
        }

        private void Upgrade(SaveData save)
        {
            if (BuildingRules.Upgrade(save, building) != UpgradeResult.Done) return;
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
}
