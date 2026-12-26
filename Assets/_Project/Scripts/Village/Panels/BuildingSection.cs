// 역할: 건물 창 안의 "짓기·레벨 올리기" 칸. 지금 모습과 다음 레벨 모습을 나란히 보이고, 드는 것(아이콘 + 가진/필요), 버튼, 효과를 적는다.
//       화면 전체 모습은 BuildingExpandView가 그린다(스위치 SceneEnabled). 아래 카드 그리기는 스위치를 껐을 때의 예전 모습이다.
// 붙이는 곳: 없음 (일반 C# 클래스). 목장·공방·부화장·무대 창이 같이 쓴다. 창은 VillagePanel.Expanding으로 이 칸을 넘기기만 하면 된다.
// 배치(논리 픽셀, 시안 mockups/village-ui-unify): 그림 카드 두 장(150×116, "지금"/"N레벨" 제목 띠) + 화살표 + 오른쪽 "드는 것" 카드
// (줄마다 아이콘·이름·가진/필요·막대, 아래 버튼). 효과는 그 아래 온 너비 카드에 "지금"/"다음" 꼬리표와 함께, 못 하는 이유는 따로 경고 띠로.
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BuildingSection
    {
        private const float CardW = 150, CardH = 116, SideX = 352, EffectH = 44, WarnH = 20;

        private readonly VillageContext ctx;
        private readonly BuildingId building;
        private readonly CostView cost = new CostView();

        // 글은 저장 값이 바뀔 때만 다시 만든다.
        private int stamp = int.MinValue;
        private string nowKey, nextKey, nowTitle, nextTitle, nowEffect, nextEffect, buttonLabel, reason, nowTag, nextTag, costTitle;
        private bool atMax;
        private UpgradeResult check;

        public BuildingSection(VillageContext ctx, BuildingId building)
        {
            this.ctx = ctx;
            this.building = building;
            view = new BuildingExpandView(building);
        }

        /// <summary>화면 전체를 쓰는 짓기·넓히기 화면 스위치. 끄면 예전처럼 창 안의 카드로 보인다.</summary>
        public static readonly bool SceneEnabled = true;
        private readonly BuildingExpandView view;
        private int viewStamp = int.MinValue;

        /// <summary>창을 열 때: 언어를 바꾸고 다시 열어도 새 글이 나오게 한다.</summary>
        public void Open() { viewStamp = int.MinValue; stamp = int.MinValue; }

        /// <summary>지금 짓거나 넓히는 단계가 처음(0)인지. 처음이면 돌아갈 화면이 없어 창을 닫는다.</summary>
        public bool NotBuilt { get { return ctx.Save.LevelOf(building) <= 0; } }

        /// <summary>화면 전체를 그린다. 넓히기는 여기서 끝내고, 자리를 옮기는 일만 창에 돌려준다.</summary>
        public ExpandAction DrawScreen(bool canOpenJobs)
        {
            int now = VillageGui.Stamp(ctx.Save);
            if (now != viewStamp) { viewStamp = now; view.Rebuild(ctx.Save); }
            var act = view.Draw(canOpenJobs);
            if (act != ExpandAction.Go) return act;
            Upgrade(ctx.Save);
            return ExpandAction.None;
        }

        public float Height { get { return (8 + CardH + 6 + EffectH + 4 + WarnH + 8) * VillageGui.S; } }

        private void Rebuild(SaveData save)
        {
            int now = VillageGui.Stamp(save);
            if (now == stamp) return;
            stamp = now;
            int level = save.LevelOf(building);
            atMax = level >= BuildingRules.MaxLevel;
            nowKey = VillageArt.BuildingKey(building, level);
            nowTitle = level <= 0 ? VillageText.Get("village.not_built", "아직 짓지 않았어요") : VillageText.Get("village.now", "지금");
            nowEffect = level <= 0 ? null : VillageText.Effect(building, level, save);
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
                nextEffect = VillageText.Effect(building, level + 1, save);
                cost.Set(BuildingRules.CostToReach(building, level + 1), save);
                check = VillageRules.CheckUpgrade(save, building);
            }
            nowTag = VillageText.Get("village.now", "지금");
            nextTag = VillageText.Get("village.next", "다음");
            costTitle = VillageText.Get("village.cost", "드는 것");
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
            VillageGui.CardTitle(new Rect(a.x + 2 * s, a.y + 2 * s, a.width - 4 * s, 18 * s), nowTitle, VillageGui.Dim);
            VillageGui.IconBottom(new Rect(a.x + 6 * s, a.y + 24 * s, a.width - 12 * s, a.height - 30 * s), nowKey, 2);

            // 화살표(칸으로 그린 삼각형, 글꼴에 없는 기호를 쓰지 않으려고)
            float ax = a.xMax + 12 * s, ay = a.y + a.height / 2;
            Hud.Fill(new Rect(ax - 4 * s, ay - s, 6 * s, 2 * s), VillageGui.Gold);
            for (int i = 0; i < 4; i++) Hud.Fill(new Rect(ax + 2 * s + i * s, ay - (4 - i) * s, s, (8 - 2 * i) * s), VillageGui.Gold);

            // 다음 모습 (최고 레벨이면 글만). 다음 칸은 밝게(picked) 해서 "여기로 간다"가 먼저 읽히게.
            var b = new Rect(a.xMax + 32 * s, y, CardW * s, CardH * s);
            VillageGui.Card(b, !atMax);
            VillageGui.CardTitle(new Rect(b.x + 2 * s, b.y + 2 * s, b.width - 4 * s, 18 * s), nextTitle, atMax ? VillageGui.Good : VillageGui.Gold);
            if (nextKey != null) VillageGui.IconBottom(new Rect(b.x + 6 * s, b.y + 24 * s, b.width - 12 * s, b.height - 30 * s), nextKey, 2);

            // 드는 것 카드: 줄마다 아이콘·이름·가진/필요(오른쪽)·막대, 아래 버튼
            if (!atMax)
            {
                var c = new Rect(r.x + SideX * s, y, r.xMax - r.x - SideX * s - 8 * s, CardH * s);
                VillageGui.Card(c);
                VillageGui.CardTitle(new Rect(c.x + 2 * s, c.y + 2 * s, c.width - 4 * s, 18 * s), costTitle);
                // 네 줄부터는 한 열에 안 들어가서(서로 겹침) 두 열로 나눈다. 두 열이면 이름은 빼고 아이콘 + 수만 적는다.
                bool twoCols = cost.Count > 3;
                int rows = twoCols ? (cost.Count + 1) / 2 : cost.Count;
                float rowH = rows > 0 ? Mathf.Min(20f, 62f / rows) * s : 20 * s;
                float cy = c.y + 23 * s;
                float ix = c.x + 8 * s, iw = c.width - 16 * s;
                float fullX = ix, fullY = cy, colW = twoCols ? (iw - 8 * s) / 2 : iw;
                for (int i = 0; i < cost.Count; i++)
                {
                    if (twoCols)
                    {
                        ix = fullX + (i % 2) * (colW + 8 * s);
                        cy = fullY + i / 2 * rowH;
                        iw = colW;
                    }
                    VillageGui.Icon(new Rect(ix, cy + 1 * s, 14 * s, 14 * s), cost.Icons[i], 1);
                    if (!twoCols) VillageGui.Label(new Rect(ix + 18 * s, cy, iw - 18 * s, 16 * s), cost.Names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Ink);
                    VillageGui.Label(new Rect(ix + 18 * s, cy, iw - 18 * s, 16 * s), cost.Counts[i], VillageGui.BodySize, TextAnchor.MiddleRight, true, cost.Enough[i] ? VillageGui.Good : VillageGui.Short);
                    if (rowH >= 19 * s) VillageGui.Bar(new Rect(ix + 18 * s, cy + 16 * s, iw - 18 * s, 2 * s), cost.Ratios[i], cost.Enough[i]);
                    cy += rowH;
                }
                var btn = new Rect(c.x + 8 * s, c.yMax - 28 * s, c.width - 16 * s, 22 * s);
                if (VillageGui.Button(btn, buttonLabel, check == UpgradeResult.Done)) Upgrade(save);
            }

            // 효과 카드: "지금"/"다음" 꼬리표 + 효과 글 (온 너비라 길어도 잘리지 않게)
            float ey = y + CardH * s + 6 * s;
            var e = new Rect(r.x + 8 * s, ey, r.width - 16 * s, EffectH * s);
            VillageGui.Card(e);
            float tagW = Mathf.Max(VillageGui.TextWidth(nowTag), VillageGui.TextWidth(nextTag)) + 12 * s;
            if (nowEffect != null) EffectRow(new Rect(e.x + 6 * s, e.y + 4 * s, e.width - 12 * s, 17 * s), tagW, nowTag, nowEffect, VillageGui.Dim, VillageGui.Ink);
            if (nextEffect != null) EffectRow(new Rect(e.x + 6 * s, e.y + 23 * s, e.width - 12 * s, 17 * s), tagW, nextTag, nextEffect, VillageGui.Good, VillageGui.Good);
            else if (atMax && nowEffect == null) VillageGui.Label(new Rect(e.x + 8 * s, e.y, e.width - 16 * s, e.height), nextTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Good);

            // 못 올리는 이유: 효과와 섞이지 않게 따로 경고 띠 (번역하면 길어져서 온 너비로)
            if (reason != null) VillageGui.WarnStrip(new Rect(r.x + 8 * s, e.yMax + 4 * s, r.width - 16 * s, WarnH * s), reason);
        }

        /// <summary>효과 한 줄: 테 두른 꼬리표("지금"/"다음") + 글.</summary>
        private static void EffectRow(Rect row, float tagW, string tag, string text, Color tagColor, Color textColor)
        {
            float s = VillageGui.S;
            var t = new Rect(row.x, row.y + s, tagW, row.height - 2 * s);
            Hud.Fill(t, VillageGui.Paper);
            VillageGui.Outline(t, tagColor);
            VillageGui.Label(t, tag, VillageGui.BodySize, TextAnchor.MiddleCenter, false, tagColor);
            VillageGui.Label(new Rect(t.xMax + 6 * s, row.y, row.xMax - t.xMax - 6 * s, row.height), text, VillageGui.BodySize, TextAnchor.MiddleLeft, false, textColor);
        }

        private void Upgrade(SaveData save)
        {
            if (BuildingRules.Upgrade(save, building) != UpgradeResult.Done) return;
            int now = save.LevelOf(building);
            view.Grown();
            // 처음 지으면 망치 소리 + 완성 소리, 레벨이 오르면 축하 가락.
            if (now == 1)
            {
                AudioService.PlaySfx(SoundKeys.BuildHammer);
                AudioService.PlaySfx(SoundKeys.BuildDone);
            }
            else AudioService.PlaySfx(SoundKeys.JingleLevelUp);
            ctx.Toast(VillageText.Format("village.toast.upgraded", "{0}이(가) {1}레벨이 됐어요! {2}",
                VillageText.BuildingName(building), now, VillageText.Effect(building, now, save)));
            ctx.Commit(true);
        }
    }
}
